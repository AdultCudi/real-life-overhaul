using System;
using System.Collections.Generic;
using Localizor;
using RealLifeOverhaul.BizPace;
using RealLifeOverhaul.GameUi;
using Streets;
using UI.Load;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The infrastructure part: data centres, the cloud and AI compute, one pass a game day. At the end game's scale it also hires
    /// crews and charges what the scale adds, never past the player's cash.
    /// </summary>
    public sealed partial class TechDirector
    {
        public const int TabInfra = 5;

        private readonly List<BuildingRegistration> _warehouses = new List<BuildingRegistration>(8);
        private InfraFile _infra;
        private long _ownHosting;      // what the player's own firms paid their own cloud today, cents
        private readonly long[] _due = new long[InfraCatalogue.CentresMost * 3];   // each centre's cooling, upkeep and crews at scale today, cents
        private long _opsDue;          // the cloud's operations people's wages at scale today, cents
        private readonly List<ModelCompute> _modelsDay = new List<ModelCompute>(16);   // the AI models' share of the AI racks (InfraRules.ModelsDay), reused by the pages and the desk
        private readonly List<ModelCompute> _cloudDay = new List<ModelCompute>(16);    // the cloud's day's own share of them, so nothing written while it books its costs can change it
        // Warehouses taken while playing, each asked about once: known this session, the ones waiting for the question box.
        private readonly HashSet<string> _knownWarehouses = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _warehousePlaces = new List<string>(8), _takenNow = new List<string>(2), _offers = new List<string>(2);
        private bool _warehousesFirst = true, _warehousesDirty;
        private int _registrationStamp;   // the game's registration change events seen: what InCity read from the city's businesses is read again when it moves

        /// <summary>The infrastructure part's file; null while the tech sector is off.</summary>
        public InfraFile Infra => _firmsOn ? _infra : null;

        public IReadOnlyList<BuildingRegistration> Warehouses => _warehouses;

        private void StartInfra()
        {
            InfraFile file = InfraStore.Load(Save.modData, out _);
            _infra = file ?? new InfraFile { Seed = new System.Random().Next(1, int.MaxValue), FirstDay = Save.Day };
            _knownWarehouses.Clear();
            _offers.Clear();
            _warehousesFirst = true;   // what the save already holds is learnt, not asked about
            ReadInfra();
        }

        private void WriteInfra(Dictionary<string, string> data)
        {
            if (_infra != null && data != null)
            {
                data[InfraStore.Key] = InfraStore.Write(_infra);
            }
        }

        // A data centre whose warehouse is no longer the player's is gone with its racks.
        private void ReadInfra()
        {
            InfraGame.Warehouses(_warehouses);
            NoteTaken();
            for (int i = _infra.Centres.Count - 1; i >= 0; i--)
            {
                DataCentre d = _infra.Centres[i];
                BuildingRegistration reg = TalentGame.Find(d.Place);
                if (reg == null)
                {
                    if (FirmsKeep.Fate(FirmsGame.Reading(d.Place)) != PlaceFate.Gone)
                    {
                        continue;   // its warehouse was not read this time, which is no sign it is gone: the racks stay as they were saved
                    }
                    _infra.Centres.RemoveAt(i);
                    continue;
                }
                d.Name = TalentGame.NameOf(reg);
                d.Technicians = 0;
                for (int p = 0; p < _people.Count; p++)
                {
                    Profile f = _people[p].File;
                    d.Technicians += f.Place == d.Place && f.Def.Family == Family.Infrastructure && f.NoticeEnd == 0 ? 1 : 0;
                }
                d.Power = TechBridges.SuppliedAt(reg, 0);
                d.Net = TechBridges.FastEnough(reg, InfraCatalogue.NetNeeded);
            }
        }

        internal DataCentre CentreOf(string place) => _infra != null ? _infra.CentreAt(place) : null;

        /// <summary>
        /// Adds the data centres' registrations to a list of the player's businesses that lacks them. The game's own list of businesses holds only the types that
        /// generate revenue and a warehouse is not one, yet the centres' takings, the cloud's among them, and their costs are in the game's daily statements at
        /// their addresses, so whatever sums the player's statements for the company (its sector, its books) asks for them here. A registration already in the list is left.
        /// </summary>
        internal void AddCentres(List<BuildingRegistration> into)
        {
            for (int i = 0; _infra != null && i < _infra.Centres.Count; i++)
            {
                BuildingRegistration reg = TalentGame.Find(_infra.Centres[i].Place);
                if (reg != null && !into.Contains(reg))
                {
                    into.Add(reg);
                }
            }
        }

        /// <summary>True if the registration is one of the player's data centres.</summary>
        internal bool IsCentre(BuildingRegistration reg) => reg != null && CentreOf(TalentGame.Place(reg)) != null;

        // A warehouse that became the player's since the last look, however (rented or bought in BizMan, or any other way), is
        // put in line for the question once; the first look of a session only learns what the save holds.
        private void NoteTaken()
        {
            _warehousePlaces.Clear();
            for (int i = 0; i < _warehouses.Count; i++)
            {
                _warehousePlaces.Add(TalentGame.Place(_warehouses[i]));
            }
            bool first = _warehousesFirst;
            _warehousesFirst = false;
            if (InfraRules.Taken(_knownWarehouses, _warehousePlaces, first, _takenNow) == 0 || !Settings.TechInfraOffer)
            {
                return;
            }
            for (int i = 0; i < _takenNow.Count; i++)
            {
                if (_infra.CentreAt(_takenNow[i]) == null && !_offers.Contains(_takenNow[i]))
                {
                    _offers.Add(_takenNow[i]);
                }
            }
        }

        private static readonly int BizChange = HotSpots.Slot("Tech: TechDirector.OnRegistrationChange");
        private static readonly int BizWarehouses = HotSpots.Slot("Tech: TechDirector.ReadWarehouses");

        // The game's event for any change to a building's record (BuildingHelper.RentBuilding raises it for a rent and a purchase; BizMan
        // raises it each time a business view or the Schedule tab is left). Counted for what is read from the city's businesses (InCity);
        // and only a warehouse's asks for the warehouses to be read again, on the next second, once however many came.
        private void OnRegistrationChange(Address address)
        {
            using var timed = BizPaceWatch.Time(BizChange);   // a step of BizMan closing a business or leaving a tab (BizPace)
            _registrationStamp++;
            if (InfraGame.IsWarehouse(address))
            {
                _warehousesDirty = true;
            }
        }

        /// <summary>Each second, whatever the sector does: the handler of the game's registration change event is on it (the game empties the event at each load).</summary>
        private void KeepRegistrationHandler()
        {
            EventHold.Keep(ref GlobalEvents.onBuildingRegistrationChange, _onRegChange, ref _regChangeSeen);
        }

        /// <summary>
        /// Each second while the sector runs: the warehouses read again after a change to a building's record, and one waiting
        /// question asked when the game's box is free. Otherwise a flag and a count.
        /// </summary>
        private void KeepWarehouses()
        {
            if (_warehousesDirty && _infra != null)
            {
                _warehousesDirty = false;
                using var timed = BizPaceWatch.Time(BizWarehouses);   // what a warehouse's change leaves for the next tick (BizPace)
                ReadInfra();
                ChangedTech();
            }
            if (_offers.Count > 0 && _techApp != null && !GameConfirm.IsOpen && !LoadScene.isLoading)
            {
                string place = _offers[0];
                _offers.RemoveAt(0);
                AskCentre(place);
            }
        }

        /// <summary>
        /// The question when a warehouse is taken: set it up as a data centre? Yes opens the Infra tab's fit-out of that warehouse
        /// (the tier, the racks it has room for, the cost and the Fit out button), the same page and the same <see cref="FitOut"/>
        /// as from the warehouse's row. Not asked when it could not be fitted out. False when no question was put.
        /// </summary>
        private bool AskCentre(string place)
        {
            BuildingRegistration reg = TalentGame.Find(place);
            if (reg == null || _infra == null || InfraRules.FitBlock(_infra.Centres.Count, _infra.CentreAt(place) != null) != InfraRules.FitFree)
            {
                Logger?.Info("Tech: the warehouse at " + place + " is not asked about as a data centre: "
                             + (reg == null ? "no longer the player's" : "it cannot be fitted out now") + ".");
                return false;
            }
            int sqm = InfraGame.Sqm(reg);
            string name = TalentGame.NameOf(reg);
            bool asked = GameConfirm.TryShow("reallife_infra_offer_title".Localize(new { name }), "reallife_infra_offer_body".Localize(new
            {
                name, sqm = sqm.ToString(), racks = (sqm / InfraCatalogue.SqmPerRack).ToString(), tier = TechText.InfraTier(OfferTier),
                cost = TechText.Cents(Level(InfraRules.FitCost(sqm, OfferTier, BuyScale))), supply = SupplyWords(reg)
            }), () => OpenTech(TabInfra, TechApp.FitRow + place), null, "reallife_infra_offer_yes", "reallife_infra_offer_no", false, false);
            Logger?.Info("Tech: the warehouse " + name + " (" + sqm + " square metres) was taken; asked whether to set it up as a data centre: "
                         + (asked ? "shown" : "the game has no question box") + ".");
            return asked;
        }

        private const int OfferTier = 1;   // the question quotes tier II, the Infra tab's own first choice

        /// <summary>What the city does not give a warehouse yet, in words, or empty: the same three the Infra tab names.</summary>
        internal static string SupplyWords(BuildingRegistration reg)
        {
            int missing = InfraRules.SupplyMissing(TechBridges.SuppliedAt(reg, 0), TechBridges.SuppliedAt(reg, 1), TechBridges.FastEnough(reg, InfraCatalogue.NetNeeded));
            if (missing == 0)
            {
                return string.Empty;
            }
            var words = new System.Text.StringBuilder(64);
            for (int i = 0; i < SupplyKeys.Length; i++)
            {
                if ((missing & (1 << i)) != 0)
                {
                    words.Append(words.Length > 0 ? ", " : string.Empty).Append(TechText.Fill(SupplyKeys[i], "mbps", InfraCatalogue.NetNeeded.ToString()));
                }
            }
            return " " + TechText.Fill("reallife_infra_supply_missing", "what", words.ToString());
        }

        private static readonly string[] SupplyKeys = { "reallife_infra_supply_power", "reallife_infra_supply_water", "reallife_infra_supply_net" };

        /// <summary>
        /// Test: the first warehouse of the player's that is no data centre is taken again, as if just rented: the same look puts it
        /// in line and the same question is put. PASS when it is asked about.
        /// </summary>
        public void TestCentreOffer()
        {
            if (_broken || !_firmsOn || _infra == null || Save == null)
            {
                Notifications.ShowError("reallife_infra_test_offer_off");
                return;
            }
            if (!Settings.TechInfraOffer)
            {
                Notifications.ShowError("reallife_infra_test_offer_option");
                return;
            }
            ReadInfra();
            string place = null;
            for (int i = 0; i < _warehousePlaces.Count && place == null; i++)
            {
                place = _infra.CentreAt(_warehousePlaces[i]) == null ? _warehousePlaces[i] : null;
            }
            if (place == null)
            {
                Notifications.ShowError("reallife_infra_test_offer_none");
                return;
            }
            _knownWarehouses.Remove(place);   // as before it was the player's
            _offers.Clear();
            NoteTaken();
            bool queued = _offers.Count == 1 && _offers[0] == place;
            _offers.Clear();
            bool asked = queued && AskCentre(place);
            bool ok = queued && asked && _knownWarehouses.Contains(place);
            Logger?.Info("Tech check (a warehouse taken, at " + place + "): put in line " + queued + ", the question shown " + asked + ", known afterwards so asked once: "
                         + (ok ? "PASS" : "FAIL"));
            Notifications.Show(ok ? NotificationType.Success : NotificationType.Error, ok ? "reallife_infra_test_offer_pass" : "reallife_infra_test_offer_fail", null, 10f);
        }

        /// <summary>The end game's share today, 0 with its option off; an older save comes to it over <see cref="EndScaleRules.PhaseDays"/>.</summary>
        internal int ScaleNow()
        {
            if (_infra == null || Save == null)
            {
                return 0;
            }
            int today = Save.Day, before = _infra.ScaleFrom;
            _infra.ScaleFrom = EndScaleRules.From(Settings.EndScale, before, today, _infra.Centres.Count > 0 || _infra.Cloud.Open);
            if (EndScaleRules.Begins(before, _infra.ScaleFrom, today))
            {
                TellTech(NotificationType.Info, "reallife_endscale_note_phase", Data("what", TechText.T("reallife_endscale_what_infra"), "days", EndScaleRules.PhaseDays.ToString()),
                    TabInfra, null);
                Logger?.Info("Tech: the end game's scale begins to come in for the data centres and the cloud on day " + today + ", over " + EndScaleRules.PhaseDays + " days.");
            }
            return EndScaleRules.Share(Settings.EndScale, _infra.ScaleFrom, today);
        }

        /// <summary>Test: the data centres and the cloud start coming to scale today, or are at it at once. False with none.</summary>
        internal bool TestScale(bool full)
        {
            if (_infra == null || Save == null || (_infra.Centres.Count == 0 && !_infra.Cloud.Open))
            {
                return false;
            }
            _infra.ScaleFrom = full ? Save.Day - EndScaleRules.PhaseDays : EndScaleRules.Unset;
            ScaleNow();
            ChangedTech();
            return true;
        }

        /// <summary>Charges what the scale adds as far as the cash goes; the rest is owed, and crews leave in the share unpaid.</summary>
        private void Settle(int dated)
        {
            long room = VentureGame.Cash, due = _infra.Owed + _opsDue, paid = 0;
            int count = Math.Min(_infra.Centres.Count, InfraCatalogue.CentresMost);
            for (int i = 0; i < count * 3; i++)
            {
                due += _due[i];
            }
            if (due <= 0)
            {
                return;
            }
            DataCentre home = _infra.Centres.Count > 0 ? _infra.Centres[0] : null;
            BuildingRegistration at = home != null ? TalentGame.Find(home.Place) : null;
            long owed = EndScaleRules.Take(ref room, _infra.Owed);
            FirmsGame.Cost(owed, InfraGame.UpkeepKey, at, home != null ? home.Name : string.Empty, dated);
            paid += owed;
            for (int i = 0; i < count; i++)
            {
                DataCentre d = _infra.Centres[i];
                BuildingRegistration reg = TalentGame.Find(d.Place);
                for (int k = 0; k < 3; k++)
                {
                    long part = EndScaleRules.Take(ref room, _due[i * 3 + k]);
                    FirmsGame.Cost(part, k == 0 ? InfraGame.PowerKey : k == 1 ? InfraGame.UpkeepKey : InfraGame.CrewsKey, reg, d.Name, dated);
                    paid += part;
                }
            }
            long ops = EndScaleRules.Take(ref room, _opsDue);
            FirmsGame.Cost(ops, InfraGame.CrewsKey, at, _infra.Cloud.Name, dated);
            paid += ops;
            bool was = _infra.Owed > 0;
            _infra.Owed = due - paid;
            int unpaid = EndScaleRules.Unpaid(due, paid);
            if (unpaid > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    InfraRules.Leave(_infra.Centres[i], unpaid);
                }
                _infra.Cloud.Ops = EndScaleRules.Leave(_infra.Cloud.Ops, unpaid);
                if (!was)
                {
                    TellTech(NotificationType.Warning, "reallife_endscale_note_owed", Data("what", TechText.T("reallife_endscale_what_infra"), "owed", TechText.Cents(_infra.Owed)),
                        TabInfra, null);
                }
            }
            Array.Clear(_due, 0, _due.Length);
        }

        /// <summary>The share of the scale what is bought is priced at: all of it while its option is on.</summary>
        internal static int BuyScale => EndScaleRules.Buying(Settings.EndScale);

        /// <summary>The cloud is selling to the player's own firms today: open, licensed and with a data centre up.</summary>
        private bool OwnCloud(int day)
        {
            if (_infra == null || !_infra.Cloud.Open || day > _infra.Cloud.LicenceUntil)
            {
                return false;
            }
            for (int i = 0; i < _infra.Centres.Count; i++)
            {
                if (!_infra.Centres[i].Down(day) && InfraRules.Units(_infra.Centres[i]) > 0)
                {
                    return true;
                }
            }
            return false;
        }

        private void InfraDay(int day)
        {
            if (_infra.LastDay >= day)
            {
                return;
            }
            _infra.LastDay = day;
            ReadInfra();
            int cycle = HiringGame.Cycle, level = Prices.Level, outages = 0, share = ScaleNow();
            // the city's firms' racks at the centres' share, or the old 40
            int wanted = _sectorOn ? SectorRules.RacksToLet(_sector, _infra, cycle, share) : InfraRules.ColoWanted(cycle, share), let = 0;
            int capacity = 0, gpu = 0;
            for (int i = 0; i < _infra.Centres.Count; i++)
            {
                let += _infra.Centres[i].Colo;
            }
            for (int i = 0; i < _infra.Centres.Count; i++)
            {
                DataCentre d = _infra.Centres[i];
                BuildingRegistration reg = TalentGame.Find(d.Place);
                var r = new CentreDay();
                InfraRules.Hire(d, share);
                int cover = InfraRules.Cover(d, share);
                if (InfraRules.Outage(_infra.Seed, d, day, cover) && !Spared(d, day))
                {
                    d.DownUntil = day + 1;
                    d.Outages++;
                    outages++;
                    r.Outage = true;
                    TellTech(NotificationType.Warning, d.Power && d.Net ? "reallife_infra_note_outage" : "reallife_infra_note_outage_supply", Data("name", d.Name),
                        TabInfra, TechApp.CentreRow + d.Place);
                }
                // racks are let towards what the city wants, a rack a day; some leave
                int free = Math.Max(0, d.Racks - d.Colo);
                if (!r.Outage && let < wanted && free > d.Racks / 2)
                {
                    d.Colo++;
                    let++;
                }
                else if (d.Colo > 0 && (let > wanted || TechRandom.Mille(_infra.Seed, i, day, 9) < InfraCatalogue.ColoChurn / FirmsCatalogue.MonthDays + (r.Outage ? 300 : 0)))
                {
                    d.Colo--;
                    let--;
                }
                r.Takings = r.Outage ? 0 : InfraRules.ColoDay(d, share) * level / 1000;
                r.Power = Utility(0, PowerDrawn(d, day)) * (_sectorOn ? SectorRules.PowerFactor(_sector, day) : 1000) / 1000;   // a spike's tariff unless its price was fixed at the desk
                r.Water = Utility(1, InfraRules.Water(d));
                r.WriteDown = InfraRules.WriteDown(d);
                d.Book -= r.WriteDown;
                if (!r.Outage)
                {
                    int working = EndScaleRules.Working(cover);
                    capacity += (int)((long)InfraRules.Units(d, share) * working / 1000);
                    gpu += (int)((long)InfraRules.GpuUnits(d, share) * working / 1000 * (_sectorOn ? SectorRules.GpuWorking(_sector, day) : 1000) / 1000);
                }
                int dated = day - 1;
                FirmsGame.Takings(r.Takings, reg, d.Name, dated);
                FirmsGame.Cost(r.Power, InfraGame.PowerKey, reg, d.Name, dated);
                FirmsGame.Cost(r.Water, InfraGame.WaterKey, reg, d.Name, dated);
                if (i < InfraCatalogue.CentresMost)   // charged by Settle once the day's takings are in
                {
                    _due[i * 3] = Math.Max(0, Utility(0, InfraRules.Power(d, share)) - r.Power);
                    _due[i * 3 + 1] = InfraRules.Upkeep(d, share) * level / 1000;
                    _due[i * 3 + 2] = InfraRules.Crews(d) * level / 1000;
                }
                InfraGame.WriteDown(r.WriteDown * level / 1000);
                _coloNotes.Clear();
                ColoRules.Sync(_infra, d, day, _coloNotes);
                ColoRules.Turn(_infra, d, day, InfraRules.Uptime(d, day, d.Fitted), _coloNotes);
                TellColo(d);
                InfraRules.MarkDay(d, day, r.Outage || !d.Power || !d.Net);   // the 90 day ring the page's uptime reads
                InfraRules.Roll(d, day, r.Takings);
            }
            _opsDue = 0;
            Cloud(day, cycle, capacity, gpu, outages, share);
            Settle(day - 1);
            TechBridges.Books?.Invoke(day - 1);
            _ownHosting = 0;
        }

        private readonly List<ColoNote> _coloNotes = new List<ColoNote>(4);

        // What happened to a hall's named contracts today: an offer from a rival hall, a renewal, a client lost to a rival or gone.
        private void TellColo(DataCentre d)
        {
            for (int i = 0; i < _coloNotes.Count; i++)
            {
                ColoNote n = _coloNotes[i];
                string rival = n.Rival >= 0 ? HiringCatalogue.RivalFirms[n.Rival] : string.Empty;
                string key = n.Kind == ColoNote.Offer ? "reallife_infra_note_colo_offer" : n.Kind == ColoNote.Renewed ? "reallife_infra_note_colo_renewed"
                    : n.Kind == ColoNote.Lost ? "reallife_infra_note_colo_lost" : n.Kind == ColoNote.Moved ? "reallife_infra_note_colo_moved" : "reallife_infra_note_colo_left";
                TellTech(n.Kind == ColoNote.Renewed ? NotificationType.Success : NotificationType.Warning, key,
                    Data("client", ColoRules.NameOf(n.Client), "racks", n.Racks.ToString(), "name", d.Name, "rival", rival), TabInfra, TechApp.CentreRow + d.Place);
            }
        }

        // A data centre's power a day, thousandths of a kWh: its racks', the AI racks' cut while they are throttled for a spike.
        private long PowerDrawn(DataCentre d, int day)
        {
            long kwh = InfraRules.Power(d);
            if (_sectorOn && SectorRules.GpuWorking(_sector, day) < 1000)
            {
                kwh -= (long)d.GpuRacks * InfraCatalogue.GpuRackKw * 24 * 1000 * SectorCatalogue.ThrottleCut / 1000;
            }
            return Math.Max(0L, kwh);
        }

        // An outage a data centre's post-mortem keeps from happening (seeded by the place and the day); none without the sector.
        private bool Spared(DataCentre d, int day)
        {
            return _sectorOn && SectorRules.OutageFactor(_sector, day) < 1000
                   && TechRandom.Mille(_infra.Seed, TechRandom.Of(d.Place), day, 97) >= SectorRules.OutageFactor(_sector, day);
        }

        // A utility's day at the tariff of the city's utilities (power 0, water 1), cents at today's prices.
        private static long Utility(int service, long thousandths)
        {
            return TechBridges.UtilityCentsAt(service, thousandths, thousandths * (service == 0 ? 15 : 200) / 1000 * Prices.Level / 1000);
        }

        // The cloud's day: the AI labs' training and running compute first, the player's own firms, then the city.
        private void Cloud(int day, int cycle, int capacity, int gpu, int outages, int share)
        {
            Cloud c = _infra.Cloud;
            int level = Prices.Level;
            bool open = c.Open && day <= c.LicenceUntil;
            // short of operations people at the scale, the cloud sells less of what it has
            int ops = open ? InfraRules.OpsNeed((long)capacity + gpu, share) : 0;
            c.Ops = EndScaleRules.Hire(c.Ops, ops, InfraCatalogue.CrewPace);
            int working = EndScaleRules.Working(EndScaleRules.Cover(c.Ops, ops));
            capacity = (int)((long)capacity * working / 1000);
            gpu = (int)((long)gpu * working / 1000);
            // the AI labs train and run their models on the player's own AI racks first, a cloud or not, then on rented accelerators, by the one
            // rule their pages and the desk's training runs read too (InfraRules.ModelsDay): a model's training past what it may rent is kept for
            // it on the racks, the rest of the racks go in the products' order, and its customers' use is always served
            IList<Product> products = _firmsOn ? RunningProducts() : null;   // a firm held for want of a reading of its business trains and pays for nothing meanwhile
            long left = InfraRules.ModelsDay(products, Math.Max(0, gpu), _cloudDay);
            InfraRules.Train(products, _cloudDay);
            for (int i = 0; products != null && i < products.Count && i < _cloudDay.Count; i++)
            {
                Product p = products[i];
                long cost = InfraRules.RentCost(_cloudDay[i].Bought) * level / 1000;
                if (InfraRules.Trains(p) && cost > 0)
                {
                    FirmPlace lab = FirmOf(p.Place);
                    FirmsGame.Cost(cost, InfraGame.ComputeKey, lab != null ? lab.Reg : null, lab != null ? lab.File.Name : p.Name, day - 1);
                }
            }
            gpu = (int)Math.Min(int.MaxValue, left);   // what the labs left, for the cloud to sell
            if (!open)
            {
                c.Sold = c.GpuSold = c.Own = 0;
                if (c.Open && day == c.LicenceUntil + 1)
                {
                    TellTech(NotificationType.Warning, "reallife_infra_note_licence", Data("name", c.Name), TabInfra, TechApp.CloudRow);
                }
                return;
            }
            int ownUnits = (int)Math.Min(capacity, _ownHosting * 1000 / Math.Max(1, (long)InfraCatalogue.UnitDay * InfraCatalogue.OwnHostingShare / 1000 * level));
            int regions = share > 0 ? InfraRules.Regions(_infra.Centres) : 0;
            long market = _sectorOn ? SectorRules.CloudMarket(_sector, false, cycle, share, c.Hyper, InfraRules.Regions(_infra.Centres)) : 0;
            int city = _sectorOn ? SectorRules.CloudDemand(c, market, Math.Max(0, capacity - ownUnits)) : InfraRules.CityDemand(c, cycle, Math.Max(0, capacity - ownUnits), false, share, regions);
            // the city's firms' and labs' compute at the cloud's price and name, or the old demand with the rivals'
            // fixed half
            int cityGpu = _sectorOn
                ? SectorRules.CloudDemand(c, SectorRules.CloudMarket(_sector, true, cycle, share, c.Hyper, InfraRules.Regions(_infra.Centres)), Math.Max(0, gpu))
                : InfraRules.CityDemand(c, cycle, Math.Max(0, gpu), true, share, regions);
            long takings = InfraRules.Takings(c, city, cityGpu) * level / 1000 + _ownHosting;
            c.Sold = city + ownUnits;
            c.GpuSold = cityGpu;
            c.Own = ownUnits;
            DataCentre home = _infra.Centres.Count > 0 ? _infra.Centres[0] : null;
            BuildingRegistration at = home != null ? TalentGame.Find(home.Place) : null;
            FirmsGame.Takings(takings, at, c.Name, day - 1);
            InfraRules.RollCloud(home, day, takings);   // the home centre's thirty days hold what the books at its address hold
            _opsDue = (long)c.Ops * InfraCatalogue.OpsWage * level / 1000;
            InfraRules.Reputation(c, outages);
            if (outages > 0 && c.Sold > 0)
            {
                Story("reallife_tech_news_cloud_down", "name", c.Name);
                TechBridges.Fame?.Invoke(0, -1);
            }
            if (InfraRules.PriceWar(c, city, day, _sectorOn ? Math.Max(1L, market) : InfraRules.WarMarket(c, share, regions)))
            {
                TechBridges.Stock?.Invoke(107, -30);
                Story("reallife_tech_news_price_war", "name", c.Name);
                TellTech(NotificationType.Info, "reallife_infra_note_price_war", Data("name", c.Name, "price", TechText.Mille(c.RivalPrice)), TabInfra, TechApp.CloudRow);
            }
            if (!c.Hyper && HyperNeeds() == 0)
            {
                c.Hyper = true;
                Story("reallife_tech_news_hyperscaler", "name", c.Name);
                TechBridges.Stock?.Invoke(107, -60);
                TechBridges.Stock?.Invoke(106, -30);
                TechBridges.Stock?.Invoke(112, -30);
                TellTech(NotificationType.Success, "reallife_infra_note_hyper", Data("name", c.Name), TabInfra, TechApp.CloudRow);
            }
        }

        /// <summary>The site reliability and DevOps people across the player's tech firms and data centres.</summary>
        internal int Engineers()
        {
            int n = 0;
            for (int i = 0; i < _people.Count; i++)
            {
                int r = _people[i].File.Role;
                n += r == TalentCatalogue.Sre || r == TalentCatalogue.DevOps ? 1 : 0;
            }
            return n;
        }

        /// <summary>A chief technology officer and two staff-level or principal infrastructure people among the player's professionals.</summary>
        internal bool Chiefs()
        {
            bool cto = false;
            int staff = 0;
            for (int i = 0; i < _people.Count; i++)
            {
                Profile p = _people[i].File;
                cto |= p.Role == TalentCatalogue.Cto;
                staff += p.Def.Family == Family.Infrastructure && p.Level >= InfraCatalogue.HyperStaffLevel ? 1 : 0;
            }
            return InfraRules.HasChiefs(cto, staff);
        }

        internal int CloudNeeds() => InfraRules.CloudNeeds(_infra.Centres, Engineers(), VentureGame.Cash * 1000 / Math.Max(1, Prices.Level), NetAll(), BuyScale);

        internal int HyperNeeds() => InfraRules.HyperNeeds(_infra.Centres, Chiefs(), VentureGame.Cash * 1000 / Math.Max(1, Prices.Level), BuyScale);

        private bool NetAll()
        {
            if (_infra.Centres.Count == 0)
            {
                return false;
            }
            for (int i = 0; i < _infra.Centres.Count; i++)
            {
                if (!_infra.Centres[i].Net)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>A warehouse fitted out as a data centre at a tier, paid now. False if the cash does not cover it.</summary>
        internal bool FitOut(string place, int tier)
        {
            BuildingRegistration reg = TalentGame.Find(place);
            if (reg == null || _infra == null || Save == null)
            {
                return false;
            }
            int block = InfraRules.FitBlock(_infra.Centres.Count, _infra.CentreAt(place) != null);
            if (block != InfraRules.FitFree)
            {
                Notifications.ShowError(block == InfraRules.FitAlready ? "reallife_infra_fit_already" : "reallife_infra_fit_most");
                return false;
            }
            int sqm = InfraGame.Sqm(reg);
            long cost = InfraRules.FitCost(sqm, tier, BuyScale) * Prices.Level / 1000;
            if (!InfraGame.Pay(cost, InfraGame.FitKey, reg, TalentGame.NameOf(reg), false))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            _infra.Centres.Add(new DataCentre
            {
                Place = place, District = InfraGame.District(reg), Tier = TalentCatalogue.Clamp(tier, 0, InfraCatalogue.Tiers - 1), Sqm = sqm, Fitted = Save.Day
            });
            ReadInfra();
            ChangedTech();
            return true;
        }

        internal bool Upgrade(string place, int tier)
        {
            DataCentre d = CentreOf(place);
            BuildingRegistration reg = TalentGame.Find(place);
            if (d == null || reg == null || tier <= d.Tier || tier >= InfraCatalogue.Tiers)
            {
                return false;
            }
            long cost = InfraRules.UpgradeCost(d.Sqm, d.Tier, tier, BuyScale) * Prices.Level / 1000;
            if (!InfraGame.Pay(cost, InfraGame.FitKey, reg, d.Name, false))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            d.Tier = tier;
            ChangedTech();
            return true;
        }

        /// <summary>The words of the question put before a data centre is closed, with what the closing comes to: false when the centre is not one of the player's.</summary>
        internal bool CloseAsk(string place, out string title, out string body)
        {
            title = body = string.Empty;
            DataCentre d = CentreOf(place);
            if (d == null || _infra == null || Save == null)
            {
                return false;
            }
            CentreClose q = InfraClose.Quote(_infra, d, Save.Day, InfraGame.SellingMillis());
            title = TechText.Fill("reallife_infra_close_title", "name", d.Name);
            body = TechText.Fill("reallife_infra_close_body", "name", d.Name, "racks", q.Racks.ToString(), "salvage", TechText.Cents(Level(q.Salvage)), "contracts", q.Contracts.ToString(),
                "penalty", TechText.Cents(Level(q.Penalty)), "staff", d.Technicians.ToString());
            if (_infra.Cloud.Open && _infra.Centres.Count == 1)
            {
                body += " " + TechText.T("reallife_infra_close_cloud", "cloud", _infra.Cloud.Name);
            }
            return true;
        }

        /// <summary>
        /// A data centre closed: its racks sold back at the game's selling multiplier on their value in the books, its colocation contracts ended with their clients paid for the early end,
        /// its leased line cancelled, and the centre struck off, so its power, water, upkeep and crews are no longer booked. The warehouse stays the player's as the game has it, and so do
        /// the people on its payroll. False, with the reason said, when the cash cannot pay the clients.
        /// </summary>
        internal bool CloseCentre(string place)
        {
            DataCentre d = CentreOf(place);
            BuildingRegistration reg = TalentGame.Find(place);
            if (d == null || reg == null || _infra == null || Save == null)
            {
                return false;
            }
            CentreClose q = InfraClose.Quote(_infra, d, Save.Day, InfraGame.SellingMillis());
            long salvage = Level(q.Salvage), penalty = Level(q.Penalty);
            if (VentureGame.Cash + salvage < penalty)
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            string name = d.Name;
            VentureGame.Give(salvage, InfraGame.SaleKey, name, reg);
            InfraGame.Pay(penalty, InfraGame.EndedKey, reg, name, true);
            int ended = InfraClose.End(_infra, d);
            TechBridges.DropLine?.Invoke(reg);
            ReadInfra();
            ChangedTech();
            TellTech(NotificationType.Info, "reallife_infra_note_closed", Data("name", name, "salvage", TechText.Cents(salvage), "contracts", ended.ToString(), "penalty", TechText.Cents(penalty)),
                TabInfra, null);
            Logger?.Info("Tech: the data centre " + name + " was closed: " + q.Racks + " rack(s) sold back for " + salvage + ", " + ended + " colocation contract(s) ended with " + penalty
                         + " paid to their clients; the warehouse is the player's as before.");
            return true;
        }

        /// <summary>
        /// What a page or notice says of the leased lines the Utilities app sells this hall (the way past a full connection): pairs for <see cref="TechText.Fill"/> of the smallest
        /// and largest step's size, the racks each carries and its month's price, and the days the smallest takes to install where fibre runs. Null while the utilities have none to sell.
        /// </summary>
        internal string[] LinePairs(BuildingRegistration reg)
        {
            if (!TechBridges.LineAt(reg, 0, out TechBridges.LineQuote small) || !TechBridges.LineAt(reg, 1, out TechBridges.LineQuote large))
            {
                return null;
            }
            System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
            return new[]
            {
                "low", (small.Mbps / 1000f).ToString("0.#", inv), "high", (large.Mbps / 1000f).ToString("0.#", inv),
                "low_racks", (small.Mbps / InfraLimits.MbpsPerRack).ToString(inv), "high_racks", (large.Mbps / InfraLimits.MbpsPerRack).ToString("N0", inv),
                "from", TechText.Cents(Level(small.MonthCents)), "up_to", TechText.Cents(Level(large.MonthCents)), "days", small.Days.ToString(inv)
            };
        }

        /// <summary>Racks bought for a data centre, paid now: capital, written down over five years. At the scale they are of the new kind.</summary>
        internal bool BuyRacks(string place, int racks, bool gpu)
        {
            DataCentre d = CentreOf(place);
            BuildingRegistration reg = TalentGame.Find(place);
            if (d == null || reg == null || racks <= 0 || InfraRules.Room(d) < (gpu ? racks * 2 : racks))
            {
                return false;
            }
            // growth stops where a supply is full: the feed, the cooling plant or the connection, as the page's meters say
            int plan = TechBridges.CentreMbps(reg);
            if (InfraLimits.Fit(d, gpu, plan, out int binding) < racks)
            {
                // the connection's words carry its figures, since the player's way past it is a leased line, not a rack
                CentreLimits full = InfraLimits.Of(d, plan);
                Dictionary<string, string> words = Data("name", d.Name, "use", full.NetUse.ToString(), "cap", full.NetCap.ToString(), "per", InfraLimits.MbpsPerRack.ToString(),
                    "gpu", InfraLimits.MbpsPerGpuRack.ToString());
                string[] line = LinePairs(reg);
                for (int i = 0; line != null && i + 1 < line.Length; i += 2)
                {
                    words[line[i]] = line[i + 1];
                }
                TellTech(NotificationType.Warning, binding == InfraLimits.Power ? "reallife_infra_note_limit_power" : binding == InfraLimits.Cooling ? "reallife_infra_note_limit_cooling"
                    : line != null ? "reallife_infra_note_limit_line" : "reallife_infra_note_limit_bandwidth", words, TabInfra, TechApp.CentreRow + place);
                return false;
            }
            int share = BuyScale;
            long cost = racks * InfraRules.RackPrice(gpu, share) * Prices.Level / 1000;
            if (!InfraGame.Pay(cost, InfraGame.RacksKey, reg, d.Name, false))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            InfraRules.Buy(d, racks, gpu, share);
            ChangedTech();
            return true;
        }

        /// <summary>Racks of the old kind replaced at the new price, servers first. False with none left, no scale or too little cash.</summary>
        internal bool ReplaceRacks(string place)
        {
            DataCentre d = CentreOf(place);
            BuildingRegistration reg = TalentGame.Find(place);
            int share = BuyScale;
            if (d == null || reg == null || share <= 0 || d.Legacy + d.LegacyGpu == 0)
            {
                return false;
            }
            bool gpu = d.Legacy == 0;
            int racks = gpu ? 1 : Math.Min(d.Legacy, InfraRules.RacksStep(share));
            long cost = racks * InfraRules.RackPrice(gpu, share) * Prices.Level / 1000;
            if (!InfraGame.Pay(cost, InfraGame.RacksKey, reg, d.Name, false))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            InfraRules.Replace(d, racks, gpu, share);
            ChangedTech();
            return true;
        }

        /// <summary>The cloud launched: its licence paid for a year, its name the player's. False with something still missing.</summary>
        internal bool LaunchCloud(string name)
        {
            if (_infra == null || Save == null || _infra.Cloud.Open || CloudNeeds() != 0)
            {
                return false;
            }
            DataCentre home = _infra.Centres[0];
            if (!InfraGame.Pay(Level(InfraRules.Licence(BuyScale)), InfraGame.LicenceKey, TalentGame.Find(home.Place), name, true))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            Cloud c = _infra.Cloud;
            c.Open = true;
            c.Name = string.IsNullOrEmpty(name) ? TechText.T("reallife_infra_cloud_default") : name;
            c.Launched = Save.Day;
            c.LicenceUntil = Save.Day + GameCalendar.DaysPerYear;
            Story("reallife_tech_news_cloud", "name", c.Name);
            TechBridges.Stock?.Invoke(107, -20);
            ChangedTech();
            return true;
        }

        internal bool RenewLicence()
        {
            Cloud c = _infra != null ? _infra.Cloud : null;
            if (c == null || !c.Open || _infra.Centres.Count == 0)
            {
                return false;
            }
            if (!InfraGame.Pay(Level(InfraRules.Licence(BuyScale)), InfraGame.LicenceKey, TalentGame.Find(_infra.Centres[0].Place), c.Name, true))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            c.LicenceUntil = Math.Max(c.LicenceUntil, Save.Day) + GameCalendar.DaysPerYear;
            ChangedTech();
            return true;
        }

        internal void SetCloudPrice(int thousandths)
        {
            if (_infra != null && _infra.Cloud.Open)
            {
                _infra.Cloud.Price = TalentCatalogue.Clamp(thousandths, 500, 2000);
                ChangedTech();
            }
        }

        /// <summary>
        /// A model's training level, set from its page: down freely, up to the highest its compute covers (<see cref="TrainingMost"/>), by
        /// <see cref="InfraRules.TrainSet"/>. A level set before racks were sold stays until it is lowered; the day then trains it on what the compute gives.
        /// </summary>
        internal void SetTraining(int product, int level)
        {
            Product p = _firmsOn ? _firmsFile.ProductOf(product) : null;
            if (p != null && p.K == ProductKind.Model)
            {
                p.Train = InfraRules.TrainSet(level, p.Train, TrainingMost(p));
                ChangedTech();
            }
        }

        /// <summary>
        /// An AI model's training as its page shows it (<see cref="TrainingViews.Look"/>): the day's own rule (<see cref="InfraRules.ModelsDay"/>)
        /// with the player's AI racks at full work, at each level it could be set to, and what an AI rack bought today gives. COST: a pass over the
        /// data centres and two over the products for each level, when a page is written.
        /// </summary>
        internal TrainingLook Training(Product p)
        {
            IList<Product> products = _firmsOn ? _firmsFile.Products : null;
            return TrainingViews.Look(products, products != null && p != null ? products.IndexOf(p) : -1, OwnRacks(), InfraRules.GpuRackUnits(BuyScale), _modelsDay);
        }

        // The highest training level a model may be set to: the most its part past what it may rent can take of the racks without another's (ModelCompute.Keep).
        private int TrainingMost(Product p)
        {
            int index = _firmsOn ? _firmsFile.Products.IndexOf(p) : -1;
            if (index < 0)
            {
                return InfraRules.TrainMost(0);
            }
            InfraRules.ModelsDay(_firmsFile.Products, OwnRacks(), _modelsDay);
            return InfraRules.TrainMost(_modelsDay[index].Keep);
        }

        /// <summary>
        /// The AI compute the player's AI racks give a day at full work (no outage, the crews full), at today's share of the end game's scale:
        /// what a model's page, its highest level and a training run at the desk are reckoned on. COST: a pass over the data centres.
        /// </summary>
        private long OwnRacks()
        {
            int share = _infra != null && Save != null ? EndScaleRules.Share(Settings.EndScale, _infra.ScaleFrom, Save.Day) : 0;
            return _infra != null ? InfraRules.GpuOwned(_infra.Centres, share) : 0;
        }

        /// <summary>
        /// The cloud page's line on the AI racks (<see cref="TrainingViews.Racks"/>): what the player's own models take of them a day at full work
        /// by the day's own rule, and the AI compute the cloud sold yesterday; null with no AI racks or no model on them. COST: a pass over the
        /// data centres and two over the products, when the page is written.
        /// </summary>
        internal ViewLine RacksLine()
        {
            long racks = OwnRacks();
            InfraRules.ModelsDay(_firmsOn ? _firmsFile.Products : null, racks, _modelsDay);
            return TrainingViews.Racks(racks, _modelsDay, _infra != null ? _infra.Cloud.GpuSold : 0);
        }

        /// <summary>How many steps of the way up the screens show: the firms' own three, and the data centres, cloud, hyperscaler and AI model once the infrastructure part is there.</summary>
        internal int PathShown => _infra == null ? 3 : TechPathViews.Steps;

        /// <summary>
        /// What the way up reads of the player's business today, for <see cref="TechPathViews.Build"/>: counted from the firms, the data centres, the people and the cash by the same
        /// rules the day judges the steps by (the firms' recurring revenue, <see cref="InfraRules.CloudNeeds"/>, <see cref="InfraRules.HyperNeeds"/>). COST: a pass over the firms, the
        /// products, the data centres and the people, once when the Firms tab is drawn.
        /// </summary>
        internal PathFacts PathNow()
        {
            var f = new PathFacts { Share = BuyScale };
            for (int i = 0; i < _firms.Count; i++)
            {
                f.Firms += _firms[i].File.Kind <= (int)FirmKind.AiLab ? 1 : 0;
                f.People += _firms[i].People;
                f.Monthly += _firmsFile != null ? FirmsRules.Arr(_firmsFile, _firms[i].File.Place) / 12 : 0;
            }
            for (int i = 0; _firmsFile != null && i < _firmsFile.Products.Count; i++)
            {
                f.LiveProducts += _firmsFile.Products[i].Live ? 1 : 0;
                f.Models += _firmsFile.Products[i].K == ProductKind.Model && _firmsFile.Products[i].Live ? 1 : 0;
            }
            if (_infra == null)
            {
                return f;
            }
            var districts = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < _infra.Centres.Count; i++)
            {
                DataCentre c = _infra.Centres[i];
                f.Centres++;
                f.Racks += c.Racks;
                f.RacksAll += c.Racks + c.GpuRacks;
                f.TierTwo += c.Tier >= InfraCatalogue.CloudTierLeast ? 1 : 0;
                f.Net += c.Net ? 1 : 0;
                if (c.Racks + c.GpuRacks > 0 && c.District.Length > 0)
                {
                    districts.Add(c.District);
                }
            }
            f.Districts = districts.Count;
            f.Engineers = Engineers();
            for (int i = 0; i < _people.Count; i++)
            {
                Profile p = _people[i].File;
                f.Cto |= p.Role == TalentCatalogue.Cto;
                f.StaffInfra += p.Def.Family == Family.Infrastructure && p.Level >= InfraCatalogue.HyperStaffLevel ? 1 : 0;
            }
            f.Cash = VentureGame.Cash * 1000 / Math.Max(1, Prices.Level);
            f.CloudOpen = _infra.Cloud.Open;
            f.Hyper = _infra.Cloud.Hyper;
            return f;
        }

        private static readonly string[] CloudNeedKeys =
        {
            "reallife_infra_need_racks", "reallife_infra_need_tier", "reallife_infra_need_engineers", "reallife_infra_need_cash", "reallife_infra_need_net"
        };

        private static readonly string[] HyperNeedKeys =
        {
            "reallife_infra_need_regions", "reallife_infra_need_hyper_racks", "reallife_infra_need_chiefs", "reallife_infra_need_hyper_cash"
        };

        /// <summary>What a step still needs, in words; <paramref name="bits"/> from <see cref="CloudNeeds"/> or <see cref="HyperNeeds"/>.</summary>
        internal string Needs(int bits, bool cloud)
        {
            var words = new System.Text.StringBuilder(96);
            int share = BuyScale;
            string[] keys = cloud ? CloudNeedKeys : HyperNeedKeys;
            for (int i = 0; i < keys.Length; i++)
            {
                if ((bits & (1 << i)) != 0)
                {
                    words.Append(words.Length > 0 ? ", " : string.Empty).Append(TechText.Fill(keys[i],
                        "racks", (cloud ? InfraRules.CloudRacksLeast(share) : InfraRules.HyperRacks(share)).ToString(),
                        "engineers", InfraCatalogue.CloudEngineersLeast.ToString(),
                        "cash", TechText.Cents(Level(cloud ? InfraRules.CloudCashLeast(share) : InfraRules.HyperCash(share))),
                        "regions", InfraCatalogue.HyperRegions.ToString(), "mbps", InfraCatalogue.NetNeeded.ToString()));
                }
            }
            return TechText.T("reallife_tech_path_needs", "what", words.ToString());
        }
    }
}

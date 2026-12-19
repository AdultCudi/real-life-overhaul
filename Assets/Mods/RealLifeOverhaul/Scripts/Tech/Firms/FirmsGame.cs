using System;
using System.Collections.Generic;
using BAModAPI;
using BigAmbitions.Characters.Skills;
using BigAmbitions.DayNightCycle;
using BigAmbitions.Items;
using Helpers;
using Localizor;
using Streets;
using UI.Guiders;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the firms part reads from or does to the game: the player's tech businesses, clients, rivals and working facts,
    /// and money as dated transactions at the firm, the relief an extra deductible expense with no money moving.
    /// </summary>
    internal static class FirmsGame
    {
        /// <summary>Owner deduction labels whose mixed costs have no single portable recurrence rule.</summary>
        internal static string[] CompanionUnclassifiedTaxLabels() => new[] { DeductKey.GetLocalization(), ReliefDeductKey.GetLocalization() };

        public const string TakingsKey = "reallife_transaction_tech_takings";
        public const string HostingKey = "reallife_transaction_tech_hosting";
        public const string SoftwareKey = "reallife_transaction_tech_software";
        public const string MarketingKey = "reallife_transaction_tech_marketing";
        public const string FineKey = "reallife_transaction_tech_data_fine";
        public const string RegisterKey = "reallife_transaction_tech_register_fee";
        public const string ServicesKey = "reallife_transaction_tech_it_services";
        public const string ReliefKey = "reallife_transaction_tech_relief";
        public const string CostRow = "reallife_books_tech_hosting";
        public const string PowerRow = "reallife_books_tech_power";
        private const string DeductKey = "reallife_tech_deduct";
        private const string ReliefDeductKey = "reallife_tech_relief_deduct";
        private const string Marketing = "ba:transactioncategory_marketing";
        public const string WebAgency = "ba:businesstype_webdevelopmentagency";
        public const string GraphicDesigner = "ba:businesstype_graphicdesigner";

        public static IModLogger Logger;

        private static GameInstance Save => SaveGameManager.Current;

        /// <summary>True for a transaction type that is the tech sector's takings (for the economy's books).</summary>
        public static bool IsTakings(string type) => type == TakingsKey || type == InfraGame.TakingsKey || type == BakeGame.BakeKey || type == PartnerGame.CostsKey || SupportGame.IsTakings(type);

        /// <summary>The row of a business's costs a transaction type of the tech sector's belongs to; null for none.</summary>
        public static string RowOf(string type) => type == HostingKey || type == SoftwareKey || type == InfraGame.ComputeKey ? CostRow
            : type == InfraGame.PowerKey || type == InfraGame.WaterKey ? PowerRow : SupportGame.RowOf(type);

        /// <summary>The firm kind of a business's type, or -1 for a business that is no tech firm.</summary>
        public static int KindOf(string type)
        {
            int k = TechTypes.KindOf(type);
            if (k >= 0)
            {
                return k;
            }
            return type == WebAgency ? (int)FirmKind.WebAgency : type == GraphicDesigner ? (int)FirmKind.Design : -1;
        }

        /// <summary>The player's businesses of the sector's types and their game office businesses. One pass over the buildings.</summary>
        public static void Firms(List<BuildingRegistration> into)
        {
            into.Clear();
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg != null && GoingPublic.Mine(reg) && reg.HasValidAddress && reg.HasEstablishedBusiness && KindOf(reg.businessTypeName) >= 0 && GameRegistrations.Found(reg))
                {
                    into.Add(reg);
                }
            }
        }

        /// <summary>What the game says of the building at a place key: whether it holds a registration, whose it is, its type. One pass over the registrations; on a day's read only.</summary>
        public static PlaceReading Reading(string place)
        {
            var r = new PlaceReading { Kind = -1 };
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg == null || !reg.HasValidAddress || TalentGame.Place(reg) != place)
                {
                    continue;
                }
                r.Registered = true;
                r.BuildingFound = GameRegistrations.Found(reg);
                r.Rented = reg.RentedByPlayer;
                r.Foreign = GoingPublic.Foreign(reg);
                r.Established = reg.HasEstablishedBusiness;
                r.Kind = KindOf(reg.businessTypeName);
                break;
            }
            return r;
        }

        public const string RefundKey = "reallife_transaction_tech_refund";

        /// <summary>The AI compute rent the bank statement still shows booked at a business from a day on, in cents (positive). The game keeps the last days of it at least.</summary>
        public static long RentSince(string place, int day)
        {
            BuildingRegistration reg = TalentGame.Find(place);
            GameInstance save = Save;
            if (reg == null || save == null || save.Transactions == null)
            {
                return 0;
            }
            long cents = 0;
            foreach (Transaction t in save.Transactions)
            {
                if (t != null && t.transactionType == InfraGame.ComputeKey && t.amount < 0f && t.timestamp.Day >= day && Equals(t.address, reg.Address))
                {
                    cents += (long)Math.Round(-t.amount * 100f);
                }
            }
            return cents;
        }

        /// <summary>Pays money back to the player, cents, as a line of its own in the bank statement.</summary>
        public static void Refund(long cents, string name)
        {
            if (cents > 0 && Save != null)
            {
                RealLifeOverhaul.Economy.BizBooks.Book(cents / 100f, Info(RefundKey, name, null), null, null, true);
            }
        }

        /// <summary>
        /// The player's businesses that are not in a tech firm's own line of work, as clients: place and name, and in <paramref name="types"/> (when given) the business type of each,
        /// in the same order. A software, IT, web or graphic design business is never a client (ClientFilter).
        /// </summary>
        public static void Clients(List<KeyValuePair<string, string>> into, List<string> types = null)
        {
            into.Clear();
            types?.Clear();
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count && into.Count < 24; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg != null && GoingPublic.Mine(reg) && reg.HasValidAddress && reg.HasEstablishedBusiness && !string.IsNullOrEmpty(reg.businessTypeName)
                    && ClientFilter.TypeAllowed(reg.businessTypeName) && KindOf(reg.businessTypeName) < 0 && GameRegistrations.Found(reg))
                {
                    into.Add(new KeyValuePair<string, string>(TalentGame.Place(reg), TalentGame.NameOf(reg)));
                    types?.Add(reg.businessTypeName);
                }
            }
        }

        /// <summary>The share of a game office's staff hours unsold yesterday, thousandths; all of them for the sector's own types.</summary>
        public static int Spare(BuildingRegistration reg, int hoursWorked)
        {
            if (reg == null || TechTypes.Is(reg.businessTypeName))
            {
                return 1000;
            }
            try
            {
                float sold = Economy.Books.SalesYesterday(reg.Address);
                string item = reg.cachedAvailableProducts != null && reg.cachedAvailableProducts.Count > 0 ? reg.cachedAvailableProducts[0] : null;
                float price = string.IsNullOrEmpty(item) ? 0f : ItemHelper.GetPrice(item, reg);
                if (price <= 0.01f || hoursWorked <= 0)
                {
                    return hoursWorked > 0 ? 1000 : 0;
                }
                float used = sold / price / hoursWorked;
                return Mathf.Clamp(Mathf.RoundToInt((1f - used) * 1000f), 0, 1000);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private static readonly List<ItemInstance> Stations = new List<ItemInstance>(32);
        private static readonly HashSet<string> WorkerIds = new HashSet<string>();
        private static readonly HashSet<string> WorkerSkills = new HashSet<string>();

        /// <summary>What decides whether a firm's people can work on a kind of contract (-1: any), read as the game's schedule screen does.</summary>
        public static FirmFacts Facts(BuildingRegistration reg, FirmKind firm, int kind, IReadOnlyList<Person> people, string place, int day)
        {
            var f = new FirmFacts();
            WorkerIds.Clear();
            WorkerSkills.Clear();
            for (int i = 0; people != null && i < people.Count; i++)
            {
                Person person = people[i];
                if (person.File.Place != place)
                {
                    continue;
                }
                f.Staff++;
                RoleDef r = person.File.Def;
                if (kind >= 0 ? !FirmsRules.CanDo(r, (WorkKind)kind) : !FirmsRules.WorksFor(r, firm))
                {
                    continue;
                }
                f.Workers++;
                f.Worked += person.HoursYesterday;
                if (person.Game == null)
                {
                    f.Stations++;
                    f.ShiftHours += TalentCatalogue.WeekHours;
                    f.ShiftsYesterday += person.HoursYesterday;
                    continue;
                }
                WorkerIds.Add(person.Game.id);
                List<Skill> skills = person.Game.characterData != null ? person.Game.characterData.skills : null;
                for (int s = 0; skills != null && s < skills.Count; s++)
                {
                    WorkerSkills.Add(skills[s].name);
                }
            }
            if (reg == null)
            {
                return f;
            }
            try
            {
                f.Closed = reg.temporarilyClosed;
                if (f.Closed)
                {
                    f.Net = TechBridges.NetOf(reg, out f.NetWhen);
                    f.Dark = !TechBridges.SuppliedAt(reg, 0);
                }
                // The game's weekday lookup throws below day 1, and day 1 has no yesterday: a value no schedule day has, so the count of the week that follows still runs.
                DayOfWeekOrdered yesterday = day > 1 ? TimeHelper.GetDayOfWeek(day - 1) : (DayOfWeekOrdered)0;
                List<ScheduleDay> week = reg.scheduleDays;
                for (int d = 0; week != null && d < week.Count; d++)
                {
                    ScheduleDay sd = week[d];
                    if (sd == null || !sd.isOpen || sd.openingHourSlots == null || sd.openingHourSlots.Count == 0)
                    {
                        continue;
                    }
                    f.OpenDays++;
                    for (int s = 0; sd.workShifts != null && s < sd.workShifts.Count; s++)
                    {
                        WorkShift shift = sd.workShifts[s];
                        if (shift == null || string.IsNullOrEmpty(shift.employeeId) || !WorkerIds.Contains(shift.employeeId))
                        {
                            continue;
                        }
                        int hours = Mathf.Max(0, shift.endingHour - shift.startingHour);
                        f.ShiftHours += hours;
                        f.ShiftsYesterday += sd.day == yesterday ? hours : 0;
                    }
                }
                if (WorkerSkills.Count > 0)
                {
                    reg.GetAssignableItems(Stations);
                    for (int i = 0; i < Stations.Count; i++)
                    {
                        string[] suits = Stations[i] != null && Stations[i].ItemCached != null ? Stations[i].ItemCached.suitableSkills : null;
                        for (int s = 0; suits != null && s < suits.Length; s++)
                        {
                            if (WorkerSkills.Contains(suits[s]))
                            {
                                f.Stations++;
                                break;
                            }
                        }
                    }
                    Stations.Clear();
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            return f;
        }

        /// <summary>Opens BizMan on a business's schedule, where shifts are given. False if it cannot be.</summary>
        public static bool OpenSchedule(BuildingRegistration reg)
        {
            try
            {
                global::UI.UIs ui = InstanceBehavior<global::UI.UIs>.Instance;
                if (reg == null || reg.Address == null || ui == null || ui.fullMenu == null || ui.fullMenu.bizMan == null || !GoingPublic.Mine(reg))
                {
                    return false;
                }
                ui.fullMenu.bizMan.Open(reg.Address, "Schedule");
                return true;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return false;
            }
        }

        /// <summary>Every tech firm or academy (its type, or null while off) any player runs, for the competitors' rule. One pass, read only.</summary>
        public static void Seen(List<FirmSeen> into, string academy)
        {
            into.Clear();
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg == null || !reg.RentedByPlayer || !reg.HasValidAddress || !reg.HasEstablishedBusiness || !GameRegistrations.Found(reg))
                {
                    continue;
                }
                int kind = KindOf(reg.businessTypeName);
                if (kind < 0 && academy != null && reg.businessTypeName == academy)
                {
                    kind = CompetitorRules.Academy;
                }
                if (kind >= 0)
                {
                    into.Add(new FirmSeen { Kind = kind, Place = TalentGame.Place(reg), Name = TalentGame.NameOf(reg), Theirs = GoingPublic.Foreign(reg) });
                }
            }
        }

        /// <summary>A player's business's address and district in words, for a competitors' page. False if it is not in the city's list.</summary>
        public static bool Where(string place, out string street, out int number, out string district)
        {
            street = null;
            number = 0;
            district = null;
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg == null || !reg.RentedByPlayer || !reg.HasValidAddress || TalentGame.Place(reg) != place)
                {
                    continue;
                }
                street = reg.StreetName;
                number = reg.StreetNumber;
                string id = GameRegistrations.District(reg);
                district = string.IsNullOrEmpty(id) ? null : id.GetLocalization();
                return true;
            }
            return false;
        }

        public static string AddressWords(string street, int number)
        {
            try
            {
                return string.IsNullOrEmpty(street) ? string.Empty : new Address(street, number).ToFormattedString();
            }
            catch (Exception)
            {
                return street + " " + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        /// <summary>Sets the destination at a building as BizManBusiness.SetDestination does, and closes the phone. False if it cannot be.</summary>
        public static bool Destination(string street, int number)
        {
            try
            {
                GuidersManager guiders = InstanceBehavior<GuidersManager>.Instance;
                if (string.IsNullOrEmpty(street) || Save == null || guiders == null)
                {
                    return false;
                }
                var address = new Address(street, number);
                Save.customDestination = address;
                GuidersManager.SetGuiderTarget(address, DirectionGuiderType.Destination);
                string name = address.ToFormattedString();
                string special = SpecialBuildings.NameFor(address);
                if (special != null)
                {
                    if (guiders.destinationGuider != null && guiders.destinationGuider.poi != null)
                    {
                        guiders.destinationGuider.poi.SetText(special);
                    }
                    name = TechText.T("reallife_map_name_at").Replace("{what}", special).Replace("{place}", name);
                }
                Notifications.Show(NotificationType.Success, "notification_destination_set", new Dictionary<string, string>(1) { { "address", name } });
                global::UI.UIs ui = InstanceBehavior<global::UI.UIs>.Instance;
                if (ui != null && ui.fullMenu != null)
                {
                    ui.fullMenu.Toggle(false);
                }
                return true;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return false;
            }
        }

        /// <summary>Takings at the firm, cents, as a dated transaction counted among its takings in the game's statement.</summary>
        public static void Takings(long cents, BuildingRegistration at, string name, int? day)
        {
            if (cents > 0 && Save != null && at != null)
            {
                RealLifeOverhaul.Economy.BizBooks.Book(cents / 100f, Info(TakingsKey, name, null), day, at.Address, true);
            }
        }

        /// <summary>A cost of the firm, cents: deductible, marketing in the game's marketing line. Forced, since it was used.</summary>
        public static void Cost(long cents, string key, BuildingRegistration at, string name, int? day)
        {
            if (cents <= 0 || Save == null)
            {
                return;
            }
            TransactionInfo info = Info(key, name, key == MarketingKey ? Marketing : null);
            info.SetTaxDeductibleName(DeductKey.GetLocalization());
            RealLifeOverhaul.Economy.BizBooks.Book(-cents / 100f, info, day, at != null ? at.Address : null, true);
        }

        /// <summary>A charge the player chose to pay now (the register's fee), cents; refused if the cash does not cover it.</summary>
        public static bool Pay(long cents, string key, BuildingRegistration at, string name)
        {
            if (cents <= 0)
            {
                return true;
            }
            TransactionInfo info = Info(key, name, null);
            info.SetTaxDeductibleName(DeductKey.GetLocalization());
            return Save != null && RealLifeOverhaul.Economy.BizBooks.Book(-cents / 100f, info, null, at != null ? at.Address : null, false);
        }

        /// <summary>A fine, cents: charged at once, not deductible.</summary>
        public static void Fine(long cents, BuildingRegistration at, string name)
        {
            if (cents > 0 && Save != null)
            {
                RealLifeOverhaul.Economy.BizBooks.Book(-cents / 100f, Info(FineKey, name, null), null, at != null ? at.Address : null, true);
            }
        }

        /// <summary>The research and development relief: an extra deductible expense for the game's tax, with no money moving.</summary>
        public static void Relief(long cents)
        {
            if (cents <= 0)
            {
                return;
            }
            float amount = Mathf.Round(cents) / 100f;
            var info = new TransactionInfo(ReliefKey);
            info.SetTaxDeductibleName(ReliefDeductKey.GetLocalization());
            TaxHelper.TrackTransaction(new Transaction(info) { amount = -amount });
        }

        public const string DeskEnergyKey = "RealLifeOwnDesk";   // the energy spent at a desk of the player's own firm, under a key of its own

        /// <summary>The player's own tech firm they stand in (GoingPublic.Mine), or null outside one or while the game goes in or out.</summary>
        public static BuildingRegistration InsideFirm()
        {
            if (!Careers.DeskGame.Inside(out _, out BuildingRegistration reg))
            {
                return null;
            }
            return GoingPublic.Mine(reg) && reg.HasEstablishedBusiness && KindOf(reg.businessTypeName) >= 0 ? reg : null;
        }

        /// <summary>A business of the player's (any kind) they stand in (GoingPublic.Mine), or null: where Options > Tests seats them at a desk.</summary>
        public static BuildingRegistration InsideOwn()
        {
            if (!Careers.DeskGame.Inside(out _, out BuildingRegistration reg))
            {
                return null;
            }
            return GoingPublic.Mine(reg) && reg.HasEstablishedBusiness ? reg : null;
        }

        /// <summary>Of a building's desks, the free one nearest the player, or null. On a button press only.</summary>
        public static EmployeeStationController NearestFree(List<EmployeeStationController> desks)
        {
            Vector3 at = PlayerHelper.GetPosition();
            EmployeeStationController best = null;
            float near = float.MaxValue;
            for (int i = 0; i < desks.Count; i++)
            {
                float d = Free(desks[i]) ? (desks[i].transform.position - at).sqrMagnitude : float.MaxValue;
                if (d < near)
                {
                    near = d;
                    best = desks[i];
                }
            }
            return best;
        }

        /// <summary>The game's clock in whole minutes since its start, or 0 with no game loaded.</summary>
        public static int Clock => Save != null ? (int)TimeHelper.NowInMinutes() : 0;

        /// <summary>The desks of the building the player stands in: the game's workstations with their chair that it would seat somebody at. One pass over its items.</summary>
        public static void Desks(List<EmployeeStationController> into)
        {
            into.Clear();
            if (!Careers.DeskGame.Inside(out BuildingManager manager, out _))
            {
                return;
            }
            List<ItemController> items = manager.allItemControllers;
            for (int i = 0; items != null && i < items.Count; i++)
            {
                if (items[i] is EmployeeStationController station && Careers.DeskGame.Usable(station) && Careers.DeskGame.KindOf(station) == Careers.StationKind.Desk)
                {
                    into.Add(station);
                }
            }
        }

        /// <summary>True for a desk nobody sits at now: none of the game's people, and not the player.</summary>
        public static bool Free(EmployeeStationController station)
        {
            return station != null && station.gameObject.activeInHierarchy && station.employee == null;
        }

        /// <summary>
        /// True while the player is the one at a station (the game seats them there as its employee while they work). Read by
        /// the tag the game's Employee reads its isPlayer from, since that flag is set only on the frame after it is seated.
        /// </summary>
        public static bool PlayerAt(EmployeeStationController station)
        {
            return station != null && station.employee != null && station.employee.gameObject.CompareTag("Player");
        }

        /// <summary>The player's energy spent at a desk at its own rate while they work there, as the game's WorkActivity spends it, or no longer.</summary>
        public static void Tiring(EmployeeStationController station, bool on)
        {
            try
            {
                if (on && station != null)
                {
                    EnergyHelper.AddEnergySpender(DeskEnergyKey, station.workEnergyConsumption);
                }
                else
                {
                    EnergyHelper.RemoveEnergySpender(DeskEnergyKey);
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>True while the game has the business temporarily closed (its switch, which the utilities use for no internet or power).</summary>
        public static bool Shut(BuildingRegistration reg) => reg != null && reg.temporarilyClosed;

        // A dictionary each: the game keeps a transaction's data for as long as it lists the transaction.
        private static TransactionInfo Info(string key, string name, string category)
        {
            var data = new Dictionary<string, string>(2) { { "name", name ?? string.Empty } };
            return category != null ? new TransactionInfo(key, category, data) : new TransactionInfo(key, data);
        }
    }
}

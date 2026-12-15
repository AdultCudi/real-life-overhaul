using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Products at work for clients (Tech/Deploy/DeployRules): offers for the firms' products from the city's companies and departments, signing at the desk or on the deal's page, the support the
    /// engineers give each deal, the result, the monthly bills, the pilot month, the renewal and the end. Under the option and the firms part: with the option off nothing is offered, no row is shown
    /// and the saved deals stay as they were, inert. COST: nothing per frame; one pass over at most 64 deals and 48 products on the game day, a click or a session.
    /// </summary>
    public sealed partial class TechDirector
    {
        internal static readonly int HotDayDeploy = HotSpots.Slot("Tech: day, deployments");

        private DeployFile _deploy;
        private bool _deployOn;
        private bool _deployTestTell;   // a test is telling its own offer, whatever the offer notices option says
        private int _deployFocus;   // the offer the player said the next meeting is about (Go to the desk on its page); 0 none. Not saved.
        private readonly List<DeployInput> _deployInputs = new List<DeployInput>(24);
        private readonly Dictionary<int, DeployInput> _deployInputAt = new Dictionary<int, DeployInput>(24);   // the day's inputs by their product's number: each deal at work asks for its own
        private int _deployInputsUsed;
        private readonly List<DeployNote> _deployNotes = new List<DeployNote>(8);
        private readonly List<DeployOwn> _deployOwn = new List<DeployOwn>(0);

        /// <summary>What the deployments keep; null while the part is off.</summary>
        public DeployFile Deploy => _deployOn ? _deploy : null;

        private void StartDeploy()
        {
            DeployFile file = DeployStore.Load(Save.modData, out int version);
            bool fresh = file == null;
            if (fresh)
            {
                file = new DeployFile();
            }
            if (file.Seed == 0)
            {
                file.Seed = Math.Max(1, Math.Abs(unchecked(_firmsFile.Seed * 31 + 11)));   // from the firms' seed: a reload gives the same offers
            }
            _deploy = file;
            _deployOn = true;
            _deployFocus = 0;
            _deployTestSuit = 0;   // nothing of another save's is kept: a test suit's number means nothing in this one
            _deployTestDeal = 0;
            CatchUpMoves(MoveRules.PartDeploy);
            int mended = DeployRules.Mend(_deploy, _firmsFile, Save.Day);
            DeployFootfallSync();   // the customers of the deals at work show again from the first figure written after a load
            try
            {
                DeployBridges.Sessions?.Invoke(true);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            Logger?.Info("Tech: deployments " + (fresh ? "opened for this save" : "loaded (version " + version + ")") + " on day " + Save.Day + ": " + file.Deals.Count + " deal(s)"
                         + (mended > 0 ? ", " + mended + " record(s) mended" : string.Empty) + ".");
        }

        private void StopDeploy(bool keep)
        {
            if (!_deployOn)
            {
                return;
            }
            if (keep && Save != null && _deploy != null)
            {
                WriteDeploy(Save.modData);
            }
            try
            {
                DeployBridges.Sessions?.Invoke(false);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            _deployOn = false;
            _deploy = null;
            _deployFocus = 0;
            _deployTestSuit = 0;
            _deployTestDeal = 0;
            DeployFootfallSync();   // with the part off no business has a figure of ours: each that had one is written again once
        }

        private void WriteDeploy(Dictionary<string, string> data)
        {
            if (_deploy != null && data != null)
            {
                data[DeployStore.Key] = DeployStore.Write(_deploy);
            }
        }

        // ---------------------------------------------------------------- a product as a client sees it

        /// <summary>A product's four marks today: its features against its market's going features and its price against the going price, and the security of its firm.</summary>
        internal DeployMarks DeployMarksOf(Product p)
        {
            int features = FirmsCatalogue.RivalFeaturesAtStart[TalentCatalogue.Clamp(p.Segment, 0, 2)], price = 1000;
            int market = SectorRules.MarketOf(p);
            if (_sectorOn && _sector != null && market >= 0)
            {
                SectorMarketDay md = _sector.Markets[market];
                features = md.Average;
                price = md.Going;
            }
            FirmPlace firm = FirmOf(p.Place);
            return DeployRules.Marks(p, firm != null ? firm.Crew : default(Crew), features, price);
        }

        // The day's inputs: every product of the firms that is on sale or withdrawn (a withdrawn one is read for the deals it still holds), with its marks. The objects are kept from day to day.
        private void DeployInputsFor(int day)
        {
            _deployInputsUsed = 0;
            _deployInputAt.Clear();
            for (int i = 0; i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                FirmPlace firm = p.Stage >= 1 && p.K != ProductKind.Game ? FirmOf(p.Place) : null;
                if (firm == null)
                {
                    continue;
                }
                if (_deployInputsUsed == _deployInputs.Count)
                {
                    _deployInputs.Add(new DeployInput());
                }
                DeployInput input = _deployInputs[_deployInputsUsed++];
                input.P = p;
                _deployInputAt[p.Id] = input;
                input.Firm = firm.File;
                input.Marks = DeployMarksOf(p);
                input.Selling = firm.Crew.Selling;
                input.Moving = SegmentRules.Moving(p, day);
            }
            while (_deployInputs.Count > _deployInputsUsed)
            {
                _deployInputs.RemoveAt(_deployInputs.Count - 1);
            }
        }

        private DeployInput DeployInputOf(int productId) => _deployInputAt.TryGetValue(productId, out DeployInput input) ? input : null;

        // ---------------------------------------------------------------- the firms' day

        /// <summary>
        /// The engineers' day goes first to the deals at work (before the firm's products have theirs): each takes its points, and a deal that is
        /// short of them says so in its result.
        /// </summary>
        private void DeploySupport(FirmPlace firm, ref int engineering)
        {
            if (!_deployOn)
            {
                return;
            }
            for (int i = 0; i < _deploy.Deals.Count; i++)
            {
                Deployment d = _deploy.Deals[i];
                if (!d.Running || d.Place != firm.File.Place)
                {
                    continue;
                }
                int give = Math.Min(DeployRules.SupportOf(d), Math.Max(0, engineering));
                engineering -= give;
                d.Gave = give;
            }
        }

        /// <summary>
        /// What the deals of a firm have billed and the clients owe on their day goes into the firm's takings of the day, and out of a client
        /// business's books where the client is one.
        /// </summary>
        private void DeployFirmDay(FirmPlace firm, int day, int level)
        {
            if (!_deployOn)
            {
                return;
            }
            for (int i = 0; i < _deploy.Deals.Count; i++)
            {
                Deployment d = _deploy.Deals[i];
                if (d.Place != firm.File.Place || d.Owed <= 0)
                {
                    continue;
                }
                long cents = DeployRules.Due(d, day);
                if (cents <= 0)
                {
                    continue;
                }
                long today = cents * level / 1000;
                firm.Today += today;
                if (!string.IsNullOrEmpty(d.ClientPlace))
                {
                    firm.TodaySelf += today;
                    BuildingRegistration client = TalentGame.Find(d.ClientPlace);
                    if (client != null)
                    {
                        FirmsGame.Cost(today, FirmsGame.ServicesKey, client, firm.File.Name, day - 1);
                    }
                }
                if ((d.Told & Deployment.ToldPaid) == 0)
                {
                    d.Told |= Deployment.ToldPaid;
                    _deployNotes.Add(new DeployNote { Deal = d.Id, Kind = DeployRules.NotePaid, Amount = cents, Day = day });
                }
            }
        }

        /// <summary>The deployments' own day, after the firms': each deal at work is worked, offers lapse and new ones are made, and the day's news is told.</summary>
        private void DeployDay(int day)
        {
            if (!_deployOn || _deploy.LastDay >= day)
            {
                return;
            }
            float started = Time.realtimeSinceStartup;
            _deploy.LastDay = day;
            DeployRun(day);
            if (Verbose)
            {
                Logger?.Info("Tech check (deploy, day " + day + "): " + _deploy.Deals.Count + " deal(s), " + _deployNotes.Count + " event(s); "
                             + ((Time.realtimeSinceStartup - started) * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms: PASS");
            }
        }

        // One day of the rules over the file; the day's notes (this one's and the pay's from the firms' day) are told after.
        private void DeployRun(int day)
        {
            DeployRules.Mend(_deploy, _firmsFile, day);
            DeployInputsFor(day);
            bool own = DeployOwnRead();
            if (own)
            {
                DeployRules.OwnGone(_deploy, DeployGame.Stands, day);
            }
            int cycle = HiringGame.Cycle;
            for (int i = 0; i < _deploy.Deals.Count; i++)
            {
                Deployment d = _deploy.Deals[i];
                if (!d.Running)
                {
                    continue;
                }
                DeployInput input = DeployInputOf(d.ProductId);
                if (input != null || _firmsFile.ProductOf(d.ProductId) == null)
                {
                    DeployRules.Day(_deploy, d, input, day, cycle, _deployNotes);   // a product that is gone ends the deal quietly; a firm not read today waits for tomorrow
                }
                if (d.Running)
                {
                    DeployBrief brief = DeployCatalogue.BriefOf(d.Brief);
                    long covered = DeployRules.CoveredYear(d.K, d.Size, d.Client, d.K == DeployClass.Own ? DeployOwnYear(d.ClientPlace) : 0);
                    d.Gain += DeployRules.GainDay(covered, DeployRules.LiftOf(d, brief));
                    if (input != null)
                    {
                        DeployRules.Hacks(_deploy, d, brief, input.Marks, covered, input.Firm, day, _deployNotes);   // the day's attack at the client, and what became of it
                    }
                }
            }
            DeployRules.Calls(_deploy, day, _deployNotes);   // a client nobody called back after an incident decides whether to sue
            SectorFile world = DeployWorld;
            DeployRules.Offers(_deploy, _deployInputs, own && DeployBridges.FootfallNow() ? _deployOwn : NoOwn, day, _firmsFile.GovHold, _deployNotes, world);
            DeployRules.Lapse(_deploy, day, _deployNotes, world);
            for (int i = 0; i < _deployNotes.Count; i++)
            {
                DeployEffect(_deployNotes[i]);
                DeployTell(_deployNotes[i]);
            }
            _deployNotes.Clear();
            DeployRivalDay(day);
            DeployFootfallSync();
            ChangedTech();
        }

        // ---------------------------------------------------------------- the notices

        private void DeployTell(DeployNote n)
        {
            Deployment d = _deploy.DealOf(n.Deal);
            Product p = d != null ? _firmsFile.ProductOf(d.ProductId) : null;
            FirmPlace firm = d != null ? FirmOf(d.Place) : null;
            if (d == null)
            {
                return;
            }
            DeployBrief b = DeployCatalogue.BriefOf(d.Brief);
            string product = p != null ? p.Name : string.Empty, row = TechApp.UseRow + d.Id;
            switch (n.Kind)
            {
                case DeployRules.NoteOffered:
                    if ((Settings.TechOfferNotes || _deployTestTell) && b != null)
                    {
                        TellTech(NotificationType.Info, TechBridges.DesksNow() ? "reallife_dep_note_offered" : "reallife_dep_note_offered_here", Data("client", d.ClientName, "product", product,
                            "work", TechText.T(b.TagKey), "value", TechText.Cents(Level(d.Value)), "firm", firm != null ? firm.File.Name : string.Empty,
                            "day", d.OfferEnd.ToString(CultureInfo.InvariantCulture)),
                            TabContracts, row);
                    }
                    break;
                case DeployRules.NoteRenewal:
                    TellTech(NotificationType.Info, "reallife_dep_note_renewal", Data("client", d.ClientName, "product", product, "value", TechText.Cents(Level(d.Value)),
                        "day", d.OfferEnd.ToString(CultureInfo.InvariantCulture)), TabContracts, row);
                    break;
                case DeployRules.NoteLapsed:
                    TellTech(NotificationType.Info, "reallife_dep_note_lapsed", Data("client", d.ClientName, "product", product), TabContracts, row);
                    break;
                case DeployRules.NoteLost:
                    RivalProduct took = DeployRules.RivalById(DeployWorld, d.LostTo);
                    TellTech(NotificationType.Warning, took != null ? "reallife_dep_note_lost" : "reallife_dep_note_lapsed", Data("client", d.ClientName, "product", product,
                        "tool", took != null ? took.Title : string.Empty, "rival", took != null ? took.Name : string.Empty), TabContracts, row);
                    break;
                case DeployRules.NoteCancelled:
                    TellTech(NotificationType.Warning, "reallife_dep_note_cancelled", Data("client", d.ClientName, "product", product, "average", DeployViews.Ten(d.Average)), TabContracts, row);
                    break;
                case DeployRules.NoteEnded:
                    TellTech(NotificationType.Info, "reallife_dep_note_ended", Data("client", d.ClientName, "product", product, "paid", TechText.Cents(Level(d.Paid + d.Owed))), TabContracts, row);
                    break;
                case DeployRules.NotePilotKept:
                    TellTech(NotificationType.Success, "reallife_dep_note_pilot_kept", Data("client", d.ClientName, "product", product, "average", DeployViews.Ten(d.Average)), TabContracts, row);
                    break;
                case DeployRules.NotePilotLeft:
                    TellTech(NotificationType.Info, "reallife_dep_note_pilot_left", Data("client", d.ClientName, "product", product, "average", DeployViews.Ten(d.Average),
                        "keep", DeployViews.Ten(DeployCatalogue.PilotKeep)), TabContracts, row);
                    break;
                case DeployRules.NotePaid:
                    TellTech(NotificationType.Success, "reallife_dep_note_paid", Data("client", d.ClientName, "product", product, "amount", TechText.Cents(Level(n.Amount))), TabContracts, row);
                    break;
                case DeployRules.NoteShort:
                    TellTech(NotificationType.Warning, "reallife_dep_note_short", Data("client", d.ClientName, "product", product, "points", n.Amount.ToString(CultureInfo.InvariantCulture),
                        "firm", firm != null ? firm.File.Name : string.Empty), TabContracts, row);
                    break;
                case DeployRules.NoteHack:
                case DeployRules.NoteContained:
                case DeployRules.NoteClaim:
                case DeployRules.NoteCallMissed:
                    DeployTellFailure(n, d, product, firm != null ? firm.File.Name : string.Empty, row);
                    break;
                case DeployRules.NoteWinding:
                    TellTech(NotificationType.Info, "reallife_dep_note_winding", Data("client", d.ClientName, "product", product, "day", d.End.ToString(CultureInfo.InvariantCulture)),
                        TabContracts, row);
                    break;
            }
        }

        // ---------------------------------------------------------------- the player's answers

        /// <summary>
        /// The offer the desk meeting at a firm is about, or null: the one the player went to the desk for from its page while it still waits there, else the offer waiting longest.
        /// </summary>
        internal Deployment DeployLead(string place)
        {
            Deployment lead = null;
            for (int i = 0; _deployOn && i < _deploy.Deals.Count; i++)
            {
                Deployment d = _deploy.Deals[i];
                if (!d.Open || d.Place != place || Save == null || Save.Day > d.OfferEnd)
                {
                    continue;
                }
                if (d.Id == _deployFocus)
                {
                    return d;
                }
                if (lead == null || d.OfferEnd < lead.OfferEnd)
                {
                    lead = d;
                }
            }
            return lead;
        }

        /// <summary>The player goes to the desk from an offer's page: the meeting held there is about that offer.</summary>
        internal void DeployFocusOn(int id)
        {
            Deployment d = _deployOn ? _deploy.DealOf(id) : null;
            _deployFocus = d != null && d.Open ? id : 0;
        }

        /// <summary>
        /// An offer answered: how it is opened (0 as it stands, 1 pushing for more, 2 passing), how it is paid (a DeployForm) and the kind of deal (0 plain, 1 exclusive, 2 a pilot month first). What
        /// the desk meeting does, and what the deal's page does with no desk. Returns whether the answer was taken; the notice's key and pairs say what came of it.
        /// </summary>
        internal bool DeploySign(int id, int open, int form, int kind, out string key, out string[] pairs)
        {
            pairs = Array.Empty<string>();
            key = "reallife_dep_desk_why_none";
            Deployment d = _deployOn ? _deploy.DealOf(id) : null;
            Product p = d != null ? _firmsFile.ProductOf(d.ProductId) : null;
            FirmPlace firm = d != null ? FirmOf(d.Place) : null;
            DeployBrief b = d != null ? DeployCatalogue.BriefOf(d.Brief) : null;
            if (d == null || p == null || firm == null || b == null || Save == null || !d.Open || Save.Day > d.OfferEnd)
            {
                return false;
            }
            int day = Save.Day;
            pairs = new[] { "client", d.ClientName, "product", p.Name, "firm", firm.File.Name };
            if (open == 2)
            {
                DeployRules.Decline(d, day);
                key = "reallife_dep_desk_passed";
                ChangedTech();
                return true;
            }
            int pushed = open == 1 ? DeployRules.Push(_deploy, d, day) : 0;
            if (pushed < 0)
            {
                key = "reallife_dep_desk_walked";
                ChangedTech();
                return true;
            }
            DeployForm pay = (DeployForm)TalentCatalogue.Clamp(form, 0, (int)DeployForm.Count - 1);
            bool exclusive = kind == 1, pilot = kind == 2;
            bool refused = exclusive && DeployRules.ExclusiveWhy(d) != 0;
            DeployMarks marks = DeployMarksOf(p);
            if (!DeployRules.Sign(_deploy, d, pay, exclusive, pilot, marks, day, HiringGame.Cycle, firm.File))
            {
                return false;
            }
            key = refused ? "reallife_dep_desk_signed_plain" : pushed > 0 ? "reallife_dep_desk_signed_more" : d.Exclusive ? "reallife_dep_desk_signed_exclusive"
                : d.Pilot ? "reallife_dep_desk_signed_pilot" : "reallife_dep_desk_signed";
            pairs = new[] { "client", d.ClientName, "product", p.Name, "firm", firm.File.Name, "perf", DeployViews.Ten(d.Perf0), "value", TechText.Cents(Level(d.Value)),
                "form", TechText.T(DeployViews.FormKey(pay)) };
            if (Verbose)
            {
                Logger?.Info("Tech check (deploy, day " + day + "): " + d.ClientName + " signed " + p.Name + " as " + pay + (d.Exclusive ? ", exclusive" : string.Empty)
                             + (d.Pilot ? ", pilot" : string.Empty) + " at " + TechText.Cents(Level(d.Value)) + " a year: PASS");
            }
            DeploySigned(d, day);
            ChangedTech();
            return true;
        }

        /// <summary>The player declines an offer on its page.</summary>
        internal void DeployDecline(int id)
        {
            Deployment d = _deployOn ? _deploy.DealOf(id) : null;
            if (d != null && Save != null && DeployRules.Decline(d, Save.Day))
            {
                ChangedTech();
            }
        }

        /// <summary>The player ends a deal at work early, after the game's question box: the firm's name falls.</summary>
        internal void DeployEnd(int id)
        {
            Deployment d = _deployOn ? _deploy.DealOf(id) : null;
            FirmPlace firm = d != null ? FirmOf(d.Place) : null;
            if (d == null || Save == null || !DeployRules.EndEarly(_deploy, d, firm != null ? firm.File : _firmsFile.FirmAt(d.Place), Save.Day))
            {
                return;
            }
            Product p = _firmsFile.ProductOf(d.ProductId);
            TellTech(NotificationType.Info, "reallife_dep_note_left", Data("client", d.ClientName, "product", p != null ? p.Name : string.Empty,
                "reputation", Math.Abs(DeployCatalogue.LeaveReputation / 10).ToString(CultureInfo.InvariantCulture)), TabContracts, TechApp.UseRow + d.Id);
            DeployFootfallSync();
            ChangedTech();
        }

        /// <summary>The deal's page: what the page shows (its lines as data) for both interfaces.</summary>
        internal DeployPage DeployPageOf(Deployment d, IStudioFormat words)
        {
            DeployBrief b = d != null ? DeployCatalogue.BriefOf(d.Brief) : null;
            Product p = d != null ? _firmsFile.ProductOf(d.ProductId) : null;
            FirmPlace firm = d != null ? FirmOf(d.Place) : null;
            if (b == null)
            {
                return null;
            }
            DeployMarks marks = p != null && !d.Over ? DeployMarksOf(p) : d.Marks0;
            int drift = p != null && d.Running && Save != null ? DeployRules.Drift(p, d, Save.Day) : 0;
            return DeployViews.Page(d, b, marks, firm != null ? firm.File.Name : string.Empty, p != null ? p.Name : string.Empty, Save != null ? Save.Day : 0, HiringGame.Cycle, drift,
                TechBridges.DesksNow(), words, DeployOutsideOf(d, b));
        }

        /// <summary>The lines of a product's "what clients see" card; empty while the part is off.</summary>
        internal void DeployCardOf(Product p, IStudioFormat words, List<ViewLine> into)
        {
            FirmPlace firm = _deployOn && p != null ? FirmOf(p.Place) : null;
            if (firm != null && p.K != ProductKind.Game)
            {
                DeployViews.Card(into, p, firm.File, DeployMarksOf(p), _deploy, Save != null ? Save.Day : 0, words, DeployWorld);
            }
        }

        /// <summary>The deals of the firms as the Contracts tab lists them, newest first within what waits, what is at work and what is over.</summary>
        internal IReadOnlyList<Deployment> DeployDeals => _deployOn ? _deploy.Deals : (IReadOnlyList<Deployment>)Array.Empty<Deployment>();
    }
}

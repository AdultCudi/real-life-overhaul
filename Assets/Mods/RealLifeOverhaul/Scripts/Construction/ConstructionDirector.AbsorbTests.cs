using System;
using System.Globalization;

namespace RealLifeOverhaul.Construction
{
    /// <summary>
    /// The test of buying a rival builder (Options > Tests, Construction; docs/features/construction.md, "Buying a rival builder"). It works from
    /// anywhere at any time, with or without a company: it buys the city's builders free of charge, one at a time through the real code and with
    /// no word to the stock market, until the field rule refuses the next, checks who owns whom, the field, the Rivals page's words, the keep and
    /// that the builders bought quote at cost as the player's firms, writes one "Construction check (absorb: ...)" line ending PASS or FAIL, and
    /// puts every owner back as it was. A public static method, so a test runner can call it without a press of its own.
    /// </summary>
    public sealed partial class ConstructionDirector
    {
        private const string AbsorbCheck = "Construction check (absorb: ";   // each line goes on with its test's name and ")"

        /// <summary>Test: builders bought free of charge now, up to the field rule, checked, and put back.</summary>
        public static bool TestAbsorbNow()
        {
            const string test = "builders bought now";
            ConstructionDirector d = Instance;
            if (d == null || !ModState.Loaded || SaveGameManager.Current == null || !d._loaded)
            {
                TestRefusals.Tell(Logger, AbsorbCheck + test + ")", TestRefusal.NotLoaded);
                Logger?.Warn(AbsorbCheck + test + "): the construction game has not read this save yet: FAIL.");
                return false;
            }
            if (!d.Running || !Settings.ConstructionAbsorb)
            {
                TestRefusals.Tell(Logger, AbsorbCheck + test + ")", TestRefusal.FeatureOff);
                Logger?.Warn(AbsorbCheck + test + "): buying rival builders is off in the options: FAIL.");
                return false;
            }
            if (GoingPublic.InSession)
            {
                return Failed(AbsorbCheck, test, "reallife_bld_test_session_city", "a Going Public session is on: no builder is bought in one");
            }
            try
            {
                return d.AbsorbThrough(test);
            }
            catch (Exception e)
            {
                d.Fault("a test (" + test + ")", e);
                return false;
            }
        }

        // Every independent builder bought for nothing in turn, until the next is refused for the field; then every owner back as it was.
        private bool AbsorbThrough(string test)
        {
            int builders = BuildCatalogue.RivalCount;
            var was = new int[builders];
            var day = new int[builders];
            var paid = new long[builders];
            for (int r = 0; r < builders; r++)
            {
                was[r] = _state.Rivals[r].Owner;
                day[r] = _state.Rivals[r].OwnerDay;
                paid[r] = _state.Rivals[r].Paid;
            }
            int free = Field();
            if (free <= AbsorbRules.FieldLeast)
            {
                return Failed(AbsorbCheck, test, "reallife_bld_answer_absorb_field", "the field is at its least already (" + free + " independent builders): nothing is left to buy");
            }
            var project = new ProjectFile { Id = -1, Kind = ProjectKind.Plot, Use = BuildUse.Offices, Area = 1800, Storeys = 4, Estimate = 4000000L * ConstructionGame.Prices / 1000L };
            string refused = null;
            int bought = 0, first = -1, had = FirmCount();   // (a builder the player owns already is one of their firms from the start)
            bool tags = true, quotes = true, keep = true, ownersRight = true;
            long keepSum = FirmsKeepDay();
            for (int r = 0; r < builders && refused == null; r++)
            {
                if (Owner(r) != AbsorbRules.Free)
                {
                    continue;
                }
                string answer = Absorb(r, true);
                if (answer != "reallife_bld_answer_absorbed")
                {
                    refused = answer;
                    break;
                }
                bought++;
                first = first < 0 ? r : first;
                ownersRight &= Owner(r) == AbsorbRules.Player && IsFirm(r) && Field() == free - bought;
                tags &= OwnerTag(r).Length > 0 && AbsorbQuote(r, out long price, out long perDay) && price > 0L && perDay == AbsorbRules.KeepDay(BuildCatalogue.RivalCrews[r], ConstructionGame.Prices);
                keepSum += AbsorbRules.KeepDay(BuildCatalogue.RivalCrews[r], ConstructionGame.Prices);
                int count = Quotes(project, _quotes);
                int cheapest = CommissionRules.Cheapest(_quotes, count), fastest = CommissionRules.Fastest(_quotes, count), best = TenderRules.Winner(_quotes, count);
                // a firm of the player's quotes at cost (its own arm, ArmBids): its quote stands in the place of the free builder's, and the free builders still quote beside it
                bool special = BuildCatalogue.RivalSpeciality[r] == NeedFor(project);
                bool atCost = !TenderRules.IsNoBid(_quotes[r]) && _quotes[r].Bidder == r && _quotes[r].Price == AbsorbRules.ArmPrice(project.Estimate, special);
                quotes &= count == builders && atCost && cheapest >= 0 && fastest >= 0 && best >= 0 && !TenderRules.IsNoBid(_quotes[best]);
                keep &= KeepOf(r) == AbsorbRules.KeepDay(BuildCatalogue.RivalCrews[r], ConstructionGame.Prices) * AbsorbRules.KeepEvery;
            }
            bool refusal = refused == "reallife_bld_answer_absorb_field" && Field() == AbsorbRules.FieldLeast && bought == free - AbsorbRules.FieldLeast;
            keep &= FirmsKeepDay() == keepSum && FirmCount() == had + bought;
            string line = bought + " builder(s) bought free of charge from the " + free + " independent, the field left at " + Field() + ", " + (refusal ? "the next refused for the field"
                : "the next not refused for the field (" + (refused ?? "none") + ")") + ", " + (ownersRight ? "owners" : "wrong owners") + ", " + (tags ? "tags and prices" : "wrong tags or prices")
                + ", " + (quotes ? "quoting at cost as a firm, the free builders beside it" : "not quoting at cost as a firm")
                + ", " + (keep ? "the keep " + keepSum.ToString(CultureInfo.InvariantCulture) + " a day" : "wrong keep");
            bool pass = bought > 0 && refusal && ownersRight && tags && quotes && keep;
            for (int r = 0; r < builders; r++)
            {
                _state.Rivals[r].Owner = was[r];
                _state.Rivals[r].OwnerDay = day[r];
                _state.Rivals[r].Paid = paid[r];
            }
            bool back = Field() == free && FirmCount() == CountOwned(was);
            pass &= back;
            Logger?.Warn(AbsorbCheck + test + "): " + line + ", " + (back ? "every owner put back" : "owners not put back") + (pass ? ": PASS." : ": FAIL."));
            TestDone("builders bought for nothing and given back", TabRivals, first + 1);
            return pass;
        }

        // ------------------------------------------------------------------ the guard and the snapshot the tests of a firm share

        // The director for a test of a firm: the construction game read and running, the option on, no session; null, with the reason written, when not.
        private static ConstructionDirector AbsorbTestDirector(string test)
        {
            ConstructionDirector d = Instance;
            if (d == null || !ModState.Loaded || SaveGameManager.Current == null || !d._loaded)
            {
                TestRefusals.Tell(Logger, AbsorbCheck + test + ")", TestRefusal.NotLoaded);
                Logger?.Warn(AbsorbCheck + test + "): the construction game has not read this save yet: FAIL.");
                return null;
            }
            if (!d.Running || !Settings.ConstructionAbsorb)
            {
                TestRefusals.Tell(Logger, AbsorbCheck + test + ")", TestRefusal.FeatureOff);
                Logger?.Warn(AbsorbCheck + test + "): buying rival builders is off in the options: FAIL.");
                return null;
            }
            if (GoingPublic.InSession)
            {
                Failed(AbsorbCheck, test, "reallife_bld_test_session_city", "a Going Public session is on: no builder is bought and no site is started in one");
                return null;
            }
            return d;
        }

        // What a test of a firm changes in the company and in the builders' records, kept to be put back: every builder's owner, standing and works, the company's builds and standing.
        private sealed class AbsorbSnapshot
        {
            public readonly int[] Owner = new int[BuildCatalogue.RivalCount], OwnerDay = new int[BuildCatalogue.RivalCount], Reputation = new int[BuildCatalogue.RivalCount];
            public readonly int[] Built = new int[BuildCatalogue.RivalCount], Won = new int[BuildCatalogue.RivalCount], Jobs = new int[BuildCatalogue.RivalCount];
            public readonly long[] Paid = new long[BuildCatalogue.RivalCount];
            public int Finished, OnTime, Late, Defects, FirmReputation, NextDay, Deals, Buyer, Target, Closes;
        }

        private AbsorbSnapshot AbsorbKeep()
        {
            var s = new AbsorbSnapshot();
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                RivalFile f = _state.Rivals[r];
                s.Owner[r] = f.Owner;
                s.OwnerDay[r] = f.OwnerDay;
                s.Paid[r] = f.Paid;
                s.Reputation[r] = f.Reputation;
                s.Built[r] = f.Built;
                s.Won[r] = f.Won;
                s.Jobs[r] = f.Jobs;
            }
            FirmFile firm = _state.Firm;
            s.Finished = firm.Finished;
            s.OnTime = firm.OnTime;
            s.Late = firm.Late;
            s.Defects = firm.Defects;
            s.FirmReputation = firm.Reputation;
            s.NextDay = _state.NextAbsorbDay;
            s.Deals = _state.AbsorbDeals;
            s.Buyer = _state.TalkBuyer;
            s.Target = _state.TalkTarget;
            s.Closes = _state.TalkCloses;
            return s;
        }

        // Every owner, record and talk put back as the snapshot has them; true when the owners are the same as before.
        private bool AbsorbPutBack(AbsorbSnapshot s)
        {
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                RivalFile f = _state.Rivals[r];
                f.Owner = s.Owner[r];
                f.OwnerDay = s.OwnerDay[r];
                f.Paid = s.Paid[r];
                f.Reputation = s.Reputation[r];
                f.Built = s.Built[r];
                f.Won = s.Won[r];
                f.Jobs = s.Jobs[r];
            }
            FirmFile firm = _state.Firm;
            firm.Finished = s.Finished;
            firm.OnTime = s.OnTime;
            firm.Late = s.Late;
            firm.Defects = s.Defects;
            firm.Reputation = s.FirmReputation;
            _state.NextAbsorbDay = s.NextDay;
            _state.AbsorbDeals = s.Deals;
            _state.TalkBuyer = s.Buyer;
            _state.TalkTarget = s.Target;
            _state.TalkCloses = s.Closes;
            bool same = true;
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                same &= _state.Rivals[r].Owner == s.Owner[r];
            }
            return same;
        }

        // A firm for a test: one the player has, or the first independent builder bought for nothing (the field rule allowing); -1 for none.
        private int AbsorbTestFirm(out bool bought)
        {
            bought = false;
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                if (IsFirm(r))
                {
                    return r;
                }
            }
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                if (Owner(r) == AbsorbRules.Free && Absorb(r, true) == "reallife_bld_answer_absorbed")
                {
                    bought = true;
                    return r;
                }
            }
            return -1;
        }

        // ------------------------------------------------------------------ a building given to a firm

        /// <summary>
        /// Test: a firm of the player's (bought for nothing when there is none) given a building of theirs at cost now, every stage moved on and handed over a few
        /// days late: its price is the plans' estimate with its overhead and the rivals still quote, nothing comes off it for the lateness, it is paid in full, and
        /// the handover counts as the company's own (a build finished, late, its standing moved). Every owner and record is put back.
        /// </summary>
        public static bool TestAbsorbGiveNow()
        {
            const string test = "a building given to a firm at cost";
            ConstructionDirector d = AbsorbTestDirector(test);
            if (d == null)
            {
                return false;
            }
            try
            {
                return d.GiveThrough(test);
            }
            catch (Exception e)
            {
                d.Fault("a test (" + test + ")", e);
                return false;
            }
        }

        private bool GiveThrough(string test)
        {
            const int late = 4;
            BeforeTest();
            AbsorbSnapshot was = AbsorbKeep();
            int firm = AbsorbTestFirm(out bool bought);
            if (firm < 0)
            {
                AbsorbPutBack(was);
                return Failed(AbsorbCheck, test, "reallife_bld_answer_absorb_field", "no builder can be had as a firm for the test: the field is at its least and the player has none");
            }
            ProjectFile p = HireTestProject(out bool made, out string why);
            if (p == null)
            {
                AbsorbPutBack(was);
                return Failed(AbsorbCheck, test, "reallife_bld_test_no_building", why ?? "no building of the player's is ready to start");
            }
            int count = Quotes(p, _quotes);
            TenderBid q = count > firm ? _quotes[firm] : default(TenderBid);
            bool special = BuildCatalogue.RivalSpeciality[firm] == NeedFor(p);
            bool quoted = count == BuildCatalogue.RivalCount && !TenderRules.IsNoBid(q) && q.Price == AbsorbRules.ArmPrice(p.Estimate, special) && IsFirm(firm);
            int rivalsQuote = 0;
            for (int r = 0; r < count; r++)
            {
                rivalsQuote += Owner(r) == AbsorbRules.Free && !TenderRules.IsNoBid(_quotes[r]) ? 1 : 0;
            }
            string answer = HireBuilder(p, firm, true);
            if (!p.Hired || p.Stage != ProjectStage.Building || !p.Arm)
            {
                AbsorbPutBack(was);
                return Failed(AbsorbCheck, test, answer, "the building could not be given to firm " + firm + " (" + answer + ")");
            }
            int day = ConstructionGame.Day, site = p.SiteId, before = _state.Firm.Finished, lateBefore = _state.Firm.Late;
            long price = p.ContractorPrice;
            p.DueDay = day - late;   // its day gone by before the works: the firm is late, also when a small site hands itself over with its last inspection
            for (int k = 0; k < (int)Inspection.Count; k++)
            {
                AdvanceSiteNow(site);
                HiredStage(p, (WorkStage)Math.Min(k + 1, (int)WorkStage.Envelope));
                Passed(p, k, true, day);
            }
            if (!FinishSite(site) && p.Stage == ProjectStage.Building)
            {
                Handover(p, day);
            }
            long rivalPenalty = CommissionRules.Penalty(price, late);
            bool atCost = price == CommissionRules.Price(q) && p.ContractorPrice == price && answer == "reallife_bld_answer_given_firm";
            bool paidWhole = p.HirePaid == price && p.HirePenalty == 0L && rivalPenalty > 0L;
            bool counted = p.Stage == ProjectStage.Finished && _state.Firm.Finished == before + 1 && _state.Firm.Late == lateBefore + 1;
            bool builds = _state.Rivals[firm].Built == was.Built[firm] + 1;
            p.DefectDay = 0;   // a test's building comes to light with no fault
            p.DefectClaim = 0L;
            bool pass = quoted && rivalsQuote == Field() &&   // every independent builder quotes; the firms and the builders another builder owns do not
                        atCost && paidWhole && counted && builds;
            Logger?.Warn(AbsorbCheck + test + "): project " + p.Id + (made ? " (made for the test)" : string.Empty) + " given to " + BuilderName(firm)
                         + (bought ? " (bought for the test)" : string.Empty) + ", " + (quoted ? "quoted at cost " + price : "NOT quoted at cost") + " beside " + rivalsQuote + " rival quote(s), "
                         + late + " day(s) late: "
                         + (paidWhole ? "paid in full, nothing off for the lateness (a rival would have paid back " + rivalPenalty.ToString(CultureInfo.InvariantCulture) + ")" : "NOT paid in full")
                         + ", " + (counted ? "a build finished late for the company" : "NOT counted for the company") + ", "
                         + (builds ? "the firm's own record up one" : "its record not moved") + (pass ? ": PASS." : ": FAIL."));
            bool back = AbsorbPutBack(was);
            pass &= back;
            TestDone("a building of yours built by your own firm at cost", TabProjects, p.Id);
            return pass;
        }

        // ------------------------------------------------------------------ a tender above the company's licence

        /// <summary>
        /// Test: a tender for more floors than the company's licence covers, which a firm licensed for them (its builds and standing raised for the test) can be given: the bid
        /// is allowed with the firm and refused without it, a landmark's still refused, the award keeps the bid, and a won contract of that height says give it to the firm,
        /// quotes only the firms and refuses a rival. Every owner and record is put back.
        /// </summary>
        public static bool TestAbsorbTallNow()
        {
            const string test = "a tender above the licence for a firm";
            ConstructionDirector d = AbsorbTestDirector(test);
            if (d == null)
            {
                return false;
            }
            try
            {
                return d.TallThrough(test);
            }
            catch (Exception e)
            {
                d.Fault("a test (" + test + ")", e);
                return false;
            }
        }

        private bool TallThrough(string test)
        {
            if (!Licensed)
            {
                return Failed(AbsorbCheck, test, "reallife_bld_answer_no_licence", "the company has no licence to bid for tenders: found it and ask for the licence first");
            }
            BeforeTest();
            AbsorbSnapshot was = AbsorbKeep();
            int firm = AbsorbTestFirm(out bool bought);
            if (firm < 0)
            {
                AbsorbPutBack(was);
                return Failed(AbsorbCheck, test, "reallife_bld_answer_absorb_field", "no builder can be had as a firm for the test: the field is at its least and the player has none");
            }
            RivalFile f = _state.Rivals[firm];
            f.Built = Math.Max(f.Built, LevelRules.BuildsFrom[LevelRules.Levels - 1] + 2);
            f.Reputation = 100;   // a firm licensed for the most floors, for the test
            int tall = FloorsLicensed + 1;
            if (!LevelRules.Allows(RivalLevel(firm), tall))
            {
                AbsorbPutBack(was);
                return Failed(AbsorbCheck, test, "reallife_bld_test_nothing", "the company's own licence covers " + FloorsLicensed + " floors and no firm's covers more");
            }
            var tender = new TenderFile { Id = -7, Source = TenderSource.Public, Area = tall * 300, State = TenderState.Open, Value = 4000000L * ConstructionGame.Prices / 1000L, Hours = 200 };
            string withFirm = TenderFloorsBlock(tender);
            bool needs = TenderNeedsFirm(tender, out int named) && named >= 0;
            tender.BidPermille = 1000;
            bool valid = PlayerBidValid(tender);
            var landmark = new TenderFile { Id = -8, Source = TenderSource.Landmark, Area = tall * 300, State = TenderState.Open, BidPermille = 1000 };
            bool landmarkRefused = TenderFloorsBlock(landmark) == TenderFloorsKey && !PlayerBidValid(landmark);
            var works = new TenderFile { Id = -9, Source = TenderSource.CityWorks, Area = tall * 300, State = TenderState.Open };
            bool worksOutside = !TenderNeedsFirm(works, out _);
            var project = new ProjectFile
            {
                Id = -5, Kind = ProjectKind.Contract, Source = TenderSource.Refit, CivicKind = 2, Use = BuildUse.Offices, Area = tall * 300, Storeys = tall, Stage = ProjectStage.Ready,
                PlansDone = true, Engineered = true, Planning = PlanningState.Granted, Estimate = 2000000L * ConstructionGame.Prices / 1000L, Hours = 160, Client = 0, Quality = 70
            };
            string start = StartBlock(project);
            bool onFirm = HireOn(project) && start == FloorsFirmKey;
            string hire = HireBlock(project);
            bool hireOk = hire == null || hire == "reallife_bld_answer_city_full";
            int count = Quotes(project, _quotes);
            int quoting = 0, firms = FirmCount();
            bool firmsOnly = count == BuildCatalogue.RivalCount;
            for (int r = 0; r < count; r++)
            {
                bool quotes = !TenderRules.IsNoBid(_quotes[r]);
                quoting += quotes ? 1 : 0;
                firmsOnly &= quotes == IsFirm(r);
            }
            int rival = -1;
            for (int r = 0; r < BuildCatalogue.RivalCount && rival < 0; r++)
            {
                rival = Owner(r) == AbsorbRules.Free ? r : -1;
            }
            string refusal = hire == null && rival >= 0 ? HireBuilder(project, rival, true) : "reallife_bld_answer_contract_firm_only";
            bool rivalRefused = refusal == "reallife_bld_answer_contract_firm_only" && project.Contractor < 0;
            // without the firm the same tender is refused, the same contract can be started by no one
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                _state.Rivals[r].Owner = AbsorbRules.Free;
            }
            string without = TenderFloorsBlock(tender);
            bool refused = without == TenderFloorsKey && !PlayerBidValid(tender) && !TenderNeedsFirm(tender, out _) && StartBlock(project) == FloorsKey && !HireOn(project);
            bool pass = withFirm == null && needs && valid && landmarkRefused && worksOutside && onFirm && hireOk && quoting == firms && firms > 0 && firmsOnly && rivalRefused && refused;
            Logger?.Warn(AbsorbCheck + test + "): a tender for " + tall + " floors above the company's " + FloorsLicensed + ", firm " + BuilderName(firm)
                         + (bought ? " (bought for the test)" : string.Empty) + " licensed for " + LevelRules.FloorsOf(LevelRules.Rival(f.Built, f.Reputation)) + ": "
                         + (withFirm == null ? "the bid allowed" : "the bid refused (" + withFirm + ")") + ", " + (valid ? "the award keeps it" : "the award voids it") + ", "
                         + (landmarkRefused ? "a landmark's still refused" : "a landmark's NOT refused") + ", "
                         + (onFirm ? "a won contract of that height says give it to the firm" : "a won contract of that height says " + start)
                         + ", " + (firmsOnly ? "only the firm quotes" : "the rivals quote too") + ", " + (rivalRefused ? "a rival is refused" : "a rival is NOT refused (" + refusal + ")") + ", "
                         + (refused ? "with no firm the tender is refused" : "with no firm the tender is NOT refused") + (pass ? ": PASS." : ": FAIL."));
            bool back = AbsorbPutBack(was);
            pass &= back;
            TestDone("a tender above your licence bid for with your own firm behind it, and put back", TabTenders, 0);
            return pass;
        }

                // ------------------------------------------------------------------ builders buying builders

        /// <summary>
        /// Test: two independent builders' talks begun, a day before they close, closed and fallen through (the player buying the target meanwhile), through the real code with no word to anyone,
        /// on the day's draw from the save's seed: deterministic, never more than two deals, the field kept, the target part of the buyer's group, the buyer known for its work too and standing
        /// higher, no deal in a session or with the option off. Every owner, record and talk is put back.
        /// </summary>
        public static bool TestAbsorbNpcNow()
        {
            const string test = "builders buying builders";
            ConstructionDirector d = AbsorbTestDirector(test);
            if (d == null)
            {
                return false;
            }
            try
            {
                return d.NpcThrough(test);
            }
            catch (Exception e)
            {
                d.Fault("a test (" + test + ")", e);
                return false;
            }
        }

        private bool NpcThrough(string test)
        {
            BeforeTest();
            AbsorbSnapshot was = AbsorbKeep();
            int builders = BuildCatalogue.RivalCount;
            var owners = new int[builders];
            var rich = new long[builders];
            var price = new long[builders];
            for (int r = 0; r < builders; r++)
            {
                owners[r] = _state.Rivals[r].Owner;
                rich[r] = 100000000L;
                price[r] = 5000000L;
            }
            int free = _state.FreeCount();
            // the draw: the same twice, from a day of the first look on, and none while the field is at its least
            int day = AbsorbRules.NpcFirstDay, buyer = -1, target = -1, struck = 0;
            for (int i = 0; i < 400 && buyer < 0; i++)
            {
                day = AbsorbRules.NpcFirstDay + i * AbsorbRules.NpcLookEvery;
                if (AbsorbRules.NpcDraw(_state.Seed, day, owners, rich, price, out int b, out int t))
                {
                    bool again = AbsorbRules.NpcDraw(_state.Seed, day, owners, rich, price, out int b2, out int t2) && b2 == b && t2 == t;
                    struck = again ? 1 : -1;
                    buyer = b;
                    target = t;
                }
            }
            bool fieldHeld = free - 1 >= AbsorbRules.FieldLeast;
            bool deterministic = fieldHeld ? buyer >= 0 && struck == 1 : buyer < 0;
            bool talksRight = true, closedRight = true, lapsedRight = true, bidsRight = true, none = true;
            string line;
            if (fieldHeld && buyer >= 0)
            {
                TalksBegin(buyer, target, day, true);
                talksRight = _state.Talking && _state.TalkBuyer == buyer && _state.TalkTarget == target && _state.TalkCloses == day + AbsorbRules.NpcTalksDays
                             && TalkNow(out int tb, out int tt, out int tc) && tb == buyer && tt == target && tc == _state.TalkCloses && TalkWords().Length > 0;
                TalksDay(day + AbsorbRules.NpcTalksDays - 1, true);
                talksRight &= _state.Talking;   // the day before it closes the talks go on
                // the player buys the target in the meantime: the talks fall through, nothing is bought by the builder
                _state.Rivals[target].Owner = AbsorbRules.Player;
                TalksDay(day + 1, true);
                lapsedRight = !_state.Talking && _state.AbsorbDeals == was.Deals && _state.Rivals[target].Owner == AbsorbRules.Player && _state.Rivals[buyer].Owner == AbsorbRules.Free;
                _state.Rivals[target].Owner = AbsorbRules.Free;
                // the talks again, to their end
                TalksBegin(buyer, target, day, true);
                int repBefore = _state.Rivals[buyer].Reputation;
                TalksDay(day + AbsorbRules.NpcTalksDays, true);
                int group = AbsorbRules.OwnerOfBuilder(buyer);
                Speciality also = _state.AlsoOf(buyer);
                bool second = BuildCatalogue.RivalSpeciality[target] == BuildCatalogue.RivalSpeciality[buyer] ? also == Speciality.None : also == BuildCatalogue.RivalSpeciality[target];
                closedRight = !_state.Talking && _state.Rivals[target].Owner == group && Owner(target) == group && _state.AbsorbDeals == was.Deals + 1 && _state.FreeCount() == free - 1
                              && Field() == free - 1
                              && _state.Rivals[buyer].Reputation == Math.Min(100, repBefore + AbsorbRules.NpcStanding) && second && (OutMask() & (1 << target)) != 0 && (OutMask() & (1 << buyer)) == 0
                              && _state.NextAbsorbDay >= day + AbsorbRules.NpcTalksDays + AbsorbRules.NpcDealLeast && _state.NextAbsorbDay <= day + AbsorbRules.NpcTalksDays + AbsorbRules.NpcDealMost
                              && !AbsorbRules.NpcLook(day + AbsorbRules.NpcTalksDays, _state.NextAbsorbDay, _state.AbsorbDeals, false)
                              && AbsorbRules.NpcLook(_state.NextAbsorbDay, _state.NextAbsorbDay, 0, false);
                // the builder known for its work too bids lower on it; the one that was bought bids no more
                if (also != Speciality.None)
                {
                    TenderBid with = TenderRules.RivalBid(_state.Seed, 5, buyer, 4000000L, 20, also, 0, also), without = TenderRules.RivalBid(_state.Seed, 5, buyer, 4000000L, 20, also, 0);
                    bidsRight = with.Price < without.Price;
                }
                int mask = OutMask();
                var bids = new TenderBid[builders];
                CommissionRules.Bids(_state.Seed, 9, 4000000L, 20, Speciality.Homes, null, bids, mask);
                bidsRight &= TenderRules.IsNoBid(bids[target]) && !TenderRules.IsNoBid(bids[buyer]);
                // no builder that owns another buys again, and none that is owned is bought
                for (int i = 0; i < builders; i++)
                {
                    owners[i] = _state.Rivals[i].Owner;
                }
                for (int i = 0; i < 200 && none; i++)
                {
                    if (AbsorbRules.NpcDraw(_state.Seed, day + 300 + i, owners, rich, price, out int b3, out int t3))
                    {
                        none &= b3 != buyer && b3 != target && t3 != buyer && t3 != target;
                    }
                }
                line = BuilderName(buyer) + " and " + BuilderName(target) + " on day " + day + ": the talks " + (talksRight ? "begun, held and told" : "WRONG") + ", "
                       + (lapsedRight ? "fell through when the player bought the target" : "did NOT fall through")
                       + ", " + (closedRight ? "closed with the target part of the buyer's group, " + AbsorbRules.NpcStanding + " higher in standing, the field at " + Field() : "did NOT close right")
                       + ", " + (bidsRight ? "the buyer bidding for the second work and the target out of the bids" : "the bids WRONG") + ", " + (none ? "never drawn again" : "drawn AGAIN");
            }
            else
            {
                line = "the field is at " + free + " independent builders, so no builder may be bought by another (" + (fieldHeld ? "no draw found" : "the rule holds") + ")";
            }
            // the rules' other edges: a session or the option off, no cash, a field at its least, two deals at the most
            bool edges = !AbsorbRules.NpcLook(day, 0, AbsorbRules.NpcMost, false) && !AbsorbRules.NpcLook(day, 0, 0, true) && !AbsorbRules.NpcLook(AbsorbRules.NpcFirstDay - 1, 0, 0, false)
                         && AbsorbRules.NpcEnds(day, day, false, 0, 0, 8) == NpcEnd.Lapses && AbsorbRules.NpcEnds(day, day, true, 0, 0, AbsorbRules.FieldLeast) == NpcEnd.Lapses
                         && AbsorbRules.NpcEnds(day, day + 1, true, 0, 0, 8) == NpcEnd.Waiting && AbsorbRules.NpcEnds(day, day, true, 0, 0, 8) == NpcEnd.Closes;
            for (int r = 0; r < builders; r++)
            {
                rich[r] = 0L;
            }
            for (int r = 0; r < builders; r++)
            {
                owners[r] = 0;
            }
            bool poor = true;
            for (int i = 0; i < 100; i++)
            {
                poor &= !AbsorbRules.NpcDraw(_state.Seed, day + i, owners, rich, price, out _, out _);
            }
            bool pass = deterministic && talksRight && lapsedRight && closedRight && bidsRight && none && edges && poor;
            Logger?.Warn(AbsorbCheck + test + "): " + line + "; " + (edges ? "the edges hold" : "an edge is WRONG") + ", "
                         + (poor ? "a builder without the cash never buys" : "a builder without the cash bought") + (pass ? ": PASS." : ": FAIL."));
            bool back = AbsorbPutBack(was);
            pass &= back;
            TestDone("two builders bought and sold each other for a moment, and put back", TabRivals, 0);
            return pass;
        }

        // The builders a snapshot of owners has as the player's.
        private static int CountOwned(int[] owners)
        {
            int n = 0;
            for (int i = 0; i < owners.Length; i++)
            {
                n += owners[i] == AbsorbRules.Player ? 1 : 0;
            }
            return n;
        }
    }
}

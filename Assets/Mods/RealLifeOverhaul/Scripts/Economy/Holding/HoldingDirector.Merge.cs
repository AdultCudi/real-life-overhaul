using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>
    /// Mergers and demergers at the HQ's desk: the papers drafted in the app, the signing, the clash that runs over four Mondays and the integration that is paid over sixty days. A
    /// merger is organisational: the buildings, staff and stock stay where they are, and what is one is the books, the head office, the purchasing and the cover.
    /// </summary>
    public sealed partial class HoldingDirector
    {
        /// <summary>The value of a company, whole money at today's prices: sixty days of profit of each of its businesses (the sale rules' own measure), never under nothing.</summary>
        internal long CompanyValue(int entity)
        {
            long sum = 0;
            for (int i = 0; _file != null && i < _file.Subs.Count; i++)
            {
                HoldingSub s = _file.Subs[i];
                if (s.Entity == entity)
                {
                    HoldingBiz b = BizAt(s.Place);
                    sum += Math.Max(0, b != null ? b.Profit30 * 2 : s.Value);
                }
            }
            return sum;
        }

        internal string EntityName(int entity)
        {
            HoldingEntity e = _file != null ? _file.Entity(entity) : null;
            if (e == null)
            {
                return "?";
            }
            if (!string.IsNullOrEmpty(e.Name))
            {
                return e.Name;
            }
            HoldingSub s = e.Members.Count > 0 ? _file.Sub(e.Members[0]) : null;
            return s != null && s.Name.Length > 0 ? s.Name : HoldingGame.AddressWords(e.Members.Count > 0 ? e.Members[0] : string.Empty);
        }

        private bool InvestorsIn(int entity)
        {
            for (int i = 0; _file != null && HoldingBridges.Investors != null && i < _file.Subs.Count; i++)
            {
                if (_file.Subs[i].Entity == entity && SafeInvestors(_file.Subs[i].Place))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool SafeInvestors(string place)
        {
            try
            {
                return HoldingBridges.Investors != null && HoldingBridges.Investors(place);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return true;   // a fault in the tech sector: nothing is merged on a guess
            }
        }

        /// <summary>Whether two companies may merge now, with every reason the rules have.</summary>
        internal MergeWhy MergeWhyNow(int a, int b)
        {
            if (!_running || _file == null || Save == null)
            {
                return MergeWhy.NoSuch;
            }
            return HoldingRules.MergeCheck(_file, a, b, Save.Day, InvestorsIn(a) || InvestorsIn(b), HoldingGame.InSession);
        }

        /// <summary>What merging two companies costs now, from the last read of the game.</summary>
        internal MergeQuote QuoteMerge(int a, int b)
        {
            long va = CompanyValue(a), vb = CompanyValue(b);
            long total = HoldingRules.IntegrationTotal(va, vb);
            return new MergeQuote
            {
                Fee = HoldingRules.MergeFee(va, vb, HoldingGame.Level), Integration = total, Daily = HoldingRules.IntegrationDaily(total),
                Distance = _file != null ? HoldingRules.EntityDistance(_file, a, b) : 0, Members = _file != null ? _file.MembersOf(a) + _file.MembersOf(b) : 0,
                Saved = HoldingRules.MergeSaving(HoldingGame.Level)
            };
        }

        /// <summary>Fills the Companies page's partner list for a company: every other company with what a merger would cost and why it cannot be signed, if it cannot.</summary>
        private void BuildPartners(HoldingFacts f, int entity)
        {
            f.Partners.Clear();
            f.CompanyNow = 0;
            HoldingFile g = _file;
            if (g == null || !g.Signed || entity <= 0 || g.Entity(entity) == null)
            {
                return;
            }
            f.CompanyNow = CompanyValue(entity);
            for (int i = 0; i < g.Concerns.Count; i++)
            {
                HoldingEntity e = g.Concerns[i];
                if (e.Id == entity)
                {
                    continue;
                }
                MergeQuote q = QuoteMerge(entity, e.Id);
                long under = HoldingRules.IntegrationRest(g, entity, e.Id, f.Day);   // what the two still owe on mergers of before: it is paid on with this one's
                HoldingSub first = e.Members.Count > 0 ? g.Sub(e.Members[0]) : null;
                MergeWhy why = MergeWhyNow(entity, e.Id);
                // refused for a firm's investors: whether the two boards can talk instead (the boards' talks, HoldingDirector.Talks.cs)
                BoardWhy board = why == MergeWhy.Investors ? TalksWhy(entity, e.Id, out _, out _) : BoardWhy.NoSuch;
                f.Partners.Add(new HoldingPartner
                {
                    Entity = e.Id, Name = EntityName(e.Id), Place = e.Members.Count > 0 ? e.Members[0] : string.Empty, Members = g.MembersOf(e.Id), Distance = q.Distance, Fee = q.Fee,
                    Integration = q.Integration + under, Daily = q.Daily + HoldingRules.IntegrationDaily(under), Saved = q.Saved, Why = why, Rest = HoldingRules.RestLeft(g, e.Id, f.Day),
                    Culture = first != null ? HoldingView.CultureWord(first.Culture, HoldingText.Words) : string.Empty, Board = board,
                    BoardRest = board == BoardWhy.Rest ? PairRest(entity, e.Id, f.Day) : 0
                });
            }
        }

        // ------------------------------------------------------------------------------------------------- the drafts

        private string MergeWhyKey(MergeWhy why)
        {
            switch (why)
            {
                case MergeWhy.NotPooled:
                    return "reallife_hold_merge_why_pool";
                case MergeWhy.Rest:
                    return "reallife_hold_merge_why_rest";
                case MergeWhy.TooBig:
                    return "reallife_hold_merge_why_big";
                case MergeWhy.Investors:
                    return "reallife_hold_merge_why_investors";
                case MergeWhy.Strained:
                    return "reallife_hold_why_strained";
                case MergeWhy.NotSeated:
                    return "reallife_hold_why_seat";
                case MergeWhy.InSession:
                    return "reallife_hold_why_session";
                case MergeWhy.Same:
                    return "reallife_hold_merge_why_same";
                default:
                    return "reallife_hold_why_gone";
            }
        }

        /// <summary>Drafts the merger of two companies, to be signed at the HQ's desk. False, with the key of the reason, when the rules do not allow it.</summary>
        public bool DraftMerge(int a, int b, out string why)
        {
            why = null;
            if (!_running || _file == null || Save == null || !_file.Seated)
            {
                why = "reallife_hold_why_seat";
                HoldingGame.Tell(NotificationType.Warning, why, null);
                return false;
            }
            ReadGame(Save.Day);
            Sync(Save.Day, false);
            MergeWhy rule = MergeWhyNow(a, b);
            if (rule != MergeWhy.Ok)
            {
                why = MergeWhyKey(rule);
                HoldingGame.Tell(NotificationType.Warning, why, HoldingGame.Data("days", Num(HoldingRules.RestLeft(_file, a, Save.Day)), "most", Num(HoldingCatalogue.EntityMost),
                    "pool", Num(HoldingCatalogue.MergePooledDays)));
                return false;
            }
            MergeQuote q = QuoteMerge(a, b);
            HoldingEntity ea = _file.Entity(a);
            string label = HoldingText.T("reallife_hold_merge_names", "a", EntityName(a), "b", EntityName(b));
            bool made = PutDraft((int)DraftKind.Merge, ea.Members.Count > 0 ? ea.Members[0] : string.Empty, label, q.Fee, a, b);
            if (!made)
            {
                why = "reallife_hold_why_none";
            }
            return made;
        }

        /// <summary>
        /// Whether a company may be split now: the rules' own answer, and that none of its tech firms stands on another's cap table (a merger the boards made is one table, and a
        /// table is not split).
        /// </summary>
        internal DemergeWhy DemergeWhyNow(int entity, int day)
        {
            DemergeWhy rule = HoldingRules.DemergeCheck(_file, entity, day, HoldingGame.InSession);
            return rule == DemergeWhy.Ok && JoinedIn(entity) ? DemergeWhy.Joined : rule;
        }

        private bool JoinedIn(int entity)
        {
            try
            {
                return HoldingRules.SharesTable(_file, entity, HoldingBridges.Joined);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return true;   // a fault in the tech sector: nothing is split on a guess
            }
        }

        // Once a day: which companies hold firms of one cap table, kept with them for the days the tech sector cannot be asked (a save from before the mark has it from its first day on).
        private void JoinedDay()
        {
            for (int i = 0; _file != null && i < _file.Concerns.Count; i++)
            {
                JoinedIn(_file.Concerns[i].Id);
            }
        }

        private static string DemergeWhyKey(DemergeWhy rule)
        {
            switch (rule)
            {
                case DemergeWhy.Joined:
                    return "reallife_board_demerge_why_joined";
                case DemergeWhy.NotMerged:
                    return "reallife_hold_demerge_why_one";
                case DemergeWhy.TooSoon:
                    return "reallife_hold_demerge_why_soon";
                case DemergeWhy.Strained:
                    return "reallife_hold_why_strained";
                case DemergeWhy.InSession:
                    return "reallife_hold_why_session";
                case DemergeWhy.NotSeated:
                    return "reallife_hold_why_seat";
                default:
                    return "reallife_hold_why_gone";
            }
        }

        /// <summary>Drafts the demerger of a merged company, to be signed at the HQ's desk. False, with the key of the reason, when the rules do not allow it.</summary>
        public bool DraftDemerge(int entity, out string why)
        {
            why = null;
            if (!_running || _file == null || Save == null || !_file.Seated)
            {
                why = "reallife_hold_why_seat";
                HoldingGame.Tell(NotificationType.Warning, why, null);
                return false;
            }
            ReadGame(Save.Day);
            Sync(Save.Day, false);
            DemergeWhy rule = DemergeWhyNow(entity, Save.Day);
            if (rule != DemergeWhy.Ok)
            {
                why = DemergeWhyKey(rule);
                HoldingGame.Tell(NotificationType.Warning, why, HoldingGame.Data("days", Num(HoldingRules.DemergeWait(_file, entity, Save.Day)), "after", Num(HoldingCatalogue.DemergeAfterDays)));
                return false;
            }
            HoldingEntity e = _file.Entity(entity);
            long fee = HoldingRules.DemergeFee(CompanyValue(entity), HoldingGame.Level);
            bool made = PutDraft((int)DraftKind.Demerge, e.Members.Count > 0 ? e.Members[0] : string.Empty, EntityName(entity), fee, entity, 0);
            if (!made)
            {
                why = "reallife_hold_why_none";
            }
            return made;
        }

        /// <summary>The price a merger or demerger paper would have now, whole money; -1 when a company it is about is gone.</summary>
        private long DealPriceNow(HoldingDraft d)
        {
            if (_file == null || _file.Entity(d.A) == null)
            {
                return -1;
            }
            if (d.Kind == DraftKind.Merge)
            {
                return _file.Entity(d.B) == null ? -1 : QuoteMerge(d.A, d.B).Fee;
            }
            return HoldingRules.DemergeFee(CompanyValue(d.A), HoldingGame.Level);
        }

        /// <summary>True while the rules still allow a merger or demerger paper in the tray.</summary>
        private bool DealAllowed(HoldingDraft d)
        {
            if (_file == null || Save == null)
            {
                return false;
            }
            if (d.Kind == DraftKind.Merge)
            {
                return MergeWhyNow(d.A, d.B) == MergeWhy.Ok;
            }
            return DemergeWhyNow(d.A, Save.Day) == DemergeWhy.Ok;
        }

        // ------------------------------------------------------------------------------------------------- the signing

        private HoldingSigned SignMerge(HoldingDraft d, long fee, long hallFee, bool hall, int day, out string[] pairs)
        {
            HoldingFile f = _file;
            pairs = new string[0];
            string nameA = EntityName(d.A), nameB = EntityName(d.B);
            MergeQuote q = QuoteMerge(d.A, d.B);
            var places = new List<string>(8);
            for (int i = 0; i < f.Subs.Count; i++)
            {
                if (f.Subs[i].Entity == d.A || f.Subs[i].Entity == d.B)
                {
                    places.Add(f.Subs[i].Place);
                }
            }
            string hq = HqNameOf(f.HqPlace);
            if (!HoldingGame.Take(fee, HoldingGame.MergeKey, nameA + " + " + nameB, f.HqPlace, false))
            {
                return null;
            }
            HoldingGame.Take(hallFee, HoldingGame.HallKey, hq, f.HqPlace, true);
            MergeDone done = HoldingRules.Merge(f, d.A, d.B, day, hall, q.Daily);
            int shops;
            int staff = Lift(places, -done.Points, out shops);
            f.Add(LogKind.Merged, day, nameA + " + " + nameB, fee, done.Distance);
            f.Add(LogKind.DraftSigned, day, d.Label, fee + hallFee);
            pairs = new[]
            {
                "a", nameA, "b", nameB, "fee", HoldingGame.Money(fee), "hall", HoldingGame.Money(hallFee), "daily", HoldingGame.Money(done.Daily), "days", Num(HoldingCatalogue.IntegrationDays),
                "staff", Num(staff), "shops", Num(shops), "points", Num(done.Points), "saved", HoldingGame.Money(q.Saved), "n", Num(done.Members)
            };
            string key = done.Distance == 0 ? "reallife_hold_sign_merge_same" : hall ? "reallife_hold_sign_merge_hall" : "reallife_hold_sign_merge";
            return new HoldingSigned { Key = key, Pairs = pairs, Cost = fee + hallFee };
        }

        private HoldingSigned SignDemerge(HoldingDraft d, long fee, long hallFee, bool hall, int day, out string[] pairs)
        {
            HoldingFile f = _file;
            pairs = new string[0];
            string name = EntityName(d.A);
            var places = new List<string>(4);
            for (int i = 0; i < f.Subs.Count; i++)
            {
                if (f.Subs[i].Entity == d.A)
                {
                    places.Add(f.Subs[i].Place);
                }
            }
            int members = places.Count;
            if (!HoldingGame.Take(fee, HoldingGame.DemergeKey, name, f.HqPlace, false))
            {
                return null;
            }
            HoldingGame.Take(hallFee, HoldingGame.HallKey, HqNameOf(f.HqPlace), f.HqPlace, true);
            int points = HoldingRules.Demerge(f, d.A, day);
            if (hall)
            {
                points = HoldingRules.Scale(points, HoldingCatalogue.TownHallBp);
            }
            int shops;
            int staff = Lift(places, -points, out shops);
            f.Add(LogKind.Demerged, day, name, fee, members);
            f.Add(LogKind.DraftSigned, day, d.Label, fee + hallFee);
            pairs = new[]
            {
                "name", name, "fee", HoldingGame.Money(fee), "hall", HoldingGame.Money(hallFee), "n", Num(members), "days", Num(HoldingCatalogue.DemergeRestDays), "staff", Num(staff),
                "shops", Num(shops), "points", Num(points)
            };
            return new HoldingSigned { Key = hall ? "reallife_hold_sign_demerge_hall" : "reallife_hold_sign_demerge", Pairs = pairs, Cost = fee + hallFee };
        }

        /// <summary>The staff of some businesses feel their mood move (a negative number lowers it): how many were moved, at how many businesses.</summary>
        private int Lift(List<string> places, int points, out int shops)
        {
            shops = 0;
            int staff = 0;
            if (points == 0 || HoldingBridges.Mood == null)
            {
                return 0;
            }
            for (int i = 0; i < places.Count; i++)
            {
                int moved = 0;
                try
                {
                    moved = HoldingBridges.Mood(places[i], points);
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
                staff += moved;
                shops += moved > 0 ? 1 : 0;
            }
            return staff;
        }

        // ------------------------------------------------------------------------------------------------- the days after a merger

        /// <summary>
        /// The Mondays of every company's clash between the day last run and today: its staff lose mood by the clash's rule, once for each Monday, with one notice for the company.
        /// </summary>
        private void ClashDays(int prev, int day)
        {
            HoldingFile f = _file;
            for (int d = Math.Max(prev + 1, day - 30); d <= day; d++)
            {
                if (!HoldingRules.IsMonday(d))
                {
                    continue;
                }
                for (int i = 0; i < f.Concerns.Count; i++)
                {
                    HoldingEntity e = f.Concerns[i];
                    int points = HoldingRules.ClashStep(f, e, d);
                    if (points <= 0)
                    {
                        continue;
                    }
                    var places = new List<string>(4);
                    for (int s = 0; s < f.Subs.Count; s++)
                    {
                        if (f.Subs[s].Entity == e.Id)
                        {
                            places.Add(f.Subs[s].Place);
                        }
                    }
                    int shops;
                    int staff = Lift(places, -points, out shops);
                    string name = EntityName(e.Id);
                    f.Add(LogKind.Clash, d, name, points, e.ClashSteps);
                    if (staff > 0)
                    {
                        HoldingGame.Tell(NotificationType.Warning, "reallife_hold_note_clash", HoldingGame.Data("name", name, "staff", Num(staff), "points", Num(points), "n", Num(e.ClashSteps),
                            "of", Num(HoldingCatalogue.ClashMondays)), () => Open(TabCompanies));
                    }
                }
            }
        }

        /// <summary>The integration's cost for the days since the last day run: paid at the HQ; false, and its days put back on the end of it, when the cash cannot meet it.</summary>
        private bool IntegrationDay(int prev, int day)
        {
            HoldingFile f = _file;
            long owed = HoldingRules.IntegrationOwed(f, prev, day);
            if (owed <= 0)
            {
                return true;
            }
            if (HoldingGame.Take(owed, HoldingGame.IntegrationKey, HeadName(f), f.HqPlace, false))
            {
                return true;
            }
            HoldingRules.IntegrationDelay(f, prev, day);
            HoldingGame.Tell(NotificationType.Warning, "reallife_hold_note_integration_unpaid", HoldingGame.Data("amount", HoldingGame.Money(owed)), () => Open(TabCompanies));
            return false;
        }

        // ------------------------------------------------------------------------------------------------- what the other features ask

        /// <summary>The hosting a linked tech firm's own cloud takes off its list price, thousandths; 0 for a firm with no link or while the group does not act.</summary>
        public static int HostingOff(string place)
        {
            HoldingDirector d = Instance;
            return d != null && ActsFor(d) ? HoldingRules.HostingOffAt(d._file, place, d.SaveDay) : 0;
        }

        /// <summary>The share of a synergy that passes from one business to another, per mille; 0 when they are not linked or the group does not act.</summary>
        public static int LinkShare(string a, string b)
        {
            HoldingDirector d = Instance;
            return d != null && ActsFor(d) ? HoldingRules.LinkShare(d._file, a, b, d.SaveDay) : 0;
        }

        /// <summary>
        /// The places of the businesses linked to one, put into the caller's list, and the share of a synergy that passes between them and it, per mille; 0 when none is or the group does not act.
        /// </summary>
        public static int LinkedPlaces(string place, List<string> into)
        {
            HoldingDirector d = Instance;
            return d != null && ActsFor(d) ? HoldingRules.LinkedPlaces(d._file, place, d.SaveDay, into) : 0;
        }

        /// <summary>What a merged company's premiums fall by at a business, thousandths; 0 for one in no merged company.</summary>
        public static int CoverCut(string place)
        {
            HoldingDirector d = Instance;
            return d != null && ActsFor(d) ? HoldingRules.CoverCutAt(d._file, place, d.SaveDay) : 0;
        }

        /// <summary>The place whose licence stands for a business's; null for none.</summary>
        public static string LicenceLead(string place)
        {
            HoldingDirector d = Instance;
            return d != null && ActsFor(d) ? HoldingRules.LicenceLeadOf(d._file, place) : null;
        }

        private static bool ActsFor(HoldingDirector d) => d._running && !d._broken && d._file != null && Settings.EconomyHolding && !GoingPublic.InSession && d.SaveDay > 0;

        private int SaveDay => Save != null ? Save.Day : 0;

        // What each synergy saved: counted as the other features apply them, yesterday's and since the game was loaded. Not saved.
        private readonly long[] _savedToday = new long[HoldingCatalogue.Synergies], _savedLast = new long[HoldingCatalogue.Synergies], _savedTotal = new long[HoldingCatalogue.Synergies];

        /// <summary>
        /// A synergy saved some money (whole money at today's prices): 0 hosting, 1 purchasing, 2 cross-promotion, 3 cover and licences; or gave research points (4, the pooled lab, in thousandths
        /// of a point). Counted for the Synergies tab only.
        /// </summary>
        public static void Saved(int kind, long money)
        {
            HoldingDirector d = Instance;
            if (d != null && ActsFor(d) && kind >= 0 && kind < HoldingCatalogue.Synergies && money > 0)
            {
                d._savedToday[kind] += money;
                d._savedTotal[kind] += money;
            }
        }

        private void RollSaved()
        {
            for (int i = 0; i < HoldingCatalogue.Synergies; i++)
            {
                _savedLast[i] = _savedToday[i];
                _savedToday[i] = 0;
            }
        }

        internal string MembersText(int entity)
        {
            var text = new System.Text.StringBuilder(64);
            for (int i = 0; _file != null && i < _file.Subs.Count; i++)
            {
                if (_file.Subs[i].Entity == entity)
                {
                    text.Append(text.Length > 0 ? ", " : string.Empty).Append(_file.Subs[i].Name.Length > 0 ? _file.Subs[i].Name : HoldingGame.AddressWords(_file.Subs[i].Place));
                }
            }
            return text.ToString();
        }

        /// <summary>Fills the Synergies tab's five rows from the group as it stands.</summary>
        private void BuildSynergies(HoldingFacts f, int day)
        {
            f.Synergies.Clear();
            HoldingFile g = _file;
            if (g == null || !g.Seated)
            {
                return;
            }
            int linked = 0, techLinked = 0, merged = 0, cut = 0;
            bool cloud = SafeBool(HoldingBridges.CloudUp);
            for (int i = 0; i < g.Subs.Count; i++)
            {
                HoldingSub s = g.Subs[i];
                bool link = HoldingRules.HasLink(g, s.Place);
                linked += link ? 1 : 0;
                techLinked += link && HoldingBridges.IsTech != null && SafeIsTech(s.Place) ? 1 : 0;
                int c = HoldingRules.CoverCutAt(g, s.Place, day);
                merged += c > 0 ? 1 : 0;
                cut = Math.Max(cut, c);
            }
            int share = HoldingRules.Capture(g, day);
            int off = HoldingCatalogue.HostingOff * share / 1000;
            f.Linked = linked;
            f.Synergies.Add(new HoldingSynergyFacts
            {
                Kind = 0, Active = cloud && techLinked > 0, Count = techLinked, Param = HoldingCatalogue.HostingOwn - off, Last = _savedLast[0], Total = _savedTotal[0]
            });
            f.Synergies.Add(new HoldingSynergyFacts { Kind = 1, Active = linked > 1, Count = linked, Param = HoldingCatalogue.SupplyOff * share / 1000, Last = _savedLast[1], Total = _savedTotal[1] });
            f.Synergies.Add(new HoldingSynergyFacts
            {
                Kind = 2, Active = linked > 1, Count = linked, Param = HoldingCatalogue.HaloBp * share / 10000, Last = _savedLast[2], Total = _savedTotal[2]
            });
            f.Synergies.Add(new HoldingSynergyFacts { Kind = 3, Active = merged > 0, Count = merged, Param = cut, Last = _savedLast[3], Total = _savedTotal[3] });
            f.Synergies.Add(LabSynergy(g, day, share));
        }

        private static bool SafeIsTech(string place)
        {
            try
            {
                return HoldingBridges.IsTech != null && HoldingBridges.IsTech(place);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return false;
            }
        }

        // ------------------------------------------------------------------------------------------------- the tests

        /// <summary>Merges the first two companies now, with the clash: the fee, the integration and the mood all as at a signing without the desk.</summary>
        public void TestMerge()
        {
            if (!TestReady("Holding merge"))
            {
                return;
            }
            TestGuard("merge", () =>
            {
                if (_file == null || !_file.Seated || _file.Concerns.Count < 2)
                {
                    TestRefusals.TellKey(Logger, "Holding merge", "reallife_hold_test_no_two");
                    return;
                }
                BeforeTest();
                int day = Save.Day;
                HoldingEntity a = null, b = null;
                for (int i = 0; i < _file.Concerns.Count && b == null; i++)
                {
                    for (int j = i + 1; j < _file.Concerns.Count && b == null; j++)
                    {
                        if (_file.MembersOf(_file.Concerns[i].Id) + _file.MembersOf(_file.Concerns[j].Id) <= HoldingCatalogue.EntityMost)
                        {
                            a = _file.Concerns[i];
                            b = _file.Concerns[j];
                        }
                    }
                }
                if (a == null || b == null)
                {
                    TestRefusals.TellKey(Logger, "Holding merge", "reallife_hold_merge_why_big");
                    return;
                }
                for (int i = 0; i < _file.Subs.Count; i++)
                {
                    HoldingSub s = _file.Subs[i];
                    if (s.Entity == a.Id || s.Entity == b.Id)
                    {
                        s.InPool = true;
                        s.Pending = -1;
                        s.PoolSince = day - HoldingCatalogue.MergePooledDays;
                    }
                }
                a.LastMerge = b.LastMerge = 0;
                a.DemergeRest = b.DemergeRest = 0;
                _file.Draft.Kind = DraftKind.None;
                HoldingRules.PutDraft(_file, (int)DraftKind.Merge, a.Members.Count > 0 ? a.Members[0] : string.Empty, HoldingText.T("reallife_hold_merge_names", "a", EntityName(a.Id),
                    "b", EntityName(b.Id)), QuoteMerge(a.Id, b.Id).Fee, day, a.Id, b.Id);
                if (HoldingGame.Cash < QuoteMerge(a.Id, b.Id).Fee)
                {
                    HoldingRules.Discard(_file.Draft);
                    TestRefusals.TellKey(Logger, "Holding merge", "reallife_hold_why_cash");
                    return;
                }
                if (SignMergeNow(out string key, out string[] pairs))
                {
                    HoldingGame.Tell(NotificationType.Info, key, HoldingGame.Data(pairs), () => Open(TabCompanies));
                    TestDone(HoldingText.T("reallife_hold_test_merged", "a", pairs[1], "b", pairs[3]), TabCompanies);
                }
                else
                {
                    HoldingRules.Discard(_file.Draft);
                    TestRefusals.TellKey(Logger, "Holding merge", key);
                }
            });
        }

        // The test's signing: the desk's own, at the group's HQ.
        private bool SignMergeNow(out string key, out string[] pairs)
        {
            return SignSession(_file.HqPlace, string.Empty, 0, out key, out pairs);
        }

        /// <summary>Splits the first merged company now: the fee, the rest and the clash as at a signing.</summary>
        public void TestDemerge()
        {
            if (!TestReady("Holding demerge"))
            {
                return;
            }
            TestGuard("demerge", () =>
            {
                HoldingEntity merged = null;
                for (int i = 0; _file != null && i < _file.Concerns.Count && merged == null; i++)
                {
                    merged = _file.MembersOf(_file.Concerns[i].Id) >= 2 ? _file.Concerns[i] : null;
                }
                if (_file == null || !_file.Seated || merged == null)
                {
                    TestRefusals.TellKey(Logger, "Holding demerge", "reallife_hold_test_no_merged");
                    return;
                }
                BeforeTest();
                merged.LastMerge = Math.Min(merged.LastMerge, Save.Day - HoldingCatalogue.DemergeAfterDays);
                HoldingRules.PutDraft(_file, (int)DraftKind.Demerge, merged.Members.Count > 0 ? merged.Members[0] : string.Empty, EntityName(merged.Id),
                    HoldingRules.DemergeFee(CompanyValue(merged.Id), HoldingGame.Level), Save.Day, merged.Id, 0);
                if (HoldingGame.Cash < _file.Draft.Price)
                {
                    HoldingRules.Discard(_file.Draft);
                    TestRefusals.TellKey(Logger, "Holding demerge", "reallife_hold_why_cash");
                    return;
                }
                if (SignMergeNow(out string key, out string[] pairs))
                {
                    HoldingGame.Tell(NotificationType.Info, key, HoldingGame.Data(pairs), () => Open(TabCompanies));
                    TestDone(HoldingText.T("reallife_hold_test_demerged", "name", pairs.Length > 1 ? pairs[1] : "?"), TabCompanies);
                }
                else
                {
                    HoldingRules.Discard(_file.Draft);
                    TestRefusals.TellKey(Logger, "Holding demerge", key);
                }
            });
        }
    }
}

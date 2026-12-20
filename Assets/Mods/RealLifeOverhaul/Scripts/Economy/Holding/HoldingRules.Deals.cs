using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>Why two companies cannot be merged, or Ok.</summary>
    public enum MergeWhy
    {
        Ok = 0, NoSuch = 1, Same = 2, NotSeated = 3, Strained = 4, NotPooled = 5, Rest = 6, TooBig = 7, Investors = 8, InSession = 9
    }

    /// <summary>Why a company cannot be split, or Ok.</summary>
    public enum DemergeWhy
    {
        Ok = 0, NoSuch = 1, NotMerged = 2, TooSoon = 3, NotSeated = 4, Strained = 5, InSession = 6,
        Joined = 7      // two of its tech firms stand on one cap table since their boards merged them: said by the director, never by DemergeCheck
    }

    /// <summary>What a merger of two companies costs and does, worked out from what the director read.</summary>
    public struct MergeQuote
    {
        public long Fee;                // the merger fee, whole money at today's prices
        public long Integration;        // the integration's total, booked over IntegrationDays
        public long Daily;             // ...and what it costs a day
        public int Distance;            // the culture distance of the two companies, 0 to 2
        public int Members;             // the businesses the merged company would hold
        public long Saved;              // what the one head office saves a day against two
    }

    /// <summary>What a merger signed did: the mood points each employee of the two companies lost, and the integration's daily cost.</summary>
    public struct MergeDone
    {
        public int Distance, Points;
        public long Daily;
        public int Members;
    }

    /// <summary>One synergy's inputs for a company on a day: what it takes and what it spends where a synergy saves, whole money at today's prices, for <see cref="HoldingRules.Benefit"/>.</summary>
    public struct SynergyProfile
    {
        public string Place;
        public long Takings;            // a day's takings
        public long Hosting;            // a day's hosting bill, for a tech firm of a linked cloud, at the player's own cloud's rate
        public long Supply;             // a day's supply bought from suppliers
        public long Premiums;           // a day's insurance premiums
        public int CampaignPercent;     // the footfall a campaign adds here, per cent, 0 with none
        public long LabOwn;             // a tech firm's research income a day with no pooling, thousandths of a point; 0 for a business with no lab
        public long LabOthers;          // the research income of the other labs linked to it, thousandths of a point a day
    }

    /// <summary>
    /// Mergers, demergers, the culture clash, the integration and the five synergies (stage C of the group). A merger is organisational: the companies' buildings, staff and stock stay
    /// where they are, and what is one is the books, the head office, the purchasing and the cover. Whole numbers only. Game-free. COST: loops over at most 24 subsidiaries.
    /// </summary>
    public static partial class HoldingRules
    {
        // ------------------------------------------------------------------------------------------------- culture

        /// <summary>
        /// How far apart two cultures are, 0 to 2: the same is 0, retail, food and leisure are each a step from one another, and every other pair is two apart. Symmetric. The cultures are
        /// the Ventures sector of the business's type: retail 0, food 1, office 2, leisure 3, industry 4.
        /// </summary>
        public static int CultureDistance(int a, int b)
        {
            a = HoldingCatalogue.Clamp(a, 0, 4);
            b = HoldingCatalogue.Clamp(b, 0, 4);
            if (a == b)
            {
                return 0;
            }
            bool near = (a == 0 || a == 1 || a == 3) && (b == 0 || b == 1 || b == 3);
            return near ? 1 : 2;
        }

        /// <summary>The distance between two companies: the greatest distance between a business of one and a business of the other.</summary>
        public static int EntityDistance(HoldingFile f, int a, int b)
        {
            int most = 0;
            for (int i = 0; f != null && i < f.Subs.Count; i++)
            {
                if (f.Subs[i].Entity != a)
                {
                    continue;
                }
                for (int j = 0; j < f.Subs.Count; j++)
                {
                    if (f.Subs[j].Entity == b)
                    {
                        most = Math.Max(most, CultureDistance(f.Subs[i].Culture, f.Subs[j].Culture));
                    }
                }
            }
            return most;
        }

        /// <summary>The greatest distance between two businesses of one company; 0 for a company of one.</summary>
        public static int InnerDistance(HoldingFile f, int entity)
        {
            int most = 0;
            for (int i = 0; f != null && i < f.Subs.Count; i++)
            {
                for (int j = i + 1; j < f.Subs.Count; j++)
                {
                    if (f.Subs[i].Entity == entity && f.Subs[j].Entity == entity)
                    {
                        most = Math.Max(most, CultureDistance(f.Subs[i].Culture, f.Subs[j].Culture));
                    }
                }
            }
            return most;
        }

        /// <summary>True on a Monday: the game's day 1 is a Monday.</summary>
        public static bool IsMonday(int day) => day >= 1 && (day - 1) % 7 == 0;

        // ------------------------------------------------------------------------------------------------- the price of a merger

        /// <summary>The merger fee at a price level: its share of the two companies' combined value, never under the least.</summary>
        public static long MergeFee(long valueA, long valueB, int level)
        {
            long share = (Math.Max(0, valueA) + Math.Max(0, valueB)) * HoldingCatalogue.MergeFeeBp / 10000;
            return Math.Max(PriceRules.At(HoldingCatalogue.MergeFeeLeast, level), share);
        }

        /// <summary>The integration's total: a further share of the same combined value.</summary>
        public static long IntegrationTotal(long valueA, long valueB) => (Math.Max(0, valueA) + Math.Max(0, valueB)) * HoldingCatalogue.IntegrationBp / 10000;

        /// <summary>The integration's cost a day over its days, rounded up so that it is never less than the total.</summary>
        public static long IntegrationDaily(long total) => total <= 0 ? 0 : (total + HoldingCatalogue.IntegrationDays - 1) / HoldingCatalogue.IntegrationDays;

        /// <summary>The demerger fee at a price level: its share of the company's value, never under the least.</summary>
        public static long DemergeFee(long value, int level)
        {
            return Math.Max(PriceRules.At(HoldingCatalogue.DemergeFeeLeast, level), Math.Max(0, value) * HoldingCatalogue.DemergeFeeBp / 10000);
        }

        /// <summary>What one head office saves a day against two for a merger: the dearer company's cost is cut to a further member's share.</summary>
        public static long MergeSaving(int level)
        {
            return PriceRules.At(HoldingCatalogue.HeadDay, level) * (10000 - HoldingCatalogue.MergedMemberHeadBp) / 10000;
        }

        // ------------------------------------------------------------------------------------------------- may they merge

        /// <summary>
        /// Whether two companies may be merged: both there and apart, the group seated and not strained, every business of both in the pool for at least the pooled days, neither in a
        /// rest from a merger or a demerger, together at most <see cref="HoldingCatalogue.EntityMost"/> businesses, and no tech firm with outside investors among them.
        /// </summary>
        public static MergeWhy MergeCheck(HoldingFile f, int a, int b, int day, bool investors, bool inSession)
        {
            if (inSession)
            {
                return MergeWhy.InSession;
            }
            HoldingEntity ea = f != null ? f.Entity(a) : null, eb = f != null ? f.Entity(b) : null;
            if (ea == null || eb == null)
            {
                return MergeWhy.NoSuch;
            }
            if (a == b)
            {
                return MergeWhy.Same;
            }
            if (!f.Seated)
            {
                return MergeWhy.NotSeated;
            }
            if (f.Strained)
            {
                return MergeWhy.Strained;
            }
            if (investors)
            {
                return MergeWhy.Investors;
            }
            if (f.MembersOf(a) + f.MembersOf(b) > HoldingCatalogue.EntityMost)
            {
                return MergeWhy.TooBig;
            }
            if (day < ea.DemergeRest || day < eb.DemergeRest || (ea.LastMerge > 0 && day < ea.LastMerge + HoldingCatalogue.MergeRestDays)
                || (eb.LastMerge > 0 && day < eb.LastMerge + HoldingCatalogue.MergeRestDays))
            {
                return MergeWhy.Rest;
            }
            for (int i = 0; i < f.Subs.Count; i++)
            {
                HoldingSub s = f.Subs[i];
                if ((s.Entity == a || s.Entity == b) && (!s.InPool || s.Pending == 0 || day - s.PoolSince < HoldingCatalogue.MergePooledDays))
                {
                    return MergeWhy.NotPooled;
                }
            }
            return MergeWhy.Ok;
        }

        /// <summary>The days a company still rests from a merger or a demerger; 0 when it may merge.</summary>
        public static int RestLeft(HoldingFile f, int entity, int day)
        {
            HoldingEntity e = f != null ? f.Entity(entity) : null;
            if (e == null)
            {
                return 0;
            }
            int merge = e.LastMerge > 0 ? e.LastMerge + HoldingCatalogue.MergeRestDays - day : 0;
            return Math.Max(0, Math.Max(e.DemergeRest - day, merge));
        }

        /// <summary>The days before a merged company may be split; 0 when it may.</summary>
        public static int DemergeWait(HoldingFile f, int entity, int day)
        {
            HoldingEntity e = f != null ? f.Entity(entity) : null;
            return e == null ? 0 : Math.Max(0, e.LastMerge + HoldingCatalogue.DemergeAfterDays - day);
        }

        public static DemergeWhy DemergeCheck(HoldingFile f, int entity, int day, bool inSession)
        {
            if (inSession)
            {
                return DemergeWhy.InSession;
            }
            HoldingEntity e = f != null ? f.Entity(entity) : null;
            if (e == null)
            {
                return DemergeWhy.NoSuch;
            }
            if (!f.Seated)
            {
                return DemergeWhy.NotSeated;
            }
            if (f.MembersOf(entity) < 2)
            {
                return DemergeWhy.NotMerged;
            }
            if (f.Strained)
            {
                return DemergeWhy.Strained;
            }
            return DemergeWait(f, entity, day) > 0 ? DemergeWhy.TooSoon : DemergeWhy.Ok;
        }

        // ------------------------------------------------------------------------------------------------- the merger and the demerger

        /// <summary>
        /// Two companies merge: the second's businesses join the first, which keeps its name. The clash is set (its Mondays are worked out day by day, see <see cref="ClashStep"/>),
        /// the integration's daily cost and its last day are set, and the first company starts its rest. What either still owes on the integration of a merger before is spread over the new one's
        /// days with it (<see cref="IntegrationRest"/>), so nothing of it is forgiven. The mood points each employee of both companies loses at once are returned.
        /// A town hall at the signing halves the clash.
        /// </summary>
        public static MergeDone Merge(HoldingFile f, int a, int b, int day, bool hall, long dailyIntegration)
        {
            HoldingEntity ea = f.Entity(a), eb = f.Entity(b);
            int distance = EntityDistance(f, a, b);
            long under = IntegrationRest(f, a, b, day);
            for (int i = 0; i < f.Subs.Count; i++)
            {
                if (f.Subs[i].Entity == b)
                {
                    f.Subs[i].Entity = a;
                }
            }
            for (int i = 0; i < eb.Members.Count; i++)
            {
                if (!ea.Members.Contains(eb.Members[i]))
                {
                    ea.Members.Add(eb.Members[i]);
                }
            }
            f.Concerns.Remove(eb);
            ea.Joined |= eb.Joined;
            ea.LastMerge = day;
            ea.ClashDistance = distance;
            ea.ClashSteps = 0;
            ea.ClashUntil = distance > 0 ? day + HoldingCatalogue.ClashDays : 0;
            ea.TownHall = hall;
            ea.IntegrationEnd = day + HoldingCatalogue.IntegrationDays;
            ea.IntegrationDay = Math.Max(0, dailyIntegration) + IntegrationDaily(under);
            int points = Scale(HoldingCatalogue.ClashSign * distance, hall ? HoldingCatalogue.TownHallBp : 10000);
            return new MergeDone { Distance = distance, Points = points, Daily = ea.IntegrationDay, Members = ea.Members.Count };
        }

        /// <summary>
        /// Whether a business bought may be merged straight into a company: the company there, the group seated and not strained, the company not resting from a merger or a demerger, and
        /// room in it for one more. A business bought has no month in the pool to show, so that rule is not asked.
        /// </summary>
        public static MergeWhy MergeInCheck(HoldingFile f, int entity, int day, bool inSession)
        {
            if (inSession)
            {
                return MergeWhy.InSession;
            }
            if (f == null || f.Entity(entity) == null)
            {
                return MergeWhy.NoSuch;
            }
            if (!f.Seated)
            {
                return MergeWhy.NotSeated;
            }
            if (f.Strained)
            {
                return MergeWhy.Strained;
            }
            if (f.MembersOf(entity) + 1 > HoldingCatalogue.EntityMost)
            {
                return MergeWhy.TooBig;
            }
            return RestLeft(f, entity, day) > 0 ? MergeWhy.Rest : MergeWhy.Ok;
        }

        /// <summary>
        /// A business bought is merged straight into a company: it joins the group as a company of its own, in the pool, and merges into the chosen one with the clash and the integration of
        /// any merger (a town hall at the signing halves the clash). Nothing is done, and the default is returned, if the group already holds the place or is full.
        /// </summary>
        public static MergeDone MergeIn(HoldingFile f, int entity, string place, string name, int culture, int day, long value, bool hall, long dailyIntegration)
        {
            HoldingSub s = Register(f, place, name, culture, day, value, HowCame.BoughtMerged, true);
            return s == null ? default(MergeDone) : Merge(f, entity, s.Entity, day, hall, dailyIntegration);
        }

        /// <summary>A number of points taken down to a share in basis points, rounded to the nearest.</summary>
        public static int Scale(int points, int bp) => (int)(((long)Math.Max(0, points) * Math.Max(0, bp) + 5000) / 10000);

        /// <summary>
        /// One Monday of a merger's clash worked out: the mood points each employee of the company loses, or 0 when this day is no step of it (not a Monday, not while the clash runs,
        /// the four done). A town hall at the signing halves it; a board's town hall in force halves it again, and a written note in force takes a quarter off.
        /// </summary>
        public static int ClashStep(HoldingFile f, HoldingEntity e, int day)
        {
            if (f == null || e == null || e.ClashDistance <= 0 || e.ClashSteps >= HoldingCatalogue.ClashMondays || day <= e.LastMerge || day >= e.ClashUntil || !IsMonday(day))
            {
                return 0;
            }
            e.ClashSteps++;
            int bp = e.TownHall ? HoldingCatalogue.TownHallBp : 10000;
            Care care = day < f.CareUntil ? f.Care : Care.Nothing;
            bp = (int)((long)bp * (care == Care.TownHall ? HoldingCatalogue.TownHallBp : care == Care.Note ? 10000 - HoldingCatalogue.NoteBp : 10000) / 10000);
            return Scale(HoldingCatalogue.ClashMonday * e.ClashDistance, bp);
        }

        /// <summary>What the integration of every company costs between the day last run and today, both counted from the day after the first: whole money.</summary>
        public static long IntegrationOwed(HoldingFile f, int prevDay, int day)
        {
            long sum = 0;
            for (int i = 0; f != null && i < f.Concerns.Count; i++)
            {
                HoldingEntity e = f.Concerns[i];
                int days = Math.Min(day, e.IntegrationEnd) - Math.Max(prevDay, e.LastMerge);
                sum += days > 0 ? e.IntegrationDay * days : 0;
            }
            return sum;
        }

        /// <summary>The integration could not be paid for the days between: each company's integration runs that many days longer, so nothing is forgiven.</summary>
        public static void IntegrationDelay(HoldingFile f, int prevDay, int day)
        {
            for (int i = 0; f != null && i < f.Concerns.Count; i++)
            {
                HoldingEntity e = f.Concerns[i];
                int days = Math.Min(day, e.IntegrationEnd) - Math.Max(prevDay, e.LastMerge);
                e.IntegrationEnd += days > 0 && e.IntegrationDay > 0 ? days : 0;
            }
        }

        /// <summary>Days of integration a company still has to pay; 0 when it is done.</summary>
        public static int IntegrationLeft(HoldingFile f, int entity, int day)
        {
            HoldingEntity e = f != null ? f.Entity(entity) : null;
            return e == null || e.IntegrationDay <= 0 ? 0 : Math.Max(0, e.IntegrationEnd - Math.Max(day, e.LastMerge));
        }

        /// <summary>What two companies still owe on the integrations of the mergers they have made, whole money: a merger of the two takes it along. 0 for a company that is not there.</summary>
        public static long IntegrationRest(HoldingFile f, int a, int b, int day)
        {
            HoldingEntity ea = f != null ? f.Entity(a) : null, eb = f != null && b != a ? f.Entity(b) : null;
            return (ea != null ? ea.IntegrationDay * IntegrationLeft(f, a, day) : 0L) + (eb != null ? eb.IntegrationDay * IntegrationLeft(f, b, day) : 0L);
        }

        /// <summary>
        /// Whether two firms of a company stand on one cap table since their boards merged them, so that it is not split. <paramref name="ask"/> says it of a business from the cap tables, and its
        /// answer is kept with the company; while it cannot say (null, or nobody to ask) what was kept counts, since the table is in the save and one company again when the part is back.
        /// </summary>
        public static bool SharesTable(HoldingFile f, int entity, Func<string, bool?> ask)
        {
            HoldingEntity e = f != null ? f.Entity(entity) : null;
            if (e == null)
            {
                return false;
            }
            bool joined = false, known = ask != null;
            for (int i = 0; known && i < f.Subs.Count; i++)
            {
                bool? answer = f.Subs[i].Entity == entity ? ask(f.Subs[i].Place) : false;
                known = answer.HasValue;
                joined |= answer == true;
            }
            e.Joined = known ? joined : e.Joined;
            return e.Joined;
        }

        /// <summary>
        /// A merged company is split: its first business keeps the company (and its name), each other business becomes a company of its own. Every one leaves the pool and rests from a
        /// merger or a purchase for the demerger's days. Returns the mood points each employee of the company loses, once: half a merger's signing clash.
        /// </summary>
        public static int Demerge(HoldingFile f, int entity, int day)
        {
            HoldingEntity e = f.Entity(entity);
            int distance = InnerDistance(f, entity);
            int points = Scale(HoldingCatalogue.ClashSign * distance, HoldingCatalogue.DemergeClashBp);
            string keep = e.Members.Count > 0 && f.Sub(e.Members[0]) != null && f.Sub(e.Members[0]).Entity == entity ? e.Members[0] : null;
            for (int i = 0; i < f.Subs.Count && keep == null; i++)
            {
                keep = f.Subs[i].Entity == entity ? f.Subs[i].Place : null;
            }
            for (int i = 0; i < f.Subs.Count; i++)
            {
                HoldingSub s = f.Subs[i];
                if (s.Entity != entity)
                {
                    continue;
                }
                s.InPool = false;
                s.Pending = -1;
                s.PoolSince = day;
                s.RestUntil = day + HoldingCatalogue.PoolRestDays;
                if (string.Equals(s.Place, keep, StringComparison.Ordinal))
                {
                    continue;
                }
                var made = new HoldingEntity { Id = f.NextId++, Name = string.IsNullOrEmpty(s.Name) ? s.Place : s.Name, Created = day, DemergeRest = day + HoldingCatalogue.DemergeRestDays };
                made.Members.Add(s.Place);
                f.Concerns.Add(made);
                s.Entity = made.Id;
                e.Members.Remove(s.Place);
            }
            e.DemergeRest = day + HoldingCatalogue.DemergeRestDays;
            e.ClashUntil = e.ClashSteps = e.ClashDistance = 0;
            e.IntegrationEnd = 0;
            e.IntegrationDay = 0;
            e.LastMerge = 0;
            e.TownHall = false;
            return points;
        }

        // ------------------------------------------------------------------------------------------------- the synergies

        /// <summary>True if two businesses are linked: both seated subsidiaries, both in the pool or members of one company.</summary>
        public static bool Linked(HoldingFile f, string a, string b)
        {
            if (f == null || !f.Seated || string.Equals(a, b, StringComparison.Ordinal))
            {
                return false;
            }
            HoldingSub sa = f.Sub(a), sb = f.Sub(b);
            return sa != null && sb != null && (sa.Entity == sb.Entity || (sa.InPool && sb.InPool));
        }

        /// <summary>True if a business is linked to at least one other.</summary>
        public static bool HasLink(HoldingFile f, string place)
        {
            HoldingSub s = f != null && f.Seated ? f.Sub(place) : null;
            if (s == null)
            {
                return false;
            }
            for (int i = 0; i < f.Subs.Count; i++)
            {
                HoldingSub o = f.Subs[i];
                if (!ReferenceEquals(o, s) && (o.Entity == s.Entity || (o.InPool && s.InPool)))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The share of a synergy that passes between two businesses, per mille: the group's capture while they are linked, nothing otherwise.</summary>
        public static int LinkShare(HoldingFile f, string a, string b, int day) => Linked(f, a, b) ? Capture(f, day) : 0;

        /// <summary>
        /// Every business linked to one at once: their places, in the group's order, put into a list the caller keeps (emptied first), and the share of a synergy that passes between them
        /// and it, per mille: the group's capture, nothing with no link. For one that would ask <see cref="LinkShare"/> about each of the player's businesses.
        /// COST: one look at each of the group's businesses, at most 24; nothing allocated once the list has grown.
        /// </summary>
        public static int LinkedPlaces(HoldingFile f, string place, int day, List<string> into)
        {
            into.Clear();
            HoldingSub s = f != null && f.Seated ? f.Sub(place) : null;
            for (int i = 0; s != null && i < f.Subs.Count; i++)
            {
                HoldingSub o = f.Subs[i];
                if (!ReferenceEquals(o, s) && (o.Entity == s.Entity || (o.InPool && s.InPool)))
                {
                    into.Add(o.Place);
                }
            }
            return into.Count > 0 ? Capture(f, day) : 0;
        }

        /// <summary>
        /// What a linked business's hosting falls by, thousandths of the list price: <see cref="HoldingCatalogue.HostingOff"/> at full capture. 0 for one with no link.
        /// </summary>
        public static int HostingOffAt(HoldingFile f, string place, int day)
        {
            return HasLink(f, place) ? HoldingCatalogue.HostingOff * Capture(f, day) / 1000 : 0;
        }

        /// <summary>What a merged company's insurance premiums fall by, thousandths: 8% for each further member, at most a quarter, by the capture. 0 for a business not in a merged company.</summary>
        public static int CoverCutAt(HoldingFile f, string place, int day)
        {
            HoldingSub s = f != null && f.Seated ? f.Sub(place) : null;
            int members = s != null ? f.MembersOf(s.Entity) : 0;
            if (members < 2)
            {
                return 0;
            }
            int cut = (members - 1) * HoldingCatalogue.CoverGroupMille * Capture(f, day) / 1000;
            return HoldingCatalogue.Clamp(cut, 0, HoldingCatalogue.CoverGroupMost);
        }

        /// <summary>
        /// The place whose licence stands for a business's: the first business of a merged company, when this business is another of its members. Null for the first business itself and
        /// for a business that is in no merged company. A renewal of a licence the lead holds valid costs nothing.
        /// </summary>
        public static string LicenceLeadOf(HoldingFile f, string place)
        {
            HoldingSub s = f != null && f.Seated ? f.Sub(place) : null;
            HoldingEntity e = s != null ? f.Entity(s.Entity) : null;
            if (e == null || e.Members.Count < 2 || string.Equals(e.Members[0], place, StringComparison.Ordinal) || f.Sub(e.Members[0]) == null)
            {
                return null;
            }
            return e.Members[0];
        }

        /// <summary>
        /// The percent of customers a campaign running at one business adds at a linked business: its percent by <see cref="HoldingCatalogue.HaloBp"/> and the capture, in thousandths of a point.
        /// </summary>
        public static long HaloMille(int campaignPercent, int share)
        {
            return Math.Max(0, campaignPercent) * (long)HoldingCatalogue.HaloBp * Math.Max(0, share) / 10000;
        }

        /// <summary>
        /// What the synergies of a group are worth in a day, whole money: a linked tech firm's hosting cheaper, a linked business's supply counting with the others', the halo of the
        /// linked campaigns, and a merged company's premiums cut, each by the capture; never more than <see cref="HoldingCatalogue.SynergyCapBp"/> of the takings of the linked
        /// businesses. Businesses with no link save nothing. The supply's gain is the best the larger volume tier could take off.
        /// </summary>
        public static long Benefit(HoldingFile f, SynergyProfile[] profiles, int count, int day, int level = PriceRules.Start)
        {
            long takings = 0, sum = 0;
            int capture = Capture(f, day);
            for (int i = 0; i < count; i++)
            {
                SynergyProfile p = profiles[i];
                if (!HasLink(f, p.Place))
                {
                    continue;
                }
                takings += Math.Max(0, p.Takings);
                sum += Math.Max(0, p.Hosting) * HostingOffAt(f, p.Place, day) / Math.Max(1, HoldingCatalogue.HostingOwn - HostingOffAt(f, p.Place, day));
                sum += Math.Max(0, p.Supply) * HoldingCatalogue.SupplyOff * capture / 1000000;
                sum += Math.Max(0, p.Premiums) * CoverCutAt(f, p.Place, day) / 1000;
                sum += LabValue(LabGiveMilli(f, p.Place, day, p.LabOwn, p.LabOthers), level);   // the pooled lab counts at the wage value of the points it gives
                for (int j = 0; j < count; j++)
                {
                    sum += j != i && profiles[j].CampaignPercent > 0 && Linked(f, p.Place, profiles[j].Place) ? Math.Max(0, p.Takings) * HaloMille(profiles[j].CampaignPercent, capture) / 1000000 : 0;
                }
            }
            return Math.Min(sum, takings * HoldingCatalogue.SynergyCapBp / 10000);
        }
    }
}

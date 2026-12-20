using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// A firm that can answer for products: a support company, or a maker with its own team. Read from the firms each day, with the crew they are judged by (FirmsRules.Standing): a team's days
    /// off are answered as its last day at work was.
    /// </summary>
    public struct SupportProvider
    {
        public string Place;
        public int Name;          // its name with clients, thousandths
        public bool Support;      // a support company (as against a maker answering its own products)
        public Crew Crew;
    }

    /// <summary>What a day of the support companies worked out, kept from one day to the next so nothing is allocated. Never saved.</summary>
    public sealed class SupportDay
    {
        public struct Fee { public int Product; public string Maker, Provider; public long Cents; }
        public struct Charge { public int Product; public string Maker; public long Cents; }
        public struct Bill { public int Contract; public string Place; public long Cents; }
        public struct Note { public int Kind; public int Contract; public int Product; public string Place; public long Cents; }

        /// <summary>A contract ran its term; a client left for bad service; a contract's cover runs under its level; a client asks for a contract; a handed product's tickets go unanswered;
        /// a rival's product under contract is no longer sold.</summary>
        public const int NoteEnded = 1, NoteLost = 2, NoteShort = 3, NoteOffer = 4, NoteProductShort = 5, NoteGone = 6;

        public readonly Dictionary<string, SupportPool> Pools = new Dictionary<string, SupportPool>(8, StringComparer.Ordinal);
        public readonly Dictionary<int, Handled> Handled = new Dictionary<int, Handled>(16);
        public readonly List<Fee> Fees = new List<Fee>(16);
        public readonly List<Charge> Charges = new List<Charge>(16);
        public readonly List<Bill> Bills = new List<Bill>(8);
        public readonly List<Note> Notes = new List<Note>(8);
        public readonly List<SupportItem> Items = new List<SupportItem>(32);
        public readonly List<int> ItemRec = new List<int>(32);   // each item's record: the position in the file's records for a product, the contract's number for a contract
        public int Day = -1;

        public void Begin(int day)
        {
            Day = day;
            Handled.Clear();
            Fees.Clear();
            Charges.Clear();
            Bills.Clear();
            Notes.Clear();
            foreach (KeyValuePair<string, SupportPool> p in Pools)
            {
                p.Value.Clear();
                p.Value.Day = -1;
            }
        }

        public SupportPool PoolOf(string place)
        {
            if (!Pools.TryGetValue(place, out SupportPool p))
            {
                p = new SupportPool { Place = place };
                Pools[place] = p;
            }
            return p;
        }

        /// <summary>Nothing worked out: as before the first day (a save loaded, the part stopped).</summary>
        public void Reset()
        {
            Begin(-1);
            Pools.Clear();
        }
    }

    /// <summary>
    /// The support companies' rules (Tech/Support): what a team answers in a day, how the answers are shared out between the products and the outside clients that ask them, how pleased
    /// customers are and what that does to churn, what is billed between the player's own firms and what the customers are charged. Game-free: EconomyCheck runs every rule offline.
    /// COST: a pass over the support records and the products of the firms that have one, once a day; nothing per frame.
    /// </summary>
    public static partial class SupportRules
    {
        // ---------------------------------------------------------------- the team

        /// <summary>
        /// Tickets a team answers in a day, in thousandths of a ticket: its agents by their time, and the agents its team leads coach, answering more. A week on the queue (<paramref name="mode"/>) is
        /// long days, so more is answered; a week on root causes takes part of the agents' day, who reproduce the faults for the engineers.
        /// </summary>
        public static long Capacity(in Crew c, int mode)
        {
            long covered = Math.Min(c.AgentDays, (long)c.LeadDays * SupportCatalogue.AgentsPerLead);
            long milli = (c.AgentDays * 1000L + covered * SupportCatalogue.LeadLift) * FirmsCatalogue.TicketsPerPerson / 1000;
            return mode == SupportCatalogue.ModeQueue ? milli * (1000 + SupportCatalogue.QueueBoost) / 1000
                : mode == SupportCatalogue.ModeRoots ? milli * (1000 - SupportCatalogue.RootsCost) / 1000 : milli;
        }

        /// <summary>
        /// True when a week on root causes answers a larger share of the tickets than a steady week: what the engineers take out more is worth more than the part of the agents' day it
        /// costs. A few engineers do not make up for it, and neither do so many that their cut is at its most anyway.
        /// </summary>
        public static bool RootsHelp(in Crew c) =>
            (1000L - Cut(c, true)) * 1000 < (1000L - Cut(c, false)) * (1000 - SupportCatalogue.RootsCost);

        /// <summary>The burnout a day worked adds to a support company's people in a week its team is on the queue, thousandths; none in any other week.</summary>
        public static int QueueBurnout(SupportDesk desk, int day) =>
            desk != null && day <= desk.ModeUntil && desk.Mode == SupportCatalogue.ModeQueue ? SupportCatalogue.QueueBurnout : 0;

        /// <summary>
        /// What a manager who holds the queue review puts the team on for the week: the queue while tickets go unanswered (the long days cost the team burnout, so not otherwise), root
        /// causes while it keeps up and they answer more that way (<see cref="RootsHelp"/>), steady otherwise.
        /// </summary>
        public static int ModeFor(SupportPool pool, in Crew c)
        {
            if (pool == null || pool.Demand <= 0)
            {
                return SupportCatalogue.ModeSteady;
            }
            if (pool.Cover < SupportCatalogue.QueueCover)
            {
                return SupportCatalogue.ModeQueue;
            }
            return RootsHelp(c) ? SupportCatalogue.ModeRoots : SupportCatalogue.ModeSteady;
        }

        /// <summary>The share of tickets the support engineers take out for good by fixing what raised them, thousandths.</summary>
        public static int Cut(in Crew c, bool roots)
        {
            long cut = (long)c.FixerDays * SupportCatalogue.FixerCutEach * (roots ? SupportCatalogue.RootsBoost : 1000) / 1000 / 1000;
            return (int)Math.Min(SupportCatalogue.FixerCutMost, cut);
        }

        /// <summary>
        /// The time a product's tickets take, in thousandths of a ticket: after the engineers' cut and at the level's effort. <paramref name="ticketsMilli"/> is the tickets a day, thousandths.
        /// </summary>
        public static long Demand(long ticketsMilli, int level, int cut) =>
            ticketsMilli * SupportCatalogue.EffortMille[TalentCatalogue.Clamp(level, 0, SupportCatalogue.Levels - 1)] / 1000 * (1000 - cut) / 1000;

        /// <summary>
        /// The support people at work a day that a product's tickets ask for at a level, after the engineers' cut. At basic service with no engineers it is
        /// <see cref="FirmsRules.SupportNeeded"/>, the figure of a product with no say in its support.
        /// </summary>
        public static int PeopleFor(long ticketsMilli, int level, int cut) =>
            (int)Math.Min(1000, (Demand(ticketsMilli, level, cut) / 1000 + FirmsCatalogue.TicketsPerPerson - 1) / FirmsCatalogue.TicketsPerPerson);

        /// <summary>The managers an account asks for, in thousandths of a person: standard asks one per so many customers, premium twice that, people and a basic level none.</summary>
        public static long ManagersAsked(long customers, int segment, int level)
        {
            int per = SupportCatalogue.AccountsPerManager[TalentCatalogue.Clamp(segment, 0, 2)];
            if (level < SupportCatalogue.Standard || per <= 0)
            {
                return 0;
            }
            return customers * (level == SupportCatalogue.Premium ? 2000 : 1000) / per;
        }

        /// <summary>The agents whose whole days a load of answers takes, in tenths of a person and rounded up (before a team lead's coaching): for a page.</summary>
        public static long AgentTenths(long demandMilli)
        {
            long day = FirmsCatalogue.TicketsPerPerson * 1000L;
            return demandMilli <= 0 ? 0 : (demandMilli * 10 + day - 1) / day;
        }

        /// <summary>The account managers a product asks for at a level, in tenths of a person and rounded up: for a page.</summary>
        public static long ManagerTenths(long customers, int segment, int level) => (ManagersAsked(customers, segment, level) + 99) / 100;

        // ---------------------------------------------------------------- sharing the answers out

        /// <summary>
        /// Shares a team's day out between the items asking, by the policy: by customer type, the companies' items first and the people's last; all alike, the same cover for each; or people first.
        /// Within a class every item gets the same share of what it asked. Sets <see cref="SupportItem.Given"/> and <see cref="SupportItem.Cover"/>.
        /// </summary>
        public static void Allocate(List<SupportItem> items, long capacity, int policy)
        {
            long left = Math.Max(0, capacity);
            if (policy == SupportCatalogue.PolicyEven)
            {
                long all = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    all += items[i].Demand;
                }
                Give(items, -1, left, all);
                return;
            }
            for (int step = 0; step < 3; step++)
            {
                int segment = policy == SupportCatalogue.PolicyPeople ? step : 2 - step;
                long asked = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    asked += items[i].Segment == segment ? items[i].Demand : 0;
                }
                long give = Math.Min(left, asked);
                Give(items, segment, give, asked);
                left -= give;
            }
        }

        // Each item of a class (-1: all) gets its share of the class's day by what it asked.
        private static void Give(List<SupportItem> items, int segment, long give, long asked)
        {
            for (int i = 0; i < items.Count; i++)
            {
                SupportItem it = items[i];
                if (segment >= 0 && it.Segment != segment)
                {
                    continue;
                }
                it.Given = asked <= 0 ? 0 : it.Demand * give / asked;
                it.Cover = it.Demand <= 0 ? 1000 : (int)Math.Min(1000, it.Given * 1000 / it.Demand);
                items[i] = it;
            }
        }

        // ---------------------------------------------------------------- how pleased the customers are

        /// <summary>
        /// Where a service puts satisfaction: its aim at the level, held down by tickets left unanswered and, for a business or enterprise product at a level that has account managers, by too few.
        /// </summary>
        public static int Aim(int level, int cover, int accountCover, int segment)
        {
            int l = TalentCatalogue.Clamp(level, 0, SupportCatalogue.Levels - 1);
            long aim = SupportCatalogue.SatisfactionAim[l];
            aim = aim * (SupportCatalogue.SatCoverFloor + (1000 - SupportCatalogue.SatCoverFloor) * (long)TalentCatalogue.Clamp(cover, 0, 1000) / 1000) / 1000;
            if (l >= SupportCatalogue.Standard && segment >= 1)
            {
                aim = aim * (SupportCatalogue.AccountFloor + (1000 - SupportCatalogue.AccountFloor) * (long)TalentCatalogue.Clamp(accountCover, 0, 1000) / 1000) / 1000;
            }
            return (int)aim;
        }

        /// <summary>Satisfaction a day later: it moves towards its aim a few hundredths at a time.</summary>
        public static int Step(int sat, int aim)
        {
            int d = TalentCatalogue.Clamp(aim - sat, -SupportCatalogue.SatStep, SupportCatalogue.SatStep);
            return TalentCatalogue.Clamp(sat + d, 0, 1000);
        }

        /// <summary>What satisfaction and the support charge do to churn, thousandths of what it was: 1000 for basic service at its aim.</summary>
        public static int ChurnMille(int level, int sat)
        {
            int l = TalentCatalogue.Clamp(level, 0, SupportCatalogue.Levels - 1);
            return SupportCatalogue.ChurnNeutral - TalentCatalogue.Clamp(sat, 0, 1000) / 2 + SupportCatalogue.ChargeMille[l] * SupportCatalogue.ChargeChurn / 1000;
        }

        /// <summary>
        /// A product's churn with its support: tickets left unanswered raise it as no support at all did (up to <see cref="FirmsCatalogue.SupportChurnMost"/>), then what satisfaction and the
        /// charge make of it, then a product on support only ages. Nothing for a product with no say in its support.
        /// </summary>
        public static long Churn(long churn, in Handled h)
        {
            if (!h.Active)
            {
                return churn;
            }
            int short1 = 1000 - TalentCatalogue.Clamp(h.Cover, 0, 1000);
            if (short1 > 0)
            {
                churn = churn * (1000 + Math.Min(FirmsCatalogue.SupportChurnMost, short1)) / 1000;
            }
            churn = churn * ChurnMille(h.Level, h.Sat) / 1000;
            if (h.Only)
            {
                churn = churn * SupportCatalogue.OnlyChurn / 1000;
            }
            return churn;
        }

        // ---------------------------------------------------------------- money

        /// <summary>What a day's tickets answered are billed to the product's maker, cents: the ticket fee and the account work, at the level.</summary>
        public static long BillDay(long ticketsMilli, int cut, int cover, int level, int segment, long customers)
        {
            int l = TalentCatalogue.Clamp(level, 0, SupportCatalogue.Levels - 1), s = TalentCatalogue.Clamp(segment, 0, 2);
            long answered = ticketsMilli * (1000 - cut) / 1000 * TalentCatalogue.Clamp(cover, 0, 1000) / 1000;
            long tickets = answered * SupportCatalogue.TicketFee[l] / 1000;
            long accounts = customers * SupportCatalogue.AccountFee[l][s] * TalentCatalogue.Clamp(cover, 0, 1000) / 1000 / FirmsCatalogue.MonthDays;
            return tickets + accounts;
        }

        /// <summary>The support charge a day brings, cents: a share of what the product's customers pay a month, by the level.</summary>
        public static long ChargeDay(Product p, int level)
        {
            int l = TalentCatalogue.Clamp(level, 0, SupportCatalogue.Levels - 1);
            return SupportCatalogue.ChargeMille[l] == 0 ? 0 : FirmsRules.MonthlyRevenue(p) * SupportCatalogue.ChargeMille[l] / 1000 / FirmsCatalogue.MonthDays;
        }

        /// <summary>The same figures for a page: the support charge a month and what the support company bills the maker a month for a product's tickets as they stand now, cents.</summary>
        public static long ChargeMonth(Product p, int level) => ChargeDay(p, level) * FirmsCatalogue.MonthDays;

        public static long BillMonth(Product p, int level, int cut) => BillDay(FirmsRules.TicketsMilli(p), cut, 1000, level, p.Segment, p.Users) * FirmsCatalogue.MonthDays;

        // ---------------------------------------------------------------- the records

        // A product with no say in its support: its own team, basic service, not on support only.
        private static bool Plain(SupportRec r) => string.IsNullOrEmpty(r.Place) && r.Level == SupportCatalogue.Basic && !r.Only;

        /// <summary>
        /// True for a record that says nothing a product has not by default: no say in its support, and its customers as pleased as every product's at the start. Such a record is taken out.
        /// While they still feel the support the product had before, the record stays, or taking a product back and handing it over again would have them forget it on the spot.
        /// </summary>
        public static bool IsDefault(SupportRec r) => Plain(r) && r.Sat == SupportCatalogue.SatStart;

        /// <summary>
        /// Puts the records right: a product that is gone, withdrawn or a game loses its record, a hand-over to a firm that is no support company any more (<see cref="IsSupportIn"/>) goes
        /// back to the maker's team (<paramref name="wentBack"/> lists those products), a record that says nothing is taken out, and the desk and the contracts of such a firm go with it.
        /// Returns how many records were mended.
        /// </summary>
        public static int Mend(SupportFile f, FirmsFile ff, int day, List<int> wentBack)
        {
            int n = 0;
            for (int i = f.Recs.Count - 1; i >= 0; i--)
            {
                SupportRec r = f.Recs[i];
                Product p = ff != null ? ff.ProductOf(r.Product) : null;
                if (ff != null && (p == null || p.Stage >= 2 || p.K == ProductKind.Game))
                {
                    f.Recs.RemoveAt(i);
                    n++;
                    continue;
                }
                if (!string.IsNullOrEmpty(r.Place) && !IsSupportIn(ff, r.Place))
                {
                    wentBack?.Add(r.Product);
                    r.Place = string.Empty;
                    r.Since = day;
                    n++;
                }
                if (IsDefault(r))
                {
                    f.Recs.RemoveAt(i);
                    n++;
                }
            }
            for (int i = f.Desks.Count - 1; i >= 0; i--)
            {
                if (!IsSupportIn(ff, f.Desks[i].Place))
                {
                    f.Desks.RemoveAt(i);
                    n++;
                }
            }
            for (int i = f.Contracts.Count - 1; i >= 0; i--)
            {
                if (!IsSupportIn(ff, f.Contracts[i].Place))
                {
                    f.Contracts.RemoveAt(i);   // its clients are with the city's other providers again (ProviderOf): nothing is owed either way for a firm that is gone
                    n++;
                }
            }
            return n;
        }

        /// <summary>
        /// True unless the firms' file shows that the firm at a place is no support company: there is none (it was closed or sold) or it is of another kind now. A support company whose
        /// business was not read this time is still in the file (the firms hold it as it is, FirmsKeep.Sweep), so what was handed to it and what it holds stay until it is read again.
        /// </summary>
        public static bool IsSupportIn(FirmsFile ff, string place)
        {
            Firm firm = ff != null ? ff.FirmAt(place) : null;
            return ff == null || (firm != null && firm.Kind == (int)FirmKind.Support);
        }

        /// <summary>The record of a product, made when it does not have one yet (not stored until it says something).</summary>
        public static SupportRec Rec(SupportFile f, int product, int day)
        {
            SupportRec r = f.RecOf(product);
            if (r == null)
            {
                r = new SupportRec { Product = product, Since = day };
                f.Recs.Add(r);
            }
            return r;
        }

        // ---------------------------------------------------------------- the day

        /// <summary>
        /// A whole day of the support companies, before the firms sell: contracts whose product is gone end, what the ended ones still owe is billed, offers lapse and are made, every pool is
        /// shared out (<see cref="Run"/>), and the rivals' products take what their own support does to them. What is billed, earned and told is listed in <paramref name="into"/> for the
        /// director to book and say. <paramref name="world"/> is the rivals' file, null with their side off.
        /// </summary>
        public static void Day(SupportFile f, FirmsFile ff, SectorFile world, IReadOnlyList<SupportProvider> providers, int day, SupportDay into)
        {
            into.Begin(day);
            Gone(f, world, day, into);
            Settle(f, providers, day, into);
            Offers(f, world, providers, day, into);
            Run(f, ff, providers, day, into, false);
            Rivals(f, world, day);
            f.LastDay = day;
        }

        /// <summary>
        /// The pools as they stand now with nothing moved, billed, counted or told: what the pages show between a load and the first day after it. Satisfaction, the contracts' days and the
        /// money are left as they are.
        /// </summary>
        public static void Preview(SupportFile f, FirmsFile ff, IReadOnlyList<SupportProvider> providers, int day, SupportDay into)
        {
            into.Begin(day);
            Run(f, ff, providers, day, into, true);
        }

        /// <summary>A day's billing within the group rolled into a support company's last thirty days (its page's figure, never takings).</summary>
        public static void RollIn(SupportDesk d, int day, long cents)
        {
            int slot = ((day % FirmsCatalogue.MonthDays) + FirmsCatalogue.MonthDays) % FirmsCatalogue.MonthDays;
            long billed = Math.Max(0L, cents);
            d.In30 += billed - d.InDays[slot];
            d.InDays[slot] = billed;
        }

        /// <summary>
        /// Each provider's team shares its answers out between the products handed to it (or levelled at its maker) and the outside contracts it holds, customers' satisfaction moves, and what
        /// is billed and earned is listed in <paramref name="into"/> for the director to book. Contracts end, are lost or are billed; the day's notes say so. With <paramref name="dry"/> only
        /// the pools and the covers are worked out (<see cref="Preview"/>). <paramref name="into"/> was begun for the day by the caller.
        /// </summary>
        public static void Run(SupportFile f, FirmsFile ff, IReadOnlyList<SupportProvider> providers, int day, SupportDay into, bool dry)
        {
            for (int pi = 0; pi < providers.Count; pi++)
            {
                SupportProvider pv = providers[pi];
                SupportDesk desk = f.DeskAt(pv.Place, false);
                int mode = desk != null && day <= desk.ModeUntil ? desk.Mode : SupportCatalogue.ModeSteady;   // the week the desk put the team on, while it lasts
                int policy = desk != null ? desk.Policy : SupportCatalogue.PolicyType;
                SupportPool pool = into.PoolOf(pv.Place);
                pool.Clear();
                pool.Own = !pv.Support;
                pool.Day = day;
                pool.AgentDays = pv.Crew.AgentDays;
                pool.LeadDays = pv.Crew.LeadDays;
                pool.FixerDays = pv.Crew.FixerDays;
                pool.ManagerDays = pv.Crew.ManagerDays;
                long capacity = Capacity(pv.Crew, mode);
                int cut = Cut(pv.Crew, mode == SupportCatalogue.ModeRoots);
                pool.Cut = cut;
                into.Items.Clear();
                into.ItemRec.Clear();
                for (int i = 0; i < f.Recs.Count; i++)
                {
                    SupportRec r = f.Recs[i];
                    Product p = ff.ProductOf(r.Product);
                    if (p == null || !p.Live || p.K == ProductKind.Game)
                    {
                        continue;
                    }
                    string answers = string.IsNullOrEmpty(r.Place) ? p.Place : r.Place;
                    if (answers != pv.Place)
                    {
                        continue;
                    }
                    long tickets = FirmsRules.TicketsMilli(p);
                    into.Items.Add(new SupportItem
                    {
                        Kind = 0, Id = p.Id, Segment = p.Segment, Level = r.Level, Demand = Demand(tickets, r.Level, cut), Load = Demand(tickets, r.Level, 0), Customers = p.Users
                    });
                    into.ItemRec.Add(i);
                }
                for (int i = 0; i < f.Contracts.Count; i++)
                {
                    SupportContract c = f.Contracts[i];
                    if (c.Place != pv.Place || !c.Running)
                    {
                        continue;
                    }
                    into.Items.Add(new SupportItem
                    {
                        Kind = 1, Id = c.Id, Segment = c.Segment, Level = c.Level, Demand = Demand(c.Volume * 1000L, c.Level, cut), Load = Demand(c.Volume * 1000L, c.Level, 0), Customers = c.Customers
                    });
                    into.ItemRec.Add(i);
                }
                if (!pv.Support)
                {
                    // a maker's own team answers the products it has no record for first, as it always did: what is left is the levelled products' pool
                    for (int i = ff.FirstAt(pv.Place); i >= 0; i = ff.NextAt(i))
                    {
                        Product p = ff.Products[i];
                        if (p.Place == pv.Place && p.Live && p.K != ProductKind.Game && f.RecOf(p.Id) == null)
                        {
                            capacity -= FirmsRules.TicketsMilli(p);
                        }
                    }
                    capacity = Math.Max(0, capacity);
                }
                pool.Capacity = capacity;
                if (into.Items.Count == 0)
                {
                    continue;
                }
                Allocate(into.Items, capacity, policy);
                long asked = 0;
                for (int i = 0; i < into.Items.Count; i++)
                {
                    SupportItem it = into.Items[i];
                    asked += it.Kind == 0 ? ManagersAsked(it.Customers, it.Segment, it.Level) : 0;
                    pool.Demand += it.Demand;
                    pool.Load += it.Load;
                    pool.Given += it.Given;
                    pool.SegDemand[it.Segment] += it.Demand;
                    pool.SegGiven[it.Segment] += it.Given;
                    pool.Products += it.Kind == 0 ? 1 : 0;
                    pool.Contracts += it.Kind == 1 ? 1 : 0;
                }
                pool.ManagersAsked = asked;
                pool.AccountCover = asked <= 0 ? 1000 : (int)Math.Min(1000, pv.Crew.ManagerDays * 1000L / asked);
                for (int i = 0; i < into.Items.Count; i++)
                {
                    SupportItem it = into.Items[i];
                    if (it.Kind == 0)
                    {
                        Product(f, ff, pv, pool, it, into.ItemRec[i], cut, into, dry);
                    }
                    else
                    {
                        Contract(f, pool, it, into.ItemRec[i], day, into, dry);
                    }
                }
            }
            // A product handed to a support company that was not read today (its business is held as it is) stays as it was last answered: nothing moves and nothing is billed between
            // the firms. Its customers go on paying for the level they are sold.
            for (int i = 0; i < f.Recs.Count; i++)
            {
                SupportRec r = f.Recs[i];
                if (string.IsNullOrEmpty(r.Place) || into.Handled.ContainsKey(r.Product))
                {
                    continue;
                }
                Product p = ff.ProductOf(r.Product);
                if (p == null || !p.Live || p.K == ProductKind.Game)
                {
                    continue;
                }
                into.Handled[p.Id] = new Handled { Active = true, Only = r.Only, Level = r.Level, Cover = r.Cover, Sat = r.Sat };
                long charge = dry ? 0 : ChargeDay(p, r.Level);
                if (charge > 0)
                {
                    into.Charges.Add(new SupportDay.Charge { Product = p.Id, Maker = p.Place, Cents = charge });
                }
            }
        }

        // One product's day at its provider: its cover and satisfaction, what the maker is billed and what its customers are charged. Dry: the cover and the pool's figures only.
        private static void Product(SupportFile f, FirmsFile ff, SupportProvider pv, SupportPool pool, SupportItem it, int recAt, int cut, SupportDay into, bool dry)
        {
            SupportRec r = f.Recs[recAt];
            Product p = ff.ProductOf(it.Id);
            if (!dry)
            {
                // with no say in its support any more, its customers get over what they had before, whatever its team answers: tickets left unanswered raise its churn by themselves
                r.Sat = Step(r.Sat, Plain(r) ? SupportCatalogue.SatStart : Aim(r.Level, it.Cover, pool.AccountCover, p.Segment));
            }
            r.Cover = it.Cover;
            into.Handled[p.Id] = new Handled { Active = true, Only = r.Only, Level = r.Level, Cover = it.Cover, Sat = r.Sat };
            long bill = pv.Support ? BillDay(FirmsRules.TicketsMilli(p), cut, it.Cover, r.Level, p.Segment, p.Users) : 0;
            pool.FeesIn += bill;
            if (dry)
            {
                return;
            }
            if (bill > 0)
            {
                into.Fees.Add(new SupportDay.Fee { Product = p.Id, Maker = p.Place, Provider = pv.Place, Cents = bill });
            }
            long charge = ChargeDay(p, r.Level);
            if (charge > 0)
            {
                into.Charges.Add(new SupportDay.Charge { Product = p.Id, Maker = p.Place, Cents = charge });
            }
            if (it.Cover < SupportCatalogue.ProductShort && !r.Told)
            {
                r.Told = true;   // told once, until the cover was fine again
                into.Notes.Add(new SupportDay.Note { Kind = SupportDay.NoteProductShort, Product = p.Id, Place = pv.Place });
            }
            else if (it.Cover >= SupportCatalogue.ProductFine)
            {
                r.Told = false;
            }
        }

        // A contract's day: the cover it got, what that earned, a missed service level counted, and the bill, the end or the loss. Dry: the cover and the pool's figures only.
        private static void Contract(SupportFile f, SupportPool pool, SupportItem it, int at, int day, SupportDay into, bool dry)
        {
            SupportContract c = f.Contracts[at];
            c.Cover = it.Cover;
            long earned = c.Fee / FirmsCatalogue.MonthDays * it.Cover / 1000;
            pool.OutsideIn += earned;
            if (dry)
            {
                return;
            }
            c.Owed += earned;
            if (it.Cover < SupportCatalogue.ServiceFloor[c.Level])
            {
                c.Missed++;
                if ((c.Told & SupportContract.ToldShort) == 0 && c.Missed >= 2)
                {
                    c.Told |= SupportContract.ToldShort;
                    into.Notes.Add(new SupportDay.Note { Kind = SupportDay.NoteShort, Contract = c.Id, Place = c.Place });
                }
            }
            else
            {
                c.Missed = Math.Max(0, c.Missed - SupportCatalogue.MissEase);
                if (c.Missed == 0)
                {
                    c.Told &= ~SupportContract.ToldShort;
                }
            }
            if (c.Missed >= SupportCatalogue.MissLimit)
            {
                c.Stage = (int)SupportStage.Lost;
                c.End = day;
                c.Owed = 0;
                into.Notes.Add(new SupportDay.Note { Kind = SupportDay.NoteLost, Contract = c.Id, Place = c.Place });
                return;
            }
            bool ending = day >= c.End;
            if (ending || day - c.LastBill >= FirmsCatalogue.MonthDays)
            {
                Bill(c, day, into);
            }
            if (ending)
            {
                c.Stage = (int)SupportStage.Ended;
                into.Notes.Add(new SupportDay.Note { Kind = SupportDay.NoteEnded, Contract = c.Id, Place = c.Place });
            }
        }

        // What a contract owes so far, put on the day's bills: the director books them with the firm's takings.
        private static void Bill(SupportContract c, int day, SupportDay into)
        {
            if (c.Owed > 0)
            {
                into.Bills.Add(new SupportDay.Bill { Contract = c.Id, Place = c.Place, Cents = c.Owed });
                c.Earned += c.Owed;
                c.Owed = 0;
            }
            c.LastBill = day;
        }
    }
}

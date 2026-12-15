using System;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The rules of the leased lines: who may have one, what it costs by month and to install, how long the wait is and what speed it gives. A line is an add-on to a
    /// place's internet account (<see cref="Account.LineStep"/>): the plan stays as it was, and the place's speed is the faster of the two. A line changed to another
    /// step keeps the old one running until the new one is live (<see cref="Account.LineNext"/>), so a hall never loses its connection to grow. Game-free; checked offline.
    /// </summary>
    public static class LeasedLineRules
    {
        /// <summary>
        /// What a district has today: <see cref="LeasedLineCatalogue.Fibre"/>, <see cref="LeasedLineCatalogue.Cable"/> or <see cref="LeasedLineCatalogue.Dig"/>
        /// (any district the catalogue does not know).
        /// </summary>
        public static int Class(string district)
        {
            return InternetRules.Reaches(InternetCatalogue.FibreIndex, district) ? LeasedLineCatalogue.Fibre
                : InternetRules.Reaches(InternetCatalogue.CableIndex, district) ? LeasedLineCatalogue.Cable : LeasedLineCatalogue.Dig;
        }

        public static int Step(int plan) => Math.Max(0, Math.Min(LeasedLineCatalogue.Steps - 1, plan));

        /// <summary>
        /// The largest step worth selling a hall of this floor: the smallest step that carries all the traffic its racks could ever move (<see cref="LeasedLineCatalogue.FeedMostMillis"/>),
        /// so no step is sold that no rack can fill. A floor not known (0 or less) is held to no limit.
        /// </summary>
        public static int Useful(int sqm)
        {
            if (sqm <= 0)
            {
                return LeasedLineCatalogue.Steps - 1;
            }
            long most = (long)(sqm / LeasedLineCatalogue.SqmPerRack) * LeasedLineCatalogue.RackMbps * LeasedLineCatalogue.FeedMostMillis / 1000;
            for (int i = 0; i < LeasedLineCatalogue.Steps; i++)
            {
                if (LeasedLineCatalogue.Mbps[i] >= most)
                {
                    return i;
                }
            }
            return LeasedLineCatalogue.Steps - 1;
        }

        /// <summary>
        /// A line's price a month at a place now, cents, at today's price level; <paramref name="own"/> a line on the player's own network (its own price); <paramref name="share"/>
        /// above 0 a rival provider's quote, thousandths of the carriers' price, held from the day the line was ordered (0: the carriers' table, or the company's own price).
        /// </summary>
        public static int MonthCents(int step, int level, bool own = false, int share = 0)
        {
            long cents = LeasedLineCatalogue.MonthCents[Step(step)];
            cents = cents * Math.Max(PriceRules.Least, Math.Min(PriceRules.Most, level)) / PriceRules.Start;
            cents = share > 0 ? cents * share / 1000 : own ? cents * LeasedLineCatalogue.OwnPriceShare / 1000 : cents;
            return (int)Math.Min(cents, int.MaxValue / 4);
        }

        /// <summary>The installation fee, cents at today's price level: a share of the month's price, more where the district has no fibre; a line on
        /// the player's own network is laid where its fibre already runs.</summary>
        public static int InstallCents(int step, string district, int level, bool own = false)
        {
            if (!own)
            {
                return InstallCentsAt(step, Class(district), level);
            }
            long cents = (long)MonthCents(step, level) * LeasedLineCatalogue.InstallShare / 1000;
            cents = cents * LeasedLineCatalogue.FeeShare[LeasedLineCatalogue.Fibre] / 1000 * LeasedLineCatalogue.OwnInstallShare / 1000;
            return (int)Math.Min(cents, int.MaxValue);
        }

        /// <summary>The carriers' installation fee where the district has what <paramref name="cls"/> says (fibre, cable, nothing), cents at today's price level.</summary>
        public static int InstallCentsAt(int step, int cls, int level)
        {
            long cents = (long)MonthCents(step, level) * LeasedLineCatalogue.InstallShare / 1000;
            cents = cents * LeasedLineCatalogue.FeeShare[Math.Max(0, Math.Min(LeasedLineCatalogue.Classes - 1, cls))] / 1000;
            return (int)Math.Min(cents, int.MaxValue);   // the dearest fee (1 Tbps, nothing in the street, the top price level) is 1.275 billion cents, so no step's fee is flattened by the cap
        }

        /// <summary>The wait from the order to the line being live, days.</summary>
        public static int InstallDays(int step, string district, bool own = false)
        {
            return LeasedLineCatalogue.InstallDays[Step(step)] + (own ? 0 : LeasedLineCatalogue.ExtraDays[Class(district)]);
        }

        public const int RunningOwn = 1, NextOwn = 2;   // Account.LineOwn's bits: the running line's and the changed one's

        /// <summary>True if the line live on a day is the company's own (the one running, or the changed one once its wait is over).</summary>
        public static bool LiveOwn(Account a, int day)
        {
            bool next = a.LineNext > 0 && a.LineNext <= LeasedLineCatalogue.Steps && day >= a.LineNextDay;
            return (a.LineOwn & (next ? NextOwn : RunningOwn)) != 0;
        }

        /// <summary>True if the line last ordered is the company's own (a change ordered counts, though the old one still runs).</summary>
        public static bool OrderedOwn(Account a)
        {
            return a != null && (a.LineOwn & (a.LineNext > 0 ? NextOwn : RunningOwn)) != 0;
        }

        /// <summary>The maker of the line live on a day (<see cref="LineProviderCatalogue"/>: 0 the carriers or the company's own, 1 to 3 a rival).</summary>
        public static int LiveMaker(Account a, int day)
        {
            bool next = a.LineNext > 0 && a.LineNext <= LeasedLineCatalogue.Steps && day >= a.LineNextDay;
            return next ? a.LineNextMaker : a.LineMaker;
        }

        /// <summary>The share a rival quoted for the line live on a day, thousandths of the carriers' price; 0 for any other line.</summary>
        public static int LiveShare(Account a, int day)
        {
            bool next = a.LineNext > 0 && a.LineNext <= LeasedLineCatalogue.Steps && day >= a.LineNextDay;
            return LiveMaker(a, day) > 0 ? (next ? a.LineNextShare : a.LineShare) : 0;
        }

        /// <summary>The maker of the line last ordered (a change ordered counts).</summary>
        public static int OrderedMaker(Account a)
        {
            return a == null ? 0 : a.LineNext > 0 ? a.LineNextMaker : a.LineMaker;
        }

        /// <summary>The share quoted for the line last ordered; 0 for any line that is not a rival's.</summary>
        public static int OrderedShare(Account a)
        {
            return OrderedMaker(a) > 0 ? (a.LineNext > 0 ? a.LineNextShare : a.LineShare) : 0;
        }

        /// <summary>The picker's place of the line last ordered: a rival's, the company's own or the carriers'; 0 with none ordered.</summary>
        public static int OrderedIndex(Account a)
        {
            return Has(a) ? IndexOf(OrderedOwn(a), OrderedMaker(a)) : 0;
        }

        /// <summary>The picker's place of the line live on a day; 0 with none live.</summary>
        public static int LiveIndex(Account a, int day)
        {
            return LiveAt(a, day) > 0 ? IndexOf(LiveOwn(a, day), LiveMaker(a, day)) : 0;
        }

        private static int IndexOf(bool own, int maker)
        {
            return own ? InternetCatalogue.OwnLineIndex : maker > 0 ? LineProviderRules.Index(maker) : InternetCatalogue.LeasedIndex;
        }

        /// <summary>What the line last ordered costs a month, cents at the level; 0 with none.</summary>
        public static int OrderedCents(Account a, int level)
        {
            int s = Ordered(a);
            return s > 0 ? MonthCents(s - 1, level, OrderedOwn(a), OrderedShare(a)) : 0;
        }

        /// <summary>The step (plus one) of a line live on a day, 0 with none: the new step once its wait is over, else the one running.</summary>
        public static int LiveAt(Account a, int day)
        {
            if (a == null || a.State != SupplyState.Active && a.State != SupplyState.Pending)
            {
                return 0;   // a cut or closed account carries no line; a plan changed to another provider only puts the account back to being installed, and the line is a pipe of its own
            }
            if (a.LineNext > 0 && a.LineNext <= LeasedLineCatalogue.Steps && day >= a.LineNextDay)
            {
                return a.LineNext;
            }
            return a.LineStep > 0 && a.LineStep <= LeasedLineCatalogue.Steps && day >= a.LineDay ? a.LineStep : 0;
        }

        /// <summary>The line last ordered (a change ordered counts, though the old step still runs): step plus one, 0 with none.</summary>
        public static int Ordered(Account a)
        {
            if (a == null)
            {
                return 0;
            }
            int s = a.LineNext > 0 ? a.LineNext : a.LineStep;
            return s > 0 && s <= LeasedLineCatalogue.Steps ? s : 0;
        }

        public static bool Has(Account a) => Ordered(a) > 0;

        /// <summary>
        /// A line ordered. With one already running the new step takes over when its wait is over and the old one runs until then; with none (or one still being
        /// installed) it replaces it. The plan and the rest of the account are left as they were.
        /// </summary>
        public static void Order(Account a, int step, string district, int day, bool own = false, int maker = 0, int share = 0)
        {
            maker = own ? 0 : Math.Max(0, Math.Min(LineProviderCatalogue.Count, maker));   // the company's own line is nobody else's
            share = maker > 0 ? Math.Max(0, share) : 0;
            int day2 = day + (maker > 0 ? LineProviderRules.Days(maker, step, district) : InstallDays(step, district, own));
            if (LiveAt(a, day) > 0)
            {
                a.LineNext = Step(step) + 1;
                a.LineNextDay = day2;
                a.LineOwn = (a.LineOwn & RunningOwn) | (own ? NextOwn : 0);
                a.LineNextMaker = maker;
                a.LineNextShare = share;
                return;
            }
            a.LineStep = Step(step) + 1;
            a.LineDay = day2;
            a.LineNext = 0;
            a.LineNextDay = 0;
            a.LineOwn = own ? RunningOwn : 0;
            a.LineMaker = maker;
            a.LineShare = share;
            a.LineNextMaker = a.LineNextShare = 0;
        }

        /// <summary>The day's turn: a changed line whose wait is over becomes the line. True if it changed.</summary>
        public static bool Turn(Account a, int day)
        {
            if (a == null || a.LineNext <= 0 || day < a.LineNextDay)
            {
                return false;
            }
            a.LineStep = Math.Min(a.LineNext, LeasedLineCatalogue.Steps);
            a.LineDay = a.LineNextDay;
            a.LineNext = 0;
            a.LineNextDay = 0;
            a.LineOwn = (a.LineOwn & NextOwn) != 0 ? RunningOwn : 0;
            a.LineMaker = a.LineNextMaker;
            a.LineShare = a.LineNextShare;
            a.LineNextMaker = a.LineNextShare = 0;
            return true;
        }

        /// <summary>A line given up, a change not yet live with it: a line is not on a contract, so nothing is owed for leaving.</summary>
        public static void Drop(Account a)
        {
            a.LineStep = a.LineDay = a.LineNext = a.LineNextDay = a.LineOwn = 0;
            a.LineMaker = a.LineShare = a.LineNextMaker = a.LineNextShare = 0;
        }

        /// <summary>The speed the line gives on a day, Mbps; 0 with none or while it is being installed.</summary>
        public static int LineMbps(Account a, int day)
        {
            int s = LiveAt(a, day);
            return s > 0 ? LeasedLineCatalogue.Mbps[s - 1] : 0;
        }

        /// <summary>What the line live on a day costs a month, cents at the level; 0 with none live.</summary>
        public static int LineCents(Account a, int day, int level)
        {
            int s = LiveAt(a, day);
            return s > 0 ? MonthCents(s - 1, level, LiveOwn(a, day), LiveShare(a, day)) : 0;
        }

        /// <summary>A day of the line added to the month, as a plan's days are: nothing before it is live. Carriers hold a service level, so there is no outage credit.</summary>
        public static void AddDay(Account a, int day, int monthDays, int level)
        {
            int s = LiveAt(a, day);
            if (s <= 0)
            {
                return;
            }
            int perDay = (int)(((long)MonthCents(s - 1, level, LiveOwn(a, day), LiveShare(a, day)) + Math.Max(1, monthDays) / 2) / Math.Max(1, monthDays));
            a.Accrued = (int)Math.Min((long)a.Accrued + perDay, int.MaxValue / 4);
        }

        /// <summary>The faster of a plan's speed and the line's: what the place's connection gives.</summary>
        public static int Speed(int planMbps, int lineMbps) => Math.Max(planMbps, lineMbps);
    }
}

using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The kinds of decision a manager can be given, each with its own switch. Saved as a bit each: never renumber.</summary>
    public enum ManagerTask
    {
        Raises = 0,     // a request for a raise, answered within the wage band
        Offers = 1,     // a rival's offer to one of the staff, matched within the wage band
        Overtime = 2,   // overtime the staff offer, agreed within the budget
        Claims = 3,     // an insurance claim, put in when it is worth what it adds to the next term
        Stock = 4,      // the week's order of a repeating delivery contract, set to keep the stock floor
        Prices = 5,     // the prices, within the price band, where no pricing manager of the game's covers the district
        Rota = 6,       // the week's rota, written by the rota planner
        Hiring = 7,     // somebody from the place's own job board hired to keep the staff it had; somebody late three days running let go
        Marketing = 8,  // a campaign of the company's own kinds booked at a business with none, inside the month's marketing limit
        Leases = 9,     // the landlord's offer at a renewal, answered inside a rise limit
        Reviews = 10,   // the waiting reviews of a business on Flare, answered by the same rule as "Answer all" (thanks, sorry, never standing your ground)
        Count = 11
    }

    /// <summary>Where a decision stands. Saved as a number.</summary>
    public enum DecisionState
    {
        Done = 0,           // made, and can still be undone
        Undone = 1,         // put back by the player
        Overridden = 2,     // the player changed it in the game afterwards: the manager leaves that one alone
        Closed = 3          // made, and too late to undo now
    }

    /// <summary>
    /// What a manager does with the week's rota once the planner has worked a new one out (ManagerRules.Rota). Only Write
    /// changes the game; a call kept in a decision is its figure A as a negative (CompanyDirector.ManagerDecisions).
    /// </summary>
    public enum RotaCall
    {
        Whole = 0,      // every wanted hour has somebody and everybody who can work a station has a shift: left as it is
        Write = 1,      // the new week keeps everybody on it who is on it now, covers no fewer hours and mends what was missing
        LeavesOut = 2,  // the new week would take somebody off the rota who is on it now: left as it is
        CoversLess = 3, // the new week would leave hours with nobody that have somebody now: left as it is
        NoBetter = 4    // the new week mends nothing: left as it is
    }

    /// <summary>What a place is, for which kinds of decision it has. Not saved: read from the game each time.</summary>
    public enum ManagedKind
    {
        Shop = 0,           // customers walk in: every kind
        Works = 1,          // nobody walks in (a factory, a tech firm): stock, the rota and hiring
        Warehouse = 2       // no rota and no customers: stock and hiring
    }

    /// <summary>
    /// Every number of the managers, as whole numbers so a seed gives the same decisions: money in whole units at a price
    /// index of 100, a wage in hundredths an hour, a share in thousandths unless named per cent. The limits a player picks
    /// are steps of the arrays below; a manager keeps the step's number. Game-free: EconomyCheck compiles it.
    /// </summary>
    public static class ManagerCatalogue
    {
        public const int RolePlace = 0, RoleRegion = 1;

        public static readonly int[] WageBands = { 900, 950, 1000, 1050, 1100, 1200, 1300 };   // thousandths of the going rate the most anybody is paid
        public const int WageBandDefault = 3;
        public static readonly int[] StockDays = { 0, 1, 2, 3, 5, 7 };                          // days of use kept on hand beyond the week's
        public const int StockDaysDefault = 2;
        public static readonly int[] PriceLows = { 700, 800, 900, 1000 };                      // thousandths of the market price, the least
        public const int PriceLowDefault = 2;
        public static readonly int[] PriceHighs = { 1100, 1200, 1300, 1500, 2000 };            // thousandths of the market price, the most
        public const int PriceHighDefault = 2;
        public static readonly int[] Budgets = { 0, 500, 1000, 2500, 5000, 10000, 25000, 50000 };  // a month, at prices: overtime and hires
        public const int BudgetDefault = 3;
        public const int KeepMost = 60;             // staff a place may be told to keep at most
        public const int HireCrewMost = 12;         // crew a manager hires a place up to: past it the gap is the owner's (the hierarchy raises it)
        public static readonly int[] MarketingSteps = { 0, 250, 500, 1000, 2500, 5000 };   // a month, at prices: campaigns a manager may start
        public const int MarketingDefault = 2;
        public static readonly int[] LeaseRises = { 0, 30, 50, 80, 120, 200 };             // thousandths a renewal may raise the rent that a manager agrees on their own
        public const int LeaseDefault = 2;
        public const int SpeedKept = 20;            // settled requests a manager's speed is the mean of
        public const int SpeedDays = 4;             // days of waiting, on average, at which the speed grade reaches nothing: a request lapses in that time
        public const int JudgeLearn = 8;            // decisions from which a month's own mistakes weigh as much as the skill's chance of one
        public const int HireLate = 3;              // late days an employee is let go after, by a manager who hires and lets go
        public const int CampaignLeast = 3;         // per cent of customers a campaign must add to be worth a manager booking it

        public const int MistakeMost = 300;         // thousandths: a decision's chance of a mistake at a skill of nothing
        public const int ReviewCut = 400;           // thousandths of that chance a regional manager at a skill of 100 takes away
        public const int RegionalFar = 15;          // points of skill a regional manager lacks standing in for a place's manager off sick
        public const int StockSlipMost = 250;       // thousandths an order is off by, at most, in a mistake at a skill of nothing

        public static readonly int[] AllowanceBase = { 30, 80 };     // a day, at prices, by role: on top of the game's own wage
        public static readonly int[] AllowancePerSkill = { 1, 2 };   // a day for each point of skill, by role

        public const int PriceHour = 8;             // the hour prices are looked at (PricingManagerSettings.updateHour)
        public const int StaffHour = 9;             // the hour requests, offers, overtime and claims are answered
        public const int HireHour = 11;             // the hour the job board's candidates are looked at
        public const int MarketHour = 10;           // the hour a campaign is looked at
        public const int StockHour = 12;            // the hour of a Sunday the week's orders are set: eight hours before the game's lock
        public const int RotaHour = 21;             // the hour of a Sunday the week's rota is written
        public const int DigestHour = 18;           // the hour the day's decisions are told in one notice
        public const int Sunday = 6;                // weekday of the game's own count, Monday 0 (TimeHelper.GetDayOfWeek)
        public const int DeliveryWeekday = 0;       // a repeating contract delivers on a Monday...
        public const int DeliveryHour = 8;          // ...at 8 (DeliveryHelper.DeliveryHour)

        public const int UndoDays = 14;             // days a raise, an offer matched or a price can be undone
        public const int HireUndoDays = 3;          // days a hire can be undone
        public const int HireWeekHours = 40;        // hours: a hire takes a week's pay out of the budget
        public const int PriceStep = 10;            // thousandths a price must move before it is changed
        public const int StockStep = 50;            // thousandths an order must move before it is changed
        public const int LearnHours = 12;           // hours of use at least before an order is worked out from them

        // places and districts with a manager: one for a place or a district, so the firm's own size is the real limit and this only bounds the saved line
        public const int ManagersMost = 256;
        public const int DecisionsKept = 160;
        public const int ItemsInDecision = 12;      // products one decision changes at most
        public const int SnapsMost = 32;            // products one place's stock is followed for
        public const int HeldMost = 32;             // products one place's manager leaves to the player
        public const int OrderMost = 99999;         // units, where a product has no limit of its own

        public static int Step(int[] steps, int index)
        {
            return steps[CompanyCatalogue.Clamp(index, 0, steps.Length - 1)];
        }
    }

    /// <summary>
    /// The managers' rules, game-free (EconomyCheck compiles them): who runs a place and how well, a mistake's chance and
    /// its bound, and each kind of decision within the player's limit. A mistake never takes a decision past a limit: it
    /// is a meaner answer, a match let go, a claim left for the player, an order a share off or a lower price inside the band.
    /// </summary>
    public static class ManagerRules
    {
        /// <summary>The kinds a place has, a bit each.</summary>
        public static int Kinds(ManagedKind kind)
        {
            switch (kind)
            {
                case ManagedKind.Shop: return (1 << (int)ManagerTask.Count) - 1;
                case ManagedKind.Works: return Bit(ManagerTask.Stock) | Bit(ManagerTask.Rota) | Bit(ManagerTask.Hiring) | Bit(ManagerTask.Leases);
                default: return Bit(ManagerTask.Stock) | Bit(ManagerTask.Hiring) | Bit(ManagerTask.Leases);
            }
        }

        public static int Bit(ManagerTask task)
        {
            return 1 << (int)task;
        }

        public static bool Has(int tasks, ManagerTask task)
        {
            return (tasks & Bit(task)) != 0;
        }

        /// <summary>
        /// Whether a place's manager makes this kind of decision at all: its switch on and a kind the place has. With the
        /// switch off nothing of that kind is done there, at its hour, by a test button or by a job already waiting.
        /// </summary>
        public static bool Runs(int tasks, ManagedKind kind, ManagerTask task)
        {
            return Has(tasks, task) && Has(Kinds(kind), task);
        }

        /// <summary>
        /// Whether a kind of decision is made at this hour of this day: prices at 8, requests, offers, overtime and claims
        /// at 9, hiring at 11, a Sunday's orders at 12 and its rota at 21. No other hour makes one, so a change by a
        /// manager comes at a time the player can know.
        /// </summary>
        public static bool Due(int day, int hour, ManagerTask task)
        {
            bool sunday = Weekday(day) == ManagerCatalogue.Sunday;
            switch (task)
            {
                case ManagerTask.Prices: return hour == ManagerCatalogue.PriceHour;
                case ManagerTask.Raises:
                case ManagerTask.Offers:
                case ManagerTask.Overtime:
                case ManagerTask.Claims: return hour == ManagerCatalogue.StaffHour;
                case ManagerTask.Hiring: return hour == ManagerCatalogue.HireHour;
                case ManagerTask.Marketing: return hour == ManagerCatalogue.MarketHour;
                case ManagerTask.Leases: return hour == ManagerCatalogue.StaffHour;
                case ManagerTask.Reviews: return hour == ManagerCatalogue.StaffHour;
                case ManagerTask.Stock: return sunday && hour == ManagerCatalogue.StockHour;
                case ManagerTask.Rota: return sunday && hour == ManagerCatalogue.RotaHour;
                default: return false;
            }
        }

        /// <summary>
        /// The week's rota: the week as it is (rated) against the planner's new one for the same hours. A week with every
        /// wanted hour manned and everybody who can work on it is left alone; otherwise the new one is written only if it
        /// is whole: nobody on the rota now taken off (the hours kept at a kind of station the plan does not fill count as theirs), no hour manned now
        /// left empty, and something mended (more hours covered or more staff on it). Those the planner leaves as they are count for neither. The hours arrays get each
        /// worker's hours, <paramref name="dropped"/> how many it would take off. Cost: one pass over both weeks' cells.
        /// </summary>
        public static RotaCall Rota(RotaPlan now, RotaPlan fill, RotaProblem problem, bool[] fixedWorker, int[] hoursNow, int[] hoursAfter, out int dropped)
        {
            dropped = 0;
            int workers = problem.Workers, stations = problem.Stations;
            Count(now, stations, workers, hoursNow);
            Held(problem, workers, hoursNow);   // the week as it is keeps those hours as the new one does: the same people are on both sides
            Count(fill, stations, workers, hoursAfter);
            Held(problem, workers, hoursAfter);
            int placedNow = 0, placedAfter = 0;
            bool unplaced = false;
            for (int w = 0; w < workers; w++)
            {
                if (fixedWorker != null && w < fixedWorker.Length && fixedWorker[w])
                {
                    continue;
                }
                placedNow += hoursNow[w] > 0 ? 1 : 0;
                placedAfter += hoursAfter[w] > 0 ? 1 : 0;
                dropped += hoursNow[w] > 0 && hoursAfter[w] == 0 ? 1 : 0;
                unplaced |= hoursNow[w] == 0 && Placeable(problem, w);
            }
            if (now.CoveredHours >= now.WantedHours && !unplaced)
            {
                return RotaCall.Whole;
            }
            if (dropped > 0)
            {
                return RotaCall.LeavesOut;
            }
            if (fill.CoveredHours < now.CoveredHours)
            {
                return RotaCall.CoversLess;
            }
            return fill.CoveredHours > now.CoveredHours || placedAfter > placedNow ? RotaCall.Write : RotaCall.NoBetter;
        }

        /// <summary>
        /// The person a new rota moves to another station, for the manager's log ("moved Lena Adler from the fryer to the grill"): of those on both weeks (the planner's
        /// own fixed ones apart), whose main station (the one they stand at for most hours) is not the same, the one with the most hours at the new one. False when nobody
        /// changes station. Cost: one pass over both weeks' cells, once a week a place.
        /// </summary>
        public static bool Move(RotaPlan now, RotaPlan fill, int stations, int workers, bool[] fixedWorker, out int worker, out int from, out int to)
        {
            worker = from = to = -1;
            int most = 0;
            if (now == null || fill == null || stations <= 0 || workers <= 0 || now.Stations != stations || fill.Stations != stations)
            {
                return false;
            }
            int cells = Math.Min(Math.Min(now.At.Length, fill.At.Length), RotaCatalogue.Cells * stations);
            for (int w = 0; w < workers; w++)
            {
                if (fixedWorker != null && w < fixedWorker.Length && fixedWorker[w])
                {
                    continue;
                }
                int a = MainStation(now, stations, cells, w, out int hoursNow), b = MainStation(fill, stations, cells, w, out int hoursAfter);
                if (a >= 0 && b >= 0 && a != b && hoursNow > 0 && hoursAfter > most)
                {
                    most = hoursAfter;
                    worker = w;
                    from = a;
                    to = b;
                }
            }
            return worker >= 0;
        }

        // The station a worker stands at for most hours of a week, the lowest on a tie; -1 for none, and the hours they stand there.
        private static int MainStation(RotaPlan plan, int stations, int cells, int worker, out int hours)
        {
            int best = -1;
            hours = 0;
            for (int s = 0; s < stations; s++)
            {
                int n = 0;
                for (int c = s; c < cells; c += stations)
                {
                    n += plan.At[c] == worker ? 1 : 0;
                }
                if (n > hours)
                {
                    hours = n;
                    best = s;
                }
            }
            return best;
        }

        /// <summary>
        /// Double bookings in a week as it stands: a person on two stations in the same hour. Counts the hours (cells) with a person on
        /// two or more stations, and names the first: the person's place in the planner's list and the cell (day * 24 + hour). The
        /// same sum BizMan's problem list names for the shown day (the kit's schedule), so the manager and the player see one problem.
        /// Cost: one pass over the week's cells, each against the others of its hour.
        /// </summary>
        public static int DoubleBooked(RotaPlan plan, int stations, int workers, out int worker, out int cell)
        {
            worker = -1;
            cell = -1;
            int count = 0;
            int width = Math.Min(stations, plan.Stations);
            int cells = width > 0 ? Math.Min(RotaCatalogue.Cells, plan.At.Length / plan.Stations) : 0;
            for (int c = 0; c < cells; c++)
            {
                bool counted = false;
                for (int s = 0; s < width && !counted; s++)
                {
                    int w = plan.At[c * plan.Stations + s];
                    if (w < 0 || w >= workers)
                    {
                        continue;
                    }
                    for (int t = s + 1; t < width; t++)
                    {
                        if (plan.At[c * plan.Stations + t] == w)
                        {
                            count++;
                            counted = true;
                            if (cell < 0)
                            {
                                worker = w;
                                cell = c;
                            }
                            break;
                        }
                    }
                }
            }
            return count;
        }

        /// <summary>
        /// Whether a double booking is news: it is told once, as (worker, first cell, hours) for a place, and again only when it changes.
        /// A week with none forgets the place, so one that comes back is told afresh. Not saved: a load tells a standing one once more.
        /// </summary>
        public static bool DoubleIsNew(System.Collections.Generic.Dictionary<string, long> told, string place, int worker, int cell, int count)
        {
            if (count <= 0 || worker < 0 || cell < 0)
            {
                told.Remove(place);
                return false;
            }
            long key = ((long)worker * 1000 + cell) * 1000 + count;
            if (told.TryGetValue(place, out long last) && last == key)
            {
                return false;
            }
            told[place] = key;
            return true;
        }

        // Each worker's hours in a week: one for every cell of a station they hold.
        private static void Count(RotaPlan plan, int stations, int workers, int[] hours)
        {
            Array.Clear(hours, 0, Math.Min(hours.Length, workers));
            int cells = Math.Min(plan.At.Length, RotaCatalogue.Cells * Math.Min(stations, plan.Stations));
            for (int i = 0; i < cells; i++)
            {
                int w = plan.At[i];
                if (w >= 0 && w < workers)
                {
                    hours[w]++;
                }
            }
        }

        // The hours each person keeps at the kinds of station the plan does not fill (RotaProblem.Held): the new rota leaves those shifts as they are,
        // so somebody who works only there is not taken off it.
        private static void Held(RotaProblem problem, int workers, int[] hours)
        {
            if (problem.Held == null)
            {
                return;
            }
            for (int w = 0; w < workers; w++)
            {
                for (int d = 0; d < 7 && w * 7 + d < problem.Held.Length; d++)
                {
                    hours[w] += RotaSolver.Bits(problem.Held[w * 7 + d]);
                }
            }
        }

        // Somebody who can stand at one of the stations at all (a skill it takes).
        private static bool Placeable(RotaProblem problem, int w)
        {
            for (int s = 0; s < problem.Stations; s++)
            {
                if (problem.Can[w * problem.Stations + s] > 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The game's weekday of a day, Monday 0 (TimeHelper.GetDayOfWeek counts from day 1, a Monday).</summary>
        public static int Weekday(int day)
        {
            return ((day - 1) % 7 + 7) % 7;
        }

        /// <summary>The skill a regional manager stands in with at a place whose own manager is off sick.</summary>
        public static int FromAfar(int skill)
        {
            return Math.Max(0, CompanyCatalogue.Clamp(skill, 0, 100) - ManagerCatalogue.RegionalFar);
        }

        /// <summary>A decision's chance of a mistake, thousandths: less with skill, less again with a regional manager over them.</summary>
        public static int MistakeChance(int skill, int review)
        {
            int chance = ManagerCatalogue.MistakeMost * (100 - CompanyCatalogue.Clamp(skill, 0, 100)) / 100;
            return chance * (1000 - ManagerCatalogue.ReviewCut * CompanyCatalogue.Clamp(review, 0, 100) / 100) / 1000;
        }

        /// <summary>The days a settled request waited, put at the end of a manager's ring of the last <see cref="ManagerCatalogue.SpeedKept"/>.</summary>
        public static void AddSpeed(System.Collections.Generic.List<int> ring, int days)
        {
            ring.Add(CompanyCatalogue.Clamp(days, 0, 99));
            while (ring.Count > ManagerCatalogue.SpeedKept)
            {
                ring.RemoveAt(0);
            }
        }

        /// <summary>
        /// How fast a manager answers, 0 to 100: a hundred less the mean days their last settled requests waited, scaled so that a mean of
        /// <see cref="ManagerCatalogue.SpeedDays"/> days is nothing. -1 before any has been settled.
        /// </summary>
        public static int Speed(System.Collections.Generic.IList<int> ring)
        {
            if (ring == null || ring.Count == 0)
            {
                return -1;
            }
            long sum = 0;
            for (int i = 0; i < ring.Count; i++)
            {
                sum += Math.Max(0, ring[i]);
            }
            long meanHundredths = sum * 100 / ring.Count;
            return CompanyCatalogue.Clamp((int)(100 - meanHundredths / ManagerCatalogue.SpeedDays), 0, 100);
        }

        /// <summary>
        /// A manager's judgement, 0 to 100: how rarely they err. The skill's own chance of a mistake (<see cref="MistakeChance"/>) is the grade while little
        /// has been decided, and the month's mistakes against its decisions take over as the number grows.
        /// </summary>
        public static int Judgement(int skill, int review, int decided, int mistakes)
        {
            int expected = MistakeChance(skill, review);
            int seen = Math.Max(0, decided);
            int observed = seen > 0 ? (int)Math.Min(1000L, Math.Max(0, mistakes) * 1000L / seen) : expected;
            int weight = Math.Min(seen, ManagerCatalogue.JudgeLearn);
            int rate = (observed * weight + expected * (ManagerCatalogue.JudgeLearn - weight)) / ManagerCatalogue.JudgeLearn;
            return CompanyCatalogue.Clamp(100 - rate * 100 / ManagerCatalogue.MistakeMost, 0, 100);
        }

        /// <summary>A manager's thrift, 0 to 100: how much of the month's budget is still there. -1 with no budget to spend.</summary>
        public static int Thrift(int spent, int budget)
        {
            return budget <= 0 ? -1 : CompanyCatalogue.Clamp(100 - (int)(Math.Max(0, spent) * 100L / budget), 0, 100);
        }

        /// <summary>The crew's morale under a manager, 0 to 100: the staff's standing on average. -1 with no staff.</summary>
        public static int Morale(int standing, int staff)
        {
            return staff <= 0 ? -1 : CompanyCatalogue.Clamp(standing, 0, 100);
        }

        /// <summary>A number from 0 to 999, always the same for the same save, day, place, kind and subject.</summary>
        public static int Roll(int seed, int day, string place, int task, string subject)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = Mix(h, seed);
                h = Mix(h, day);
                h = Mix(h, task);
                h = Mix(h, place);
                h = Mix(h, subject);
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return (int)(h % 1000u);
            }
        }

        private static uint Mix(uint h, int value)
        {
            unchecked
            {
                for (int i = 0; i < 4; i++)
                {
                    h = (h ^ (uint)((value >> (i * 8)) & 0xff)) * 16777619u;
                }
                return h;
            }
        }

        private static uint Mix(uint h, string text)
        {
            unchecked
            {
                for (int i = 0; text != null && i < text.Length; i++)
                {
                    h = (h ^ text[i]) * 16777619u;
                }
                return (h ^ 0xffu) * 16777619u;
            }
        }

        /// <summary>The manager's allowance a day, at today's prices (the index in tenths of a point).</summary>
        public static int Allowance(int role, int skill, int index)
        {
            int r = CompanyCatalogue.Clamp(role, 0, ManagerCatalogue.AllowanceBase.Length - 1);
            return CompanyCatalogue.AtPrices(ManagerCatalogue.AllowanceBase[r] + ManagerCatalogue.AllowancePerSkill[r] * CompanyCatalogue.Clamp(skill, 0, 100), index);
        }

        /// <summary>The most anybody is paid an hour under a wage band, hundredths.</summary>
        public static int Ceiling(int going, int bandStep)
        {
            return CompanyCatalogue.Share(Math.Max(0, going), ManagerCatalogue.Step(ManagerCatalogue.WageBands, bandStep));
        }

        /// <summary>
        /// The answer to a request for a raise: all of it if the pay asked for is inside the ceiling, else "less" if half
        /// of it is, else no. A mistake is one answer meaner, never more generous than the band.
        /// </summary>
        public static RaiseAnswer RaiseAnswerFor(int paid, int askTo, int ceiling, bool mistake)
        {
            int asked = Math.Max(0, askTo - paid);
            RaiseAnswer answer = paid + asked <= ceiling ? RaiseAnswer.Agree
                : paid + asked * CompanyCatalogue.RaiseLessShare / 100 <= ceiling ? RaiseAnswer.Less
                : RaiseAnswer.Refuse;
            if (mistake)
            {
                answer = answer == RaiseAnswer.Agree ? RaiseAnswer.Less : RaiseAnswer.Refuse;
            }
            return answer;
        }

        /// <summary>
        /// A refusal a manager would give becomes a one-off bonus when the month's budget left covers it (the bonus is money out of that budget).
        /// A raise, whole or half, stays one, and a mistake never adds a bonus.
        /// </summary>
        public static RaiseAnswer OrBonus(RaiseAnswer answer, int bonus, int left, bool mistake)
        {
            return answer == RaiseAnswer.Refuse && !mistake && bonus > 0 && bonus <= left ? RaiseAnswer.Bonus : answer;
        }

        /// <summary>Whether a rival's offer is matched: only inside the ceiling. A mistake lets somebody go who could have stayed.</summary>
        public static bool Match(int offer, int ceiling, bool mistake)
        {
            return offer > 0 && offer <= ceiling && !mistake;
        }

        /// <summary>
        /// Whether a manager who hires and lets go of crew lets somebody go for being late: <see cref="ManagerCatalogue.HireLate"/> late days running, and
        /// only when the job board has somebody to take their place inside the wage band and the budget, so a place is never left short by it.
        /// </summary>
        public static bool LetGo(int lateDays, bool replacementAvailable)
        {
            return lateDays >= ManagerCatalogue.HireLate && replacementAvailable;
        }

        /// <summary>
        /// The campaign a manager books: of those on offer (their cost and the customers they add, per cent) the best effect for the money that fits what
        /// is left of the month's marketing limit and adds at least <paramref name="least"/> per cent; ties go to the cheaper. A mistake takes the cheapest
        /// that fits instead, never one past the limit. -1 for none.
        /// </summary>
        public static int Campaign(int[] cost, int[] effect, int count, int left, int least, bool mistake)
        {
            int best = -1, cheapest = -1;
            for (int i = 0; i < count; i++)
            {
                if (cost[i] <= 0 || cost[i] > left || effect[i] < least)
                {
                    continue;
                }
                cheapest = cheapest < 0 || cost[i] < cost[cheapest] ? i : cheapest;
                if (best < 0 || (long)effect[i] * cost[best] > (long)effect[best] * cost[i]
                    || ((long)effect[i] * cost[best] == (long)effect[best] * cost[i] && cost[i] < cost[best]))
                {
                    best = i;
                }
            }
            return mistake ? cheapest : best;
        }

        /// <summary>The budget left this month, never less than nothing.</summary>
        public static int Left(int budget, int spent)
        {
            return Math.Max(0, budget - Math.Max(0, spent));
        }

        /// <summary>Whether overtime is agreed: all its days must fit the budget left. A mistake turns it down.</summary>
        public static bool Overtime(int costADay, int days, int left, bool mistake)
        {
            long cost = (long)Math.Max(0, costADay) * Math.Max(0, days);
            return cost > 0 && cost <= left && !mistake;
        }

        /// <summary>
        /// Whether a claim is worth putting in: what it pays against what it adds to the next term (the loading on every
        /// day's premium of a term). A mistake leaves it for the player, who has the rest of its days to put it in.
        /// </summary>
        public static bool Claim(int payout, int premium, int termDays, bool mistake)
        {
            long adds = (long)Math.Max(0, premium) * CompanyCatalogue.ClaimLoading * Math.Max(0, termDays) / 1000;
            return payout > 0 && payout >= adds && !mistake;
        }

        /// <summary>How many Mondays at 8, the moment the game turns its weekly delivery counts over, lie after one moment and up to another.</summary>
        public static int Turns(int fromDay, int fromHour, int toDay, int toHour)
        {
            if (toDay < fromDay || (toDay == fromDay && toHour <= fromHour))
            {
                return 0;
            }
            int turns = 0;
            for (int day = fromDay; day <= toDay && turns < 3; day++)
            {
                if (Weekday(day) != ManagerCatalogue.DeliveryWeekday)
                {
                    continue;
                }
                bool after = day > fromDay || fromHour < ManagerCatalogue.DeliveryHour;
                bool upTo = day < toDay || toHour >= ManagerCatalogue.DeliveryHour;
                turns += after && upTo ? 1 : 0;
            }
            return turns;
        }

        /// <summary>
        /// Units a product's contracts brought since a look, from the game's counts of this week and last
        /// (DeliveryContractItem.amountOrderedThisWeek and amountOrderedLastWeek); -1 when more than one week has turned.
        /// </summary>
        public static int Delivered(int turns, int thisWeekThen, int lastWeekNow, int thisWeekNow)
        {
            if (turns == 0)
            {
                return Math.Max(0, thisWeekNow - thisWeekThen);
            }
            return turns == 1 ? Math.Max(0, lastWeekNow - thisWeekThen) + Math.Max(0, thisWeekNow) : -1;
        }

        /// <summary>
        /// The same at a place whose orders come in parts on several days of the week (delivery days). The parts are counted apart from the game's counts, by the week
        /// (<paramref name="parts"/>: this week's), so what came since a look is those and what other orders brought this week. -1 unless the look was made after the last
        /// delivery hour of the week before: how much of a week's parts had come by a look is not kept, so the use is known a week later.
        /// </summary>
        public static int DeliveredInParts(int turns, int lookDay, int lookHour, int parts, int thisWeekNow)
        {
            return turns == 1 && HoursToDelivery(lookDay, lookHour) <= 24 ? Math.Max(0, parts) + Math.Max(0, thisWeekNow) : -1;
        }

        /// <summary>Thousandths of a unit used a day since a look; -1 with too few hours to tell.</summary>
        public static int Use(int stockThen, int delivered, int stockNow, int hours)
        {
            if (hours < ManagerCatalogue.LearnHours || delivered < 0)
            {
                return -1;
            }
            long used = Math.Max(0L, (long)Math.Max(0, stockThen) + delivered - Math.Max(0, stockNow));
            return (int)Math.Min(int.MaxValue / 4, used * 24000L / hours);
        }

        /// <summary>Hours from one moment of the week to the next Monday at 8.</summary>
        public static int HoursToDelivery(int day, int hour)
        {
            int days = (7 + ManagerCatalogue.DeliveryWeekday - Weekday(day)) % 7;
            int hours = days * 24 + ManagerCatalogue.DeliveryHour - CompanyCatalogue.Clamp(hour, 0, 23);
            return hours <= 0 ? hours + 7 * 24 : hours;
        }

        /// <summary>
        /// The order for a Monday: the week's use and the floor's days on top, less what is expected to be left when the
        /// delivery comes. A mistake moves it by a share (thousandths, signed); inside nothing and the product's limit.
        /// </summary>
        public static int Order(int usePerDay, int stockNow, int hoursToDelivery, int floorDays, int most, int slip)
        {
            if (usePerDay < 0)
            {
                return -1;
            }
            long left = Math.Max(0L, (long)Math.Max(0, stockNow) * 1000 - (long)usePerDay * Math.Max(0, hoursToDelivery) / 24);
            long wanted = (long)usePerDay * (7 + Math.Max(0, floorDays)) - left;
            long units = wanted <= 0 ? 0 : (wanted + 999) / 1000;
            units = units * (1000 + CompanyCatalogue.Clamp(slip, -ManagerCatalogue.StockSlipMost, ManagerCatalogue.StockSlipMost)) / 1000;
            int cap = most > 0 ? most : ManagerCatalogue.OrderMost;
            return (int)Math.Max(0L, Math.Min(cap, units));
        }

        public const int WeekAhead = 6;   // days after a delivery that its order is for: what a supply contract brings up to then is counted

        /// <summary>An order less what a supply contract brings in the week it is for (Suppliers): never under nothing, and an order not yet known stays so.</summary>
        public static int LessComing(int order, int coming)
        {
            return order < 0 ? order : Math.Max(0, order - Math.Max(0, coming));
        }

        /// <summary>Units come since a look with those a supply contract brought added; -1 (too long ago to tell) stays so.</summary>
        public static int WithSupply(int delivered, int supplied)
        {
            return delivered < 0 ? delivered : delivered + Math.Max(0, supplied);
        }

        /// <summary>A mistake's share of an order, thousandths: as large as the skill is small, up or down by the roll.</summary>
        public static int Slip(int skill, int roll, bool mistake)
        {
            if (!mistake)
            {
                return 0;
            }
            int size = ManagerCatalogue.StockSlipMost * (100 - CompanyCatalogue.Clamp(skill, 0, 100)) / 100;
            return (roll & 1) == 0 ? size : -size;
        }

        /// <summary>Whether a change from one figure to another is worth making: by at least a share, and by one at least.</summary>
        public static bool Moves(int before, int after, int step)
        {
            int gap = Math.Abs(after - before);
            return gap >= 1 && (long)gap * 1000 >= (long)Math.Abs(before) * step;
        }

        /// <summary>A price in cents inside the band around the market price; -1 when there is no market price to judge by.</summary>
        public static int Price(int suggested, int market, int lowStep, int highStep)
        {
            if (market <= 0 || suggested <= 0)
            {
                return -1;
            }
            int low = CompanyCatalogue.Share(market, ManagerCatalogue.Step(ManagerCatalogue.PriceLows, lowStep));
            int high = CompanyCatalogue.Share(market, ManagerCatalogue.Step(ManagerCatalogue.PriceHighs, highStep));
            return CompanyCatalogue.Clamp(suggested, Math.Max(1, low), Math.Max(1, high));
        }

        /// <summary>Money a hire takes out of the budget: a week of the wage, in whole units.</summary>
        public static int HireCost(int wage)
        {
            return (int)Math.Min(int.MaxValue / 4, (long)Math.Max(0, wage) * ManagerCatalogue.HireWeekHours / 100);
        }

        /// <summary>
        /// The candidate hired, by their place in the lists; -1 for none. Only those inside the ceiling for their own skill
        /// whose week fits the budget left; of them the most skilled, then the cheapest, then the first. A mistake takes the
        /// next best where there is one.
        /// </summary>
        public static int Pick(int[] wages, int[] goings, int[] skills, int count, int bandStep, int left, bool mistake)
        {
            int best = -1, second = -1;
            for (int i = 0; i < count; i++)
            {
                if (wages[i] <= 0 || wages[i] > Ceiling(goings[i], bandStep) || HireCost(wages[i]) > left)
                {
                    continue;
                }
                if (best < 0 || Better(i, best, wages, skills))
                {
                    second = best;
                    best = i;
                }
                else if (second < 0 || Better(i, second, wages, skills))
                {
                    second = i;
                }
            }
            return mistake && second >= 0 ? second : best;
        }

        private static bool Better(int a, int b, int[] wages, int[] skills)
        {
            return skills[a] != skills[b] ? skills[a] > skills[b] : wages[a] < wages[b];
        }

        /// <summary>
        /// Whether a manager answers this kind of thing at a place, so the company asks the player nothing: only with the
        /// managers on, a manager there who was found at work, the kind given, and never their own request or offer.
        /// Switched off (or the post empty) it is false, and the player is asked again as before.
        /// </summary>
        public static bool Answers(bool on, ManagerFile m, ManagerTask task, string employee)
        {
            return on && m != null && m.Seen && Has(m.Tasks, task) && !string.Equals(m.Id, employee, StringComparison.Ordinal);
        }

        /// <summary>
        /// Who decides at a place today: 1 its manager (with the regional manager's review while the regional manager is at
        /// work: one off sick looks over nothing), 2 the regional manager standing in for a manager off sick, 0 nobody (the
        /// decisions wait a day).
        /// </summary>
        public static int Decider(bool own, bool ownSick, int ownSkill, bool region, bool regionSick, int regionSkill, out int skill, out int review)
        {
            skill = review = 0;
            if (!own)
            {
                return 0;
            }
            if (!ownSick)
            {
                skill = CompanyCatalogue.Clamp(ownSkill, 0, 100);
                review = region && !regionSick ? CompanyCatalogue.Clamp(regionSkill, 0, 100) : 0;
                return 1;
            }
            if (!region || regionSick)
            {
                return 0;
            }
            skill = FromAfar(regionSkill);
            return 2;
        }

        /// <summary>Whether a decision is still inside the days it can be undone in: a hire's few, the rest's fortnight.</summary>
        public static bool InTime(ManagerTask task, int made, int day)
        {
            return day - made <= (task == ManagerTask.Hiring ? ManagerCatalogue.HireUndoDays : ManagerCatalogue.UndoDays);
        }

        /// <summary>Whether the delivery an order was set for has not come yet (the game delivers at 8 on its day).</summary>
        public static bool Undelivered(int deliveryDay, int day, int hour)
        {
            return day < deliveryDay || (day == deliveryDay && hour < ManagerCatalogue.DeliveryHour);
        }

        /// <summary>Whether a figure the manager set has been changed since by somebody else: the player, in the game's own screen.</summary>
        public static bool Changed(bool set, int setTo, int now)
        {
            return set && setTo != now;
        }

        /// <summary>Whether a month has ended since it began.</summary>
        public static bool MonthOver(int from, int day, int monthDays)
        {
            return day - from >= Math.Max(1, monthDays);
        }
    }
}

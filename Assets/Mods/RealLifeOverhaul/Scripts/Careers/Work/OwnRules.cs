using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Careers
{
    /// <summary>Where a freelance contract stands: the saved number of <see cref="Contract.Stage"/>.</summary>
    public enum ContractStep
    {
        Offered = 0, Taken = 1, Done = 2, Late = 3, Lapsed = 4, Dropped = 5
    }

    /// <summary>A piece of freelance work for a client of the city. Game-free.</summary>
    public sealed class Contract
    {
        public int Id, Prof, Rank;
        public string Client = string.Empty;
        public string Street = string.Empty;   // where it is done, for a trade: the client's building
        public int Number;
        public int Hours, Minutes;             // asked for, and worked so far (minutes)
        public long Fee;                       // whole money at the start's prices
        public int Due;                        // the day it is due
        public int Lapse;                      // an offer not taken lapses on this day
        public int Stage;                      // ContractStep
        public bool Practice;                  // came to the player's own practice

        public ContractStep At => (ContractStep)Stage;

        public Profession Def => ProCatalogue.Find(Prof);
    }

    /// <summary>The player's own practice in a profession. Game-free.</summary>
    public sealed class Practice
    {
        public int Prof = -1;
        public int Opened;
        public int Reputation = OwnRules.PracticeStart;   // 0 to 100
        public int Served, Late;

        public bool Open => Prof >= 0;
    }

    /// <summary>The rules of working for oneself in plain numbers: founding, a practice, colleagues, a restraint clause, contracts and side work. Game-free.</summary>
    public static class OwnRules
    {
        public const int FoundLeastRank = 1;        // the second rung up may leave to found a company
        public const int ColleaguesMost = 3;
        public const int ColleaguesDays = 30;       // days the colleagues wait for the player's firm
        public const int RestraintDays = 120;       // a restraint clause binds this long after leaving, for a year of 365 days
        public const int ClaimWeeks = 8;            // a former employer's claim: weeks of the player's last pay...
        public const int ClaimWeeksPerColleague = 2;   // ...and more for each colleague taken
        public const int ClaimColleagues = 700;     // per mille: a claim when colleagues were taken under a clause
        public const int ClaimSameField = 350;      // ...when the player works in the same field for themselves
        public const int FounderMost = 150;         // thousandths a founder's record adds to a pitch's start (VentureMeeting's 500)

        public const int FreelanceBp = 13000;       // a contract pays this much of the player's rate an hour (basis points)
        public const int PracticeBp = 14000;        // ...more at the player's own practice
        public const int OfficeBp = 1000;           // ...and more again from an office of the player's own
        public const int LateCutBp = 3000;          // a late delivery is paid this much less
        public const int ContractsMost = 6;         // offers and contracts at once
        public const int ContractsKept = ContractsMost * 2;   // what a save holds: the live ones and the newest finished, the rest of the book let go
        public const int ContractDaysLeast = 6, ContractDaysMost = 14;
        public const int OfferDays = 3;
        public static readonly int[] HoursOf = { 8, 12, 16, 24, 32 };   // a contract's size
        public const int SittingMinutes = 180;      // a stint of work on a contract
        public const int SittingHoursLeast = 1;     // hours: the shortest stint the work panel's slider offers
        public const int SittingHoursMost = 12;     // hours: the longest; a contract can run to 32 hours, and a stint is stopped at any time
        public const int SittingHoursDefault = SittingMinutes / 60;   // hours: a stint before the slider was, and where the slider starts until the player moves it
        public const int SideWorkFound = 80;        // per mille a stint of side work under an exclusive contract is noticed
        public const int OfferChance = 250;         // per mille a day a freelancer is offered a contract...
        public const int PracticeChance = 450;      // ...and a practice, by its name

        public const int PracticeStart = 20;
        public const int PracticeOnTime = 3, PracticeLate = -6;
        public static int RegisterFee(Profession p) =>
            p.Id == ProCatalogue.Lawyer ? 1500 : p.Id == ProCatalogue.Accountant ? 900 : p.Id == ProCatalogue.Architect || p.Id == ProCatalogue.CivilEngineer ? 700 : 300;

        /// <summary>True for a profession whose people can leave to found a tech company.</summary>
        public static bool CanFound(Profession p)
        {
            return p.Family == (int)Tech.Family.Engineering || p.Family == (int)Tech.Family.Data || p.Family == (int)Tech.Family.Security || p.Family == (int)Tech.Family.Design
                   || p.Family == (int)Tech.Family.Product || p.Family == (int)Tech.Family.Support;
        }

        /// <summary>True for a profession that can be practised on one's own (law, accounts, architecture, design, the trades...); the regulated need their certificate.</summary>
        public static bool CanPractise(Profession p, StudyFile f)
        {
            switch (p.Id)
            {
                case ProCatalogue.Lawyer: return HasCert(f, 8);
                case ProCatalogue.Accountant: return HasCert(f, 6);
                case ProCatalogue.Architect:
                case ProCatalogue.CivilEngineer: return HasCert(f, 7);
                case ProCatalogue.Designer:
                case ProCatalogue.Marketer:
                case ProCatalogue.HumanResources:
                case ProCatalogue.Developer:
                case ProCatalogue.Electrician:
                case ProCatalogue.Plumber:
                case ProCatalogue.Carpenter:
                    return ProRules.Qualified(f, p, Math.Min(1, p.Ranks.Length - 1));
                default: return false;
            }
        }

        private static bool HasCert(StudyFile f, int cert) => (StudyRules.Certs(f) & (1 << cert)) != 0;

        /// <summary>What a founder's record adds to a pitch, thousandths: 20 a rung of a tech profession, 10 a year of it, 3 a point of name; at most <see cref="FounderMost"/>.</summary>
        public static int FounderScore(int topRank, int yearsDays, int reputation)
        {
            int s = Math.Max(0, topRank) * 20 + Math.Max(0, yearsDays) / 365 * 10 + reputation * 3;
            return TalentCatalogue.Clamp(s, 0, FounderMost);
        }

        /// <summary>The claim a former employer files over a broken restraint clause, whole money at the start's prices.</summary>
        public static long ClaimFor(long weekPayCents, int colleagues)
        {
            return weekPayCents * (ClaimWeeks + ClaimWeeksPerColleague * Math.Max(0, colleagues)) / 100;
        }

        /// <summary>The chance (per mille) a former employer files a claim: for colleagues taken, or for work in the same field.</summary>
        public static int ClaimChance(bool colleagues) => colleagues ? ClaimColleagues : ClaimSameField;

        /// <summary>A contract's fee, whole money at the start's prices: the hours at the rank's rate, by the freelance premium, a practice's and an office's.</summary>
        public static long Fee(int rateCents, int hours, bool practice, bool office)
        {
            long bp = practice ? PracticeBp : FreelanceBp;
            bp += office ? OfficeBp : 0;
            return (long)rateCents * hours * bp / 10000 / 100;
        }

        /// <summary>What a contract delivered is paid: the fee, less for a late one.</summary>
        public static long Paid(Contract c, int day)
        {
            return day > c.Due ? c.Fee * (10000 - LateCutBp) / 10000 : c.Fee;
        }

        /// <summary>A practice's name after a delivery: up for one on time, down for a late one.</summary>
        public static void Delivered(Practice p, bool late)
        {
            if (p == null || !p.Open)
            {
                return;
            }
            p.Reputation = TalentCatalogue.Clamp(p.Reputation + (late ? PracticeLate : PracticeOnTime), 0, 100);
            p.Served++;
            p.Late += late ? 1 : 0;
        }

        /// <summary>
        /// A new head of the family takes over the working life as their own: the founder's practice (it rested on their qualifications, which do not pass on),
        /// contracts, restraint clause, waiting colleagues and founder's record stay with the founder. The pension pot, the pay earned and the days worked are money
        /// and history, so they stay. Game-free: one pass at the handover.
        /// </summary>
        public static void HandOver(WorkFile w)
        {
            w.Practice.Prof = -1;
            w.Practice.Opened = 0;
            w.Practice.Reputation = PracticeStart;
            w.Practice.Served = w.Practice.Late = 0;
            w.Contracts.Clear();
            w.RestraintUntil = 0;
            w.RestraintProf = -1;
            w.RestraintColleagues = 0;
            w.RestraintEmployer = string.Empty;
            w.RestraintWeek = 0;
            w.RestraintTested = false;
            w.ClaimNumber = 0;   // only the number shown on the Own tab: a claim already filed runs on in Justice
            w.ColleaguesUntil = w.ColleaguesCount = w.ColleaguesLevel = 0;
            w.ColleaguesProf = -1;
            w.FounderDay = w.FounderTop = 0;
            w.FounderProf = -1;
            w.FounderFrom = string.Empty;
            w.PracticeAfter = -1;
        }

        /// <summary>The chance (per mille) of a contract offer this day: a practice's by its name.</summary>
        public static int OfferChanceOf(Practice p)
        {
            return p != null && p.Open ? PracticeChance + p.Reputation * 3 : OfferChance;
        }

        /// <summary>The live contracts and offers.</summary>
        public static int Live(List<Contract> all)
        {
            int n = 0;
            for (int i = 0; i < all.Count; i++)
            {
                n += all[i].Stage <= (int)ContractStep.Taken ? 1 : 0;
            }
            return n;
        }

        /// <summary>
        /// The contracts a save keeps, in their order: every offer and contract still live, and the newest of those over (done, late, lapsed, dropped) as
        /// many as the room left to <see cref="ContractsKept"/> allows. Finished ones stay in the book for a month, so a book of old ones could fill the
        /// save's room and push out the newest contract, the one just taken. Returns how many were left out.
        /// </summary>
        public static int ForSave(List<Contract> all, List<Contract> into)
        {
            into.Clear();
            int finished = 0;
            for (int i = 0; i < all.Count; i++)
            {
                finished += all[i].Stage > (int)ContractStep.Taken ? 1 : 0;
            }
            int skip = Math.Max(0, finished - Math.Max(0, ContractsKept - (all.Count - finished)));   // the oldest finished ones
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Stage > (int)ContractStep.Taken && skip > 0)
                {
                    skip--;
                    continue;
                }
                into.Add(all[i]);
            }
            return all.Count - into.Count;
        }

        /// <summary>What a contract pays for an hour of its work, whole money at the start's prices (the fee over the hours asked for, rounded).</summary>
        public static int PerHour(Contract c)
        {
            return c.Hours <= 0 ? 0 : (int)Math.Min(int.MaxValue, (c.Fee + c.Hours / 2) / c.Hours);
        }

        /// <summary>Minutes of a contract still to work.</summary>
        public static int Left(Contract c) => Math.Max(0, c.Hours * 60 - c.Minutes);

        /// <summary>The slider's right end for a contract with this much left: the hours it takes, a part hour counted, never over <see cref="SittingHoursMost"/>.</summary>
        public static int StintMostHours(int leftMinutes) => Math.Min(SittingHoursMost, ShiftFactsRules.MostHours(leftMinutes));

        /// <summary>The hours the slider stands at: those asked for, held between its two ends for a contract with this much left.</summary>
        public static int StintHours(int hours, int leftMinutes)
        {
            int most = StintMostHours(leftMinutes);
            return hours < SittingHoursLeast ? SittingHoursLeast : hours > most ? most : hours;
        }

        /// <summary>The minutes a stint of these hours runs: the slider's hours, never more than the contract has left.</summary>
        public static int StintMinutes(int hours, int leftMinutes) => Math.Max(0, Math.Min(leftMinutes, StintHours(hours, leftMinutes) * 60));

        /// <summary>The minutes of a stint with no slider (its switch off): <see cref="SittingMinutes"/>, or what the contract has left.</summary>
        public static int FixedMinutes(int leftMinutes) => Math.Max(0, Math.Min(leftMinutes, SittingMinutes));

        /// <summary>True if a taken contract <paramref name="a"/> is worked before <paramref name="b"/> at a desk: the one due sooner, then the one taken on first (the lower id).</summary>
        public static bool WorkedBefore(Contract a, Contract b) => a.Due != b.Due ? a.Due < b.Due : a.Id < b.Id;

        /// <summary>The professions whose contracts are worked by hand at the client's building: the building trades, kitchen, salon, bar, door and warehouse.</summary>
        public static readonly int[] OnSiteIds =
        {
            ProCatalogue.Electrician, ProCatalogue.Plumber, ProCatalogue.Carpenter, ProCatalogue.Chef, ProCatalogue.Stylist,
            ProCatalogue.BarStaff, ProCatalogue.SecurityGuard, ProCatalogue.Warehouse
        };

        /// <summary>The business professions whose contracts stay desk work on purpose (management and sales are calls, quotes and paper).</summary>
        public static readonly int[] DeskBusinessIds = { ProCatalogue.Manager, ProCatalogue.Sales };

        /// <summary>True for hands-on work worked at the client's building (<see cref="OnSiteIds"/>): no desk of the player's is there. Every other profession is desk work.</summary>
        public static bool IsOnSite(Profession p)
        {
            if (p == null || p.Place != Workplace.Business)
            {
                return false;
            }
            for (int i = 0; i < OnSiteIds.Length; i++)
            {
                if (OnSiteIds[i] == p.Id)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// The profession the player works as at a desk of their own business of a type (Tech's OwnDesk): of those the type
        /// employs, one whose rank they could come in at now (ProRules.BestRank) has a role that adds to a firm's crew
        /// (FirmsRules.Counts; at a support company the rank of <see cref="DeskRank"/>); the highest level, the catalogue's
        /// first on a tie. -1, and <paramref name="rank"/> -1, for none.
        /// </summary>
        public static int FirmProfession(StudyFile f, string type, int day, int year, out int rank)
        {
            rank = -1;
            int best = -1, bestLevel = -1;
            if (f == null || f.Work == null || string.IsNullOrEmpty(type))
            {
                return -1;
            }
            for (int i = 0; i < ProCatalogue.All.Length; i++)
            {
                Profession p = ProCatalogue.All[i];
                if (!ProCatalogue.EmploysKept(p, type))
                {
                    continue;
                }
                int r = DeskRank(p, ProRules.BestRank(f, p, ProRules.Experience(f.Work, p.Id, day, year)), type);
                if (r < 0 || p.Ranks[r].Level <= bestLevel)
                {
                    continue;
                }
                best = p.Id;
                bestLevel = p.Ranks[r].Level;
                rank = r;
            }
            return best;
        }

        /// <summary>
        /// The professions a business type employs whose first rank adds to a firm's crew: those the player can work as at a desk there, once qualified. At a support company those with
        /// any rank that answers its customers (<see cref="DeskRank"/>): IT support, and a seller once they are an account manager.
        /// </summary>
        public static void FirmProfessions(string type, List<int> into)
        {
            into.Clear();
            for (int i = 0; i < ProCatalogue.All.Length && !string.IsNullOrEmpty(type); i++)
            {
                Profession p = ProCatalogue.All[i];
                if (ProCatalogue.EmploysKept(p, type) && (type == ProCatalogue.SupportType ? DeskRank(p, p.Ranks.Length - 1, type) >= 0 : CountsAtFirm(p.Ranks[0])))
                {
                    into.Add(p.Id);
                }
            }
        }

        /// <summary>
        /// The rank a player who could come in at <paramref name="best"/> works as at a desk of their own business of a type: that rank at the firms that build and sell, where every
        /// role that counts adds to the crew. A support company's day is made by the people who answer customers and by account managers alone (FirmsRules.WorksFor), so there it is the
        /// highest rank at or under theirs whose role is one of those: IT support's first ranks (an agent), a seller's account manager rank. -1 for none: an engineer's points would add
        /// nothing to its day.
        /// </summary>
        public static int DeskRank(Profession p, int best, string type)
        {
            if (p == null || best < 0 || best >= p.Ranks.Length)
            {
                return -1;
            }
            if (type != ProCatalogue.SupportType)
            {
                return CountsAtFirm(p.Ranks[best]) ? best : -1;
            }
            for (int r = best; r >= 0; r--)
            {
                ProRank rank = p.Ranks[r];
                if (rank.Role >= 0 && rank.Role < TalentCatalogue.RoleCount && FirmsRules.WorksFor(TalentCatalogue.Role(rank.Role), FirmKind.Support))
                {
                    return r;
                }
            }
            return -1;
        }

        // A rank whose role adds to a firm's crew (a role of the professions' that FirmsRules.Join counts).
        private static bool CountsAtFirm(ProRank r) => r.Role >= 0 && r.Role < TalentCatalogue.RoleCount && FirmsRules.Counts(TalentCatalogue.Role(r.Role));

        /// <summary>
        /// The skills a stint of own work trains and keeps up (-1: none), at a desk of a firm or on a contract: the hours teach the two of the rank's role, as a job's day
        /// does (<see cref="Profession.SkillsOf"/>), and the two of the profession's own that the role leaves out are kept up beside them, since the work done at a firm is
        /// its profession's whatever rank the owner has reached. An engineering manager's own work at a software firm trains Leadership and Delivery and keeps Coding and
        /// System design up too; before, it kept up the managing pair alone and the engineering pair faded.
        /// </summary>
        public static void WorkSkills(Profession p, int rank, out int learnA, out int learnB, out int keepA, out int keepB)
        {
            p.SkillsOf(rank, out learnA, out learnB);
            keepA = p.SkillA == learnA || p.SkillA == learnB ? -1 : p.SkillA;
            keepB = p.SkillB == learnA || p.SkillB == learnB ? -1 : p.SkillB;
        }

        /// <summary>
        /// A stint of own work applied to the player's skills: the two of <see cref="WorkSkills"/> taught at an hour's rate each for the minutes worked (StudyRules.WorkGain, with the
        /// management ladder's factor in thousandths), and every one of the four used that day, so none of them fades. The one rule of every path of own work.
        /// </summary>
        public static void Practise(StudyFile f, Profession p, int rank, int minutes, int day, int ladder)
        {
            WorkSkills(p, rank, out int a, out int b, out int keepA, out int keepB);
            StudyRules.Learn(f, a, StudyRules.WorkGain(f, a, minutes, ladder), day);
            StudyRules.Learn(f, b, StudyRules.WorkGain(f, b, minutes, ladder), day);
            StudyRules.Use(f, a, day);
            StudyRules.Use(f, b, day);
            StudyRules.Use(f, keepA, day);
            StudyRules.Use(f, keepB, day);
        }
    }
}

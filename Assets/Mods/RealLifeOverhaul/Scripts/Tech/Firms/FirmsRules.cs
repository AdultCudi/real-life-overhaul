using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What a contract's day came to, for the director to tell and to book.</summary>
    public struct WorkNote
    {
        public int Contract;
        public int Kind;             // 1 done, 2 failed, 3 billed, 4 offered, 5 tender won, 6 tender lost, 7 a tender put out, 8 lapsed, 9 one more change, 10 delivered and owed, 11 paid, 12 audit
        public long Amount;          // cents paid in (or a penalty taken off)
    }

    /// <summary>
    /// The rules of tech firms: who does the work, a product's day of building and selling, reputation, value and relief;
    /// contracts are in FirmsRules.Contracts. Game-free; every roll is <see cref="TechRandom"/>'s.
    /// </summary>
    public static partial class FirmsRules
    {
        public const int NoteDone = 1, NoteFailed = 2, NoteBilled = 3, NoteOffered = 4, NoteWon = 5, NoteLostTender = 6, NoteTender = 7, NoteLapsed = 8;
        public const int NoteChange = 9, NoteOwed = 10, NotePaid = 11, NoteScrutiny = 12;   // new kinds of client (TechClientRules): a change asked, owed, paid, an audit

        /// <summary>What the city's cycle does to spending on software, thousandths, boom to recession.</summary>
        public static readonly int[] CycleSpend = { 1100, 1000, 920, 820 };

        public static bool Makes(FirmKind firm, ProductKind kind) => (FirmsCatalogue.MakesProducts[(int)firm] & (1 << (int)kind)) != 0;

        public static bool Takes(FirmKind firm, WorkKind kind) => (FirmsCatalogue.TakesWork[(int)firm] & (1 << (int)kind)) != 0;

        /// <summary>True for a role whose points build products and contract work: engineering, data, security and infrastructure, but not testers.</summary>
        public static bool Builds(RoleDef r)
        {
            return r != null && r.Id != TalentCatalogue.QaTester && r.Id != TalentCatalogue.Technician   // a technician keeps racks running (InfraRules), a firm's products are not theirs to build
                   && (r.Family == Family.Engineering || r.Family == Family.Data || r.Family == Family.Security || r.Family == Family.Infrastructure);
        }

        /// <summary>True for a role that can work on a kind of contract: designers on branding, builders on the rest, with web designers on a website.</summary>
        public static bool CanDo(RoleDef r, WorkKind kind)
        {
            if (r == null)
            {
                return false;
            }
            if (kind == WorkKind.Branding)
            {
                return r.Family == Family.Design;
            }
            return Builds(r) || (kind == WorkKind.Website && r.Id == TalentCatalogue.WebDesigner);
        }

        /// <summary>True for a role that does any of a firm's work: its products, or a kind of contract it takes.</summary>
        public static bool WorksFor(RoleDef r, FirmKind firm)
        {
            if (firm == FirmKind.Support)
            {
                return r != null && (r.Family == Family.Support || r.Id == TalentCatalogue.AccountManager);   // answers customers: no product, no contract (Tech/Support)
            }
            if (FirmsCatalogue.MakesProducts[(int)firm] != 0 && Builds(r))
            {
                return true;
            }
            for (int k = 0; k < (int)WorkKind.Count; k++)
            {
                if (Takes(firm, (WorkKind)k) && CanDo(r, (WorkKind)k))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Minutes at work as a support person's part of a day, thousandths of a full working day: half a shift answers half as much, as half a shift of a builder's builds half as much.
        /// </summary>
        public static int DayMille(int minutes) => (int)(Math.Max(0, minutes) * 1000L / (TalentCatalogue.DayHours * 60));

        /// <summary>
        /// Support people's time (thousandths of full days) as a page writes it, in people: "4", or "4.5" where somebody worked part of a day. Cut to a tenth, and never to nothing for
        /// somebody who worked.
        /// </summary>
        public static string PeopleText(int days)
        {
            int tenths = days <= 0 ? 0 : Math.Max(1, days / 100);
            string whole = (tenths / 10).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return tenths % 10 == 0 ? whole : whole + "." + (tenths % 10).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// One person's day in a firm's crew by their role: builders' points to engineering (testers' to testing), designers'
        /// to design, product people's, sellers', and the time of a support person or an account manager by the minutes they
        /// worked (<see cref="DayMille"/>). The same for the firm's professionals and for the owner at a desk of their own
        /// (OwnDeskRules), so the two can never part. True when the pay of that work counts for the research and development
        /// relief.
        /// </summary>
        public static bool Join(ref Crew c, RoleDef r, int points, int minutes, bool senior, int faults, ref int seniors, ref long faultWeighted)
        {
            switch (r.Family)
            {
                case Family.Engineering:
                case Family.Data:
                case Family.Security:
                case Family.Infrastructure:
                    if (r.Id == TalentCatalogue.Technician)
                    {
                        return false;   // keeps racks running (InfraRules), builds no product: paid, but no points and no relief (Builds)
                    }
                    if (r.Id == TalentCatalogue.QaTester)
                    {
                        c.Testing += points;
                    }
                    else
                    {
                        c.Engineering += points;
                        c.Lab += (long)points * ResearchCatalogue.LabWeight(r.Id);   // their product points stay in Engineering: the lab's are beside them
                        seniors += senior ? points : 0;
                        faultWeighted += (long)faults * Math.Max(1, points);
                    }
                    return true;
                case Family.Design:
                    c.Design += points;
                    c.Web += r.Id == TalentCatalogue.WebDesigner ? points : 0;
                    return true;
                case Family.Product:
                    c.Product += points;
                    return true;
                case Family.Commercial:
                    c.Selling += points;
                    c.ManagerDays += r.Id == TalentCatalogue.AccountManager ? DayMille(minutes) : 0;
                    return false;
                case Family.Support:
                    c.SupportDays += DayMille(minutes);
                    c.LeadDays += r.Id == TalentCatalogue.SupportLead ? DayMille(minutes) : 0;
                    c.FixerDays += r.Id == TalentCatalogue.SupportEngineer ? DayMille(minutes) : 0;
                    c.AgentDays += r.Id != TalentCatalogue.SupportLead && r.Id != TalentCatalogue.SupportEngineer ? DayMille(minutes) : 0;
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>True for a role whose day adds something to a firm's crew (<see cref="Join"/>): every family it counts, a technician aside.</summary>
        public static bool Counts(RoleDef r)
        {
            if (r == null || r.Id == TalentCatalogue.Technician)
            {
                return false;
            }
            switch (r.Family)
            {
                case Family.Engineering:
                case Family.Data:
                case Family.Security:
                case Family.Infrastructure:
                case Family.Design:
                case Family.Product:
                case Family.Commercial:
                case Family.Support:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// A firm's days at work with one more counted: <paramref name="c"/> is what its people did on the day before <paramref name="day"/>. Those who build and those who answer customers are told
        /// apart. A day off (nobody there, or under half of the last day's work: the one agent who came in on a Saturday), and a day with fewer people, go by the group's last day at work
        /// (<see cref="Standing"/>): a client, a plan and a page judge a team by the days it works and not by its weekend, and a weekend with half the team is judged no worse than one with nobody.
        /// Only so far: <see cref="FirmsCatalogue.WeekOff"/> of each in seven days, and a day off only for a team away on no more than <see cref="FirmsCatalogue.WeekAway"/> of them, so one that
        /// comes in one day in three is judged as it is, and so is a firm closed for a while, whose team is forgotten after a week. A day already counted changes nothing. COST: a few sums a firm a
        /// day.
        /// </summary>
        public static TeamDays Counted(TeamDays t, in Crew c, int day)
        {
            int passed = day - t.Day;
            if (passed <= 0)
            {
                return t;
            }
            t.Day = day;
            if (AtWork(ref t.BuildAway, ref t.BuildOff, (long)c.Engineering + c.Design + c.Product + c.Testing, (long)t.Engineering + t.Design + t.Product + t.Testing, passed))
            {
                t.Engineering = c.Engineering;
                t.Design = c.Design;
                t.Product = c.Product;
                t.Testing = c.Testing;
                t.Faults = c.Faults;
                t.Lab = c.Lab;
            }
            if (AtWork(ref t.AnswerAway, ref t.AnswerOff, (long)c.SupportDays + c.ManagerDays, (long)t.SupportDays + t.ManagerDays, passed))
            {
                t.SupportDays = c.SupportDays;
                t.AgentDays = c.AgentDays;
                t.LeadDays = c.LeadDays;
                t.FixerDays = c.FixerDays;
                t.ManagerDays = c.ManagerDays;
            }
            return t;
        }

        // One group's week, a day on. True when what it did today is what to keep: a day at work, a smaller team's once the larger one's days off are used up, or the end of a week with nobody.
        private static bool AtWork(ref int away, ref int off, long today, long last, int passed)
        {
            const int Week = (1 << FirmsCatalogue.WeekDays) - 1;
            int days = Math.Min(FirmsCatalogue.WeekDays, passed);
            away = (away << days) & Week;
            off = (off << days) & Week;
            if (last <= 0)
            {
                away = off = 0;   // nothing kept to judge a day by: its week starts with its first day at work
                return today > 0;
            }
            if (today * 1000 >= last * FirmsCatalogue.WeekFull)
            {
                return true;
            }
            bool gone = today * 2 < last;   // a day off; else one with fewer people, which takes no day off from a team that has both
            if (gone ? Bits(off & away) < FirmsCatalogue.WeekOff && Bits(away | 1) <= FirmsCatalogue.WeekAway : Bits(off) < FirmsCatalogue.WeekOff)
            {
                away |= gone ? 1 : 0;
                off |= 1;
                return false;
            }
            away |= today > 0 ? 0 : 1;
            return today > 0 || away == Week;
        }

        private static int Bits(int week)
        {
            int n = 0;
            for (; week != 0; week &= week - 1)
            {
                n++;
            }
            return n;
        }

        /// <summary>The crew a firm is judged by on the day last counted: its own, with what a group's last day at work brought in the place of its day off.</summary>
        public static Crew Standing(in TeamDays t, Crew c)
        {
            if ((t.BuildOff & 1) != 0)
            {
                c.Engineering = t.Engineering;
                c.Design = t.Design;
                c.Product = t.Product;
                c.Testing = t.Testing;
                c.Faults = t.Faults;
                c.Lab = t.Lab;
            }
            if ((t.AnswerOff & 1) != 0)
            {
                c.SupportDays = t.SupportDays;
                c.AgentDays = t.AgentDays;
                c.LeadDays = t.LeadDays;
                c.FixerDays = t.FixerDays;
                c.ManagerDays = t.ManagerDays;
            }
            return c;
        }

        /// <summary>The days of the last seven that those who build were at work, all seven while nothing is known: what turns days of work into days on the calendar (PlanRules.OnCalendar).</summary>
        public static int DaysAWeek(in TeamDays t) => Math.Max(1, FirmsCatalogue.WeekDays - Bits(t.BuildAway));

        /// <summary>The roles a firm of a kind wants first, a newcomer's role when their skill fits. Returns how many; none for other kinds.</summary>
        public static int Wanted(int kind, int[] into)
        {
            int n = 0;
            switch (kind)
            {
                case (int)FirmKind.Software:
                    into[n++] = TalentCatalogue.SoftwareEngineer;
                    into[n++] = TalentCatalogue.UxDesigner;
                    into[n++] = TalentCatalogue.CustomerSuccess;
                    break;
                case (int)FirmKind.Games:
                    into[n++] = TalentCatalogue.SoftwareEngineer;
                    into[n++] = TalentCatalogue.GraphicDesignerRole;
                    into[n++] = TalentCatalogue.CustomerSuccess;
                    break;
                case (int)FirmKind.Consultancy:
                    into[n++] = 2;   // back end
                    into[n++] = TalentCatalogue.ItSupport;
                    into[n++] = TalentCatalogue.UxDesigner;
                    break;
                case (int)FirmKind.Security:
                    into[n++] = TalentCatalogue.SecurityAnalyst;
                    into[n++] = TalentCatalogue.ItSupport;
                    break;
                case (int)FirmKind.AiLab:
                    into[n++] = TalentCatalogue.MlEngineer;
                    into[n++] = TalentCatalogue.CustomerSuccess;
                    break;
                case (int)FirmKind.Support:
                    into[n++] = TalentCatalogue.SupportAgent;
                    into[n++] = TalentCatalogue.SupportEngineer;
                    into[n++] = TalentCatalogue.AccountManager;
                    break;
            }
            return n;
        }

        /// <summary>Why nobody can work now, or (<paramref name="yesterday"/>) worked yesterday: the first thing to put right; None if somebody can.</summary>
        public static Idle Why(in FirmFacts f, bool yesterday)
        {
            if (yesterday && f.Worked > 0)
            {
                return Idle.None;
            }
            if (f.Staff <= 0)
            {
                return Idle.NoStaff;
            }
            if (f.Workers <= 0)
            {
                return Idle.NoWorkers;
            }
            if (f.Closed)
            {
                return f.Net == 1 ? Idle.NetNone : f.Net == 2 ? Idle.NetInstalling : f.Net == 3 ? Idle.NetOutage : f.Dark ? Idle.NoPower : Idle.Shut;
            }
            if (f.OpenDays <= 0)
            {
                return Idle.NoHours;
            }
            if (f.ShiftHours <= 0)
            {
                return f.Stations <= 0 ? Idle.NoStations : Idle.NoShifts;
            }
            if (!yesterday)
            {
                return Idle.None;
            }
            return f.ShiftsYesterday <= 0 ? Idle.DayOff : Idle.Away;
        }

        /// <summary>The points a contract gets from what the firm's builders and designers have left. Returns what was given.</summary>
        public static int Give(WorkKind kind, int need, ref int engineering, ref int design, ref int web)
        {
            need = Math.Max(0, need);
            if (kind == WorkKind.Branding)
            {
                int d = Math.Min(need, Math.Max(0, design));
                design -= d;
                web = Math.Min(web, design);
                return d;
            }
            int e = Math.Min(need, Math.Max(0, engineering));
            engineering -= e;
            int w = 0;
            if (kind == WorkKind.Website)
            {
                w = Math.Min(need - e, Math.Max(0, Math.Min(web, design)));
                web -= w;
                design -= w;
            }
            return e + w;
        }

        /// <summary>Work points a feature costs when so many are built.</summary>
        public static int FeatureCost(int built) => FirmsCatalogue.FeatureBase + FirmsCatalogue.FeatureStep * Math.Max(0, built);

        /// <summary>
        /// What a product's next feature still waits for. A feature is done when its work is in and, for an AI model, when its
        /// generation's training has come too (<see cref="Build"/>), and the work keeps building while a model waits: a lab making
        /// 529 points a day on the default 50 units of training a day had its work 882 points past a feature's cost, which a page
        /// that wrote the cost less the work read as a negative number of points to go. This gives the pages three figures, none
        /// below zero: the work still to put in, the work past the cost, and the training still to come with its days. A withdrawn
        /// product waits for nothing (the day and the cloud skip it). COST: a few sums when a page is written, never per frame.
        /// </summary>
        public static FeatureWait Wait(Product p)
        {
            if (p.Stage >= 2)
            {
                return new FeatureWait(0, 0, 0L, 0, 0, true);
            }
            int cost = FeatureCost(p.Features), work = Math.Max(0, p.Progress);
            long need = 0, training = 0;
            int days = 0;
            if (p.K == ProductKind.Model)
            {
                need = InfraRules.TrainNeed(p.Features);
                training = Math.Max(0L, need - Math.Max(0L, p.Compute));
                int level = InfraRules.TrainLevels[TalentCatalogue.Clamp(p.Train, 0, InfraRules.TrainLevels.Length - 1)];
                days = training <= 0 ? 0 : level <= 0 ? -1 : (int)Math.Min(9999L, (training + level - 1) / level);
            }
            int worked = (int)Math.Min(1000L, (long)work * 1000 / cost);
            int trained = need > 0 ? (int)Math.Min(1000L, Math.Max(0L, p.Compute) * 1000 / need) : 1000;
            return new FeatureWait(Math.Max(0, cost - work), Math.Max(0, work - cost), training, days, Math.Min(worked, trained));
        }

        /// <summary>How a product's bugs weigh on it, thousandths of a sound one: 1000 bug-free, 300 at the worst.</summary>
        public static int Quality(Product p)
        {
            return 1000 - Math.Min(700, (int)Math.Min(int.MaxValue, (long)p.Bugs * 1000 / Allowance(p)));
        }

        /// <summary>
        /// The bugs a product can hold before its quality falls far: its features' share, and a game's by the work built into it,
        /// so a big game holds more than a small one (it had no features, and so ten to twenty-two bugs whatever its size).
        /// </summary>
        public static int Allowance(Product p)
        {
            if (p.K == ProductKind.Game)
            {
                return 10 + (int)(Built(p) * FirmsCatalogue.GameBugRoom / 1000);
            }
            return Math.Max(1, p.Features) * FirmsCatalogue.BugsPerFeature * 2 + 10;
        }

        /// <summary>The work points built into a game, no more than its size; none for other products.</summary>
        public static long Built(Product p)
        {
            return p.K == ProductKind.Game ? Math.Max(0, Math.Min(p.Progress, FirmsCatalogue.GameScope[TalentCatalogue.Clamp(p.Scope, 0, 2)])) : 0;
        }

        /// <summary>
        /// What a product counts for against its rival's, in thousandths of a feature: a service's built features, and a game's
        /// built share of its size in features (<see cref="FirmsCatalogue.GameFeatures"/>), so a game that is more complete, or
        /// bigger, appeals more. One rule for every product of every firm.
        /// </summary>
        public static long FeatureMille(Product p)
        {
            if (p.K != ProductKind.Game)
            {
                return 1000L * p.Features;
            }
            int scope = TalentCatalogue.Clamp(p.Scope, 0, 2);
            return Built(p) * FirmsCatalogue.GameFeatures[scope] * 1000 / FirmsCatalogue.GameScope[scope];
        }

        /// <summary>
        /// Thousandths of a day's work a kind of firm gets from its office's connection (NetSpeedRules at the kind's lean). A
        /// firm with no working connection reads 1000: the utilities close it by the hour (the one rule for a place without a
        /// connection), so its people's hours already say so, and a day read at the wrong moment never wipes out work done.
        /// </summary>
        public static int Connection(int kind, int mbps)
        {
            return mbps == 0 ? 1000 : NetSpeedRules.Factor(mbps, FirmsCatalogue.NetLean[TalentCatalogue.Clamp(kind, 0, FirmsCatalogue.NetLean.Length - 1)]);
        }

        /// <summary>
        /// The least speed of a plan that would bring a kind of firm to more work than a speed does, for its page; with no connection, the least sold that gives it its usual work. 0 where no plan
        /// would: the fastest line, or a firm whose work goes by no speed.
        /// </summary>
        public static int LiftFrom(int kind, int mbps)
        {
            for (int t = mbps == 0 ? 0 : NetSpeedRules.Tier(mbps) + 1; mbps >= 0 && t < NetSpeedRules.Floors.Length; t++)
            {
                int work = Connection(kind, NetSpeedRules.Floors[t]);
                if (mbps == 0 ? work >= 1000 : work > Connection(kind, mbps))
                {
                    return Math.Max(NetSpeedRules.Slowest, NetSpeedRules.Floors[t]);
                }
            }
            return 0;
        }

        /// <summary>The day's work points at a connection's share: the same points the office's spare hours share, not selling or support.</summary>
        public static void Connected(ref Crew c, int net)
        {
            if (net == 1000)
            {
                return;
            }
            net = Math.Max(0, net);
            c.Engineering = (int)((long)c.Engineering * net / 1000);
            c.Design = (int)((long)c.Design * net / 1000);
            c.Web = (int)((long)c.Web * net / 1000);
            c.Testing = (int)((long)c.Testing * net / 1000);
            c.Lab = c.Lab * net / 1000;
        }

        /// <summary>What product people add to a feature's points, thousandths: up to 400 with one for every few engineers.</summary>
        public static int ProductBoost(in Crew c) => Math.Min(FirmsCatalogue.ProductBoostMost, c.Product * FirmsCatalogue.ProductBoostGain / Math.Max(1, c.Engineering + c.Product));

        /// <summary>
        /// A day of building: the points, split by the firm's focus, go to features, bug fixes and debt. Returns the features
        /// finished. Under Living population the sector gives its own feature limit (none to speak of), product boost (its
        /// curve) and a sprint's focus; left out, the firms' own.
        /// </summary>
        public static int Build(Firm firm, Product p, in Crew c, int points, int testing, int most = FirmsCatalogue.FeaturesMost, int boost = NoBoost, int focus = -1)
        {
            points = SegmentRules.Pay(p, points);   // a model's re-launch is paid first: the work it owes comes out of the day's points before any feature
            int[] split = FirmsCatalogue.FocusSplit[TalentCatalogue.Clamp(focus >= 0 ? focus : firm.Focus, 0, (int)Focus.Count - 1)];
            long feature = (long)points * split[0] / 1000 * (1000 + (boost != NoBoost ? boost : ProductBoost(c))) / 1000 * 1000 / (1000 + firm.Debt);
            int fix = points * split[1] / 1000 / FirmsCatalogue.PointsPerFix + testing;   // a tester's point fixes a bug
            int debt = points * split[2] / 1000 * FirmsCatalogue.DebtPerPoint;
            int finished = 0;
            p.Bugs = (int)Math.Min(int.MaxValue, p.Bugs + feature * Math.Max(30, c.Faults) / 1000);
            p.Progress = (int)Math.Min(int.MaxValue, p.Progress + feature);
            if (p.K != ProductKind.Game)
            {
                while (p.Features < most && p.Progress >= FeatureCost(p.Features)
                       && (p.K != ProductKind.Model || p.Compute >= InfraRules.TrainNeed(p.Features)))
                {
                    if (p.K == ProductKind.Model)
                    {
                        p.Compute -= InfraRules.TrainNeed(p.Features);   // a model's feature is a generation's training too
                    }
                    p.Progress -= FeatureCost(p.Features);
                    p.Features++;
                    finished++;
                    firm.Debt = Math.Min(1000, firm.Debt + FirmsCatalogue.DebtPerFeature * (1000 - c.SeniorShare) / 1000);
                }
                if (p.Features >= most)
                {
                    p.Progress = 0;
                }
            }
            p.Bugs = Math.Max(0, p.Bugs - fix);
            firm.Debt = Math.Max(0, firm.Debt - debt);
            return finished;
        }

        /// <summary>
        /// The boost a day of building is given when the caller names none: the product people's own (<see cref="ProductBoost"/>). A boost named may be below
        /// nothing, as what a lab has learned can slow a product a little.
        /// </summary>
        public const int NoBoost = int.MinValue;

        /// <summary>True when a game's whole build is done and it can be launched.</summary>
        public static bool GameReady(Product p) =>
            p.K == ProductKind.Game && p.Stage == 0 && p.Progress >= FirmsCatalogue.GameScope[TalentCatalogue.Clamp(p.Scope, 0, 2)];

        public static bool CanLaunch(Product p) => p.Stage == 0 && (p.K == ProductKind.Game ? GameReady(p) : p.Features >= FirmsCatalogue.LaunchFeatures);

        /// <summary>How a product appeals against its rival's, thousandths: features (a game's by how much of it is built, and its size), quality, price tier, reputation and design.</summary>
        public static int Appeal(Product p, Firm firm, in Crew c)
        {
            long a = 1000L * (FeatureMille(p) + 1000) / (1000L * p.RivalFeatures + 1000);
            a = Math.Max(200, Math.Min(2000, a));
            a = a * Quality(p) / 1000;
            a = a * FirmsCatalogue.PriceAppeal[TalentCatalogue.Clamp(p.Tier, 0, 2)] / FirmsCatalogue.PriceAppeal[TalentCatalogue.Clamp(p.RivalTier, 0, 2)];
            a = a * (500 + firm.Reputation) / 1000;
            a = a * (1000 + Math.Min(FirmsCatalogue.DesignAppealMost, c.Design * 1000 / Math.Max(1, c.Engineering + 1))) / 1000;
            return (int)Math.Max(50, Math.Min(3000, a));
        }

        /// <summary>A subscription's price a month for one customer at the tier chosen, cents.</summary>
        public static long MonthPrice(Product p)
        {
            return (long)FirmsCatalogue.Price[TalentCatalogue.Clamp(p.Segment, 0, 2)] * FirmsCatalogue.PriceTiers[TalentCatalogue.Clamp(p.Tier, 0, 2)] / 1000;
        }

        /// <summary>
        /// The price the tier selector shows for a product at a tier, cents: a licence's price for one sale to a company (its upkeep a month is a share of the standard price,
        /// <see cref="MonthlyRevenue"/>), any other product's price a month for one customer. At the income option, as the takings are, so customers times the price is the month.
        /// </summary>
        public static long TierPrice(Product p, int tier)
        {
            long basis = p.K == ProductKind.Licence ? FirmsCatalogue.LicenceDeal : FirmsCatalogue.Price[TalentCatalogue.Clamp(p.Segment, 0, 2)];
            return TechProfitRules.Of(p.K, basis * FirmsCatalogue.PriceTiers[TalentCatalogue.Clamp(tier, 0, 2)] / 1000);
        }

        /// <summary>
        /// What one customer of a segment pays a month for a kind of product at the standard tier, cents, at the income option: the figure a page and the Guide name before a
        /// product is made, so that it is the figure the firm is then paid.
        /// </summary>
        public static long SegmentPrice(ProductKind kind, int segment) => TechProfitRules.Of(kind, FirmsCatalogue.Price[TalentCatalogue.Clamp(segment, 0, 2)]);

        /// <summary>A product's recurring revenue a month, cents: subscriptions, an app's advertising, a licence's upkeep.</summary>
        public static long MonthlyRevenue(Product p) => TechProfitRules.Of(p.K, RuleRevenue(p));

        // The rules' own figure, before the profit options (Tech/Firms/TechProfitRules).
        private static long RuleRevenue(Product p)
        {
            switch (p.K)
            {
                case ProductKind.Licence:
                    return ResearchEffect.Scale(p.Users * FirmsCatalogue.LicenceDeal * FirmsCatalogue.LicenceMaintenance / 1000 / 12, p.Edge.Revenue);
                case ProductKind.App:
                    return ResearchEffect.Scale(p.Users * MonthPrice(p) * (1000 - FirmsCatalogue.AppStoreCut) / 1000
                           + ResearchEffect.Scale((p.Users + p.Free) * FirmsCatalogue.Price[0] * FirmsCatalogue.AppAds / 1000 / 20, p.Edge.Ads), p.Edge.Revenue);
                case ProductKind.Game:
                    return 0;
                default:
                    return ResearchEffect.Scale(p.Users * MonthPrice(p), p.Edge.Revenue);
            }
        }

        /// <summary>The support people a product needs: its tickets a day over what one person answers.</summary>
        public static int SupportNeeded(Product p)
        {
            long tickets = ResearchEffect.Scale((p.Users + p.Free / 20) * FirmsCatalogue.Tickets[TalentCatalogue.Clamp(p.Segment, 0, 2)] / 1000, p.Edge.Tickets);
            return (int)Math.Min(1000, (tickets + FirmsCatalogue.TicketsPerPerson - 1) / FirmsCatalogue.TicketsPerPerson);
        }

        /// <summary>A product's tickets a day, in thousandths of a ticket (the support companies share these out: Tech/Support).</summary>
        public static long TicketsMilli(Product p)
        {
            long tickets = (p.Users + p.Free / 20) * FirmsCatalogue.Tickets[TalentCatalogue.Clamp(p.Segment, 0, 2)];
            return ResearchEffect.Scale(tickets, p.Edge.Tickets);
        }

        /// <summary>
        /// A day on sale: customers won and lost, the takings and costs, and the risks (an outage, a breach, the rival shipping). <paramref name="supportDays"/>: the firm's support people by
        /// their time, thousandths of full days.
        /// </summary>
        public static ProductDay Sell(FirmsFile f, Firm firm, Product p, in Crew c, int supportDays, int day, int cycle, int hostingRate, in Handled handled = default)
        {
            var r = new ProductDay();
            int seg = TalentCatalogue.Clamp(p.Segment, 0, 2);
            int appeal = Appeal(p, firm, c);
            int reach = FirmsCatalogue.MarketingReach[TalentCatalogue.Clamp(p.Marketing, 0, FirmsCatalogue.MarketingReach.Length - 1)];
            int spend = CycleSpend[TalentCatalogue.Clamp(cycle, 0, 3)];
            r.Marketing = FirmsCatalogue.MarketingDay[TalentCatalogue.Clamp(p.Marketing, 0, FirmsCatalogue.MarketingDay.Length - 1)];
            if (p.K == ProductKind.Game)
            {
                int age = Math.Max(0, day - p.Launched);
                double decay = Math.Pow(0.5, age / (double)FirmsCatalogue.GameHalfLife);
                double units = FirmsCatalogue.GamePlayers * FirmsCatalogue.GameLaunchShare / 1e9 * appeal * (1000 + p.Hype) / 1000.0 * reach / 1000.0 * spend / 1000.0
                               * decay;
                long whole = (long)units;
                p.Carry += (long)((units - whole) * 1e6);
                whole += p.Carry / 1000000;
                p.Carry %= 1000000;
                r.Won = whole;
                p.Users += whole;
                r.Takings = TechProfitRules.Of(p.K, whole * FirmsCatalogue.GamePrice[TalentCatalogue.Clamp(p.Scope, 0, 2)] * (1000 - FirmsCatalogue.AppStoreCut) / 1000);
                p.Revenue += r.Takings;
                return r;
            }
            long open = Math.Max(0, FirmsCatalogue.Market[seg] - p.Users - p.Free);
            int selling = seg == (int)Segment.Consumer ? 1000 : 1000 + Math.Min(FirmsCatalogue.SellingBoostMost, c.Selling * FirmsCatalogue.SellingBoostPerPoint);
            if (p.K == ProductKind.Licence)
            {
                // The deals the day has earned, carried in millionths (Carry) until a whole one closes: a launched licence sells on
                // a known pace, never by a daily draw that at a launch's appeal left it unsold for months.
                p.Carry += open > 0 ? LicenceRate(appeal, spend, c.Selling) : 0;
                long deals = Math.Min(open, p.Carry / 1000000);
                p.Carry -= deals * 1000000;
                r.Won = deals;
                r.Takings += TechProfitRules.Of(p.K, deals * FirmsCatalogue.LicenceDeal * FirmsCatalogue.PriceTiers[TalentCatalogue.Clamp(p.Tier, 0, 2)] / 1000);
            }
            else
            {
                double won = open * (double)FirmsCatalogue.Acquire[seg] / 1e6 * appeal / 1000.0 * reach / 1000.0 * selling / 1000.0 * spend / 1000.0;
                long whole = (long)won;
                p.Carry += (long)((won - whole) * 1e6);
                whole += p.Carry / 1000000;
                p.Carry %= 1000000;
                if (seg == (int)Segment.Consumer)
                {
                    // The paying share of the day's sign-ups, its part of one customer drawn for (a day of 19 sign-ups is 0.95 of a
                    // payer): cut off, a product winning fewer than twenty a day never had a paying customer at all.
                    long paying = whole * FirmsCatalogue.ConsumerPaying / 1000;
                    int part = (int)(whole * FirmsCatalogue.ConsumerPaying % 1000);
                    if (part > 0 && TechRandom.Mille(f.Seed, p.Id, day, 19) < part)
                    {
                        paying++;
                    }
                    r.Won = paying;
                    p.Free += whole - paying;
                }
                else
                {
                    r.Won = whole;
                }
            }
            long churn = FirmsCatalogue.Churn[seg];
            if (p.K == ProductKind.Licence)
            {
                churn /= 3;
            }
            churn = churn * (2000 - Quality(p)) / 1000;
            int needed = SupportNeeded(p);
            if (handled.Active)
            {
                churn = SupportRules.Churn(churn, handled);   // the support companies' rules: its tickets answered, how pleased its customers are, the charge, support only
            }
            else if (needed * 1000L > supportDays)
            {
                churn = churn * (1000 + Math.Min((long)FirmsCatalogue.SupportChurnMost, (needed * 1000L - supportDays) / Math.Max(1, needed))) / 1000;
            }
            churn = churn * (p.Tier == 0 ? 900 : p.Tier == 2 ? 1150 : 1000) / 1000;
            if (p.RivalFeatures > p.Features)
            {
                churn = churn * (1000 + Math.Min(1000, (p.RivalFeatures - p.Features) * 100)) / 1000;
            }
            double lost = p.Users * churn / 1000.0 / FirmsCatalogue.MonthDays;
            long lostWhole = (long)lost;
            if (TechRandom.Mille(f.Seed, p.Id, day, 7) < (int)((lost - lostWhole) * 1000))
            {
                lostWhole++;
            }
            r.Lost = r.LostChurn = Math.Min(p.Users, lostWhole);
            p.Free -= Math.Min(p.Free, p.Free * churn * 2 / 1000 / FirmsCatalogue.MonthDays);
            p.Users = Math.Max(0, p.Users + r.Won - r.Lost);
            r.Takings += MonthlyRevenue(p) / FirmsCatalogue.MonthDays;
            r.Hosting = (p.Users + p.Free / 10) * FirmsCatalogue.HostingCost[seg] * hostingRate / 1000 / FirmsCatalogue.MonthDays;
            long exposure = p.Users + p.Free;
            if (exposure > 0)
            {
                long outage = (long)FirmsCatalogue.OutageChance * 1000 * (1000 + firm.Debt) / 1000 * (1000 - c.Reliability) / 1000;
                if (TechRandom.Hash(f.Seed, p.Id, day, 11) % 1000000u < outage)
                {
                    r.Outage = true;
                    long gone = Math.Min(p.Users, p.Users * FirmsCatalogue.OutageChurn / 1000);
                    p.Users -= gone;
                    r.Lost += gone;
                    r.LostIncident += gone;
                    if (seg == (int)Segment.Enterprise)
                    {
                        r.Takings = Math.Max(0, r.Takings - MonthlyRevenue(p) * FirmsCatalogue.SlaCredit / 1000);
                    }
                    firm.Outages++;
                    firm.Reputation = Math.Max(0, firm.Reputation - 30);
                }
                long breach = (long)FirmsCatalogue.BreachChance * 1000 * (1000 - c.Security) / 1000 * Digits(exposure) / 3;
                if (TechRandom.Hash(f.Seed, p.Id, day, 13) % 1000000u < breach)
                {
                    r.Breach = true;
                    r.Affected = exposure;
                    r.Fine = Fine(exposure, firm.Revenue30 * 12, day < firm.RegisteredUntil);
                    long gone = Math.Min(p.Users, p.Users * 50 / 1000);
                    p.Users -= gone;
                    r.Lost += gone;
                    r.LostIncident += gone;
                    firm.Breaches++;
                    firm.Reputation = Math.Max(0, firm.Reputation - 100);
                }
            }
            if (TechRandom.Mille(f.Seed, p.Id, day, 17) < FirmsCatalogue.RivalLaunchChance && p.RivalFeatures < FirmsCatalogue.FeaturesMost)
            {
                p.RivalFeatures++;
                r.RivalShipped = true;
            }
            p.Revenue += r.Takings;
            return r;
        }

        /// <summary>
        /// Millionths of a licence deal a day: so much a seller at the product's appeal and the economy's spend, the firm's
        /// sellers counted by their points (one in good heart a day is one seller), and a firm with nobody selling still
        /// worth its enquiries (<see cref="FirmsCatalogue.LicenceInbound"/>).
        /// </summary>
        public static long LicenceRate(int appeal, int spend, int selling)
        {
            return (long)FirmsCatalogue.LicenceLeadsPerSeller * 1000 * Math.Max(0, appeal) / 1000 * Math.Max(0, spend) / 1000 * LicenceSellers(selling) / 1000;
        }

        /// <summary>The sellers a licence has, thousandths: the enquiries that come by themselves and the firm's selling points over a seller's day, eight at the most.</summary>
        public static int LicenceSellers(int selling)
        {
            long sellers = FirmsCatalogue.LicenceInbound + (long)Math.Max(0, selling) * 1000 / FirmsCatalogue.PointsPerDay;
            return (int)Math.Min(FirmsCatalogue.LicenceSellersMost, sellers);
        }

        /// <summary>Days a licence takes to close a deal at this pace, at least one; 0 when it closes none.</summary>
        public static int LicenceDealDays(long rate)
        {
            return rate <= 0 ? 0 : (int)Math.Min(9999L, Math.Max(1L, (1000000L + rate - 1) / rate));
        }

        private static int Digits(long n)
        {
            int d = 1;
            while (n >= 10 && d < 9)
            {
                n /= 10;
                d++;
            }
            return d;
        }

        /// <summary>A data protection fine, cents: so much a customer, between the floor and a share of a year's revenue; more off the register.</summary>
        public static long Fine(long affected, long yearRevenue, bool registered)
        {
            long fine = affected * FirmsCatalogue.FinePerCustomer;
            long most = Math.Max(FirmsCatalogue.FineLeast, yearRevenue * FirmsCatalogue.FineShareOfYear / 1000);
            fine = Math.Max(FirmsCatalogue.FineLeast, Math.Min(most, fine));
            return registered ? fine : fine * FirmsCatalogue.UnregisteredFine / 1000;
        }

        public static void Launch(Product p, int day)
        {
            p.Stage = 1;
            p.Launched = day;
            p.LastRelease = day;
        }

        /// <summary>A game's hype before launch: each day of marketing adds more the more is spent.</summary>
        public static void Hype(Product p)
        {
            if (p.K == ProductKind.Game && p.Stage == 0)
            {
                p.Hype = Math.Min(2000, p.Hype + FirmsCatalogue.HypePerMarketingDay * TalentCatalogue.Clamp(p.Marketing, 0, 4) * 10);
            }
        }

        /// <summary>A firm's reputation drifts towards what its products and work earn it: a twentieth of the way a day.</summary>
        public static void Reputation(Firm firm, int quality)
        {
            int target = 300 + quality / 2;
            firm.Reputation = TalentCatalogue.Clamp(firm.Reputation + (target - firm.Reputation) / 20, 0, 1000);
        }

        /// <summary>True when another product of the file (not <paramref name="except"/>) bears the name, compared as <see cref="TitleRules.Key"/> compares.</summary>
        public static bool Named(FirmsFile f, string name, int except)
        {
            string key = TitleRules.Key(name);
            for (int i = 0; f != null && i < f.Products.Count; i++)
            {
                if (f.Products[i].Id != except && TitleRules.Key(f.Products[i].Name) == key)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// A name for every product that lacks one or shares one (an older save's names were rolled with nothing to keep two apart):
        /// in the list's order the first bearer keeps its name and each later one, like each nameless product, is given a made-up
        /// name of its style that no product has and <paramref name="elsewhere"/> lacks. From the save's seed and the product's
        /// id, so it is given once and is the same whenever it is asked. Returns how many were named.
        /// </summary>
        public static int NameAll(FirmsFile f, Func<Product, int> styleOf, Func<string, bool> elsewhere)
        {
            if (f == null)
            {
                return 0;
            }
            var all = new HashSet<string>(StringComparer.Ordinal);
            var kept = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < f.Products.Count; i++)
            {
                string key = TitleRules.Key(TitleRules.Clean(f.Products[i].Name));
                if (key.Length > 0)
                {
                    all.Add(key);
                }
            }
            int named = 0;
            for (int i = 0; i < f.Products.Count; i++)
            {
                Product p = f.Products[i];
                string name = TitleRules.Clean(p.Name);
                if (name.Length == 0 || !kept.Add(TitleRules.Key(name)))
                {
                    name = TitleRules.Suggest(f.Seed, p.Id, styleOf != null ? styleOf(p) : StyleOf(f, p), 0,
                        n => all.Contains(TitleRules.Key(n)) || (elsewhere != null && elsewhere(n)));
                    all.Add(TitleRules.Key(name));
                    kept.Add(TitleRules.Key(name));
                    named++;
                }
                p.Name = name;
            }
            return named;
        }

        /// <summary>The style a product's made-up name has by the firms' own record: a game's genre is the one an older save's game is given.</summary>
        public static int StyleOf(FirmsFile f, Product p)
        {
            int genre = p.K == ProductKind.Game ? StudioRules.GenreOfName(p.Name, p.Id, f != null ? f.Seed : 1) : 0;
            return TitleRules.StyleOf(p.K, p.Segment, genre);
        }

        /// <summary>Products being built or on sale: at one firm, or across all of them with no place.</summary>
        public static int LiveCount(FirmsFile f, string place)
        {
            int n = 0;
            for (int i = 0; f != null && i < f.Products.Count; i++)
            {
                n += f.Products[i].Stage < 2 && (place == null || f.Products[i].Place == place) ? 1 : 0;
            }
            return n;
        }

        public const int RoomYes = 0, RoomFirmFull = 1;

        /// <summary>The most products one firm may have being built or on sale: the sector's limit with the rebuilt Tech firms, the older one without.</summary>
        public static int PerFirm(bool living) => living ? SectorCatalogue.ProductsPerFirm : FirmsCatalogue.ProductsPerFirm;

        /// <summary>
        /// Whether a firm can start another product: RoomYes, or RoomFirmFull when this firm has as many being built or
        /// on sale as it may; under Living population (<paramref name="living"/>) the sector's higher limit. There is no limit across the firms.
        /// </summary>
        public static int Room(FirmsFile f, string place, bool living = false)
        {
            if (LiveCount(f, place) >= PerFirm(living))
            {
                return RoomFirmFull;
            }
            return RoomYes;
        }

        /// <summary>
        /// Drops the oldest withdrawn products (first in the list) beyond <see cref="FirmsCatalogue.WithdrawnKept"/>, never <paramref name="keep"/>,
        /// the one just withdrawn. Returns how many went.
        /// </summary>
        public static int TrimWithdrawn(FirmsFile f, Product keep = null)
        {
            int withdrawn = 0;
            for (int i = 0; i < f.Products.Count; i++)
            {
                withdrawn += f.Products[i].Stage >= 2 ? 1 : 0;
            }
            int gone = 0;
            for (int i = 0; i < f.Products.Count && withdrawn > FirmsCatalogue.WithdrawnKept; )
            {
                if (f.Products[i].Stage >= 2 && !ReferenceEquals(f.Products[i], keep))
                {
                    f.Products.RemoveAt(i);
                    withdrawn--;
                    gone++;
                }
                else
                {
                    i++;
                }
            }
            return gone;
        }

        /// <summary>A new product, being built; its rival is the market's for its kind and segment as it stands.</summary>
        public static Product NewProduct(FirmsFile f, string place, ProductKind kind, Segment segment, int scope, string name)
        {
            var p = new Product
            {
                Id = f.Next(), Place = place, Kind = (int)kind,
                Segment = kind == ProductKind.App || kind == ProductKind.Game ? (int)Segment.Consumer : kind == ProductKind.Licence ? (int)Segment.Enterprise : (int)segment,
                Scope = TalentCatalogue.Clamp(scope, 0, 2), Name = TitleRules.Clean(name)
            };
            if (p.Name.Length == 0)
            {
                p.Name = TitleRules.Suggest(f.Seed, p.Id, StyleOf(f, p), 0, n => Named(f, n, p.Id));   // left empty: a made-up name of its kind that no product of the file has
            }
            p.RivalFeatures = FirmsCatalogue.RivalFeaturesAtStart[p.Segment];
            p.RivalTier = 1;
            p.Train = kind == ProductKind.Model ? 2 : 0;
            return p;
        }

        /// <summary>A firm's recurring revenue a year, cents: its products' monthly revenue times twelve.</summary>
        public static long Arr(FirmsFile f, string place)
        {
            long arr = 0;
            for (int i = f.FirstAt(place); i >= 0; i = f.NextAt(i))
            {
                Product p = f.Products[i];
                arr += p.Place == place && p.Live ? MonthlyRevenue(p) * 12 : 0;
            }
            return arr;
        }

        /// <summary>What a firm is worth, cents: a year's recurring revenue by a multiple for growth and debt, plus three months' other takings.</summary>
        public static long Value(Firm firm, long arr, int growthBp)
        {
            return Value(firm, arr, growthBp, Steady(firm));
        }

        /// <summary>
        /// A firm's growth a month, basis points, as a sale or a round may count it: the last month against the one before, and no more than the one before
        /// against the one before that. A launch, a run of one-off licence deals or one big contract lifts the last month alone, so it moves the second reading
        /// not at all and a spike buys no growth; steady growth shows in both. A firm without three months behind it has no growth to count, only a fall.
        /// </summary>
        public static int Growth(Firm firm)
        {
            if (firm == null || !TechStatusRules.Change(firm.Revenue30, firm.Prev30, firm.PrevDays, out int last))
            {
                return 0;
            }
            int bp = TalentCatalogue.Clamp(last * 100, -5000, 20000);
            if (firm.Prev60Days >= TechStatusRules.ThirdFromDays && firm.Prev60 > 0)
            {
                long before = (firm.Prev30 - firm.Prev60) * 10000 / firm.Prev60;
                return Math.Min(bp, (int)Math.Max(-5000L, Math.Min(20000L, before)));
            }
            return Math.Min(bp, 0);
        }

        /// <summary>
        /// A firm's worth as above on a month's takings given: the way to the market prices on <see cref="Steady"/>, so one launch or one big contract does not
        /// stand for the firm.
        /// </summary>
        public static long Value(Firm firm, long arr, int growthBp, long monthCents)
        {
            int multiple = TalentCatalogue.Clamp(4000 + growthBp * 2 - firm.Debt * 2, 2000, 12000);
            long other = Math.Max(0, monthCents - arr / 12) * 3;
            return arr * multiple / 1000 + other;
        }

        /// <summary>
        /// A firm's month of takings that a listing may rely on, cents: the lesser of its last month and the month before it, both without what the player's own
        /// other businesses paid it. A launch's payout or a bid's upfront lifts one month and not the other, so it never stands for the firm; a firm with
        /// less than two months of takings behind it has none (the month before is still gathering).
        /// </summary>
        public static long Steady(Firm firm)
        {
            if (firm == null || firm.PrevDays < TechStatusRules.ChangeFromDays)
            {
                return 0L;
            }
            return Math.Min(Math.Max(0L, firm.Revenue30 - firm.Self30), Math.Max(0L, firm.Prev30 - firm.SelfPrev30));
        }

        /// <summary>A quarter's research and development relief: the extra deduction given on its qualifying costs, cents.</summary>
        public static long Relief(long qualifying) => Math.Max(0, qualifying) * FirmsCatalogue.ReliefShare / 1000;

        /// <summary>A day's takings rolled into the firm's last thirty days; <paramref name="self"/> is the part of them its owner's other businesses paid.</summary>
        public static void Roll(Firm firm, int day, long takings, long self = 0)
        {
            int slot = ((day % FirmsCatalogue.MonthDays) + FirmsCatalogue.MonthDays) % FirmsCatalogue.MonthDays;
            int days = firm.PrevDays;
            long shed = firm.PrevDays >= TechStatusRules.ChangeFromDays ? firm.Prev30 / TechStatusRules.MonthDays : 0L;   // what the month before loses today, as Age takes it
            TechStatusRules.Age(ref firm.SelfPrev30, ref days, firm.SelfDays[slot]);   // aged by the same days as the takings' month before
            TechStatusRules.Age(ref firm.Prev30, ref firm.PrevDays, firm.Days[slot]);
            if (days >= TechStatusRules.ChangeFromDays)
            {
                TechStatusRules.Age(ref firm.Prev60, ref firm.Prev60Days, shed, TechStatusRules.ThirdFromDays);   // the third month gathers what the second sheds, once it sheds
            }
            firm.Revenue30 += takings - firm.Days[slot];
            firm.Days[slot] = takings;
            firm.Self30 += Math.Min(takings, Math.Max(0L, self)) - firm.SelfDays[slot];
            firm.SelfDays[slot] = Math.Min(takings, Math.Max(0L, self));
        }

        /// <summary>
        /// A firm whose business is no longer the player's closes: its products go, the work it had under way fails on the day,
        /// and its record goes. Returns the products taken out.
        /// </summary>
        public static int Close(FirmsFile f, Firm firm, int day)
        {
            if (f == null || firm == null)
            {
                return 0;
            }
            int gone = 0;
            for (int i = f.Products.Count - 1; i >= 0; i--)
            {
                if (f.Products[i].Place == firm.Place)
                {
                    f.Products.RemoveAt(i);
                    gone++;
                }
            }
            for (int c = 0; c < f.Contracts.Count; c++)
            {
                Contract w = f.Contracts[c];
                if (w.Place == firm.Place && w.Stage <= (int)WorkStage.Active)
                {
                    w.Stage = (int)WorkStage.Failed;
                    w.End = day;
                }
            }
            f.Firms.Remove(firm);
            return gone;
        }
    }
}

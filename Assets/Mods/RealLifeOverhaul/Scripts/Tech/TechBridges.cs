using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the tech sector asks of the rest of the mod, filled in by Wiring/TechLinks. Each is optional with a default;
    /// the readers here also take a fault in the other feature as the default.
    /// </summary>
    public static class TechBridges
    {
        /// <summary>A firm's week as its weekly team meeting set it: extra output and burnout a day worked, thousandths; false with none.</summary>
        public delegate bool TeamAsk(string place, int day, out int output, out int burnout);

        /// <summary>The week a firm's team meeting set (the desk sessions, Wiring/Wiring.SessionLinks). Default: none.</summary>
        public static TeamAsk TeamWeek;

        /// <summary><see cref="TeamWeek"/> asked: nothing with no answer, or if the sessions fault.</summary>
        public static void TeamWeekAt(string place, int day, out int output, out int burnout)
        {
            output = burnout = 0;
            try
            {
                if (TeamWeek == null || !TeamWeek(place, day, out output, out burnout))
                {
                    output = burnout = 0;
                }
            }
            catch (Exception)
            {
                output = burnout = 0;
            }
        }

        /// <summary>The player's standing as an employer, -10 to 10 (Standing's workers). Default: 0.</summary>
        public static Func<int> Esteem;

        /// <summary>Thousandths of the anchor day's professions' jobseekers among the city's people (the living population); 0 for none, as before. Default: none.</summary>
        public static Func<int> Seekers;

        /// <summary>A rival's name for an approach to one of the player's people at a business. Default: one of the city's tech companies.</summary>
        public static Func<BuildingRegistration, string> Rival;

        /// <summary>The player's standing as an employer moves by signed points (a lay-off, a rise refused, a promotion). Default: nobody.</summary>
        public static Action<int> Standing;

        /// <summary>True while the company feature has an offer or a departure in hand for an employee (the game's id). Default: never.</summary>
        public static Func<string, bool> Held;

        /// <summary>The economy's books made again for a day once the tech sector has booked its takings. Default: nothing.</summary>
        public static Action<int> Books;

        /// <summary>News of a listed company moves its share price: the stock market's id and the move in basis points. Default: nothing.</summary>
        public static Action<int, int> Stock;

        /// <summary>The player's own listed company's id on the stock market while it trades, 0 while not listed (the studio's releases move it). Default: none.</summary>
        public static Func<int> OwnStock;

        public static int OwnStockNow() => Ask(OwnStock, 0, int.MaxValue, 0);

        /// <summary>True while desk sessions run (the sessions' option and the master one): the studio's pitch is then held at the desk. Default: not running.</summary>
        public static Func<bool> Desks;

        public static bool DesksNow()
        {
            try
            {
                return Desks != null && Desks();
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// The owner's desk the desk sessions hold in the business the player stands in (Wiring/Wiring.SessionLinks): a click on it
        /// opens the sessions' panel, which offers the work at it too, so the own desk's work is offered there through that panel
        /// and not by a click of its own. Default: none.
        /// </summary>
        public static Func<EmployeeStationController> SessionDesk;

        /// <summary><see cref="SessionDesk"/> asked: none with no answer, or if the sessions fault.</summary>
        public static EmployeeStationController SessionDeskNow()
        {
            try
            {
                return SessionDesk != null ? SessionDesk() : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The game studio's desk sessions put in (true) or taken out of the sessions' registry as the studio starts and stops. Default: nothing.</summary>
        public static Action<bool> StudioSessions;

        /// <summary><see cref="StudioSessions"/> told; a fault in the sessions changes nothing here.</summary>
        public static void StudioSessionsNow(bool on)
        {
            try
            {
                StudioSessions?.Invoke(on);
            }
            catch (Exception)
            {
                // the sessions' fault: the studio runs on, its sessions as they were
            }
        }

        /// <summary>
        /// What the holding company's pool lets a firm's account lean on (Wiring/HoldingLinks), in cents at today's prices (the firm's own money is turned to the start's prices by it),
        /// by the firm's place; 0 for a firm the pool does not cover.
        /// Default: none.
        /// </summary>
        public static Func<string, long> GroupCover;

        /// <summary><see cref="GroupCover"/> asked: nothing with no answer, or if the group faults.</summary>
        public static long GroupCoverAt(string place)
        {
            try
            {
                return GroupCover != null && !string.IsNullOrEmpty(place) ? Math.Max(0L, GroupCover(place)) : 0L;
            }
            catch (Exception)
            {
                return 0L;
            }
        }

        /// <summary>
        /// What the holding company's group takes off a linked firm's hosting at a place (Wiring/HoldingLinks), thousandths of the list price; 0 for a firm with no link. Default: none.
        /// </summary>
        public static Func<string, int> GroupHosting;

        /// <summary>What a firm's hosting fell by through the group's link, in cents at today's prices, counted for the group's Synergies tab. Default: nothing.</summary>
        public static Action<string, long> GroupSaved;

        /// <summary><see cref="GroupHosting"/> asked: nothing with no answer, or if the group faults.</summary>
        public static int GroupHostingAt(string place)
        {
            try
            {
                return GroupHosting != null && !string.IsNullOrEmpty(place) ? Math.Max(0, GroupHosting(place)) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary><see cref="GroupSaved"/> told; a fault in the group changes nothing here.</summary>
        public static void GroupSavedAt(string place, long cents)
        {
            try
            {
                GroupSaved?.Invoke(place, cents);
            }
            catch (Exception)
            {
                // the group's count only
            }
        }

        /// <summary>
        /// True while the boards of the firm at a place have agreed a merger that its shareholders still vote on (the group's talks, Wiring/Wiring.HoldingBoardLinks): nobody new joins its owners
        /// until the vote, since an investor who came in now would be merged without being asked. Default: never.
        /// </summary>
        public static Func<string, bool> MergerAgreed;

        /// <summary><see cref="MergerAgreed"/> asked: no with no answer, or if the group faults.</summary>
        public static bool MergerAgreedAt(string place)
        {
            try
            {
                return MergerAgreed != null && !string.IsNullOrEmpty(place) && MergerAgreed(place);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>A desk session's record at a business: the day last held (-1 never) and whether a manager takes it; false while sessions are off.</summary>
        public delegate bool DeskAsk(string place, string session, out int held, out bool delegated);

        /// <summary>The sessions' records (Wiring/Wiring.SectorLinks). Default: none, so no session is shown as due.</summary>
        public static DeskAsk DeskRecord;

        /// <summary><see cref="DeskRecord"/> asked: false with no answer, or if the sessions fault.</summary>
        public static bool DeskRecordAt(string place, string session, out int held, out bool delegated)
        {
            held = -1;
            delegated = false;
            try
            {
                return DeskRecord != null && DeskRecord(place, session, out held, out delegated);
            }
            catch (Exception)
            {
                held = -1;
                delegated = false;
                return false;
            }
        }

        /// <summary>
        /// The other tech firms' desk sessions put in or taken out as the sector starts and stops: the firms' kinds,
        /// and the data centres' while the player has one. Default: nothing.
        /// </summary>
        public static Action<bool, bool> SectorSessions;

        /// <summary><see cref="SectorSessions"/> told; a fault in the sessions changes nothing here.</summary>
        public static void SectorSessionsNow(bool firms, bool centres)
        {
            try
            {
                SectorSessions?.Invoke(firms, centres);
            }
            catch (Exception)
            {
                // the sessions' fault: the firms run on, their sessions as they were
            }
        }

        /// <summary>Opens a case for a data protection offence against a firm (its name), on a summons; the case's number or 0. Default: none.</summary>
        public static Func<string, int> Prosecute;

        /// <summary>Files the investors' civil claim for money of a firm that was spent elsewhere:
        /// the sum in whole money, the firm, the lead investor; the suit's number or 0. Default: none.</summary>
        public static Func<long, string, string, int> InvestorClaim;

        /// <summary>Files a client's civil claim over a product that failed it: the sum in whole money, the firm, the client and the product; the suit's number or 0. Default: none.</summary>
        public static Func<long, string, string, string, int> ClientClaim;

        /// <summary>Takes a client's claim back unheard (the test put back): the suit's number; true if there was one. Default: none.</summary>
        public static Func<int, bool> ClientWithdraw;

        /// <summary>Opens the criminal case for investor fraud on a summons: the sum in whole money and the audit's evidence, 0 to 1; the case's number or 0. Default: none.</summary>
        public static Func<int, float, int> InvestorFraud;

        /// <summary>The player's own skill in points (a TalentCatalogue skill's number in, 0 to 100 out). Default: none, so 0.</summary>
        public static Func<int, int> Skill;

        /// <summary>Adds thousandths of a point to one of the player's skills by doing: a TalentCatalogue skill's number and the thousandths (Careers' StudyRules.Learn). Default: none.</summary>
        public static Action<int, int> Learn;

        /// <summary><see cref="Learn"/> told; a fault in Careers changes nothing here.</summary>
        public static void LearnNow(int skill, int thousandths)
        {
            try
            {
                Learn?.Invoke(skill, thousandths);
            }
            catch (Exception)
            {
                // the skill does not grow this time
            }
        }

        /// <summary><see cref="Skill"/> asked: 0 with no answer, or if Careers fault.</summary>
        public static int SkillNow(int skill)
        {
            try
            {
                return Skill != null ? Math.Max(0, Math.Min(100, Skill(skill))) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>The board's question session put in (true) or taken out of the sessions' registry as the venture part starts and stops. Default: nothing.</summary>
        public static Action<bool> BoardSessions;

        /// <summary><see cref="BoardSessions"/> told; a fault in the sessions changes nothing here.</summary>
        public static void BoardSessionsNow(bool on)
        {
            try
            {
                BoardSessions?.Invoke(on);
            }
            catch (Exception)
            {
                // the sessions' fault: the board's question is then answered from the firm's page
            }
        }

        /// <summary>The partnership talks session put in (true) or taken out of the sessions' registry as the partnerships part starts and stops. Default: nothing.</summary>
        public static Action<bool> PartnerSessions;

        /// <summary><see cref="PartnerSessions"/> told; a fault in the sessions changes nothing here.</summary>
        public static void PartnerSessionsNow(bool on)
        {
            try
            {
                PartnerSessions?.Invoke(on);
            }
            catch (Exception)
            {
                // the sessions' fault: a partner is then asked for on the product's page and signed there is nothing to hold, so no deal is made
            }
        }

        /// <summary>The research review's session put in (true) or taken out of the sessions' registry as the research part starts and stops. Default: nothing.</summary>
        public static Action<bool> ResearchSessions;

        /// <summary><see cref="ResearchSessions"/> told; a fault in the sessions changes nothing here.</summary>
        public static void ResearchSessionsNow(bool on)
        {
            try
            {
                ResearchSessions?.Invoke(on);
            }
            catch (Exception)
            {
                // the sessions' fault: the lab is then reviewed from nowhere but its own page, which holds no review
            }
        }

        /// <summary>A loss at a business the company's liability cover may meet: the business and the loss in whole money. Default: nobody is told.</summary>
        public static Action<BuildingRegistration, int> Claim;

        /// <summary>The player's standing with the public moves: the part (0 customers, 3 integrity) and the points. Default: nobody is told.</summary>
        public static Action<int, int> Fame;

        /// <summary>A firm of the player's asks to list: true if the stock market's listing takes it. Default: not open.</summary>
        public static Func<bool> Ipo;

        /// <summary>True if a building has the city's power (service 0) or water (1) now. Default: always.</summary>
        public static Func<BuildingRegistration, int, bool> Supplied;

        /// <summary>A building's internet speed in Mbps; 0 with none or in an outage. Default: unknown, and a data centre counts as connected.</summary>
        public static Func<BuildingRegistration, int> Mbps;

        /// <summary>
        /// A building's plan speed in Mbps for the work over it, outages aside (the utilities close a firm for those by the
        /// hour): 0 with no working plan, NetSpeedRules.Grace in the internet's grace, NetSpeedRules.Unknown with nothing to
        /// ask or the switch off. Default: unknown, so the work runs as before speed counted.
        /// </summary>
        public static Func<BuildingRegistration, int> PlanMbps;

        /// <summary><see cref="PlanMbps"/> asked: unknown with no answer, or if the utilities fault.</summary>
        public static int PlanMbpsAt(BuildingRegistration reg)
        {
            try
            {
                return PlanMbps != null && reg != null ? PlanMbps(reg) : NetSpeedRules.Unknown;
            }
            catch (Exception)
            {
                return NetSpeedRules.Unknown;
            }
        }

        /// <summary>The speed of a building's leased line today, Mbps (Utilities/LeasedLineRules); 0 with none, one still being installed, or the utilities off. Default: none.</summary>
        public static Func<BuildingRegistration, int> LineMbps;

        /// <summary>The leased line of a building given up (Utilities' CancelLine): a data centre that closes keeps none. Default: nothing.</summary>
        public static Action<BuildingRegistration> DropLine;

        /// <summary>A leased line's size, month's price at the start's prices (cents) and the days it takes to install where fibre runs.</summary>
        public struct LineQuote
        {
            public int Mbps, MonthCents, Days;
        }

        /// <summary>
        /// The leased line steps sold to a data centre's building: 0 the smallest, 1 the largest that its racks could ever fill, as the Utilities app offers them
        /// (Utilities/LeasedLineRules.Useful). Default: none, so no page speaks of one.
        /// </summary>
        public static Func<BuildingRegistration, int, LineQuote> LineStep;

        /// <summary><see cref="LineStep"/> asked: false with no answer, or if the utilities fault.</summary>
        public static bool LineAt(BuildingRegistration reg, int which, out LineQuote quote)
        {
            quote = default(LineQuote);
            try
            {
                if (LineStep == null)
                {
                    return false;
                }
                quote = LineStep(reg, which);
                return quote.Mbps > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// The connection a data centre's limits are read from: the plan's speed (<see cref="PlanMbpsAt"/>) or its leased line's if that is faster. With no line this is
        /// exactly the plan's answer, so a hall with none is held as before.
        /// </summary>
        public static int CentreMbps(BuildingRegistration reg)
        {
            int plan = PlanMbpsAt(reg), line = 0;
            try
            {
                line = LineMbps != null && reg != null ? LineMbps(reg) : 0;
            }
            catch (Exception)
            {
                line = 0;
            }
            return line > plan ? line : plan;
        }

        /// <summary>A business's internet: 0 working or not needed, 1 no plan, 2 being installed (when: the day), 3 down (when: the hour back).</summary>
        public delegate int NetAsk(BuildingRegistration reg, out int when);

        /// <summary>Why a business's internet keeps it closed (<see cref="NetAsk"/>). Default: nothing in the way.</summary>
        public static NetAsk Net;

        /// <summary>Opens the Utilities app on its internet page; false if it cannot be. Default: none.</summary>
        public static Func<bool> OpenInternet;

        /// <summary>Opens the Company app's rota with a business (its place) picked; false if it cannot be. Default: none.</summary>
        public static Func<string, bool> OpenRota;

        /// <summary>True while the utilities have no office to visit, so power is applied for in the Utilities app. Default: none (the office).</summary>
        public static Func<bool> UtilitiesByPhone;

        /// <summary>The days a new internet plan takes to be installed (the utilities). Default: 2.</summary>
        public static Func<int> NetDays;

        public static int NetDaysNow() => Ask(NetDays, 0, int.MaxValue, 2);

        /// <summary><see cref="Supplied"/> asked: true with no answer, or if the utilities fault.</summary>
        public static bool SuppliedAt(BuildingRegistration reg, int service)
        {
            try
            {
                return Supplied == null || Supplied(reg, service);
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>True if a building's internet gives at least <paramref name="mbps"/>; true with no answer, or if the utilities fault.</summary>
        public static bool FastEnough(BuildingRegistration reg, int mbps)
        {
            try
            {
                return Mbps == null || Mbps(reg) >= mbps;
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary><see cref="UtilityCents"/> asked; <paramref name="otherwise"/> with no answer, or if the utilities fault.</summary>
        public static long UtilityCentsAt(int service, long thousandths, long otherwise)
        {
            try
            {
                return UtilityCents != null ? UtilityCents(service, thousandths) : otherwise;
            }
            catch (Exception)
            {
                return otherwise;
            }
        }

        public static int NetOf(BuildingRegistration reg, out int when)
        {
            when = 0;
            try
            {
                return Net != null && reg != null ? Math.Max(0, Math.Min(3, Net(reg, out when))) : 0;
            }
            catch (Exception)
            {
                when = 0;
                return 0;
            }
        }

        public static bool Try(Func<bool> open)
        {
            try
            {
                return open != null && open();
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static bool RotaFor(string place)
        {
            try
            {
                return OpenRota != null && OpenRota(place);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>A day's power (service 0, thousandths of a kWh) or water (1, of a cubic metre), cents at today's prices. Default: a plain tariff.</summary>
        public static Func<int, long, long> UtilityCents;

        /// <summary>Asks Careers for the player as a professional at a business of a type (<see cref="Owner"/>).</summary>
        public delegate bool OwnerAsk(string businessType, out OwnerStanding standing, out string why, out string professions);

        /// <summary>
        /// The player as a professional at a desk of their own firm of a type (Careers): true with their standing; false with
        /// why (a key) and the professions the type employs, final words for its {professions}. Default: nobody works there.
        /// </summary>
        public static OwnerAsk Owner;

        /// <summary>The player worked minutes at a desk of their own firm as a profession and rank (Careers: learning, burnout, a clause). Default: nothing.</summary>
        public static Action<int, int, int> OwnerWorked;

        /// <summary><see cref="Owner"/> asked: false with the switch-off key with no answer, or if Careers faults.</summary>
        public static bool OwnerAt(string businessType, out OwnerStanding standing, out string why, out string professions)
        {
            try
            {
                if (Owner != null)
                {
                    return Owner(businessType, out standing, out why, out professions);
                }
            }
            catch (Exception)
            {
                // Careers' fault: nobody works there, as with none
            }
            standing = new OwnerStanding { Prof = -1, Rank = -1, Role = -1 };
            why = "reallife_tech_own_why_off";
            professions = string.Empty;
            return false;
        }

        /// <summary>
        /// A contract of the player's worked at a free desk of their own firm (Careers: the freelance work of the Own work tab): true when Careers took the click, the work panel offered
        /// or the refusal said; false when no contract can be worked there and the firm's own work is offered. Default: none is.
        /// </summary>
        public static Func<EmployeeStationController, bool> ContractDesk;

        /// <summary><see cref="ContractDesk"/> asked: false with no answer, or if Careers faults.</summary>
        public static bool ContractAt(EmployeeStationController desk)
        {
            try
            {
                return ContractDesk != null && ContractDesk(desk);
            }
            catch (Exception)
            {
                return false;   // Careers' fault: the firm's own work is offered, as with none
            }
        }

        /// <summary>
        /// The client of the contract Careers would have the player work at a free desk of their own firm, or null for none: the firm asks, to say which work a click may be for.
        /// Default: none.
        /// </summary>
        public static Func<EmployeeStationController, string> ContractClient;

        /// <summary><see cref="ContractClient"/> asked: none with no answer, or if Careers faults.</summary>
        public static string ContractClientAt(EmployeeStationController desk)
        {
            try
            {
                return ContractClient != null ? ContractClient(desk) : null;
            }
            catch (Exception)
            {
                return null;   // Careers' fault: only the firm's own work is offered, as with none
            }
        }

        /// <summary>What the player's record as a founder adds to a pitch, thousandths (Careers). Default: nothing.</summary>
        public static Func<int> Founder;

        /// <summary>What a course costs the player's staff, basis points of its fee (less with an academy of their own). Default: the whole fee.</summary>
        public static Func<int> CourseShareBp;

        /// <summary>A sponsored degree's fee now, whole money, or 0 with the university closed (Careers). Default: none.</summary>
        public static Func<int> DegreeFee;

        /// <summary>True once the features that take a building before the headquarters have chosen theirs. Default: true.</summary>
        public static Func<bool> OthersPicked;

        /// <summary>The name of the city's tech company the player works for (Careers), or null. Default: none.</summary>
        public static Func<string> Employer;

        public static string EmployerNow() => Ask(Employer);

        /// <summary>The training academy's business type while it runs (Careers). Default: none.</summary>
        public static Func<string> AcademyType;

        /// <summary>The places that teach courses, by name, as an academy's competitors (Careers). Default: none.</summary>
        public static Action<List<string>> Schools;

        public static string AcademyNow() => Ask(AcademyType);

        public static void SchoolsNow(List<string> into)
        {
            into.Clear();
            try
            {
                Schools?.Invoke(into);
            }
            catch (Exception)
            {
                into.Clear();
            }
        }

        public static int CourseShare() => Ask(CourseShareBp, 0, 10000, 10000);

        public static int FounderNow() => Ask(Founder, 0, 200, 0);

        /// <summary>Thousandths a professional's morale heads higher for the comfort of their workplace, 0 to 100 (Interiors). Default: nothing.</summary>
        public static Func<string, int> Comfort;

        /// <summary>What the player's best office adds to the esteem candidates feel, 0 to 3 (Interiors). Default: nothing.</summary>
        public static Func<int> Office;

        /// <summary>Thousandths a firm's bids weigh better for its office, 0 to 50 (Interiors). Default: nothing.</summary>
        public static Func<string, int> OfficeBid;

        public static int ComfortAt(string place) => Ask(Comfort, place, 0, 100);

        /// <summary>
        /// The thousandths of a firm's own research points that the labs of its holding add to its day (the firm's place asked; at most <see cref="ResearchCatalogue.PoolMost"/>). A lab
        /// asks once a day. Default: none, as with no holding.
        /// </summary>
        public static Func<string, int> LabPool;

        public static int LabPoolAt(string place) => Ask(LabPool, place, 0, ResearchCatalogue.PoolMost);

        /// <summary>
        /// The research points (thousandths of a point) a firm's lab was given by its holding's pool today, told after the lab's day for the group's Synergies tab. Default: nothing.
        /// </summary>
        public static Action<string, long> LabPoolGave;

        public static void LabPoolGaveAt(string place, long milli)
        {
            try
            {
                LabPoolGave?.Invoke(place, milli);
            }
            catch (Exception)
            {
                // the group's fault: the lab was given its points all the same
            }
        }

        /// <summary>
        /// Whether a rival product is partnered with the player's firm at a place (the rival and the firm's place asked): such a rival does not learn from that firm's lab. Default: none
        /// is, as with no partnerships. The partnerships part sets it.
        /// </summary>
        public static Func<RivalProduct, string, bool> ResearchPartnered;

        public static bool ResearchPartneredWith(RivalProduct rival, string place)
        {
            try
            {
                return ResearchPartnered != null && ResearchPartnered(rival, place);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>The esteem candidates feel: the player's as an employer and their best office's, -10 to 10.</summary>
        public static int HiringEsteem()
        {
            int office = Ask(Office, 0, 3, 0);
            return Math.Max(-10, Math.Min(10, EsteemNow() + office));
        }

        public static int OfficeBidAt(string place) => Ask(OfficeBid, place, 0, 50);

        public static int EsteemNow() => Ask(Esteem, -10, 10, 0);

        // A bridge's answer between least and most; otherwise with none, or if it throws.
        private static int Ask(Func<int> ask, int least, int most, int otherwise)
        {
            try
            {
                return ask != null ? Math.Max(least, Math.Min(most, ask())) : otherwise;
            }
            catch (Exception)
            {
                return otherwise;
            }
        }

        // A bridge's answer for a place between least and most; least with none, or if it throws.
        private static int Ask(Func<string, int> ask, string place, int least, int most)
        {
            try
            {
                return ask != null ? Math.Max(least, Math.Min(most, ask(place))) : least;
            }
            catch (Exception)
            {
                return least;
            }
        }

        private static string Ask(Func<string> ask)
        {
            try
            {
                return ask != null ? ask() : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static void Reset()
        {
            Seekers = null;
            UtilitiesByPhone = null;
            Esteem = null;
            Comfort = null;
            LabPool = null;
            LabPoolGave = null;
            ResearchPartnered = null;
            Office = null;
            OfficeBid = null;
            Rival = null;
            Standing = null;
            Held = null;
            Books = null;
            Stock = null;
            OwnStock = null;
            StudioSessions = null;
            SectorSessions = null;
            DeskRecord = null;
            Desks = null;
            SessionDesk = null;
            Prosecute = null;
            InvestorClaim = null;
            ClientClaim = null;
            ClientWithdraw = null;
            InvestorFraud = null;
            GroupHosting = null;
            GroupSaved = null;
            MergerAgreed = null;
            Skill = null;
            Learn = null;
            BoardSessions = null;
            PartnerSessions = null;
            ResearchSessions = null;
            Claim = null;
            Fame = null;
            Ipo = null;
            Supplied = null;
            Mbps = null;
            PlanMbps = null;
            LineMbps = null;
            LineStep = null;
            DropLine = null;
            Net = null;
            NetDays = null;
            OpenInternet = null;
            OpenRota = null;
            UtilityCents = null;
            Founder = null;
            Owner = null;
            OwnerWorked = null;
            ContractDesk = null;
            ContractClient = null;
            CourseShareBp = null;
            DegreeFee = null;
            OthersPicked = null;
            Employer = null;
            AcademyType = null;
            Schools = null;
        }
    }
}

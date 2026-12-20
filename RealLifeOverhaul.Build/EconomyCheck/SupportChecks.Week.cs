using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul.Tech;
using ProductKind = RealLifeOverhaul.Tech.ProductKind;

// A team's days off (FirmsRules.Counted, Standing): a firm goes by its people's last day at work for two days off a week, so a support company that works from Monday to Friday keeps its clients,
// earns their whole fee and is asked for nobody more, while a team that comes in one day in three is judged by its days as they are. With what goes by it: a plan's days on the calendar, the people
// a product asks for at its service level, and the contract talks, which refuse at once, or leave for later, what the firm cannot sign or its team cannot keep.
internal static partial class Program
{
    private static void SupWeek()
    {
        SupWeekRule();
        SupWeekClients();
        SupWeekPlan();
        SupWeekNeed();
        SupWeekTalks();
        SupWeekSave();
        SupWeekSources();
    }

    // Agents answering customers and engineers building, at one firm.
    private static Crew SupBoth(int agents, int engineers)
    {
        Crew c = SupCrew(agents);
        c.Engineering = engineers * 40;
        c.Testing = engineers * 10;
        return c;
    }

    // So many days counted one after another, the first a Monday's: what was done (0 for the Monday), and for each morning after it the crew the firm is judged by and its week.
    private static TeamDays SupWalk(int days, Func<int, Crew> did, Action<int, Crew, TeamDays> each, TeamDays t = default(TeamDays), int from = 1)
    {
        for (int d = 0; d < days; d++)
        {
            Crew c = did(d);
            t = FirmsRules.Counted(t, c, from + d);
            each?.Invoke(d, FirmsRules.Standing(t, c), t);
        }
        return t;
    }

    private static void SupWeekRule()
    {
        Crew full = SupBoth(10, 8), none = new Crew();
        // Monday to Friday, eight weeks: no morning finds nobody, and the week is known to have five days of work
        int short5 = 0, raw5 = 0, week5 = 0;
        SupWalk(56, d => d % 7 < 5 ? full : none, (d, c, t) =>
        {
            short5 += c.AgentDays == full.AgentDays && c.Engineering == full.Engineering && c.Testing == full.Testing ? 0 : 1;
            raw5 += d % 7 < 5 ? 0 : 1;
            week5 += d >= 6 && FirmsRules.DaysAWeek(t) != 5 ? 1 : 0;
        });
        Check(short5 == 0 && raw5 == 16 && week5 == 0,
            "support week: a team that works from Monday to Friday is judged by its last day at work on every morning of eight weeks, where the days as they are find nobody on " + raw5 + " of them");
        // a day lost in mid week costs that day and no other; a four day week's third day off is a day with nobody
        var lost = new List<int>();
        SupWalk(42, d => d % 7 < 5 && d != 16 ? full : none, (d, c, t) =>
        {
            if (c.AgentDays == 0)
            {
                lost.Add(d);
            }
        });
        int four = 0;
        SupWalk(70, d => d % 7 < 4 ? full : none, (d, c, t) => four += d >= 7 && c.AgentDays == 0 ? 1 : 0);
        Check(lost.Count == 1 && lost[0] == 16 && four == 9,
            "support week: a working day nobody came in on costs that day alone, and of a four day week's three days off two go by the last day at work");
        // there one day in three, or one day a week: after the first days off it is judged by its days as they are, so it is no way to answer a week's tickets with a day's wages
        int third = 0, thirdOff = 0, once = 0;
        SupWalk(90, d => d % 3 == 0 ? full : none, (d, c, t) =>
        {
            third += d >= 3 && c.AgentDays > 0 ? 1 : 0;
            thirdOff += d >= 3 && d % 3 == 0 ? 1 : 0;
        });
        SupWalk(70, d => d % 7 == 0 ? full : none, (d, c, t) => once += d >= 7 && c.AgentDays > 0 ? 1 : 0);
        Check(third == thirdOff && once == 9, "support week twin: a team there one day in three, or one day a week, answers on those days and on no other");
        // a weekend with fewer people is judged no worse than one with nobody, the single agent of a Saturday too
        bool weekend = true;
        for (int there = 0; there < 9; there++)
        {
            int at = there;
            SupWalk(42, d => d % 7 < 5 ? full : SupBoth(at, at), (d, c, t) => weekend &= c.AgentDays == full.AgentDays && c.Engineering >= full.Engineering);
        }
        Check(weekend, "support week: a weekend with fewer people, from nobody to eight of the ten, is judged by the last full day like any other, so people at a weekend never make it worse");
        // fewer people for good are the team after two days at most, at once where the weekend takes the two; a closed firm's team is forgotten after a week, and its first day back counts
        int stale = 0, staleWeek = 0;
        Crew less = SupBoth(6, 5);
        SupWalk(35, d => d < 14 ? full : less, (d, c, t) => stale += d >= 14 && c.AgentDays != less.AgentDays ? 1 : 0);
        SupWalk(35, d => d % 7 >= 5 ? none : d < 14 ? full : less, (d, c, t) => staleWeek += d >= 14 && c.AgentDays != less.AgentDays ? 1 : 0);
        var shut = new List<int>();
        bool back = true;
        TeamDays gone = SupWalk(35, d => d < 14 && d % 7 < 5 ? full : none, (d, c, t) =>
        {
            if (d >= 14 && c.AgentDays > 0)
            {
                shut.Add(d);
            }
        });
        SupWalk(14, d => (d + 2) % 7 < 5 ? less : none, (d, c, t) => back &= c.AgentDays == less.AgentDays, gone, 36);
        Check(stale == 2 && staleWeek == 0 && shut.Count == 0 && gone.AgentDays == 0 && gone.Engineering == 0 && back,
            "support week: a smaller team is the team after two days at most, a firm closed for a while has nobody from its first Monday and forgets its team, and back on a Wednesday it counts "
            + "at once, its first weekend with it");
        // those who build and those who answer keep days of their own, a morning counted twice is counted once, and days nobody counted are no days off
        bool apart = true;
        SupWalk(28, d => SupBoth(d % 7 < 5 ? 4 : 10, d % 7 < 5 ? 8 : 0),
            (d, c, t) => apart &= c.Engineering == full.Engineering && (d % 7 < 5 || c.AgentDays == 10000) && t.AnswerAway != t.BuildAway == d >= 5);
        TeamDays one = SupWalk(6, d => d < 5 ? full : none, null), twice = FirmsRules.Counted(one, none, 6), earlier = FirmsRules.Counted(one, full, 3), late = FirmsRules.Counted(one, none, 30);
        Check(apart && twice.Equals(one) && earlier.Equals(one) && late.Day == 30 && (late.AnswerOff & 1) == 1 && late.AnswerAway == 1,
            "support week: builders and agents keep days off of their own, the same morning read again changes nothing, and days the mod did not count are not held against a team");
    }

    // Five weeks of a product and an outside client with a support company of ten agents: the warnings, the fee billed, the days under the level, and whether the client stayed.
    private static void SupWeekRun(Func<int, bool> there, bool standing, out int told, out long billed, out int missedMost, out bool stayed, out int shortDays, out long whole)
    {
        FirmsFile ff = SupFirms(out _, out Product business, out _);
        var f = new SupportFile { Seed = 7 };
        SupportRec rec = SupportRules.Rec(f, business.Id, 100);
        rec.Place = "s";
        rec.Level = SupportCatalogue.Standard;
        SupportContract client = SupRunning(f, "s", 1, 60, SupportCatalogue.Standard, 100);
        Crew full = SupCrew(40, 5, 0, 10);
        var team = new TeamDays();
        var day = new SupportDay();
        told = missedMost = shortDays = 0;
        billed = 0;
        whole = client.Fee / SupMonth * SupMonth;
        for (int d = 101; d <= 135; d++)
        {
            Crew did = there(d - 101) ? full : new Crew();
            team = FirmsRules.Counted(team, did, d);
            var providers = new List<SupportProvider> { SupCompany("s", standing ? FirmsRules.Standing(team, did) : did) };
            SupportRules.Day(f, ff, null, providers, d, day);
            for (int i = 0; i < day.Notes.Count; i++)
            {
                told += day.Notes[i].Kind == SupportDay.NoteProductShort || day.Notes[i].Kind == SupportDay.NoteShort ? 1 : 0;
            }
            for (int i = 0; i < day.Bills.Count; i++)
            {
                billed += day.Bills[i].Contract == client.Id ? day.Bills[i].Cents : 0;
            }
            missedMost = Math.Max(missedMost, client.Missed);
            SupportRules.Preview(f, ff, providers, d, day);   // what a page opened on that day shows
            shortDays += day.Handled[business.Id].Cover < 1000 || day.Pools["s"].Cover < 1000 ? 1 : 0;
        }
        stayed = client.Running;
    }

    private static void SupWeekClients()
    {
        SupWeekRun(d => d % 7 < 5, true, out int told, out long billed, out int missed, out bool stayed, out int shortDays, out long whole);
        SupWeekRun(d => d % 7 < 5, false, out int toldRaw, out long billedRaw, out int missedRaw, out bool stayedRaw, out int shortRaw, out _);
        Check(told == 0 && missed == 0 && stayed && shortDays == 0 && billed == whole && whole > 0,
            "support week: a support company open from Monday to Friday is warned of no product and no client in five weeks, shows them answered on a Sunday too, and is paid the client's whole "
            + "monthly fee (" + billed / 100 + ")");
        Check(toldRaw >= 8 && missedRaw == 2 && stayedRaw && shortRaw == 10 && billedRaw < whole * 3 / 4 + whole / 30,
            "support week twin: judged by each day as it is, the same team is warned " + toldRaw + " times and loses " + (whole - billedRaw) / 100 + " of the fee");
        SupWeekRun(d => d % 3 == 0, true, out int toldThird, out _, out _, out bool stayedThird, out _, out _);
        Check(toldThird >= 2 && !stayedThird, "support week: a company whose agents come in one day in three is warned and loses its client");
    }

    private static void SupWeekPlan()
    {
        // a support company's plan on a Sunday asks for nobody where its weekday team is enough
        FirmsFile ff = SupFirms(out _, out Product business, out _);
        var f = new SupportFile { Seed = 7 };
        SupportRec rec = SupportRules.Rec(f, business.Id, 10);
        rec.Place = "s";
        rec.Level = SupportCatalogue.Standard;
        Crew full = SupCrew(40, 5, 0, 10), sunday = new Crew();
        SupWalk(7, d => d < 5 ? full : new Crew(), (d, c, t) => sunday = c);
        SupportPlan rest = SupportRules.Plan(sunday, SupPlanDay(f, ff, sunday), 0), raw = SupportRules.Plan(new Crew(), SupPlanDay(f, ff, new Crew()), 0);
        Check(rest.Share == 1000 && rest.More(SupportCraft.Agent) == 0 && rest.More(SupportCraft.Manager) == 0 && rest.HaveDays[SupportCraft.Agent] == 40000 && raw.Share == 0
              && raw.More(SupportCraft.Agent) == raw.Need[SupportCraft.Agent] && raw.Need[SupportCraft.Agent] > 0,
            "support week: the team plan read on a Sunday has the weekday's people beside what its tickets need, and not a whole team to take on again");
        // days of work as days on the calendar, held to a team's weeks gone through day by day from every weekday
        bool calendar = PlanRules.OnCalendar(10, 5) == 14 && PlanRules.OnCalendar(10, 0) == 10 && PlanRules.OnCalendar(10, 7) == 10 && PlanRules.OnCalendar(0, 5) == 0
                        && PlanRules.OnCalendar(1, 5) == 1 && PlanRules.OnCalendar(99999, 1) == 99999;
        for (int start = 0; start < 7; start++)
        {
            foreach (int work in new[] { 5, 12, 36, 90 })
            {
                int left = work, days = 0;
                while (left > 0)
                {
                    left -= (start + days++) % 7 < 5 ? 1 : 0;
                }
                calendar &= Math.Abs(PlanRules.OnCalendar(work, 5) - days) <= 2;
            }
        }
        Check(calendar, "support week: ten days of work are fourteen on the calendar for a team that works from Monday to Friday, within a weekend of what a calendar gives from any weekday");
        var c = new Crew { Engineering = 320, Product = 24, Design = 16, Testing = 40, Faults = 150, SeniorShare = 1000 };
        var input = new PlanInput { Kind = ProductKind.Saas, Living = true, Crew = c, People = new[] { 40, 2, 3, 5 }, Left = 5000, Now = 160, Wanted = 800 };
        PlanResult every = PlanRules.Build(input);
        input.DaysAWeek = 5;
        PlanResult five = PlanRules.Build(input);
        input.Kind = ProductKind.Game;
        input.Studio = true;
        PlanResult game5 = PlanRules.Build(input);
        input.DaysAWeek = 0;
        PlanResult game = PlanRules.Build(input);
        bool days5 = five.DaysNow == PlanRules.OnCalendar(every.DaysNow, 5) && five.DaysWanted == PlanRules.OnCalendar(every.DaysWanted, 5) && five.DaysNow > every.DaysNow && every.DaysNow > 0
                     && game5.DaysNow == PlanRules.OnCalendar(game.DaysNow, 5) && game5.DaysWanted == PlanRules.OnCalendar(game.DaysWanted, 5) && game5.DaysNow > game.DaysNow && game.DaysNow > 0;
        for (int focus = 0; focus < (int)Focus.Count; focus++)
        {
            days5 &= five.FocusDays[focus] == PlanRules.OnCalendar(every.FocusDays[focus], 5) && five.FocusDays[focus] > 0;
        }
        Check(days5 && five.Reach == every.Reach && five.Wanted == every.Wanted,
            "support week: a plan's days to the release, with today's people, with the plan's and at every focus, are days on the calendar; the points a day stay a working day's");
        StudioFile file = RichStudio();
        GameDev g = file.Games[0];
        g.Phase = (int)GamePhase.Production;
        g.Milestone = -1;
        g.Launched = -1;
        g.Score = -1;
        g.Found = 0;
        g.Hidden = 0;
        g.Work = 40000;
        g.Done = 0;
        var words = new PlainWords();
        var place = new StudioPlace { Place = StudioPlace, Name = "Kestrel Works", PointsADay = 80, People = 10 };
        StudioScreen all7 = StudioViews.Game(file, g, "Copper Crown", place, 1000, 100, 500, 365, 0, 0, words);
        place.DaysAWeek = 5;
        StudioScreen week = StudioViews.Game(file, g, "Copper Crown", place, 1000, 100, 500, 365, 0, 0, words);
        int.TryParse(StudioPairOf(all7.Next, "days"), out int plain);
        int.TryParse(StudioPairOf(week.Next, "days"), out int worked);
        Check(plain > 0 && worked == PlanRules.OnCalendar(plain, 5) && StudioBuildDays(week) == StudioPairOf(week.Next, "days"),
            "support week: a studio's game says the days on the calendar too, the next step and the build section alike (" + plain + " days of work, " + worked + " for a team off at weekends)");
    }

    private static void SupWeekNeed()
    {
        // no say in its support, or basic service and no engineers: the same figure as ever
        var ff = new FirmsFile { Seed = 5 };
        bool same = true, enough = true, least = true, more = true;
        for (int segment = 0; segment < 3; segment++)
        {
            foreach (long users in new[] { 0L, 40L, 900L, 5000L, 60000L, 400000L })
            {
                Product p = SupProduct(ff, "m", (Segment)segment, users);
                same &= SupportRules.PeopleFor(FirmsRules.TicketsMilli(p), SupportCatalogue.Basic, 0) == FirmsRules.SupportNeeded(p);
            }
        }
        Check(same, "support need: at basic service with no support engineers a product asks for the people it asked for before it had a service level");
        // held to the day itself: a maker's own team of so many leaves no whole ticket at the level, and one person fewer does
        string said = string.Empty;
        foreach (long users in new[] { 5000L, 23000L, 61000L })
        {
            foreach (int level in new[] { SupportCatalogue.Basic, SupportCatalogue.Standard, SupportCatalogue.Premium })
            {
                int before = 0;
                foreach (int fixers in new[] { 12, 4, 0 })
                {
                    var firms = new FirmsFile { Seed = 11 };
                    firms.Firms.Add(new Firm { Place = "m", Kind = (int)FirmKind.Software, Name = "Maker", Seen = true });
                    Product p = SupProduct(firms, "m", Segment.Business, users);
                    var f = new SupportFile { Seed = 7 };
                    SupportRules.Rec(f, p.Id, 10).Level = level;
                    int need = SupportRules.PeopleFor(FirmsRules.TicketsMilli(p), level, SupportRules.Cut(SupCrew(0, 0, fixers), false));
                    enough &= SupNeedLeft(f, firms, SupCrew(need, 0, fixers)) < 1000;
                    least &= SupNeedLeft(f, firms, SupCrew(need - 1, 0, fixers)) >= 1000;
                    more &= need >= before && (level == SupportCatalogue.Basic ? need <= FirmsRules.SupportNeeded(p) : fixers > 0 || need > FirmsRules.SupportNeeded(p));
                    before = need;
                    said += users == 61000 && fixers == 0 ? (said.Length > 0 ? ", " : string.Empty) + need : string.Empty;
                }
            }
        }
        Check(enough && least, "support need: the people a product asks of its own team at each service level leave no ticket of a day, and one fewer leaves some, with support engineers or without ("
                               + said + " people for 61,000 businesses)");
        Check(more, "support need: a better level asks for more people than basic service does, and support engineers for fewer");
    }

    // The tickets a maker's own team leaves of a day, thousandths.
    private static long SupNeedLeft(SupportFile f, FirmsFile ff, Crew crew)
    {
        var day = new SupportDay();
        SupportRules.Preview(f, ff, new List<SupportProvider> { SupMaker("m", crew) }, 11, day);
        SupportPool pool = day.Pools["m"];
        return pool.Demand - pool.Given;
    }

    private static void SupWeekTalks()
    {
        // what a team can keep beside its other clients, held to the day after it is signed
        bool held = true;
        int kept = 0, left = 0;
        for (int agents = 0; agents <= 14; agents++)
        {
            for (int level = 0; level < SupportCatalogue.Levels; level++)
            {
                FirmsFile ff = SupFirms(out _, out _, out _);
                var f = new SupportFile { Seed = 7 };
                SupRunning(f, "s", 1, 90, SupportCatalogue.Basic, 10);
                Crew crew = SupCrew(agents, 0, 2);
                SupportPool pool = SupPlanDay(f, ff, crew);
                var offer = new SupportContract { Id = f.Next(), Place = "s", Segment = 1, Size = 1, Volume = 60, Level = level, Stage = (int)SupportStage.Offered, Offered = 10, OfferEnd = 17 };
                f.Contracts.Add(offer);
                bool keeps = SupportRules.Keeps(pool, offer);
                SupportRules.Sign(offer, 1, level, 10);
                SupPlanDay(f, ff, crew);
                held &= keeps == offer.Cover >= SupportCatalogue.ServiceFloor[level];
                kept += keeps ? 1 : 0;
                left += keeps ? 0 : 1;
            }
        }
        Check(held && kept > 8 && left > 8 && !SupportRules.Keeps(null, new SupportContract()) && !SupportRules.Keeps(new SupportPool(), null),
            "support talks: a team is said to keep a client where the share it answers the day after signing is what the level promises, and only there (" + kept + " kept, " + left + " not)");
        string director = ModSource("Tech/Support/TechDirector.Support.cs"), page = ModSource("Tech/Support/TechDirector.SupportPage.cs"), links = ModSource("Wiring/Wiring.SupportLinks.cs");
        string refuses = MemberText(director, "internal string SupportTalksRefuses(string place, int[] choices)"), pick = MemberText(director, "internal int SupportTalksPick(string place, int step)"),
            lead = MemberText(director, "private SupportContract SupportLead(string place)");
        Check(links.Contains("def.Refuses = TalksRefuses;") && links.Contains("def.Pick = TalksPick;") && refuses.Contains("choices[2] != 0")
              && refuses.Contains("SupportRules.CannotSign(_support, c, FirmOf(place).Team.AgentDays, Save.Day)") && refuses.Contains("WhyKey(why)"),
            "support talks: signing what the firm cannot sign is refused before the hours at the desk are spent");
        Check(pick.Contains("return step == 0 ? 1 : 0;")
              && pick.Contains("SupportRules.CannotSign(_support, c, FirmOf(place).Team.AgentDays, Save.Day) == null && SupportRules.Keeps(SupportPoolAt(place), c) ? 0 : 2;"),
            "support talks: held with no panel to choose on, they sign a year at the level asked only where the firm can sign and its team can keep to it, and else leave the offer waiting");
        Check(lead.Contains("_support.ContractOf(_supOfferPick)") && lead.Contains("lead.Open && lead.Place == place") && page.Contains("SupportContract pickOffer = SupportLead(place)")
              && page.Contains("_supOfferPick = OfferAt(subject, arg);") && !page.Contains("_supOfferAt"),
            "support talks: they are about the offer the player picked on the company's page, kept by its number while it is open, and else about the one that runs out first");
    }

    private static void SupWeekSave()
    {
        var f = new FirmsFile { Seed = 5, FirstDay = 1, LastDay = 20 };
        var kept = new Firm { Place = "Dock%20St~4", Kind = (int)FirmKind.Software, Founded = 3, Want = 450 };
        Crew full = SupBoth(9, 7);
        full.Design = 31;
        full.Product = 17;
        full.Faults = 120;
        full.Lab = 1234567;
        full.LeadDays = 1000;
        full.FixerDays = 1500;
        full.ManagerDays = 250;
        kept.AtWork = SupWalk(13, d => d % 7 < 5 ? full : new Crew(), null, default(TeamDays), 8);
        var fresh = new Firm { Place = "p", Kind = (int)FirmKind.Support };
        f.Firms.Add(kept);
        f.Firms.Add(fresh);
        string written = FirmsStore.Write(f);
        FirmsFile back = FirmsStore.Read(written, out _);
        Firm a = back.FirmAt(kept.Place), b = back.FirmAt("p");
        Check(a != null && b != null && a.AtWork.Equals(kept.AtWork) && kept.AtWork.Day == 20 && kept.AtWork.BuildOff != 0 && a.Want == 450 && b.AtWork.Equals(default(TeamDays)) && b.Want == 0,
            "support week save: what a team brought on its last day at work and its week's days off come back with the firm, and a firm with no day counted has none");
        // a save from before: each firm's record ends with the pace wanted; and a field that came back damaged
        string[] parts = written.Split('~');
        int at = Array.FindIndex(parts, x => x.StartsWith("f:", StringComparison.Ordinal));
        string record = parts[at];
        parts[at] = string.Join(";", record.Split(';').Select(r => r.Substring(0, r.LastIndexOf('|'))));
        Firm old = FirmsStore.Read(string.Join("~", parts), out _).FirmAt(kept.Place);
        parts[at] = string.Join(";", record.Split(';').Select(r => r.Substring(0, r.LastIndexOf('|') + 1) + "20,-40,x,99999999999,7"));
        Firm odd = FirmsStore.Read(string.Join("~", parts), out _).FirmAt(kept.Place);
        Check(old != null && old.AtWork.Equals(default(TeamDays)) && old.Want == 450 && old.Founded == 3 && FirmsRules.DaysAWeek(old.AtWork) == 7,
            "support week save: a save from before it loads every firm as it was, with nothing kept, so its first days are judged as they are");
        Check(odd != null && odd.AtWork.Day == 20 && odd.AtWork.Engineering == 0 && odd.AtWork.Design == 0 && odd.AtWork.Product == 0 && odd.AtWork.Testing == 7 && odd.AtWork.BuildAway == 0
              && odd.Want == 450,
            "support week save: a damaged field reads as nothing where it makes no sense and loses nothing else of the firm");
    }

    private static void SupWeekSources()
    {
        string firms = ModSource("Tech/TechDirector.Firms.cs"), support = ModSource("Tech/Support/TechDirector.Support.cs"), page = ModSource("Tech/Support/TechDirector.SupportPage.cs");
        string plan = ModSource("Tech/TechDirector.Plan.cs"), studio = ModSource("Tech/TechDirector.Studio.cs"), desk = ModSource("Tech/TechDirector.StudioDesk.cs"),
            partners = ModSource("Tech/TechDirector.Partners.cs");
        string crews = MemberText(firms, "private void Crews()"), day = MemberText(firms, "private void FirmsDay(int day)");
        int worked = day.IndexOf("OwnShareChecked(day);", StringComparison.Ordinal), stored = day.IndexOf("_firms[i].File.AtWork = _firms[i].Days;", StringComparison.Ordinal);
        Check(crews.Contains("firm.Days = FirmsRules.Counted(firm.File.AtWork, c, Save.Day);") && crews.Contains("firm.Team = FirmsRules.Standing(firm.Days, c);") && worked > 0 && stored > worked
              && stored < day.IndexOf("SupportBegin(day);", StringComparison.Ordinal) && Occurs(firms, "File.AtWork = ") == 1,
            "support week sources: a firm's week is read with its crew, and kept once a day, by the firms' day alone, before the support companies' day");
        string providers = MemberText(support, "private void SupportProviders()");
        Check(Occurs(providers, "Crew = f.Team,") == 2 && !providers.Contains("f.Crew") && !support.Contains("f.Crew.AgentDays") && !support.Contains("to.Crew") && !page.Contains("f.Crew.AgentDays")
              && !page.Contains("picked.Crew") && MemberText(support, "internal int SupportQueuePick(string place, int step)").Contains("f.Team)"),
            "support week sources: the support company's day, its pages, a hand-over, a signature and a manager's queue review go by the team's last day at work");
        Check(plan.Contains("Crew = firm.Team,") && plan.Contains("DaysAWeek = FirmsRules.DaysAWeek(firm.Days)") && plan.Contains("firm.DayOff ? p.Usual : p.Put;")
              && firms.Contains("p.Usual = firm.DayOff ? p.Usual : points;")
              && studio.Contains("p.Usual = firm.DayOff ? p.Usual : p.Put;") && desk.Contains("s.DaysAWeek = FirmsRules.DaysAWeek(firm.Days);") && desk.Contains("s.Crew = firm.Team;")
              && partners.Contains("firm.DayOff ? p.Usual : p.Put;"),
            "support week sources: a product's plan, a studio's pages and a partner's card go by the points of the last day at work, and the first two name days on the calendar");
        string need = MemberText(support, "internal int SupportNeed(Product p)");
        Check(need.Contains("SupportRules.PeopleFor(FirmsRules.TicketsMilli(p), r.Level,") && need.Contains("maker.AtWork.FixerDays")
              && need.Contains("return r == null ? FirmsRules.SupportNeeded(p)"),
            "support need sources: the pages and the manager who gives out roles ask for the people a product takes at the level it is sold at");
    }
}

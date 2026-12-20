using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using RealLifeOverhaul;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Staffing;
using RealLifeOverhaul.Tech;
using ProductKind = RealLifeOverhaul.Tech.ProductKind;

// The support companies' day (Tech/Support/SupportRules): the pools, the contracts, the offers, the city's own providers and the rivals' products, the records' mending and moving, the
// save, the books, the roles and the day's cost.
internal static partial class Program
{
    // ---------------------------------------------------------------- a day of the pools

    private static void SupPool()
    {
        FirmsFile ff = SupFirms(out Product people, out Product business, out Product enterprise);
        var f = new SupportFile { Seed = 7 };
        var day = new SupportDay();
        SupportRec rec = SupportRules.Rec(f, business.Id, 10);
        rec.Place = "s";
        rec.Level = SupportCatalogue.Standard;
        Crew full = SupCrew(10, 1, 0, 5);
        var providers = new List<SupportProvider> { SupCompany("s", full) };
        SupportRules.Day(f, ff, null, providers, 11, day);
        SupportPool pool = day.Pools["s"];
        long tickets = FirmsRules.TicketsMilli(business), asked = SupportRules.Demand(tickets, SupportCatalogue.Standard, 0);
        bool has = day.Handled.TryGetValue(business.Id, out Handled h);
        int aim = SupportRules.Aim(SupportCatalogue.Standard, 1000, 1000, 1);
        Check(tickets == 60000 && pool.Demand == asked && pool.Given == asked && pool.Cover == 1000 && pool.Products == 1 && pool.Contracts == 0 && !pool.Own && pool.AgentDays == 10000
              && pool.LeadDays == 1000 && pool.ManagerDays == 5000 && pool.Capacity == SupportRules.Capacity(full, SupportCatalogue.ModeSteady) && pool.AccountCover == 1000 && pool.Day == 11
              && pool.SegDemand[1] == asked && pool.CoverOf(0) == 1000 && f.LastDay == 11,
            "support day: a product handed to a support company asks its pool for its tickets at its level, and a team with the time and the account managers answers them all");
        Check(has && h.Active && !h.Only && h.Level == SupportCatalogue.Standard && h.Cover == 1000 && h.Sat == SupportRules.Step(SupportCatalogue.SatStart, aim) && rec.Sat == h.Sat
              && rec.Cover == 1000 && !day.Handled.ContainsKey(people.Id) && !day.Handled.ContainsKey(enterprise.Id),
            "support day: the product's sale is handed its level, its cover and its customers' satisfaction a step nearer the aim, and a product with no say in its support is left as it was");
        long bill = SupportRules.BillDay(tickets, 0, 1000, SupportCatalogue.Standard, business.Segment, business.Users);
        Check(day.Fees.Count == 1 && day.Fees[0].Maker == "m" && day.Fees[0].Provider == "s" && day.Fees[0].Product == business.Id && day.Fees[0].Cents == bill && bill > 0
              && pool.FeesIn == bill && day.Charges.Count == 1 && day.Charges[0].Maker == "m" && day.Charges[0].Product == business.Id
              && day.Charges[0].Cents == SupportRules.ChargeDay(business, SupportCatalogue.Standard) && day.Charges[0].Cents > 0 && day.Bills.Count == 0 && day.Notes.Count == 0,
            "support day: the maker is billed the day's tickets and accounts by the support company, and its customers are charged for the level");
        for (int d = 12; d < 40; d++)
        {
            SupportRules.Day(f, ff, null, providers, d, day);
        }
        Check(rec.Sat == aim && day.Handled[business.Id].Sat == aim, "support day: with every ticket answered satisfaction settles at the level's aim (" + aim + " thousandths)");
        // too few agents: the cover falls, the maker is billed for what was answered alone, and the shortfall is told once until it was fine again
        providers[0] = SupCompany("s", SupCrew(1));
        SupportRules.Day(f, ff, null, providers, 40, day);
        int cover = (int)(SupportRules.Capacity(SupCrew(1), 0) * 1000 / asked);
        bool told = day.Notes.Count == 1 && day.Notes[0].Kind == SupportDay.NoteProductShort && day.Notes[0].Product == business.Id && day.Notes[0].Place == "s";
        long shortBill = day.Fees.Count == 1 ? day.Fees[0].Cents : -1;
        int shortSat = rec.Sat;
        SupportRules.Day(f, ff, null, providers, 41, day);
        Check(cover < SupportCatalogue.ProductShort && day.Handled[business.Id].Cover == cover && rec.Cover == cover && told && day.Notes.Count == 0 && rec.Told
              && shortBill == SupportRules.BillDay(tickets, 0, cover, SupportCatalogue.Standard, business.Segment, business.Users) && shortBill < bill && shortSat < aim && rec.Sat < shortSat
              && day.Pools["s"].AccountCover == 0 && day.Pools["s"].Cover == cover,
            "support day: a team too small answers a share (" + cover + " thousandths), is paid for that share alone, satisfaction falls, and the owner is told once");
        providers[0] = SupCompany("s", full);
        SupportRules.Day(f, ff, null, providers, 42, day);
        Check(!rec.Told && day.Handled[business.Id].Cover == 1000 && day.Notes.Count == 0, "support day: once the tickets are answered again the next shortfall will be told again");
        // a page's look between two days moves nothing
        int satBefore = rec.Sat, lastDay = f.LastDay;
        rec.Level = SupportCatalogue.Premium;
        SupportRules.Preview(f, ff, providers, 42, day);
        Check(rec.Sat == satBefore && f.LastDay == lastDay && day.Fees.Count == 0 && day.Charges.Count == 0 && day.Notes.Count == 0 && day.Handled[business.Id].Active
              && day.Handled[business.Id].Level == SupportCatalogue.Premium && day.Pools["s"].Demand == SupportRules.Demand(tickets, SupportCatalogue.Premium, 0)
              && day.Pools["s"].FeesIn == SupportRules.BillDay(tickets, 0, day.Handled[business.Id].Cover, SupportCatalogue.Premium, business.Segment, business.Users),
            "support day: a page's look at the pools works them out as they stand and moves, bills, charges and tells nothing");
        // the support company was not read today (its business is held as it is): the product stays as it was last answered, its customers pay for their level, nothing else moves
        rec.Cover = 640;
        rec.Sat = 612;
        SupportRules.Day(f, ff, null, new List<SupportProvider>(), 43, day);
        bool frozen = day.Handled.TryGetValue(business.Id, out Handled held);
        Check(frozen && held.Active && held.Cover == 640 && held.Sat == 612 && held.Level == SupportCatalogue.Premium && rec.Sat == 612 && rec.Cover == 640 && day.Fees.Count == 0
              && day.Notes.Count == 0 && day.Charges.Count == 1 && day.Charges[0].Cents == SupportRules.ChargeDay(business, SupportCatalogue.Premium),
            "support day: a product whose support company was not read today stays as it was last answered: nothing is billed between the firms and its customers pay for their level");
        SupportRules.Preview(f, ff, new List<SupportProvider>(), 43, day);
        Check(day.Handled[business.Id].Cover == 640 && day.Charges.Count == 0, "support day: and a page's look at it charges nothing");
        // a level without a support company: the maker's own team answers it, after the products it has no record for, and nothing is billed between firms
        var g = new SupportFile();
        SupportRec own = SupportRules.Rec(g, enterprise.Id, 1);
        own.Level = SupportCatalogue.Premium;
        Crew makers = SupCrew(9, 0, 0, 40);
        var atMaker = new List<SupportProvider> { SupMaker("m", makers) };
        SupportRules.Day(g, ff, null, atMaker, 2, day);
        SupportPool mine = day.Pools["m"];
        long others = FirmsRules.TicketsMilli(people) + FirmsRules.TicketsMilli(business), ownAsked = SupportRules.Demand(FirmsRules.TicketsMilli(enterprise), SupportCatalogue.Premium, 0);
        Check(mine.Own && mine.Capacity == SupportRules.Capacity(makers, 0) - others && mine.Capacity >= ownAsked && mine.Demand == ownAsked && mine.Cover == 1000 && mine.FeesIn == 0
              && day.Fees.Count == 0 && day.Charges.Count == 1 && day.Charges[0].Cents == SupportRules.ChargeDay(enterprise, SupportCatalogue.Premium) && mine.AccountCover == 1000
              && day.Handled[enterprise.Id].Cover == 1000 && day.Handled.Count == 1,
            "support day: a product at a level with its own firm's team is answered after the firm's other products, pays no fee to anybody, and its customers are charged for the level");
        atMaker[0] = SupMaker("m", SupCrew(6));
        SupportRules.Day(g, ff, null, atMaker, 3, day);
        Check(day.Pools["m"].Capacity == 0 && day.Handled[enterprise.Id].Cover == 0 && day.Pools["m"].AccountCover == 0,
            "support day: an own team that the other products already fill has no time left for the level, and no account manager is no cover of the accounts");
        // a game and a product no longer sold have no say, whatever a record says
        var odd = new SupportFile();
        Product game = FirmsRules.NewProduct(ff, "m", ProductKind.Game, Segment.Consumer, 0, "Game");
        game.Stage = 1;
        game.Users = 5000;
        ff.Products.Add(game);
        Product old = SupProduct(ff, "m", Segment.Business, 900);
        old.Stage = 2;
        SupportRules.Rec(odd, game.Id, 1).Place = "s";
        SupportRules.Rec(odd, old.Id, 1).Place = "s";
        providers[0] = SupCompany("s", full);
        SupportRules.Day(odd, ff, null, providers, 2, day);
        Check(day.Handled.Count == 0 && day.Pools["s"].Products == 0 && day.Fees.Count == 0, "support day: a game and a withdrawn product are never in a pool");
        // one pool for the products and the outside clients, shared out by the order the desk set
        var mixed = new SupportFile();
        SupportRules.Rec(mixed, people.Id, 1).Place = "s";
        SupportContract client = SupRunning(mixed, "s", SupportCatalogue.SegmentCompanies, 100, SupportCatalogue.Basic, 1);
        var five = new List<SupportProvider> { SupCompany("s", SupCrew(5)) };
        long peopleAsked = FirmsRules.TicketsMilli(people), capacity = SupportRules.Capacity(SupCrew(5), 0);
        SupportRules.Day(mixed, ff, null, five, 2, day);
        SupportPool both = day.Pools["s"];
        bool byType = client.Cover == 1000 && day.Handled[people.Id].Cover == (int)((capacity - 100000) * 1000 / peopleAsked) && both.Products == 1 && both.Contracts == 1
                      && both.CoverOf(2) == 1000 && both.CoverOf(0) == day.Handled[people.Id].Cover && both.Demand == peopleAsked + 100000 && both.Given == capacity;
        mixed.DeskAt("s", true).Policy = SupportCatalogue.PolicyPeople;
        SupportRules.Day(mixed, ff, null, five, 3, day);
        bool peopleFirst = day.Handled[people.Id].Cover == 1000 && client.Cover == (int)((capacity - peopleAsked) * 1000 / 100000);
        mixed.DeskAt("s", true).Policy = SupportCatalogue.PolicyEven;
        SupportRules.Day(mixed, ff, null, five, 4, day);
        int even = (int)(capacity * 1000 / (peopleAsked + 100000));
        Check(peopleAsked == 120000 && capacity == 150000 && byType && peopleFirst && Math.Abs(day.Handled[people.Id].Cover - even) <= 1 && Math.Abs(client.Cover - even) <= 1,
            "support day: products and outside clients ask one pool, shared out by customer type, people first or all alike as the desk set it");
        // the week the desk put the team on: long days on the queue, the engineers on root causes, and steady again once the week is over
        SupportDesk desk = mixed.DeskAt("s", true);
        desk.Policy = SupportCatalogue.PolicyType;
        desk.Mode = SupportCatalogue.ModeQueue;
        desk.ModeUntil = 9;
        Crew withFixers = SupCrew(5, 0, 6);
        five[0] = SupCompany("s", withFixers);
        SupportRules.Day(mixed, ff, null, five, 9, day);
        long onQueue = day.Pools["s"].Capacity;
        int queueCut = day.Pools["s"].Cut;
        SupportRules.Day(mixed, ff, null, five, 10, day);
        long after = day.Pools["s"].Capacity;
        desk.Mode = SupportCatalogue.ModeRoots;
        desk.ModeUntil = 20;
        SupportRules.Day(mixed, ff, null, five, 11, day);
        Check(onQueue == SupportRules.Capacity(withFixers, SupportCatalogue.ModeQueue) && after == SupportRules.Capacity(withFixers, SupportCatalogue.ModeSteady) && onQueue > after
              && queueCut == SupportRules.Cut(withFixers, false) && day.Pools["s"].Cut == SupportRules.Cut(withFixers, true) && day.Pools["s"].Cut > queueCut
              && day.Pools["s"].Capacity == SupportRules.Capacity(withFixers, SupportCatalogue.ModeRoots)
              && day.Pools["s"].Demand == SupportRules.Demand(peopleAsked, SupportCatalogue.Basic, day.Pools["s"].Cut) + SupportRules.Demand(100000, SupportCatalogue.Basic, day.Pools["s"].Cut),
            "support day: the desk's week is worked while it lasts (the queue's long days, the engineers' larger cut on root causes) and the team is steady again after it");
        // what a support company billed the player's own firms in thirty days: a ring, never its takings
        var ring = new SupportDesk { Place = "s" };
        for (int d = 1; d <= SupMonth + 5; d++)
        {
            SupportRules.RollIn(ring, d, 100 * d);
        }
        long sum = 0;
        for (int d = 6; d <= SupMonth + 5; d++)
        {
            sum += 100 * d;
        }
        SupportRules.RollIn(ring, SupMonth + 6, -50);
        Check(ring.In30 == sum - 600 && ring.InDays[(SupMonth + 6) % SupMonth] == 0, "support day: a support company's billing within the group is kept for its page as the sum of its last thirty days");
    }

    // ---------------------------------------------------------------- an outside client's contract

    private static void SupContract()
    {
        var f = new SupportFile();
        var offer = new SupportContract
        {
            Id = f.Next(), Place = "s", Kind = 0, Client = 5, Name = "Client", Segment = 1, Size = 1, Volume = 55, Level = SupportCatalogue.Standard, Stage = (int)SupportStage.Offered,
            Offered = 10, OfferEnd = 10 + SupportCatalogue.OfferDays
        };
        f.Contracts.Add(offer);
        bool reasons = SupportRules.CannotSign(f, null, 3000, 10) == "gone" && SupportRules.CannotSign(f, offer, 0, 10) == "nobody" && SupportRules.CannotSign(f, offer, 3000, offer.OfferEnd + 1) == "late"
                       && SupportRules.CannotSign(f, offer, 3000, offer.OfferEnd) == null;
        for (int i = 0; i < SupportCatalogue.ContractsMost; i++)
        {
            SupRunning(f, "s", 1, 10, SupportCatalogue.Basic, 10);
        }
        reasons &= SupportRules.CannotSign(f, offer, 3000, 10) == "full";
        f.Contracts.RemoveRange(1, SupportCatalogue.ContractsMost);
        Check(reasons, "support contract: an offer can be signed while it waits, by a firm with agents and room for it; else the reason is said (gone, late, full, nobody)");
        Check(SupportRules.LevelStep(1, 0) == 1 && SupportRules.LevelStep(1, 1) == 2 && SupportRules.LevelStep(2, 1) == 2 && SupportRules.LevelStep(1, 2) == 0 && SupportRules.LevelStep(0, 2) == 0
              && SupportRules.LevelStep(0, 7) == 0, "support contract: the talks sign at the level asked, a level up or a level down, within the levels there are");
        SupportRules.Sign(offer, 2, SupportCatalogue.Premium, 12);
        Check(offer.Running && !offer.Open && offer.Level == SupportCatalogue.Premium && offer.Months == SupportCatalogue.TermMonths[2]
              && offer.Fee == SupportRules.FeeOf(55, 1, SupportCatalogue.Premium, 2) && offer.Start == 12 && offer.End == 12 + offer.Months * SupMonth && offer.LastBill == 12 && offer.Owed == 0
              && SupportRules.CannotSign(f, offer, 3000, 12) == "gone",
            "support contract: signing sets the level, the term and the fee they make, and the term runs from the day it was signed");
        // its days: each day's service earns a thirtieth of the fee by the cover it got, billed every thirty days and at the end
        var g = new SupportFile();
        SupportContract c = SupRunning(g, "s", 1, 60, SupportCatalogue.Basic, 100, 6);
        FirmsFile ff = SupFirms(out _, out _, out _);
        var providers = new List<SupportProvider> { SupCompany("s", SupCrew(2)) };
        var day = new SupportDay();
        long perDay = c.Fee / SupMonth, billed = 0, owedBefore = 0;
        int bills = 0, firstBill = -1;
        bool ended = false, endNote = false;
        for (int d = 101; d <= c.End + 3; d++)
        {
            day.Begin(d);
            SupportRules.Run(g, ff, providers, d, day, false);
            if (d == 100 + SupMonth - 1)
            {
                owedBefore = c.Owed;
            }
            for (int i = 0; i < day.Bills.Count; i++)
            {
                billed += day.Bills[i].Cents;
                bills++;
                firstBill = firstBill < 0 ? d : firstBill;
            }
            for (int i = 0; i < day.Notes.Count; i++)
            {
                endNote |= day.Notes[i].Kind == SupportDay.NoteEnded && day.Notes[i].Contract == c.Id && d == c.End;
            }
            ended |= c.Stage == (int)SupportStage.Ended;
        }
        Check(perDay > 0 && owedBefore == perDay * (SupMonth - 1) && firstBill == 100 + SupMonth && bills == 6 && billed == perDay * 6 * SupMonth && c.Earned == billed && c.Owed == 0
              && ended && endNote && billed <= c.Fee * 6 && billed > c.Fee * 6 - 6 * SupMonth,
            "support contract: a client served in full pays its fee every thirty days and the term ends with its last bill (" + bills + " bills, " + billed / 100 + " in six months)");
        // the service level missed: told on the second day, and after six in a row the client leaves without paying the days since its last bill
        var lost = new SupportFile();
        SupportContract m = SupRunning(lost, "s", 1, 60, SupportCatalogue.Basic, 100);
        providers[0] = SupCompany("s", SupCrew(1));   // half its tickets, under what basic service promises
        int shortDay = -1, lostDay = -1, shortNotes = 0;
        long earnedBefore = -1;
        for (int d = 101; d <= 110 && m.Running; d++)
        {
            day.Begin(d);
            SupportRules.Run(lost, ff, providers, d, day, false);
            for (int i = 0; i < day.Notes.Count; i++)
            {
                if (day.Notes[i].Kind == SupportDay.NoteShort)
                {
                    shortNotes++;
                    shortDay = d;
                }
                if (day.Notes[i].Kind == SupportDay.NoteLost)
                {
                    lostDay = d;
                }
            }
            earnedBefore = m.Earned;
        }
        Check(m.Cover == 500 && m.Cover < SupportCatalogue.ServiceFloor[0] && shortDay == 102 && shortNotes == 1 && lostDay == 100 + SupportCatalogue.MissLimit
              && m.Stage == (int)SupportStage.Lost && m.End == lostDay && m.Owed == 0 && m.Earned == 0 && earnedBefore == 0 && day.Bills.Count == 0,
            "support contract: a client whose service level is missed is told of on the second day and leaves after six days in a row, paying nothing for the days since its last bill");
        // a good day takes a day off the count, and the warning is given again only after the count was back at nothing
        var eased = new SupportFile();
        SupportContract e = SupRunning(eased, "s", 1, 60, SupportCatalogue.Basic, 100);
        int notes = 0;
        for (int d = 101; d <= 112; d++)
        {
            providers[0] = SupCompany("s", SupCrew(d <= 103 || d >= 110 ? 1 : 2));   // three short days, six good ones, three short again
            day.Begin(d);
            SupportRules.Run(eased, ff, providers, d, day, false);
            for (int i = 0; i < day.Notes.Count; i++)
            {
                notes += day.Notes[i].Kind == SupportDay.NoteShort ? 1 : 0;
            }
        }
        Check(e.Running && e.Missed == 3 && notes == 2, "support contract: good days ease the count, and a new run of short days is told again (" + notes + " warnings, " + e.Missed + " days counted)");
        // the owner's ways out
        var h = new SupportFile();
        SupportContract early = SupRunning(h, "s", 1, 60, SupportCatalogue.Basic, 100);
        early.Owed = 4321;
        SupportRules.EndEarly(early, 150);
        var passed = new SupportContract { Id = 77, Place = "s", Kind = 0, Client = 12, Stage = (int)SupportStage.Offered, Offered = 100, OfferEnd = 107 };
        SupportRules.Decline(passed, 103);
        Check(early.Stage == (int)SupportStage.Ended && early.End == 150 && passed.Stage == (int)SupportStage.Declined
              && passed.OfferEnd == 103 && passed.LostTo == SupportRules.ProviderOf(0, 12, 103) && passed.LostTo >= 0 && passed.LostTo < SupportRules.Providers,
            "support contract: ended early the client leaves; turned down, the client stays with the city's provider it has");
        // ended early, the days served are billed once, by the first day the firm is read: a save in between and a day its business is not read keep the sum
        var saved = new SupportFile { Seed = 3 };
        SupportContract owing = SupRunning(saved, "s", 1, 60, SupportCatalogue.Basic, 100);
        providers[0] = SupCompany("s", SupCrew(2));
        for (int d = 101; d <= 110; d++)
        {
            SupportRules.Day(saved, ff, null, providers, d, day);
        }
        long served = owing.Owed;
        SupportRules.EndEarly(owing, 110);
        SupportFile read = SupportStore.Read(SupportStore.Write(saved), out _);
        SupportContract again = read.ContractOf(owing.Id);
        SupportRules.Day(read, ff, null, new List<SupportProvider>(), 111, day);
        bool kept = again != null && again.Owed == served && again.Earned == 0 && day.Bills.Count == 0;
        long settled = 0;
        int times = 0;
        for (int d = 112; d <= 180; d++)
        {
            SupportRules.Day(read, ff, null, providers, d, day);
            for (int i = 0; i < day.Bills.Count; i++)
            {
                settled += day.Bills[i].Contract == owing.Id ? day.Bills[i].Cents : 0;
                times += day.Bills[i].Contract == owing.Id ? 1 : 0;
            }
        }
        Check(again != null && served == owing.Fee / SupMonth * 10 && kept && times == 1 && settled == served && again.Earned == served && again.Owed == 0,
            "support contract: ended early it pays the days served, once, on the firm's next day, and a save or a day its business is not read keeps the sum (" + settled / 100 + " for ten days)");
        string end = MethodText(ModSource("Tech/Support/TechDirector.Support.cs"), "internal bool SupportEnd(int contract)");
        Check(end.Contains("SupportRules.EndEarly(c, Save.Day);") && !end.Contains(".Today") && !end.Contains("c.Owed"),
            "support contract: the press that ends a contract books nothing on a day's takings that the next day starts from nothing, and leaves what is owed to the firm's next day");
        Check(SupportRules.NameFor(SupportDay.NoteLost) == -SupportCatalogue.NameLost && SupportRules.NameFor(SupportDay.NoteEnded) == SupportCatalogue.NameGood
              && SupportRules.NameFor(SupportDay.NoteShort) == 0 && SupportRules.NameFor(SupportDay.NoteOffer) == 0 && SupportCatalogue.NameLost > SupportCatalogue.NameEnded
              && SupportCatalogue.NameEnded > SupportCatalogue.NameGood,
            "support contract: a term run out in good order adds a little to the firm's name, and a client lost takes more from it than one the owner let go");
    }

    // ---------------------------------------------------------------- offers

    // A run of the offers' days at one support company: every offer made as a line, how many, how many lapsed, and the most that waited at once.
    private static string SupOfferRun(int seed, SectorFile world, int name, int days, int agents, out int offers, out int lapsed, out int waitingMost, out SupportFile file)
    {
        var f = new SupportFile { Seed = seed };
        var providers = new List<SupportProvider> { SupCompany("s", SupCrew(agents), name) };
        var into = new SupportDay();
        var said = new StringBuilder();
        offers = lapsed = waitingMost = 0;
        for (int d = 1; d <= days; d++)
        {
            into.Begin(d);
            SupportRules.Offers(f, world, providers, d, into);
            for (int i = 0; i < into.Notes.Count; i++)
            {
                SupportContract c = f.ContractOf(into.Notes[i].Contract);
                offers++;
                said.Append(d).Append(c.Kind == 1 ? ":product:" : ":company:").Append(c.Client).Append(':').Append(c.Level).Append(':').Append(c.Fee).Append(';');
            }
            SupportRules.CountAt(f, "s", out int open, out _);
            waitingMost = Math.Max(waitingMost, open);
        }
        for (int i = 0; i < f.Contracts.Count; i++)
        {
            lapsed += f.Contracts[i].Stage == (int)SupportStage.Lapsed ? 1 : 0;
        }
        file = f;
        return said.ToString();
    }

    private static void SupOffers()
    {
        SectorFile world = SectorFresh(17);
        string a = SupOfferRun(7, world, 500, 400, 6, out int offers, out int lapsed, out int waiting, out SupportFile file);
        string b = SupOfferRun(7, world, 500, 400, 6, out _, out _, out _, out _), other = SupOfferRun(8, world, 500, 400, 6, out _, out _, out _, out _);
        Check(a == b && a != other && a.Length > 0, "support offers: the same save is asked by the same clients on the same days after a reload, and another save by others");
        Check(offers >= 4 && offers <= 60 && waiting >= 1 && waiting <= SupportCatalogue.OffersMost && lapsed >= offers - SupportCatalogue.OffersMost && lapsed <= offers,
            "support offers: a support company with a team and a middling name is asked now and then (" + offers + " offers in 400 days), never more than three wait, and an offer left lapses");
        bool sound = true, apart = true, both = false, cities = false;
        for (int i = 0; i < file.Contracts.Count; i++)
        {
            SupportContract c = file.Contracts[i];
            sound &= c.Place == "s" && c.Level == SupportRules.ClientLevel(c.Kind, c.Client, c.Size) && c.Fee == SupportRules.FeeOf(c.Volume, c.Size, c.Level, 1)
                     && c.Months == SupportCatalogue.TermMonths[1] && c.OfferEnd == c.Offered + SupportCatalogue.OfferDays && SupportRules.Shopping(c.Kind, c.Client, c.Offered)
                     && c.Name.Length > 0 && c.Volume > 0 && (c.Open || (c.LostTo >= 0 && c.LostTo < SupportRules.Providers && c.LostTo == SupportRules.ProviderOf(c.Kind, c.Client, c.OfferEnd + 1)));
            if (c.Kind == 0)
            {
                CompanyDef def = MarketCatalogue.Find(c.Client);
                cities = true;
                sound &= def != null && SupportRules.CityClient(def) && c.Name == def.Name && c.Size == SupportRules.SizeOf(def.Size) && c.Volume == SupportCatalogue.SizeTickets[c.Size]
                         && c.Segment == (c.Size == 0 ? SupportCatalogue.SegmentBusinesses : SupportCatalogue.SegmentCompanies) && c.Customers == 0;
            }
            else
            {
                RivalProduct r = SupportRules.RivalOf(world, c.Client);
                both = true;
                sound &= r != null && SupportRules.BuysOutside(r) && c.Name == r.Called && c.Volume == SupportRules.RivalVolume(r) && c.Size == SupportRules.RivalSize(r)
                         && c.Segment == SectorRules.BuyersOf(r.Market) && c.Customers == r.Customers;
            }
            for (int k = 0; k < i; k++)
            {
                SupportContract earlier = file.Contracts[k];
                apart &= earlier.Kind != c.Kind || earlier.Client != c.Client || c.Offered - earlier.OfferEnd >= SupportCatalogue.OwnRepeat;
            }
        }
        Check(sound && cities, "support offers: an offer is a client of the city's that is shopping, at the level it buys anywhere, for a year at the fee its tickets and its account make");
        Check(apart, "support offers: a client that was left unanswered does not ask the same save again for three months");
        string years = SupOfferRun(7, world, 500, 1500, 6, out int middling, out _, out _, out _);
        int products = Occurs(years, ":product:");   // the offers of the rivals' products among them
        both |= products > 0;
        SupOfferRun(7, world, 1000, 1500, 6, out int famous, out _, out _, out _);
        SupOfferRun(7, world, 0, 1500, 6, out int unknown, out _, out _, out _);
        SupOfferRun(7, world, 500, 1500, 0, out int nobody, out _, out _, out _);
        SupOfferRun(7, null, 500, 1500, 6, out int alone, out _, out _, out SupportFile noWorld);
        bool citiesOnly = true;
        for (int i = 0; i < noWorld.Contracts.Count; i++)
        {
            citiesOnly &= noWorld.Contracts[i].Kind == 0;
        }
        Check(famous > middling && middling > unknown && unknown > 0 && nobody == 0, "support offers: a better name is asked more often (" + unknown + ", " + middling + " and " + famous
                                                                                     + " offers in 1,500 days), and a firm with no agents is never asked");
        Check(both && products * 10 >= middling && products * 10 <= middling * 6,
            "support offers: the rivals' products are a real part of the clients that ask, and never most of them (" + products + " of " + middling + " offers in 1,500 days)");
        Check(alone > 0 && citiesOnly, "support offers: with the rivals' side off the city's companies still ask (" + alone + " offers), and no rival's product does");
        // a maker is never asked, whatever its team
        var asMaker = new SupportFile { Seed = 7 };
        var makers = new List<SupportProvider> { SupMaker("m", SupCrew(20)) };
        var day = new SupportDay();
        for (int d = 1; d <= 400; d++)
        {
            day.Begin(d);
            SupportRules.Offers(asMaker, world, makers, d, day);
        }
        Check(asMaker.Contracts.Count == 0, "support offers: only a support company is asked for a contract");
        // a test's offer: any client that is free, whatever the dice and the windows say, until none is left
        var tested = new SupportFile { Seed = 3 };
        SupportProvider firm = SupCompany("s", SupCrew(1));
        int free = 0, made = 0;
        for (int i = 0; i < MarketCatalogue.All.Length; i++)
        {
            free += SupportRules.CityClient(MarketCatalogue.All[i]) ? 1 : 0;
        }
        int clients = free;
        for (int i = 0; i < world.Rivals.Count; i++)
        {
            free += SupportRules.BuysOutside(world.Rivals[i]) ? 1 : 0;
        }
        while (made <= free && SupportRules.OfferNow(tested, world, firm, 50) != null)
        {
            made++;
        }
        Check(clients >= 20 && free > clients && made == free && SupportRules.OfferNow(tested, world, firm, 50) == null,
            "support offers: a test's offer finds every client that is free, one after the other (" + clients + " companies and " + (free - clients) + " rivals' products), and then none");
        // the shopping window: a few days of each cycle, the cycle counted from its first day, and a client with the same provider all through a cycle
        bool windows = true, cycles = true, steady = true;
        var seen = new int[SupportRules.Providers];
        for (int client = 1; client <= 60; client++)
        {
            int kind = client % 2, shopping = 0;
            for (int d = 0; d < SupportCatalogue.WindowCycle; d++)
            {
                shopping += SupportRules.Shopping(kind, client, d) ? 1 : 0;
                bool opens = SupportRules.Shopping(kind, client, d) && !SupportRules.Shopping(kind, client, d - 1);
                cycles &= opens == (SupportRules.CycleOf(kind, client, d) == SupportRules.CycleOf(kind, client, d - 1) + 1)
                          && SupportRules.CycleOf(kind, client, d) - SupportRules.CycleOf(kind, client, d - 1) <= 1;
                steady &= opens || SupportRules.ProviderOf(kind, client, d) == SupportRules.ProviderOf(kind, client, d - 1);
            }
            windows &= shopping == SupportCatalogue.RivalWindow && SupportRules.CycleOf(kind, client, -1) <= 0 && SupportRules.CycleOf(kind, client, -500) < SupportRules.CycleOf(kind, client, -1);
            int provider = SupportRules.ProviderOf(kind, client, 30);
            steady &= provider >= 0 && provider < SupportRules.Providers;
            seen[Math.Max(0, Math.Min(seen.Length - 1, provider))]++;
        }
        Check(windows && cycles, "support offers: every client shops for a provider fourteen days of each cycle of 120, the cycle counted from the window's first day, before the first day too");
        Check(steady && seen[0] > 0 && seen[1] > 0 && seen[2] > 0 && seen[3] > 0, "support offers: a client stays with one of the city's four providers through a cycle, and each of them has clients");
        bool levels = true;
        int premium = 0, basic = 0;
        for (int client = 1; client <= 300; client++)
        {
            int small = SupportRules.ClientLevel(0, client, 0), mid = SupportRules.ClientLevel(0, client, 1), large = SupportRules.ClientLevel(1, client, 2);
            levels &= small != SupportCatalogue.Premium && large != SupportCatalogue.Basic && mid >= 0 && mid < SupportCatalogue.Levels && small == SupportRules.ClientLevel(0, client, 0);
            premium += large == SupportCatalogue.Premium ? 1 : 0;
            basic += small == SupportCatalogue.Basic ? 1 : 0;
        }
        Check(levels && premium > 100 && premium < 200 && basic > 140 && basic < 220,
            "support offers: the larger the account the better the level it buys: a small client never premium, a large one never basic (" + premium + " and " + basic + " of 300)");
        // a rival's product that is no longer sold takes its contract with it; with the rivals' side off nothing is known to be gone
        var gone = new SupportFile();
        RivalProduct sold = null;
        for (int i = 0; i < world.Rivals.Count && sold == null; i++)
        {
            sold = SupportRules.BuysOutside(world.Rivals[i]) ? world.Rivals[i] : null;
        }
        FirmsFile ff = SupFirms(out _, out _, out _);
        SupportContract kept = SupRunning(gone, "s", 0, 10, SupportCatalogue.Basic, 1), ending = SupRunning(gone, "s", 0, 10, SupportCatalogue.Basic, 1);
        kept.Kind = ending.Kind = 1;
        kept.Client = sold != null ? sold.Id : -1;
        ending.Client = 999998;
        ending.Owed = 1234;
        var waitingOffer = new SupportContract { Id = gone.Next(), Place = "s", Kind = 1, Client = 999999, Stage = (int)SupportStage.Offered, Offered = 1, OfferEnd = 8, Volume = 10 };
        gone.Contracts.Add(waitingOffer);
        var team = new List<SupportProvider> { SupCompany("s", SupCrew(0)) };
        SupportRules.Day(gone, ff, null, team, 5, day);
        bool untouched = kept.Running && ending.Running && waitingOffer.Open && day.Bills.Count == 0;
        ending.Owed = 1234;
        SupportRules.Day(gone, ff, world, team, 6, day);
        bool note = false;
        for (int i = 0; i < day.Notes.Count; i++)
        {
            note |= day.Notes[i].Kind == SupportDay.NoteGone && day.Notes[i].Contract == ending.Id;
        }
        Check(sold != null && untouched && kept.Running && ending.Stage == (int)SupportStage.Ended && ending.End == 6 && ending.Owed == 0 && ending.Earned == 1234 && note
              && day.Bills.Count == 1 && day.Bills[0].Cents == 1234 && waitingOffer.Stage == (int)SupportStage.Lapsed && waitingOffer.OfferEnd == 6,
            "support offers: a rival's product that is no longer sold ends its contract with the days served paid, and its open offer goes; with the rivals' side off nothing is ended");
        // the records a firm keeps: the oldest of the ended go first, an offer and a contract at work never, and another firm's are left alone
        var many = new SupportFile();
        for (int i = 0; i < SupportCatalogue.RecordsMost + 5; i++)
        {
            many.Contracts.Add(new SupportContract { Id = many.Next(), Place = "s", Client = 100 + i, Stage = (int)SupportStage.Ended, End = i });
        }
        SupportContract open = new SupportContract { Id = many.Next(), Place = "s", Client = 900, Stage = (int)SupportStage.Offered, Offered = 400, OfferEnd = 407 };
        many.Contracts.Insert(0, open);
        SupportContract atWork = SupRunning(many, "s", 1, 5, SupportCatalogue.Basic, 399);
        many.Contracts.Remove(atWork);
        many.Contracts.Insert(1, atWork);
        many.Contracts.Add(new SupportContract { Id = many.Next(), Place = "held", Client = 901, Stage = (int)SupportStage.Ended });
        day.Begin(400);
        SupportRules.Offers(many, null, team, 400, day);
        int atFirm = 0, oldest = int.MaxValue;
        for (int i = 0; i < many.Contracts.Count; i++)
        {
            SupportContract c = many.Contracts[i];
            atFirm += c.Place == "s" ? 1 : 0;
            oldest = c.Place == "s" && c.Stage == (int)SupportStage.Ended ? Math.Min(oldest, c.End) : oldest;
        }
        Check(atFirm == SupportCatalogue.RecordsMost && oldest == 7 && many.Contracts.Contains(open) && many.Contracts.Contains(atWork) && many.Contracts[many.Contracts.Count - 1].Place == "held",
            "support offers: a firm keeps its last 48 records: the oldest ended go first, an offer and a contract at work never, and a firm not read today keeps all of its own");
    }

    // ---------------------------------------------------------------- the city's providers and the rivals' products

    private static void SupWorld()
    {
        Check(SupportRules.RivalChurn(SupportCatalogue.Basic, 1000) == 1000 && SupportRules.RivalChurn(SupportCatalogue.Standard, 1000) < 1000
              && SupportRules.RivalChurn(SupportCatalogue.Premium, 1000) == SupportCatalogue.RivalChurnLeast && SupportRules.RivalChurn(SupportCatalogue.Basic, 0) == SupportCatalogue.RivalChurnMost
              && SupportRules.RivalChurn(SupportCatalogue.Standard, 900) > SupportRules.RivalChurn(SupportCatalogue.Standard, 1000),
            "support rivals: bought support makes of a rival product's churn what it makes of the player's: nothing at basic service fully answered, less at a better level, more when tickets are left");
        bool bounded = true;
        for (int level = 0; level < SupportCatalogue.Levels; level++)
        {
            for (int cover = -100; cover <= 1100; cover += 50)
            {
                int mille = SupportRules.RivalChurn(level, cover);
                bounded &= mille >= SupportCatalogue.RivalChurnLeast && mille <= SupportCatalogue.RivalChurnMost;
            }
        }
        Check(bounded, "support rivals: whatever the level and the cover, a rival's churn moves between nine tenths and 115 hundredths of what it was");
        SectorFile world = SectorFresh(17);
        var f = new SupportFile();
        int buying = 0, large = 0;
        for (int i = 0; i < world.Rivals.Count; i++)
        {
            buying += SupportRules.BuysOutside(world.Rivals[i]) ? 1 : 0;
            large += world.Rivals[i].Customers >= SupportCatalogue.RivalLeast ? 1 : 0;
        }
        int counted = SupportRules.Rivals(f, world, 20);
        bool set = true;
        RivalProduct client = null;
        for (int i = 0; i < world.Rivals.Count; i++)
        {
            RivalProduct r = world.Rivals[i];
            bool buys = SupportRules.BuysOutside(r);
            int with = SupportRules.RivalChurn(SupportRules.ClientLevel(1, r.Id, SupportRules.RivalSize(r)), SupportCatalogue.RivalCover[SupportRules.ProviderOf(1, r.Id, 20)]);
            set &= r.SupportMille == (buys ? with : 1000);
            client = client == null && buys ? r : client;
        }
        Check(world.Rivals.Count >= 10 && counted == buying && buying >= 2 && buying < large && set && !SupportRules.BuysOutside(null),
            "support rivals: some of the rivals' products buy their support from outside (" + buying + " of " + large + " with the customers for it), each served by the city's provider it is with at its level");
        // one of them signs with the player's firm: it is answered as that firm answers it
        SupportContract mine = SupRunning(f, "s", 0, 10, SupportCatalogue.Premium, 1);
        mine.Kind = 1;
        mine.Client = client != null ? client.Id : -1;
        mine.Cover = 300;
        SupportRules.Rivals(f, world, 20);
        int badly = client != null ? client.SupportMille : 0;
        mine.Cover = 1000;
        SupportRules.Rivals(f, world, 20);
        Check(client != null && badly == SupportRules.RivalChurn(SupportCatalogue.Premium, 300) && client.SupportMille == SupportRules.RivalChurn(SupportCatalogue.Premium, 1000)
              && badly > client.SupportMille && SupportRules.RunningFor(f, 1, client.Id) == mine && SupportRules.RunningFor(f, 0, client.Id) == null,
            "support rivals: a rival's product under contract with the player's firm is answered as that firm answers it: well, it keeps its customers; badly, it loses them");
        // who holds the city's clients: every client is with one of the city's providers or with the player
        var companies = new int[SupportRules.Providers];
        var products = new int[SupportRules.Providers];
        int held = SupportRules.Held(f, world, 20, companies, products), sum = 0, cityClients = 0;
        for (int i = 0; i < SupportRules.Providers; i++)
        {
            sum += companies[i] + products[i];
        }
        for (int i = 0; i < MarketCatalogue.All.Length; i++)
        {
            CompanyDef def = MarketCatalogue.All[i];
            cityClients += SupportRules.CityClient(def) ? 1 : 0;
            bool provider = SupportRules.ProviderOfCompany(CompetitorRules.CompanyOfStock(def.Id)) >= 0;
            set &= !provider || !SupportRules.CityClient(def);
            set &= !SupportRules.CityClient(def) || (!def.Holding && !def.Pipeline && ClientFilter.Allows(def));
        }
        Check(held == 1 && sum + held == cityClients + buying && set && !SupportRules.CityClient(null),
            "support rivals: every company that buys support and every rival's product that does is with one of the city's four providers or with the player (" + sum + " and " + held
            + "), and no provider, holding or company not yet trading is a client");
        SupportRules.Calm(world);
        bool calm = true;
        for (int i = 0; i < world.Rivals.Count; i++)
        {
            calm &= world.Rivals[i].SupportMille == 1000;
        }
        SupportRules.Calm(null);
        Check(calm && SupportRules.Rivals(f, null, 20) == 0 && new RivalProduct().SupportMille == 1000, "support rivals: with the part stopped every rival's product churns as it did before it");
        // what it does to their day: well served they keep more customers than badly served, and it is never saved
        long well = SupWorldCustomers(SupportCatalogue.RivalChurnLeast, out string wellText), badlyServed = SupWorldCustomers(SupportCatalogue.RivalChurnMost, out string badText);
        long asEver = SupWorldCustomers(1000, out string plainText);
        Check(well > asEver && asEver > badlyServed, "support rivals: over a year the rivals' products keep more customers well served than badly (" + well + ", " + asEver + " and " + badlyServed + ")");
        SectorFile untouched = SectorFresh(23), marked = SectorFresh(23);
        for (int i = 0; i < marked.Rivals.Count; i++)
        {
            marked.Rivals[i].SupportMille = SupportCatalogue.RivalChurnMost;
        }
        Check(SectorStore.Write(untouched) == SectorStore.Write(marked) && wellText != badText && plainText.Length > 0,
            "support rivals: what their support does to them is worked out each day and never written into the save");
    }

    // A year of the rivals' own days with every product's support at one figure: their customers at the end.
    private static long SupWorldCustomers(int mille, out string text)
    {
        SectorFile world = SectorFresh(23);
        for (int day = 2; day <= 365; day++)
        {
            SectorRules.BeginDay(world, day, 1);
            SectorRules.Attract(world);
            for (int i = 0; i < world.Rivals.Count; i++)
            {
                world.Rivals[i].SupportMille = mille;
            }
            SectorRules.RivalDay(world, day, null);
        }
        long customers = 0;
        for (int i = 0; i < world.Rivals.Count; i++)
        {
            customers += world.Rivals[i].Customers;
        }
        text = SectorStore.Write(world);
        return customers;
    }

    // ---------------------------------------------------------------- the records put right, and a firm's move

    private static void SupMend()
    {
        FirmsFile ff = SupFirms(out Product people, out Product business, out Product enterprise);
        ff.Firms.Add(new Firm { Place = "held", Kind = (int)FirmKind.Support, Name = "Held", Seen = false });
        Check(SupportRules.IsSupportIn(null, "s") && SupportRules.IsSupportIn(ff, "s") && SupportRules.IsSupportIn(ff, "held") && !SupportRules.IsSupportIn(ff, "m")
              && !SupportRules.IsSupportIn(ff, "nowhere") && !SupportRules.IsSupportIn(ff, string.Empty),
            "support records: a place is a support company's while the firms' file says so, a firm that was not read today included; nothing is decided without the file");
        var f = new SupportFile();
        Product game = FirmsRules.NewProduct(ff, "m", ProductKind.Game, Segment.Consumer, 0, "Game"), old = SupProduct(ff, "m", Segment.Business, 10);
        game.Stage = 1;
        ff.Products.Add(game);
        old.Stage = 2;
        SupportRules.Rec(f, 99999, 1).Place = "s";                       // a product that is gone
        SupportRules.Rec(f, game.Id, 1).Place = "s";                     // a game
        SupportRules.Rec(f, old.Id, 1).Level = SupportCatalogue.Premium;   // withdrawn
        SupportRules.Rec(f, people.Id, 1).Place = "closed";              // handed to a firm that is no more, and nothing else said: the record goes
        SupportRec back = SupportRules.Rec(f, business.Id, 1);           // handed to a firm of another kind now, at a level: back to its maker's team at that level
        back.Place = "m";
        back.Level = SupportCatalogue.Standard;
        back.Sat = 640;
        SupportRec stays = SupportRules.Rec(f, enterprise.Id, 1);         // handed to a support company that was not read today: it stays
        stays.Place = "held";
        f.DeskAt("s", true).Policy = 2;
        f.DeskAt("held", true).Policy = 1;
        f.DeskAt("closed", true);
        SupRunning(f, "s", 1, 10, SupportCatalogue.Basic, 1);
        SupRunning(f, "held", 1, 10, SupportCatalogue.Basic, 1);
        SupRunning(f, "closed", 1, 10, SupportCatalogue.Basic, 1);
        SupRunning(f, "m", 1, 10, SupportCatalogue.Basic, 1);
        var went = new List<int>();
        int mended = SupportRules.Mend(f, ff, 30, went);
        Check(f.Recs.Count == 2 && f.RecOf(business.Id) == back && back.Place.Length == 0 && back.Level == SupportCatalogue.Standard && back.Since == 30 && back.Sat == 640
              && f.RecOf(enterprise.Id) == stays && stays.Place == "held" && went.Count == 2 && went.Contains(people.Id) && went.Contains(business.Id),
            "support records: a product that is gone, withdrawn or a game loses its record, one handed to a firm that is no support company any more goes back to its maker's team, "
            + "and one handed to a support company not read today stays handed");
        Check(f.Desks.Count == 2 && f.DeskAt("s", false) != null && f.DeskAt("held", false) != null && f.Contracts.Count == 2 && f.Contracts[0].Place == "s" && f.Contracts[1].Place == "held"
              && mended == 9 && SupportRules.Mend(f, ff, 31, went) == 0,
            "support records: the desk and the contracts of a firm that is no support company any more go with it, a firm not read today keeps its own, and a second pass finds nothing");
        var alone = new SupportFile();
        SupportRules.Rec(alone, 5, 1).Place = "x";
        alone.DeskAt("x", true);
        Check(SupportRules.Mend(alone, null, 1, null) == 0 && alone.Recs.Count == 1 && alone.Desks.Count == 1, "support records: without the firms' file nothing is taken out");
        var plain = new SupportRec { Product = 3 };
        Check(SupportRules.IsDefault(plain) && !SupportRules.IsDefault(new SupportRec { Level = 1 }) && !SupportRules.IsDefault(new SupportRec { Only = true })
              && !SupportRules.IsDefault(new SupportRec { Place = "s" }) && !SupportRules.IsDefault(new SupportRec { Sat = 200 }) && SupportRules.Rec(alone, 5, 9) == alone.RecOf(5) && SupportRules.Rec(alone, 6, 9).Since == 9 && alone.Recs.Count == 2,
            "support records: a record that says nothing a product has not by default is no record, and a product has one record");
    }

    private static void SupMove()
    {
        var f = new SupportFile();
        f.DeskAt("old", true).Policy = 2;
        SupRunning(f, "old", 1, 10, SupportCatalogue.Basic, 1);
        SupportRules.Rec(f, 4, 1).Place = "old";
        SupportRules.Rec(f, 5, 1).Place = "other";
        var n = new MoveCount();
        MoveRules.Support(f, "old", "new", true, false, ref n);
        Check(f.DeskAt("new", false) != null && f.DeskAt("new", false).Policy == 2 && f.DeskAt("old", false) == null && f.Contracts[0].Place == "new" && f.RecOf(4).Place == "new"
              && f.RecOf(5).Place == "other" && n.Supports == 3 && n.Dropped == 0 && n.Total == 3,
            "support move: a support company's desk, its contracts and the products handed to it follow it to its new building");
        // the new building held another support company, which the move replaced: its desk and contracts go and its products are back with their makers
        var g = new SupportFile();
        g.DeskAt("old", true).Policy = 1;
        g.DeskAt("new", true).Policy = 2;
        SupRunning(g, "new", 1, 10, SupportCatalogue.Basic, 1);
        SupportRules.Rec(g, 7, 1).Place = "new";
        SupportRules.Rec(g, 8, 1).Place = "old";
        var m = new MoveCount();
        MoveRules.Support(g, "old", "new", true, true, ref m);
        Check(g.Desks.Count == 1 && g.DeskAt("new", false).Policy == 1 && g.Contracts.Count == 0 && g.RecOf(7).Place.Length == 0 && g.RecOf(8).Place == "new" && m.Dropped == 2
              && m.Supports == 2, "support move: a firm the move replaced loses its desk and its contracts, and the products it answered for are back with their makers' teams");
        var none = new MoveCount();
        MoveRules.Support(null, "old", "new", true, false, ref none);
        MoveRules.Support(g, "nowhere", "elsewhere", true, false, ref none);
        Check(none.Total == 0 && none.Dropped == 0 && (MoveRules.PartsAll & MoveRules.PartSupport) != 0, "support move: a firm with nothing of the part moves nothing, and the part is one of a move's");
    }

    // ---------------------------------------------------------------- the save

    private static string SupAllFields(SupportFile f)
    {
        var t = new StringBuilder();
        t.Append(f.Seed).Append(',').Append(f.LastDay).Append(',').Append(f.NextId).Append('/');
        foreach (SupportRec r in f.Recs)
        {
            t.Append(r.Product).Append(',').Append(r.Place).Append(',').Append(r.Level).Append(',').Append(r.Only).Append(',').Append(r.Sat).Append(',').Append(r.Since).Append(',')
                .Append(r.Cover).Append(',').Append(r.Told).Append('/');
        }
        foreach (SupportDesk d in f.Desks)
        {
            t.Append(d.Place).Append(',').Append(d.Policy).Append(',').Append(d.Mode).Append(',').Append(d.ModeUntil).Append(',').Append(d.Reviewed).Append(',').Append(d.In30).Append(':')
                .Append(string.Join(".", d.InDays)).Append('/');
        }
        foreach (SupportContract c in f.Contracts)
        {
            t.Append(c.Id).Append(',').Append(c.Place).Append(',').Append(c.Kind).Append(',').Append(c.Client).Append(',').Append(c.Name).Append(',').Append(c.Segment).Append(',')
                .Append(c.Size).Append(',').Append(c.Customers).Append(',').Append(c.Volume).Append(',').Append(c.Level).Append(',').Append(c.Stage).Append(',').Append(c.Offered).Append(',')
                .Append(c.OfferEnd).Append(',').Append(c.Start).Append(',').Append(c.End).Append(',').Append(c.Months).Append(',').Append(c.Fee).Append(',').Append(c.Owed).Append(',')
                .Append(c.LastBill).Append(',').Append(c.Missed).Append(',').Append(c.Told).Append(',').Append(c.LostTo).Append(',').Append(c.Earned).Append(',').Append(c.Cover).Append('/');
        }
        return t.ToString();
    }

    private static SupportFile SupSaved()
    {
        var f = new SupportFile { Seed = 4711, LastDay = 321, NextId = 40 };
        for (int i = 1; i <= 3; i++)
        {
            f.Recs.Add(new SupportRec { Product = 10 + i, Place = i == 2 ? string.Empty : "Main Street~" + i, Level = i % 3, Only = i == 2, Sat = 500 + 7 * i, Since = 100 + i, Cover = 900 - i, Told = i == 3 });
            SupportDesk d = f.DeskAt("Main Street~" + i, true);
            d.Policy = i % 3;
            d.Mode = (i + 1) % 3;
            d.ModeUntil = 300 + i;
            d.Reviewed = 290 + i;
            for (int k = 0; k < d.InDays.Length; k++)
            {
                d.InDays[k] = 1000L * i + k;
                d.In30 += d.InDays[k];
            }
            f.Contracts.Add(new SupportContract
            {
                Id = 30 + i, Place = "Main Street~" + i, Kind = i % 2, Client = 100 + i, Name = "Client " + i, Segment = i % 3, Size = (i + 1) % 3, Customers = 5000 * i, Volume = 20 * i,
                Level = (i + 2) % 3, Stage = i + 1, Offered = 200 + i, OfferEnd = 207 + i, Start = 210 + i, End = 570 + i, Months = 6 * i, Fee = 12345678901L + i, Owed = 5000000000L + i,
                LastBill = 300 + i, Missed = i, Told = i, LostTo = i - 2, Earned = 98765432101L + i, Cover = 700 + i
            });
        }
        return f;
    }

    private static void SupSave()
    {
        SupportFile f = SupSaved();
        string text = SupportStore.Write(f);
        SupportFile back = SupportStore.Read(text, out int version);
        Check(version == SupportStore.Version && SupAllFields(back) == SupAllFields(f) && SupportStore.Write(back) == text && back.Recs.Count == 3 && back.Desks.Count == 3 && back.Contracts.Count == 3,
            "support save: every field of every record round-trips, and the file writes the same text again");
        // a save from before has no line: the part starts empty; a line that cannot be read is kept as it was
        var none = new Dictionary<string, string>();
        var junk = new Dictionary<string, string> { { SupportStore.Key, "this is not a line" } };
        var data = new Dictionary<string, string> { { SupportStore.Key, text } };
        SupportFile loadedNone = SupportStore.Load(none, out _), loadedJunk = SupportStore.Load(junk, out _), loaded = SupportStore.Load(data, out int v2);
        Check(loadedNone == null && loadedJunk == null && SaveLines.IsKept(junk, SupportStore.Key) && junk[SupportStore.Key] == "this is not a line" && loaded != null
              && loaded.Contracts.Count == 3 && v2 == SupportStore.Version && !SaveLines.IsKept(data, SupportStore.Key) && SupportStore.Load(null, out _) == null,
            "support save: a save from before the part loads nothing, a line that cannot be read is kept as it was, and a good one loads whole");
        var newer = new Dictionary<string, string> { { SupportStore.Key, "v=9" + text.Substring(text.IndexOf('~')) } };
        string said = string.Empty;
        SaveLines.Later = (k, w) => said = k;
        SupportFile n = SupportStore.Load(newer, out int nv);
        SaveLines.Later = null;
        Check(n != null && nv == 9 && said == SupportStore.Key && n.Contracts.Count == 3 && newer[SupportStore.Key].StartsWith("v=9", StringComparison.Ordinal),
            "support save: a line of a newer version is read as far as it can be, said once, and left as it was written");
        // a record cut off in its last fields reads with their defaults, and what came before is as written
        int cut = text.LastIndexOf('|');
        string shortened = text.Substring(0, text.Length - (text.Length - text.LastIndexOf(';')) / 2);
        SupportFile partial = SupportStore.Read(shortened, out _);
        SupportContract last = partial.Contracts.Count > 0 ? partial.Contracts[partial.Contracts.Count - 1] : null;
        Check(cut > 0 && partial.Contracts.Count == 3 && last != null && last.Id == 33 && last.Place == "Main Street~3" && last.Client == 103 && last.Cover == 1000 && last.LostTo == -1
              && partial.Recs.Count == 3 && partial.Desks.Count == 3,
            "support save: a record cut off in its last fields loads with their defaults, and everything before it as written");
        // an older line: the header and the products alone, with fewer fields
        SupportFile older = SupportStore.Read("v=1~h:5|12~r:21|Main Street%7E4|2", out _);
        Check(older.Seed == 5 && older.LastDay == 12 && older.NextId == 1 && older.Recs.Count == 1 && older.Recs[0].Product == 21 && older.Recs[0].Place == "Main Street~4"
              && older.Recs[0].Level == 2 && !older.Recs[0].Only && older.Recs[0].Sat == SupportCatalogue.SatStart && older.Recs[0].Cover == 1000 && older.Desks.Count == 0
              && older.Contracts.Count == 0, "support save: a line with fewer parts and fields reads with the defaults for the rest");
        // hostile and damaged values: a name with the separators in it, numbers out of range, a product twice, a ring that disagrees with its total
        var hostile = new SupportFile { Seed = 1 };
        hostile.Contracts.Add(new SupportContract { Id = 1, Place = "a~1", Name = "A~B;C|D", Level = 9, Stage = 99, Segment = -4, Size = 7, Kind = 5, Months = -3, Fee = -10, LostTo = 50, Cover = 5000 });
        hostile.Recs.Add(new SupportRec { Product = 4, Level = -2, Sat = 9999, Cover = -5 });
        hostile.Recs.Add(new SupportRec { Product = 4, Level = 1 });
        hostile.Recs.Add(new SupportRec { Product = 0, Level = 1 });
        SupportDesk bad = hostile.DeskAt("a~1", true);
        bad.Policy = 12;
        bad.Mode = -1;
        bad.In30 = 999999;
        bad.InDays[3] = 40;
        bad.InDays[4] = -70;
        SupportFile clean = SupportStore.Read(SupportStore.Write(hostile), out _);
        SupportContract hc = clean.Contracts.Count == 1 ? clean.Contracts[0] : new SupportContract();
        Check(clean.Contracts.Count == 1 && hc.Place == "a~1" && hc.Name == "A B C D" && hc.Level == SupportCatalogue.Premium && hc.Stage == (int)SupportStage.Count - 1 && hc.Segment == 0
              && hc.Size == 2 && hc.Kind == 1 && hc.Months == 1 && hc.Fee == 0 && hc.LostTo == SupportRules.Providers - 1 && hc.Cover == 1000 && clean.NextId == 2,
            "support save: a name with the separators in it is cleaned, and numbers out of range are brought into the ranges the rules index by");
        Check(clean.Recs.Count == 1 && clean.Recs[0].Level == 0 && clean.Recs[0].Sat == 1000 && clean.Recs[0].Cover == 0 && clean.Desks.Count == 1 && clean.Desks[0].Policy == SupportCatalogue.Policies - 1
              && clean.Desks[0].Mode == 0 && clean.Desks[0].In30 == 40 && clean.Desks[0].InDays[4] == 0,
            "support save: a product is read once, a record without a product is dropped, and a desk's thirty days are the sum of the days as read");
        var crowded = new SupportFile();
        for (int i = 0; i < SupportCatalogue.RecordsMost * 2 + 20; i++)
        {
            crowded.Contracts.Add(new SupportContract { Id = i + 1, Place = "a~1", Client = i });
        }
        SupportFile capped = SupportStore.Read(SupportStore.Write(crowded), out _);
        Check(capped.Contracts.Count == SupportCatalogue.RecordsMost * 2 && capped.NextId == SupportCatalogue.RecordsMost * 2 + 1,
            "support save: a damaged line's contracts are read up to twice what a firm keeps, and the next number is past the largest read");
        // the rules run on whatever was read: a day on the hostile file throws nothing
        bool ran = true;
        try
        {
            FirmsFile ff = SupFirms(out _, out _, out _);
            var day = new SupportDay();
            clean.Contracts[0].Stage = (int)SupportStage.Active;
            SupportRules.Day(clean, ff, SectorFresh(3), new List<SupportProvider> { SupCompany("a~1", SupCrew(3, 1, 1, 1)), SupMaker("m", SupCrew(2)) }, 5, day);
            SupportRules.Mend(clean, ff, 5, null);
        }
        catch (Exception)
        {
            ran = false;
        }
        Check(ran, "support save: a day and a mending on a file read from a damaged line throw nothing");
    }

    // ---------------------------------------------------------------- the books

    private const string SupFeeKey = "reallife_transaction_tech_support_fee", SupRechargeKey = "reallife_transaction_tech_support_recharge", SupChargeKey = "reallife_transaction_tech_support_charge";
    private const string SupFeeRow = "reallife_books_tech_support", SupRechargeRow = "reallife_books_tech_support_recharge";

    private static void SupBooks()
    {
        Check(BizLines.Of(SupFeeKey) == BizLine.Cost && BizLines.Of(SupRechargeKey) == BizLine.Cost && BizLines.Of(SupChargeKey) == BizLine.Takings
              && Array.IndexOf(BizLines.TakingsKeys, SupFeeKey) < 0 && Array.IndexOf(BizLines.TakingsKeys, SupRechargeKey) < 0,
            "support books: the fee a maker pays its own support company and the same money received are costs' rows, never takings; the customers' charge is takings");
        Check(BizLines.Credit(SupRechargeRow) && !BizLines.Credit(SupFeeRow) && !BizLines.Credit(BizLines.RunningRow) && !BizLines.Credit(null) && BizLines.CreditRows.Length == 1,
            "support books: the support company's row is the one row that may stand as a credit");
        Check(BizLines.RowAmount(SupFeeRow, 500f) == 500f && BizLines.RowAmount(SupRechargeRow, -500f) == -500f && BizLines.RowAmount(SupFeeRow, 500f) + BizLines.RowAmount(SupRechargeRow, -500f) == 0f
              && BizLines.RowAmount(SupFeeRow, -500f) == 0f && BizLines.RowAmount(BizLines.RunningRow, -20f) == 0f && BizLines.RowAmount(SupRechargeRow, 0f) == 0f
              && BizLines.RowAmount(SupRechargeRow, 70f) == 70f,
            "support books: in the statements the fee stands as a cost at the maker and the same sum as a credit at the support company, so the group's rows net to nothing; "
            + "no other row stands under nothing");
        string game = ModSource(@"Tech\Support\SupportGame.cs"), firms = ModSource(@"Tech\Firms\FirmsGame.cs"), books = ModSource(@"Economy\GameBooks.cs");
        Check(game.Contains("FeeKey = \"" + SupFeeKey + "\"") && game.Contains("RechargeKey = \"" + SupRechargeKey + "\"") && game.Contains("ChargeKey = \"" + SupChargeKey + "\"")
              && game.Contains("FeeRow = \"" + SupFeeRow + "\"") && game.Contains("RechargeRow = \"" + SupRechargeRow + "\"")
              && game.Contains("public static bool IsTakings(string type) => type == ChargeKey;")
              && game.Contains("public static string RowOf(string type) => type == FeeKey ? FeeRow : type == RechargeKey ? RechargeRow : null;"),
            "support books: the game side books under the keys and the rows the table holds, and the charge alone is takings");
        string pay = MemberText(game, "public static bool Pay("), recharge = MemberText(game, "public static bool Recharge("), charge = MemberText(game, "public static bool Charge(");
        Check(pay.Contains("BizBooks.Book(-cents / 100f, Info(FeeKey, providerName), day, maker.Address, true)") && recharge.Contains("BizBooks.Book(cents / 100f, Info(RechargeKey, makerName), day, provider.Address, true)")
              && charge.Contains("BizBooks.Book(cents / 100f, Info(ChargeKey, makerName), day, maker.Address, true)") && !game.Contains("taxDeductible") && Occurs(game, "BizBooks.Book(") == 3,
            "support books: the fee is money out at the maker's business and the same sum in at the support company's, each dated, and the charge is money in at the maker's");
        Check(firms.Contains("|| SupportGame.IsTakings(type);") && firms.Contains(": SupportGame.RowOf(type);") && Occurs(books, "BizLines.RowAmount(") == 2,
            "support books: the firms' statements read the takings and the rows of the support part, and the statement's rows stand by the table's rule");
        string director = ModSource(@"Tech\Support\TechDirector.Support.cs"), begin = MemberText(director, "private void SupportBegin(int day)");
        int paid = begin.IndexOf("!SupportGame.Pay(cents, maker.Reg, provider.File.Name, dated)", StringComparison.Ordinal), counted = begin.IndexOf("_supPaid += cents;", StringComparison.Ordinal),
            back = begin.IndexOf("SupportGame.Recharge(cents, provider.Reg, maker.File.Name, dated)", StringComparison.Ordinal), same = begin.IndexOf("_supBack += cents;", StringComparison.Ordinal);
        Check(paid > 0 && counted > paid && back > counted && same > back && begin.Contains("long cents = Level(sum.Cents);") && begin.Contains("int dated = day - 1;")
              && begin.Contains("(_supPaid == _supBack ? \"PASS\" : \"FAIL\")") && begin.Contains("\"Tech check (support, day \""),
            "support books: each pair of firms settles one sum a day, the same cents each way and dated the day that ended, and the day's line says PASS when what was paid is what was received");
        Check(begin.Contains("maker.Booked += cents;") && begin.Contains("provider.Today += cents;") && !begin.Contains("provider.Booked +=") && !begin.Contains("provider.Today += Level(sum")
              && begin.Contains("SupportRules.RollIn(_support.DeskAt(_supProviders[i].Place, true), day, billed);") && !director.Contains("Revenue30 +="),
            "support books: the customers' charge and an outside client's bill are the firms' takings, and what a support company bills the player's own firms is kept for its page, never in its revenue");
    }

    // ---------------------------------------------------------------- the roles, the desk and the staff table

    // A support person's time counts as a builder's does: by the hours worked, the owner's at a desk too, and a full working day as one person.
    private static void SupHours()
    {
        RoleDef agent = TalentCatalogue.Role(TalentCatalogue.SupportAgent), lead = TalentCatalogue.Role(TalentCatalogue.SupportLead), fixer = TalentCatalogue.Role(TalentCatalogue.SupportEngineer),
            manager = TalentCatalogue.Role(TalentCatalogue.AccountManager);
        long whole = SupportRules.Capacity(SupWorked(480, agent), SupportCatalogue.ModeSteady);
        Crew eight = SupWorked(60, agent, agent, agent, agent, agent, agent, agent, agent);
        Check(whole == FirmsCatalogue.TicketsPerPerson * 1000L && SupportRules.Capacity(SupWorked(240, agent), SupportCatalogue.ModeSteady) == whole / 2
              && SupportRules.Capacity(SupWorked(60, agent), SupportCatalogue.ModeSteady) == whole / 8 && SupportRules.Capacity(eight, SupportCatalogue.ModeSteady) == whole
              && SupportRules.Capacity(SupWorked(720, agent), SupportCatalogue.ModeSteady) == whole * 3 / 2 && SupportRules.Capacity(SupWorked(0, agent), SupportCatalogue.ModeSteady) == 0,
            "support hours: an agent answers for the hours worked: half a shift half as many tickets, an hour an eighth, eight people for an hour what one answers in a day, twelve hours one and a half");
        Crew halfLead = SupWorked(480, agent, agent, agent, agent, agent, agent, agent, agent);
        halfLead.LeadDays = 500;
        Crew team = SupWorked(240, agent, lead, fixer, manager);
        Check(SupportRules.Capacity(halfLead, SupportCatalogue.ModeSteady) == whole * 8 + whole * 4 * SupportCatalogue.LeadLift / 1000 && team.AgentDays == 500 && team.LeadDays == 500
              && team.FixerDays == 500 && team.ManagerDays == 500 && team.SupportDays == 1500 && SupportRules.Cut(SupWorked(240, fixer, fixer), false) == SupportCatalogue.FixerCutEach,
            "support hours: a team lead there half the day coaches half as many agents, and an engineer's fixes and an account manager's accounts go by their hours too");
        // the owner at a desk of their own: by the minute, so a minute sat down is next to nothing and no longer an agent's day
        OwnerStanding owner = Owner(TalentCatalogue.ItSupport, TalentCatalogue.Mid, 60, 60, 60);
        Crew minute = SupOwner(owner, 1), hour = SupOwner(owner, 60), day = SupOwner(owner, 480);
        Check(minute.AgentDays > 0 && SupportRules.Capacity(minute, SupportCatalogue.ModeSteady) < 100 && hour.AgentDays == 125 && day.AgentDays == 1000 && day.SupportDays == 1000,
            "support hours: the owner's own time at a desk counts by the minute as their people's does, so a minute answers no ticket and a full day an agent's");
        // a maker's own people: the same time against what its product needs
        long full = SupLostDays(10000), part = SupLostDays(1250), none = SupLostDays(0), same = SupLost(default(Handled), 10);
        Check(full == same && part > full && none >= part, "support hours: a maker whose ten support people worked one hour each answers an eighth of what they would in a day, and loses customers for the rest ("
                                                          + full + " lost with whole days, " + part + " with an hour each, " + none + " with nobody)");
        // with whole days every figure is what it was when people were counted one by one
        bool alike = true;
        for (int a = 0; a <= 40; a++)
        {
            for (int l = 0; l <= 5; l++)
            {
                Crew c = SupCrew(a, l, a / 3);
                long milli = (a * 1000L + Math.Min(a, l * SupportCatalogue.AgentsPerLead) * (long)SupportCatalogue.LeadLift) * FirmsCatalogue.TicketsPerPerson;
                alike &= SupportRules.Capacity(c, SupportCatalogue.ModeSteady) == milli
                         && SupportRules.Cut(c, false) == Math.Min(SupportCatalogue.FixerCutMost, a / 3 * SupportCatalogue.FixerCutEach)
                         && SupportRules.Cut(c, true) == Math.Min(SupportCatalogue.FixerCutMost, a / 3 * SupportCatalogue.FixerCutEach * SupportCatalogue.RootsBoost / 1000);
            }
        }
        Check(alike, "support hours: with whole working days a team answers just what it did when its people were counted one by one");
        Check(FirmsRules.PeopleText(0) == "0" && FirmsRules.PeopleText(4000) == "4" && FirmsRules.PeopleText(4500) == "4.5" && FirmsRules.PeopleText(125) == "0.1" && FirmsRules.PeopleText(2) == "0.1"
              && FirmsRules.PeopleText(999) == "0.9" && FirmsRules.PeopleText(12340) == "12.3", "support hours: a page writes the time in people, whole or to a tenth, and never nothing for somebody who worked");
        // the plan: part of a person short is one person to take on, and only whole people are spare
        SupportPlan plan = SupportRules.Plan(new Crew { AgentDays = 2500, SupportDays = 2500 }, null, 0), over = SupportRules.Plan(new Crew { AgentDays = 5500, SupportDays = 5500 }, null, 0);
        Check(plan.Need[SupportCraft.Agent] == 4 && plan.More(SupportCraft.Agent) == 2 && plan.Spare(SupportCraft.Agent) == 0 && over.More(SupportCraft.Agent) == 0 && over.Spare(SupportCraft.Agent) == 1,
            "support hours: the team plan asks for whole people where part of one is missing, and calls only whole people spare");
    }

    // A crew of support people who each worked so many minutes yesterday, joined as the firm's own people are.
    private static Crew SupWorked(int minutes, params RoleDef[] roles)
    {
        var c = new Crew();
        int seniors = 0;
        long faults = 0;
        foreach (RoleDef r in roles)
        {
            FirmsRules.Join(ref c, r, 0, minutes, false, 100, ref seniors, ref faults);
        }
        return c;
    }

    // The owner's crew for their minutes at a desk, joined to a firm with nobody else.
    private static Crew SupOwner(OwnerStanding owner, int minutes)
    {
        Crew own = new Crew(), c = new Crew();
        int seniors = 0;
        long faults = 0;
        OwnDeskRules.Join(ref own, owner, minutes, 4, ref seniors, ref faults);
        OwnDeskRules.Add(ref c, in own);
        return c;
    }

    // What a product loses in a quarter with so much of its maker's support people's time a day (thousandths of full days).
    private static long SupLostDays(int days)
    {
        var f = new FirmsFile { Seed = 5 };
        var firm = new Firm { Place = "p", Reputation = 500 };
        Product p = Saas(f, Segment.Business, 10, 50000);
        long lost = 0;
        for (int d = 1; d <= 90; d++)
        {
            lost += FirmsRules.Sell(f, firm, p, Team(16), days, 100 + d, 1, 1000).Lost;
        }
        return lost;
    }

    private static void SupRoles()
    {
        RoleDef agent = TalentCatalogue.Role(TalentCatalogue.SupportAgent), lead = TalentCatalogue.Role(TalentCatalogue.SupportLead), fixer = TalentCatalogue.Role(TalentCatalogue.SupportEngineer),
            manager = TalentCatalogue.Role(TalentCatalogue.AccountManager), engineer = TalentCatalogue.Role(TalentCatalogue.SoftwareEngineer);
        Check(TalentCatalogue.RoleCount == 40 && agent.Id == 37 && lead.Id == 38 && fixer.Id == 39 && agent.Key == "support_agent" && lead.Key == "support_team_lead" && fixer.Key == "support_engineer"
              && agent.Family == Family.Support && lead.Family == Family.Support && fixer.Family == Family.Support && agent.InGame && lead.InGame && fixer.InGame
              && agent.GameSkill == TalentCatalogue.CustomerService && fixer.GameSkill == TalentCatalogue.Programmer && agent.Pay < lead.Pay && lead.Pay <= fixer.Pay,
            "support roles: the support agent, the team lead and the support engineer are roles 37 to 39, hired under the game's customer service and programming skills");
        bool works = true;
        for (int i = 0; i < TalentCatalogue.RoleCount; i++)
        {
            RoleDef r = TalentCatalogue.Role(i);
            works &= FirmsRules.WorksFor(r, FirmKind.Support) == (r.Family == Family.Support || r.Id == TalentCatalogue.AccountManager);
        }
        Check(works && FirmsRules.WorksFor(agent, FirmKind.Support) && FirmsRules.WorksFor(manager, FirmKind.Support) && !FirmsRules.WorksFor(engineer, FirmKind.Support)
              && !FirmsRules.WorksFor(null, FirmKind.Support), "support roles: a support company's day is made by the people who answer customers and by account managers, and by nobody else");
        var wanted = new int[8];
        int count = FirmsRules.Wanted((int)FirmKind.Support, wanted);
        Check(count == 3 && wanted[0] == TalentCatalogue.SupportAgent && wanted[1] == TalentCatalogue.SupportEngineer && wanted[2] == TalentCatalogue.AccountManager,
            "support roles: a newcomer at a support company is made an agent, a support engineer or an account manager by their skill");
        var crew = new Crew();
        int seniors = 0;
        long faults = 0;
        FirmsRules.Join(ref crew, agent, 10, 480, false, 100, ref seniors, ref faults);
        FirmsRules.Join(ref crew, TalentCatalogue.Role(TalentCatalogue.ItSupport), 10, 480, false, 100, ref seniors, ref faults);
        FirmsRules.Join(ref crew, TalentCatalogue.Role(TalentCatalogue.CustomerSuccess), 10, 480, false, 100, ref seniors, ref faults);
        FirmsRules.Join(ref crew, lead, 10, 480, false, 100, ref seniors, ref faults);
        FirmsRules.Join(ref crew, fixer, 10, 480, false, 100, ref seniors, ref faults);
        FirmsRules.Join(ref crew, manager, 10, 480, false, 100, ref seniors, ref faults);
        FirmsRules.Join(ref crew, agent, 10, 0, false, 100, ref seniors, ref faults);     // did not work yesterday
        FirmsRules.Join(ref crew, manager, 10, 0, false, 100, ref seniors, ref faults);
        Check(crew.AgentDays == 3000 && crew.LeadDays == 1000 && crew.FixerDays == 1000 && crew.ManagerDays == 1000 && crew.SupportDays == 5000 && crew.Engineering == 0,
            "support roles: the people who worked yesterday are counted by what they do: agents (IT support and customer success too), team leads, support engineers and account managers");
        string[] primary = SeatRules.PrimaryOf((int)FirmKind.Support);
        Check(primary.Length == 2 && primary[0] == TalentCatalogue.CustomerService && primary[1] == TalentCatalogue.Programmer && SeatRules.Seats((int)FirmKind.Support, agent.GameSkill)
              && SeatRules.Seats((int)FirmKind.Support, fixer.GameSkill) && !SeatRules.Seats((int)FirmKind.Support, TalentCatalogue.GraphicDesigner),
            "support roles: a support company hires under customer service and programming, and those hires are given a desk and shifts");
        // the owner at a desk of their own support company: IT support as an agent, a seller once they are an account manager, and nobody whose work would add nothing
        string type = ProCatalogue.SupportType;
        Profession it = ProCatalogue.All[ProCatalogue.ItSupport], sales = ProCatalogue.All[ProCatalogue.Sales], developer = ProCatalogue.All[ProCatalogue.Developer];
        var list = new List<int>();
        OwnRules.FirmProfessions(type, list);
        Check(type == "reallife:businesstype_supportcompany" && Array.IndexOf(ProCatalogue.TechSector, type) >= 0 && OwnRules.DeskRank(it, 0, type) == 0 && OwnRules.DeskRank(it, 2, type) == 1
              && OwnRules.DeskRank(sales, 1, type) == -1 && OwnRules.DeskRank(sales, 2, type) == 2 && OwnRules.DeskRank(sales, 4, type) == 2 && OwnRules.DeskRank(developer, 0, type) == -1
              && OwnRules.DeskRank(developer, developer.Ranks.Length - 1, type) == -1 && OwnRules.DeskRank(null, 0, type) == -1 && OwnRules.DeskRank(it, 9, type) == -1
              && list.Count == 2 && list.Contains(ProCatalogue.ItSupport) && list.Contains(ProCatalogue.Sales),
            "support roles: at a desk of their own support company the owner works as IT support (an agent) or, a seller, as an account manager; an engineer's work would add nothing there");
        StaffPlace place = null;
        foreach (StaffPlace p in StaffTable.Places)
        {
            place = p.Id == "support_company" ? p : place;
        }
        bool lines = place != null && place.Lines.Length == 4 && place.Lines[0].Need == StaffNeed.Required && place.Lines[0].Roles.Length == 3 && place.Lines[1].Need == StaffNeed.Optional
                     && place.Lines[2].Need == StaffNeed.Optional && place.Lines[3].Need == StaffNeed.Optional && place.Also.Length == 3;
        Check(lines, "support roles: the staff table has the support company: agents needed, and team leads, support engineers and account managers who add to it");
        Check(CompetitorRules.InCity((int)FirmKind.Support) && CompetitorRules.Competes((int)FirmKind.Support, (int)FirmKind.Support)
              && !CompetitorRules.Competes((int)FirmKind.Support, (int)FirmKind.Software) && !CompetitorRules.Competes((int)FirmKind.Consultancy, (int)FirmKind.Support)
              && CompetitorRules.CompanyCompetes((int)FirmKind.Support, 1) && !CompetitorRules.CompanyCompetes((int)FirmKind.Support, 0)
              && !CompetitorRules.StartupCompetes((int)FirmKind.Support, 0),
            "support roles: a support company competes with support companies and the city's four providers alone");
    }

    // ---------------------------------------------------------------- the day's cost

    private static void SupCost()
    {
        // a large group: six support companies and six makers with a level of their own, sixty products and sixty contracts
        var ff = new FirmsFile { Seed = 9 };
        var f = new SupportFile { Seed = 9 };
        var providers = new List<SupportProvider>();
        for (int i = 0; i < 6; i++)
        {
            ff.Firms.Add(new Firm { Place = "s" + i, Kind = (int)FirmKind.Support, Seen = true });
            ff.Firms.Add(new Firm { Place = "m" + i, Kind = (int)FirmKind.Software, Seen = true });
            providers.Add(SupCompany("s" + i, SupCrew(30, 4, 6, 8)));
            providers.Add(SupMaker("m" + i, SupCrew(4, 0, 0, 1)));
            f.DeskAt("s" + i, true).Policy = i % 3;
            for (int k = 0; k < 10; k++)
            {
                Product p = SupProduct(ff, "m" + i, (Segment)(k % 3), 2000 + 700 * k);
                if (k < 8)
                {
                    SupportRec r = SupportRules.Rec(f, p.Id, 1);
                    r.Place = k < 6 ? "s" + (i + k) % 6 : string.Empty;
                    r.Level = k % 3;
                    r.Only = k == 5;
                    if (SupportRules.IsDefault(r))
                    {
                        r.Level = SupportCatalogue.Standard;
                    }
                }
                SupRunning(f, "s" + i, k % 3, 20 + 5 * k, k % 3, 1, 24);
            }
        }
        SectorFile world = SectorFresh(5);
        var day = new SupportDay();
        var went = new List<int>(4);
        for (int d = 2; d < 42; d++)
        {
            SupCostDay(f, ff, world, providers, went, d, day);   // the pools, the lists and the code are made once, a month's bills among them
        }
        SupCostDays(f, ff, world, providers, went, day, out double ms, out long bytes);
        Console.WriteLine("  Support companies: a day of six support companies, 48 products at a level and 60 contracts takes " + ms.ToString("0.000") + " ms; a hundred days allocate "
                          + bytes + " bytes");
        Check(ms < 2.0, "support cost: the whole day of a large group's support takes " + ms.ToString("0.000") + " ms (wanted: under 2 ms at midnight, where the firms' day runs)");
        Check(bytes < 1024, "support cost: a day of the pools, the rivals' side and the mending allocates nothing (" + bytes + " bytes in 100 days)");
        Check(day.Handled.Count == 48 && day.Fees.Count > 0 && day.Charges.Count > 0 && day.Pools.Count == 12, "support cost: and it is the whole group's day that was measured ("
                                                                                                           + day.Handled.Count + " products answered at " + day.Pools.Count + " firms)");
    }

    // A day as the director runs it, the offers aside (an offer made is a record made, a few times a month): the mending, the pools and the rivals' side.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SupCostDay(SupportFile f, FirmsFile ff, SectorFile world, List<SupportProvider> providers, List<int> went, int d, SupportDay day)
    {
        went.Clear();
        SupportRules.Mend(f, ff, d, went);
        day.Begin(d);
        SupportRules.Run(f, ff, providers, d, day, false);
        SupportRules.Rivals(f, world, d);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SupCostDays(SupportFile f, FirmsFile ff, SectorFile world, List<SupportProvider> providers, List<int> went, SupportDay day, out double ms, out long bytes)
    {
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        for (int d = 42; d < 142; d++)
        {
            SupCostDay(f, ff, world, providers, went, d, day);
        }
        ms = watch.Elapsed.TotalMilliseconds / 100.0;
        bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
    }
}

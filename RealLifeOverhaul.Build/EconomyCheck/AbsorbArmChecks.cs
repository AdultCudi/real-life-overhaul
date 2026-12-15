using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Construction;

// The second part of buying a rival builder (Scripts/Construction: AbsorbRules, ConstructionDirector.Arm, .AbsorbNpc and .AbsorbTests, the arm page at a firm's desk, the quotes and the
// projects' pages on both interfaces, the tenders' note): a project or a contract given to a firm of the player's at cost, its floors reaching a taller tender, the builders buying each
// other, the save's records of the talks and of a project built by a firm, then the sources, the texts and the docs.
internal static partial class Program
{
    private static void AbsorbArm()
    {
        AbsorbArmPriceChecks();
        AbsorbArmMoneyChecks();
        AbsorbNpcChecks();
        AbsorbArmStoreChecks();
        AbsorbArmSourceChecks();
        AbsorbArmTextChecks();
        AbsorbMendChecks();
    }

    // What the review of 15 Dec 2026 mended: the keep for the days a firm was held, the floors a won tender really has, a ring that loses a builder, the talks told only to a player with a
    // company and truthfully, the quotes' selector, the firms that come with a builder, the desk's job a firm can take, and the refusal when the firms are out of play.
    private static void AbsorbMendChecks()
    {
        var jobs = new List<ProjectFile>
        {
            new ProjectFile { Id = 1, Kind = ProjectKind.Plot, Stage = ProjectStage.Ready, Estimate = 5, Storeys = 8 },
            new ProjectFile { Id = 2, Kind = ProjectKind.Plot, Stage = ProjectStage.Ready, Estimate = 5, Storeys = 3 }
        };
        bool second = FrontDeskRules.ArmReady(jobs, p => p.Storeys <= 6, out int took);
        bool none = FrontDeskRules.ArmReady(jobs, p => false, out int fallback);
        bool all = FrontDeskRules.ArmReady(jobs, null, out int plain);
        Check(second && took == 2 && none && fallback == 1 && all && plain == 1 && !FrontDeskRules.ArmReady(new List<ProjectFile>(), p => true, out int nothing) && nothing == 0,
            "absorb mend: a firm's desk offers the first job the firm can take, else the first one (so that the refusal is said), and nothing with none ready");
        string kit = ModSource(@"Construction\ConstructionDirector.Kit.cs"), market = ModSource(@"Construction\ConstructionDirector.Market.cs"), rings = ModSource(@"Construction\ConstructionDirector.Rings.cs");
        string npc = ModSource(@"Construction\ConstructionDirector.AbsorbNpc.cs"), arm = ModSource(@"Construction\ConstructionDirector.Arm.cs"), proj = ModSource(@"Construction\ConstructionDirector.Projects.cs");
        string fromTender = MethodText(market, "private void FromTender(");
        Check(MethodText(kit, "public int TenderFloors(").Contains("WornFloors(t, out int worn)") && MethodText(kit, "private bool WornFloors(").Contains("DevDesign(lot, BuildUse.Offices, dev)")
              && MethodText(kit, "private bool WornFloors(").Contains("DesignOf(lot, BuildUse.Offices, dev.Design, out design)") && MethodText(kit, "private bool WornFloors(").Contains("PlansRules.Storeys(design.Height)")
              && fromTender.Contains("DevDesign(lot, BuildUse.Offices, dev)") && fromTender.Contains("Wear(p, design)") && ModSource(@"Construction\ConstructionDirector.cs").Contains("_wornFloors.Clear();"),
            "absorb mend: the floors a public or landmark tender is checked for are those of the design its won project wears, read as FromTender reads it and forgotten at a load");
        Check(MethodText(market, "private bool PlayerBidValid(").Contains("TenderFloors(t) <= FloorsLicensed || TenderNeedsFirm(t, out _)") && MethodText(market, "private void Award(").Contains("reallife_bld_notice_bid_void"),
            "absorb mend: a bid above every licence is void at the award and the player is told");
        string award = MethodText(market, "private void Award(");
        Check(award.IndexOf("RingTidy(", StringComparison.Ordinal) > 0 && award.IndexOf("RingTidy(", StringComparison.Ordinal) < award.IndexOf("RingBids(t, days, need, count)", StringComparison.Ordinal)
              && MethodText(rings, "private void RingTidy(").Contains("Owner(r) != AbsorbRules.Free") && MethodText(rings, "private void RingTidy(").Contains("g.Answer = RingFile.Refused;")
              && MethodText(rings, "private void RingsDay(").Contains("g.Members != 0") && MethodText(rings, "private void RingAwarded(").Contains("g.Members == 0"),
            "absorb mend: a builder bought after a ring formed leaves it at the award, a broken ring pays no cut, brings no case and is never found out");
        Check(MethodText(npc, "private void TalksBegin(").Contains("TalksTold()") && MethodText(npc, "private void TalksClose(").Contains("TalksTold()") && MethodText(npc, "private void TalksLapse(").Contains("TalksTold()")
              && MethodText(npc, "private void TalksLapse(").Contains("reallife_bld_notice_npc_lapsed_yours") && npc.Contains("private bool TalksTold() => _state.Firm.Founded > 0;"),
            "absorb mend: the builders' talks, deals and lapses are told only to a player with a company, and a lapse after the player's own purchase says so");
        string a = ModSource(@"Construction\ConstructionApp.Hire.cs");
        Check(a.Contains("shown += TenderRules.IsNoBid(_shownQuotes[i]) ? 0 : 1;") && !a.Contains("shown += assign && "), "absorb mend: the game's frame lists no bought builder in its quotes' selector");
        string ra = ModSource(@"Construction\ConstructionApp.Rivals.cs"), rk = ModSource(@"Construction\Live\ConstructionLive.Rivals.cs"), desk = ModSource(@"Construction\BuilderDesk.cs");
        Check(ra.Contains("_director.AbsorbComes(r)") && rk.Contains("Director.AbsorbComes(r)") && desk.Contains("d.AbsorbComes(r)") && desk.Contains("d.AbsorbComes(rival)") && desk.Contains("reallife_bld_confirm_absorb_with_body")
              && MethodText(ModSource(@"Construction\ConstructionDirector.Absorb.cs"), "public string AbsorbComes(").Contains("GroupOf(rival)"),
            "absorb mend: the Rivals page on both interfaces, the desk's offer and the question box name the firms that come with a builder");
        Check(desk.Contains("FrontDeskRules.ArmReady(d.State.Projects, p => d.HireBlock(p) == null && d.ArmBlock(p, r) == null, out int project)"), "absorb mend: a firm's desk looks for a job that firm can take");
        Check(proj.Contains("FirmHeldOff(p.Storeys) ? FloorsFirmOffKey : FloorsKey") && arm.Contains("FloorsFirmOffKey = \"reallife_ui_cons_answer_floors_firm_off\"") && arm.Contains("string.Equals(key, FloorsFirmOffKey, StringComparison.Ordinal)")
              && MethodText(arm, "private bool FirmHeldOff(").Contains("!AbsorbOn()"), "absorb mend: a won building above the licence says why when the firm that could build it is out of play");
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("absorb mend texts", words, codes))
        {
            return;
        }
        string missing = null;
        foreach (string key in new[] { "reallife_bld_notice_npc_lapsed_yours", "reallife_bld_absorb_with", "reallife_bld_desk_offer_with", "reallife_bld_confirm_absorb_with_body", "reallife_ui_cons_answer_floors_firm_off",
                     "reallife_bld_notice_bid_void" })
        {
            if (!words[0].TryGetValue(key, out string value) || value.Length == 0 || value.Contains('!') || value.Contains(';') || value.Contains((char)0x2014) || value.Contains((char)0x2013) || value.Contains(" - ")
                || (key.StartsWith("reallife_bld_notice_", StringComparison.Ordinal) && value.Length + 90 > 240))
            {
                missing = missing ?? key;
            }
        }
        Check(missing == null, "absorb mend texts: every new text is in en.json, in the style, and a notification fits 240 characters (" + (missing ?? "all") + ")");
    }

    // A firm's price at cost: the estimate and its overhead, a little less on its speciality, the usual days, no luck, and it beats any rival's quote for the same works.
    private static void AbsorbArmPriceChecks()
    {
        Check(AbsorbRules.MarkupPermille == 60 && AbsorbRules.ArmPrice(1000000, false) == 1060000 && AbsorbRules.ArmPrice(1000000, true) == 1010000 && AbsorbRules.ArmPrice(0, false) == 10
              && AbsorbRules.ArmPrice(-5, true) == 10 && AbsorbRules.ArmPrice(3, false) == 10, "absorb arm: a firm's price is the estimate and 6 in 100 over, 1 in 100 over on its speciality, ten at the least");
        bool same = true, beats = true, days = true, score = true;
        for (int seed = 1; seed <= 200; seed++)
        {
            long estimate = 500000L + seed * 12347L;
            long value = CommissionRules.Value(estimate);
            int usual = 5 + seed % 40, rival = seed % BuildCatalogue.RivalCount;
            bool special = (seed & 1) == 0;
            TenderBid a = AbsorbRules.ArmBid(rival, estimate, value, usual, special, 50 + seed % 40);
            TenderBid b = AbsorbRules.ArmBid(rival, estimate, value, usual, special, 50 + seed % 40);
            same &= a.Price == b.Price && a.Days == b.Days && a.Score == b.Score && a.Bidder == rival && a.Price == AbsorbRules.ArmPrice(estimate, special);
            days &= a.Days == usual && AbsorbRules.ArmBid(rival, estimate, value, 0, false, 50).Days == 1;
            score &= a.Score == TenderRules.Score(a.Price, value, usual, usual, 50 + seed % 40, special) && !TenderRules.IsNoBid(a);
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                TenderBid rb = TenderRules.RivalBid(seed, seed * 3, r, value, usual, Speciality.Offices, 0);
                beats &= AbsorbRules.ArmPrice(estimate, false) < rb.Price;
            }
        }
        Check(same, "absorb arm: a firm's bid is the same every look: its price, its days and its score, never a luck of its own");
        Check(days && score, "absorb arm: a firm builds in the usual days of the site's hours, no fast option, and is scored as any bid is");
        Check(beats, "absorb arm: for 200 projects and every rival, a firm at cost is cheaper than the rival's quote for the same works");
        Check(AbsorbRules.FloorsReach(6, 0) == 6 && AbsorbRules.FloorsReach(6, 12) == 12 && AbsorbRules.FloorsReach(10, 8) == 10 && AbsorbRules.StandingOf(0) == 0 && AbsorbRules.StandingOf(1) == 2 && AbsorbRules.StandingOf(-3) == 0,
            "absorb arm: the floors the company can bid for are its own licence's or the best firm's, and a builder's group adds a little standing");
    }

    // The contract's money: the payments sum to the price exactly, a firm owes no penalty however late, a hired rival does, and the record counts for a firm and not for a rival.
    private static void AbsorbArmMoneyChecks()
    {
        bool sums = true, noPenalty = true;
        long[] prices = { 10, 99, 100, 1234, 77770, 1060000, 5555555, 123456789 };
        for (int i = 0; i < prices.Length; i++)
        {
            long price = prices[i];
            long paid = CommissionRules.Deposit(price);
            for (int k = 0; k < BuildCatalogue.HireStagePermille.Length; k++)
            {
                paid += CommissionRules.StagePay(price, k);
            }
            long pay = CommissionRules.Settle(price, paid, 0L, out long back);   // a firm's penalty is nothing
            sums &= paid + pay == price && back == 0L && pay == CommissionRules.Retention(price);
            noPenalty &= i < 2 || CommissionRules.Penalty(price, 9) > 0L;
        }
        Check(sums, "absorb arm: a firm's deposit, its three stages and the retention paid in full at the handover come to its price exactly, with no penalty and nothing paid back");
        Check(noPenalty, "absorb arm: a hired rival nine days late would pay a penalty, which a firm of the player's never does");
        string hire = ModSource(@"Construction\ConstructionDirector.Hire.cs"), proj = ModSource(@"Construction\ConstructionDirector.Projects.cs"), arm = ModSource(@"Construction\ConstructionDirector.Arm.cs");
        string settled = MethodText(hire, "private void HireSettled(");
        Check(settled.Contains("p.Arm ? 0L : CommissionRules.Penalty(p.ContractorPrice, late)") && settled.Contains("rival.Built++"),
            "absorb arm: a firm's penalty is nothing at the handover and its own record of builds still rises");
        string handover = MethodText(proj, "private void Handover(");
        Check(handover.Contains("arm = hired && p.Arm") && handover.Contains("points = ArmRecord(p, quality, day);") && handover.Contains("(!hired || arm) && p.Kind != ProjectKind.Parking")
              && handover.Contains("hired && !arm ? p.Contractor : -1") && handover.Contains("\"reallife_bld_notice_arm_handed\"") && handover.Contains("if (!arm)"),
            "absorb arm: a handover of a firm's counts as the company's own (a build finished, on time or late, its standing, a fault that may follow) and a hired rival's does not");
        string record = MethodText(arm, "private int ArmRecord(");
        Check(record.Contains("firm.Finished++") && record.Contains("FirmRules.HandoverPoints(") && record.Contains("firm.OnTime++") && record.Contains("firm.Late++"),
            "absorb arm: the record of a firm's handover is the company's: builds finished, on time or late, and the standing a handover earns");
        string build = MethodText(hire, "public string HireBuilder(");
        Check(build.Contains("bool firm = IsFirm(r);") && build.Contains("p.Arm = firm;") && build.Contains("ArmBlock(p, r)") && build.Contains("\"reallife_bld_answer_contract_firm_only\"")
              && build.Contains("!GoingPublic.InSession && !firm") && build.Contains("\"reallife_bld_answer_given_firm\""),
            "absorb arm: giving a project to a firm marks it, refuses a full firm and a rival for a contract, and makes no market news");
        Check(arm.Contains("p.Kind == ProjectKind.Contract && p.Contractor < 0 && AssignSource(p.Source)") && arm.Contains("source == TenderSource.Public || source == TenderSource.Client || source == TenderSource.Refit")
              && !arm.Contains("TenderSource.Landmark") && !arm.Contains("TenderSource.CityWorks"),
            "absorb arm: a public building, a client's rebuild and a refit can be given to a firm, and the city's own works and a landmark's cannot");
    }

    // Builders buying builders: the draw, the days, the talks and their end.
    private static void AbsorbNpcChecks()
    {
        int n = BuildCatalogue.RivalCount;
        var owners = new int[n];
        var rich = new long[n];
        var price = new long[n];
        for (int r = 0; r < n; r++)
        {
            rich[r] = 100000000L;
            price[r] = 5000000L;
        }
        // deterministic across five seeds and many days
        bool deterministic = true, valid = true, any = false;
        for (int seed = 11; seed <= 55; seed += 11)
        {
            for (int day = 0; day < 4000; day += 7)
            {
                bool a = AbsorbRules.NpcDraw(seed, day, owners, rich, price, out int b1, out int t1);
                bool b = AbsorbRules.NpcDraw(seed, day, owners, rich, price, out int b2, out int t2);
                deterministic &= a == b && b1 == b2 && t1 == t2;
                valid &= !a || (b1 >= 0 && b1 < n && t1 >= 0 && t1 < n && b1 != t1);
                any |= a;
            }
        }
        Check(deterministic && valid && any, "absorb npc: the day's draw is the same twice for five seeds and 570 days each, always two different builders, and falls on some days");
        // the share of looks that strike a deal is the rules' chance, near a third
        int hits = 0, looks = 3000, expect = looks * AbsorbRules.NpcChancePermille / 1000;
        for (int day = 0; day < looks; day++)
        {
            hits += AbsorbRules.NpcDraw(7, day, owners, rich, price, out _, out _) ? 1 : 0;
        }
        Check(hits > expect * 8 / 10 && hits < expect * 12 / 10, "absorb npc: about " + AbsorbRules.NpcChancePermille / 10 + " looks in 100 strike a deal (" + hits + " of " + looks + ")");
        // the cash, the field, the owned
        var poor = (long[])rich.Clone();
        for (int r = 0; r < n; r++)
        {
            poor[r] = AbsorbRules.NpcCashAsked(price[r]) - 1;
        }
        bool never = true;
        for (int day = 0; day < 400; day++)
        {
            never &= !AbsorbRules.NpcDraw(3, day, owners, poor, price, out _, out _);
        }
        Check(never && AbsorbRules.NpcCashAsked(5000000) == 7500000 && AbsorbRules.NpcCashAsked(-1) == 0, "absorb npc: a builder with less than one and a half times the target's price never buys it");
        var onlyOne = (long[])poor.Clone();
        onlyOne[3] = 100000000L;
        bool buyers = true;
        for (int day = 0; day < 400; day++)
        {
            if (AbsorbRules.NpcDraw(5, day, owners, onlyOne, price, out int b, out int t))
            {
                buyers &= b == 3 && t != 3;
            }
        }
        Check(buyers, "absorb npc: only the builder with the cash is ever the buyer, and never its own target");
        var field = new int[n];
        field[0] = AbsorbRules.Player;
        field[1] = AbsorbRules.Player;
        field[2] = AbsorbRules.Player;   // five independent builders left: one may be bought
        int hitsFive = 0, hitsFour = 0;
        for (int day = 0; day < 300; day++)
        {
            hitsFive += AbsorbRules.NpcDraw(2, day, field, rich, price, out _, out _) ? 1 : 0;
        }
        field[3] = AbsorbRules.Player;   // four left: none
        for (int day = 0; day < 600; day++)
        {
            hitsFour += AbsorbRules.NpcDraw(2, day, field, rich, price, out _, out _) ? 1 : 0;
        }
        Check(hitsFive > 0 && hitsFour == 0, "absorb npc: with five independent builders a deal may be struck and with four none, so the field stays at four");
        var owned = new int[n];
        owned[1] = AbsorbRules.OwnerOfBuilder(0);   // builder 0 owns builder 1: neither is a buyer or a target, nor is a builder the player owns
        owned[2] = AbsorbRules.Player;
        bool picks = true;
        for (int day = 0; day < 1500; day++)
        {
            if (AbsorbRules.NpcDraw(9, day, owned, rich, price, out int b, out int t))
            {
                picks &= owned[b] == 0 && owned[t] == 0 && b != 0 && t != 0 && b != 1 && t != 1 && b != 2 && t != 2;
            }
        }
        Check(picks, "absorb npc: a builder that is owned, a builder that owns another and a firm of the player's are never the buyer or the target");
        // the days
        Check(AbsorbRules.NpcFirstDay == 120 && AbsorbRules.NpcLookEvery == 30 && AbsorbRules.NpcTalksDays == 7 && AbsorbRules.NpcMost == 2 && AbsorbRules.NpcCashPermille == 1500,
            "absorb npc: the first look on day 120, a look every thirty days, seven days of talks, two deals at the most, one and a half times the cash");
        Check(!AbsorbRules.NpcLook(119, 0, 0, false) && AbsorbRules.NpcLook(120, 0, 0, false) && !AbsorbRules.NpcLook(150, 180, 0, false) && AbsorbRules.NpcLook(180, 180, 1, false)
              && !AbsorbRules.NpcLook(300, 0, 2, false) && !AbsorbRules.NpcLook(300, 0, 0, true) && AbsorbRules.NpcNextLook(150) == 180,
            "absorb npc: no look before day 120 or before its day, none while talks are on, none after two deals, and the next look is thirty days on");
        bool gap = true;
        for (int day = 100; day < 1000; day += 13)
        {
            int next = AbsorbRules.NpcNextDeal(31, day);
            gap &= next >= day + 180 && next <= day + 300 && next == AbsorbRules.NpcNextDeal(31, day);
        }
        Check(gap, "absorb npc: after a deal the next look is 180 to 300 days on, the same on every run");
        Check(AbsorbRules.NpcEnds(10, 17, true, 0, 0, 8) == NpcEnd.Waiting && AbsorbRules.NpcEnds(17, 17, true, 0, 0, 8) == NpcEnd.Closes && AbsorbRules.NpcEnds(12, 17, true, AbsorbRules.Player, 0, 8) == NpcEnd.Lapses
              && AbsorbRules.NpcEnds(12, 17, true, 0, AbsorbRules.Player, 8) == NpcEnd.Lapses && AbsorbRules.NpcEnds(12, 17, false, 0, 0, 8) == NpcEnd.Lapses
              && AbsorbRules.NpcEnds(17, 17, true, 0, 0, 4) == NpcEnd.Lapses && AbsorbRules.NpcEnds(17, 17, true, 0, 0, 5) == NpcEnd.Closes,
            "absorb npc: talks go on until their day, close then, and fall through when the player bought either builder, the option went off or the field would be under four");
        // the sources
        string dir = ModSource(@"Construction\ConstructionDirector.AbsorbNpc.cs"), kit = ModSource(@"Construction\ConstructionDirector.Kit.cs");
        string day2 = MethodText(dir, "private void AbsorbDay(");
        Check(day2.Contains("GoingPublic.InSession") && day2.IndexOf("GoingPublic.InSession", StringComparison.Ordinal) < day2.IndexOf("Settings.ConstructionAbsorb", StringComparison.Ordinal)
              && day2.Contains("_state.EndTalk()") && day2.Contains("AbsorbRules.NpcLook(") && kit.Contains("AbsorbDay(day);"),
            "absorb npc: the day's pass does nothing in a Going Public session, lets talks lapse with the option off and looks only when the rules say so");
        string close = MethodText(dir, "private void TalksClose(");
        Check(close.Contains("t.Owner = AbsorbRules.OwnerOfBuilder(buyer);") && close.Contains("AbsorbRules.NpcStanding") && close.Contains("BuilderTaken(target);") && close.Contains("_state.AbsorbDeals++;")
              && close.Contains("AbsorbRules.NpcNextDeal(_state.Seed, day)") && !close.Contains("_state.Firm") && !close.Contains("_state.Lots") && !close.Contains("_state.Projects"),
            "absorb npc: a deal closed makes the target part of the buyer's group, raises the buyer's standing, tells the stock market, counts the deal and never touches the player's company, land or projects");
        string begin = MethodText(dir, "private void TalksBegin(");
        Check(begin.Contains("\"reallife_bld_notice_npc_talks\"") && begin.Contains("\"reallife_bld_paper_npc_talks\"") && close.Contains("\"reallife_bld_notice_npc_done\"") && close.Contains("\"reallife_bld_paper_npc_done\"")
              && ModSource(@"Construction\ConstructionDirector.Actions.cs").Contains("public string Other;") && ModSource(@"Wiring\Wiring.ConstructionLinks.cs").Contains("{ \"other\", s.Other ?? string.Empty }"),
            "absorb npc: the talks and the deal are told by a notification and the next morning's City Ledger, with both builders' names");
        string market = ModSource(@"Construction\ConstructionDirector.Market.cs");
        string award = MethodText(market, "private void Award(");
        string rivals = MethodText(market, "private void RivalsDay(");
        Check(award.Contains("Busy(r), Also(r))") && rivals.Contains("AbsorbRules.StandingOf(OwnedByBuilder(r))") && ModSource(@"Construction\TenderRules.cs").Contains("Speciality also = Speciality.None")
              && ModSource(@"Construction\ConstructionDirector.Absorb.cs").Contains("_state != null && AbsorbOn() && buyer >= 0"),
            "absorb npc: a builder that bought another bids as if known for its work too and stands a little higher, with the option on and no session only");
        // the second speciality is cheaper, and with none every bid is as it always was
        bool cheaper = true, plain = true;
        for (int seed = 1; seed <= 100; seed++)
        {
            for (int r = 0; r < n; r++)
            {
                var other = (Speciality)(1 + (r + 2) % 5);
                if (other == BuildCatalogue.RivalSpeciality[r])
                {
                    continue;
                }
                TenderBid with = TenderRules.RivalBid(seed, seed + 4, r, 4000000, 20, other, 1, other), without = TenderRules.RivalBid(seed, seed + 4, r, 4000000, 20, other, 1);
                cheaper &= with.Price < without.Price && with.Days == without.Days;
                plain &= TenderRules.RivalBid(seed, seed + 4, r, 4000000, 20, other, 1, Speciality.None).Price == without.Price;
            }
        }
        Check(cheaper && plain, "absorb npc: a builder known for a second work bids lower on it, and with no second work every bid is the one it always was");
        // a builder taken out of the bids moves no other builder's bid
        bool others = true;
        var ordinary = new TenderBid[n];
        var masked = new TenderBid[n];
        for (int seed = 1; seed <= 60; seed++)
        {
            CommissionRules.Bids(seed, seed * 5, 3000000, 12, Speciality.Homes, null, ordinary);
            CommissionRules.Bids(seed, seed * 5, 3000000, 12, Speciality.Homes, null, masked, 1 << (seed % n));
            for (int r = 0; r < n; r++)
            {
                others &= r == seed % n ? TenderRules.IsNoBid(masked[r]) : ordinary[r].Price == masked[r].Price && ordinary[r].Score == masked[r].Score;
            }
        }
        Check(others, "absorb npc: a builder taken out of the bids moves no other builder's bid");
    }

    // The save: a talk, the deals struck and the day of the next look in one record; a project built by a firm; an old line, a newer one and a broken one.
    private static void AbsorbArmStoreChecks()
    {
        var s = new BuildState { Seed = 41, NextId = 12 };
        s.NextAbsorbDay = 480;
        s.AbsorbDeals = 1;
        s.TalkBuyer = 3;
        s.TalkTarget = 6;
        s.TalkCloses = 487;
        s.Rivals[5].Owner = AbsorbRules.OwnerOfBuilder(0);
        s.Rivals[5].OwnerDay = 200;
        s.Projects.Add(new ProjectFile { Id = 7, Kind = ProjectKind.Contract, Source = TenderSource.Public, Stage = ProjectStage.Building, Contractor = 2, Arm = true });
        s.Projects.Add(new ProjectFile { Id = 8, Kind = ProjectKind.Plot, Stage = ProjectStage.Ready, Contractor = -1 });
        string line = BuildStore.Write(s);
        BuildState back = BuildStore.Read(line, out _);
        string once = back != null ? BuildStore.Write(back) : string.Empty;   // a line read and written again stays the same (the first write names defaults a reader mends)
        BuildState again = BuildStore.Read(once, out _);
        Check(back != null && again != null && BuildStore.Write(again) == once && line.Contains("g|480|1|3|6|487") && line.Contains("a|5|2|200|0"),
            "absorb store: the next look, the deals, the talks and the owner of the builder come back to the same line");
        Check(back != null && back.NextAbsorbDay == 480 && back.AbsorbDeals == 1 && back.Talking && back.TalkBuyer == 3 && back.TalkTarget == 6 && back.TalkCloses == 487 && back.Project(7) != null && back.Project(7).Arm
              && back.Project(8) != null && !back.Project(8).Arm, "absorb store: a talk under way and a project built by a firm are read back whole, and a project built by the company is not marked");
        var fresh = new BuildState { Seed = 3 };
        string freshLine = BuildStore.Write(fresh);
        BuildState p0 = BuildStore.Read(freshLine, out _);
        Check(!freshLine.Contains("g|") && p0 != null && !p0.Talking && p0.NextAbsorbDay == 0 && p0.AbsorbDeals == 0, "absorb store: a game where no builder bought another writes no record of talks and reads none");
        BuildState early = BuildStore.Read(line.Replace("g|480|1|3|6|487", "q|1;g|480"), out _);
        Check(early != null && early.NextAbsorbDay == 480 && early.AbsorbDeals == 0 && !early.Talking, "absorb store: a record of talks with fewer fields reads what it has and no talk");
        BuildState later = BuildStore.Read(line.Replace("g|480|1|3|6|487", "g|480|1|3|6|487|9|x"), out _);
        Check(later != null && later.Talking && later.TalkCloses == 487, "absorb store: a record of talks from a newer version is read as far as this one knows it");
        BuildState m1 = BuildStore.Read(line.Replace("g|480|1|3|6|487", "g|-4|9|3|3|487"), out _);
        BuildState m2 = BuildStore.Read(line.Replace("g|480|1|3|6|487", "g|480|1|3|40|487"), out _);
        BuildState m3 = BuildStore.Read(line.Replace("g|480|1|3|6|487", "g|480|1|3|5|487"), out _);
        Check(m1 != null && m1.NextAbsorbDay == 0 && m1.AbsorbDeals == AbsorbRules.NpcMost && !m1.Talking && m2 != null && !m2.Talking && m3 != null && !m3.Talking,
            "absorb store: talks of one builder with itself, with a builder that is not there or with a builder that is owned are dropped, and the deals and the day are clamped");
        BuildState oldProject = BuildStore.Read(Regex.Replace(line, @"(p\|7(\|-?\d+){9})\|1", "$1"), out _);
        Check(oldProject != null && oldProject.Project(7) != null && !oldProject.Project(7).Arm && back != null && back.Project(7).Arm, "absorb store: the project record of an older version, without the mark, reads and is not a firm's");
    }

    // The sources: nothing per frame, the option, both interfaces, the desk, the tests and the checks of the run.
    private static void AbsorbArmSourceChecks()
    {
        string arm = ModSource(@"Construction\ConstructionDirector.Arm.cs"), npc = ModSource(@"Construction\ConstructionDirector.AbsorbNpc.cs"), tests = ModSource(@"Construction\ConstructionDirector.AbsorbTests.cs");
        string rules = ModSource(@"Construction\AbsorbRules.cs"), hire = ModSource(@"Construction\ConstructionDirector.Hire.cs"), guide = ModSource(@"Construction\ConstructionGuide.cs");
        Check(arm.Length > 0 && npc.Length > 0, "absorb arm sources: the director's parts for the firms and for the builders' deals are there");
        string all = arm + npc + tests + rules;
        Check(!Regex.IsMatch(all, @"void (Update|FixedUpdate|LateUpdate)\(|FindObjectsOfType|FindObjectsByType|GameObject\.Find|using System\.Linq|\.Where\(|\.Select\(|\.ToList\(|\bforeach\b"),
            "absorb arm sources: no Update, no scene search, no LINQ and no enumerator in the feature's new files");
        Check(arm.Contains("nothing per frame") && npc.Contains("Nothing per frame") && !Regex.IsMatch(rules, @"UnityEngine|\bRandom\.|DateTime|TickCount"),
            "absorb arm sources: each new class says what it costs a frame, and the rules use no Unity type, no clock and no random of the system's");
        Check(MethodText(arm, "public bool HireOn(").Contains("HireKind(p) || (AssignKind(p) && FirmCount() > 0)") && MethodText(ModSource(@"Construction\ConstructionDirector.Absorb.cs"), "public int Owner(").Contains("!AbsorbOn()"),
            "absorb arm sources: a contract can be given only while the player has a firm, and a firm is a firm only with the option on and outside a session");
        string bids = MethodText(hire, "private int Bids(");
        Check(bids.Contains("AssignKind(p) ? (1 << BuildCatalogue.RivalCount) - 1 : 0") && bids.Contains("ArmBids(p, into, count, days);") && MethodText(arm, "private void ArmBids(").Contains("AbsorbRules.ArmBid("),
            "absorb arm sources: a contract's quotes are the firms' alone, and a firm's place among the quotes holds its bid at cost");
        string market = ModSource(@"Construction\ConstructionDirector.Market.cs");
        Check(MethodText(market, "public string Bid(").Contains("TenderFloorsBlock(t)") && MethodText(market, "private string TenderFloorsBlock(").Contains("!TenderNeedsFirm(t, out _)")
              && MethodText(market, "private bool PlayerBidValid(").Contains("TenderNeedsFirm(t, out _)") && MethodText(market, "private void Award(").Contains("PlayerBidValid(t)")
              && MethodText(arm, "public bool TenderNeedsFirm(").Contains("AssignSource(t.Source)"),
            "absorb arm sources: a tender above the licence is bid for and awarded when a firm is licensed for it, never for a landmark or the city's works");
        string proj = ModSource(@"Construction\ConstructionDirector.Projects.cs");
        Check(MethodText(proj, "public string StartBlock(").Contains("FloorsFirmKey") && MethodText(proj, "public string StartBuilding(").Contains("IsFloorsKey(block)") && ModSource(@"Construction\ConstructionDirector.Fit.cs").Contains("IsFloorsKey(key)"),
            "absorb arm sources: a won building above the company's licence says to give it to the firm that is licensed for it");
        // Both interfaces carry the same pages.
        string a = ModSource(@"Construction\ConstructionApp.Hire.cs"), k = ModSource(@"Construction\Live\ConstructionLive.Hire.cs");
        foreach (string key in new[] { "reallife_bld_quote_firm", "reallife_bld_quotes_contract_note", "reallife_bld_button_give_firm", "reallife_bld_confirm_give", "reallife_bld_confirm_give_body", "reallife_bld_value_penalty_none",
                     "reallife_bld_row_firm_sites", "reallife_bld_value_firm_sites", "reallife_bld_hire_late_arm", "reallife_bld_hire_arm_note", "reallife_bld_answer_given_firm" })
        {
            bool onKit = k.Contains("\"" + key + "\"") || (key == "reallife_bld_quote_firm" && k.Contains("Director.IsFirm(i)"));   // the kit's table row carries a firm in a row of its own
            Check(a.Contains("\"" + key + "\"") && onKit, "absorb arm sources: the quotes and the firm's site have " + key + " on the game's frame and on the kit");
        }
        Check(a.Contains("_director.IsFirm(r)") && k.Contains("Director.IsFirm(r)") && a.Contains("_director.ArmBlock(p, r)") && k.Contains("Director.ArmBlock(p, r)") && a.Contains("ConstructionDirector.AssignKind(p)")
              && k.Contains("ConstructionDirector.AssignKind(p)") && k.Contains("\"reallife_ui_cons_risk_full\""), "absorb arm sources: both interfaces mark a firm, say when it is full and list only the firms for a contract");
        string pa = ModSource(@"Construction\ConstructionApp.Projects.cs"), pk = ModSource(@"Construction\Live\ConstructionLive.Projects.cs");
        foreach (string key in new[] { "reallife_bld_button_give_builder", "reallife_bld_give_or_build_note", "reallife_bld_next_give" })
        {
            Check(pa.Contains("\"" + key + "\"") && pk.Contains("\"" + key + "\""), "absorb arm sources: the project's page has " + key + " on the game's frame and on the kit");
        }
        Check(pa.Contains("_director.HireOn(p)") && pk.Contains("Director.HireOn(p)") && !pa.Contains("ConstructionDirector.HireKind(p)") && !pk.Contains("ConstructionDirector.HireKind(p)"),
            "absorb arm sources: both interfaces offer the hire or the giving by the one question the director answers");
        string ta = ModSource(@"Construction\ConstructionApp.Tenders.cs"), tk = ModSource(@"Construction\Live\ConstructionLive.Tenders.cs");
        Check(ta.Contains("TenderFirmKey") && tk.Contains("TenderFirmKey") && ta.Contains("TenderNeedsFirm(t, out _)") && tk.Contains("TenderNeedsFirm(t, out _)"),
            "absorb arm sources: both interfaces tell the firm that is licensed for a tender above the company's licence");
        string ra = ModSource(@"Construction\ConstructionApp.Rivals.cs"), rk = ModSource(@"Construction\Live\ConstructionLive.Rivals.cs");
        Check(ra.Contains("TalkWords()") && rk.Contains("TalkWords()") && ra.Contains("TalkNow(out int buyer, out int target, out _)") && rk.Contains("TalkNow(out int buyer, out int target, out _)"),
            "absorb arm sources: both interfaces show the talks under way on the Rivals tab");
        Check(ra.Contains("_director.TalksShown() ? _director.TalkWords()") && rk.Contains("Director.TalksShown() ? Director.TalkWords()") && ra.Contains("_director.TalksShown() && _director.TalkNow(")
              && rk.Contains("Director.TalksShown() && Director.TalkNow(") && ModSource(@"Construction\ConstructionDirector.AbsorbNpc.cs").Contains("internal bool TalksShown() => _state != null && TalksTold();"),
            "absorb arm sources: a player with no company reads nothing of the builders' talks on either interface, the gate of the notice and the paper");
        // The desk.
        string desk = ModSource(@"Construction\BuilderDesk.cs");
        string owned = MethodText(desk, "private static DialogEntry Owned(");
        string quote = MethodText(desk, "private static DialogEntry ArmQuote(");
        string sign = MethodText(desk, "private static DialogEntry ArmSign(");
        Check(owned.Contains("FrontDeskRules.ArmReady(") && owned.Contains("\"reallife_bld_desk_ask_give\"") && quote.Contains("d.ArmBlock(p, r)") && quote.Contains(".Pays(DialogButton.Confirm,") && quote.Contains("\"reallife_bld_desk_arm_give\"")
              && sign.Contains("GameConfirm.Show(") && sign.Contains("DialogController.current?.FinishDialog();") && sign.Contains("() => Hired(project, rival)"),
            "absorb arm sources: a firm's desk offers to take the first ready job, quotes it at cost, and signs through the game's question box");
        Check(!FrontDeskRules.ArmReady(new List<ProjectFile>(), out int none) && none == 0, "absorb arm: no project is ready to give with none to look at");
        var list = new List<ProjectFile>
        {
            new ProjectFile { Id = 1, Kind = ProjectKind.Plot, Stage = ProjectStage.Design, Estimate = 5 },
            new ProjectFile { Id = 2, Kind = ProjectKind.Plot, Stage = ProjectStage.Ready, Estimate = 0 },
            new ProjectFile { Id = 3, Kind = ProjectKind.Plot, Stage = ProjectStage.Ready, Estimate = 5, Contractor = 1 },
            new ProjectFile { Id = 4, Kind = ProjectKind.Contract, Source = TenderSource.Landmark, Stage = ProjectStage.Ready, Estimate = 5 },
            new ProjectFile { Id = 5, Kind = ProjectKind.Contract, Source = TenderSource.CityWorks, Stage = ProjectStage.Ready, Estimate = 5 },
            new ProjectFile { Id = 6, Kind = ProjectKind.Contract, Source = TenderSource.Refit, Stage = ProjectStage.Ready, Estimate = 5 },
            new ProjectFile { Id = 7, Kind = ProjectKind.Plot, Stage = ProjectStage.Ready, Estimate = 5 }
        };
        bool firstIsSix = FrontDeskRules.ArmReady(list, out int first) && first == 6;
        list.RemoveAll(p => p.Id == 6);
        bool thenSeven = FrontDeskRules.ArmReady(list, out int second) && second == 7;
        Check(firstIsSix && thenSeven, "absorb arm: the first project that is ready, priced and not given to a builder is the one a firm's desk offers, and a landmark's or the city's works never");
        // The tests.
        Check(guide.Contains("TestAbsorbGiveNow(), \"Construction check (absorb: a building given to a firm at cost)\"") && guide.Contains("TestAbsorbTallNow(), \"Construction check (absorb: a tender above the licence for a firm)\"")
              && guide.Contains("TestAbsorbNpcNow(), \"Construction check (absorb: builders buying builders)\"") && tests.Contains("\"a building given to a firm at cost\"") && tests.Contains("\"a tender above the licence for a firm\"")
              && tests.Contains("\"builders buying builders\"") && Regex.Matches(tests, @"\(pass \? "": PASS\."" : "": FAIL\.""\)").Count == 4,
            "absorb arm sources: the three tests are buttons of the feature and checks of the run, and each line ends PASS or FAIL");
        Check(tests.Contains("AbsorbPutBack(was)") && tests.Contains("pass &= back;") && tests.Contains("BeforeTest();"), "absorb arm sources: each test keeps the state first and puts every owner, record and talk back");
        Check(guide.Contains(".Fact(\"bld_arm_markup\"") && guide.Contains(".Fact(\"bld_npc_talks_days\"") && guide.Contains(".Fact(\"bld_npc_deals_most\""), "absorb arm sources: the Guide's new figures are facts of the feature list");
    }

    private static string AbsorbDocs()
    {
        string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\construction.md"));
        return System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : string.Empty;
    }

    private static void AbsorbArmTextChecks()
    {
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("absorb arm texts", words, codes))
        {
            return;
        }
        string[] keys =
        {
            "reallife_bld_answer_given_firm", "reallife_bld_answer_arm_busy", "reallife_bld_answer_contract_firm_only", "reallife_bld_button_give_builder", "reallife_bld_button_give_firm", "reallife_bld_confirm_give",
            "reallife_bld_confirm_give_body", "reallife_bld_desk_arm_about", "reallife_bld_desk_arm_give", "reallife_bld_desk_arm_none", "reallife_bld_desk_arm_quote", "reallife_bld_desk_arm_ready", "reallife_bld_desk_ask_give",
            "reallife_bld_give_or_build_note", "reallife_bld_hire_arm_note", "reallife_bld_hire_late_arm", "reallife_bld_next_give", "reallife_bld_notice_arm_handed", "reallife_bld_notice_arm_overdue",
            "reallife_bld_notice_npc_talks", "reallife_bld_notice_npc_done", "reallife_bld_notice_npc_lapsed", "reallife_bld_paper_npc_talks", "reallife_bld_paper_npc_done", "reallife_bld_quote_firm",
            "reallife_bld_quotes_contract_note", "reallife_bld_row_firm_sites", "reallife_bld_row_talks", "reallife_bld_tender_firm_note", "reallife_bld_test_absorb_give", "reallife_bld_test_absorb_tall",
            "reallife_bld_test_absorb_npc", "reallife_bld_value_firm_sites", "reallife_bld_value_penalty_none", "reallife_ui_cons_answer_floors_firm", "reallife_ui_cons_risk_full", "reallife_bld_firm_note"
        };
        string missing = null, unused = null, sources = string.Empty;
        foreach (string name in new[] { @"Construction\ConstructionDirector.Arm.cs", @"Construction\ConstructionDirector.AbsorbNpc.cs", @"Construction\BuilderDesk.cs", @"Construction\ConstructionApp.Hire.cs",
                     @"Construction\Live\ConstructionLive.Hire.cs", @"Construction\ConstructionApp.Projects.cs", @"Construction\Live\ConstructionLive.Projects.cs", @"Construction\ConstructionApp.Tenders.cs",
                     @"Construction\Live\ConstructionLive.Tenders.cs", @"Construction\ConstructionApp.Rivals.cs", @"Construction\Live\ConstructionLive.Rivals.cs", @"Construction\ConstructionDirector.Hire.cs",
                     @"Construction\ConstructionDirector.Projects.cs", @"Construction\ConstructionGuide.cs", @"Construction\ConstructionDirector.Absorb.cs", @"Construction\ConstructionDirector.Fit.cs" })
        {
            sources += ModSource(name);
        }
        foreach (string key in keys)
        {
            if (!words[0].TryGetValue(key, out string value) || value.Length == 0 || value.Contains('!') || value.Contains(';') || value.Contains((char)0x2014) || value.Contains((char)0x2013) || value.Contains(" - "))
            {
                missing = missing ?? key;
            }
            if (!sources.Contains("\"" + key + "\"") && !key.StartsWith("reallife_bld_test_absorb_", StringComparison.Ordinal) && key != "reallife_bld_firm_note" && key != "reallife_ui_cons_answer_floors_firm")
            {
                unused = unused ?? key;
            }
        }
        string tests = ModSource(@"Construction\ConstructionGuide.cs") + ModSource(@"Construction\ConstructionDirector.AbsorbTests.cs");
        Check(missing == null, "absorb arm texts: every new text of a firm's jobs and the builders' deals is in en.json, in the style: no exclamation mark, no semicolon, no dash (" + (missing ?? "all") + ")");
        Check(unused == null && tests.Contains("\"reallife_bld_test_absorb_give\"") && tests.Contains("\"reallife_bld_test_absorb_tall\"") && tests.Contains("\"reallife_bld_test_absorb_npc\"")
              && ModSource(@"Construction\ConstructionDirector.Arm.cs").Contains("FloorsFirmKey = \"reallife_ui_cons_answer_floors_firm\""), "absorb arm texts: every one of them is used by the code (" + (unused ?? "all") + ")");
        for (int l = 1; l < words.Length && l < 3; l++)
        {
            string wrong = null;
            foreach (string key in keys)
            {
                if (words[0].TryGetValue(key, out string en) && words[l].TryGetValue(key, out string value) && NamesOf(en) != NamesOf(value) && value != en)
                {
                    wrong = wrong ?? key;
                }
            }
            Check(wrong == null, "absorb arm texts: where " + codes[l] + ".json has one of them, it has the English names in curly brackets (" + (wrong ?? "all") + ")");
        }
        foreach (string key in new[] { "reallife_bld_notice_npc_talks", "reallife_bld_notice_npc_done", "reallife_bld_notice_npc_lapsed", "reallife_bld_notice_arm_handed", "reallife_bld_notice_arm_overdue", "reallife_bld_paper_npc_talks",
                     "reallife_bld_paper_npc_done", "reallife_bld_answer_given_firm" })
        {
            string text = words[0].TryGetValue(key, out string t) ? t : string.Empty;
            Check(text.Length > 0 && text.Length + 90 <= 240, "absorb arm texts: " + key + " stays under 240 characters with two long builders' names (" + text.Length + ")");
        }
        string page = words[0].TryGetValue("reallife_guide_construction", out string g) ? g : string.Empty;
        string guide = ModSource(@"Construction\ConstructionGuide.cs");
        int at = page.IndexOf("# Buying a rival builder", StringComparison.Ordinal), end = at < 0 ? -1 : page.IndexOf("\n# ", at + 5, StringComparison.Ordinal);
        string section = at >= 0 && end > at ? page.Substring(at, end - at) : string.Empty;
        Check(section.Contains("Give a firm a job") && section.Contains("<b>Give it to a firm</b>") && section.Contains("<b>Give you a job</b>") && section.Contains("buy each other")
              && words[0]["reallife_bld_button_give_builder"] == "Give it to a firm" && words[0]["reallife_bld_desk_ask_give"] == "Give you a job",
            "absorb arm texts: the Guide's section says how to give a firm a job, at the app and at the desk, and that builders buy each other, with the buttons' own names");
        foreach (string fact in new[] { "bld_arm_markup", "bld_npc_talks_days", "bld_npc_deals_most" })
        {
            Check(section.Contains("{" + fact + "}") && guide.Contains(".Fact(\"" + fact + "\""), "absorb arm texts: the Guide's figure {" + fact + "} is in its section and a fact of the feature list");
        }
        Check(!section.Contains('!') && !section.Contains(';') && !section.Contains((char)0x2014) && !section.Contains((char)0x2013), "absorb arm texts: the Guide's section keeps the style");
        string docs = AbsorbDocs();
        foreach (string heading in new[] { "Giving a contract to your own firm", "Builders buying builders", "What a firm does not do" })
        {
            Check(docs.Contains("#### " + heading) || docs.Contains("### " + heading), "absorb arm docs: docs/features/construction.md has the section " + heading);
        }
    }
}

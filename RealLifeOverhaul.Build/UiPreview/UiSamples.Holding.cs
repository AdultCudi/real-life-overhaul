using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Ui;

// The Group app's samples: the requirements of a player not ready and one who is, the paper in the tray, a signed group with a covered pool, a strained one, one that lost its seat, the
// companies with one picked, the deals with a feature's offers, the log, and the boards' talks from the pairs that can talk to the shareholders' vote. Names here are placeholders and never ship.
internal static partial class UiSamples
{
    public static readonly string[] HoldingStates =
    {
        "requirements", "ready", "drafted", "group", "group_strained", "unseated", "companies", "companies_pick", "companies_resting", "companies_merge", "companies_merged", "deals_empty", "deals_offers", "deals_merge", "deals_buy", "deals_buy_apart", "deals_buy_merged", "deals_startup", "deals_startup_firm", "deals_held", "synergies", "synergies_off", "log", "session", "off",
        "boards_none", "boards_pairs", "boards_talks", "boards_lost", "boards_notice", "boards_house", "boards_vote", "log_talks"
    };

    /// <summary>A recording stand-in for the director: each press says which action it was.</summary>
    public sealed class HoldingStub : IHoldingActions
    {
        public string Last;
        public int Count;

        private void Did(string what)
        {
            Last = what;
            Count++;
        }

        public void Draft() => Did("draft");
        public void Reseat() => Did("reseat");
        public void Discard() => Did("discard");
        public void Pool(string place, bool on) => Did(on ? "pool_in" : "pool_out");
        public void Go(string place, string name) => Did("go");
        public void GoHq() => Did("go_hq");
        public void DraftTarget(HoldingTarget target) => Did("draft_target");
        public void CycleJoin() => Did("cycle_join");
        public void DraftMerge(int a, int b) => Did("draft_merge");
        public void DraftDemerge(int entity) => Did("draft_demerge");
        public void OpenTalks(int a, int b) => Did("open_talks");
        public void Board(int button) => Did("board_" + button);
    }

    public static HoldingFacts HoldingFactsOf(string state)
    {
        var f = new HoldingFacts { Ready = state != "off", Level = 1000, Day = 140, Fee = HoldingCatalogue.IncorporateFee };
        if (state == "off")
        {
            f.OffKey = "reallife_hold_off_waiting";
            return f;
        }
        bool signed = state != "requirements" && state != "ready" && state != "drafted";
        bool met = state != "requirements";
        f.ShopsNow = met ? 5 : 3;
        f.TakingsNow = met ? 168000 : 90000;
        f.HasHq = true;
        f.BestHq = "Cedar Tower, 12 Bridge Street";
        f.BestHqPlace = "Bridge%20Street~12";
        f.Workstations = met ? 3 : 1;
        f.Diploma = met;
        f.Unlock = HoldingRules.Unlock(new UnlockInputs { Shops = f.ShopsNow, Takings = f.TakingsNow, HasHq = true, Workstations = f.Workstations, Diploma = met, InSession = state == "session" }, 1000);
        f.InSession = state == "session";
        f.CanDraft = !signed && f.Unlock.All;
        if (state == "drafted")
        {
            f.DraftKind = DraftKind.Incorporate;
            f.DraftLabel = f.BestHq;
            f.DraftPrice = HoldingCatalogue.IncorporateFee;
            f.DraftPriceNow = HoldingCatalogue.IncorporateFee;
            f.QuoteLeft = 9;
            f.DraftWhy = Refuse.None;
        }
        if (!signed && state != "session")
        {
            return f;
        }
        f.Signed = true;
        f.State = state == "unseated" ? GroupState.Unseated : GroupState.Seated;
        f.HqName = f.BestHq;
        f.HqPlace = f.BestHqPlace;
        f.UnseatLeft = state == "unseated" ? 21 : 0;
        f.Companies = 5;
        f.Subs = 5;
        f.Pool30 = state == "group_strained" ? -4200 : 18600;
        f.Strained = state == "group_strained";
        f.Covered = f.Pool30 > 0 && !f.Strained && f.State == GroupState.Seated;
        f.HeadDay = f.Strained ? 300 : 200;
        f.Capture = f.Strained ? 900 : 1000;
        f.HasBoard = true;
        f.BoardDue = state == "group";
        f.NextBoardIn = f.BoardDue ? 0 : 12;
        f.Course = RealLifeOverhaul.Economy.Holding.Course.Integrate;
        f.CourseLeft = 9;
        f.Takings30 = 168000;
        f.Profit30 = f.Strained ? -3100 : 21400;
        f.NegDays = f.Strained ? 15 : 0;
        f.Fee = HoldingCatalogue.IncorporateFee;
        string[] names = { "Corner Cafe", "Harbour Bakery", "Ridge Print Shop", "Lantern Studio", "Quill Books" };
        for (int i = 0; i < names.Length; i++)
        {
            bool resting = state == "companies_resting" && i == 1;
            f.SubList.Add(new HoldingSubFacts
            {
                Place = "Main%20Street~" + (i + 1), Name = names[i], Type = "ba:businesstype_coffeeshop", Company = names[i], Members = 1, Joined = 100 + i, Culture = i % 5, InPool = i != 3,
                Covered = f.Covered && i != 3, HasBooks = true, Pending = resting ? 0 : -1, RestLeft = resting ? 17 : 0, Takings30 = 42000 - i * 6000, Profit30 = (i == 2 && f.Strained ? -3500 : 4600 - i * 900),
                Result = i == 2 && f.Strained ? -180 : 150 - i * 20, Entity = i + 1, CompanyValue = 54000 - i * 6000, DemergeFee = 25000, DemergeWhy = DemergeWhy.NotMerged
            });
        }
        if (state == "companies_merged")
        {
            HoldingSubFacts first = f.SubList[0], second = f.SubList[1];
            second.Entity = first.Entity;
            first.Members = second.Members = 2;
            second.Company = first.Company;
            first.MembersText = second.MembersText = first.Name + ", " + second.Name;
            first.CompanyValue = second.CompanyValue = 102000;
            first.ClashLeft = second.ClashLeft = 12;
            first.IntegrationLeft = second.IntegrationLeft = 41;
            first.IntegrationDay = second.IntegrationDay = 340;
            first.DemergeWhy = second.DemergeWhy = DemergeWhy.TooSoon;
            first.DemergeWait = second.DemergeWait = 9;
            f.Companies = 4;
        }
        if (state == "companies_merge" || state == "companies_merged")
        {
            string[] kinds = { "Retail", "Food", "Office", "Leisure" };
            for (int i = 1; i < 4; i++)
            {
                f.Partners.Add(new HoldingPartner
                {
                    Entity = i + 1, Name = names[i], Place = "Main%20Street~" + (i + 1), Culture = kinds[i], Members = 1, Distance = i == 2 ? 2 : 1, Fee = 15000 + i * 900, Integration = 4000 + i * 200, Daily = 70 + i,
                    Saved = 24, Why = i == 3 ? MergeWhy.Rest : MergeWhy.Ok, Rest = i == 3 ? 17 : 0
                });
            }
            f.CompanyNow = 54000;
        }
        if (state == "deals_merge")
        {
            f.DraftKind = DraftKind.Merge;
            f.DraftLabel = names[0] + " and " + names[1];
            f.DraftPrice = 15900;
            f.DraftPriceNow = 15900;
            f.QuoteLeft = 11;
            f.DraftWhy = Refuse.None;
        }
        if (state == "synergies" || state == "synergies_off")
        {
            bool on = state == "synergies";
            f.Linked = on ? 4 : 0;
            f.Synergies.Add(new HoldingSynergyFacts { Kind = 0, Active = on, Count = 2, Param = 550, Last = 380, Total = 11800 });
            f.Synergies.Add(new HoldingSynergyFacts { Kind = 1, Active = on, Count = 4, Param = 20, Last = 0, Total = 740 });
            f.Synergies.Add(new HoldingSynergyFacts { Kind = 2, Active = on, Count = 4, Param = 50 });
            f.Synergies.Add(new HoldingSynergyFacts { Kind = 3, Active = false, Count = 0, Param = 0 });
            f.Capture = on ? 940 : 1000;
            f.SpanLoss = on ? 60 : 0;
        }
        if (state == "deals_offers")
        {
            f.Targets.Add(new HoldingTarget { Kind = HoldingCatalogue.ExtraKind, Key = "a", Name = "Bayside Bagels", Detail = "A rival's business, 3,900 a day", Price = 148000, Where = "Bay%20Road~4" });
            f.Targets.Add(new HoldingTarget { Kind = HoldingCatalogue.ExtraKind, Key = "b", Name = "North Wharf Deli", Detail = "A rival's business, 2,100 a day", Price = 92000, Blocked = true, Why = "You do not hold the diploma its business needs." });
        }
        if (state == "deals_buy" || state == "deals_buy_apart" || state == "deals_buy_merged" || state == "deals_startup" || state == "deals_startup_firm" || state == "deals_held")
        {
            f.WantDeals = true;
            f.Targets.Add(new HoldingTarget
            {
                Kind = (int)DraftKind.BuyBusiness, Key = "b:Bay%20Road~4", Name = "Bayside Bagels", Where = "Bay%20Road~4", Seller = "Harlow Foods", Daily = 3900, GrowthBp = 1400, Assets = 128000, Base = 148000,
                Fee = 2220, Price = 150220, Detail = "Harlow Foods. Takes 3,900 a day, +14% on last week."
            });
            f.Targets.Add(new HoldingTarget
            {
                Kind = (int)DraftKind.BuyBusiness, Key = "b:Dock%20Road~9", Name = "Dock Street Deli", Where = "Dock%20Road~9", Seller = "Harlow Foods", Daily = 2100, GrowthBp = -600, Assets = 70000, Base = 66000,
                Fee = 990, Price = 66990, Blocked = true, Why = "The group holds as many businesses as it can. Let one go before you buy another.", Detail = "Harlow Foods. Takes 2,100 a day, -6% on last week."
            });
            f.Targets.Add(new HoldingTarget
            {
                Kind = (int)DraftKind.BuyStartup, Key = "s:7", Name = "Brightline", Seller = "Mara Quill", Daily = 21000, Assets = 64000, Base = 330000, Fee = 4950, Back = 41000, Multiple = 8, Price = 334950,
                Extra = "Series A, business software", Detail = "Series A, business software. 21,000 a month, 64,000 in the bank."
            });
            f.HeldList.Add(new HoldingHeldFacts { Id = 3, Name = "Tallow Labs", Paid = 210000, Monthly = 26000, Dividend = 6500, In = 12 });
            f.HeldList.Add(new HoldingHeldFacts { Id = 4, Name = "Quartz Mail", Paid = 90000, Gone = true });
            f.Held = f.HeldList.Count;
        }
        if (state == "deals_buy_merged" || state == "deals_buy_apart" || state == "deals_startup" || state == "deals_startup_firm")
        {
            bool business = state == "deals_buy_merged" || state == "deals_buy_apart";
            bool apart = state == "deals_buy_apart" || state == "deals_startup";
            f.DraftKind = business ? DraftKind.BuyBusiness : DraftKind.BuyStartup;
            f.DraftLabel = business ? "Bayside Bagels, bought from Harlow Foods" : "Brightline, founded by Mara Quill";
            f.DraftPrice = business ? (apart ? 150220 : 165000) : 334950;
            f.DraftPriceNow = f.DraftPrice;
            f.QuoteLeft = 10;
            f.DraftWhy = Refuse.None;
            f.Purchase = business ? new PurchaseQuote { Base = 148000, Fee = 2220, Merge = apart ? 0 : 14780, Integration = apart ? 0 : 5920, Daily = apart ? 0 : 99, Total = f.DraftPrice }
                : new PurchaseQuote { Base = 330000, Fee = 4950, Total = 334950 };
            f.Joins.Add(new HoldingJoin { Kind = 0, Label = business ? "Kept apart, a company of its own" : "Held outright", Chosen = apart });
            if (business)
            {
                f.Joins.Add(new HoldingJoin { Kind = 1, Entity = 1, Label = "Corner Cafe", Merge = 14780, Daily = 99, Distance = 1, Why = MergeWhy.Ok, Chosen = !apart });
                f.Joins.Add(new HoldingJoin { Kind = 1, Entity = 2, Label = "Harbour Bakery", Merge = 15100, Daily = 101, Distance = 1, Why = MergeWhy.Rest, Rest = 17 });
            }
            else
            {
                f.Joins.Add(new HoldingJoin { Kind = 2, Place = "Main%20Street~4", Label = "Lantern Studio", Chosen = !apart });
            }
        }
        if (state == "deals_offers" || state == "group")
        {
            f.DraftKind = DraftKind.None;
        }
        if (state == "group_strained")
        {
            f.DraftKind = DraftKind.BuyBusiness;
            f.DraftLabel = "Bayside Bagels";
            f.DraftPrice = 148000;
            f.DraftPriceNow = 150000;
            f.QuoteLeft = 6;
            f.DraftWhy = Refuse.Strained;
        }
        if (state == "log")
        {
            string[] who = { "Corner Cafe", "Harbour Bakery", string.Empty, "Ridge Print Shop", string.Empty };
            LogKind[] kinds = { LogKind.Incorporated, LogKind.Joined, LogKind.Strained, LogKind.PoolOut, LogKind.Recovered };
            for (int i = 0; i < kinds.Length; i++)
            {
                f.LogList.Add(new HoldingLogFacts { Day = 140 - i * 6, Kind = kinds[i], Name = who[i], A = 20000 - i * 3000, B = 0 });
            }
        }
        if (state == "log_talks")
        {
            // what the boards' talks leave in the log: opened, merged, refused by a venture firm over its say, refused by shareholders nothing weighed against, and the three ways they end
            f.LogList.Add(new HoldingLogFacts { Day = 139, Kind = LogKind.TalksMerged, Name = "Lantern Studio + Quill Books", A = 83000, B = 612 });
            f.LogList.Add(new HoldingLogFacts { Day = 120, Kind = LogKind.TalksOpened, Name = "Lantern Studio and Quill Books", A = 2140000, B = 0 });
            f.LogList.Add(new HoldingLogFacts { Day = 96, Kind = LogKind.TalksRefused, Name = "Lantern Studio and Ridge Print Shop", A = BoardRules.Key(BoardRules.KindVc, 3), B = (int)BoardWant.Control });
            f.LogList.Add(new HoldingLogFacts { Day = 71, Kind = LogKind.TalksRefused, Name = "Lantern Studio and Ridge Print Shop", A = BoardRules.Key(BoardRules.KindPublic, 0), B = -1 });
            f.LogList.Add(new HoldingLogFacts { Day = 52, Kind = LogKind.TalksEnded, Name = "Lantern Studio and Corner Cafe", A = 0, B = 0 });
            f.LogList.Add(new HoldingLogFacts { Day = 44, Kind = LogKind.TalksEnded, Name = "Lantern Studio and Corner Cafe", A = 1, B = 0 });
            f.LogList.Add(new HoldingLogFacts { Day = 31, Kind = LogKind.TalksEnded, Name = "Lantern Studio and Corner Cafe", A = 2, B = 0 });
        }
        if (state.StartsWith("boards", StringComparison.Ordinal))
        {
            HoldingBoardsOf(f, state);
        }
        return f;
    }

    private static BoardGroup HoldingBody(int kind, int who, string name, int sides, int pull, int share, int after, long before, long worth, long cash = 0, long pref = 0, int seats = 0, int seatsAfter = 0)
    {
        return new BoardGroup
        {
            Kind = kind, Who = who, Name = name, Sides = sides, Pull = pull, Seats = seats, SeatsAfter = seatsAfter, Temper = 600, ValueBefore = before, ValueAfter = worth, CashIn = cash,
            PrefBefore = pref, PrefAfter = pref, ShareBeforeMille = share, ShareAfterMille = after
        };
    }

    // The Boards tab's facts, as the director fills them: no pair; pairs to pick from; talks with every term and every kind of owner; talks that would cost the player control,
    // with an opinion that does not back the premium; the shareholders' notice running; the notice run, with the meeting at the Exchange House or on the page.
    private static void HoldingBoardsOf(HoldingFacts f, string state)
    {
        BoardFacts b = f.Boards;
        f.WantBoards = true;
        b.Run = true;
        b.Desks = true;
        b.Options = 1;
        b.Day = f.Day;
        if (state == "boards_none")
        {
            return;
        }
        if (state == "boards_pairs")
        {
            b.Pairs.Add(new BoardPairFacts { A = 4, B = 5, NameA = "Lantern Studio", NameB = "Quill Books", Why = BoardWhy.Ok });
            b.Pairs.Add(new BoardPairFacts { A = 4, B = 3, NameA = "Lantern Studio", NameB = "Ridge Print Shop", Why = BoardWhy.Rest, Rest = 17 });
            b.Pairs.Add(new BoardPairFacts { A = 4, B = 1, NameA = "Lantern Studio", NameB = "Corner Cafe", Why = BoardWhy.NoFirm });
            return;
        }
        bool notice = state == "boards_notice" || state == "boards_house" || state == "boards_vote", lost = state == "boards_lost";
        int day = f.Day;
        var t = new BoardTalks
        {
            Id = 3, A = 4, B = 5, PlaceS = "Main%20Street~4", PlaceO = "Main%20Street~5", PremiumBp = lost ? 2000 : 500, CashBp = lost ? 0 : 2000, Seat = !lost, Staff = 1, Lines = 1,
            Opened = 120, Expires = 165, Opinion = lost ? 130 : 0, Sittings = notice ? 2 : 1, Next = notice ? 0 : lost ? 143 : day, State = notice ? TalksState.Notice : TalksState.Open,
            VoteDay = state == "boards_notice" ? day + 9 : day - 2, Last = notice ? SittingResult.Agreed : SittingResult.Adjourned, LastKind = BoardRules.KindVc, LastWho = 3,
            LastWant = lost ? -1 : (int)BoardWant.Control, LastDay = 134
        };
        var p = new BoardPlan
        {
            Why = BoardWhy.Ok,
            S = new BoardSide { Place = t.PlaceS, Name = "Lantern Software", Value = 1260000, ProfitDay = 2100, Debt = 90000, GrowthBp = 900, Listed = notice, Staff = 14, Capped = true },
            O = new BoardSide { Place = t.PlaceO, Name = "Quill Systems", Value = 880000, ProfitDay = 1100, Debt = 150000, GrowthBp = 1800, Staff = 9, Capped = true },
            Cash = lost ? 0 : 61600, RatioMille = lost ? 1340 : 1173, PlayerBeforeS = 620, PlayerBeforeO = lost ? 300 : 550, PlayerAfter = lost ? 470 : 612, ControlLost = lost, CoverS = 3100,
            CoverO = 2200, CoverJoint = 2800, PublicS = notice, Fee = 21400, Integration = 7490, OpinionFee = 10700, Overlap = true, SeatFree = true
        };
        p.Groups.Add(HoldingBody(BoardRules.KindPlayer, 0, string.Empty, 3, 1, 620, p.PlayerAfter, 1265200, p.PlayerAfter * 2140L));
        p.Groups.Add(HoldingBody(BoardRules.KindVc, 3, "Larchmont Ventures", 2, 2, 250, lost ? 124 : 96, 220000, lost ? 265000 : 205000, lost ? 0 : 55000, 150000, 0, lost ? 0 : 1));
        p.Groups.Add(HoldingBody(BoardRules.KindVc, 8, "Friends and family", 1, 1, 80, 46, 100800, 98000));
        p.Groups.Add(HoldingBody(BoardRules.KindFounders, 0, string.Empty, 1, 1, 220, 126, 277200, 269600));
        p.Groups.Add(HoldingBody(BoardRules.KindPool, 0, string.Empty, 3, 2, 80, 72, 151000, 154100));
        if (notice)
        {
            p.Groups.Add(HoldingBody(BoardRules.KindPublic, 0, string.Empty, 1, 1, 180, 103, 226800, 220400));
        }
        f.TalksStand = true;
        b.Stand = true;
        b.Talks = t;
        b.NameA = "Lantern Studio";
        b.NameB = "Quill Books";
        b.Plan = p;
        b.Why = BoardWhy.Ok;
        b.SittingsLeft = Math.Max(0, HoldingCatalogue.TalksSittingsMost - t.Sittings);
        b.NextIn = Math.Max(0, t.Next - day);
        b.ExpiresIn = Math.Max(0, t.Expires - day);
        b.VoteIn = notice ? Math.Max(0, t.VoteDay - day) : 0;
        b.Backed = BoardRules.Backed(t.Opinion, t.PremiumBp, day);
        b.Advised = t.Opinion > 0 && day <= t.Opinion + HoldingCatalogue.OpinionDays;
        b.AtHouse = state != "boards_vote";
        b.HouseWords = "1 Exchange Place";
        b.RunName = p.S.Name;
        b.JoinName = p.O.Name;
        b.Fee = p.Fee;
        b.Cash = p.Cash;
        b.OpinionFee = p.OpinionFee;
        b.Integration = p.Integration;
        b.Daily = HoldingRules.IntegrationDaily(p.Integration);
        b.PublicToo = p.PublicS;
        b.CanSwap = !p.PublicS && t.State == TalksState.Open;
        var verdicts = new List<BoardVerdict>();
        BoardRules.Verdicts(p, t, BoardRules.EmphasisNone, day, verdicts);
        b.Overall = BoardRules.Overall(verdicts, false);
        b.ChanceVote = 1000;
        for (int i = 0; i < verdicts.Count; i++)
        {
            BoardVerdict v = verdicts[i];
            BoardGroup g = p.Groups[i];
            b.ChanceVote = v.Votes ? v.Chance : b.ChanceVote;
            b.Owners.Add(new BoardOwnerFacts
            {
                Name = g.Name, Kind = v.Kind, Who = v.Who, Pull = g.Pull, Chance = v.Chance, Lean = v.Lean, Want = v.Want, Against = v.Against, ScoreWant = v.ScoreWant, ScoreAgainst = v.ScoreAgainst,
                Required = v.Required, Votes = v.Votes, ValueBefore = g.ValueBefore, ValueAfter = g.ValueAfter, CashIn = g.CashIn, ShareBeforeMille = g.ShareBeforeMille,
                ShareAfterMille = g.ShareAfterMille, Seats = g.Seats, SeatsAfter = g.SeatsAfter
            });
        }
    }

    public static VentModel Holding(UiWords t, string state, VentView view = null, IHoldingActions act = null)
    {
        VentWords w = VentWordsOf(t);
        HoldingFacts f = HoldingFactsOf(state);
        view = view ?? new VentView();
        switch (state)
        {
            case "ready":
            case "requirements":
            case "drafted":
            case "group":
            case "group_strained":
            case "unseated":
            case "session":
            case "off":
                view.Tab = HoldingPages.TabOverview;
                break;
            case "companies":
                view.Tab = HoldingPages.TabCompanies;
                break;
            case "companies_merge":
            case "companies_merged":
                view.Tab = HoldingPages.TabCompanies;
                view.Pick = HoldingPages.SubKey + "Main%20Street~1";
                view.S1 = HoldingPages.SubKey + "Main%20Street~1|2";
                break;
            case "synergies":
            case "synergies_off":
                view.Tab = HoldingPages.TabSynergies;
                break;
            case "companies_pick":
            case "companies_resting":
                view.Tab = HoldingPages.TabCompanies;
                view.Pick = HoldingPages.SubKey + (state == "companies_resting" ? "Main%20Street~2" : "Main%20Street~3");
                break;
            case "deals_empty":
            case "deals_offers":
            case "deals_merge":
            case "deals_buy":
            case "deals_buy_apart":
            case "deals_buy_merged":
            case "deals_startup":
            case "deals_startup_firm":
            case "deals_held":
                view.Tab = HoldingPages.TabDeals;
                if (state == "deals_buy" || state == "deals_held")
                {
                    view.Pick = HoldingPages.DealKey + (state == "deals_buy" ? "b:Bay%20Road~4" : "s:7");
                }
                break;
            case "log":
            case "log_talks":
                view.Tab = HoldingPages.TabLog;
                break;
            case "boards_none":
            case "boards_pairs":
            case "boards_talks":
            case "boards_lost":
            case "boards_notice":
            case "boards_house":
            case "boards_vote":
                view.Tab = HoldingPages.TabBoards;
                break;
        }
        var m = new VentModel();
        HoldingPages.Fill(m, view, f, act ?? new HoldingStub(), w);
        return m;
    }
}

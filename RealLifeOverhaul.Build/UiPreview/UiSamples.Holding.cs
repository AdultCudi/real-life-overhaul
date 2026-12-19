using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Ui;

// The Group app's samples: the requirements of a player not ready and one who is, the paper in the tray, a signed group with a covered pool, a strained one, one that lost its seat, the
// companies with one picked, the deals with a feature's offers and the log. Names here are placeholders and never ship.
internal static partial class UiSamples
{
    public static readonly string[] HoldingStates =
    {
        "requirements", "ready", "drafted", "group", "group_strained", "unseated", "companies", "companies_pick", "companies_resting", "companies_merge", "companies_merged", "deals_empty", "deals_offers", "deals_merge", "deals_buy", "deals_buy_apart", "deals_buy_merged", "deals_startup", "deals_startup_firm", "deals_held", "synergies", "synergies_off", "log", "session", "off"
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
        return f;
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
                view.Tab = HoldingPages.TabLog;
                break;
        }
        var m = new VentModel();
        HoldingPages.Fill(m, view, f, act ?? new HoldingStub(), w);
        return m;
    }
}

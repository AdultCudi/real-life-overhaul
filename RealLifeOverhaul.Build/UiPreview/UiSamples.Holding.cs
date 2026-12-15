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
        "requirements", "ready", "drafted", "group", "group_strained", "unseated", "companies", "companies_pick", "companies_resting", "deals_empty", "deals_offers", "log", "session", "off"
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
                Result = i == 2 && f.Strained ? -180 : 150 - i * 20
            });
        }
        if (state == "deals_offers")
        {
            f.Targets.Add(new HoldingTarget { Kind = HoldingCatalogue.ExtraKind, Key = "a", Name = "Bayside Bagels", Detail = "A rival's business, 3,900 a day", Price = 148000, Where = "Bay%20Road~4" });
            f.Targets.Add(new HoldingTarget { Kind = HoldingCatalogue.ExtraKind, Key = "b", Name = "North Wharf Deli", Detail = "A rival's business, 2,100 a day", Price = 92000, Blocked = true, Why = "You do not hold the diploma its business needs." });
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
            case "companies_pick":
            case "companies_resting":
                view.Tab = HoldingPages.TabCompanies;
                view.Pick = HoldingPages.SubKey + (state == "companies_resting" ? "Main%20Street~2" : "Main%20Street~3");
                break;
            case "deals_empty":
            case "deals_offers":
                view.Tab = HoldingPages.TabDeals;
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

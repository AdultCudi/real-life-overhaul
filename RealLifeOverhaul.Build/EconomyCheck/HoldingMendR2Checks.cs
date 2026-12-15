using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Tech;

// Checks for the second review of the holding company (run with --holding): a rival's business is never bought for less than the lease's end pays back, the desk sessions' free desk is one of
// the requirements, a startup held stops growing at the bar of its next round, the end of a sitting stops fast forward before BizMan can open, and a takeover the game could not finish is
// not paid for.
internal static partial class Program
{
    private static void HoldingMendR2All()
    {
        HoldingR2RefundChecks();
        HoldingR2DeskChecks();
        HoldingR2CeilingChecks();
        HoldingR2SourceChecks();
        HoldingR2PoolButtonChecks();
    }

    // ------------------------------------------------------------------------------------------------- the pool button

    private static void HoldingR2PoolButtonChecks()
    {
        bool asks = true, takesBack = true, kept = true;
        for (int i = 0; i < 2; i++)
        {
            var f = new HoldingFile { Incorporated = 1 };
            var s = new HoldingSub { Place = "a:1", InPool = i == 1 };
            f.Subs.Add(s);
            // A press asks for the other side, a second press takes it back, and nothing is owed for it: a third press may ask again.
            asks &= HoldingRules.RequestPool(f, s.Place, HoldingView.PoolAsks(s.Pending, s.InPool), 10) == PoolAnswer.Ok && s.Pending == (s.InPool ? 0 : 1);
            takesBack &= HoldingRules.RequestPool(f, s.Place, HoldingView.PoolAsks(s.Pending, s.InPool), 10) == PoolAnswer.Ok && s.Pending == -1;
            kept &= s.InPool == (i == 1) && HoldingRules.RequestPool(f, s.Place, HoldingView.PoolAsks(s.Pending, s.InPool), 10) == PoolAnswer.Ok && s.Pending >= 0;
        }
        Check(asks && takesBack && kept, "holding pool button: a press asks for the other side of the pool, the next takes the switch back and the business stays where it was, and it may be asked again at once");
        Check(ModSource(@"Economy\Holding\HoldingApp.Pages.cs").Contains("HoldingView.PoolAsks(s.Pending, s.InPool)") && ModSource(@"Ui\Ventures\HoldingPages.cs").Contains("HoldingView.PoolAsks(s.Pending, s.InPool)"),
            "holding pool button: both interfaces ask by that one rule");
    }

    // ------------------------------------------------------------------------------------------------- no buying a business to hand it back

    private static void HoldingR2RefundChecks()
    {
        // A young business with no takings: the game's price is only its fittings at the accept rate (0.65 at the best), and the lease's end pays 0.75 of them and a deposit nobody paid.
        long fittings = 100000, deposit = 30000, refund = fittings * 75 / 100 + deposit;
        long takeover = fittings * 65 / 100;
        Check(HoldingRules.BusinessPrice(takeover, -10000, 0) < refund, "holding refund: without the floor the best case of the game's price is under what ending the lease pays back");
        long price = HoldingRules.BusinessPrice(takeover, -10000, refund);
        Check(price == refund * HoldingCatalogue.RefundOverBp / 10000 && price > refund, "holding refund: the price is lifted over what ending the lease pays back, so handing it back is a loss");
        bool never = true, notLower = true;
        for (long t = 0; t <= 600000; t += 2999)
        {
            for (int bp = -10000; bp <= 100000; bp += 3331)
            {
                for (long r = 0; r <= 400000; r += 19997)
                {
                    long p = HoldingRules.BusinessPrice(t, bp, r);
                    never &= p >= r + r / 20;
                    notLower &= p >= HoldingRules.BusinessPrice(t, bp, 0);
                }
            }
        }
        Check(never && notLower, "holding refund: a business never costs under the lease's payback by a margin, and never less than the price by the game's takeover and growth");
        Check(HoldingRules.BusinessPrice(500000, 0, 40000) == 500000 && HoldingRules.BusinessPrice(500000, 0, 0) == 500000 && HoldingRules.BusinessPrice(0, 0, -5) == 0,
            "holding refund: a business that takes money, an unknown payback and a negative one change nothing");
        Check(HoldingRules.BusinessPrice(0, 0, long.MaxValue / 20000) > 0, "holding refund: the largest payback does not overflow");
    }

    // ------------------------------------------------------------------------------------------------- the owner's desk

    private static void HoldingR2DeskChecks()
    {
        Check(HoldingRules.DesksMet(2, 0) && HoldingRules.DesksMet(2, 1) && HoldingRules.DesksMet(5, 4) && !HoldingRules.DesksMet(2, 2) && !HoldingRules.DesksMet(1, 0) && !HoldingRules.DesksMet(0, 0)
              && !HoldingRules.DesksMet(5, 5), "holding desk: two workstations and one that nobody is rostered at, and no fewer");
        var met = new UnlockInputs { Shops = 4, Takings = 120000, HasHq = true, Workstations = 2, Diploma = true, Question = false, TaxLate = false, InSession = false };
        Check(HoldingRules.Unlock(met, PriceRules.Start).All, "holding desk: an HQ with two desks and nobody rostered meets the requirements as it did");
        met.OnRota = 1;
        Check(HoldingRules.Unlock(met, PriceRules.Start).All, "holding desk: one desk of two on the rota still leaves the owner's desk");
        met.OnRota = 2;
        UnlockResult none = HoldingRules.Unlock(met, PriceRules.Start);
        Check(!none.Desks && !none.All, "holding desk: two desks, both on the rota, leave the owner's desk missing, as the desk sessions find it");
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        if (en == null)
        {
            Check(false, "holding desk: en.json is read");
            return;
        }
        HoldingWords words = (key, pairs) =>
        {
            string said = en.TryGetValue(key, out string v) ? v : "?" + key;
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                said = said.Replace("{" + pairs[i] + "}", pairs[i + 1]);
            }
            return said;
        };
        var facts = new HoldingFacts { Ready = true, ShopsNow = 4, TakingsNow = 120000, HasHq = true, BestHq = "Main Street 1", Workstations = 2, Diploma = true, Unlock = none };
        var lines = new List<HoldingLine>();
        HoldingView.Requirements(facts, words, n => n.ToString(System.Globalization.CultureInfo.InvariantCulture), lines);
        Check(lines.Count == 7 && lines[3].Value == "2 of 2, but all on the rota" && !lines[3].Met,
            "holding desk: the requirement row says that the desks are all on the rota instead of ticking 2 of 2 and stopping there");
        facts.Workstations = 1;
        facts.Unlock = HoldingRules.Unlock(new UnlockInputs { Shops = 4, Takings = 120000, HasHq = true, Workstations = 1, OnRota = 0, Diploma = true }, PriceRules.Start);
        lines.Clear();
        HoldingView.Requirements(facts, words, n => n.ToString(System.Globalization.CultureInfo.InvariantCulture), lines);
        Check(lines[3].Value == "1 of 2" && !lines[3].Met, "holding desk: too few desks still read as a count");
        string guide = en.TryGetValue("reallife_guide_economy_holding", out string g) ? g : string.Empty;
        Check(guide.Contains("nobody on the rota") && guide.Contains("{hold_refund_over}") && guide.Contains("{hold_pays_low}") && guide.Contains("raise its next round"),
            "holding desk: the Guide names the free desk, the payback floor, the break even and the ceiling of a held startup");
    }

    // ------------------------------------------------------------------------------------------------- a held startup stops at the bar of its next round

    private static void HoldingR2CeilingChecks()
    {
        bool each = true;
        for (int stage = 0; stage < (int)RoundStage.Count; stage++)
        {
            long bar = VentureCatalogue.RoundBar[Math.Min((int)RoundStage.Count - 1, stage + 1)];
            each &= VentureRules.HeldCeiling(stage) == bar;
        }
        Check(each && VentureRules.HeldCeiling(-3) == VentureCatalogue.RoundBar[0], "holding ceiling: the ceiling is the next round's bar, the last stage's own for the last");
        Startup s = HoldingStartupOf((int)RoundStage.Seed, 2000000, 300000000, 12000000);
        VentureRules.TakeOver(s, VentureRules.BuyPrice(s, 9), null, out _);
        long ceiling = VentureRules.HeldCeiling(s.Stage);
        bool under = true, steady = true;
        long was = s.Mrr;
        for (int day = 1; day <= 3000; day++)
        {
            VentureRules.HeldDay(s, 0, 1600);
            under &= s.Mrr <= ceiling;
            steady &= s.Mrr >= was;
            was = s.Mrr;
        }
        Check(under && steady && s.Mrr == ceiling, "holding ceiling: eight years of the best market take a startup up to its ceiling and no further");
        Startup over = HoldingStartupOf((int)RoundStage.Seed, ceiling * 3, 300000000, 0);
        VentureRules.HeldDay(over, 0, 1600);
        Check(over.Mrr == ceiling * 3, "holding ceiling: a startup already over its bar is left where it is, never cut down");
        long monthly = HoldingRules.HeldDividend(ceiling);
        Check(monthly > 0 && monthly <= ceiling / 4 + 1, "holding ceiling: the dividend at the ceiling is a quarter of the bar a month and no more");
    }

    // ------------------------------------------------------------------------------------------------- the places the mends stand

    private static void HoldingR2SourceChecks()
    {
        string panel = ModSource(@"Sessions\SessionPanel.cs"), rivals = ModSource(@"Economy\Services\ServicesGame.Rivals.cs"), link = ModSource(@"Wiring\Wiring.HoldingDeals.cs");
        string facts = ModSource(@"Economy\Holding\HoldingDirector.Facts.cs"), acquire = ModSource(@"Economy\Holding\HoldingDirector.Acquire.cs"), game = ModSource(@"Economy\Holding\HoldingGame.cs");
        int stop = panel.IndexOf("StopFastForward();", StringComparison.Ordinal), held = panel.IndexOf("_director.Held(Def, _choices);", StringComparison.Ordinal);
        Check(stop > 0 && held > stop && panel.Contains("uis.gameSpeed.isFastForwarding = false;"),
            "holding source: a sitting ends its fast forward before the paper is signed, so BizMan's pause is not undone a frame later");
        int may = rivals.IndexOf("public static bool MayBuy(", StringComparison.Ordinal), buy = rivals.IndexOf("public static bool Buy(", StringComparison.Ordinal);
        int controller = rivals.IndexOf("city.FindCityBuildingController(address) == null", may, StringComparison.Ordinal);
        Check(may > 0 && controller > may && controller < buy, "holding source: a takeover the game could not finish (no scene object for the building) is refused before anything is paid");
        Check(link.Contains("Refund = ServicesGame.LeaseBack(reg)") && rivals.Contains("BuildingHelper.CalculateDeposit(reg)") && rivals.Contains("ItemHelper.sellingMultiplier"),
            "holding source: the payback of the lease's end is read from the game's own deposit and selling rate");
        string priced = "HoldingRules.BusinessPrice(r.Takeover, r.GrowthBp, r.Refund)";
        Check(acquire.Split(new[] { priced }, StringSplitOptions.None).Length == 4 && !acquire.Contains("BusinessPrice(r.Takeover, r.GrowthBp)"),
            "holding source: the list, the draft and the price now all take the payback into the price");
        Check(facts.Contains("PriceNow(f.Draft) : f.Draft.Price") && game.Contains("Workstations(reg, out int onRota)"),
            "holding source: the Planner shows the price the desk takes and the HQ is read with the desks on the rota");
    }
}

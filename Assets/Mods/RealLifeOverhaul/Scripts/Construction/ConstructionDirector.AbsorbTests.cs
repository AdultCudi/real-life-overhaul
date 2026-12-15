using System;
using System.Globalization;

namespace RealLifeOverhaul.Construction
{
    /// <summary>
    /// The test of buying a rival builder (Options > Tests, Construction; docs/features/construction.md, "Buying a rival builder"). It works from
    /// anywhere at any time, with or without a company: it buys the city's builders free of charge, one at a time through the real code and with
    /// no word to the stock market, until the field rule refuses the next, checks who owns whom, the field, the Rivals page's words, the keep and
    /// that the builders bought are gone from a project's quotes, writes one "Construction check (absorb: ...)" line ending PASS or FAIL, and
    /// puts every owner back as it was. A public static method, so a test runner can call it without a press of its own.
    /// </summary>
    public sealed partial class ConstructionDirector
    {
        private const string AbsorbCheck = "Construction check (absorb: ";   // each line goes on with its test's name and ")"

        /// <summary>Test: builders bought free of charge now, up to the field rule, checked, and put back.</summary>
        public static bool TestAbsorbNow()
        {
            const string test = "builders bought now";
            ConstructionDirector d = Instance;
            if (d == null || !ModState.Loaded || SaveGameManager.Current == null || !d._loaded)
            {
                TestRefusals.Tell(Logger, AbsorbCheck + test + ")", TestRefusal.NotLoaded);
                Logger?.Warn(AbsorbCheck + test + "): the construction game has not read this save yet: FAIL.");
                return false;
            }
            if (!d.Running || !Settings.ConstructionAbsorb)
            {
                TestRefusals.Tell(Logger, AbsorbCheck + test + ")", TestRefusal.FeatureOff);
                Logger?.Warn(AbsorbCheck + test + "): buying rival builders is off in the options: FAIL.");
                return false;
            }
            if (GoingPublic.InSession)
            {
                return Failed(AbsorbCheck, test, "reallife_bld_test_session_city", "a Going Public session is on: no builder is bought in one");
            }
            try
            {
                return d.AbsorbThrough(test);
            }
            catch (Exception e)
            {
                d.Fault("a test (" + test + ")", e);
                return false;
            }
        }

        // Every independent builder bought for nothing in turn, until the next is refused for the field; then every owner back as it was.
        private bool AbsorbThrough(string test)
        {
            int builders = BuildCatalogue.RivalCount;
            var was = new int[builders];
            var day = new int[builders];
            var paid = new long[builders];
            for (int r = 0; r < builders; r++)
            {
                was[r] = _state.Rivals[r].Owner;
                day[r] = _state.Rivals[r].OwnerDay;
                paid[r] = _state.Rivals[r].Paid;
            }
            int free = Field();
            if (free <= AbsorbRules.FieldLeast)
            {
                return Failed(AbsorbCheck, test, "reallife_bld_answer_absorb_field", "the field is at its least already (" + free + " independent builders): nothing is left to buy");
            }
            var project = new ProjectFile { Id = -1, Kind = ProjectKind.Plot, Use = BuildUse.Offices, Area = 1800, Storeys = 4, Estimate = 4000000L * ConstructionGame.Prices / 1000L };
            string refused = null;
            int bought = 0, first = -1;
            bool tags = true, quotes = true, keep = true, ownersRight = true;
            long keepSum = 0L;
            for (int r = 0; r < builders && refused == null; r++)
            {
                if (Owner(r) != AbsorbRules.Free)
                {
                    continue;
                }
                string answer = Absorb(r, true);
                if (answer != "reallife_bld_answer_absorbed")
                {
                    refused = answer;
                    break;
                }
                bought++;
                first = first < 0 ? r : first;
                ownersRight &= Owner(r) == AbsorbRules.Player && IsFirm(r) && Field() == free - bought;
                tags &= OwnerTag(r).Length > 0 && AbsorbQuote(r, out long price, out long perDay) && price > 0L && perDay == AbsorbRules.KeepDay(BuildCatalogue.RivalCrews[r], ConstructionGame.Prices);
                keepSum += AbsorbRules.KeepDay(BuildCatalogue.RivalCrews[r], ConstructionGame.Prices);
                int count = Quotes(project, _quotes);
                int cheapest = CommissionRules.Cheapest(_quotes, count), fastest = CommissionRules.Fastest(_quotes, count), best = TenderRules.Winner(_quotes, count);
                quotes &= count == builders && TenderRules.IsNoBid(_quotes[r]) && cheapest >= 0 && fastest >= 0 && best >= 0 && !TenderRules.IsNoBid(_quotes[best]) && Owner(cheapest) == 0;
                keep &= KeepOf(r) == AbsorbRules.KeepDay(BuildCatalogue.RivalCrews[r], ConstructionGame.Prices) * AbsorbRules.KeepEvery;
            }
            bool refusal = refused == "reallife_bld_answer_absorb_field" && Field() == AbsorbRules.FieldLeast && bought == free - AbsorbRules.FieldLeast;
            keep &= FirmsKeepDay() == keepSum && FirmCount() == bought;
            string line = bought + " builder(s) bought free of charge from the " + free + " independent, the field left at " + Field() + ", " + (refusal ? "the next refused for the field"
                : "the next not refused for the field (" + (refused ?? "none") + ")") + ", " + (ownersRight ? "owners" : "wrong owners") + ", " + (tags ? "tags and prices" : "wrong tags or prices")
                + ", " + (quotes ? "gone from a project's quotes" : "still in a project's quotes")
                + ", " + (keep ? "the keep " + keepSum.ToString(CultureInfo.InvariantCulture) + " a day" : "wrong keep");
            bool pass = bought > 0 && refusal && ownersRight && tags && quotes && keep;
            for (int r = 0; r < builders; r++)
            {
                _state.Rivals[r].Owner = was[r];
                _state.Rivals[r].OwnerDay = day[r];
                _state.Rivals[r].Paid = paid[r];
            }
            bool back = Field() == free && FirmCount() == CountOwned(was);
            pass &= back;
            Logger?.Warn(AbsorbCheck + test + "): " + line + ", " + (back ? "every owner put back" : "owners not put back") + (pass ? ": PASS." : ": FAIL."));
            TestDone("builders bought for nothing and given back", TabRivals, first + 1);
            return pass;
        }

        // The builders a snapshot of owners has as the player's.
        private static int CountOwned(int[] owners)
        {
            int n = 0;
            for (int i = 0; i < owners.Length; i++)
            {
                n += owners[i] == AbsorbRules.Player ? 1 : 0;
            }
            return n;
        }
    }
}

using System;
using RealLifeOverhaul;

// Justice's rules mended (Scripts/Justice/JusticeLaw.cs, JusticeState.cs): a charge's evidence nudge is -0.05 to 0.05 whatever the case's seed
// (the sum of the charge's hash and the seed no longer wraps negative and tilts half the cases weaker); an appeal's window runs from the release
// when a term of prison comes first, so a long sentence can still be appealed; two charges with sums that join one case keep the larger sum;
// and the car left behind stays in the save once the term is over, until it has been seen to.
internal static partial class Program
{
    private static void JusticeFixes()
    {
        JusticeNudge();
        JusticeAppealWindow();
        JusticeJoinedSum();
        JusticePrisonCar();
    }

    private static void JusticeNudge()
    {
        string[] charges = { JusticeLaw.TaxEvasion, JusticeLaw.InvestorFraud, JusticeLaw.Violation, "hit_and_run", "fled_scene" };
        float least = 1f, most = -1f, sum = 0f;
        int count = 0, belowDesign = 0;
        int[] seeds = { 0, 1, 12345, 1 << 20, int.MaxValue, int.MaxValue - 1, 1073741823, 1073741824, 2000000000, -1, int.MinValue, -2000000000 };
        foreach (string id in charges)
        {
            for (int i = 0; i < seeds.Length; i++)
            {
                float nudge = JusticeLaw.Nudge(id, seeds[i]);
                least = Math.Min(least, nudge);
                most = Math.Max(most, nudge);
                belowDesign += nudge < -0.0501f ? 1 : 0;
            }
            for (int seed = int.MaxValue - 2000; seed < int.MaxValue; seed++)   // the top of the range, where the int sum used to wrap
            {
                sum += JusticeLaw.Nudge(id, seed);
                count++;
            }
        }
        Check(belowDesign == 0 && least >= -0.0501f && most <= 0.0501f,
            "justice nudge: a charge's evidence is nudged by -0.05 to 0.05 for any seed, seeds near the top of the range too (" + least.ToString("0.00") + " to " + most.ToString("0.00") + ")");
        Check(Math.Abs(sum / count) < 0.01f, "justice nudge: the nudge averages none over a run of seeds, so no case is tilted weaker (mean " + (sum / count).ToString("0.000") + ")");
        Check(JusticeLaw.Nudge(JusticeLaw.TaxEvasion, 777) == JusticeLaw.Nudge(JusticeLaw.TaxEvasion, 777) && JusticeLaw.Nudge(JusticeLaw.TaxEvasion, 777) == ((JusticeLaw.Hash(JusticeLaw.TaxEvasion) + 777) % 11 - 5) / 100f,
            "justice nudge: a seed that did not wrap gives the nudge it always gave, so a saved case is unchanged");
        Check(TextsSource("Justice/JusticeDirector.Cases.cs").Contains("JusticeLaw.Nudge(id, c.Seed)") && !TextsSource("Justice/JusticeDirector.Cases.cs").Contains("JusticeLaw.Hash(id) + c.Seed"),
            "justice nudge: the case code takes the nudge from the long sum, never from an int one");
    }

    private static void JusticeAppealWindow()
    {
        Check(JusticeLaw.AppealLastDay(50, 0) == 50 + JusticeLaw.AppealWindowDays && JusticeLaw.AppealLastDay(50, 7) == 50 + 7 + JusticeLaw.AppealWindowDays
              && JusticeLaw.AppealLastDay(50, -3) == 50 + JusticeLaw.AppealWindowDays,
            "justice appeal: the window is three days from the verdict, and from the release when a term of prison comes first");
        JusticeState.Clear();
        JusticeCase noPrison = new JusticeCase { Number = 1, Stage = CaseStage.Closed, Outcome = CaseOutcome.Convicted, ClosedDay = 50 };
        JusticeCase prison = new JusticeCase { Number = 2, Stage = CaseStage.Closed, Outcome = CaseOutcome.Convicted, ClosedDay = 50, PrisonImposed = 7 };
        JusticeState.Cases.Add(noPrison);
        Check(JusticeState.Appealable(53) == noPrison && JusticeState.Appealable(54) == null, "justice appeal: a conviction with no prison can be appealed for three days and no longer");
        JusticeState.Cases.Clear();
        JusticeState.Cases.Add(prison);
        Check(JusticeState.Appealable(60) == prison && JusticeState.Appealable(57) == prison && JusticeState.Appealable(61) == null,
            "justice appeal: a seven-day sentence can still be appealed on its release and for three days after (it was past the window on release)");
        prison.Appealed = true;
        Check(JusticeState.Appealable(55) == null, "justice appeal: the one appeal a conviction allows is still one");
        JusticeState.Clear();
    }

    private static void JusticeJoinedSum()
    {
        Check(JusticeLaw.JoinedSum(0, 50000) == 50000 && JusticeLaw.JoinedSum(50000, 5000) == 50000 && JusticeLaw.JoinedSum(50000, 0) == 50000
              && JusticeLaw.JoinedSum(5000, 50000) == 50000 && JusticeLaw.JoinedSum(0, -40) == 0,
            "justice sums: a charge joined to a case that tells a sum keeps the larger, never a smaller, a later or a nothing");
    }

    private static void JusticePrisonCar()
    {
        JusticeState.Clear();
        JusticeState.PrisonTotal = JusticeState.PrisonOriginal = 5;
        JusticeState.PrisonServed = 5;
        JusticeState.PrisonCase = 3;
        JusticeState.PrisonCar = "car-1";
        JusticeState.PrisonSeen = "x";
        JusticeState.ReleasePrison();
        Check(!JusticeState.InPrison && JusticeState.PrisonTotal == 0 && JusticeState.PrisonCase == 0 && JusticeState.PrisonSeen.Length == 0 && JusticeState.PrisonCar == "car-1",
            "justice prison car: a release clears the term and keeps the car's id until it has been seen to");
        JusticeState.Parse(JusticeState.Write());
        Check(JusticeState.PrisonCar == "car-1" && !JusticeState.InPrison, "justice prison car: a save made after the release still carries the car's id, to be seen to after a load");
        JusticeState.ClearPrison();
        Check(JusticeState.PrisonCar.Length == 0, "justice prison car: a term cleared for another reason leaves no car's id behind");
        JusticeState.Clear();

        string stay = TextsSource("Justice/PrisonStay.cs");
        string serve = MethodText(stay, "public IEnumerator Serve()");
        Check(serve.Contains("ReturnCar(_summaryServed);   // the summary is not shown") && MethodText(stay, "private void Release()").Contains("JusticeState.ReleasePrison();")
              && MethodText(stay, "public void SeeToLeftCar()").Contains("JusticeState.InPrison") && MethodText(stay, "public void SeeToLeftCar()").Contains("BuildingManager.IsInsideBuilding"),
            "justice prison car: the car is seen to when the term is cut short too, and again after a load once the player is out in the open and on foot");
        string director = TextsSource("Justice/JusticeDirector.cs");
        Check(director.Contains("_prison.SeeToLeftCar();") && MethodText(director, "private void Watchdog()").Contains("JusticeState.ReleasePrison();"),
            "justice prison car: the director asks once a second, and the watchdog's release keeps the car's id");
    }
}

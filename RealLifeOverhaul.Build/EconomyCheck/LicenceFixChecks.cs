using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// Faults found in the licences, the loyalty cards and the sickness's drain: the school's desks and the police-stop handling put back
// after Reset data, the renewal pitch's term, the card of a kept drive, the heavy paper's own result page, the hour a load counted
// twice, a spent scheme's stale place in the live map, and the sickness's drain on a load.
internal static partial class Program
{
    private static void LicenceFixes()
    {
        string school = ModSource(@"Licences\Driving\DrivingSchool.cs"), director = ModSource(@"Licences\LicenceDirector.cs");
        string dispose = MemberText(school, "public void Dispose()");
        Check(dispose.Contains("_searched = false;") && dispose.Contains("_next = 0;") && dispose.Contains("_again = 0;"),
            "licence fix: the desks' clean-up lets the schools be searched afresh, so the desks and boards come back after Reset data");
        string slow = MemberText(director, "private void Slow(float now)");
        int load = slow.IndexOf("LicenceState.Load(", StringComparison.Ordinal), attach = slow.IndexOf("_enforcement.Attach();", StringComparison.Ordinal);
        Check(load > 0 && attach > load && director.Contains("_enforcement = new DrivingEnforcement(") && MemberText(director, "private void Shutdown()").Contains("_enforcement.Detach();"),
            "licence fix: the police-stop handling taken off by the feature's clean-up is joined again when the save's licences are read afresh");

        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        bool pitches = en != null;
        foreach (KeyValuePair<string, string> pair in en ?? new Dictionary<string, string>())
        {
            if (pair.Key.StartsWith("reallife_school_pitch_", StringComparison.Ordinal))
            {
                foreach (Match m in Regex.Matches(pair.Value, @"\{([a-z_]+)\}"))
                {
                    string name = m.Groups[1].Value;
                    pitches &= name == "amount" || name == "status" || name == "days";
                }
            }
        }
        string pitch = school.Contains("DrivingSchool.PitchKey(service).Localize(new") ? school.Substring(school.IndexOf("DrivingSchool.PitchKey(service).Localize(new", StringComparison.Ordinal), 320) : string.Empty;
        Check(pitches && pitch.Contains("amount = ") && pitch.Contains("days = LicenceLaw.ValidDays.ToString(CultureInfo.InvariantCulture),") && pitch.Contains("status"),
            "licence fix: the phone and in-person pitch fills every word its text holds, the renewal's {days} with the term");

        string practical = ModSource(@"Licences\Driving\PracticalTest.cs");
        int cleared = practical.IndexOf("_card?.Line(i, null, WorldPanel.White());", StringComparison.Ordinal), counters = practical.IndexOf("_hudNext = _hudMinor = _hudSerious = _hudSecs = -1;", StringComparison.Ordinal);
        int made = practical.IndexOf("_card = ShiftCard.Make(_logger);", StringComparison.Ordinal);
        Check(made > 0 && cleared > made && counters > cleared, "licence fix: a kept card's checkpoint and fault lines are cleared when the next drive begins, not shown through the meeting step");

        string theory = ModSource(@"Licences\TheoryTest.cs");
        string finish = MemberText(theory, "private void Finish()");
        Check(theory.Contains("string titleKey, string resultKey, Action<bool> done") && theory.Contains("_resultKey = resultKey;") && finish.Contains("Licences.T(_resultKey,")
              && !finish.Contains("\"reallife_lic_theory_result\"") && finish.Contains("HeavyRules.WaitDays") && finish.Contains("HeavyRules.TheoryValidDays"),
            "licence fix: each paper's result page is its own text, with the heavy paper's wait and term filled from the rules");
        Check(director.Contains("\"reallife_lic_theory_headline\", \"reallife_lic_theory_result\", OnTheoryMarked") && director.Contains("\"reallife_lic_theory_heavy_headline\", \"reallife_lic_theory_heavy_result\", OnHeavyTheoryMarked"),
            "licence fix: the car paper and the heavy paper pass their own result texts");
        Check(en != null && en.TryGetValue("reallife_lic_theory_heavy_result", out string heavy) && en.TryGetValue("reallife_lic_theory_result", out string car)
              && heavy.Contains("{score}") && heavy.Contains("{of}") && heavy.Contains("{pass}") && heavy.Contains("{days}") && heavy.Contains("{wait}") && heavy.Contains("truck test")
              && !heavy.Contains("motorcycle") && car.Contains("motorcycle") && !car.Contains("{wait}") && !heavy.Contains('!') && !heavy.Contains((char)0x2014) && !heavy.Contains((char)0x2013),
            "licence fix: the heavy paper's page names the truck test, the term and the wait, never the motorcycle ride, and the car paper's page is as it was");
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> words = LoadWords(System.IO.Path.Combine(DesignLocales, code + ".json"));
            Check(words != null && words.TryGetValue("reallife_lic_theory_heavy_result", out string text) && text.Contains("{score}") && text.Contains("{of}") && text.Contains("{pass}")
                  && text.Contains("{days}") && text.Contains("{wait}"), "licence fix: the heavy paper's result page keeps every placeholder in " + code);
        }
        Check(slow.Contains("_shutForGuard = false;") && slow.IndexOf("_shutForGuard = false;", StringComparison.Ordinal) > load,
            "licence fix: after the clean-up's restart a later fault of the frame guard still gives back what is held");
        SickDrainFixes();   // (life events' own check rides on the licences' run: one job)
    }

    private static void LoyaltyFixes()
    {
        string day = ModSource(@"Loyalty\LoyaltyDirector.Day.cs"), director = ModSource(@"Loyalty\LoyaltyDirector.cs"), state = ModSource(@"Loyalty\LoyaltyState.cs");
        string pass = MemberText(day, "private void Pass(int day)"), hour = MemberText(day, "private void HourNow(int day, int hour, bool freshOnly)");
        int skipped = pass.IndexOf("if (f.LastDay >= day)", StringComparison.Ordinal), fresh = pass.IndexOf("f.Fresh = true;", StringComparison.Ordinal);
        Check(skipped > 0 && fresh > skipped && pass.Contains("HourNow(day, LoyaltyGame.Hour, true);") && hour.Contains("(freshOnly && !fresh)") && hour.Contains("f.Fresh = false;")
              && day.Contains("HourNow(day, LoyaltyGame.Hour, false);") && state.Contains("public bool Fresh;"),
            "loyalty fix: the day's pass counts the hour under way only for the files it turned, so a load or an option switched off and on never counts an hour twice");
        string write = MemberText(director, "private void Write()"), unmap = MemberText(director, "private void Unmap(LoyaltyFile f)");
        Check(write.Contains("_state.Files.RemoveAt(i);") && write.Contains("Unmap(f);") && unmap.Contains("_byReg.Remove(") && unmap.Contains("_due.Remove("),
            "loyalty fix: a scheme the save lets go of leaves the live map too, so a Start after a save keeps the scheme the fee paid for");
        string on = MemberText(director, "public LoyaltyRefusal SwitchOn(");
        Check(on.Contains("!_state.Files.Contains(f)") && on.IndexOf("_state.Files.Add(f);", StringComparison.Ordinal) < on.IndexOf("f.Want = true;", StringComparison.Ordinal),
            "loyalty fix: a scheme started from a place the map still held is put back in the save's list before it is switched on");
    }

    private static void SickDrainFixes()
    {
        string life = ModSource(@"Life\LifeEvents.cs");
        string update = MemberText(life, "private void Update()");
        int load = update.IndexOf("ModState.Load();", StringComparison.Ordinal), drain = update.IndexOf("SetSickDrain(ModState.IsSick);", StringComparison.Ordinal);
        int hours = update.IndexOf("if (TimeHelper.CurrentHour != _lastHour)", StringComparison.Ordinal);
        Check(load > 0 && drain > load && hours > drain && update.Contains("SetSickDrain(false);"),
            "life fix: a sickness the save holds drains energy from the load, not from the next hour change");
    }
}

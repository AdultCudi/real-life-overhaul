using System;
using RealLifeOverhaul;

// Faults of the courts, the police and the driving licence that were there before 1.0.52, mended. Each check names what went wrong and fails without
// its fix. Where the fault sat in code that needs the game, the source is read for the one thing that mattered.
internal static partial class Program
{
    private static void JusticeMends()
    {
        JusticeRoadsideCredit();
    }

    // Caught after running from a stop with somebody hurt: the fine for the people was booked at the roadside and left out of what the case credits, so
    // a conviction charged it again and an acquittal never gave it back. It was not held to what the player could pay either.
    private static void JusticeRoadsideCredit()
    {
        const int Offences = 1200, Killed = 20000;   // the stop's own fines, and one person killed, at the start's prices
        int people = Math.Min(Killed, JusticeLaw.Bound(Killed, 3000f, JusticeLaw.FineShareOfCash, JusticeLaw.FineFloor));
        int booked = Offences + people;
        bool once = true;
        foreach (int court in new[] { 0, Offences, booked, booked + 4000 })
        {
            once &= booked + JusticeLaw.ConvictionDue(court, booked, 0) == Math.Max(court, booked);
        }
        Check(people > 0 && people < 3000 && once, "justice roadside: with all that was booked credited, a conviction costs the court's fine or the roadside's, whichever is more, and never both");

        string stop = TextsSource("Crime/PoliceAttention.Stop.cs");
        string bust = MethodText(stop, "private void Bust(float now)"), settle = MethodText(stop, "private void Settle(int fine, int people, string key, string keyWithCrash)");
        Check(bust.Contains("JusticeReports.Fled(hurt, killed, fine + people,") && bust.Contains("Settle(fine, people, \"reallife_crime_bust\"")
              && settle.Contains("Book(-(fine + people), new TransactionInfo(\"reallife_transaction_fine\")") && !settle.Contains("InjuryRunFine"),
            "justice roadside: an arrest after running from a stop tells the case the very sum of fines it books, the people's with it");
        Check(bust.Contains("int people = PolicePursuit.Roadside(hurt * PolicePursuit.InjuryRunFine + killed * PolicePursuit.DeathRunFine, out int rest);")
              && bust.Contains("SayRest(rest, heard != null);") && bust.Contains("int paid = fine + people + _owed;")
              && bust.IndexOf("int paid = ", StringComparison.Ordinal) < bust.IndexOf("Settle(fine,", StringComparison.Ordinal),
            "justice roadside: the people's fine is held to what they can pay, the rest is told, and the charge sheet says what was really charged");
        string ticket = MethodText(stop, "private void Ticket(float now)");
        Check(ticket.Contains("JusticeReports.Struck(_hurt, killed, true, people)") && ticket.Contains("Settle(fine, people,"),
            "justice roadside: a ticket's case is told the sum its people were fined too");
        var words = LoadWords(System.IO.Path.Combine(LocalesFolder(), "en.json"));
        Check(words != null && words.TryGetValue("reallife_fine_rest_court", out string left) && left.Contains("{rest}")
              && words.TryGetValue("reallife_fine_rest_waived", out string waived) && waived.Contains("{rest}"), "justice roadside: the two sentences that tell the rest are there and name it");
    }
}

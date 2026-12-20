using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

// What a product's customers feel about its support outlasts a change of who gives it (SupportRules.IsDefault, Mend and the day's satisfaction): taken back and handed over again it is what
// it was, and back with its own team it is got over day by day. And a support company the moving company moved during the day has its pools worked out again at its new building.
// Run by --support.
internal static partial class Program
{
    private static void SupFeelings()
    {
        FirmsFile ff = SupFirms(out _, out Product business, out _);
        var f = new SupportFile { Seed = 7 };
        SupportRec r = SupportRules.Rec(f, business.Id, 1);
        r.Place = "s";
        SupportProvider answers = SupCompany("s", SupCrew(0, 0, 0)), own = SupMaker("m", SupCrew(1, 0, 0));
        var both = new List<SupportProvider> { answers, own };
        var day = new SupportDay();
        for (int d = 2; d < 20; d++)
        {
            SupportRules.Run(f, ff, both, d, day, false);   // a support company with nobody to answer
        }
        int low = r.Sat;
        // taken back and handed over again, as the product's page does it (SupportBack, SupportTidy, SupportHand)
        r.Place = string.Empty;
        bool kept = !SupportRules.IsDefault(r) && SupportRules.Mend(f, ff, 20, null) == 0 && f.RecOf(business.Id) == r;
        SupportRec again = SupportRules.Rec(f, business.Id, 20);
        Check(low < 300 && kept && again == r && again.Sat == low,
            "support feelings: a product taken back from a support company that failed its customers and handed over again has the customers it had (" + low + " of 1000), not new ones");
        // with its own team again, at basic service: over it in so many days, whatever the team answers, and the record goes
        int days = 0, last = r.Sat;
        bool climbs = true;
        while (!SupportRules.IsDefault(r) && days < 60)
        {
            SupportRules.Run(f, ff, both, 21 + days, day, false);
            climbs &= r.Sat == Math.Min(SupportCatalogue.SatStart, last + SupportCatalogue.SatStep);
            last = r.Sat;
            days++;
        }
        int need = (SupportCatalogue.SatStart - low + SupportCatalogue.SatStep - 1) / SupportCatalogue.SatStep;
        Check(climbs && days == need && r.Cover < 1000 && SupportRules.Mend(f, ff, 90, null) == 1 && f.RecOf(business.Id) == null,
            "support feelings: back with its own team its customers get over it in " + days + " days, its team short of people or not, and then it is supported as a product that never left");
        // pleased customers are no reason to keep a say either, and a level or support only still goes by what the team answers
        SupportRec pleased = SupportRules.Rec(f, business.Id, 100);
        pleased.Sat = SupportCatalogue.SatStart + 90;
        SupportRules.Run(f, ff, both, 101, day, false);
        bool eased = pleased.Sat == SupportCatalogue.SatStart + 90 - SupportCatalogue.SatStep;
        pleased.Level = SupportCatalogue.Standard;
        pleased.Sat = SupportCatalogue.SatStart;
        SupportRules.Run(f, ff, both, 102, day, false);
        bool standard = pleased.Sat < SupportCatalogue.SatStart;
        pleased.Level = SupportCatalogue.Basic;
        pleased.Only = true;
        pleased.Sat = SupportCatalogue.SatStart;
        SupportRules.Run(f, ff, both, 103, day, false);
        Check(eased && standard && pleased.Sat < SupportCatalogue.SatStart,
            "support feelings: more pleased than at the start they come back to it too, and at a level of its own or on support only a product's customers still go by what its team answers");
        string support = ModSource("Tech/Support/TechDirector.Support.cs"), moves = ModSource("Tech/TechDirector.Moves.cs");
        string follow = MemberText(moves, "private int FollowMoves()");
        Check(support.Contains("if (r != null && SupportRules.IsDefault(r))") && Occurs(support, "_support.Recs.Remove(") == 1,
            "support feelings sources: the director takes a record out by the rule alone");
        Check(follow.IndexOf("if (followed > 0)", StringComparison.Ordinal) > follow.IndexOf("followed++;", StringComparison.Ordinal) && follow.Contains("_supFresh = false;")
              && follow.IndexOf("_supFresh = false;", StringComparison.Ordinal) < follow.IndexOf("return followed;", StringComparison.Ordinal),
            "support move sources: a move followed during the day has the support pages worked out again at the new building");
    }
}

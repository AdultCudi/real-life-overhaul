using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Meta;
using RealLifeOverhaul.Rivals;
using RealLifeOverhaul.Tech;

// What one feature's screens and words say that another's makes untrue, found when the features were put together (the cross review of the screens): a deal held at the owner's desk
// offered with Desk sessions off, an option whose tip says what it needs but whose row is not greyed without it, a Guide figure of money written bare while the tab shows it at today's
// prices, a Guide page that names a move the page above it never described. Game-free (the sources and the English texts are read). --cross-screens runs these alone.
internal static partial class Program
{
    private static void CrossScreens()
    {
        CrossScreensDesks();
        CrossScreensOptions();
        CrossScreensGuide();
    }

    // Partnerships and line tenders are held at the owner's desk, a desk session: without Desk sessions none can be asked for, and each page says so.
    private static void CrossScreensDesks()
    {
        PartnerSight s = PartnerSightFor((int)SectorMarket.Apps, 500);
        Check(PartnerRules.ProductWhy(new PartnerFile { Seed = 5 }, s) == PartnerWhy.None, "cross screens: with Desk sessions on a product can be asked for a partner");
        s.NoDesks = true;
        Check(PartnerRules.ProductWhy(new PartnerFile { Seed = 5 }, s) == PartnerWhy.Desks && PartnerRules.ProductWhy(null, s) == PartnerWhy.Desks,
            "cross screens: with Desk sessions off no partner can be asked for, and the page says why");
        string ask = ModSource(@"Tech\TechDirector.Partners.cs");
        int at = ask.IndexOf("internal int Ask(", StringComparison.Ordinal);
        int gate = ask.IndexOf("!TechBridges.DesksNow()", at, StringComparison.Ordinal);
        int deal = ask.IndexOf("_partners.DealFor(productId)", at, StringComparison.Ordinal);
        Check(at > 0 && gate > at && gate < deal && ask.Contains("NoDesks = !TechBridges.DesksNow()"),
            "cross screens: asking a partner to the table, a renewal too, is refused before the approach is marked while Desk sessions are off");
        string lines = ModSource(@"Utilities\Lines\LineMarketDirector.View.cs"), director = ModSource(@"Utilities\Lines\LineMarketDirector.cs");
        Check(director.Contains("internal static bool DesksOn => Settings.LivingPopulation && Settings.LivingDesks;") && lines.Contains("could &= DesksOn;") && lines.Contains("box.CanGo = could;")
              && lines.Contains("DesksOn ? \"reallife_net_lines_box_desk\" : \"reallife_net_lines_cannot_desks\""),
            "cross screens: a line tender offers its desk button only with Desk sessions on, and both boxes say why not");
        Dictionary<string, string> en = ClockWords("en");
        Check(en.TryGetValue("reallife_tech_partner_why_desks", out string a) && a.Contains("{product}") && a.Length <= 240
              && en.TryGetValue("reallife_net_lines_cannot_desks", out string b) && b.Length <= 240
              && en["reallife_guide_tech_partners"].Contains("<b>Desk sessions</b>") && en["reallife_guide_utilities"].Contains("bidding needs <b>Desk sessions</b> on"),
            "cross screens: the texts of the missing desk are in en.json and the Guide's pages of partners and tenders name Desk sessions");
    }

    // A tip that says "Needs ..." is a row that is greyed without them (each saved option is a row of the tree).
    private static void CrossScreensOptions()
    {
        Dictionary<string, string> en = ClockWords("en");
        var bare = new List<string>();
        foreach (KeyValuePair<string, string> tip in en)
        {
            if (!tip.Key.StartsWith(OptionsTree.TipPrefix, StringComparison.Ordinal) || !Regex.IsMatch(tip.Value, @"(^|\. )Needs ")
                || tip.Key.EndsWith("perf_textures_whole", StringComparison.Ordinal) || tip.Key.EndsWith("_texts", StringComparison.Ordinal))   // (a card or a pack, not an option)
            {
                continue;
            }
            string id = tip.Key.Substring(OptionsTree.TipPrefix.Length);
            TreeRow row = OptionsTree.Row(id);
            TreeSection section = OptionsTree.SectionOf(id);
            if (row != null && row.Needs.Length == 0 && section.Needs.Length == 0 && (section.Master == null || section.Master == id))
            {
                bare.Add(id);
            }
        }
        Check(bare.Count == 0, "cross screens: every option whose tip says Needs is greyed without what it needs; not: " + string.Join(", ", bare));
        TreeRow flights = OptionsTree.Row("holiday_flights"), partners = OptionsTree.Row("tech_partners"), university = OptionsTree.Row("private_university");
        Check(flights != null && flights.Needs.Contains("travel_holidays") && partners != null && partners.Needs.Contains("living_desks")
              && university != null && new[] { "careers_study", "careers_family", "living_population", "living_desks" }.All(n => university.Needs.Contains(n)),
            "cross screens: flights need trips, partnerships need Desk sessions, private universities need Studying, the family option, Living population and Desk sessions");
    }

    // The Guide's figures of money go through the game's money format at today's prices, as the tabs show them; a rival's move that ends with a seat is one the page described.
    private static void CrossScreensGuide()
    {
        string wrong = string.Empty;
        foreach (string file in new[] { @"Universities\UniversityGuide.cs", @"Schools\SchoolsGuide.cs" })
        {
            foreach (Match m in Regex.Matches(ModSource(file), "\\.Fact\\(\"(\\w*?(?<![a-z])(?:fee|price|cost|grant_day)(?![a-z])\\w*)\", \\(\\) => ([^\\r\\n]*)"))
            {
                wrong += m.Groups[2].Value.StartsWith("Guide.Money(", StringComparison.Ordinal) ? string.Empty : m.Groups[1].Value + " ";
            }
        }
        Check(wrong.Length == 0, "cross screens: each money figure of the schools' and universities' Guide pages is written in the game's money, today's: " + wrong);
        Dictionary<string, string> en = ClockWords("en");
        string rivals = en["reallife_guide_rivals"];
        int moves = rivals.IndexOf("# Their moves", StringComparison.Ordinal), seat = rivals.IndexOf("# A seat on their board", StringComparison.Ordinal);
        string list = moves >= 0 && seat > moves ? rivals.Substring(moves, seat - moves) : string.Empty;
        Check(RivalCatalogue.Hostile[(int)RivalMoveKind.PriceRise] && list.Contains("- A price rise in their shops: for a while"),
            "cross screens: the move a seat on a rival's board ends, a price rise, has its line among their moves in the Guide");
        Check(en["reallife_guide_nav"].Contains("the Exchange House") && en["reallife_guide_crime"].Contains("<b>Cash and ATMs</b> on, a pickpocket or a mugger takes only what you carry")
              && !en["reallife_meta_title_schools"].Contains("Birchwood") && en["reallife_opt_sec_schools"] == en["reallife_meta_title_schools"]
              && !en["reallife_guide_uptown"].Contains("<b>Birchwood School</b>)"),
            "cross screens: the Guide names the Exchange House among the special buildings, the crime page points to Cash and ATMs, and the schools' page and section carry the network's name");
    }
}

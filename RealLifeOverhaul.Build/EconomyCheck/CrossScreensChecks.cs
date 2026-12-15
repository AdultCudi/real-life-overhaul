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
        CrossScreensRound2();
    }

    // Round 2: the group is signed at a desk (no desks, no paper), the giveaway runs only with Flare in the city, the game's work panel tells the player's names, the guides of the
    // districts name the height zones, the names' section stands with the markets, and the Going Public page lists what stands down.
    private static void CrossScreensRound2()
    {
        Dictionary<string, string> en = ClockWords("en");
        TreeRow hold = OptionsTree.Row("economy_holding"), give = OptionsTree.Row("wealth_giveaway");
        Check(hold != null && hold.Needs.Contains("living_population") && hold.Needs.Contains("living_desks") && give != null && give.Needs.Contains("living_flare") && give.Needs.Contains("living_population"),
            "cross screens: the group's row needs Living population and Desk sessions, the player's giveaway needs Living population and Flare in the city");
        string deals = ModSource(@"Economy\Holding\HoldingDirector.Deals.cs");
        string incorporate = MemberText(deals, "public bool DraftIncorporate(out string why)"), reseat = MemberText(deals, "public bool DraftReseat(out string why)");
        string put = MemberText(deals, "public bool PutDraft(int kind");
        string evaluate = MemberText(deals, "internal Refuse Evaluate(out long priceNow)");
        Check(incorporate.IndexOf("!HoldingGame.DesksOn", StringComparison.Ordinal) > 0 && incorporate.IndexOf("!HoldingGame.DesksOn", StringComparison.Ordinal) < incorporate.IndexOf("HoldingRules.DraftIncorporate(", StringComparison.Ordinal)
              && reseat.IndexOf("!HoldingGame.DesksOn", StringComparison.Ordinal) > 0 && reseat.IndexOf("!HoldingGame.DesksOn", StringComparison.Ordinal) < reseat.IndexOf("HoldingRules.DraftReseat(", StringComparison.Ordinal)
              && put.IndexOf("!HoldingGame.DesksOn", StringComparison.Ordinal) > 0 && put.IndexOf("!HoldingGame.DesksOn", StringComparison.Ordinal) < put.IndexOf("HoldingRules.PutDraft(", StringComparison.Ordinal)
              && evaluate.Contains("Refuse.NoDesks") && ModSource(@"Economy\Holding\HoldingGame.cs").Contains("DesksOn => RealLifeOverhaul.Sessions.SessionDirector.On")
              && ModSource(@"Economy\Holding\HoldingDirector.Facts.cs").Contains("f.NoDesks = !HoldingGame.DesksOn;") && ModSource(@"Economy\Holding\HoldingView.cs").Contains("case Refuse.NoDesks:"),
            "cross screens: with Desk sessions off no paper of the group is drafted or signed, and the pages say why");
        Check(en.TryGetValue("reallife_hold_why_desks", out string why) && why.Length <= 240 && en["reallife_opt_tip_economy_holding"].Contains("Needs Desk sessions")
              && en["reallife_guide_economy_holding"].Contains("so those also need <b>Living population</b> and <b>Desk sessions</b> on.") && en["reallife_opt_tip_wealth_giveaway"].Contains("Needs Flare in the city")
              && en["reallife_guide_wealth_give"].Contains("needs <b>Flare in the city</b>"),
            "cross screens: the group's and the giveaway's tips and Guide pages name what they need");
        string giveaway = ModSource(@"Social\Flare\FlareDirector.Giveaway.cs");
        string sheet = MemberText(giveaway, "public FlareGiveSheet GiveSheet(int chosen, FlareTone tone)");
        Check(sheet.Contains("s.Line = FlareText.T(\"reallife_wealth_give_off\")"), "cross screens: the compose sheet says giveaways are not running when the option is on and Flare in the city is not");
        Check(MemberText(ModSource(@"Careers\DeskGame.cs"), "public static LabelInfo Label(string text, int colour)").Contains("RealNamesBook.Text(")
              && ModSource(@"Core\GameUi\WorldPanel.cs").Split(new[] { "RealNamesBook.Text(" }, StringSplitOptions.None).Length - 1 == 3,
            "cross screens: the game's work panel tells the player's names in the labels the mod builds (desk sessions and the mod's own panels)");
        Check(OptionsTree.Group("money").Sections.Any(s => s.Rows.Any(r => r.Id == "real_names")) && !OptionsTree.Group("around").Sections.Any(s => s.Rows.Any(r => r.Id == "real_names")),
            "cross screens: the real company names section stands in the money group with the markets and not under getting around");
        Check(en["reallife_guide_uptown"].Contains("height zone") && en["reallife_guide_construction"].Contains("height zone can allow fewer") && en["reallife_guide_construction"].Contains("the lower of the building code's limit in force and the block's height zone"),
            "cross screens: the Uptown and Construction pages say that a block's height zone can be lower than the building code's limit");
        string waits = en["reallife_guide_multiplayer"];
        int at = waits.IndexOf("# Waits, or is not offered", StringComparison.Ordinal), end = waits.IndexOf("# Going Public's add-ons", StringComparison.Ordinal);
        string list = at >= 0 && end > at ? waits.Substring(at, end - at) : string.Empty;
        Check(list.Contains("The group (the holding company) stands down") && list.Contains("Roof boxes") && list.Contains("giveaway on Flare") && en["reallife_guide_economy_dealer"].Contains("Not in a Going Public session."),
            "cross screens: the Going Public page lists the group, the roof boxes, the other cars at the Car Showroom and a guest's giveaway among what stands down");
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

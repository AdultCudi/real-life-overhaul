using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Holding;

// Checks for what the review of the holding company mended (run with --holding, after the acquisitions' own): a startup held that the venture part cannot read is not gone, the group's line in
// the save goes when nothing is left to keep, the town hall is charged on the price the page shows, a startup folded into a firm is not held, a dissolved group can be signed again, the takeover
// refusals of the game and a firm that has lost its product are known before the paper is signed, the board and the signing refuse what cannot be paid before the time is sat, and the texts.
internal static partial class Program
{
    private static void HoldingMendAll()
    {
        HoldingMendHeldChecks();
        HoldingMendSaveChecks();
        HoldingMendHallChecks();
        HoldingMendDissolvedChecks();
        HoldingMendSourceChecks();
        HoldingMendTextChecks();
        HoldingMendR2All();   // the second review (HoldingMendR2Checks.cs)
    }

    // ------------------------------------------------------------------------------------------------- a startup held that cannot be read is not gone

    private static void HoldingMendHeldChecks()
    {
        Check(HoldingCatalogue.HeldGone == -1 && HoldingCatalogue.HeldPaused == -2, "holding mend: the venture part's two answers for a startup that is not read are -1 gone and -2 paused");
        Check(HoldingRules.HeldIsGone(-1) && !HoldingRules.HeldIsGone(-2) && !HoldingRules.HeldIsGone(0) && !HoldingRules.HeldIsGone(26000) && !HoldingRules.HeldIsGone(long.MinValue),
            "holding mend: only the answer gone lets a held startup go, never the one for a venture part that is off");
        Check(HoldingRules.HeldIsPaused(-2) && !HoldingRules.HeldIsPaused(-1) && !HoldingRules.HeldIsPaused(0) && !HoldingRules.HeldIsPaused(5) && HoldingRules.HeldIsPaused(long.MinValue),
            "holding mend: a startup whose figures cannot be read is paused, never a startup with none");
        Check(HoldingRules.HeldDividend(HoldingCatalogue.HeldPaused) == 0 && HoldingRules.HeldDividend(HoldingCatalogue.HeldGone) == 0, "holding mend: a startup that cannot be read pays no dividend");
        HoldingBridges.Reset();
        Check(HoldingBridges.StartupsRun == null, "holding mend: with the group off the venture part's running is no bridge");
        string tech = ModSource(@"Tech\TechDirector.Holding.cs"), acquire = ModSource(@"Economy\Holding\HoldingDirector.Acquire.cs"), link = ModSource(@"Wiring\Wiring.HoldingDeals.cs");
        Check(tech.Contains("HeldGoneAnswer = -1, HeldPausedAnswer = -2") && tech.IndexOf("return HeldPausedAnswer;", StringComparison.Ordinal) > 0
              && tech.IndexOf("return HeldPausedAnswer;", StringComparison.Ordinal) < tech.IndexOf("HeldGoneAnswer;", tech.IndexOf("internal long HeldMonthly", StringComparison.Ordinal), StringComparison.Ordinal),
            "holding mend source: the venture part answers paused while it is off, and gone only for a startup it reads");
        Check(link.Contains("HoldingCatalogue.HeldPaused") && !link.Contains("HeldMonthly(id) : -1") && link.Contains("HoldingBridges.StartupsRun = StartupsRun;"),
            "holding mend source: no venture part, or a fault in it, is paused too");
        int day = acquire.IndexOf("private void HeldDay(int day)", StringComparison.Ordinal);
        int paused = acquire.IndexOf("HoldingRules.HeldIsPaused(monthly)", day, StringComparison.Ordinal), gone = acquire.IndexOf("HoldingRules.HeldIsGone(monthly)", day, StringComparison.Ordinal);
        Check(day > 0 && paused > day && gone > paused && !acquire.Contains("monthly < 0"), "holding mend source: the day reads a paused startup first and leaves it held, and lets go of only one that is gone");
        Check(acquire.Contains("f.Draft.Kind == DraftKind.BuyStartup && !StartupsRun()") && acquire.Contains("HoldingBridges.StartupsRun == null || HoldingBridges.StartupsRun()"),
            "holding mend source: a paper for a startup is not torn up as raced while the venture part is off");
    }

    // ------------------------------------------------------------------------------------------------- the line in the save

    private static void HoldingMendSaveChecks()
    {
        var data = new Dictionary<string, string>();
        var f = new HoldingFile { Seed = 3 };
        Check(!HoldingStore.Keep(data, HoldingCatalogue.Key, f, false) && !data.ContainsKey(HoldingCatalogue.Key) && !HoldingRules.WorthKeeping(f) && !HoldingRules.WorthKeeping(null),
            "holding mend save: a group that is not signed with no paper in the tray has no line");
        HoldingRules.DraftIncorporate(f, "Main~1", "Head Office", 100, PriceRules.Start);
        Check(HoldingStore.Keep(data, HoldingCatalogue.Key, f, false) && data.ContainsKey(HoldingCatalogue.Key) && HoldingStore.Load(data, HoldingCatalogue.Key, out _).Draft.Kind == DraftKind.Incorporate,
            "holding mend save: a paper in the tray is saved and comes back");
        HoldingRules.Discard(f.Draft);
        bool kept = HoldingStore.Keep(data, HoldingCatalogue.Key, f, false);
        Check(!kept && !data.ContainsKey(HoldingCatalogue.Key) && HoldingStore.Load(data, HoldingCatalogue.Key, out _) == null,
            "holding mend save: a paper discarded and saved again leaves no line, so the paper is not back on the next load");
        HoldingFile signed = HoldingGroup(2);
        HoldingStore.Keep(data, HoldingCatalogue.Key, signed, false);
        HoldingFile again = HoldingStore.Load(data, HoldingCatalogue.Key, out _);
        Check(again != null && again.Signed && again.Subs.Count == 2, "holding mend save: a signed group is saved and comes back");
        Check(!HoldingStore.Keep(data, HoldingCatalogue.Key, null, true) && !data.ContainsKey(HoldingCatalogue.Key),
            "holding mend save: a group a test tool put back to none takes the line the test saved out of the save");
        data[HoldingCatalogue.Key] = "v=1^broken";
        Check(!HoldingStore.Keep(data, HoldingCatalogue.Key, null, false) && data.ContainsKey(HoldingCatalogue.Key) && !HoldingStore.Keep(null, HoldingCatalogue.Key, signed, false),
            "holding mend save: a line that cannot be read is left as it is when no group was read from it, and no save is no fault");
        string dir = ModSource(@"Economy\Holding\HoldingDirector.cs"), tests = ModSource(@"Economy\Holding\HoldingDirector.Tests.cs");
        Check(dir.Contains("HoldingStore.Keep(save.modData, HoldingCatalogue.Key, _file, _lineGone);") && tests.Contains("_lineGone = true;"),
            "holding mend source: the save writes the line through the one rule, and the test tool's put back says the line is gone");
    }

    // ------------------------------------------------------------------------------------------------- the town hall's fee

    private static void HoldingMendHallChecks()
    {
        long register = HoldingRules.IncorporateFee(PriceRules.Start);
        Check(HoldingRules.HallBase(DraftKind.BuyBusiness, 100000, 109000, register) == 109000 && HoldingRules.TownHallFee(HoldingRules.HallBase(DraftKind.BuyBusiness, 100000, 109000, register)) == 3270,
            "holding mend: a purchase quoted at 100,000 that costs 109,000 now has a town hall of 3,270, as the page shows, not 3,000");
        Check(HoldingRules.HallBase(DraftKind.BuyStartup, 5000, 0, register) == 0 && HoldingRules.HallBase(DraftKind.BuyStartup, 0, -1, register) == 0 && HoldingRules.HallBase(DraftKind.BuyStartup, 80000, 80000, register) == 80000,
            "holding mend: a purchase with no price now pays no hall, never a hall of less than nothing");
        Check(HoldingRules.HallBase(DraftKind.Incorporate, 0, register, register) == register && HoldingRules.HallBase(DraftKind.Reseat, 0, 0, register) == register
              && HoldingRules.HallBase(DraftKind.Incorporate, register * 2, register, register) == register * 2, "holding mend: the incorporation and a new seat keep the hall on the register's fee, as the page shows");
        Check(HoldingRules.HallBase(DraftKind.Merge, 30000, 31000, register) == 30000 && HoldingRules.HallBase(DraftKind.Demerge, 4000, 3900, register) == 4000,
            "holding mend: a merger and a demerger keep the hall on the price quoted, as the page shows");
        string deals = ModSource(@"Economy\Holding\HoldingDirector.Deals.cs");
        Check(deals.Contains("HoldingRules.TownHallFee(HoldingRules.HallBase(d.Kind, d.Price, now,"), "holding mend source: the desk takes the hall on the one base the rule gives");
    }

    // ------------------------------------------------------------------------------------------------- a dissolved group is signed again

    private static void HoldingMendDissolvedChecks()
    {
        long fee = HoldingRules.IncorporateFee(PriceRules.Start);
        HoldingFile f = HoldingGroup(3);
        HoldingRules.Hold(f, 7, "Brightline", 330000, 100);
        Check(!HoldingRules.NeedsFounding(f) && HoldingRules.NeedsFounding(null) && HoldingRules.NeedsFounding(new HoldingFile()),
            "holding mend: a group that is signed and seated is not founded again, one never signed or none at all is");
        HoldingRules.Unseat(f, 200);
        HoldingRules.Dissolve(f);
        Check(f.Signed && f.State == GroupState.Dissolved && HoldingRules.NeedsFounding(f) && !f.Seated && f.Subs.Count == 3 && f.Held.Count == 1,
            "holding mend: a dissolved group is still signed in the record, keeps its businesses and its startups, and is to be founded again");
        HoldingRules.DraftIncorporate(f, "Main~2", "Second Office", 260, PriceRules.Start);
        Check(HoldingRules.CanSign(f, fee, fee, true, true, 261, false) == Refuse.None && HoldingRules.CanSign(f, fee, fee, false, true, 261, false) == Refuse.NotMet,
            "holding mend: the incorporation of a dissolved group can be signed when the requirements are met, and not before");
        HoldingFile seated = HoldingGroup(2);
        HoldingRules.DraftIncorporate(seated, "Main~1", "Head Office", 105, PriceRules.Start);
        Check(HoldingRules.CanSign(seated, fee, fee, true, true, 106, false) == Refuse.NoDraft, "holding mend: a group that is seated signs no second incorporation");
        HoldingRules.Seat(f, "Main~2", 261);
        Check(f.Seated && f.HqPlace == "Main~2" && f.NextBoard == 261 + HoldingCatalogue.BoardEveryDays && f.LastBoard == -1 && f.Incorporated == 100 && f.Subs.Count == 3 && f.Held.Count == 1 && !f.Strained,
            "holding mend: signed again, the group is seated at the new head office with a board a month on, and has its businesses and startups still");
        HoldingFile reseat = HoldingGroup(2);
        reseat.NextBoard = 140;
        HoldingRules.Unseat(reseat, 120);
        HoldingRules.Seat(reseat, "Main~3", 125);
        Check(reseat.NextBoard == 140 && reseat.Seated, "holding mend: a new seat of a group that was only unseated leaves its board where it was");
        Check(new HoldingFacts { Signed = true, State = GroupState.Dissolved }.Founding && new HoldingFacts().Founding && !new HoldingFacts { Signed = true, State = GroupState.Seated }.Founding
              && !new HoldingFacts { Signed = true, State = GroupState.Unseated }.Founding, "holding mend: the pages treat a dissolved group, and one never signed, as to be founded, and an unseated one as signed");
        string back = HoldingStore.Write(f);
        HoldingFile round = HoldingStore.Read(back, out _);
        Check(round != null && round.Seated && round.Held.Count == 1 && HoldingStore.Write(round) == back, "holding mend save: a group signed again after it was dissolved is written and read back the same");
    }

    // ------------------------------------------------------------------------------------------------- the sources

    // A session's Blocked hands back no reason (null) when it can be held. Behind a ?? that answer turned into "there is nothing to sign": in every release up to 1.0.50 no group's
    // paper could be signed at the desk and no board could sit.
    private static void HoldingMendBlockedChecks()
    {
        string links = ModSource(@"Wiring\Wiring.HoldingLinks.cs");
        Check(links.Contains("HoldingDirector.Instance != null ? HoldingDirector.Instance.SignBlocked(ask.Place) :") && links.Contains("HoldingDirector.Instance != null ? HoldingDirector.Instance.BoardBlocked(ask.Place) :"),
            "holding mend source: the desk hears the director's own answer on the signing and the board");
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(LocalesFolder(), "..", "Scripts"));
        int asks = 0;
        var hidden = new List<string>();
        foreach (string file in System.IO.Directory.GetFiles(scripts, "*.cs", System.IO.SearchOption.AllDirectories))
        {
            string text = System.IO.File.ReadAllText(file);
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"\bBlocked\s*=\s*\(?\w+\)?\s*=>[^;]*;"))
            {
                asks++;
                if (m.Value.Contains("??"))
                {
                    hidden.Add(System.IO.Path.GetFileName(file));
                }
            }
        }
        Check(asks >= 4 && hidden.Count == 0, "holding mend source: no kind of session's reason stands behind a ??, which would hide the answer that it can be held (" + asks + " read"
            + (hidden.Count > 0 ? "; hidden in " + string.Join(", ", hidden) : string.Empty) + ")");
    }

    private static void HoldingMendSourceChecks()
    {
        HoldingMendBlockedChecks();
        string acquire = ModSource(@"Economy\Holding\HoldingDirector.Acquire.cs"), deals = ModSource(@"Economy\Holding\HoldingDirector.Deals.cs"), board = ModSource(@"Economy\Holding\HoldingDirector.Board.cs");
        string links = ModSource(@"Wiring\Wiring.HoldingLinks.cs"), sessions = ModSource(@"Sessions\SessionRules.cs"), desk = ModSource(@"Sessions\SessionDirector.Desk.cs");
        string pages = ModSource(@"Economy\Holding\HoldingApp.Pages.cs"), kit = ModSource(@"Ui\Ventures\HoldingPages.cs"), live = ModSource(@"Ui\Ventures\HoldingLive.cs"), facts = ModSource(@"Economy\Holding\HoldingDirector.Facts.cs");
        string day = ModSource(@"Economy\Holding\HoldingDirector.Day.cs"), game = ModSource(@"Economy\Services\ServicesGame.Rivals.cs"), wiring = ModSource(@"Wiring\Wiring.HoldingDeals.cs");
        Check(acquire.Contains("folded = d.Kind == DraftKind.BuyStartup && d.Straight && d.TechPlace.Length > 0") && acquire.Contains("merged || folded") && acquire.Contains("return !merged || !InvestorsIn(d.A);"),
            "holding mend source: a startup folded into a firm is held to the rules as one that adds nothing to the startups held");
        Check(acquire.Contains("why == PurchaseWhy.HeldFull && kind == DraftKind.BuyStartup") && acquire.Contains("_file.Draft.TechPlace = foldAt;") && acquire.Contains("(j.Kind == 0 && !apartOk)"),
            "holding mend source: at the most startups held a startup is drafted already folded into a firm, and the joining never goes back to keeping it apart");
        Check(deals.Contains("TakeoverRefusedNow(f.Draft)") && deals.Contains("return Refuse.Takeover;") && deals.Contains("FoldStillOpen(f.Draft)") && deals.Contains("return Refuse.Firm;")
              && acquire.Contains("r.Refused") && acquire.Contains("\"reallife_hold_why_takeover\""), "holding mend source: the game's takeover refusals and a firm that lost its product are read when the offer is listed, the paper drafted and the paper read");
        Check(wiring.Contains("Refused = ServicesGame.TakeoverRefused(reg)") && game.Contains("public static bool TakeoverRefused(BuildingRegistration reg)") && game.Contains("OfficeDiplomaMissing(reg)") && game.Contains("ActiveLandlord(reg)"),
            "holding mend source: the takeover refusals are read quietly from the game's own rules, the same ones its takeover notice names");
        Check(sessions.Contains("public Func<SessionAsk, int[], string> Refuses;") && desk.Contains("Blocked(def, ask) ?? Refused(def, ask, choices)"),
            "holding mend source: a session can refuse its choices before the time at the desk begins");
        Check(links.Contains("def.Refuses = (ask, choices) => Safe(() => HoldingDirector.Instance?.SignEarly(") && links.Contains("def.Refuses = (ask, choices) => Safe(() => HoldingDirector.Instance?.BoardEarly("),
            "holding mend source: the signing and the board ask for their cash before the sitting");
        Check(board.Contains("internal string BoardEarly(int course)") && board.Contains("cost > HoldingGame.Cash") && deals.Contains("internal string SignEarly(int choice)") && deals.Contains("HoldingGame.Cash < now + hall"),
            "holding mend source: the integrate course's cost and the town hall's fee are checked against the cash before the sitting");
        Check(pages.Contains("f.Founding") && kit.Contains("f.Founding") && facts.Contains("f.Founding && f.Unlock.All") && day.Contains("HoldingRules.NeedsFounding(_file)") && deals.Contains("!HoldingRules.NeedsFounding(_file)"),
            "holding mend source: both interfaces, the draft and the unlock notice treat a dissolved group as one to be founded");
        int firstRead = live.IndexOf("d.Facts(_facts)", StringComparison.Ordinal), again = live.IndexOf("int entity = HoldingPages.PartnerEntity(v, _facts);", StringComparison.Ordinal);
        Check(firstRead > 0 && again > firstRead && live.IndexOf("d.Facts(_facts);", again, StringComparison.Ordinal) > again,
            "holding mend source: the kit's Companies page asks for a business's partners again from the facts of the write it is making, then reads the facts once more");
        Check(acquire.Contains("\"reallife_hold_sign_startup_held_plain\"") && acquire.Contains("done.Back > 0"), "holding mend source: a startup bought with none of the player's own lines in it does not say that nothing came back");
    }

    // ------------------------------------------------------------------------------------------------- the texts

    private static void HoldingMendTextChecks()
    {
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        Check(en != null, "holding mend texts: en.json is read");
        if (en == null)
        {
            return;
        }
        string[] keys =
        {
            "reallife_hold_why_takeover", "reallife_hold_desk_sign_why_takeover", "reallife_hold_why_firm", "reallife_hold_desk_sign_why_firm", "reallife_hold_ov_dissolved",
            "reallife_hold_sign_startup_held_plain", "reallife_hold_desk_board_early_cash", "reallife_hold_desk_sign_early_cash"
        };
        bool all = true, plain = true;
        foreach (string key in keys)
        {
            all &= en.ContainsKey(key) && en[key].Length > 0 && en[key].Length <= 240;
            plain &= en.ContainsKey(key) && en[key].IndexOf('—') < 0 && en[key].IndexOf('–') < 0 && en[key].IndexOf('!') < 0 && en[key].IndexOf(';') < 0 && !en[key].Contains(" - ");
        }
        Check(all && plain, "holding mend texts: the new texts exist, at most 240 characters, with no dash, exclamation mark or semicolon");
        Check(!en["reallife_hold_desk_board_early_cash"].Contains("{") && !en["reallife_hold_desk_sign_early_cash"].Contains("{"), "holding mend texts: a refusal before the sitting has no name to fill, the desk's notice passes none");
        Check(!en["reallife_hold_sign_startup_held_plain"].Contains("{back}") && en["reallife_hold_sign_startup_held"].Contains("{back}"), "holding mend texts: the notice for a startup bought out with no line of the player's own does not name what came back");
        HoldingWords words = (key, pairs) =>
        {
            string said = en.TryGetValue(key, out string v) ? v : "?" + key;
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                said = said.Replace("{" + pairs[i] + "}", pairs[i + 1]);
            }
            return said;
        };
        bool whys = true;
        foreach (Refuse r in new[] { Refuse.Ineligible, Refuse.Takeover, Refuse.Firm })
        {
            string why = HoldingView.WhyWord(new HoldingFacts { DraftWhy = r }, words);
            whys &= !string.IsNullOrEmpty(why) && !why.Contains("{") && !why.StartsWith("?");
        }
        Check(whys && HoldingView.WhyWord(new HoldingFacts { DraftWhy = Refuse.Takeover }, words) != HoldingView.WhyWord(new HoldingFacts { DraftWhy = Refuse.Firm }, words),
            "holding mend texts: a takeover the game would refuse and a firm that lost its product are each said, in their own words");
        string guide = en["reallife_guide_economy_holding"];
        Check(guide.Contains("dissolved. Your businesses stay as they were and the startups you hold stay held") && guide.Contains("Office Businesses diploma") && !guide.Contains("<b>Office Businesses</b>"),
            "holding mend texts: the Guide says what a dissolved group keeps and that it can be signed again, and names the diplomas of a takeover");
    }
}

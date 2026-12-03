using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Family;

// A player (27 Nov) found every stage of a relationship, from dating to the wedding, far too long and asked to be able to finish each in a day; the
// option "Days a stage of a relationship takes, at most" (1 to 21, 21 as it always was) is the slider the owner promised. It shortens the days of dating before
// "Make it official", of being partners before moving in, of the family's own moving in and ring, the wait before asking again and the dates offered for a
// wedding; the figures and the dates a stage asks follow, so that the days the stage is given can really earn them. A second report (29 Nov): Ask them out never
// appeared for a close friend at 100 affection and 94 trust and nothing said why; she was not open to romance (a roll made when she was met), and now the People
// page and the call each say so in one line, with the reason.
internal static partial class Program
{
    private static void LoveStages()
    {
        int kept = SocialRules.StageDays;
        try
        {
            LoveStageFull();
            LoveStageRange();
            LoveStageOneDay();
            LoveStageWhy();
        }
        finally
        {
            SocialRules.StagePace(kept);
        }
        LoveStageSources();
        LoveStageTexts();
    }

    // At 21 days a stage every wait and every figure is exactly what it was before the option.
    private static void LoveStageFull()
    {
        SocialRules.StagePace(SocialRules.StageDaysMost);
        Check(SocialRules.StageDays == 21 && SocialRules.PartnerDays == 14 && SocialRules.PartnerDates == 4 && SocialRules.MoveInDays == 21 && SocialRules.AskOutGapDays == 5
              && SocialRules.PartnerAffectionNeed == 80f && SocialRules.PartnerTrustNeed == 70f && SocialRules.MoveInTrustNeed == 85f,
            "love stages: at the full pace (21) dating to partner is 14 days, 4 dates, affection 80 and trust 70, moving in 21 days and trust 85, and a no is not asked again for 5 days, as before");
        Check(FamilyPace.MoveInDays == 7 && FamilyPace.ProposeDays == 14 && FamilyPace.ProposeAgainDays == 7 && FamilyPace.MoveInAffection == 60f
              && FamilyPace.ProposeAffection == 75f && FamilyPace.WeddingLead(0) == 7 && FamilyPace.WeddingLead(1) == 14 && FamilyPace.WeddingLead(2) == 21,
            "love stages: at the full pace the family's own figures are as before: 7 days to move in at 60, 14 to the ring at 75, 7 before proposing again, a wedding 7, 14 or 21 days ahead");
        SocialRules.StagePace(0);
        bool low = SocialRules.StageDays == 1;
        SocialRules.StagePace(-40);
        low &= SocialRules.StageDays == 1;
        SocialRules.StagePace(500);
        bool high = SocialRules.StageDays == 21;
        SocialRules.StagePace(9);
        Check(low && high && SocialRules.StageDays == 9, "love stages: a saved value outside 1 to 21 is brought into it, so a stage can never be one that cannot be passed");
        SocialRules.StagePace(SocialRules.StageDaysMost);
    }

    // Every setting: no wait is longer than the setting or than it ever was, never under a day, the figures sit between what the stage before asked and what the full
    // pace asks, and a shorter setting never asks more than a longer one.
    private static void LoveStageRange()
    {
        bool days = true, figures = true, monotone = true, weddings = true, earnable = true;
        string fault = string.Empty;
        int[] previous = null;
        float[] previousFigures = null;
        for (int setting = 1; setting <= 21; setting++)
        {
            SocialRules.StagePace(setting);
            int[] now =
            {
                SocialRules.PartnerDays, SocialRules.PartnerDates, SocialRules.MoveInDays, SocialRules.AskOutGapDays, FamilyPace.MoveInDays,
                FamilyPace.ProposeDays, FamilyPace.ProposeAgainDays
            };
            int[] full = { 14, 4, 21, 5, 7, 14, 7 };
            for (int i = 0; i < now.Length; i++)
            {
                if (now[i] < 1 || now[i] > setting || now[i] > full[i] || now[i] != Math.Min(setting, full[i]))
                {
                    days = false;
                    fault = "setting " + setting + " item " + i + " = " + now[i];
                }
                if (previous != null && now[i] < previous[i])
                {
                    monotone = false;
                }
            }
            float[] fig =
            {
                SocialRules.PartnerAffectionNeed, SocialRules.PartnerTrustNeed, SocialRules.MoveInTrustNeed, FamilyPace.MoveInAffection, FamilyPace.ProposeAffection
            };
            figures &= fig[0] >= SocialRules.DateAffection && fig[0] <= SocialRules.PartnerAffection && fig[1] >= SocialRules.DateTrust && fig[1] <= SocialRules.PartnerTrust
                       && fig[2] >= SocialRules.PartnerTrust && fig[2] <= SocialRules.MoveInTrust && fig[3] >= FamilyPace.AffectionStart && fig[3] <= 60f && fig[4] >= 60f && fig[4] <= 75f;
            // what the days of the stage can earn is always enough for what the stage asks
            earnable &= fig[0] <= SocialRules.DateAffection + SocialRules.PartnerDays * SocialRules.DayAffection + 0.001f
                        && fig[1] <= SocialRules.DateTrust + SocialRules.PartnerDays * SocialRules.DayTrust + 0.001f
                        && fig[2] <= SocialRules.PartnerTrust + SocialRules.MoveInDays * SocialRules.DayTrust + 0.001f
                        && fig[3] <= FamilyPace.AffectionStart + FamilyPace.MoveInDays * SocialRules.DayAffection + 0.001f
                        && fig[4] <= 60f + FamilyPace.ProposeDays * SocialRules.DayAffection + 0.001f;
            if (previousFigures != null)
            {
                for (int i = 0; i < fig.Length; i++)
                {
                    monotone &= fig[i] >= previousFigures[i];
                }
            }
            weddings &= FamilyPace.WeddingLead(0) >= 1 && FamilyPace.WeddingLead(0) < FamilyPace.WeddingLead(1) && FamilyPace.WeddingLead(1) < FamilyPace.WeddingLead(2)
                        && FamilyPace.WeddingLead(0) <= 7 && FamilyPace.WeddingLead(1) <= 14 && FamilyPace.WeddingLead(2) <= 21 && FamilyPace.WeddingLead(2) <= setting * 3;
            previous = now;
            previousFigures = fig;
        }
        Check(days, "love stages: for every setting from 1 to 21 each wait is the setting or its usual length, whichever is less, and never under a day" + (fault.Length > 0 ? " (" + fault + ")" : string.Empty));
        Check(monotone, "love stages: a longer setting never asks a shorter wait or a lower figure than a shorter one");
        Check(figures && earnable,
            "love stages: every figure a shortened stage asks stays between the one before and the full one, and is no more than the stage's days can earn (" + SocialRules.DayAffection + " affection and "
            + SocialRules.DayTrust + " trust a day)");
        Check(weddings, "love stages: the three wedding dates offered are always a day or more ahead, three different days, never past 7, 14 and 21, and never past the setting times their place");
        SocialRules.StagePace(8);
        Check(FamilyPace.WeddingLead(0) == 7 && FamilyPace.WeddingLead(1) == 14 && FamilyPace.WeddingLead(2) == 21,
            "love stages: at 8 days the wedding dates are the usual three");
        SocialRules.StagePace(3);
        Check(FamilyPace.WeddingLead(0) == 3 && FamilyPace.WeddingLead(1) == 6 && FamilyPace.WeddingLead(2) == 9, "love stages: at 3 days the wedding dates are 3, 6 and 9 days ahead");
        Check(FamilyPace.WeddingLead(-4) == FamilyPace.WeddingLead(0) && FamilyPace.WeddingLead(40) == FamilyPace.WeddingLead(2), "love stages: a choice outside the three is kept to them");
    }

    // The shortest setting: one day passes every stage. The two come to the door on the next day with what a day gives, and the answer can be yes.
    private static void LoveStageOneDay()
    {
        SocialRules.StagePace(1);
        int day0 = 100;
        // Asked out on day 100 at the figures that say yes; one day of what the day can earn.
        var dating = new SocialPerson
        {
            Stage = SocialStage.Dating, StageDay = day0, Compatible = true, Dates = 0,
            Affection = SocialRules.DateAffection + SocialRules.DayAffection, Trust = SocialRules.DateTrust + SocialRules.DayTrust
        };
        dating.Dates = SocialRules.PartnerDates;
        Check(SocialRules.PartnerDates == 1 && SocialRules.PartnerDays == 1,
            "love stages: with the shortest setting official asks one date and one day (the dates asked never run ahead of the days they have)");
        Check(!SocialRules.WouldCommit(dating, day0) && SocialRules.CommitWait(dating, day0) == 1 && SocialRules.WouldCommit(dating, day0 + 1) && SocialRules.CommitWait(dating, day0 + 1) == 0,
            "love stages: with the shortest setting official is turned down on the day they began dating, with one day to wait, and can be yes the next day on one date and what a day earns");
        SocialPerson dayOne = new SocialPerson { Stage = SocialStage.Dating, StageDay = day0, Affection = SocialRules.DateAffection, Trust = SocialRules.DateTrust, Dates = 1 };
        Check(!SocialRules.WouldCommit(dayOne, day0 + 1), "love stages: with no figure earned in the day it is still no, affection and trust are still to be earned");
        var partner = new SocialPerson { Stage = SocialStage.Partner, StageDay = day0, Trust = SocialRules.PartnerTrust + SocialRules.DayTrust };
        Check(!SocialRules.WouldMoveIn(partner, day0) && SocialRules.MoveInWait(partner, day0) == 1 && SocialRules.WouldMoveIn(partner, day0 + 1) && SocialRules.MoveInWait(partner, day0 + 1) == 0,
            "love stages: with the shortest setting moving in is one day after becoming partners, at the partner's own trust and what a day earns");
        // The figure shown for the next step is the one the rules ask.
        bool shown = SocialRules.Next(new SocialPerson { Stage = SocialStage.Dating, Met = true, Affection = 61f, Trust = 46f }, SocialMeter.Affection, true, false, out float need, out SocialGoal goal)
                     && goal == SocialGoal.Partner && need == SocialRules.PartnerAffectionNeed && need == 68f;
        shown &= SocialRules.Next(new SocialPerson { Stage = SocialStage.Dating, Met = true, Affection = 61f, Trust = 46f }, SocialMeter.Trust, true, false, out need, out goal) && need == 48f;
        Check(shown, "love stages: the People page's next step names the shortened figures (68 and 48 at one day), the ones the rules ask");
        // Asked out again after a no: told to ask tomorrow, and then it can be asked.
        var friend = new SocialPerson();
        friend.Memories.Add(new SocialMemory { Code = MemoryCode.AskedOut, Day = day0 });
        Check(SocialRules.AskOutWait(friend, day0) == 1 && SocialRules.AskOutWait(friend, day0 + 1) == 0, "love stages: with the shortest setting a no is asked again the next day, not five days on");
        // Neither the early game's figures nor the wedding go past what a day gives: the family's own.
        Check(FamilyPace.MoveInDays == 1 && FamilyPace.MoveInAffection == FamilyPace.AffectionStart + SocialRules.DayAffection
              && FamilyPace.ProposeDays == 1 && FamilyPace.ProposeAffection == 60f + SocialRules.DayAffection && FamilyPace.ProposeAgainDays == 1,
            "love stages: with the shortest setting the family's own moving in, ring and second proposal are one day each, at the figures a day earns");
        // What a day earns is within what the game gives in a day: three outings of the least worth at the least liking (0.7), and the day's first chat, the worst way.
        float least = float.MaxValue, trustLeast = float.MaxValue;
        foreach (OutingDef def in SocialCatalogue.Outings)
        {
            if (def.Kind <= PlanKind.Business)
            {
                least = Math.Min(least, def.Affection * 0.7f);
                trustLeast = Math.Min(trustLeast, def.Trust);
            }
        }
        float chat = SocialRules.CallAffection;
        Check(3 * least + chat >= SocialRules.DayAffection && 3 * trustLeast >= SocialRules.DayTrust,
            "love stages: a day's figures (affection " + SocialRules.DayAffection + ", trust " + SocialRules.DayTrust + ") are within what three of the poorest outings and a chat give in the rules (" + (3 * least + chat) + ", " + 3 * trustLeast + ")");
    }

    private static SocialPerson LovePerson(SocialStage stage, bool compatible, bool female, int age)
    {
        return new SocialPerson { Stage = stage, Compatible = compatible, Female = female, Age = age, AgeDay = 1, Birthday = 5, Met = true };
    }

    // Why Ask them out is not there: the one rule behind the menu and the line, and the menu is on exactly when no reason holds.
    private static void LoveStageWhy()
    {
        SocialRules.StagePace(SocialRules.StageDaysMost);
        int gap = RomanceRules.AgeGap;
        RomanceRules.Window(gap, gap);
        const int perYear = 28;
        const int day = 2;
        bool table = true;
        string fault = string.Empty;
        AskOutBlock Why(SocialPerson p, int interest, int player, bool seeing, bool partner, bool second) => SocialRules.AskOutWhy(p, interest, player, day, perYear, seeing, partner, second);
        // the player's case: a close friend, a woman of 22 for a player of 24 who is interested in women, single, and not open to romance
        SocialPerson hannah = LovePerson(SocialStage.CloseFriend, false, true, 22);
        table &= Why(hannah, RomanceRules.Women, 24, true, false, false) == AskOutBlock.NotOpen;
        hannah.Compatible = true;
        table &= Why(hannah, RomanceRules.Women, 24, true, false, false) == AskOutBlock.None;
        table &= Why(hannah, RomanceRules.Men, 24, true, false, false) == AskOutBlock.Sex && Why(hannah, RomanceRules.Anyone, 24, true, false, false) == AskOutBlock.None;
        table &= Why(hannah, RomanceRules.Women, 40, true, false, false) == AskOutBlock.Age && Why(hannah, RomanceRules.Women, 0, true, false, false) == AskOutBlock.None;
        table &= Why(hannah, RomanceRules.Women, 24, false, true, false) == AskOutBlock.Taken && Why(hannah, RomanceRules.Women, 24, true, true, false) == AskOutBlock.None
                 && Why(hannah, RomanceRules.Women, 24, true, true, true) == AskOutBlock.Second;
        table &= Why(LovePerson(SocialStage.Acquaintance, true, true, 22), RomanceRules.Women, 24, true, false, false) == AskOutBlock.NotFriend
                 && Why(LovePerson(SocialStage.Friend, true, true, 22), RomanceRules.Women, 24, true, false, false) == AskOutBlock.None;
        table &= Why(LovePerson(SocialStage.Dating, true, true, 22), RomanceRules.Women, 24, true, true, false) == AskOutBlock.Together
                 && Why(LovePerson(SocialStage.Partner, false, true, 22), RomanceRules.Women, 24, true, true, false) == AskOutBlock.Together;
        table &= Why(null, RomanceRules.Women, 24, true, false, false) != AskOutBlock.None;
        Check(table, "love why: a close friend not open to romance is told so, not of the sex or the age the options allow, with a partner and the option off or a second already, not yet a friend, or together: one reason each" + fault);

        // The menu and the reason are one rule: Ask them out is on the menu exactly when the old rule said so, over every combination.
        int checkedCases = 0;
        bool same = true;
        foreach (SocialStage stage in new[] { SocialStage.Stranger, SocialStage.Acquaintance, SocialStage.Friend, SocialStage.CloseFriend, SocialStage.Dating, SocialStage.Partner })
        {
            foreach (bool compatible in new[] { false, true })
            {
                foreach (bool female in new[] { false, true })
                {
                    foreach (int age in new[] { 17, 18, 22, 24, 33, 34, 60 })
                    {
                        foreach (int interest in new[] { RomanceRules.Anyone, RomanceRules.Women, RomanceRules.Men })
                        {
                            foreach (bool seeing in new[] { false, true })
                            {
                                foreach (bool partner in new[] { false, true })
                                {
                                    foreach (bool second in new[] { false, true })
                                    {
                                        SocialPerson p = LovePerson(stage, compatible, female, age);
                                        bool before = !p.Together && p.Stage >= SocialStage.Friend && LoveRules.MayAsk(seeing, partner, second)
                                                      && SocialRules.Romantic(p, interest, 24, day, perYear);
                                        same &= before == (Why(p, interest, 24, seeing, partner, second) == AskOutBlock.None);
                                        checkedCases++;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        Check(same, "love why: Ask them out is on the menu exactly when it was before this change and no reason holds, over " + checkedCases + " combinations of stage, openness, sex, age, wish and partner");
    }

    private static void LoveStageSources()
    {
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), list = ModSource(@"Meta\FeatureList.Life.cs");
        string life = ModSource(@"Social\SocialLife.cs"), hooks = ModSource(@"Social\Love\LoveHooks.cs"), people = ModSource(@"Social\PeopleDialog.cs"), person = ModSource(@"Social\PersonDialog.cs");
        string balance = ModSource(@"Family\FamilyBalance.cs"), planner = ModSource(@"Family\WeddingPlanner.cs"), rules = ModSource(@"Social\SocialRules.cs");
        Check(settings.Contains("public const string RomanceStageDaysId = \"romance_stage_days\";") && settings.Contains("public static int RomanceStageDays = SocialRules.StageDaysMost;")
              && settings.Contains("RomanceStageDays = Int(modId, RomanceStageDaysId, RomanceStageDays);") && settings.Contains("SocialRules.StagePace(RomanceStageDays);"),
            "love stages: 'Days a stage of a relationship takes, at most' is a saved option, the usual length by default, handed to the rules when the settings load");
        Check(mod.Contains("AddSlider(Settings.RomanceStageDaysId, \"reallife_romance_stage_days\", SocialRules.StageDaysLeast, SocialRules.StageDaysMost, Settings.RomanceStageDays,")
              && mod.Contains("v => { Settings.RomanceStageDays = v; SocialLife.ApplyWindow(); }") && life.Contains("SocialRules.StagePace(Settings.RomanceStageDays);"),
            "love stages: the option is a slider on the options page that hands the rules the pace, and asking who the player is interested in hands it too, so a preset or a reset is never stale");
        Check(tree.Contains("FreeOpts(\"romance_younger\", \"romance_older\", \"romance_stage_days\")") && tree.Contains("Also(\"romance_stage_days\",") && list.Contains("Owns(Settings.RomanceStageDaysId)"),
            "love stages: the option has its place in the options tree, its search words and the Social feature, and no preset sets it");
        Check(list.Contains("Fact(\"social_partner_aff\", () => Guide.Number(SocialRules.PartnerAffectionNeed))") && list.Contains("Fact(\"social_partner_trust\", () => Guide.Number(SocialRules.PartnerTrustNeed))")
              && list.Contains("Fact(\"social_movein_trust\", () => Guide.Number(SocialRules.MoveInTrustNeed))") && list.Contains("Fact(\"social_partner_days\", () => SocialRules.PartnerDays")
              && list.Contains("Fact(\"social_movein_days\", () => SocialRules.MoveInDays") && list.Contains("Fact(\"family_move_in_days\", () => Family.FamilyBalance.MoveInDaysTogether")
              && list.Contains("Fact(\"family_propose_days\", () => Family.FamilyBalance.ProposeDaysTogether") && list.Contains("Fact(\"family_propose_again\", () => Family.FamilyBalance.ProposeAgainDays"),
            "love stages: every number of days and every figure the Guide tells is read from the pace's own values, not from the full ones");
        Check(rules.Contains("PartnerAffectionNeed : meter == SocialMeter.Trust ? PartnerTrustNeed") && rules.Contains("meter == SocialMeter.Trust ? MoveInTrustNeed : 0f")
              && rules.Contains("person.Affection >= PartnerAffectionNeed && person.Trust >= PartnerTrustNeed") && rules.Contains("person.Trust >= MoveInTrustNeed && day - person.StageDay >= MoveInDays"),
            "love stages: the next step, official and moving in all ask the same shortened figures");
        string courtship = ModSource(@"Family\Courtship.cs"), home = ModSource(@"Family\HomeLife.cs"), affairs = ModSource(@"Family\FamilyAffairs.cs");
        Check(courtship.Contains("Partner.Affection >= FamilyBalance.ProposeAffection && Partner.DaysTogether >= FamilyBalance.ProposeDaysTogether") && courtship.Contains("FamilyBalance.ProposeAgainDays")
              && home.Contains("p.Affection >= FamilyBalance.MoveInAffection && Partner.DaysTogether >= FamilyBalance.MoveInDaysTogether") && affairs.Contains("FamilyBalance.ProposeDaysTogether - Partner.DaysTogether")
              && planner.Contains("FamilyPace.WeddingLead(pick)") && !planner.Contains("DaysAhead[") && !balance.Contains("public const int ProposeDaysTogether") && !balance.Contains("public const int MoveInDaysTogether") && balance.Contains("FamilyPace.ProposeDays") && balance.Contains("FamilyPace.MoveInDays"),
            "love stages: the ring, moving in, the second proposal and the wedding's dates read the paced values and no copy of the old numbers is left");
        // The city's own couples and the rivals keep their own pace: nothing of theirs reads the option or the rules of the player's stages.
        var strangers = new List<string>();
        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        foreach (string folder in new[] { "Population", "Rivals", "RivalsSeen", "Tycoons" })
        {
            string path = System.IO.Path.Combine(root, folder);
            if (!System.IO.Directory.Exists(path))
            {
                continue;
            }
            foreach (string file in System.IO.Directory.GetFiles(path, "*.cs", System.IO.SearchOption.AllDirectories))
            {
                string code = System.IO.File.ReadAllText(file);
                if (code.Contains("RomanceStageDays") || code.Contains("SocialRules.StageDays") || code.Contains("SocialRules.Paced") || code.Contains("SocialRules.PartnerDays") || code.Contains("FamilyPace.WeddingLead"))
                {
                    strangers.Add(file.Substring(root.Length + 1));
                }
            }
        }
        Check(strangers.Count == 0, "love stages: the city's own couples and the rivals keep their own pace, the option never reaches them (" + string.Join(", ", strangers) + ")");
        // Both interfaces show the same words: the line is part of the call's own message and the People page's text, which the kit reads from the game's dialogue.
        Check(hooks.Contains("public static string WhyLine(SocialPerson p)") && hooks.Contains("return Why(p) == AskOutBlock.None;") && people.Contains("LoveHooks.MayAskOut(p) ? SocialLife.T(\"reallife_social_people_romance\") : LoveHooks.WhyLine(p)")
              && person.Contains("string why = LoveHooks.WhyLine(_p);") && person.Contains("greeting + \"\\n\" + why"),
            "love why: the People page and the call both say why Ask them out is not there, from the one rule, in the dialogue text both interfaces draw");
        foreach (string key in new[]
                 {
                     "reallife_social_why_together", "reallife_social_why_not_open", "reallife_social_why_sex", "reallife_social_why_age", "reallife_social_why_taken", "reallife_social_why_second",
                     "reallife_social_why_friend"
                 })
        {
            Check(hooks.Contains("\"" + key + "\""), "love why: the reason's text " + key + " is written whole in the code, for somebody to be told");
        }
    }

    private static void LoveStageTexts()
    {
        Dictionary<string, string> en = LocaleFile("en");
        string[] why =
        {
            "reallife_social_why_together", "reallife_social_why_not_open", "reallife_social_why_sex", "reallife_social_why_age", "reallife_social_why_taken", "reallife_social_why_second",
            "reallife_social_why_friend"
        };
        bool plain = true;
        string fault = string.Empty;
        foreach (string key in why)
        {
            if (!en.TryGetValue(key, out string text) || text.Length == 0 || text.Contains("\n") || text.Contains("!") || text.Contains(";") || text.IndexOf('\u2013') >= 0 || text.IndexOf('\u2014') >= 0
                || text.Length > 120 || (key != "reallife_social_why_taken" && !text.Contains("{first}")) || (key == "reallife_social_why_taken" && !text.Contains("{partner}")))
            {
                plain = false;
                fault += " " + key;
            }
        }
        Check(plain, "love why: each reason is one plain line with the person's first name (or the partner's), no dash, no exclamation mark" + fault);
        bool tip = en.TryGetValue("reallife_romance_stage_days", out string label) && label.Length > 0 && label.Length <= 60 && en.TryGetValue("reallife_opt_tip_romance_stage_days", out string tipText)
                   && tipText.Length <= 190 && tipText.Split(' ').Length <= 32 && tipText.Contains("21") && !tipText.Contains(";");
        Check(tip, "love stages: the option has a short label and a tip of at most 32 words and 190 characters that names the usual 21");
        Check(WhatsNewHas(en, "Ask them out never appeared for a friend who was not open to romance") && WhatsNewHas(en, "A new option sets how many days each step of a relationship takes"),
            "love stages: What's new tells of the fix and the option");
        string guide = en.TryGetValue("reallife_guide_social", out string g) ? g : string.Empty;
        string family = en.TryGetValue("reallife_guide_family", out string f) ? f : string.Empty;
        Check(guide.Contains("Days a stage of a relationship takes, at most") && guide.Contains("{social_stage_least}") && guide.Contains("{social_stage_most}") && guide.Contains("says why in one line")
              && family.Contains("nearer when you shorten the days a stage of a relationship takes"),
            "love stages: the Guide names the option, its range and the line that says why, and the family page says the wedding dates come nearer");
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul;
using RealLifeOverhaul.Careers;

// Sweep 52, "small": the Campus cards (a passed course says Completed with a tick, a running one Studying, a switch hides the passed ones and the filter counts follow, in both
// interfaces) and the office matters of every career (told in full, each answer's cost and gain in plain words made from its own numbers, the result told after it, the last few
// kept in a list on the page and in the save, the phone notice opening the page).
internal static partial class Program
{
    private static void SmallCampus()
    {
        var f = new StudyFile();
        CourseDef a = StudyCatalogue.All[0], b = StudyCatalogue.All[1], c = StudyCatalogue.All[2];
        Check(CampusCards.StateOf(f, a) == CourseState.None && CampusCards.StateOf(null, a) == CourseState.None && CampusCards.StateOf(f, null) == CourseState.None, "small campus: a course not taken has no state");
        f.Courses.Add(new Enrolment { Course = a.Id, Stage = (int)EnrolStage.Studying });
        f.Courses.Add(new Enrolment { Course = b.Id, Stage = (int)EnrolStage.Exam });
        f.Results.Add(new Enrolment { Course = c.Id, Stage = (int)EnrolStage.Passed });
        Check(CampusCards.StateOf(f, a) == CourseState.Studying && CampusCards.StateOf(f, b) == CourseState.Studying && CampusCards.StateOf(f, c) == CourseState.Completed,
            "small campus: a course under way is Studying (classes or exam) and a passed one is Completed");
        f.Results.Add(new Enrolment { Course = a.Id, Stage = (int)EnrolStage.Passed });
        Check(CampusCards.StateOf(f, a) == CourseState.Studying, "small campus: a retake under way shows Studying, not Completed");
        var other = new StudyFile();
        other.Results.Add(new Enrolment { Course = c.Id, Stage = (int)EnrolStage.Failed });
        other.Results.Add(new Enrolment { Course = b.Id, Stage = (int)EnrolStage.Withdrawn });
        Check(CampusCards.StateOf(other, c) == CourseState.None && CampusCards.StateOf(other, b) == CourseState.None, "small campus: a failed or withdrawn course is not Completed");
        var refresher = new StudyFile();
        refresher.Results.Add(new Enrolment { Course = StudyCatalogue.DrivingRefresher, Stage = (int)EnrolStage.Passed });
        Check(CampusCards.StateOf(refresher, StudyCatalogue.Find(StudyCatalogue.DrivingRefresher)) == CourseState.None, "small campus: the driving refresher can be taken again, so it is never Completed");
        Check(CampusCards.Listed(false, CourseState.Completed) && !CampusCards.Listed(true, CourseState.Completed) && CampusCards.Listed(true, CourseState.Studying) && CampusCards.Listed(true, CourseState.None),
            "small campus: the switch hides the Completed ones and no others");
        // Every course on offer: with the switch on, what is listed is what is on offer less what is Completed, and the counts by subject follow.
        var all = new StudyFile();
        int passed = 0;
        for (int i = 0; i < StudyCatalogue.All.Length; i += 3)
        {
            all.Results.Add(new Enrolment { Course = StudyCatalogue.All[i].Id, Stage = (int)EnrolStage.Passed });
        }
        int listedOn = 0, listedOff = 0;
        for (int i = 0; i < StudyCatalogue.All.Length; i++)
        {
            CourseState s = CampusCards.StateOf(all, StudyCatalogue.All[i]);
            passed += s == CourseState.Completed ? 1 : 0;
            listedOn += CampusCards.Listed(true, s) ? 1 : 0;
            listedOff += CampusCards.Listed(false, s) ? 1 : 0;
        }
        Check(listedOff == StudyCatalogue.All.Length && listedOn == StudyCatalogue.All.Length - passed && passed > 0, "small campus: the switch takes out exactly the passed courses (" + passed + " of " + StudyCatalogue.All.Length + ")");
        Check(CampusCards.Key(CourseState.None) == null && CampusCards.Key(CourseState.Completed) == "reallife_campus_card_completed" && CampusCards.Key(CourseState.Studying) == "reallife_campus_card_studying", "small campus: the words of the states");

        string live = ModSource(@"Ui\Work\CampusLive.cs");
        string classic = ModSource(@"Careers\CampusApp.cs");
        string pages = ModSource(@"Ui\Work\WorkTabPages.cs");
        string cards = ModSource(@"Ui\Work\WorkCards.cs");
        string view = ModSource(@"Careers\CampusView.cs");
        Check(live.Contains("CampusCards.StateOf(f, c)") && live.Contains("CampusCards.Listed(hide, state)") && live.Contains("\"\\u2713 \"") && live.Contains("t.SwitchLabel") && live.Contains("case HideDone:")
              && live.Contains("CampusView.Flip()"), "small campus: the kit's cards say Completed with a tick and Studying, leave the passed ones out when the switch is on, and the switch is a chip that flips it");
        Check(live.IndexOf("CampusCards.Listed(hide, state)", StringComparison.Ordinal) < live.IndexOf("t.Rows.Add(r);", StringComparison.Ordinal)
              && live.IndexOf("t.Rows.Add(r);", StringComparison.Ordinal) < live.IndexOf("t.SwitchLabel", StringComparison.Ordinal), "small campus: the rows are left out before the page counts them, so each filter chip's count follows the switch");
        Check(pages.Contains("m.Switch = b.ModelAt(b.Count - 1);") && cards.Contains("m.HasSwitch") && ModSource(@"Ui\Work\WorkRow.cs").Contains("public string SwitchLabel;"), "small campus: the switch stands after the filter chips of a cards page, with the tick the chips have");
        Check(classic.Contains("CampusCards.StateOf(f, c)") && classic.Contains("CampusCards.Listed(hide, state)") && classic.Contains("CampusView.Flip()") && classic.Contains("\"reallife_campus_show_done\" : \"reallife_campus_hide_done\"")
              && classic.Contains("\\u2713 "), "small campus: the classic table says the same, has the same switch as a button, and drops the passed rows from its table and filters");
        Check(view.Contains("PlayerPrefs.GetInt(Pref, 0)") && view.Contains("PlayerPrefs.SetInt(Pref, _hide)") && !view.Contains("Update") && !view.Contains("modData"), "small campus: the switch is kept on this computer in the game's settings, read once, never in the save or sent");
        // Studying is the one set of words in both interfaces; certificates in this mod never run out (a passed one is kept as a qualification for good), so no card says "Renew by".
        Check(!ModSource(@"Careers\Study\StudyCatalogue.cs").Contains("Expire") && !ModSource(@"Careers\CareersModel.cs").Contains("Expire"), "small campus: no course or pass of the catalogue runs out (the refresher, which repeats, is the one that can be taken again)");
        Dictionary<string, string>[] langs = LanguageWords(out string[] codes);
        bool words = langs.Length >= 3;
        for (int l = 0; l < Math.Min(3, langs.Length); l++)
        {
            foreach (string key in new[] { "reallife_campus_card_completed", "reallife_campus_card_studying", "reallife_campus_hide_done", "reallife_campus_show_done", "reallife_campus_done_count", "reallife_campus_all_done" })
            {
                words &= langs[l] != null && langs[l].ContainsKey(key) && langs[l][key].Length > 0;
            }
            words &= langs[l] != null && langs[l]["reallife_campus_done_count"].Contains("{n}");
        }
        Check(words, "small campus: every text is in English, Portuguese and Chinese");
    }

    private static MatterRules.Say MatterSay(Dictionary<string, string> words)
    {
        return (key, pairs) =>
        {
            string text;
            if (!words.TryGetValue(key, out text))
            {
                return "<missing " + key + ">";
            }
            for (int i = 0; pairs != null && i + 1 < pairs.Length; i += 2)
            {
                text = text.Replace("{" + pairs[i] + "}", pairs[i + 1]);
            }
            return text;
        };
    }

    private static void SmallMatters()
    {
        Dictionary<string, string>[] langs = LanguageWords(out string[] codes);
        if (langs.Length < 3 || langs[0] == null)
        {
            Check(false, "small matters: the English texts are read");
            return;
        }
        Check(LifeRules.Matters.Length == 8 && ProCatalogue.All.Length > 0, "small matters: every career (" + ProCatalogue.All.Length + ") is offered the same " + LifeRules.Matters.Length + " matters");
        string boss = null;
        int longest = 0, told = 0, raised = 0;
        string worst = string.Empty;
        string employer = "Hudson City Cleaning Cooperative Ltd";   // a long employer name: the notices must fit with the longest
        bool allPresent = true, numbers = true, placeholders = true, noMissing = true;
        for (int lang = 0; lang < 3; lang++)
        {
            MatterRules.Say say = MatterSay(langs[lang]);
            foreach (string end in new[] { "_title", "_story", "_a_result", "_b_result", "_a", "_b", "" })
            {
                foreach (Matter m in LifeRules.Matters)
                {
                    string key = "reallife_life_matter_" + m.Key + end;
                    allPresent &= langs[lang].ContainsKey(key) && langs[lang][key].Trim().Length > 0;
                }
            }
            foreach (string key in new[] { "reallife_life_matter_lapsed", "reallife_life_matter_lapsed_choice", "reallife_life_matter_notice", "reallife_life_matter_done", "reallife_life_effect_up", "reallife_life_effect_down",
                "reallife_life_effect_none", "reallife_life_effect_burnout", "reallife_life_effect_boss", "reallife_life_change_up", "reallife_life_change_down", "reallife_life_change_none",
                "reallife_life_change_burnout", "reallife_life_recent_section", "reallife_work_recent_matters" })
            {
                allPresent &= langs[lang].ContainsKey(key) && langs[lang][key].Trim().Length > 0;
            }
            foreach (Profession p in ProCatalogue.All)
            {
                for (int mi = 0; mi < LifeRules.Matters.Length; mi++)
                {
                    Matter m = LifeRules.Matters[mi];
                    string story = say(MatterRules.StoryKey(m), "employer", employer);
                    noMissing &= !story.Contains("<missing") && story.Contains(employer) && !story.Contains("{") && !say(MatterRules.TitleKey(m)).Contains("<missing");
                    for (int bk = 0; bk < 4; bk++)
                    {
                        var kind = (BossKind)bk;
                        for (int ans = 0; ans < 3; ans++)
                        {
                            bool first = ans == (int)MatterAnswer.First;
                            string brings = MatterRules.Brings(m, first, kind, say);
                            MatterEffect e = MatterRules.EffectOf(m, first, kind);
                            // the words give the very numbers the answer applies
                            numbers &= (e.Favour == 0 || brings.Contains(Math.Abs(e.Favour).ToString(CultureInfo.InvariantCulture))) && !brings.Contains("<missing") && !brings.Contains("{");
                            numbers &= (e.Burnout > 0) == brings.Contains((e.Burnout / 10).ToString(CultureInfo.InvariantCulture) + "%");
                            int fav, burn;
                            MatterOutcome o = MatterRules.Settle(mi, (MatterAnswer)ans, 100, m, kind, ans == 0 ? 14 : -14, ans == 0 ? 990 : 0, out fav, out burn);
                            string notice = MatterRules.Notice(o, kind, employer, say);
                            noMissing &= !notice.Contains("<missing") && !notice.Contains("{");
                            string listed = MatterRules.Result(o, say) + MatterRules.ChoiceOf(o, say);
                            noMissing &= !listed.Contains("<missing") && !listed.Contains("{");
                            told++;
                            if (notice.Length > longest)
                            {
                                longest = notice.Length;
                                worst = notice;
                            }
                        }
                    }
                    string up = MatterRules.Raised(m, employer, say);
                    raised++;
                    noMissing &= !up.Contains("<missing") && !up.Contains("{");
                    if (lang == 0)
                    {
                        longest = Math.Max(longest, up.Length);
                        if (up.Length > MatterRules.NoticeMost)
                        {
                            worst = up;
                            longest = Math.Max(longest, up.Length);
                        }
                    }
                }
            }
            placeholders &= langs[lang]["reallife_life_matter_done"].Contains("{result}") && langs[lang]["reallife_life_matter_done"].Contains("{effect}") && langs[lang]["reallife_life_matter_done"].Contains("{employer}")
                            && langs[lang]["reallife_life_matter_notice"].Contains("{what}") && langs[lang]["reallife_life_matter_notice"].Contains("{days}")
                            && langs[lang]["reallife_life_effect_up"].Contains("{n}") && langs[lang]["reallife_life_effect_down"].Contains("{n}") && langs[lang]["reallife_life_effect_burnout"].Contains("{n}")
                            && langs[lang]["reallife_life_effect_boss"].Contains("{boss}") && langs[lang]["reallife_life_change_up"].Contains("{n}") && langs[lang]["reallife_life_change_down"].Contains("{n}")
                            && langs[lang]["reallife_life_change_burnout"].Contains("{n}") && langs[lang]["reallife_life_matter_lapsed_choice"].Contains("{choice}");
        }
        Check(allPresent && placeholders, "small matters: every matter's title, telling, answers and results, and every sentence about them, is in English, Portuguese and Chinese with its words");
        Check(noMissing && numbers, "small matters: every career's every matter, answer, boss and way it ends reads whole in all three languages, and each answer's words give its real numbers (" + told + " tellings, " + raised + " matters raised)");
        Check(longest > 0 && longest <= MatterRules.NoticeMost, "small matters: the longest notice is " + longest + " characters of " + MatterRules.NoticeMost + " with a long employer's name (" + (longest > MatterRules.NoticeMost ? worst : "fits") + ")");
        string enText = string.Empty;
        foreach (Matter m in LifeRules.Matters)
        {
            enText += langs[0]["reallife_life_matter_" + m.Key + "_story"] + langs[0]["reallife_life_matter_" + m.Key + "_a_result"] + langs[0]["reallife_life_matter_" + m.Key + "_b_result"] + langs[0]["reallife_life_matter_" + m.Key + "_title"];
        }
        Check(!enText.Contains("!") && !enText.Contains("\u2014") && !enText.Contains("\u2013") && !enText.Contains(";") && !enText.Contains(" - "), "small matters: the English tellings keep the style (no dash, no exclamation mark, no semicolon)");
        // the rules
        Matter credit = LifeRules.Matters[0], shortcut = LifeRules.Matters[7], weekend = LifeRules.Matters[1];
        Check(MatterRules.EffectOf(credit, true, BossKind.Micromanager).Favour == -4 && MatterRules.EffectOf(credit, true, BossKind.Mentor).Favour == 5 && MatterRules.EffectOf(credit, false, BossKind.Mentor).Favour == -2
              && MatterRules.EffectOf(weekend, true, BossKind.Driver).Burnout == 120 && MatterRules.EffectOf(weekend, false, BossKind.Driver).Burnout == 0 && MatterRules.EffectOf(credit, true, BossKind.Driver).BossSways
              && !MatterRules.EffectOf(credit, false, BossKind.Driver).BossSways && !MatterRules.EffectOf(weekend, true, BossKind.Driver).BossSways, "small matters: an answer's effect is the favour, the burnout and the boss's say the rules always had");
        int nf, nb;
        MatterOutcome capped = MatterRules.Settle(1, MatterAnswer.First, 5, weekend, BossKind.Driver, LifeRules.FavourMost, 950, out nf, out nb);
        Check(nf == LifeRules.FavourMost && nb == 1000 && capped.Favour == 0 && capped.Burnout == 50, "small matters: what is told is what really changed after the limits (favour held at its most, burnout at a thousand)");
        MatterOutcome lapsed = MatterRules.Settle(7, MatterAnswer.Lapsed, 9, shortcut, BossKind.Mentor, 0, 0, out nf, out nb);
        Check(lapsed.Favour == shortcut.FavourB && lapsed.Burnout == 0 && !lapsed.First, "small matters: a matter not answered in time goes the second way, as it always did, and says so");
        Check(MatterRules.Told(lapsed, MatterSay(langs[0])).StartsWith(langs[0]["reallife_life_matter_lapsed"], StringComparison.Ordinal), "small matters: a lapse is told in the result");
        // the last few, and the save
        var list = new List<MatterOutcome>();
        for (int i = 0; i < 8; i++)
        {
            MatterRules.Keep(list, new MatterOutcome { Matter = i % 8, Answer = i % 3, Day = 100 + i, Favour = i - 3, Burnout = i * 10 });
        }
        Check(list.Count == MatterRules.RecentMost && list[0].Day == 103 && list[list.Count - 1].Day == 107, "small matters: the job keeps the last " + MatterRules.RecentMost + ", the newest last");
        string line = MatterRules.Encode(list);
        var back = new List<MatterOutcome>();
        MatterRules.Decode(line, back);
        bool same = back.Count == list.Count && !line.Contains("|") && !line.Contains(";") && !line.Contains("~");
        for (int i = 0; same && i < list.Count; i++)
        {
            same = back[i].Matter == list[i].Matter && back[i].Answer == list[i].Answer && back[i].Day == list[i].Day && back[i].Favour == list[i].Favour && back[i].Burnout == list[i].Burnout;
        }
        Check(same, "small matters: the list survives a save and a load, and holds nothing the save's line cannot");
        MatterRules.Decode(null, back);
        bool empty = back.Count == 0;
        MatterRules.Decode("", back);
        empty &= back.Count == 0;
        MatterRules.Decode("99:0:5:1:1,x,1:9:5:1:1,2:1:7:-2:0,3:1", back);
        Check(empty && back.Count == 1 && back[0].Matter == 2 && back[0].Favour == -2, "small matters: a save from before the list, or a damaged one, loads with what can be read and nothing else");
        // the places
        string life = ModSource(@"Careers\CareersDirector.Life.cs");
        string classic = ModSource(@"Careers\CareerApp.Life.cs");
        string manage = ModSource(@"Ui\Work\CareerLive.Manage.cs");
        string pages = ModSource(@"Ui\Work\CareerPages.cs");
        string myJob = ModSource(@"Ui\Work\CareerMyJob.cs");
        string store = ModSource(@"Careers\Work\WorkStore.cs");
        Check(life.Contains("MatterRules.Raised(m,") && life.Contains("TabJob, null)") && life.Contains("MatterRules.Notice(o,") && life.Contains("MatterRules.Settle(") && life.Contains("Answer(j, MatterAnswer.Lapsed, day)")
              && life.Contains("MatterRules.Keep(j.Matters, o)"), "small matters: the phone notice says what happened and opens My job, and every answer (a lapse too) applies the rules' numbers, tells the result and is kept");
        Check(manage.Contains("MatterRules.Brings(") && manage.Contains("cj.Recent.Add(") && pages.Contains("public CareerMatter Matter;") && pages.Contains("j.Matter.Buttons[0] = b.ModelAt(a);") && myJob.Contains("CareerMatterBlock.Lay(")
              && myJob.Contains("CareerMatterBlock.LayRecent("), "small matters: the kit's My job tells the matter in full over its two answers, each with what it brings and costs, and lists the last few");
        Check(classic.Contains("MatterRules.StoryKey(m)") && classic.Contains("MatterRules.Brings(m, true,") && classic.Contains("MatterRules.Brings(m, false,") && classic.Contains("j.Matters.Count > 0") && classic.Contains("MatterRules.Result(o,"),
            "small matters: the classic My job page tells the same, and lists the last few");
        Check(store.Contains(".Add(MatterRules.Encode(j.Matters))") && store.Contains("MatterRules.Decode(x.Text(), j.Matters);") && store.IndexOf(".Add(j.LostMinutes).Add(MatterRules.Encode", StringComparison.Ordinal) > 0,
            "small matters: the list is the last field of the job's record, so a save from before it loads with none");
        Check(!ModSource(@"Careers\Work\MatterRules.cs").Contains("UnityEngine") && !ModSource(@"Careers\Work\MatterRules.cs").Contains("Random(") && !ModSource(@"Careers\Work\MatterRules.cs").Contains("GoingPublic"),
            "small matters: the rules have no game types and no random, so the same save gives the same telling on every machine");
    }
}

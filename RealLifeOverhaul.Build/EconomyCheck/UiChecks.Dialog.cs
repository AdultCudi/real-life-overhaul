using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Ui;

internal static partial class Program
{
    private static bool _dialogChecked;

    // The game's conversations on the kit, every state: the dialogue panel docked at the right with its forms, the spoken
    // line's card at the top, the scenes as the decision card or the conversation, laid out by the screen checks in every
    // language and frame with the commands their screens answer. A call's form stands on the Contacts screen's call card:
    // it is laid here with the same rules. The rules the screens read the game by, and their ways to the game, once.
    static partial void UiCasesDialog(UiScreenDef def, List<UiScreenCase> cases)
    {
        switch (def.Id)
        {
            case "dialog":
                foreach (string state in UiSamples.DialogStates)
                {
                    if (!UiSamples.DialogChecked(state))
                    {
                        continue;
                    }
                    string st = state;
                    cases.Add(new UiScreenCase
                    {
                        Def = def, Name = "dialog (" + st + ")", Title = "Dialogue", Commands = DialogCommands,
                        Lay = (s, f, dark, k, t) => UiSamples.DialogDocked(s, f, dark, k, t, st)
                    });
                }
                break;
            case "monologue":
                foreach (string state in UiSamples.MonologueStates)
                {
                    string st = state;
                    cases.Add(new UiScreenCase
                    {
                        Def = def, Name = "monologue (" + st + ")", Title = "Spoken lines", Commands = MonologueCommands, Overlay = true,
                        Lay = (s, f, dark, k, t) => UiMonologue.Lay(s, UiSamples.Monologue(t, st), f, dark)
                    });
                }
                break;
            case "scenes":
                foreach (string state in UiSamples.SceneStates)
                {
                    string st = state;
                    cases.Add(new UiScreenCase
                    {
                        Def = def, Name = "scenes (" + st + ")", Title = "Scenes", Commands = SceneCommands,
                        Lay = (s, f, dark, k, t) => UiSamples.Scene(s, f, dark, k, t, st)
                    });
                }
                break;
            default:
                return;
        }
        if (!_dialogChecked)
        {
            _dialogChecked = true;
            DialogRuleChecks();
            DialogPhoneChecks();
            DialogSceneChecks();
            DialogCallChecks();
            DialogTalkLooks();
            DialogFormLooks();
            DialogSourceChecks();
            DialogTimings();
        }
    }

    // What a line costs to lay out again, as a new line, a press or the pointer over an answer asks for it: the heaviest
    // form docked at the right (a delivery's goods, each with its steps) and a tow's call card in Contacts, each held to the
    // 2 ms slice and the 16 KB the Contacts screen is held to.
    private static void DialogTimings()
    {
        UiWords en = UiWords("en");
        var s = new UiScene();
        UiFrame frame = UiFrame.FullMenu(16f / 9f, "Dialogue");
        UiConversationModel goods = UiSamples.Dialog(en, "furniture");
        double ms = DialogLayoutTime(s, goods, frame, 200);
        long bytes = DialogLayoutBytes(s, goods, frame);
        Check(ms < 2.0, "ui timings: laying a conversation with a delivery's goods out takes " + ms.ToString("0.000") + " ms, under the 2 ms slice");
        Check(bytes < 16384, "ui timings: laying the conversation out again allocates " + bytes + " bytes, under 16 KB");
        Console.WriteLine("    ui: a conversation with a delivery's form " + ms.ToString("0.000") + " ms, " + bytes + " bytes, " + s.ItemCount + " items, " + s.NodeCount + " targets");

        UiFrame contacts = UiFrame.FullMenu(16f / 9f, "Contacts");
        UiContactsModel tow = UiSamples.TowCall(en);
        double callMs = DialogCallTime(s, tow, contacts, 200);
        long callBytes = DialogCallBytes(s, tow, contacts);
        Check(callMs < 2.0, "ui timings: laying a call's form on the call card out takes " + callMs.ToString("0.000") + " ms, under the 2 ms slice");
        Check(callBytes < 16384, "ui timings: laying the call out again allocates " + callBytes + " bytes, under 16 KB");
        Console.WriteLine("    ui: a tow's call card in Contacts " + callMs.ToString("0.000") + " ms, " + callBytes + " bytes, " + s.ItemCount + " items, " + s.NodeCount + " targets");
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static double DialogLayoutTime(UiScene s, UiConversationModel m, UiFrame frame, int times)
    {
        UiConversation.LayDocked(s, m, frame, true, UiDefaultKeys.Keyboard);
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < times; i++)
        {
            UiConversation.LayDocked(s, m, frame, (i & 1) == 0, UiDefaultKeys.Keyboard);
        }
        return watch.Elapsed.TotalMilliseconds / times;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static long DialogLayoutBytes(UiScene s, UiConversationModel m, UiFrame frame)
    {
        long start = GC.GetAllocatedBytesForCurrentThread();
        UiConversation.LayDocked(s, m, frame, true, UiDefaultKeys.Keyboard);
        return GC.GetAllocatedBytesForCurrentThread() - start;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static double DialogCallTime(UiScene s, UiContactsModel m, UiFrame frame, int times)
    {
        UiContacts.Lay(s, m, frame, true, UiDefaultKeys.Keyboard);
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < times; i++)
        {
            UiContacts.Lay(s, m, frame, (i & 1) == 0, UiDefaultKeys.Keyboard);
        }
        return watch.Elapsed.TotalMilliseconds / times;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static long DialogCallBytes(UiScene s, UiContactsModel m, UiFrame frame)
    {
        long start = GC.GetAllocatedBytesForCurrentThread();
        UiContacts.Lay(s, m, frame, true, UiDefaultKeys.Keyboard);
        return GC.GetAllocatedBytesForCurrentThread() - start;
    }

    private static readonly int[] DialogCommands =
    {
        UiConversation.ChoiceCommand, UiFormRows.FieldCommand, UiFormRows.LessCommand, UiFormRows.MoreCommand, UiFormRows.OptionCommand, UiFormRows.RowCommand,
        UiFormRows.SwatchCommand, UiFormRows.RemoveCommand
    };

    private static readonly int[] MonologueCommands = { UiMonologue.CloseCommand, UiMonologue.SkipCommand };

    private static readonly int[] SceneCommands = { UiDecision.ChoiceCommand, UiDecision.ButtonCommand, UiConversation.ChoiceCommand };

    // The Contacts window under a call, the call card and the form on it.
    private static readonly int[] DialogCallCommands =
    {
        UiAppWindow.NavCommand, UiAppWindow.ActionCommand, UiMessageList.RowCommand, UiMessageList.SearchCommand, UiMessageList.ClearCommand, UiContacts.SideCommand, UiContacts.ActionCommand,
        UiConversation.ChoiceCommand, UiConversation.FormCommand, UiConversation.FormLess, UiConversation.FormMore, UiCallCard.ChoiceCommand, UiCallCard.ButtonCommand,
        UiFormRows.OptionCommand, UiFormRows.RowCommand, UiFormRows.SwatchCommand, UiFormRows.RemoveCommand
    };

    // How the screens read the game: who speaks, the mood by a line, a scene list's lines, which forms the kit leaves to the
    // game, a label's lines on one, a colour's swatch, a total's weight; and the dialogue panel's answers on 1 to 9.
    private static void DialogRuleChecks()
    {
        Check(DialogRules.SpeakerName("dialog_bank_npc_name", "Banker") == "Banker" && DialogRules.SpeakerName("Rosa Stanley", null) == "Rosa Stanley"
              && DialogRules.SpeakerName("reallife-business", null) == null && DialogRules.SpeakerName("ba:businesstype_bank", null) == null
              && DialogRules.SpeakerName("emp_4411", null) == null && DialogRules.SpeakerName("  ", "  ") == null,
            "dialog: the speaker is the game's words for its name key, a plain name as it is, and never a record's id or an untranslated key");
        Check(DialogRules.MoodIcon(1) == UiIcon.SmileyHappy && DialogRules.MoodIcon(0) == UiIcon.SmileyMeh && DialogRules.MoodIcon(-1) == UiIcon.SmileySad
              && DialogRules.MoodIcon(-2) == UiIcon.None, "dialog: the mood by a line is the game's content, unsure or angry face, and nothing where the game shows none");
        DialogRules.SplitInfo("Nadia Haddad talks you through it.\n<size=80%>Question 2 of 4</size>", out string said, out string progress);
        DialogRules.SplitInfo("The interview is over.", out string plain, out string none);
        DialogRules.SplitInfo(null, out string empty, out string nothing);
        Check(said == "Nadia Haddad talks you through it." && progress == "Question 2 of 4" && plain == "The interview is over." && none == null && empty == null && nothing == null,
            "dialog: a scene list's lines split into what is said and the progress it writes small, as plain words");
        Check(DialogRules.Look(true, 0) == SceneLook.Talk && DialogRules.Look(false, DialogRules.BodyMost) == SceneLook.Decision && DialogRules.Look(false, DialogRules.BodyMost + 1) == SceneLook.Talk,
            "dialog: questions and answers, and a moment longer than the card holds, take the conversation; a short moment the card");
        Check(DialogRules.Casino("RouletteDialog") && DialogRules.Casino("BlackjackDialog") && DialogRules.Casino("SlotMachineDialog") && !DialogRules.Casino("BankDialog") && !DialogRules.Casino(null)
              && DialogRules.CasinoForm("RouletteBetSettings") && !DialogRules.CasinoForm("BankLoan") && !DialogRules.CasinoForm(null),
            "dialog: the casino's games and their bets stay the game's own; every other form is the kit's");
        Check(DialogRules.OneLine("Friendbook Ads\n$120 a day") == "Friendbook Ads · $120 a day" && DialogRules.OneLine("<b>Leave</b>") == "Leave" && DialogRules.OneLine(null) == null,
            "dialog: an answer's words stand on one line, the game's line breaks as a middle dot");
        bool swatch = DialogRules.SwatchColour(DialogRules.Swatch(18, 200, 255), out byte r, out byte g, out byte b) && r == 18 && g == 200 && b == 255;
        Check(swatch && !DialogRules.SwatchColour("dialog:swatch:12", out _, out _, out _) && !DialogRules.SwatchColour("ba:item_apple", out _, out _, out _),
            "dialog: a colour to pick keeps its colour in its picture's key, and no other key reads as one");
        Check(DialogRules.Total("TotalDailyPayment") && DialogRules.Total("PriceRow") && DialogRules.Total("PricePerDay") && !DialogRules.Total("DailyInterest")
              && DialogRules.LongFigure(new string('x', DialogRules.FigureMost + 1)) && !DialogRules.LongFigure("$245"),
            "dialog: a form's total stands out, and a figure as long as a sentence reads as a note");

        // The panel's answers on 1 to 9 in the game's order, the way out on Back with its own words.
        UiWords en = UiWords("en");
        var s = new UiScene();
        UiFrame frame = UiFrame.FullMenu(16f / 9f, "Dialogue");
        UiSamples.DialogDocked(s, frame, true, UiDefaultKeys.Keyboard, en, "desk");
        int first = s.FindNode(UiConversation.ChoiceCommand, 0), third = s.FindNode(UiConversation.ChoiceCommand, 2);
        Check(first >= 0 && third >= 0 && s.Nodes[first].Key == UiAction.Pick1 && s.Nodes[third].Key == (UiAction)((int)UiAction.Pick1 + 2) && Prompted(s, UiAction.Back),
            "dialog: the panel's answers are numbered 1 to 9 in the game's order, and Back is the way out");
        UiSamples.DialogDocked(s, frame, true, UiDefaultKeys.Keyboard, en, "bank_loan");
        int amount = s.FindNode(UiFormRows.FieldCommand, 1), less = s.FindNode(UiFormRows.LessCommand, 1), more = s.FindNode(UiFormRows.MoreCommand, 1);
        int term = s.FindNode(UiFormRows.SwatchCommand, UiFormRows.SwatchArg(2, 0)), longer = s.FindNode(UiFormRows.SwatchCommand, UiFormRows.SwatchArg(2, 2));
        int figure = s.FindNode(UiFormRows.FieldCommand, 4);
        int confirm = s.FindNode(UiConversation.ChoiceCommand, 0);
        Check(amount >= 0 && less >= 0 && more >= 0 && term >= 0 && longer >= 0 && figure < 0 && confirm >= 0 && s.Nodes[confirm].Key == UiAction.Pick1,
            "dialog: the bank's loan form takes its amount typed or stepped and its term as chips, its figures are read only, and Confirm is the first answer");

        // The answers' keys: F the first that can be taken, P the next, Escape the way out; the first chosen; money out red.
        var keyed = new[]
        {
            new UiDecisionChoice { Name = "Confirm" }, new UiDecisionChoice { Name = "Lower", Disabled = true }, new UiDecisionChoice { Name = "Line" },
            new UiDecisionChoice { Name = "Leave" }
        };
        int main = DialogRules.Keys(keyed, 3, out int second);
        Check(main == 0 && second == 2 && keyed[0].Cap == UiChoiceCap.Main && keyed[1].Cap == UiChoiceCap.None && keyed[2].Cap == UiChoiceCap.Second
              && keyed[3].Cap == UiChoiceCap.Leave && UiDraw.CapAction(UiChoiceCap.Main) == UiAction.Alt && UiDraw.CapAction(UiChoiceCap.Second) == UiAction.Option,
            "dialog: F takes the first answer that can be taken, P the next, a greyed one neither, and the way out carries Escape");
        UiConversationModel loan = UiSamples.Dialog(en, "bank_loan");
        Check(loan.Chosen == 0 && !string.IsNullOrEmpty(loan.ChoicesLabel) && loan.Choices[0].Lines[1].Tone == UiConsequence.Loss
              && UiDraw.ConsequenceInk(UiConsequence.Loss) == UiRole.DangerText && UiDraw.ConsequenceInk(-1) == UiRole.WarnText && UiDraw.ConsequenceInk(1) == UiRole.OkText,
            "dialog: the answer F takes shows chosen under the answers' label, money paid out reads red, a risk amber and what it brings green");
        Check(DialogRules.Pair("Owed: $1,850 in all.", out string owedLabel, out string owed) && owedLabel == "Owed" && owed == "$1,850 in all"
              && DialogRules.Pair("欠款：共$1,850。", out string zhLabel, out string zhOwed) && zhLabel == "欠款" && zhOwed == "共$1,850"
              && !DialogRules.Pair("No open case.", out _, out _),
            "dialog: a line of the Legal file splits into its label and figure at its colon, a full-width one too, and a sentence stays words");
        Check(LoanTalkRules.StepAmount(0f, 1, 100000f) == LoanTalkRules.LeastLoan && LoanTalkRules.StepAmount(1234f, 1, 100000f) == 1500f
              && LoanTalkRules.StepAmount(1234f, -1, 100000f) == 1000f && LoanTalkRules.StepAmount(25000f, 1, 27000f) == 27000f
              && LoanTalkRules.StepAmount(500f, -1, 100000f) == 0f && LoanTalkRules.StepAmount(20000f, -1, 100000f) == 19000f,
            "dialog: the loan's amount steps by whole steps, never past what the bank lends nor under its least");
        UiConversationModel between = UiSamples.Dialog(en, "between_lines");
        Check(between.Typing && between.Choices.Length == 0 && between.PromptCount == 0 && !UiSamples.DialogChecked("between_lines"),
            "dialog: between two lines, while the game shows no button, the panel shows the dots and the bar no key");
    }

    // The owner, 3 Nov 2026: "The user interaction dialog box comes in the bottom right overlapping the mobile phone." On
    // every screen shape the conversation docks left of the phone's column, and the call card and the spoken line's card
    // keep clear of it, the phone open (its tallest, with the radio) or folded; with no phone the dock takes the right again.
    private static void DialogPhoneChecks()
    {
        UiWords en = UiWords("en");
        var s = new UiScene();
        bool clear = true, back = true;
        string where = null;
        float[] aspects = { 16f / 9f, 16f / 10f, 4f / 3f, 5f / 4f, 21f / 9f, 32f / 9f };
        string[] states = { "desk_full", "bank_loan", "import", "wholesale", "furniture" };
        try
        {
            foreach (float aspect in aspects)
            {
                UiFrame frame = UiFrame.FullMenu(aspect, "Dialogue");
                UiPhone.LeftShare = UiPhone.OverWorld(frame);
                foreach (bool folded in new[] { false, true })
                {
                    UiPhone.Spot(frame, folded, out float px, out float py, out float pw, out float ph);
                    foreach (string state in states)
                    {
                        UiSamples.DialogDocked(s, frame, true, UiDefaultKeys.Keyboard, en, state);
                        if (PanelMeets(s, px, py, pw, ph))
                        {
                            clear = false;
                            where = where ?? "conversation (" + state + ") at " + aspect.ToString("0.00") + (folded ? ", phone folded" : ", phone open");
                        }
                    }
                    foreach (string state in UiSamples.SceneStates)
                    {
                        UiSamples.Scene(s, frame, true, UiDefaultKeys.Keyboard, en, state);
                        if (PanelMeets(s, px, py, pw, ph))
                        {
                            clear = false;
                            where = where ?? "scene (" + state + ") at " + aspect.ToString("0.00") + (folded ? ", phone folded" : ", phone open");
                        }
                    }
                    UiContacts.Lay(s, UiSamples.LoanCall(en), frame, true, UiDefaultKeys.Keyboard);
                    if (PanelMeets(s, px, py, pw, ph))
                    {
                        clear = false;
                        where = where ?? "call card at " + aspect.ToString("0.00");
                    }
                    foreach (string state in UiSamples.MonologueStates)
                    {
                        UiMonologue.Lay(s, UiSamples.Monologue(en, state), frame, true);
                        if (PanelMeets(s, px, py, pw, ph))
                        {
                            clear = false;
                            where = where ?? "spoken line (" + state + ") at " + aspect.ToString("0.00");
                        }
                    }
                }
                // The phone put away: the dock stands at the screen's right edge again.
                UiPhone.LeftShare = 1f;
                UiSamples.DialogDocked(s, frame, true, UiDefaultKeys.Keyboard, en, "desk");
                int panel = FirstPanel(s);
                back &= panel >= 0 && Math.Abs(s.Items[panel].X + s.Items[panel].W - (frame.Width - UiTokens.S4)) < 1.5f;
            }
        }
        finally
        {
            UiPhone.LeftShare = 1f;
        }
        Check(clear, "dialog: the conversation, the scenes, the call card and the spoken line's card never meet the phone, open or folded, on any screen shape"
                     + (where != null ? " (meets: " + where + ")" : string.Empty));
        Check(back, "dialog: with the phone put away the conversation docks at the screen's right edge");
    }

    // True where a panel of the scene overlaps the box.
    private static bool PanelMeets(UiScene s, float x, float y, float w, float h)
    {
        for (int i = 0; i < s.ItemCount; i++)
        {
            ref UiItem it = ref s.Items[i];
            if ((it.Flags & UiFlags.Panel) == 0 || (it.Flags & UiFlags.Chrome) != 0)
            {
                continue;
            }
            if (it.X < x + w && it.X + it.W > x && it.Y < y + h && it.Y + it.H > y)
            {
                return true;
            }
        }
        return false;
    }

    private static int FirstPanel(UiScene s)
    {
        for (int i = 0; i < s.ItemCount; i++)
        {
            if ((s.Items[i].Flags & UiFlags.Panel) != 0)
            {
                return i;
            }
        }
        return -1;
    }

    // The scenes as the kit draws them: the look each page takes, the hearing that may not be left, the answers' meanings
    // whole on their lines in every language, the numbers 1 to 9, the line under a headline as the card's kicker.
    private static void DialogSceneChecks()
    {
        UiWords en = UiWords("en");
        SceneWords words = UiSamples.SceneWordsOf(en);
        UiFrame frame = UiFrame.FullMenu(16f / 9f, "Scenes");
        var s = new UiScene();
        string wrong = "none";
        foreach (string state in UiSamples.SceneStates)
        {
            var thread = new List<SceneSaid>();
            SceneLook look = SceneViews.Lay(s, UiSamples.ScenePageOf(en, state, thread), thread, words, -1f, frame, true, UiDefaultKeys.Keyboard);
            bool talk = state == "court_charges" || state == "legal_file";
            if (look != (talk ? SceneLook.Talk : SceneLook.Decision))
            {
                wrong = state + " laid as " + look;
            }
        }
        Check(wrong == "none", "scenes: a moment and a round of questions are the decision card, a page longer than the card (a charge sheet, the Legal file) the conversation (" + wrong + ")");

        var none = new List<SceneSaid>();
        UiDecisionModel court = SceneViews.Decision(UiSamples.ScenePageOf(en, "court_plea", none), words);
        ScenePage filePage = UiSamples.ScenePageOf(en, "legal_file", new List<SceneSaid>());
        UiConversationModel file = SceneViews.Talk(filePage, new List<SceneSaid>(), words, frame.Width);
        UiDecisionModel fileCard = SceneViews.Decision(filePage, words);
        Check(court.Buttons.Length == 0 && DialogLabelled(court.Prompts, UiAction.Back, words.Menu) && DialogLabelled(file.Prompts, UiAction.Back, words.Back)
              && fileCard.Buttons.Length == 1 && fileCard.Buttons[0].Key == UiAction.Back && file.Icon == UiIcon.Briefcase && court.Faces.Length == 4,
            "scenes: a hearing the player may not leave has no Cancel, its bar saying the cancel key opens the game's menu; the Legal file, a file nobody speaks, closes on Back");
        var heard = new List<SceneSaid>();
        UiConversationModel round = SceneViews.Talk(UiSamples.ScenePageOf(en, "interview_round", heard), heard, words, frame.Width);
        Check(round.Status == "Question 2 of 4" && round.Name == "Nadia Haddad" && round.MessageCount == 3 && round.Messages[2].From == UiFrom.Them && DialogLabelled(round.Prompts, UiAction.Back, words.Menu),
            "scenes: a round of questions names who answers, its progress in the chip, the answer heard as their line under the thread so far");
        ScenePage pitch = UiSamples.ScenePageOf(en, "pitch_question", new List<SceneSaid>());
        Check(SceneViews.Answer(pitch, 0) == "More stock and a second till, so that we stop losing sales at busy hours." && SceneViews.Answer(pitch, 9) == "Leave the meeting"
              && SceneViews.Answer(pitch, 77) == null, "scenes: an answer says its own words in the thread, its name where it has none, and nothing for one not offered");

        // Ten answers: the first nine on 1 to 9, the tenth reached by moving to it.
        var many = new ScenePage();
        many.Reset("Ten answers", null);
        for (int i = 0; i < 10; i++)
        {
            many.Entries.Add(new SceneEntry { Id = i, Name = "Answer " + (i + 1), Enabled = true });
        }
        UiDecisionModel ten = SceneViews.Decision(many, words);
        Check(ten.Choices[0].Key == UiAction.Pick1 && ten.Choices[8].Key == (UiAction)((int)UiAction.Pick1 + 8) && ten.Choices[9].Key == UiAction.Count,
            "scenes: the answers are numbered 1 to 9, and a tenth takes no number");

        // The line under the headline: the card's kicker when short and nothing else is told, else said in its paragraph.
        var shortInfo = new ScenePage();
        shortInfo.Reset("A reception at City Hall", "Day 3, the main hall");
        shortInfo.Notes.Add(new SceneNote { Name = "The mayor", Detail = "Welcome. Do take a glass." });
        var longInfo = new ScenePage();
        longInfo.Reset("A reception at City Hall", "The mayor raises a glass to the city's new businesses, yours among them, and the room turns to you.");
        UiDecisionModel kicked = SceneViews.Decision(shortInfo, words), told = SceneViews.Decision(longInfo, words);
        Check(kicked.Kicker == "Day 3, the main hall" && kicked.Body == "Welcome. Do take a glass." && told.Kicker == null && told.Body.StartsWith("The mayor raises", StringComparison.Ordinal),
            "scenes: a short line under the headline is the card's kicker, a longer one is said in its paragraph");

        // What each answer means, in every scene and the three languages the mod is written in: whole sentences, each line fitting its room.
        float room = SceneViews.ChoiceLine(SceneViews.CardWords), talkRoom = SceneViews.TalkLine(frame.Width);
        bool fits = true, whole = true;
        string where = "none";
        foreach (string lang in new[] { "en", "pt", "zh-cn", "de" })
        {
            UiWords t = UiWords(lang);
            foreach (string state in UiSamples.SceneStates)
            {
                ScenePage p = UiSamples.ScenePageOf(t, state, new List<SceneSaid>());
                foreach (float width in new[] { room, talkRoom })
                {
                    for (int i = 0; i < p.Entries.Count; i++)
                    {
                        UiConsequence[] lines = SceneViews.Meaning(p.Entries[i].Detail, width);
                        if (lines == null)
                        {
                            continue;
                        }
                        bool ok = lines.Length > 0 && lines.Length <= SceneViews.MeaningMost;
                        for (int j = 0; j < lines.Length; j++)
                        {
                            ok &= !string.IsNullOrEmpty(lines[j].Text) && (UiTextRules.Fits(lines[j].Text, UiStyle.Small, width) || j == SceneViews.MeaningMost - 1);
                        }
                        fits &= ok;
                        bool held = lines.Length < SceneViews.MeaningMost || UiTextRules.Fits(lines[lines.Length - 1].Text, UiStyle.Small, width);
                        if (held && DialogSquash(DialogJoined(lines)) != DialogSquash(ContactsRules.Plain(p.Entries[i].Detail)))
                        {
                            whole = false;
                        }
                        if (!ok || (held && !whole))
                        {
                            where = state + " in " + lang + ", answer " + i;
                        }
                    }
                }
            }
        }
        Check(fits && whole, "scenes: what each answer means is said whole, a sentence to a line, every line fitting its room, in en, pt, zh-cn and de (" + where + ")");
    }

    // A call's form on the call card (the bank's loan by phone, a tow) and a line's mood in a thread (a candidate's wage),
    // laid in every language, shape and input as the screen checks lay a screen, with the same rules.
    private static void DialogCallChecks()
    {
        var s = new UiScene();
        int broken = 0;
        string said = "none";
        foreach (string lang in ModLanguages.All)
        {
            UiWords t = UiWords(lang);
            foreach (float aspect in UiAspects)
            {
                foreach (IUiKeys keys in new IUiKeys[] { UiDefaultKeys.Keyboard, UiDefaultKeys.XboxPad })
                {
                    if (keys != UiDefaultKeys.Keyboard && lang != "en")
                    {
                        continue;
                    }
                    foreach (string call in UiSamples.CallStates)
                    {
                        UiFrame frame = UiFrame.FullMenu(aspect, "Contacts");
                        UiContacts.Lay(s, UiSamples.CallSample(t, call), frame, true, keys);
                        string line = null;
                        int found = DialogClean(s, frame, DialogCallCommands, l => line = line ?? l);
                        if (lang == "en" && keys == UiDefaultKeys.Keyboard)
                        {
                            frame.Pointer = true;
                            UiContacts.Lay(s, UiSamples.CallSample(t, call), frame, true, keys);
                            found += PromptsDrawn(s) + UiCheckRules.Overlaps(s, l => line = line ?? l) + UiCheckRules.NoPrompts(s, l => line = line ?? l);
                        }
                        if (found > 0)
                        {
                            broken += found;
                            said = "the " + call + " call in " + lang + " at " + aspect.ToString("0.00") + (keys.Pad != UiPad.None ? " with a pad" : string.Empty) + ": " + line;
                        }
                    }
                }
            }
        }
        Check(broken == 0, "dialog: a call's form on the call card and a mood by a line lay out clean in every language, shape and input (" + said + ")");

        UiWords en = UiWords("en");
        UiFrame f = UiFrame.FullMenu(16f / 9f, "Contacts");
        UiContacts.Lay(s, UiSamples.LoanCall(en), f, true, UiDefaultKeys.Keyboard);
        int typed = s.FindNode(UiFormRows.FieldCommand, 0), term = s.FindNode(UiFormRows.SwatchCommand, UiFormRows.SwatchArg(1, 0)), figure = s.FindNode(UiFormRows.FieldCommand, 3);
        int reply = s.FindNode(UiCallCard.ChoiceCommand, 0), lower = s.FindNode(UiCallCard.ChoiceCommand, 1), hangUp = s.FindNode(UiCallCard.ButtonCommand, 0);
        Check(typed >= 0 && term >= 0 && figure < 0 && reply >= 0 && s.Nodes[reply].Key == UiAction.Pick1 && lower >= 0 && s.Nodes[lower].Key == (UiAction)((int)UiAction.Pick1 + 1)
              && hangUp >= 0 && s.Nodes[hangUp].Key == UiAction.Back && s.FindNode(UiAppWindow.NavCommand, 0) < 0,
            "dialog: a call's form stands on the call card, its amount typed, its term on chips, its figures read only, Confirm on 1, the bank's own answers after it, Hang up on Back, the window not reachable under it");
        // The bank's investment by phone: its fund a choice, its risk read only, its sum and daily auto-invest typed, Confirm
        // on 1 saying what leaves the account today and each day after, Hang up on Back; with the list open, each fund an option.
        UiContacts.Lay(s, UiSamples.InvestCall(en, false), f, true, UiDefaultKeys.Keyboard);
        int fund = s.FindNode(UiFormRows.FieldCommand, 0), risk = s.FindNode(UiFormRows.FieldCommand, 2), sum = s.FindNode(UiFormRows.FieldCommand, 4),
            daily = s.FindNode(UiFormRows.FieldCommand, 5), invest = s.FindNode(UiCallCard.ChoiceCommand, 0), leave = s.FindNode(UiCallCard.ButtonCommand, 0);
        Check(fund >= 0 && !s.Nodes[fund].Disabled && risk < 0 && sum >= 0 && daily >= 0 && invest >= 0 && s.Nodes[invest].Key == UiAction.Pick1 && leave >= 0
              && s.Nodes[leave].Key == UiAction.Back && DialogDrawn(s, "$5,000 from your account today") && DialogDrawn(s, "Then $250 a day from your account")
              && DialogDrawn(s, "Medium (between -6% and 14%)") && DialogDrawn(s, "5,000"),
            "dialog: the bank's investment stands on the call card: its fund chosen, its risk read only, its sum and daily auto-invest typed, Confirm on 1 with what leaves the account today and each day, Hang up on Back");
        UiContacts.Lay(s, UiSamples.InvestCall(en, true), f, true, UiDefaultKeys.Keyboard);
        int options = 0;
        for (int i = 0; i < 4; i++)
        {
            options += s.FindNode(UiFormRows.OptionCommand, i) >= 0 ? 1 : 0;
        }
        Check(options == 4 && DialogDrawn(s, "HG China Bonds"), "dialog: the investment's fund list opens on the call card with every fund the bank offers as an option to press");
        Check(DialogRules.Invest(0, 50000f, 5000f, 1000f) == DialogRules.InvestNote.NoFund && DialogRules.Invest(3, 600f, 600f, 1000f) == DialogRules.InvestNote.Short
              && DialogRules.Invest(3, -40f, 0f, 1000f) == DialogRules.InvestNote.Short && DialogRules.Invest(3, 12480f, 0f, 1000f) == DialogRules.InvestNote.Range
              && DialogRules.Invest(3, 12480f, 500f, 1000f) == DialogRules.InvestNote.Least && DialogRules.Invest(3, 12480f, 1000f, 1000f) == DialogRules.InvestNote.Takes,
            "dialog: the investment's confirm says no fund is offered, the cash is under the bank's least, the least and the most, a sum under the least, or what leaves the account");
        UiContacts.Lay(s, UiSamples.MoodCall(en), f, true, UiDefaultKeys.Keyboard);
        bool mood = false;
        for (int i = 0; i < s.ItemCount; i++)
        {
            mood |= s.Items[i].Kind == UiKind.Icon && s.Items[i].Icon == UiIcon.SmileyMeh;
        }
        Check(mood, "dialog: the mood the game shows by a line stands as its small glyph beside it");
    }

    // The talk past the game's own answers as the kit draws it: the bank's loan with what it costs under Confirm and the
    // bank's own answers after it, a negotiation's mood in a word by the face, Uncle Fred's Skip and Next and how far a line
    // has been said, the court with who is present and what each plea costs, the city's settlement in a tax case.
    private static void DialogTalkLooks()
    {
        UiWords en = UiWords("en");
        var s = new UiScene();
        UiFrame frame = UiFrame.FullMenu(16f / 9f, "Dialogue");

        UiConversationModel loan = UiSamples.Dialog(en, "bank_loan");
        UiSamples.DialogDocked(s, frame, true, UiDefaultKeys.Keyboard, en, "bank_loan");
        int leave = s.FindNode(UiConversation.ChoiceCommand, 3);
        Check(loan.Choices.Length == 4 && loan.Choices[0].Lines.Length == 2 && loan.Choices[0].Lines[0].Tone > 0 && loan.Choices[0].Lines[1].Tone < 0 && loan.Choices[1].Disabled
              && loan.Choices[1].Lines.Length == 1 && loan.Choices[1].Lines[0].Text.Contains("700") && !loan.Choices[2].Disabled && leave >= 0
              && s.Nodes[leave].Key == (UiAction)((int)UiAction.Pick1 + 3) && DialogDrawn(s, "$25,000 in your account today") && DialogDrawn(s, "$29,477"),
            "dialog: the bank's loan says what taking it pays and costs under Confirm, the bank's own answers on 2 and 3 with why one is greyed, Leave on 4");

        UiConversationModel haggle = UiSamples.Dialog(en, "haggle");
        UiSamples.DialogDocked(s, frame, true, UiDefaultKeys.Keyboard, en, "haggle");
        Check(haggle.Status == "Unsure" && haggle.StatusTone == UiRole.Warn && haggle.Ring == UiRole.Warn && DialogDrawn(s, "Unsure")
              && DialogRules.MoodWord(1) == "reallife_ui_dialog_mood_friendly" && DialogRules.MoodWord(-1) == "reallife_ui_dialog_mood_upset" && DialogRules.MoodWord(-2) == null,
            "dialog: the mood the game shows in a negotiation is the ring round the face and its word beside it in the ring's colour, and nothing where the game shows none");

        UiFrame top = UiFrame.FullMenu(16f / 9f, "Spoken lines");
        UiMonologue.Lay(s, UiSamples.Monologue(en, "fred_more"), top, true);
        int next = s.FindNode(UiMonologue.CloseCommand, 0), skip = s.FindNode(UiMonologue.SkipCommand, 0);
        bool keyless = next >= 0 && skip >= 0 && s.Nodes[next].Key == UiAction.Count && s.Nodes[skip].Key == UiAction.Count;
        bool told = DialogDrawn(s, "1 of 2") && DialogDrawn(s, "Next") && DialogDrawn(s, "Skip") && DialogTrack(s);
        UiMonologue.Lay(s, UiSamples.Monologue(en, "fred"), top, true);
        bool last = s.FindNode(UiMonologue.SkipCommand, 0) < 0 && s.FindNode(UiMonologue.CloseCommand, 0) >= 0 && DialogDrawn(s, "Close") && DialogTrack(s);
        UiMonologue.Lay(s, UiSamples.Monologue(en, "fred_long"), top, true);
        bool silent = !DialogTrack(s) && s.FindNode(UiMonologue.CloseCommand, 0) >= 0;
        Check(keyless && told && last && silent,
            "monologue: a line with more to come says where it stands and has Skip and Next, the last one Close, neither taking a key; the bar shows how far it has been said, none for a line with no sound");

        SceneWords words = UiSamples.SceneWordsOf(en);
        UiFrame scene = UiFrame.FullMenu(16f / 9f, "Scenes");
        UiDecisionModel plea = SceneViews.Decision(UiSamples.ScenePageOf(en, "court_plea", new List<SceneSaid>()), words);
        UiDecisionModel tax = SceneViews.Decision(UiSamples.ScenePageOf(en, "court_tax", new List<SceneSaid>()), words);
        var thread = new List<SceneSaid>();
        SceneViews.Lay(s, UiSamples.ScenePageOf(en, "court_plea", thread), thread, words, -1f, scene, true, UiDefaultKeys.Keyboard);
        Check(plea.Faces.Length == 4 && plea.FaceRoles != null && plea.FaceRoles[1] == "Presiding" && plea.FaceRoles[3] == "The defendant" && plea.FaceRings[0] == UiRole.Danger
              && plea.FaceRings[2] == UiRole.Ok && plea.EmblemLabel == "4 present" && DialogDrawn(s, "Presiding") && DialogDrawn(s, "4 present"),
            "scenes: the court shows those present one to a row with who each is and whose side they are on, and how many are present");
        Check(plea.Choices[0].Note == "24 hours" && DialogHas(plea.Choices[0].Lines, "A fine of $1,200", UiConsequence.Loss) && DialogHas(plea.Choices[1].Lines, "About 4 in 10 chance to be cleared", 0)
              && DialogHas(plea.Choices[1].Lines, "If convicted, a fine of $2,400", UiConsequence.Loss) && DialogHas(plea.Choices[2].Lines, "A fine of $720", UiConsequence.Loss) && DialogDrawn(s, "About 4 in 10 chance to be cleared"),
            "scenes: each plea says what it costs under its meaning, the time it takes by its name, a trial its chance in words and what losing it brings");
        Check(tax.FaceRoles != null && tax.FaceRoles[0] == "For the city's tax office" && tax.Choices.Length == 3 && tax.Choices[2].Name == "Settle with the city"
              && DialogHas(tax.Choices[2].Lines, "$9,600 to the city", UiConsequence.Loss) && DialogHas(tax.Choices[2].Lines, "The charge is dropped; the inspector comes less often for a year", 1)
              && DialogHas(tax.Choices[1].Lines, "If convicted, a fine of $9,600", UiConsequence.Loss),
            "scenes: a tax case's plea offers the city's settlement in place of a deal, what a lost trial costs and the charge dropped with the inspector less often");
        var costs = new[] { new UiConsequence { Text = "A fine of $1,200" }, new UiConsequence { Text = "24 hours of community service" } };
        Check(SceneViews.Joined("No trial.", costs, "24 hours") == "No trial.\nA fine of $1,200 \u00b7 24 hours of community service \u00b7 24 hours"
              && SceneViews.Joined("No trial.", null, null) == "No trial." && SceneViews.Joined(null, costs, null) == "A fine of $1,200 \u00b7 24 hours of community service",
            "scenes: with the kit off, the game's own list says an answer's costs and time on a line under its meaning");
    }

    // The game's forms as the kit draws them: no row left blank in any of them, in any language; every form's confirm
    // saying what it pays and costs or the choice it still needs; a wholesale contract's fee named and paid with each
    // delivery; an importer's agent not chosen yet asked for in the game's own words; an insurer's skill not written yet
    // said to be so; a delivery's goods each with its steps and its way out, and Add item; a tow's two places and its
    // price; a wage offer with what it pays beside what the candidate asked.
    private static void DialogFormLooks()
    {
        UiWords en = UiWords("en");
        var s = new UiScene();
        UiFrame frame = UiFrame.FullMenu(16f / 9f, "Dialogue");
        string blank = "none";
        foreach (string lang in new[] { "en", "pt", "zh-cn", "de" })
        {
            UiWords t = UiWords(lang);
            foreach (string state in UiSamples.DialogStates)
            {
                UiConversationModel m = UiSamples.Dialog(t, state);
                string found = DialogBlank(m.Rows, m.RowCount);
                blank = found != null ? state + " in " + lang + ", " + found : blank;
            }
            foreach (string call in UiSamples.CallStates)
            {
                UiCallModel c = UiSamples.CallSample(t, call).Call;
                string found = c != null ? DialogBlank(c.Rows, c.RowCount) : null;
                blank = found != null ? "the " + call + " call in " + lang + ", " + found : blank;
            }
        }
        Check(blank == "none", "dialog: no row of a game form is left blank: a choice shows its value or what it asks for, a figure its figure or that it is not set yet, every other row its words, in en, pt, zh-cn and de (" + blank + ")");

        string unpriced = "none";
        foreach (string state in UiSamples.DialogFormStates)
        {
            UiConversationModel m = UiSamples.Dialog(en, state);
            UiConsequence[] lines = m.Choices.Length > 0 ? m.Choices[0].Lines : null;
            unpriced = lines == null || lines.Length == 0 || string.IsNullOrEmpty(lines[0].Text) ? state : unpriced;
        }
        Check(unpriced == "none", "dialog: every game form's confirm says under it what it pays and costs, or the choice it still needs (" + unpriced + ")");

        UiConversationModel wholesale = UiSamples.Dialog(en, "wholesale");
        UiSamples.DialogDocked(s, frame, true, UiDefaultKeys.Keyboard, en, "wholesale");
        UiConsequence[] accept = wholesale.Choices[0].Lines;
        Check(accept.Length == 2 && DialogHas(accept, "Deliveries to Harbour Lights Bakery from day 415", 1) && accept[1].Tone == UiConsequence.Loss && accept[1].Change < 0
              && DialogDrawn(s, "$120 on each delivery, with the goods") && DialogDrawn(s, "Delivery fee") && DialogDrawn(s, "$120"),
            "dialog: a wholesale contract names its fee as the game labels it, and Accept says the first delivery day and the fee paid with each delivery, its arrow down and red");

        UiConversationModel unset = UiSamples.Dialog(en, "import_unset"), chosen = UiSamples.Dialog(en, "import");
        Check(unset.Choices[0].Lines.Length == 1 && DialogHas(unset.Choices[0].Lines, "Select purchasing agent", 0) && unset.Rows[1].Kind == UiFormKind.Pick && !unset.Rows[1].On && chosen.Rows[1].On
              && DialogHas(chosen.Choices[0].Lines, "20.5% off every import order", 1) && DialogHas(chosen.Choices[0].Lines, "Priya Nair buys for you from day 415", 1),
            "dialog: a confirm whose choice is not made yet says so in the game's own words for it, in place of a cost; once made, the partnership's agent and discount");

        UiSamples.DialogDocked(s, frame, true, UiDefaultKeys.Keyboard, en, "insurance_unset");
        bool notSet = DialogDrawn(s, "Not set yet") && DialogDrawn(s, "Select HR Manager");
        UiSamples.DialogDocked(s, frame, true, UiDefaultKeys.Keyboard, en, "insurance");
        Check(notSet && DialogDrawn(s, "74%") && DialogDrawn(s, "The insurer names its price next"),
            "dialog: an insurer's figure the game has not written yet says it is not set yet, and Accept says the insurer names its price next");

        UiConversationModel goods = UiSamples.Dialog(en, "furniture");
        int amounts = 0;
        for (int i = 0; i < goods.RowCount; i++)
        {
            amounts += goods.Rows[i].Kind == UiFormKind.Amount && goods.Rows[i].Remove && goods.Rows[i].CanLess && goods.Rows[i].CanMore ? 1 : 0;
        }
        UiSamples.DialogDocked(s, frame, true, UiDefaultKeys.Keyboard, en, "furniture");
        Check(amounts == 3 && DialogDrawn(s, "Add item") && DialogHas(goods.Choices[0].Lines, "$9,030, paid on delivery", UiConsequence.Loss) && s.FindNode(UiFormRows.RemoveCommand, 5) >= 0,
            "dialog: a delivery's goods each stand with their steps and the button that takes them away, Add item under them, and Order says the total is paid on delivery");

        UiFrame contacts = UiFrame.FullMenu(16f / 9f, "Contacts");
        UiContacts.Lay(s, UiSamples.TowCall(en), contacts, true, UiDefaultKeys.Keyboard);
        UiCallModel tow = UiSamples.TowCall(en).Call;
        string towWhy = tow.RowCount != 2 || tow.Rows[0].Kind != UiFormKind.Radio || !tow.Rows[0].On || tow.Rows[1].On ? "its options" : !DialogDrawn(s, "$500 now") ? "its price under Accept"
            : s.FindNode(UiFormRows.RowCommand, 1) < 0 ? "the second option's press" : "none";
        Check(towWhy == "none", "dialog: a tow by phone offers the game's two places as options on the call card, each with its price, and Accept says what it costs now (" + towWhy + ")");

        // A player's report of 28 Nov 2026: the People number's line (a dozen and more lines) ran under the replies and the Hang up button, because the card
        // was laid for at most eight lines and drew them all. A line too long for the screen now scrolls in the room that is left, above the replies.
        UiContactsModel longCall = UiSamples.TowCall(en);
        var speech = new System.Text.StringBuilder("Keisha Castellano, 24: a close friend");
        for (int k = 1; k < 60; k++)
        {
            speech.Append("\nThings you know about them: item ").Append(k);
        }
        longCall.Call.Line = speech.ToString();
        longCall.Call.Rows = new UiFormRow[0];
        longCall.Call.RowCount = 0;
        longCall.Call.LineOffset = 0f;
        UiContacts.Lay(s, longCall, contacts, true, UiDefaultKeys.Keyboard);
        short speechClip = longCall.Call.LineClip;
        int speechReply = s.FindNode(UiCallCard.ChoiceCommand, 0), speechHang = s.FindNode(UiCallCard.ButtonCommand, 0);
        bool speechAbove = speechClip >= 0 && speechReply >= 0 && speechHang >= 0 && s.Clips[speechClip].Y + s.Clips[speechClip].H <= s.Nodes[speechReply].Y + 0.5f && s.Nodes[speechReply].Y < s.Nodes[speechHang].Y
                     && s.Nodes[speechHang].Y + s.Nodes[speechHang].H <= contacts.BandY && s.Clips[speechClip].ContentHeight > s.Clips[speechClip].H;
        int speechUnder = 0;
        for (int q = 0; q < s.ItemCount; q++)
        {
            speechUnder += s.Items[q].Kind == UiKind.Text && s.Items[q].Clip < 0 && s.Items[q].Text != null && s.Items[q].Text.Contains("Things you know") ? 1 : 0;
        }
        Check(speechAbove && speechUnder == 0, "call: a line of many lines scrolls in a region above the replies and the way out, never under them (" + (speechClip >= 0 ? "scrolls" : "not scrolled") + ")");
        longCall.Call.LineOffset = 100000f;
        UiContacts.Lay(s, longCall, contacts, true, UiDefaultKeys.Keyboard);
        Check(speechClip >= 0 && longCall.Call.LineOffset > 0f && Math.Abs(longCall.Call.LineOffset - (s.Clips[longCall.Call.LineClip].ContentHeight - s.Clips[longCall.Call.LineClip].H)) < 1f,
            "call: a line scrolled past its end is held at its last line");
        longCall.Call.Line = "Short.";
        UiContacts.Lay(s, longCall, contacts, true, UiDefaultKeys.Keyboard);
        Check(longCall.Call.LineClip < 0 && longCall.Call.LineOffset == 0f, "call: a short line has no scroll region and no offset");

        UiConversationModel wage = UiSamples.MoodCall(en).Talk;
        Check(wage.Choices.Length > 0 && DialogHas(wage.Choices[0].Lines, "$18.50 an hour and $250 on signing, if they agree", UiConsequence.Loss) && DialogHas(wage.Choices[0].Lines, "They asked for $19.50 an hour and $400", 0),
            "dialog: a wage offer typed in a Contacts thread says under Send Offer what it pays and on signing, beside what the candidate asked");
    }

    // The first row of a game form left blank: a choice with neither its value nor what it asks for, a figure with neither
    // its figure nor that it is not set yet, a button with no words, any other row with no words; null for none.
    private static string DialogBlank(UiFormRow[] rows, int count)
    {
        for (int i = 0; rows != null && i < count && i < rows.Length; i++)
        {
            UiFormRow r = rows[i];
            bool blank = r.Kind == UiFormKind.Break ? false
                : r.Kind == UiFormKind.Choice || r.Kind == UiFormKind.Figure ? string.IsNullOrEmpty(r.Label) || (string.IsNullOrEmpty(r.Value) && string.IsNullOrEmpty(r.Hint))
                : r.Kind == UiFormKind.Action ? string.IsNullOrEmpty(r.Action)
                : r.Kind == UiFormKind.Entry ? string.IsNullOrEmpty(r.Label) || string.IsNullOrEmpty(r.Action)
                : string.IsNullOrEmpty(r.Label);
            if (blank)
            {
                return "row " + i + " (" + r.Kind + ")";
            }
        }
        return null;
    }

    // Some item drawn says exactly these words.
    private static bool DialogDrawn(UiScene s, string words)
    {
        for (int i = 0; i < s.ItemCount; i++)
        {
            if (s.Items[i].Text == words)
            {
                return true;
            }
        }
        return false;
    }

    // A meter's track drawn: how far something has gone.
    private static bool DialogTrack(UiScene s)
    {
        for (int i = 0; i < s.ItemCount; i++)
        {
            if (s.Items[i].Kind == UiKind.Box && s.Items[i].Fill == UiRole.Track)
            {
                return true;
            }
        }
        return false;
    }

    // A choice's line with these words, in this colour.
    private static bool DialogHas(UiConsequence[] lines, string text, int tone)
    {
        for (int i = 0; lines != null && i < lines.Length; i++)
        {
            if (lines[i].Text == text && lines[i].Tone == tone)
            {
                return true;
            }
        }
        return false;
    }

    // The screens' ways to the game, as their sources show them: every press the game's own button, widget or pick, each
    // said in Player.log; the switch and the fallback through the host; the scenes' lock the game's own cancel key.
    private static void DialogSourceChecks()
    {
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string dialog = System.IO.Path.Combine(scripts, "Ui", "Dialog");
        string screen = File.ReadAllText(System.IO.Path.Combine(dialog, "DialogScreen.cs")), form = File.ReadAllText(System.IO.Path.Combine(dialog, "DialogForm.cs"));
        string kit = File.ReadAllText(System.IO.Path.Combine(dialog, "DialogKits.cs")), spoken = File.ReadAllText(System.IO.Path.Combine(dialog, "MonologueScreen.cs"));
        string scenes = File.ReadAllText(System.IO.Path.Combine(dialog, "SceneKit.cs")), desk = File.ReadAllText(System.IO.Path.Combine(dialog, "SceneDesk.cs"));
        string call = File.ReadAllText(System.IO.Path.Combine(dialog, "ContactsScreen.CallForm.cs"));
        string travel = File.ReadAllText(System.IO.Path.Combine(scripts, "Core", "GameUi", "TravelList.cs"));
        Check(screen.Contains("UiWidgets.Press(b)") && screen.Contains("\"Dialog (kit): \"") && screen.Contains("DialogKits.Classic()") && spoken.Contains("_card.Find(\"Close\")")
              && spoken.Contains("UiWidgets.Press(") && scenes.Contains("List.Pick(") && scenes.Contains("List.Close()") && call.Contains("_callForm.Press("),
            "dialog: every answer is the game's own button, the spoken line's close the game's close, a scene's answer its window's pick, each said in Player.log");
        Check(kit.Contains("UiScreenSwitches.On(DialogId)") && kit.Contains("UiScreenSwitches.On(MonologueId)") && kit.Contains("SceneKit.Install(UiScreenSwitches.On(ScenesId))")
              && kit.Contains("Talk.Remove(") && kit.Contains("Spoken.Remove("),
            "dialog: each of the three has its switch, and off gives the game's own panel back at once");
        Check(travel.Contains("!Owner.Locked && PlayerAction.Cancel.Pressed()") && desk.Contains("List.Locked = value") && scenes.Contains("if (List.Locked || !List.IsOpen)"),
            "scenes: a scene the player may not leave keeps the cancel key for the game's own menu, as the window always has, and the kit never closes it");
        string host = File.ReadAllText(System.IO.Path.Combine(scripts, "Ui", "Host", "UiGameHost.cs"));
        Check(host.Contains("MiniMenu.IsOpen || global::Scenes.MainMenu.Options.IsVisible || global::BlueprintsUI.BlueprintsPanel.IsOpen") && host.Contains("_underMenu = true;")
              && host.Contains("else if (!menu && _underMenu)"),
            "dialog: the conversation and a scene go away under the game's pause menu (the game hides its HUD and its dialogue there) and are back as it closes");
        Check(screen.Contains("DialogRules.CasinoForm(form.name)") && call.Contains("DialogRules.CasinoForm(form.name)") && screen.Contains("Foreign()") && form.Contains("class DialogForm"),
            "dialog: the casino's forms and another mod's piece in the panel are answered in the game's own view");
        int owners = 0;
        foreach (string owner in new[] { @"Justice\JusticePanel.cs", @"Fame\FamePanel.cs", @"Civic\OfficePanel.cs", @"Tech\Hiring\InterviewMeeting.cs", @"Economy\Ventures\PitchMeeting.cs", @"Tech\Venture\VentureMeeting.cs" })
        {
            string text = File.ReadAllText(System.IO.Path.Combine(scripts, owner));
            owners += text.Contains("new SceneDesk(") && text.Contains(".Moment(") ? 1 : 0;
        }
        Check(owners == 6, "scenes: the six scene windows (the court, fame, office, interview, pitch and venture) tell the kit their moments (" + owners + " of 6)");

        // What the game's forms and the mod's dialogs pay and cost, under their answers; the tests of a store's and an importer's talk.
        string costs = File.ReadAllText(System.IO.Path.Combine(dialog, "DialogForm.Costs.cs"));
        string thread = File.ReadAllText(System.IO.Path.Combine(scripts, "Ui", "Contacts", "ContactsScreen.Read.cs"));
        string[] forms =
        {
            "DeliveryContractSettings", "ImportPartnershipSettings", "DeliveryContractSettingsBase", "VehicleContractSettings", "MovingServiceContractSettings",
            "InteriorInstallationFirmDesignSettings", "AutoTowServiceSettings", "RecruitmentSettings", "MarketingCampaignSettings", "PrivateDriverContractSettings",
            "HealthInsurancePartnershipSettings", "SalaryOfferSettings", "PlayerOfferSettings", "BankInvestmentSettings"
        };
        int told = 0;
        foreach (string f in forms)
        {
            told += costs.Contains("TryGetComponent(out " + f + " ") ? 1 : 0;
        }
        Check(told == forms.Length && thread.Contains("DialogForm.Offers(form, ") && form.Contains("Costs(form, entry, talk, heading);") && costs.Contains("private bool Unmade(DialogEntry entry, int heading, int most)"),
            "dialog: each of the game's forms a talk shows says what its confirm pays and costs, or the choice it still needs, and a Contacts thread's wage and offer the same (" + told + " of " + forms.Length + ")");
        string[] priced =
        {
            @"Economy\Banking\Debt\DebtPhone.cs", @"Home\DoctorVisit.cs", @"Phone\PhoneContacts.cs", @"Transport\CarPhone.cs", @"Transport\Taxi\TaxiPhone.cs", @"Travel\HotelDeskDialog.cs",
            @"Travel\TravelAgentDialog.cs", @"Jobs\CareerDialog.cs", @"Licences\Driving\DrivingSchool.cs", @"Transport\SubwayJourney.cs", @"Social\PersonDialog.cs", @"Civic\CityHallDialog.cs",
            @"Civic\OfficePhone.cs", @"Construction\BuilderDesk.cs", @"Construction\CarParkDesk.cs", @"Family\Courtship.cs", @"Family\PartnerCar.cs", @"Family\WeddingPlanner.cs",
            @"Family\FamilyPhone.Choices.cs", @"Family\PartnerExpect.cs", @"Family\Children.cs", @"Construction\PlanningCall.cs", @"Jobs\JobPhone.cs",
            @"BuildTrades\SiteWork.cs", @"Home\Household\HouseholdPhone.cs", @"Home\Roommates\RoommatePhone.cs", @"Home\Roommates\RoommateTalk.cs", @"Ledger\LedgerDesk.cs",
            @"Social\SceneDialog.cs", @"Justice\LegalCounsel.cs", @"Business\BusinessDesk.cs"
        };
        int stated = 0;
        foreach (string file in priced)
        {
            string text = File.ReadAllText(System.IO.Path.Combine(scripts, file));
            stated += text.Contains(".Pays(DialogButton.") || text.Contains(".Gets(DialogButton.") ? 1 : 0;
        }
        Check(stated == priced.Length, "dialog: each of the mod's dialogs that asks for money or offers it says the sum under its answer, from the figure its words use (" + stated + " of " + priced.Length + ")");
        string family = File.ReadAllText(System.IO.Path.Combine(scripts, "Family", "FamilyTalk.cs"));
        Check(family.Contains("public Action<DialogEntry> Costs;") && family.Contains("choice.Costs?.Invoke(entry);"),
            "dialog: a choice of the family's talk says under its answer what it costs, as the line it makes is shown");
        string tests = File.ReadAllText(System.IO.Path.Combine(scripts, "Ui", "UiDirector.DialogTests.cs"));
        Check(tests.Contains("TalkAt(CallDialogType.WholesaleStoreManagerDialog, ") && tests.Contains("TalkAt(CallDialogType.ImportManagerDialog, ") && tests.Contains("screen.HasAnswer")
              && tests.Contains("ui.ShowDialog(type, NavigationBlocker.SpecialEmployeeDialog, contact);"),
            "dialog: Options, Tests opens a wholesale store's and an importer's own talk, its first answer pressed only where it has one besides Leave");

        // The tests and the switches' words, in the three languages the mod is written in.
        string[] keys =
        {
            "reallife_ui_dialog_title", "reallife_ui_dialog_in_street", "reallife_ui_test_dialog_tax_court", "reallife_ui_screen_dialog", "reallife_opt_tip_ui_screen_dialog",
            "reallife_ui_screen_monologue", "reallife_opt_tip_ui_screen_monologue", "reallife_ui_screen_scenes", "reallife_opt_tip_ui_screen_scenes", "reallife_contract_part_ui_dialog",
            "reallife_ui_test_dialog_bank", "reallife_ui_test_dialog_desk", "reallife_ui_test_dialog_court", "reallife_ui_test_dialog_fred", "reallife_ui_test_dialog_switch",
            "reallife_ui_test_dialog_off", "reallife_ui_test_dialog_busy", "reallife_ui_test_dialog_no_bank", "reallife_ui_test_dialog_bank_real", "reallife_ui_test_dialog_kit",
            "reallife_ui_test_dialog_game", "reallife_ui_test_dialog_case_open", "reallife_ui_test_dialog_tax_real", "reallife_ui_dialog_mood_friendly", "reallife_ui_dialog_mood_upset",
            "reallife_ui_dialog_loan_term_year", "reallife_ui_dialog_loan_lower_given", "reallife_ui_dialog_loan_lower_wait", "reallife_ui_dialog_loan_lower_floor",
            "reallife_ui_dialog_loan_lower_reply", "reallife_loan_talk_line_offer", "reallife_loan_talk_line_open", "reallife_loan_talk_back", "reallife_loan_talk_line_limit",
            "reallife_loan_talk_line_cost", "reallife_loan_talk_line_opened", "reallife_loan_talk_line_failed", "reallife_econ_kind_card", "reallife_justice_role_officer",
            "reallife_justice_role_inmate", "reallife_justice_role_visitor", "reallife_justice_role_clerk", "reallife_justice_court_figure_tax", "reallife_justice_court_figure_bribery",
            "reallife_justice_court_figure_campaign", "reallife_justice_court_figure_rigging", "reallife_justice_cost_days", "reallife_justice_cost_prison",
            "reallife_justice_cost_lost_prison", "reallife_justice_cost_custody", "reallife_justice_cost_lost_custody", "reallife_justice_odds_none", "reallife_justice_odds_all",
            "reallife_justice_odds_win", "reallife_justice_odds_appeal", "reallife_justice_verdict_settled", "reallife_justice_reason_trial_fine", "reallife_justice_toast_settled",
            "reallife_justice_outcome_settled", "reallife_transaction_court_settlement", "reallife_co_tax_quiet", "reallife_co_tax_quiet_value",
            "reallife_ui_dialog_figure_unset", "reallife_ui_dialog_cost_unchosen", "reallife_ui_dialog_cost_supplied", "reallife_ui_dialog_cost_each_delivery",
            "reallife_ui_dialog_cost_agent", "reallife_ui_dialog_cost_discount", "reallife_ui_dialog_cost_items", "reallife_ui_dialog_cost_no_goods", "reallife_ui_dialog_cost_on_delivery",
            "reallife_ui_dialog_cost_now", "reallife_ui_dialog_cost_move", "reallife_ui_dialog_cost_on_the_day", "reallife_ui_dialog_cost_refit", "reallife_ui_dialog_cost_discontinued",
            "reallife_ui_dialog_cost_candidates", "reallife_ui_dialog_cost_candidates_day", "reallife_ui_dialog_cost_candidate", "reallife_ui_dialog_cost_candidate_day", "reallife_ui_dialog_cost_a_day", "reallife_ui_dialog_cost_no_campaign", "reallife_ui_dialog_cost_insurer_next",
            "reallife_ui_dialog_cost_per_employee", "reallife_ui_dialog_cost_wage", "reallife_ui_dialog_cost_asked", "reallife_ui_dialog_cost_invest", "reallife_ui_dialog_cost_pay",
            "reallife_ui_dialog_cost_in", "reallife_ui_dialog_cost_ask_in", "reallife_ui_dialog_cost_owe", "reallife_ui_dialog_cost_owe_day", "reallife_ui_dialog_cost_month",
            "reallife_ui_dialog_cost_month_first", "reallife_ui_dialog_cost_get_in", "reallife_ui_dialog_cost_deposit", "reallife_ui_dialog_cost_hospital_bill",
            "reallife_ui_dialog_cost_from_venue", "reallife_ui_dialog_cost_fund", "reallife_ui_dialog_cost_deposit_sign", "reallife_ui_dialog_cost_rest_on_day",
            "reallife_ui_test_dialog_wholesale", "reallife_ui_test_dialog_import", "reallife_ui_test_dialog_no_wholesale", "reallife_ui_test_dialog_no_import",
            "reallife_ui_test_dialog_wholesale_real", "reallife_ui_test_dialog_import_real", "reallife_ui_dialog_cost_week", "reallife_ui_dialog_cost_week_first",
            "reallife_ui_dialog_cost_visit", "reallife_ui_dialog_cost_callout", "reallife_ui_dialog_cost_shift", "reallife_ui_dialog_cost_lend",
            "reallife_ui_dialog_cost_shift_distance",
        };
        Check(AllIn(keys, out string missing), "dialog: the switches', the contract's, the tests' and the talk's words in en, pt and zh-cn (" + missing + ")");
        string spokenKit = File.ReadAllText(System.IO.Path.Combine(scripts, "Ui", "UiMonologue.cs")), choices = File.ReadAllText(System.IO.Path.Combine(dialog, "DialogChoices.cs"));
        string loanForm = File.ReadAllText(System.IO.Path.Combine(dialog, "DialogForm.Loan.cs")), hearing = File.ReadAllText(System.IO.Path.Combine(scripts, "Justice", "CourtHearing.cs"));
        string court = File.ReadAllText(System.IO.Path.Combine(scripts, "Justice", "JusticeDirector.Court.cs")), tax = File.ReadAllText(System.IO.Path.Combine(scripts, "Economy", "Company", "CompanyDirector.Tax.cs"));
        Check(spoken.Contains("_skipLeft = Waiting();") && spoken.Contains("CloseLine();") && !spoken.Contains("InstantClose") && spokenKit.Contains("skipKey, keys, SkipCommand, 0"),
            "monologue: Skip closes this line and each one waiting by the game's own close as it comes, so every line's ending runs; Next is on Interact and Skip on Cancel");
        Check(choices.Contains("talk.ShowEntry(Guard.Entry(next));") && loanForm.Contains("LoanConfirm.Wrap(entry, this);") && loanForm.Contains("_loanForm.dailyInterest = f.Interest;")
              && loanForm.Contains("return _own();"),
            "dialog: an answer of the dialog's own leads on through the game's ShowEntry, guarded as every page is, and the term and a point agreed go into the game's form as its own confirm makes the loan");
        Check(hearing.Contains("_fineFactor = JusticeLaw.TrialFineFactor;") && hearing.Contains("bool settle = Taxed && trial.Due > 0;") && court.Contains("TaxSettled")
              && tax.Contains("TaxRules.Audited(t, _state.Seed, _state.Age, day)"),
            "court: a conviction after a trial doubles the fine, the city settles a tax case only, and a settlement quietens the tax office's audits of the player's own businesses");
    }

    // Every rule the screen checks lay a screen by, summed; the first finding said.
    private static int DialogClean(UiScene s, UiFrame frame, int[] commands, Action<string> say)
    {
        int found = UiCheckRules.Overlaps(s, say) + UiCheckRules.Spills(s, say) + UiCheckRules.OffGrid(s, say) + UiCheckRules.Unfit(s, say) + UiCheckRules.SmallTargets(s, say)
                    + UiCheckRules.TooSmall(s, say) + UiCheckRules.Crowded(s, say) + UiCheckRules.NoPrompts(s, say) + UiCheckRules.Contradictions(s, say) + UiCheckRules.DeadSpace(s, say)
                    + UiCheckRules.Unfilled(s, frame, say) + UiCheckRules.KeyClash(s, say) + UiCheckRules.LowContrast(s, say) + UiCheckRules.RawKeys(s, say)
                    + UiCheckRules.Repeats(s, frame, say) + UiCheckRules.Stacked(s, say) + UiCheckRules.EmptyPanels(s, say) + UiCheckRules.Floating(s, say)
                    + UiCheckRules.Strays(s, say) + UiCheckRules.TypeLevels(s, say) + UiCheckRules.UnknownCommands(s, commands, say);
        int unreached = UiFocusRules.Unreached(s, out string missed);
        if (unreached > 0)
        {
            say("unreached " + missed);
        }
        return found + unreached;
    }

    private static bool DialogLabelled(UiPrompt[] prompts, UiAction action, string label)
    {
        for (int i = 0; prompts != null && i < prompts.Length; i++)
        {
            if (prompts[i].Action == action && prompts[i].Label == label)
            {
                return true;
            }
        }
        return false;
    }

    private static string DialogJoined(UiConsequence[] lines)
    {
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < lines.Length; i++)
        {
            text.Append(lines[i].Text);
        }
        return text.ToString();
    }

    // The words without their spaces and breaks: the same words cut into lines compare equal.
    private static string DialogSquash(string words)
    {
        var text = new System.Text.StringBuilder();
        for (int i = 0; words != null && i < words.Length; i++)
        {
            if (!char.IsWhiteSpace(words[i]))
            {
                text.Append(words[i]);
            }
        }
        return text.ToString();
    }
}

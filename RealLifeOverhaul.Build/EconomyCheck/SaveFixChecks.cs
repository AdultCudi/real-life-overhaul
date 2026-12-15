using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul;
using RealLifeOverhaul.Ui;

// The six faults around saving that a player's "the game was never saved" led to (Scripts/Core/SaveMarks.cs, GameContract.Autosave.cs,
// Ui/Pause). Each has its check, which fails without the fix:
//   1. The game's autosave writes only when something changed (SaveGameManager.HasChangesSinceLastSave: its mark, or the player a metre
//      from where the last save was made), and the mod marked a change in nine places only, so a player who stood still and worked in the
//      mod's windows was not saved over until midnight. Now the one helper (SaveMarks.Player) is called where the player's own press,
//      switch, slider, entry or answer is carried out, in both interfaces, and nowhere that happens by itself.
//   2. GameManager.preventAutoSave is cleared only as an activity or a placement ends, so a Permadeath death that left for the main menu in
//      the middle of one held the autosave back in the next city. The death cancels them as the game's own does, and a loaded city clears
//      a hold nothing runs to own.
//   3. The pause menu's line always said "autosave every N minutes"; while the autosave is held back it says so.
//   4. The pause menu's recent saves card handed the save to TransitionToSave and skipped the two questions of the game's load screen; it
//      hands it to that screen's own Load.
//   5. "Save over" lent the older save's name to the game's field and left it there when the answer was no.
//   6. The Permadeath question did not say that the saves made while it is on, the autosaves too, end with the character.
internal static partial class Program
{
    private static void SaveFixChecks()
    {
        int before = _run, failedBefore = _failed;
        SaveMarkChecks();
        SaveHoldChecks();
        SavePauseLineChecks();
        SaveLoadScreenChecks();
        SaveOverChecks();
        SaveTextChecks();
        Console.WriteLine("  save fixes: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed");
    }

    private static string SaveSource(string relative) => ModSource(relative).Replace("\r\n", "\n");

    // 1. The places the player's own doing reaches the game's autosave, and none that run by themselves.
    private static void SaveMarkChecks()
    {
        string marks = SaveSource(@"Core\SaveMarks.cs"), contract = SaveSource(@"Core\GameContract.Autosave.cs"), hook = SaveSource(@"Core\SaveHook.cs");
        Check(hook.Length > 0 && marks.Contains("public static void Player()") && marks.Contains("SaveGameManager.MarkChange();") && marks.Contains("private static bool _noMark, _noHold;"),
            "save marks: the helper stands beside SaveHook, marks the game's own change flag, and costs one static bool");
        Check(contract.Contains("\"SaveGameManager\", \"MarkChange\", \"Boolean\"") && contract.Contains("\"GameManager\", \"preventAutoSave\", \"Boolean\"")
              && contract.Contains("\"GameManager\", \"SetPreventAutoSave\", \"Void\", \"Boolean\"") && SaveSource(@"Core\Guard.cs").Contains("SaveMarks.Known();"),
            "save marks: the game's mark, its autosave hold and the call that clears it are lines of the game contract, read once at start");
        Check(MethodText(marks, "public static void Player()").Contains("catch (Exception e) when (Guard.Missing(e))"),
            "save marks: a game without the mark is said once and the helper does without it");

        // The old interface: every button, tab and row wired by UiClone.Rewire; the box's switches and slider; the lists' picks; the door panel; the text box; a dialog's answers.
        string clone = SaveSource(@"Core\GameUi\UiClone.cs");
        Check(InOrder(MethodText(clone, "public static Button Rewire("), "button.onClick.AddListener(() =>", "if (marks)", "SaveMarks.Player();", "Safe(click);"),
            "save marks: a press of any button the apps wire (UiClone.Rewire) marks a change, then runs the click");
        string apps = SaveSource(@"Core\GameUi\PhoneApps.cs"), folders = SaveSource(@"Core\GameUi\PhoneFolders.cs");
        string pager = SaveSource(@"Core\GameUi\PhoneGridPager.More.cs");
        Check(Occurs(apps, "UiClone.Rewire(button, click, false)") == 1 && Occurs(folders, "UiClone.Rewire(copy.transform, click, false)") == 1
              && Occurs(pager, "UiClone.Rewire(copy.transform, NextPage, false)") == 1,
            "save marks: the phone's app tiles, folders and its page turner only open or turn something, and mark nothing");
        Check(InOrder(SaveSource(@"Core\GameUi\InfoBox.Toggle.cs"), "toggle.onValueChanged.AddListener(", "SaveMarks.Player();", "changed(value)")
              && InOrder(SaveSource(@"Core\GameUi\InfoBox.cs"), "toggle.onValueChanged.AddListener(", "SaveMarks.Player();", "changed(value)")
              && InOrder(SaveSource(@"Core\GameUi\InfoBox.Slider.cs"), "slider.onValueChanged.AddListener(", "SaveMarks.Player();", "changed(to);"),
            "save marks: the box's two switches and its slider mark a change when the player moves them");
        Check(InOrder(SaveSource(@"Core\GameUi\FilterDrop.cs"), "dropdown.onOptionSelected.AddListener(", "SaveMarks.Player();", "_picked(option);")
              && InOrder(SaveSource(@"Core\GameUi\MapPicker.cs"), "private void Picked(int index)", "SaveMarks.Player();", "_pickWith = pick;")
              && InOrder(SaveSource(@"Core\GameUi\TravelList.cs"), "private void Picked(Row row)", "SaveMarks.Player();", "pick(id)")
              && InOrder(SaveSource(@"Core\GameUi\TextBox.cs"), "Action<string> typed = Guard.Way<string>(", "SaveMarks.Player();", "done?.Invoke(text);")
              && InOrder(SaveSource(@"Core\GameUi\DoorPanel.cs"), "public Action Press(Action action)", "SaveMarks.Player();", "action();"),
            "save marks: a choice from a list, a pick on the map or in a list, an entry in the text box and a door panel's button mark a change");
        Check(InOrder(MethodText(SaveSource(@"Core\GuardCalls.cs"), "public DialogEntry Give()"), "if (_guard.Off)", "SaveMarks.Player();", "Entry(_next())"),
            "save marks: an answer the player gives in one of the mod's dialogs marks a change");

        // The RLO interface: Ui/UiHost hands a press, a step, a held slider's release, a key and an entry to the screen.
        string host = SaveSource(@"Ui\UiHost.cs");
        Check(InOrder(host, "bool done = _screen.Press(n.Command, n.Arg);", "if (done)", "SaveMarks.Player();", "_sound?.Play(done ? UiCue.Confirm : UiCue.Error);")
              && InOrder(host, "bool done = _screen.Act(key);", "if (done)", "SaveMarks.Player();")
              && InOrder(host, "stepping.Step(_scene.Nodes[node].Command", "SaveMarks.Player();")
              && InOrder(host, "steering.Steer(dx, dy, _state.Shift)", "SaveMarks.Player();")
              && InOrder(host, "dragging.DragEnd(cancelled);", "if (!cancelled)", "SaveMarks.Player();")
              && InOrder(host, "typing.Typed(text);", "if (typing is IUiTypingSubmit)", "SaveMarks.Player();")
              && InOrder(host, "submit.Submitted(text);", "SaveMarks.Player();"),
            "save marks: the RLO interface marks a change on a press that was carried out, a key, a step, a slider let go, and words entered in a box (not a cancelled drag)");
        Check(InOrder(host, "if (_screen is IUiTyping typing && n.Command == typing.TypingCommand)", "_pressNote = \"opened typing\";", "return;", "if (n.Command == UiDraw.CloseCommand)")
              && !MethodText(host, "private void Wheeled(").Contains("SaveMarks") && !MethodText(host, "private void Layout()").Contains("SaveMarks"),
            "save marks: opening a field, closing, scrolling and laying out mark nothing");

        // Nothing that happens by itself (an hour's or a day's bookings, a timer, a director's update) ever marks: the helper is named only in these files.
        string[] allowed =
        {
            "Core/SaveMarks.cs", "Core/GameUi/UiClone.cs", "Core/GameUi/InfoBox.Toggle.cs", "Core/GameUi/InfoBox.cs", "Core/GameUi/InfoBox.Slider.cs", "Core/GameUi/FilterDrop.cs",
            "Core/GameUi/MapPicker.cs", "Core/GameUi/TravelList.cs", "Core/GameUi/TextBox.cs", "Core/GameUi/DoorPanel.cs", "Core/GuardCalls.cs", "Ui/UiHost.cs"
        };
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        var strays = new List<string>();
        int files = 0;
        foreach (string file in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories))
        {
            string relative = System.IO.Path.GetRelativePath(scripts, file).Replace('\\', '/');
            if (File.ReadAllText(file).Contains("SaveMarks.Player("))
            {
                files++;
                if (Array.IndexOf(allowed, relative) < 0)
                {
                    strays.Add(relative);
                }
            }
        }
        Check(strays.Count == 0 && files == allowed.Length - 1,
            "save marks: only the shared places of the two interfaces mark a change (" + files + " files)" + (strays.Count > 0 ? "; also " + string.Join(", ", strays) : string.Empty));
    }

    // 2. A death leaves nothing running, and a loaded city clears a hold nothing runs to own.
    private static void SaveHoldChecks()
    {
        string game = SaveSource(@"Permadeath\PermadeathGame.cs"), ending = SaveSource(@"Permadeath\PermadeathDirector.Ending.cs");
        string marks = SaveSource(@"Core\SaveMarks.cs"), life = SaveSource(@"Life\LifeEvents.cs");
        string end = MethodText(game, "public static void EndActivities()");
        Check(end.Contains("PlacementSystem.IsInPlacementMode") && end.Contains("PlacementHelper.CancelPlacementMode();") && end.Contains("PlayerActivityUI.IsPanelOpen")
              && end.Contains("uis.playerActivityUI.CancelActivity();"),
            "autosave hold: a death ends a placement and cancels the open activity, as the game's own death does (FuneralHelper.DeathScene)");
        string dying = MethodText(ending, "private IEnumerator Dying(");
        Check(InOrder(dying, "PermadeathState.Dead = true;", "PermadeathState.Write(Data(save));", "PermadeathGame.EndActivities();", "PermadeathGame.Hold(true, false);", "SaveIt()")
              && Occurs(ending, "EndActivities()") == 1,
            "autosave hold: it is done in a real death only, after the death is written into the save and before the screen goes black and the game saves");
        string loaded = MethodText(marks, "public static void CityLoaded()");
        Check(InOrder(loaded, "if (Held && !Running())", "Release();") && marks.Contains("GameManager.SetPreventAutoSave(false);")
              && MethodText(marks, "private static bool Running()").Contains("PlayerActivityUI.IsPanelOpen || BigAmbitions.PlacementSystem.PlacementSystem.IsInPlacementMode"),
            "autosave hold: a loaded city clears the game's hold through its own call, only when no activity panel is open and no placement is running");
        string gate = life.Contains("if (!ModState.Loaded)") ? life.Substring(life.IndexOf("if (!ModState.Loaded)", StringComparison.Ordinal)) : string.Empty;
        Check(Occurs(life, "SaveMarks.CityLoaded();") == 1 && InOrder(gate, "SaveMarks.CityLoaded();", "ModState.Load();"),
            "autosave hold: the clear runs once a city, in the load every city goes through, before the mod's state is read");
    }

    // 3. The pause menu's line says the autosave is held back.
    private static void SavePauseLineChecks()
    {
        UiWords en = (key, english) => english;
        const string Every = "Last saved 14 minutes ago, autosave every 10 minutes";
        Check(UiPauseMenu.SavedLine(en, 14, 10, false) == Every && UiPauseMenu.SavedLine(en, 14, 10) == Every,
            "pause line: with nothing holding it back the line gives the autosave interval as before");
        Check(UiPauseMenu.SavedLine(en, 14, 10, true) == "Last saved 14 minutes ago, autosave held back"
              && UiPauseMenu.SavedLine(en, -1, 1, true) == "Not saved since the city loaded, autosave held back"
              && UiPauseMenu.SavedLine(en, 0, 10, true) == "Saved just now, autosave held back",
            "pause line: while the autosave is held back the line says so in place of the interval");
        Check(UiPauseMenu.SavedLine(en, 14, 0, true) == "Last saved 14 minutes ago", "pause line: with the autosave switched off it says nothing about being held back");
        string screen = SaveSource(@"Ui\Pause\PauseScreen.cs");
        Check(screen.Contains("bool held = SaveMarks.Held;") && screen.Contains("held != _held") && screen.Contains("UiPauseMenu.SavedLine(Words, saved, every, held)"),
            "pause line: the menu reads the game's hold and makes the line again when it changes, at the menu's own look four times a second");
        string text = SaveSource(@"Ui\UiScreens.Pause.cs");
        Check(text.Contains("\"reallife_ui_pause_autosave_held\""), "pause line: its text is among the pause menu's keys");
    }

    // 4. The recent saves card hands the save to the main menu's load screen.
    private static void SaveLoadScreenChecks()
    {
        string saves = SaveSource(@"Ui\Pause\PauseSaves.cs"), contract = SaveSource(@"Core\GameContract.Pause.cs");
        string over = MethodText(saves, "private static IEnumerator HandOver(");
        Check(contract.Contains("\"MainMenuController\", \"loadGame\", \"LoadGame\"") && contract.Contains("\"Scenes.MainMenu.LoadGame\", \"Load\", \"Void\", \"SaveGameManager.SaveGameStruct\"")
              && !contract.Contains("\"TransitionToSave\"") && !contract.Contains("LoadTransitionToSave"),
            "pause load: the main menu's load screen and its Load are lines of the game contract in GameContract.Pause.cs, in place of the two members that skipped it");
        Check(InOrder(over, "while (!MenuStands(menu))", "LoadGame screen = LoadScreen(menu);", "if (screen == null)", "yield break;", "Hand(screen, s);")
              && MethodText(saves, "private static void Hand(").Contains("screen.Load(s);") && MethodText(saves, "private static LoadGame LoadScreen(").Contains("GameContract.PauseLoadScreen.Field"),
            "pause load: once the main menu stands the save goes to its load screen's own Load, which asks the \"(Modded)\" and the mods questions; if that is out of reach nothing is loaded");
        Check(!saves.Contains("TransitionToSave.saveToLoadData") && !saves.Contains("LoadScene.LoadTransitionToSave") && saves.Contains("GameContract.PauseLoadFrom.Missing"),
            "pause load: the mod never hands the game a save behind its load screen's questions, and the card is off when that screen's Load is missing");
    }

    // 5. "Save over" lends the name and gives it back.
    private static void SaveOverChecks()
    {
        string screen = SaveSource(@"Ui\Pause\PauseScreen.cs");
        string over = MethodText(screen, "private bool Over(SaveGameManager.SaveGameStruct s)");
        Check(InOrder(over, "_old = _name.text ?? string.Empty;", "_savesThen = PauseKits.Saves;", "UiWidgets.Type(_name, s.name, false);", "UiWidgets.Press(_buttons[0]);", "if (GameConfirm.KnownClosed)", "NameBack();"),
            "pause save over: what the field held is kept before the older save's name is typed, and put back at once when no question was asked");
        string back = MethodText(screen, "private void NameBack()");
        Check(back.Contains("_name.text = old;") && back.Contains("PauseKits.Saves != _savesThen") && back.Contains("string.Equals(save.SaveGameName, typed, StringComparison.Ordinal)")
              && back.Contains("MiniMenu.OnToggled -= _toggled;") && SaveSource(@"Ui\Pause\PauseKits.cs").Contains("Saves++;"),
            "pause save over: the old text goes back unless the game took the lent name as the save's own (a yes), and the menu event is let go");
        string read = MethodText(screen, "private string Read()");
        Check(InOrder(read, "if (_old != null && GameConfirm.KnownClosed)", "NameBack();"),
            "pause save over: when the question ends without a yes the old text is put back at the menu's next look");
        Check(MethodText(screen, "private void Toggled(bool shown)").Contains("if (!shown && !GameConfirm.IsOpen)") && screen.Contains("_toggled = Guard.Wrap<bool>(Toggled);")
              && screen.Contains("MiniMenu.OnToggled += _toggled;"),
            "pause save over: when the pause menu closes the old text goes back too, through the game's own toggle event, wrapped once");
    }

    // 6. The Permadeath question and its guide page say that the saves end with the character, in every language.
    private static readonly string[] SaveEndsAsk =
    {
        "Saves made while Permadeath is on, the autosaves too, end with the character.",
        "Os jogos salvos feitos com a Morte permanente ligada, os automáticos também, acabam junto com o personagem.",
        "开启永久死亡期间所做的存档（包括自动存档）会随角色一同终结。",
        "Spielstände, die gespeichert werden, solange Permanenter Tod an ist, auch die automatischen, enden mit dem Charakter.",
        "Les sauvegardes faites quand la Mort permanente est activée, les automatiques aussi, prennent fin avec le personnage.",
        "Las partidas guardadas mientras la Muerte permanente está activada, también las automáticas, terminan con el personaje.",
        "Сохранения, сделанные при включённой «Перманентной смерти», в том числе автосохранения, заканчиваются вместе с персонажем.",
        "Savegames die worden gemaakt terwijl Permanente dood aan staat, ook de automatische, eindigen met het personage.",
        "Kalıcı Ölüm açıkken yapılan kayıtlar, otomatik kayıtlar dahil, karakterle birlikte sona erer.",
        "Zapisy zrobione przy włączonej Permanentnej śmierci, także autozapisy, kończą się wraz z postacią.",
        "영구 사망이 켜진 동안 만든 저장 파일은 자동 저장도 포함해 캐릭터와 함께 끝납니다."
    };

    private static readonly string[] SaveEndsGuide =
    {
        "Every save made while Permadeath is on, the game's autosaves too, ends with the character.",
        "Todo save feito com a Morte permanente ligada, os salvamentos automáticos do jogo também, acaba junto com o personagem.",
        "开启永久死亡期间所做的每一个存档，包括游戏的自动存档，都会随角色一同终结。",
        "Jeder Spielstand, der gespeichert wird, solange Permanenter Tod an ist, auch die automatischen des Spiels, endet mit dem Charakter.",
        "Toute sauvegarde faite quand la Mort permanente est activée, y compris les sauvegardes automatiques du jeu, prend fin avec le personnage.",
        "Toda partida guardada mientras la Muerte permanente está activada, incluidos los autoguardados del juego, termina con el personaje.",
        "Любое сохранение, сделанное при включённой «Перманентной смерти», включая автосохранения игры, заканчивается вместе с персонажем.",
        "Elke savegame die wordt gemaakt terwijl Permanente dood aan staat, ook de automatische van het spel, eindigt met het personage.",
        "Kalıcı Ölüm açıkken yapılan her kayıt, oyunun otomatik kayıtları da dahil, karakterle birlikte sona erer.",
        "Każdy zapis zrobiony przy włączonej Permanentnej śmierci, także autozapisy gry, kończy się wraz z postacią.",
        "영구 사망이 켜진 동안 만든 모든 저장 파일은 게임의 자동 저장도 포함해 캐릭터와 함께 끝납니다."
    };

    private static void SaveTextChecks()
    {
        string folder = LocalesFolder();
        var bad = new List<string>();
        for (int i = 0; i < ModLanguages.All.Length; i++)
        {
            string code = ModLanguages.All[i];
            Dictionary<string, string> words = LoadWords(System.IO.Path.Combine(folder, code + ".json"));
            string held = words != null && words.TryGetValue("reallife_ui_pause_autosave_held", out string h) ? h : null;
            if (held == null || held.Length < 3 || held.Length > 60 || held.Contains("!") || held.Contains("\u2014") || held.Contains("\u2013")
                || !words.ContainsKey("reallife_contract_part_autosave_marks"))
            {
                bad.Add(code + " held line");
            }
            string body = null, guide = null;
            if (words == null || !words.TryGetValue("reallife_pd_ask_body", out body) || !words.TryGetValue("reallife_guide_permadeath", out guide)
                || !body.Contains(SaveEndsAsk[i]) || !guide.Contains(SaveEndsGuide[i]) || body.Contains("!") || guide.Contains(SaveEndsGuide[i] + SaveEndsGuide[i]))
            {
                bad.Add(code + " question or guide");
            }
        }
        Check(ModLanguages.All.Length == SaveEndsAsk.Length && bad.Count == 0,
            "permadeath question: in all eleven files the question and the Guide's page say that the saves made while it is on, the autosaves too, end with the character,"
            + " and the pause line's \"held back\" is there" + (bad.Count > 0 ? " (" + string.Join(", ", bad) + ")" : string.Empty));
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(folder, "en.json"));
        Check(en["reallife_pd_ask_body"].Length <= 460 && !en["reallife_pd_ask_body"].Contains("\u2014") && !en["reallife_pd_ask_body"].Contains("\u2013"),
            "permadeath question: the question stays short enough for the game's box (" + en["reallife_pd_ask_body"].Length + " of 460 characters)");
    }
}

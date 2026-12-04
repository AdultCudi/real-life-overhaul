# The host: how a game screen goes onto the kit

Every screen of the game's that the RLO interface draws over goes through one host, `UiGameHost`, so the binding, the
hiding and the way back are written once and tested once. The game's object stays alive and active underneath; the kit
reads the game's state after the game's (and other mods') code ran and presses the game's own widgets. The game's rules,
saves and events stay the game's. Contacts is the worked example (`Scripts/Ui/Contacts/ContactsKit.cs`).

## The five steps

1. **Describe the screen** in a small class implementing `IUiGameScreen` (see `ContactsKit.ContactsGameScreen`):
   - `Id`: the screen's id in `UiScreens`, which its own switch is keyed by.
   - `Name`: what Player.log calls it ("the Contacts app").
   - `Title`, `Icon`: the window's strip.
   - `Kind`: `App` (an app of the full menu: fades with the menu, holds its keys under a box, the frame owns the menu's
     chrome), `Box` (a box over everything: its keys are its own), `Overlay` (over the world: takes no key) or `Panel` (a
     panel of the HUD over the world, the dialogue: its keys its own, held under a box or the phone, put away while the
     game's pause menu stands as the game hides its HUD; it takes no click outside its own targets, so the rest of the
     HUD stays the player's).
   - `Find()`: the game's object, switched off or on, or null while the game has not built it. Never search the scene for
     it: read it from `UIs`, a field of the game's (through `GameContract`), or a child by its path.
   - `Check(found)`: why it is not built as this version expects, or null.
   - `Conceal(found, conceal)`: the game's own layout leaves to hide (`conceal.Add(leaf)`), and any graphic standing on a
     shared parent (`conceal.Add(graphic)`). Never a shared parent (`UiHostRules.SharedParents`, or one you pass to
     `conceal.Shared`): other mods fill them. Never switch anything off.
   - `Make(found)`: the kit screen (`IUiScreen`) that mirrors it.
2. **Mirror, never compute.** In the screen, read the game's widgets through `UiWidgets` (`Shows`, `There`, `Label`,
   `Text`, `Tint`, `On`, `Options`, `Field`) and press them through it (`Press`, `Set`, `Pick`, `Type`, `Slide`, `Hand`
   for a button already checked, `SetUnder` for a toggle whose own view the game switches off on the page shown while the
   kit still shows its switch, or `Calling(root, "MethodName")` for a button the game wired in the Inspector), never
   `onClick.Invoke()` itself: what the game's listeners do (View on map opens the city map) is then the game's own work
   in the session record, not the mod's (RLO-PERF-025). Going Public hides tabs, disables buttons
   and tints cells: what the vanilla object says is the truth. Look at a signature of the game's state a few times a
   second (`Every = 0.25f`), never every frame, and lay out only when it changed. A mod's addition inside the screen is
   offered as an entry that calls `host.Classic()`: the game's own view until the screen closes. A press that answers
   false gets the host's error cue and one line of Player.log (below, "Every press reaches the game, or is said"), and
   nothing the player can read, so a screen whose press can come to nothing says why on its own page (BizMan's
   `Answered`, a line at the page's foot): each action a page offers has its own case, and no range of numbers is ever
   asked before the cases.
3. **Make one host** for the screen, once: `new UiGameHost(new MyGameScreen())`, kept in a static field. Call its
   `Install()` from `UiDirector.Slow` while `UiScreenSwitches.On(id)`, `Remove(why)` when the switch is off, and
   `Rearm()` with the others when the city goes. The director runs each kit as a piece of its own (`UiPieces`): give
   the kit a number in `UiDirector.Kit`, a line in each of `InstallOne`, `RemoveOne` and `RearmOne`, a place in
   `RemoveOrder` and a piece in `MakePieces` (its name for Player.log and the key of its name for a notice), so a fault
   of your screen takes that screen back to the game's own and never the whole interface; EconomyCheck's `--ui-guard`
   fails while any of them is missing. A call or anything the game must run in its own view:
   `host.StepAside(() => over)`; the kit comes back the moment `over` says so.
4. **Register and switch**: the screen's entry in `UiScreens.<Area>.cs` with its template, runner and keys, and
   `.Switch(UiScreenSwitches.Apps)` (or `Boxes`, or a section of your own in `UiScreenSwitches.Sections`). Its switch's
   name is `reallife_ui_screen_<id>` and its tip `reallife_opt_tip_ui_screen_<id>`, in en, pt and zh-cn. That is all:
   the options page, the settings and the tree pick it up from the entry.
5. **Declare the game's members** you read or press in `Scripts/Core/GameContract.<Area>.cs`, a part file of
   `GameContract` holding your screen's `GamePart` and its lines, self-contained (lean on nothing in another part file).

## What the host does for you

- Binds over switched off objects (the canvases walked with `GetComponentsInParent<Canvas>(true)`), looks again a few
  times a city while the screen is not built (`UiBindRules.Wait`), and stays the game's own until the next city after
  `UiBindRules.Stops`, with one Player.log line.
- Puts a watcher (`UiGameWatch`) on the game's object, so the kit shows the moment the game opens it and goes the moment
  it closes, the leaves given back exactly as found (`UiConceal`: alpha, interactable and blocksRaycasts as they were).
- Stands its canvas just above the screen it covers (`UiHostRules.Above`), a box one more so it covers the frame, all
  below the game's own boxes and notices and other mods' canvases; and holds the clicks no kit target takes.
- For an app: follows the full menu's fade, sleeps as the menu closes, steps aside for a box of the game's own, holds its
  keys under a box or All apps the kit draws, and tells the frame (`UiShell`) to take the menu's chrome.
- A fault in your screen gives the game's screen back for the session, with one warning in Player.log.
- Lets go of what it raised when the interface's part stops (the guard switched it off after faults): every canvas of the
  kit that takes the pointer is registered where it is made (`UiRoots.Take`), a host you make on your own object is
  given its owner's way out (`host.Failed`), and a host whose guard is off shows nothing and switches its object off
  (`UiHost.Stop`), so a card never lies unseen over the game taking every click. `UiDirector.On` is the one answer to
  "may a kit screen be drawn": it is false while the part is stopped, whatever the player's switch says. EconomyCheck's
  `--ui-guard` fails on a canvas or a host that is not accounted for.
- Counts what your screen costs by its `Name` (`UiCost`): with Developer diagnostics on, one `UI check (...)` line as
  it closes (its frames, its open, its layouts and its presses against 0.5 ms a frame and 8 ms an open or a press) and
  its share in the minute's session line. A screen on its way out (its menu closing) is not laid out.

## The mod's own apps

An app of the mod's goes onto the kit through `PhoneAppDef.Kit` (its `IUiScreen` factory), `KitScreen` (its id in
`UiScreens`) and `KitIcon`; after `PhoneApp.Install`, hand the app and its definition to `UiShell.Face(app, def)`. The
frame then draws that screen over the app's panel whenever the interface and the screen's switch are on, the panel
built and kept unseen under it; otherwise the panel shows as it always has.

## A panel nothing may be added to

Some of the game's panels are copied whole by another mod (Going Public copies the item panel for a passenger's view),
so not a leaf of them may be given a group of the kit's. Such a panel goes onto the kit on a canvas of its own beside it
(`UiOverCanvas.Make`), and `UiHeldGroup` holds the one fade group the game already gives the panel at nothing while the
kit draws it, remembering what the game writes there and giving it back the moment the kit stops. The item panel
(`Scripts/Ui/Buy/ItemPanelKit.cs`) is the example.

## A hidden text field that is typed in

A field in a box the kit hides takes no focus, since the box's groups are not interactable. `UiHeldField` makes that one field
interactable, still unseen, for the typing and gives its group back after (Rename on an item's card).

## Every press reaches the game, or is said

A press that answers false gets the error sound and nothing else. Five rules keep that from hiding a fault:

- **Rows are where the game makes them.** The game copies a row template beside the template (`template.parent`,
  `BuyKits.Copies`). An object the game switches on and off for a whole list may be a scroll view two levels above its
  rows (the purchase panel's `itemsContainer`): never look for rows among its children.
- **Draw and press by one test.** What draws a control ready must be the test its press applies. `UiWidgets.Press`
  wants the button's object switched on; a button on an outline the game switches on only under the mouse
  (`UI.HoverEffect`: an order's add button) is read with `UiWidgets.ShowsUnder` and pressed with `PressUnder`.
- **Every button of the game's has its place.** A row of the game's with several buttons (a cargo slot: the slot, its
  action, its sell, its discard) gets each of them on the kit, or the way to the game's own view (`Classic`).
- **A refusal is written and, where it is the player's doing, said.** The piece that sends a press calls
  `UiRefusals.Begin()` before it and `UiRefusalLog.Say(...)` when it is refused: one line of Player.log with the screen,
  the control and the reason, with or without Developer diagnostics. `UiWidgets` gives the reason for a game button; a
  screen that refuses for a rule of its own says `UiRefusals.Because(...)` and shows the player a notice in words.
- **One refusal, one line.** A screen that writes its own line for a refused press, with what only it knows (BizMan's
  `Answered`: the page, the place, what the page's foot says, a run of the same press counted, with the widget's
  reason from `UiRefusals.Why`; a stack's tile, `CargoTake`: what the holder held), calls `UiRefusals.Told()`; the host
  then writes none.

EconomyCheck (`UiPressChecks.cs`, `--ui-press`) reads every screen's sources: each command its samples lay out as a
target is named by its `Press`, and no range of numbers is asked before the case of a number inside it. The game's files
are read by `RealLifeOverhaul.Build/Census/game_ui_census.py` after a game update.

## Checked offline

EconomyCheck (`UiHostChecks.cs`): no file outside `Scripts/Ui/Host` binds over the game or hides its pieces its own way,
the shared parents are never given a group, another mod's objects are told from the game's and the mod's, every runner
has its switch with its words in three languages, and the status bar's app row keeps to the frame's commands.

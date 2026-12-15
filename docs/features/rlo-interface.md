# RLO interface

## In a sentence

Under the living economy's master option **Living population**, the RLO interface (`ui_interface`, off by default) draws
the game's Contacts and the overhaul's screens in the mod's own design, after Cities: Skylines II. Slate panels stand
over the city with thin title strips, colourful icons, faces and charts, apps open as windows with the city round them,
and a status bar runs along the bottom. The mouse leads, and the keyboard and a pad reach every target.

It is off by default since 1.0.3, while faults in its screens are mended (eating at a counter, picking items when
ordering by phone, the vehicle's fuel and cargo, Korean and Chinese text): the game's own screens show, and a player
switches it on under "RLO interface" on the options page. At the first start on 1.0.3 a switch saved as on is written
off once (`Core/UiOffRules.SwitchOffOnce`, from `Settings.Load` before the switch is read; the mark `ui_interface_reset`,
103, keeps every later start away), and that player is told once in the game's own notification at the next city
loaded (`Meta/Welcome`; it pops up whatever the notification switches say). A switch set on afterwards stays on. No
preset touches it, and "reset everything" writes it off.

## Where the code is

- Folder: [`Scripts/Ui`](../../Assets/Mods/RealLifeOverhaul/Scripts/Ui/). Its README explains how to build a screen and
  holds the review checklist. The rules are in [docs/standards/ui.md](../standards/ui.md), and the reasons for them in
  [ADR-0007](../standards/decisions/0007-rlo-interface.md) (an interface of its own) and
  [ADR-0008](../standards/decisions/0008-cs2-interface-look.md) (its look).
- Options: "RLO interface" (`ui_interface`) and "Interface motion" (`ui_motion`: full, calm, off). The kit has one dark
  look, so Flare's look option (`flare_theme`) no longer changes it. With either switch off, every screen is the game's
  own.
- Needs bars: "Needs bars size" (`ui_needs_size`, 0 to 4; 0 is the size the bar always drew them, 1 to 4 carry their figures
  and from 3 their names) and "Needs bars place" (`ui_needs_place`: in the bar, or in a row of their own along the top of the
  screen, as wide as the screen and on two rows where one is too short; `Ui/UiDraw.HudNeeds.cs`). The row is the HUD's own bar's
  alone: the pieces at the top (the info panel, the objectives, the side panels, the notice cards, the game's own notifications)
  stand under it, and it steps aside while the map's dock or a modal piece (Build mode) is up.
- Tests: "Open the interface gallery", "Open Contacts on the RLO interface", "Open the city's people on the RLO
  interface", "Open Flare in the city on the RLO interface" and "Open your first tech firm on the RLO interface";
  "Open BizMan on the RLO interface", "BizMan for a business you do not own", "BizMan for a building to rent" and
  "Switch BizMan back to the game's own".

```
Ui/                         game-free unless named: the offline checks and the previews draw exactly what ships
  UiTokens, UiColour          the one dark look's colours, type, spaces, radii, strokes, motion
  UiFontMetrics(.Data)        Overpass's metrics, written by UiAssets/scripts/fonts.py
  UiTextRules                 widths, wrapping and fit, by those metrics, and the room of a text's box
  UiFallbackRules(.Data)      the characters the face lacks: which of the game's fonts draws them, in what order for
                              a language, how wide they are measured, and the fonts check's line (the table of the
                              game's Western fallback is written by RealLifeOverhaul.Build/Census/game_fonts.py)
  UiFrame                     where a screen stands over the world (a window, a docked panel, a card, the phone),
                              and what the status bar says
  UiScene, UiDraw*            a scene of placed items and targets, and the components that place them
  UiDraw.Chrome               the window, the title strip, the status bar, icon tiles, rows and links, the donut,
                              legend, scale, meters, graded bars, stars, portraits and chips
  UiIcon, UiIcons,            the icons: Phosphor's outlines as code (UiIconPaths.Data, written by
  UiIconRaster,               UiAssets/scripts/icons.py), filled into textures at runtime, the game's own icons
  UiIconPaths.Data            standing in where it has them
  UiPortraits                 a face painted from a person's name
  UiInfoPanel, UiInfoView,    the templates: a person's or a place's panel, an info view with its donut, an app's
  UiAppWindow, UiDecision,    window, a decision card, the phone's home
  UiPhone
  UiListDetail, UiSessionSteps,  the three older shapes, drawn in the window until their screens are converted
  UiForm
  UiGallery(Screen)           the kit's gallery
  UiFocusMode, UiFocusRules,  who leads (the mouse or the keys), the d-pad's focus, and the rules EconomyCheck holds
  UiCheckRules                every screen to
  UiScreens, IUiScreen        the one list of screens, and what a screen answers
  UiView*, UiHost, UiTweens,  the renderer (pooled slots, only what changed), the host (input, focus, sounds,
  UiSprites, UiFonts          typing), the tween pool, shapes and painted faces, the font bundle (game-facing, still
                              game-free)
  UiFonts.Fallbacks,          the mod's own copies of the game's fallback fonts, their line cut to the face's, on
  UiFontProbe                 every face in the language's order, and the line the kit draws to check them
  UiShaderRules               which text shader of the running game the faces are given as the bundle is read (the one
                              it was built with draws on Windows alone: pink blocks on a Mac), and the check's one line
  UiGame, UiText              the one file that meets the game (its input, sounds, money, time and icons), and the
                              words (game files)
  UiDirector(.Tests, .Fonts), the fonts behind the loading screen, the language's characters and the fonts check's
  UiGuide                     line, the switch, Contacts, the tests, the feature's entry
  Pages/                      the population's, Flare in the city's and the tech firms' screens, and a desk session's
                              pages over the game's own panel (SessionKit)
  Contacts/ContactsKit,       the game's Contacts app under the kit: hidden, read, its buttons pressed, given back on
  Contacts/ContactsScreen     a fault, for a call, an offer or the game's question box
  BizManModel, BizManPages,   BizMan's model and its pages on the app window (game-free), the tab and glyph rules
  BizManRules, UiFirmHead     checked offline, and the firm's head (a block of the kit)
  BizMan/BizManKit,           the game's BizMan under the kit: its list and its business page read, its buttons
  BizMan/BizManScreen(.*)     pressed, a page only the game's view shows handed over to it until the app closes
  UiPageFence                 the d-pad kept on a page of many blocks (a block of the kit)
  Interiors/InteriorLines     the Interior tab's lines, written into the game's boxes or the kit's page alike
```

## What the player sees

- **Windows over the city**: an app opens as a window centred over the world with the city round it, under a thin
  title strip (the app's icon, its name in cyan capitals, a close button). The status bar along the bottom shows the
  time, the day and the money. The needs, the season and the apps' tiles come with the HUD's conversion.
- **Mouse and keys**: a hover is a still fill. Key caps, or the pad's glyphs, show on the status bar only while the
  keys or a pad lead, and a focus ring then marks the target. With the mouse, the window's close button goes back.
- **Contacts**: in its window, groups (the game's categories) at the left, the list (unread first, then the newest)
  with a face or an icon on each row in the middle, and the open contact at the right. The contact shows its messages
  under the line where they start, its details and the game's own buttons as actions. Call, an offer with buttons and
  a tax table hand over to the game's own view until the app closes.
- **BizMan**: a manager's office. The portfolio's kinds of place (businesses, homes, warehouses, headquarters) stand
  down the sidebar with their counts; the page holds how many are open now, how satisfied their customers are and which
  earns the most on one line, then the businesses as the big table with a Set destination on each row, sorted and
  filtered by the game's own heads and filters. A place opens with its
  head (its logo, its name with the list of the others, its kind, its address as a link that sets the destination, its
  security, what it still needs, its open switch and EconoView), then the shown tab as its job needs it: the building
  as its photo beside its facts with the offers under them; insight as the period's customers over their chart beside
  the capacity and satisfaction, promotion under the chart; prices and deliveries as tables with each price or amount to
  step, a price marked where the game marks it; the mod's Interior tab as its scores beside its four pages;
  marketing as campaigns with their switches beside the agencies to call; settings and real estate as two columns of
  rows and controls; starting a business as a catalogue of the kinds. The schedule, the managers, the factory, the
  warehouse's pages and another mod's tab open in the game's own view from their entries, until the app closes.
- **The overhaul's pages**: the population and Flare in the city as dashboards, and a desk session's steps as a card
  with its choices. A tech firm's whole page is a dashboard too. A studio's shows its games out, copies and last 30
  days' takings with their line, its games and the games market's newest, its team by group with the groups it lacks,
  and its sales and support. Another firm's shows its products or work, the rivals in its markets, its team and its
  markets' shares. They draw inside the window on the older page shapes until they are converted to the new templates. The same two pages show on the game's own widgets with the interface off: the city's people as the Economy app's People tab, and a tech firm's whole page as its own app, opened from the firm's page in the Tech app (the same page, figures, tables and buttons, pressed through the same director call).
- **Building and decorating**: the interior designer's bar holds the game's tools in the kit's order, with a tile after
  them for each tool another mod adds (pressed through the game's own toggle), and a panel another mod adds to the
  designer is left showing as the game draws it. The designer, the design window of Build mode ("Choose a building") and
  the blueprints window have a few things only the interface has: the designer's "Lay the whole floor", shade picker,
  "RLO fit-out" tab, narrowing the catalogue to a need, cost lines by cause and the capacity and score against where they
  began; Build mode's use tabs, search, favourites, WANTED badge, rent, planning and build time on the design cards (the
  Fits here, Corner buildings and City designs filters are on both sides, and a tab counts the cards it opens on). With
  the interface off the design window cannot change the use, and the designer has none of these. A sign's saved
  colours are removed with the "Remove a saved colour" button in the sign editor (the game's right click, which a pad
  has no equal of).
- **The pause menu**: the game's own menu with the day and time, the save's name and when the game last saved. The line
  under the name gives the autosave interval, and says "autosave held back" instead while an activity or a placement is
  running (the game holds its autosave back for as long). Beside it the city's card and the latest saves of this
  character: Load leaves for the main menu as the game leaves a city and hands the save to the main menu's own load
  screen (`LoadGame.Load`), which asks its own two questions, the "(Modded)" copy for a save made without mods and the
  question when the mods differ. Save over types the older save's name into the game's field and presses the game's Save,
  so the game asks first; the field's own text is put back when the question ends without a yes and when the menu closes.
- **The gallery**: every component on seven pages, the last an icon style sheet.
- **Every script**: the face, Overpass, holds Latin and Cyrillic letters. Korean, Chinese, Japanese and Greek, and a
  name typed in any script the game can write, are drawn by the game's own fonts at the face's line height, each
  language in its own font first. A character no font has shows as the game's question mark, never as nothing.

## The fonts of other scripts

Overpass has no Hangul, no Chinese characters, no kana and no Greek. TextMeshPro draws a character the text's font
lacks with a fallback font, and lays a line out by the font of each of its characters. The game's fallbacks for
Chinese, Japanese and Korean (its Noto fonts, in TMP Settings' general list) stand 1.448 em from ascender to descender,
Overpass 1.266, and the text engine ends a text that may be cut at its first character when a line is taller than its
box. A box one line of the face tall, as every label of the kit had, therefore drew nothing of such a line: a player
reported all Korean text gone (12 November 2026). No glyph was missing.

- **Copies with the face's line** (`UiFonts.Fallbacks`): for each of the game's fallback fonts that has a font file
  (found where TextMeshPro asks them: the general fallbacks, the default font, the game's interface font) the mod makes
  a font asset of its own over the same file, with its ascender, descender, line and capitals cut to the face's, and
  puts the copies on every face in the order of `UiFallbackRules.Rank`: the Western font, the language's own, the other
  regions', then the rest as the game lists them. So Chinese is written by the simplified font before the Japanese one.
  Nothing of the game's own fonts or of TextMeshPro's settings is written: the game's screens are laid out by them.
- **Room** (`UiTextRules.Room`, `UiView.PlaceText`): every text's box has room no line needs, a line under a text laid
  from its top, a line over and a line under a centred one, half a line under a wrapped block. A font that is not a
  copy cannot drop a line either, and no word moves.
- **Measure** (`UiFallbackRules.AdvanceEm`): a character the face lacks is measured as the font that draws it draws
  it: the Western fallback's own advance, 0.92 em for a Hangul letter, a square for a Chinese character or a kana.
- **The check** (`UiDirector.Fonts`): behind the loading screen, and again when the game's language changes, the
  characters of the language's texts (the mod's file and the game's own) are read on a worker thread and put into the
  copies' atlases, and one line of Player.log says what they came to, whatever Developer diagnostics says:
  `Fonts check (ko): 1370 of the language's distinct characters in the mod's texts, 1273 missing from Overpass, 1273
  covered by fallbacks (Noto Sans KR 1273), 0 left: PASS.` It fails, as a warning, when a character is left without a
  font (the first twenty are named, and the game's font then writes the whole language) or when a line of twelve of
  them, drawn through the kit's own text, does not come out whole. With the interface off none of this is done (no
  copy, no atlas, no line): it begins when the interface is switched on, a copy or sixteen characters a second, so
  a language's characters are all in after a minute or three. Until then, and for a name a player typed, `UiFonts.Need`
  (`Ui/UiFonts.Glyphs.cs`, called by `UiView.SetText` for every text) puts the characters a text holds that the face lacks
  into the copies' atlases before TextMeshPro builds the text; a text built before its glyphs were in the atlas drew its
  Latin letters and left the rest blank until it was written again (the BizMan table, 13 Nov 2026). The texts that hold such
  characters are kept (`UiGlyphBook`) and built again, once for all, a frame after a font took characters in behind the
  kit's back (TextMeshPro says nothing when an atlas gains glyphs, so the counts are compared as a text is built) or the
  chain of fonts changed. Widths never wait on the atlas: a character the face lacks is measured by a table.
- **Outside the kit** (`Core/GameUi/TextRoom`, `TextRoomRules`): the mod's older screens write in the game's font, in
  boxes sized by its line, and lost a Korean or Chinese line the same way wherever a box was under 1.448 em. Every text
  they have the text engine cut carries its room: its margins give a box that is too short what it lacks for one line
  of the tallest font, on the side where its alignment leaves the words where they were. A text that sizes itself to
  its box needs none. Room is given only in the languages the game writes with its taller fonts (Japanese, Korean,
  both Chinese and Greek, `TextRoomRules.Tall`): in every other language a text is left exactly as it was made.
  EconomyCheck lists every such text by file, so a new one is given its room or fails the check.

Offline: EconomyCheck `--fonts` (`FontFallbackChecks.cs`) holds the rules against the census of the game's fonts
(`RealLifeOverhaul.Build/Census/fonts-NNNN.json`, written by `game_fonts.py`) for every character of the eleven
locale files and of the game's own words in each language it offers. `preview.ps1 -Method UiPreviewRunner.FontsCheck`
asks the text engine itself, in the game's Unity: the fault made again, then the kit and the room as they are now, then
whole pages in Korean and Chinese. Only the game can show the look of the copies' letters and the `Fonts check` line
of a Korean and a Chinese session.

## Your apps: the bar and the favourites

The player chooses which apps stand on the status bar's row and in what order, and marks favourites in All apps
(14 Nov 2026, a player's suggestion "Favourite apps"). Two lists, because they do two jobs: the bar is a few apps one press away
at all times and is cut by the strip's room (at most 16, `UiAppDeck.BarMost`; `UiDraw.PlanPills` shows as many as fit, never
fewer than four where the strip allows, and the rest wait in All apps), while a favourite is a mark that costs nothing and
has no limit. Putting both in one list would have made every star take a tile from the bar, or the bar's room limit
silently cut the favourites.

- **Where.** All apps has a Favourites tab first (the star), the phone's folders, Other mods, and an App bar page last (the
  sliders). Every row has a star. The Edit the bar button on a folder's band opens the App bar page, which lists every app
  with the bar's apps first in their order, a pin each, and Reset the bar. The row itself carries no extra tile: a player who
  never touches it sees exactly today's row (the phone's first home page, with the first two apps other mods put on the
  full menu's row), and the All apps tile or the pad's View is the way in.
- **Mouse, keys, pad.** Stars, pins and the up and down buttons are targets chained to their row, so Left and Right (the
  d-pad) walk to them. F marks the app in focus a favourite and P puts it on the bar or takes it off, from any tab, as the
  prompt bar says. In the Favourites tab and on the App bar page a row also drags up or down (`IUiDragging`; Back cancels the
  drag). The arrow buttons step past apps that are not here.
- **An app that is not here** (its feature off, its mod gone, not unlocked yet) keeps its place in the stored lists and is
  skipped when drawn, so it returns where it was. An app that appears later and is not in a chosen bar stays off the bar,
  reachable in All apps; Reset the bar gives the default row, which has it if the phone's first page does.
- **Stored** as one line with the game's settings on this computer (PlayerPrefs `reallife.apps.deck`, `UiGameDeckPrefs`), never in the
  save, as the windows' places (`UiGameWindowPrefs`) and the phone's layout (`PhoneLayoutPrefs`) are: it is the person's
  layout and holds across saves, and each Going Public player has their own. Nothing is sent. The line is
  `1|bar=Persona,Contacts|fav=BizMan` (no `bar` part is the default row); a line of another version or a damaged one
  reads as the default, and a part is cut to its limits (32 ids on the bar, 64 favourites, 64 characters an id). The options page has
  Reset the app bar and favourites.
- **Code.** `Ui/UiAppDeck.cs` (rules and the line, game-free), `Ui/UiShellApps.cs` (the frame's list takes the deck in `Refresh`
  and `Rearrange`; `Row` is the bar's order), `Ui/UiAllApps.cs` (layout), `Ui/Shell/AllAppsScreen.cs` (presses, keys, drag),
  `Ui/UiGame.cs` and the HUD's and the full menu's row presses (all follow `UiShellApps.Row`), `UiDraw.AppRow.cs` (`AppsMost`).
- **The old interface.** The game's own phone and menu are the game's, and Aluna's Phone Pages already orders and hides apps
  there; none of this touches them, and the option's text says it is the RLO interface's. The small equal would be the mod's
  own apps' order in `PhoneApps` (its grid order within a folder, which `PhoneLayoutPrefs` moves between folders only).
- **Checks.** EconomyCheck `--app-deck` (`AppDeckChecks.cs`): the default row, add, remove, move, drag, reset, a row longer than
  its room, an absent app, the stored line and damaged lines, favourites and their order, the frame's list, and what the
  sources must hold. The screen's layouts at every frame and language are in `--ui-screens` (`all_apps` cases for the
  favourites, none and the bar's page).

## The private driver on the bar

A player who uses the phone mainly for the private driver asked for a button for him (13 Nov 2026). While the RLO interface's HUD is on and the player has a private driver contract (`PrivateDriverHelpers.GetActiveContract`), the bar's pill of small tools has a car button after the phone's (`HudTopGame.Driver`, `Ui/HudScreens/HudDriver.cs`, rules in `HudDriverRules.cs`). A press does what the phone does, in one: the garage's only car is called at once through the card's own button for it (`SmartphonePrivateDriverUI.OnClickVehicle`, so the fee, the refusals and the notices are the game's); with several cars, none yet, a car already called (the card has its Dismiss) or the card open, it opens or shuts the card the kit draws beside the phone (`PrivateDriverKit`), by the phone's own driver button where that shows, or by the same method its listener calls where the phone is folded and the game has hidden the button. The destination, following and the rest are the game's own at the car.

The driver's state is on the button: the glyph is plain at rest, amber while the car is on its way, green when it waits within 20 m, the accent while the player rides in it, and the hover words say which, with the car's name and the key. The key is the Driver key (Insert by default, `KeyAction.Driver`), rebindable in Settings beside the Phone key, read in the phone key's guarded frame (`PhoneReachWatch`) and answering only while the bar shows the button. Cost: four times a second with the bar a few field reads; one key test a frame.

The old interface has the button too, on the game's own top bar (`Ui/HudScreens/DriverButton.cs`): a copy of the bar's help button, the control and its picture only (no label), with the game's car marker, put in the row of the bar's buttons. It is built once when the bar is there, shows under the same condition, takes the same press (`HudDriver.Press`), the Driver key (a key test a frame while it shows, answered once a frame) and the same state colours, and says the state and the key in the game's own tooltip (`BasicTooltip` kept on the copy, its words and values set when the state changes). It is read on the interface director's slow tick, stands down while the kit's HUD is over the bar (`HudLive.Live`), and goes with the city. The game's phone, with its own Private driver button while unfolded, is still there.

Checks: EconomyCheck `--age-driver` (`AgeDriverChecks.cs`).

## Save and Going Public

Nothing is saved in the save, and nothing is shared: the kit only draws. The player's bar and favourites are kept with the
game's settings on this computer, never sent.

The game's autosave writes only when something changed since the last save, and the mod's own windows change things the game
does not see. So the one place where a press, a switch, a slider let go, a key or words entered in a box are handed to a screen
(`Ui/UiHost.cs`), and the old interface's shared places (`UiClone.Rewire`, the box's switches and slider, the lists' picks,
the text box, the door panel, a dialog's answers), call `SaveMarks.Player()` (`Core/SaveMarks.cs`), which sets the game's own
"changed" mark (`SaveGameManager.MarkChange`). Opening a field, closing, scrolling and a cancelled drag mark nothing, and
nothing that happens by itself does, so a player who does nothing is not saved over again and again. The mark is local: nothing
is sent over Going Public's network. Checks: EconomyCheck `--save-fixes` (`SaveFixChecks.cs`).

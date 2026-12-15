# The game's own interface

The mod draws no canvas, panel, control or prompt of its own. Everything the player sees is the game's own interface, copied or driven through `Scripts/Core/GameUi`, so the mod looks like part of the game.

Before you build anything on screen, read [`RealLifeOverhaul.Build/docs/game-ui.md`](../../RealLifeOverhaul.Build/docs/game-ui.md): how the game's phone, tables, dialogs and click actions are built, which objects are copied, and what is proven and what inferred. The sections named below (7, 9, 10 and so on) are that file's.
A part-timer's set hours are written on two of the game's tables with no patch: `Core/HoursShown` runs from the `note` hook of `Core/WageShown` as the scroller binds a row, giving the candidates table's Schedule cell the hours and the schedule picker's row the game's own warning field (`violatedDemandName`, marked `AvailabilityGame.PickerMark`). Nothing is written with the option off or on the RLO interface.

## The rule

- Something offered at a place in the world is offered in the game's own interface, and the mod draws no key prompt or panel for it. The ways, with the sections of [`RealLifeOverhaul.Build/docs/game-ui.md`](../../RealLifeOverhaul.Build/docs/game-ui.md) that describe them:
  - a click on the object (sections 7 and 11);
  - the game's panel over a place with its keys (`GameUi.WorldPanel`, section 9);
  - a list in the game's own window (`GameUi.TravelList`, section 10);
  - a button in the panel the game opens on the object (section 13);
  - a button more in the game's own panel at the place (section 16);
  - the game's destination marker (`GameUi.GuideMark`, section 17).

  The buses and the subway journey are the model (`Transport/TransitDirector.Player.cs`, `SubwayJourney`); Home and the Garage use every one of these.

## The building blocks (`Scripts/Core/GameUi`)

```

Core/GameUi/
  UiClone         copies of live game objects made asleep (no script of the game's wakes in a copy), the game's
                  scripts taken off, texts written through the game's own component; one log line per fallback
  PhoneApps       PhoneApp.Install: a button on the HUD phone, a button in the full menu's bar and a panel among the
                  game's app panels; opening as the game opens its own; the badge
  PhoneGridPager  pages of a set length on the HUD phone's home screen and the full menu's row of apps, turned by a
                  More apps button on each page's last tile (PagerRules); steps aside for good when another mod pages them
  AppShell        the frame of an app, copied from the game's MyEmployees: headline, white box, two tabs, table
  InfoBox         the white box as a page: title, lines, headlines, switches, previous/next selectors, buttons
  GameSprites     the game's pictures by name, found in memory
  AppIconPainter  an app icon in the game's manner, painted from one of the game's own
  WorldPanel      the game's panel over a place, with buttons on the game's own keys (an IOverlay in the game's box)
  MapPicker       a choice of places on the open city map, in a copy of the game's window for its stations there:
                  its search field, a marker of the game's per place (named while pointed at), the glide to an entry's place
  TravelList      a list in the window the game lists its subway stations in: a name, lines and a button per entry;
                  Window (its rectangle, for an owner that stands it aside or widens it) and EntryShape (higher
                  entries whose lines wrap) for lists that say more than a station's name
  GuideMark       a mark on a place that is no building, on the game's own destination guider (the job's), taken
                  only while it is free and taken off only by whoever put it there
  TextRoom        on a text the mod has the text engine cut: room through its margins while its box is under one line
                  of the game's tallest fallback font, so a Korean or Chinese line is not dropped, and only in the
                  languages the game writes with those fonts (TextRoomRules, game-free; EconomyCheck --fonts lists
                  every such text by file and fails on one without it)
  NoticeKinds     game-free (CatalogueCheck/NoticeCheck): which kind a notification of the mod's is, from its key alone
  NoticeLook      the mod's notifications told from the game's: the kind's picture on a disc of the mod's colour, in the
                  game's own toast and the game's own notification list; the options page's test of one of each kind
  NoticeMuteRules game-free (EconomyCheck --notice-mute): which of the mod's notifications a kind's switch keeps from
                  popping up, and what always pops up
  NoticeMute      the kinds switched off: a gate in the game's toast maker's place on its event, which writes a kept
                  notification into the game's list as the maker would, whatever its sender asked, and makes nothing

```

Home, the garage and car ownership are offered the same native way (their sections say how; the numbers are the sections of [game-ui.md](../../RealLifeOverhaul.Build/docs/game-ui.md)):

- a click on a cooker or a coffee machine and a button in the fridge's panel (`Home/HomeOffers`, `HomeFridgeButton`; sections 7 and 13);
- the cooking list, the workshop's list, the custom shop, "My vehicles" and a stand's list in the game's list window;
- three more bars under the game's needs (section 14);
- a reading in the game's vehicle panel (section 15);
- a **Custom work** button beside Cancel in the game's vehicle purchase panel, a copy of Cancel made once per city (`Garage/DealWorkGame`), and the shop's pages in the list window beside it; the same pages open from a stand's list (a second row, Choose) and from the Car Showroom's page of a new car (Fit out, which closes the phone's full menu with `UIs.fullMenu.Toggle(false)` while the pages are up and opens the app again on the same car through `DealerDirector.Open`);
- the game's own repair-bay panel with a button more (section 16);
- its panel over a place at a dock, a stand, a broken-down car and the doctor's desk, and its destination marker (`GameUi.GuideMark`).

Neither feature has a canvas, a prompt or a key of its own left.

## The mod's notifications (`Core/GameUi/NoticeKinds`, `NoticeLook`)

Every notification of the mod's goes through the game's own `Notifications.Show`, so it pops up in the game's toast and stays in the game's list, saved with the game as its type, key, names and time (`UI.Notification/Notification`).

To be told from the game's at a glance, each carries a picture of its kind on a disc in the mod's indigo, where the game's carry their white one; the game's own notifications, and other mods', are never touched.

- **Which kind.** Read from the key each time it is drawn (`NoticeKinds.Of`: the prefix after `reallife_`, a table read longest first), so nothing new is saved and notifications in an older save get their picture too.
  A new feature's keys need a row in the table only if its prefix is new; a key with no row is drawn as "anything else".

  NoticeCheck fails a key raised by a call that is not taken for the mod's, a toast text over 240 characters, a row that can never match, and more than half of the notifications under "anything else".

- **Where it is set.** The toast: after the game's maker on `Notifications.onShow` (the copy it has just made: its `Text/Image` becomes the disc, the picture a child of it).
  The list: the scroller's `cellViewVisibilityChanged`, raised right after the game's `NotificationListCellView.SetData`; rows are reused, so every row is set either way (the mod's: the disc and its picture; the game's: its white disc back, the game having put its own picture on).

  No Harmony patch, nothing per frame.

- **The pictures.** The game's own where one fits, found once behind the loading screen (`GameSprites`), else one of the mod's glyphs drawn in code like the map's (`MapPlaces.Glyph`, which gained Coin, House and Heart for this):

  | kind | the game's picture | else the mod's glyph |
  | --- | --- | --- |
  | accidents and the road | Icon-Traffic | Cone |
  | police and crime | Icon-Security | Shield |
  | health and the hospital | BusinessIcon-Hospital | Cross |
  | money and bills | Icon-Coin | Coin |
  | property and rent | Icon-Building | House |
  | work and careers | Icon-Briefcase | Briefcase |
  | the player's businesses | Icon-Shop | Tower |
  | the tech sector | Icon-Laptop | Cloud |
  | news and the city | (none) | Paper |
  | family and friends | Icon-People | Heart |
  | anything else | (none) | Star |

Icon-Coin, Icon-Building, Icon-Security, Icon-Shop and the disc's Circle are used by Images of the UI scene, so in memory; the others may not be, and then the glyph is drawn.
With "Developer diagnostics" on, `Notice check (attach)` says how many kinds got the game's picture.

- **Option and test.** "The mod's notifications carry their own picture and colour" (on by default; off, they look like the game's).
  Options > Tests: "One notification of each kind" shows the eleven, 1.2 s apart, kept in the list.

### The night's news, held for the morning line (`Core/MorningNews`, `Core/MorningNewsRules`)

The game's sleep runs its time skip with the game paused (`TimeMachine.StartTimeMachine` sets the game's speed to paused, `Time.timeScale` 0), so the parts of the mod that keep the city's hours on game time stand still until it ends and then catch up every hour at once: Civic's government and works (policies in force and ended, works finished next door), Events' weather and what is on, the Ledger's round of the morning's papers.
Without a hold they all came in the minute the player woke, beside the morning line.

- **Who sends through it.** `Events/Weather` (warnings, the forecast, power cuts), `Events/EventDirector.Tell` (what is on today and tomorrow), `Civic/CivicText` (every city toast, and a guest's copy of the host's), `Ledger/LedgerDirector.Online.Told` (the papers). None carries a click; each still calls `Notifications.Show` itself when nothing is held.
- **When it holds.** From the player lying down (`HomeDirector.Sleep`, a sleep of the game's or a hotel night) to a moment after the wake: 1.5 s of game time, when every part on game time has looked again, or 6 s of real time at most. A newer notice with the game's duplicate id (the weather's) takes the held one's place; a dozen at most, more are shown at once.
- **Where it goes.** With the morning line due, `HomeReport.Morning` takes it: each notice's own words, whole and in the order it came, packed by `MorningNewsRules.Pack` into the line's own notification ("{morning} While you slept: {news}") and as few more as fit ("Also while you slept: {news}"), 240 characters each in the player's language; a notice too long to share one goes out as it came. A part's colour is its strongest notice's, the line's own unless its news holds a warning. With no line due (a nap, told already today) each is shown as it came; the city unloading drops it.
- **Option and test.** "The night's news in the morning summary" (on by default, under Needs and wellbeing; it needs "Morning summary after a night's sleep"); off, nothing is held. Options > Tests: "Wake up to the morning summary with three pieces of news". Nothing is sent over the network; a guest of Going Public holds its own copies of the host's city toasts.

### Notices with a switch of their own

Each only quiets its notification: what it tells of still happens and is still in its app.

| switch | section | quiets | still there |
| --- | --- | --- | --- |
| A notification when the city asks something of you | Standing and reputation | `reallife_fame_note_request` | the Standing page in the Finance app |
| Notifications about protests | Events and weather | a protest's what is on, start and end (`EventCalendar.Quiet`) | the street closed, the City Bulletin's line |
| A notification for each contract offered | Working for yourself | `reallife_own_note_offer` | the Career app's Own work tab |
| A notification for each client offer and tender | Tech sector | `reallife_tech_note_offer`, `reallife_tech_note_tender` | the Tech app's Contracts tab |
| A notification when your credit rating rises | Credit rating and loans | `reallife_econ_note_grade_up` (a fall is always told) | the Finance app, its badge |

### A switch for each kind (`Core/GameUi/NoticeMuteRules`, `NoticeMute`)

The section "Notifications that pop up" keeps whole kinds from popping up: one switched off goes straight into the game's notification list, and no toast is made for it. The police's and health's have no switch, and warnings, what is owed, a death in the family, the morning line's news, what the mod says of itself in answer to the player (the options page, its apps, tools and services, Going Public, the camera), the driving test's words, the player's own reminders and the tests' answers always pop up. A scheme's notifications and the court's and counsel's texts (`reallife_text_justice_`, a notification of their own when the Legal contact is not on the phone) are the police's (`NoticeKinds`). How the gate stands in the game's toast maker's place, and what it costs: [the phone](../features/phone.md#notifications-that-pop-up-a-switch-for-each-kind).

## On screen, everywhere: no canvas of the mod's but the options page

The mod's shared layer (`Core/Hud`, `Jobs/JobHud` and each feature's own copy) is gone.
What replaced it, and what is left:

| was | now |
|---|---|
| the crosshair dot | `Camera/CrosshairDot`: one `Image`, a child of the game's own HUD canvas, made the first time mouse look is on |
| the incident marker with its distance (street crime, events, accidents) | each feature's own `GameUi.GuideMark` (the game's destination marker). Only one feature can have the marker at a time: the one that asked first keeps it, the others ask again on their next tick |
| the speed readout | `Driving/SpeedReading`: one more reading in the game's vehicle panel (a copy of its condition reading, after it, as `CarDash` does), written when the whole number changes. The game's panel has no speed of its own |
| the font asset others read | `GameUi.GameFont.Asset` (the font of the first text the game's interface has, looked up once). `Core/Hud.cs`, which once forwarded `Hud.Font` to it, is gone: nothing reads `Hud.Font` any more |
| the job panel's plate, marker and prompt | `ShiftCard`, `WorldPanel` and `GuideMark` |

Canvases the mod still makes: `Meta/MetaUi` (the options page's own messages, also used in the main menu where there is no HUD).
`ShiftCard` and `NavHud` each add one `Canvas` component to a copy of a game panel so that it batches by itself; that is not a canvas of the mod's own.
None of this has been seen in the game.

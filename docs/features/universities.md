# Private universities

## In a sentence

An academy of the player's own can be chartered as a university: it takes students from the city, charges them a fee, is marked once a year on results day, is judged by the council, and what its results are moves the player's Standing. The founding, the term board and graduation day are held at the owner's own desk in the academy, on the game's own activity panel; the fee, the places and the scholarships are run in the **Universities** tab of the Campus app, on both interfaces. This is the player's side (stage 1). The city's other universities, the City Ledger's league and a Standing page for it are the next stage and are not built yet.

## Where the code is

- Folder: [`Scripts/Universities`](../../Assets/Mods/RealLifeOverhaul/Scripts/Universities/) (namespace `RealLifeOverhaul.Universities`).
- Read first: `UniversityRules.cs` (every rule, game-free), then `UniversityDirector.cs` and its parts.

```
UniversityRules      game-free: the charter's terms, the student market, teaching, results, the audit, the council's verdict, the name, Standing's table, a day's pass, the levers
UniState             game-free: a university's record (UniFile), the player's academy as read from the game (UniAcademy), the state
UniversityStore      game-free: the line in the save (reallife:universities)
UniversityKinds      game-free: the three desk session kinds (founding it, the term board, graduation day)
UniversityBridges    what it asks of the rest of the mod; filled by Wiring.UniversityLinks
UniversityGame       the one file that touches the game: the player's academies and their staff, the day, the money, the notices, the destination marker
UniversityDirector   the state and its timing, the save, the faults
  .Day               the academies read, a day's pass, the fees booked, results day told and moved in Standing
  .Market            the charter, the three levers, the way to the desk
  .Sessions          each kind's reason it cannot be held, its sound choice and what holding it does
  .Tests             the test entries
UniversityPage       the Campus app's Universities tab on the old interface (asked through CareersBridges.UniversityTab)
UniversityText       the locale keys, whole
UniversityGuide      the feature list's entry: the option, the line, the Guide's figures, the tests, the clean-up
```

One line or a few each elsewhere: `Core/Settings.cs` (`private_university`), `Meta/OptionsTree.cs` (its own section after the schools'), `Meta/FeatureCities.cs`, `Core/FeatureOwners.cs`, `Core/RealLifeOverhaulMod.cs` (the director, after the schools'), `Core/BusinessMoves.cs` (a moved academy keeps its charter), `Wiring/Wiring.UniversityLinks.cs` and `Wiring/Wiring.cs` (connected after the schools, disconnected before them), `Careers/CampusApp.Universities.cs` and `Careers/CampusApp.cs` (the tab), `Careers/CareersBridges.cs` (`UniversityTab`, `Chartered`), `Careers/CareersDirector.Family.cs` (a chartered academy books no course fees of its own), `Careers/AcademyType.cs` (the academy is found as a University and a College), `Ui/Work/CampusLive.cs` and `CampusLive.Universities.cs` (the kit), `Economy/BizLines.cs` (the fees and grants are the academy's takings, the charter is capital), `Population/CityPopulation.cs` (`Students`), `Fame/FameModel.cs`, `FameStore.cs` and `FameText.cs` (`FameCause.University` = 31).

## The player's way

1. **Open an academy** (it exists already): rent or buy an office, start an Academy in BizMan (searching for University or College finds it), fit it out with computers and chairs (the ready-made designs, or by hand), hire its staff in Open Roles. The staff are the game's own employees on the game's own pay; what they teach with is their main skill.
2. **The Universities tab** in the Campus app lists the player's academies. One not yet chartered shows each term of a charter, met or not: open for 14 days, 5 staff, 6 computer workstations with chairs (counted at the desk), a bachelor's degree or better held by the player, the fee in hand (600,000 at the start's prices). **Go to the desk** sets the destination marker on the academy. Nothing is started from the app.
3. **At the owner's desk in the academy** (the first free computer workstation, found by the desk sessions) the click opens the game's activity panel. **Found the university** has one step, the kind of university: Teaching (more places, steadier results), Research (grants of 12 a student a day and a better name's target, three points less teaching, a tenth fewer places) or Careers college (judged on four fifths of its fee, its graduates lift its district). The fee is paid when the sitting is whole and the first students join at once.
4. **Each term** (a third of the game's year) the **Term board** is due at the same desk: the focus, the marking (Strict takes six points off the results, Fair none, Generous adds six and risks an audit) and the dean's own lectures (none, one hour, two hours). The dean is the player: their Teaching points, half with no lectures and all with two hours in the term. Sitting the lectures teaches the player Teaching. A manager the player hands it to takes the sound choices (the teaching focus, fair marking, no lectures).
5. **Running it** in the tab: the fee a student a day (40 to 300 in steps of 10), the places offered (up to 800, never more than 18 to a member of staff) and scholarships (0 to 25 per cent of the places free; each point lifts the intake two and draws more applicants). Pay is not a lever: it is the game's.
6. **Results day** (two thirds through the year): the mark, the council's verdict and Standing; a notice tells the player and the tab shows it. **Graduation day** is open at the desk for five days after it: Celebrate the graduates, Thank the faculty or Speak for the city. Skipped, results day's own effect stands.
7. **Money:** each day the paying students' fees (scholarships are free places) and, in research, the grants are booked to the academy's books (`reallife_transaction_university_fees` and `_grants`, takings in BizLines); the charter is capital at the academy. A chartered academy books no course fees of its own.

## Rules and numbers

| Constant | Value |
| --- | --- |
| Pool of students | the living population's students, never fewer than 400 |
| Fair fee | 100 a student a day (40 to 300) |
| Places | 90 at the start, most 800, 18 to a member of staff |
| Charter fee | 600,000 at the start's prices, paid when the sitting is whole |
| Terms | open 14 days, 5 staff, 6 workstations, a bachelor's degree, the fee in hand |
| Start name | 400 tenths of a point (of 1,000) |
| Teaching | head 35%, staff skill 45%, students to a member of staff against 15 20% (the schools' weights; the schools use 18) |
| Results (good degrees, per cent) | 55 teaching, 25 intake, 20 name, plus marking (-6, 0, +6), plus the year's luck (four points either way, two for a teaching university) |
| Council | Full from 55% and teaching 45, Probation under 40% or teaching under 35, else Provisional. Probation halves the applicants; a second year in a row withdraws the charter (it is an academy again) |
| Audit | generous marking and results 8 or more over what teaching, intake and name earned: a 35% roll. Found out: integrity -4, customers -2, the name -80 tenths, no gain that year, no graduation day |
| Charter lapses | an academy missing 30 days |

Standing on results day (district, customers, the press in tenths of a point of recognition): 75 and over +3, +2, +15; 65 to 74 +2, +1, +8; 50 to 64 +1, 0, +3; 35 to 49 nothing; under 35 -2, -2. A careers college adds one to the district from 50. Top of a league of two or more adds a point of the press and one in the district, last of four under 50 loses a point of customers (the league is the next stage; until then a university stands alone). No part passes the day's most of 8. The graduation address: Celebrate doubles the press, Thank the faculty adds 2 to the staff's opinion, Speak for the city doubles the district and adds a point of integrity. Only gains double. The cause is `FameCause.University` (31).

## With the rest of the mod

- **Careers:** the Teaching points, the lectures that teach Teaching, the bachelor's degree check and the Campus app's tab (`UniversityLinks`).
- **Population:** the city's students (`CityPopulation.Students`) are the pool.
- **Fame:** results day and graduation day move Standing and the press by their own cause; a fall in integrity is a scandal.
- **Desk sessions:** the three kinds are in `SessionRegistry` while the universities run and taken out when they stop. They need Living population and Desk sessions, which is why the tab says which option to switch on when one is off.
- **Business moves:** a moved academy keeps its charter (`BusinessMoves`).

## Saves

One line, `reallife:universities` ("v=1^a:opened|last day^u:records"), and `reallife:universities_before_tests` while a test has changed something. A record is named by the academy's place key (street and number), fields are appended at the end, every figure is bounded on reading, at most 24 records, a later version's line is read as far as this one knows it, a line it cannot read is kept as read and nothing moves. An old save has no line and loads unchanged; no line is made before a university was first chartered. A record starting with `#` (the league's own, the next stage) is passed over. `FameCause.University` 31 stays in the player's own Standing save; an older version clamps it.

## Going Public

- **Deterministic:** chance is FNV-1a over the year and the place (`SchoolRules.Hash`), no `Random`, no machine-local figure in anything shared.
- **Only the player's own businesses** (`GoingPublic.Mine`) are chartered or touched. In a session the panel is hidden and Start pressed with the sound choices: the term board with its sound choices, the founding as a teaching university, the graduation as Celebrate. Nothing is sent over the network.

## Options

- **Private universities** (on, `private_university`), in its own section after the schools': off, no kind in the desk sessions' registry, the tab says it is off, no pass runs, no Standing moves, and a chartered academy is an academy again in every rule (it books its own course fees) with its charter kept in the line for when the option is switched on. It needs Studying, the family and academies option, Living population and Desk sessions; the tab and a refusal at the desk say which one is off.

## Tests (Options > Tests)

| Button | Line |
| --- | --- |
| Universities: what does my academy lack | `Universities check (lack)` |
| Universities: charter my academy now | `Universities check (charter)` |
| Universities: results day now | `Universities check (results day)` |
| Universities: a term board and graduation day now | `Universities check (board)` |
| Universities: put everything back | `Universities check (back)` |

With Developer diagnostics on: `Universities check (day N)`, `(takings ...)`, `(charter)`, `(term board)` and `(graduation)` with PASS or the reason.

## Offline checks

EconomyCheck `UniversityChecks.cs` (`--universities` alone, and in the whole run): the charter's terms one at a time, the student market in 300 shuffles, teaching held equal to the schools' formula, results bounded and monotone, the audit, the council, Standing at every edge, three years of days, the three sessions whole, the line, the sources and the texts.

## Not built yet (stage 2)

The city's five other universities as NPCs run by the same rules, the City Ledger's league table and papers, rank in the Standing move, a Standing page for it, `UniversityBridges.Feeder`'s fill from the schools, and the Guide and docs finished whole.

## Not verified without the game

Whether the academy's fit-out has six computer workstations with chairs and a free owner's desk (the desk sessions' own panel says what lacks); whether the game's employees of an academy read as faculty by their main skill; the live defaults of Living population and Desk sessions; the balance of the fee, the charter and the places a member of staff teaches; the tab's look on both interfaces with a chip column.

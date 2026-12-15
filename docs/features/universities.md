# Private universities

## In a sentence

An academy of the player's own can be chartered as a university: it takes students from the city, charges them a fee, is marked once a year on results day, is judged by the council, and what its results are, and where it finishes among the city's universities, moves the player's Standing. The founding, the term board and graduation day are held at the owner's own desk in the academy, on the game's own activity panel; the fee, the places and the scholarships are run in the **Universities** tab of the Campus app, on both interfaces. The tab also lists the city's five other universities, which are run by the council and the education trusts by the same rules, compete for the same students, and are ranked beside the player's on results day; the City Ledger prints the league table and the player's place in it.

## Where the code is

- Folder: [`Scripts/Universities`](../../Assets/Mods/RealLifeOverhaul/Scripts/Universities/) (namespace `RealLifeOverhaul.Universities`).
- Read first: `UniversityRules.cs` (every rule, game-free), then `UniversityDirector.cs` and its parts.

```
UniversityRules      game-free: the charter's terms, the student market, teaching, results, the audit, the council's verdict, the name, Standing's table, a day's pass over every university, the ranks, the levers, the news
UniversityLeague     game-free: the city's five other universities: the catalogue, the owners' weekly levers, staffing, money, the market in and out of a session, the later one's chartering
UniState             game-free: a university's record (UniFile), the player's academy as read from the game (UniAcademy), the state with its league and its news
UniversityStore      game-free: the line in the save (reallife:universities)
UniversityKinds      game-free: the three desk session kinds (founding it, the term board, graduation day)
UniversityBridges    what it asks of the rest of the mod (students, Teaching, Standing, the council's money, the schools' pupils, the desk sessions); filled by Wiring.UniversityLinks
UniversityGame       the one file that touches the game: the player's academies and their staff, the day, the money, the notices, the destination marker
UniversityDirector   the state and its timing, the save, the faults
  .Day               the academies read, a day's pass, the fees booked, results day told and moved in Standing
  .Market            the charter, the three levers, the way to the desk
  .Sessions          each kind's reason it cannot be held, its sound choice and what holding it does
  .Paper             the City Ledger's pieces of a morning, worked out from the news the state kept
  .Tests             the test entries
UniversityPage       the Campus app's Universities tab on the old interface (asked through CareersBridges.UniversityTab): the player's rows, the league's rows and their boxes
UniversityText       the locale keys, whole
UniversityGuide      the feature list's entry: the option, the line, the Guide's figures, the tests, the clean-up
```

One line or a few each elsewhere: `Core/Settings.cs` (`private_university`), `Meta/OptionsTree.cs` (its own section after the schools'), `Meta/FeatureCities.cs`, `Core/FeatureOwners.cs`, `Core/RealLifeOverhaulMod.cs` (the director, after the schools'), `Core/BusinessMoves.cs` (a moved academy keeps its charter), `Wiring/Wiring.UniversityLinks.cs` and `Wiring/Wiring.cs` (connected after the schools, disconnected before them: the paper's pieces are chained after the schools' and put back first), `Careers/CampusApp.Universities.cs` and `Careers/CampusApp.cs` (the tab), `Careers/CareersBridges.cs` (`UniversityTab`, `Chartered`), `Careers/CareersDirector.Family.cs` (a chartered academy books no course fees of its own), `Careers/AcademyType.cs` (the academy is found as a University and a College), `Ui/Work/CampusLive.cs` and `CampusLive.Universities.cs` (the kit), `Economy/BizLines.cs` (the fees and grants are the academy's takings, the charter is capital), `Population/CityPopulation.cs` (`Students`), `Fame/FameModel.cs`, `FameStore.cs` and `FameText.cs` (`FameCause.University` = 31).

## The player's way

1. **Open an academy** (it exists already): rent or buy an office, start an Academy in BizMan (searching for University or College finds it), fit it out with computers and chairs (the ready-made designs, or by hand), hire its staff in Open Roles. The staff are the game's own employees on the game's own pay; what they teach with is their main skill.
2. **The Universities tab** in the Campus app lists the player's academies and, below them, the city's five other universities with their results and their place in the league. One academy not yet chartered shows each term of a charter, met or not: open for 14 days, 5 staff, 6 computer workstations with chairs, one of them left off the rota for the owner's desk (counted at the desk), a bachelor's degree or better held by the player, the fee in hand (600,000 at the start's prices). **Go to the desk** sets the destination marker on the academy. Nothing is started from the app.
3. **At the owner's desk in the academy** (the first free computer workstation, found by the desk sessions) the click opens the game's activity panel. **Found the university** has one step, the kind of university: Teaching (more places, steadier results), Research (grants of 12 a student a day and a better name's target, three points less teaching, a tenth fewer places) or Careers college (judged on four fifths of its fee, its graduates lift its district). The fee is paid when the sitting is whole and the first students join at once.
4. **Each term** (a third of the game's year) the **Term board** is due at the same desk: the focus, the marking (Strict takes six points off the results, Fair none, Generous adds six and risks an audit) and the dean's own lectures (none, one hour, two hours). The dean is the player: their Teaching points, half with no lectures and all with two hours in each term. Results day counts the lectures of the whole year (those sat at the term boards since the last results day, shared over its three terms), so a lecture in any term lifts the year's results, and they begin afresh after results day. Sitting the lectures teaches the player Teaching. A manager the player hands it to keeps the focus and marking the player set and does not lecture.
5. **Running it** in the tab: the fee a student a day (40 to 300 in steps of 10), the places offered (up to 800, never more than 18 to a member of staff; the tab shows the places offered beside the places open, which the focus changes and the staff's cap holds down) and scholarships (0 to 25 per cent of the places free; each point lifts the intake two and draws more applicants). Pay is not a lever: it is the game's. A lever at the end of its range, or places offered while the staff's cap already holds them, answers why and changes nothing (`UniversityRules.StopOf`); in the kit each lever is a line with its figure between its minus and plus, and such a step is greyed.
6. **Results day** (two thirds through the year): the mark, the council's verdict, the place in the league and Standing; a notice tells the player what Standing really took of the table's move (nothing while Standing is off, less at the day's most or the press's cap; the file keeps those figures, and the tab shows them), the City Ledger prints the table the next morning and the tab shows it. **Graduation day** is open at the desk for five days after it: Celebrate the graduates, Thank the faculty or Speak for the city. Skipped, results day's own effect stands.
7. **Money:** each day the paying students' fees (scholarships are free places) and, in research, the grants are booked to the academy's books (`reallife_transaction_university_fees` and `_grants`, takings in BizLines); the charter is capital at the academy. A chartered academy books no course fees of its own.

## The league: the city's other universities

Five more universities are run by the same rules and the same code, each a `UniFile` of its own whose place key is `#` and its number (`UniversityLeague.PlaceOf`). They are made from the catalogue at the first day's pass of a save and kept in the line after.

| | Run by | District | Places | Fee | Staff | Skill | Name | Focus and marking |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Hudson City University | the council | Midtown | 800 | 70 | 60 | 62 | 640 | teaching, fair |
| Meridian University | Meridian Schools | Midtown | 700 | 140 | 45 | 70 | 700 | teaching, fair |
| Calder University | Calder Learning | the Hamptons | 400 | 220 | 28 | 78 | 760 | research, fair |
| Northbridge Technical | Northbridge Academies | Lower Manhattan | 500 | 90 | 32 | 56 | 520 | careers, generous |
| Ashford Institute | Ashford Education Trust | Murray Hill | 450 | 120 | 30 | 62 | 480 | teaching, fair; chartered later |

- **The same market.** Every term the pool of students (the living population's, never fewer than 400) is shared by pull among every chartered university, the player's included, by `UniversityRules.Pull` (name squared, the fee against a fair 100, scholarships). A new academy chartered in the middle of a term draws its share beside the others'.
- **The same year.** The league is taught, marked, accredited, audited and ranked by the functions the player's universities use: the same results, the same 35% audit roll for generous marking, the same probation and withdrawal at a second poor year, and the same drift of the name. Northbridge Technical marks generously by its catalogue and so is audited now and then.
- **Each week the owner pulls the player's levers by the same steps** (`UniversityLeague.Policy`): the fee up with a waiting list over a tenth of the places and down while the places stand under 85% full; ten places more with a list over 15% of them and money, ten fewer while under 70% full (never under 100); scholarships up while the name is under 500 and down over 750; generous marking while the name is under 450 and fair again from 550 (Northbridge keeps its own); lecturers hired up to six a week to the ratio (15 students to one), the spare let go but one. Their staff are a count and a skill, abstract as the schools' teachers. Each day an account takes the profit: fees and grants less the lecturers at 320, a dean at 700, the students at 20 and the buildings' upkeep. Nothing here reads the player's things.
- **The council's money for universities** (Civic's grants lever, `UniversityBridges.Council`, read as the schools read it) moves Hudson City University's staff a point a week toward six points above or below their catalogue skill, and the council grants it 20 a student a day.
- **Ashford Institute is chartered by a trust** (`UniversityLeague.Foundable`, with `UniversityRules.CharterMet` as the player's terms are judged, fed its staff and its trust's money) on a term's first day from year 3, 4 or 5 (a hash of its number, the same on every machine), once the city's students fill at least 80% of the league's places. The design asked for 1.2 students to a place, which the league's own fees and places never reach (they settle at 85% to 100% full), so it is held to 80%. A university the council withdrew is chartered again two years later on the same terms, made afresh from the catalogue.
- **The rank.** On results day every university that runs is marked first and ranked afterwards, so a withdrawal never moves the places of those after it (`UniversityRules.RankOf`: the best results first, equals by place key). The player's file keeps its place and the league's size (`Rank`, `Rivals`).

## The paper

The City Ledger prints the universities' news the morning after (`UniversityLinks` chains `News.Extra` after the schools'; the pieces are worked out from the news the state keeps for a few days, so the same morning gives the same paper). Pieces: a charter given (the player's, or a trust's: Ashford Institute opening), the league table on results day (the lead of the front page), where the player's own university finished (first, between or last, each with two tellings; a first place leads), an audit that found grade inflation (the player's leads), a probation and a withdrawn charter. Lines that come each year have two or three tellings, picked by a seeded roll of the day and the place.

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
| League | five other universities (above); a lecturer's day 320, a dean 700, a student's day 20; the council's grant 20 a student a day; the council's money moves its staff 6 points at most |
| Pupils of the player's schools | every 25 pupils of a school the player owns lift the intake a point, up to 8 |
| Session | in a Going Public session the pool is 1,400 on every machine |

Standing on results day (district, customers, the press in tenths of a point of recognition): 75 and over +3, +2, +15; 65 to 74 +2, +1, +8; 50 to 64 +1, 0, +3; 35 to 49 nothing; under 35 -2, -2. A careers college adds one to the district from 50. Top of the league adds a point of the press and one in the district, last of four or more under 50 loses a point of customers (the league is the five others and the player's universities that were marked that day). No part passes the day's most of 8. The graduation address: Celebrate doubles the press, Thank the faculty adds 2 to the staff's opinion, Speak for the city doubles the district and adds a point of integrity. Only gains double. The cause is `FameCause.University` (31).

## With the rest of the mod

- **Schools:** the calendar (`SchoolRules.TermDays`, `ResultsDay`, the hash), the trusts and `SchoolsText.Owner`; the pupils of every school the player owns feed the intake (`UniversityBridges.Feeder`). The universities never name the schools' director: the wiring reads it.
- **Civic life:** the grants lever moves the council's university (`UniversityBridges.Council`).
- **The City Ledger:** the universities' pieces chained into `News.Extra` after the schools' (`UniversityLinks.Paper`).
- **Careers:** the Teaching points, the lectures that teach Teaching, the bachelor's degree check and the Campus app's tab (`UniversityLinks`).
- **Population:** the city's students (`CityPopulation.Students`) are the pool.
- **Fame:** results day and graduation day move Standing and the press by their own cause (`FameCause.University`); a fall in integrity is a scandal. The Standing page lists each move among its changes as "A university's results" (with the district for the neighbourhood), on both interfaces; nothing else of Fame changed.
- **Desk sessions:** the three kinds are in `SessionRegistry` while the universities run and taken out when they stop. They need Living population and Desk sessions, which is why the tab says which option to switch on when one is off. When the universities do not run for another reason (this save's line cannot be read, a fault switched them off for the session, the first second after a load) every surface says that reason (`UniversityDirector.WhyNot`), never "switch them on". The charter is an offer (`SessionDef.Offer`): the daily reminder and the desk's marker leave it out, and the academy that first meets its terms is told once a session by a notice.
- **Business moves:** a moved academy keeps its charter (`BusinessMoves`).

## Saves

One line, `reallife:universities` ("v=1^a:opened|last day^u:records"), and `reallife:universities_before_tests` while a test has changed something. The line is `v=1^a:opened|last day^u:records^l:records^n:news`. A record of the player's (`u`) is named by the academy's place key (street and number); the league's (`l`) by `#` and its number, always five (a missing or damaged one starts from the catalogue, a repeated one is passed over); the news (`n`) is day, kind, place and three figures, at most 24. Fields are appended at the end (a record's 29th is the integrity a results day moved, the 30th an account, the 31st and 32nd the place in the league and its size), every figure is bounded on reading, at most 24 records of the player's, a later version's line is read as far as this one knows it, a line it cannot read is kept as read and nothing moves. An old save has no line and loads unchanged; the league is made from the catalogue the first time the universities run in a save, and no line is made while they never have. A league record among the player's is passed over. `FameCause.University` 31 stays in the player's own Standing save; an older version clamps it.

## Going Public

- **Deterministic:** chance is FNV-1a over the year and the place (`SchoolRules.Hash`), no `Random`, no machine-local figure in anything shared. The league runs from its line, the catalogue and the day alone.
- **The league never reads the player's universities in a session** (`GoingPublic.InSession`): its students are shared among the league alone as if the player had none, its chartering looks at the league alone, and the pool is 1,400 whatever this machine's population says, so every machine has the same league; the player's universities draw their students against the league's pulls and take none from it. Out of a session the player's universities take their share from it.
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
| Universities: the league census | `Universities check (league)` |
| Universities: open Ashford Institute now | `Universities check (open)` |
| Universities: put everything back | `Universities check (back)` |

With Developer diagnostics on: `Universities check (day N)`, `(takings ...)`, `(charter)`, `(term board)` and `(graduation)` with PASS or the reason.

## Offline checks

EconomyCheck `UniversityChecks.cs` and `UniversityLeagueChecks.cs` (`--universities` alone, and in the whole run): the charter's terms one at a time, the student market in 300 shuffles, teaching held equal to the schools' formula, results bounded and monotone, the audit, the council, Standing at every edge, three years of days, the three sessions whole, the line, the sources and the texts; and the league: the catalogue, each lever of an owner's week, the market in and out of a session, six years of days (bounded, deterministic, ranked, one results day a year each), a session leaving the league unchanged whatever the player does, Ashford Institute's chartering and a withdrawn university's, the ranks, the line with its league and its news, the pupils who feed the intake, the paper's chain and its texts.

## Not verified without the game

Whether the academy's fit-out has six computer workstations with chairs and a free owner's desk (the desk sessions' own panel says what lacks); whether the game's employees of an academy read as faculty by their main skill; the live defaults of Living population and Desk sessions; the balance of the fee, the charter and the places a member of staff teaches, and how the league's fees and places settle over years in a real city; how the paper's pieces look on its page; the tab's look on both interfaces with a chip column and nine rows.

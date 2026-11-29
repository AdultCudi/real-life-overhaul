# Hiring professionals

## In a sentence

The player hires professionals for their businesses in Open Roles: ads on a jobs board, applicants screened, interviewed and made offers, a search firm briefed for senior people, and a search firm briefed from headquarters for a data centre's crew. The days a hire takes can be paid for: a search is rushed so its candidates come tomorrow, and a hire's notice is bought out so they start tomorrow.

A player asked for it: "pay an extra fee based on the number of days required to expedite the process" for staff found through headhunting firms.

## Where the code is

- Folder: [`Scripts/Tech/Hiring`](../../Assets/Mods/RealLifeOverhaul/Scripts/Tech/Hiring/) (the catalogue, the rules, the save line and the game side), the director's part in [`Scripts/Tech/TechDirector.Hiring.cs`](../../Assets/Mods/RealLifeOverhaul/Scripts/Tech/TechDirector.Hiring.cs), and the Open Roles app twice: in the game's frame (`Scripts/Tech/People/RolesApp.Hiring.cs`, `RolesApp.Crew.cs`) and on the RLO interface (`Scripts/Ui/Work/RolesLive.cs`, `RolesLive.People.cs`).
- Read first: `HiringCatalogue.cs` (every number), `HiringRules.cs` (every rule, game-free, run by EconomyCheck's `HiringChecks.cs`, `BuyoutChecks.cs` and `SearchRushChecks.cs`), then `TechDirector.Hiring.cs` (the state, the day, the player's calls) and `HiringGame.cs` (the file that touches the game).

## How the days of a search firm's hire go

| Step | Days | Where |
|---|---|---|
| The firm's search | 4 to 8 for a senior search, 2 to 4 for a data centre's crew, drawn when it is briefed and kept as the search's `Due` day | `StartSearch`, `StartCrewSearch` |
| The answer to an offer | the next day | `HiringRules.Offer`, `Answers` |
| The notice | for someone in work, 7 days and 5 more for each level (17 for a senior, 27 for a principal); someone out of work starts in 1 to 3 days | `HiringRules.NoticeFor`, `Answer` |
| The start | the first day after the notice, on the game's staff list or the mod's payroll | `TechDirector.Starts` |

Two of the waits can be paid for. The notice has been buyable since 0.63.0 (`HiringRules.BuyoutPrice`: the pay for the days saved by one and a half, from the hire's page once they have accepted). The firm's own search could not be shortened until the search rush.

## The search rush

- **What it does** (`HiringRules.Rush`, called from one place, `TechDirector.RushSearch`). A search that has brought no candidates and is due after tomorrow is brought forward to tomorrow, the soonest any search delivers, because the day's own run (`day >= Due`) has passed for today. The day's run then delivers it as it delivers any search; nothing else is changed, so there is no new field in the save.
- **The price** (`HiringRules.RushPrice`): `HiringCatalogue.SearchRushBp` (500, a twentieth) of the search's fee for each day saved. A senior engineer's search with a fee of 28,000 costs 1,400 for each day saved, 8,400 for six. A senior search has 3 to 7 days to save (15% to 35% of its fee again), a crew search 1 to 3 (5% to 15%). The same rule for both, in whole cents, held at the most a sum can be.
- **Who can** (`HiringRules.CanRush`). Only a search, only before its candidates are in, only with a day left to save, and never twice: once rushed it is due tomorrow. The reasons are texts of their own (`reallife_hire_rush_delivered`, `reallife_hire_rush_soon`).
- **Who pays** (`TechDirector.RushSearch`). The business the search is for pays the firm; for a crew search that is headquarters, as its retainer was, or the data centre if there is none now. The price is worked out again when the question is answered, never taken from the page, so a day that passed while the box was open saves a day less and costs less, never more. A business without the cash is refused whole, with the amount and the business named. The money is booked as `reallife_transaction_tech_recruitment_rush`, a recruiting cost among BizMan's lines (`BizLines.CostKeys`).
- **Asked before it is paid.** On a search's page in Open Roles, Search tab: a line with the price, the share, the day the candidates come and the day they were to, and the button **Rush the search**; it asks through the game's question box with the same figures. On the RLO interface the Search tab has a band **Rush a search**, a button for each search that can be rushed with the price on it, and the same question box. The Search tab and a new search's page also say what a rush is before the firm is briefed.
- **The option.** **Rush a search firm's search** (`tech_search_rush`, on), in the jobs board's section and needing it. Off: no line, button or band is shown and `RushRefusal` refuses; searches take their days.
- **The test.** Options, Test tools: **My oldest search can be rushed** puts the oldest search that has not delivered at least three days off, so that its page offers the rush, and writes a `Tech check (search rush test, ...)` line. Each rush writes `Tech check (search rush, ...)` under Developer diagnostics: the days saved, the price booked against the rule's, the day it now delivers against the day wanted.

## Rivals and the city

No rival or startup in the mod briefs a search firm. A rival's ad is a line of its own that fills by chance from the open market (`HiringRules.Day`), a startup short of people takes from the open market (`ExitPlaces.Hire`), and neither reaches a search firm's candidates, who are marked passive and are the player's alone (`HireOffers.Day`). So no rival waits on a search and there is nothing for a rival to rush. The one wait a rival has, the notice of a person it poaches from the player, it buys out by the rule the player buys out a notice by (`TechDirector.RivalBuyout`, `HiringRules.BuyoutPrice`), and it pays the player. If a rival is ever given a search, the rush is a rule of `HiringRules` and not of a page, so it can be given the same price; `SearchRushChecks.cs` holds the present state (the market's days never add a search of a rival's).

## Candidates of a search on the RLO interface

The interface's Applicants tab listed only the candidates of job ads, so with it on a search firm's three candidates were delivered and never shown, and neither a hire from a search nor the notice buy out could be reached. Now a search with candidates still in play is a row of the "Open roles" list (named like "Software engineer search"), and its candidates are the table's rows. A search sets no top pay, so their page shows the going rate in its place and the table leaves out the "asks less than the pay you set" line (`RolesLive.People.cs`, `SearchHasLive`).

## A raise for everyone on the Team page (`BulkRaiseRules`, `TechDirector.Raises.cs`)

- The Team tab of Open Roles shows, with nothing picked, a share to choose (3, 5, 8, 10, 15 or 20 per cent), what a raise of it for everyone shown comes to (how many it reaches, what they would cost a month in all and how much more
  than now) and **Raise everyone shown**, which asks first with the same figures. "Shown" is what the table shows under its two filters (old interface) or its search (kit, the listed people). Each raise is one raise of the rule of one
  (the 14 day rest, the cap of `WageRules`, the same morale and request settled), so anybody raised lately, on notice or at the top of the pay scale is left out and said so. One notice says what was given.
- The switch **Match rivals' offers automatically** is on the same page (a button on the kit). Checks: `--options4`.

## Roles changed together, and a firm's manager (`RoleMoveRules`, `FirmManagerRules`)

A player asked (25 Nov 2026) to change many people's roles at once, to be told which roles feed a game's design and polish, and to name a manager.

- **Move roles together** (Team tab, both interfaces; `RoleMoveRules.cs`, `TechDirector.RoleMoves.cs`). Under the raise for everyone: steppers for the role to move from, the role to move to and how many (the first place is all). It works on the people the table shows (its filters, the kit's search). The people who fit the new role best go first, by the scores they hold in the specialisms the two roles share (`RoleMoveRules.Fit`); of equal fit the newest hire, the id last, so every machine picks the same. The page says who goes, what the going rate for them does a month in all, what the new role does for a game, and who is left out and why. **Move them** asks first (`GameConfirm`), plans again, moves, and tells it in one notice (`reallife_roles_moved_all`).
- **It is the single change, many times.** A move is `TechDirector.Reassign`, the very steps a person's career page takes (`SetRole`): the role, the level kept inside the new role's, the person pinned. There is no fee, no retraining days and no skill reset today, so the bulk change has none: the pay stays, and what changes is the going rate for the role (`TalentRules.Going`, the formula the people are read with), which the page sums per person.
- **What it will not do.** A move is refused only where it would newly break something running (`RoleMovePlan.Why*`): the last engineer of a product being built, of a contract under way, the last designer of a branding contract, an open cloud's site reliability and DevOps staff, a hyperscaler's chief and staff-level infrastructure people. A firm already short is not made a reason to refuse. People on notice or a course, and people hired under a skill that cannot hold the role, are counted and left out.
- **A manager** (option **Managers for your tech firms**, `tech_manager`, on; under Professionals in the options; `FirmManagerRules.cs`, `TechDirector.Manager.cs`). On a person's Career page: **Name them the manager**, one for each firm. They keep their role, get a rise of 10% (one rise by the single raise's rule; none if raised lately) and give 30% of their own work to the team (`TalentRules.Output` with `Profile.Managing`). Their skill is their main skill blended with their Leadership score, plus 8 for a chief technology officer or an engineering manager. It sets the role moves a day (1 + skill/40, one more for a chief, at most 4), how much they take off a raise, when they see somebody wearing thin, and whether they judge an applicant by the true skill (from 60) or the CV's claim.
- **Four duties, each with a switch**, run each morning after the people's day (`ManagerDay`): balance the roles to up to six targets the player sets (the bulk change's plan and refusals, nobody pinned moved, nobody taken from a role at or under its target); replace people who resign, are poached or burn out (an ad, the best applicant, an offer, a counter taken within a tenth of the going rate; a lay-off or dismissal is not filled); agree routine raises at review up to 6% or the player's own "agree up to" limit, and match a small rival offer; flag people wearing thin and people with no hours for four daily runs. One notice tells the week every seven days, and says nothing in a quiet week. With the firm's assignment switch on, the support and sales moves are made in the manager's name.
- **Why people leave, and what the manager answers** (29 Nov 2026, a player: "my employees keep resigning even when I let my managers take over"). A rival's offer is always `TalentCatalogue.PoachPremiumBp` (15%) over the pay, and a routine raise's ceiling is 6%, so a manager with the raises duty on matched no offer and the person left after the three days to answer; the manager now matches an offer up to the sector's own premium or the player's limit when higher (`FirmManagerRules.OfferCeiling`). An ad that runs out with nobody taken on is a vacancy again while it is fresh. The people also resign by the game's own complaints (`EmployeeInstance.UpdateCurrentComplaintState`: low satisfaction, low skill, no task, unfulfilled demands), which only the player answers: a person's open complaint is read each day (`TalentGame.Gripe`, `Profile.Gripe`), counted for the manager's report, and one who is gone from the game's staff with one open, or with a notice of the sector's, is counted as having left for that reason. The week's notice and the manager's page say who left (resigned, for a rival, burnt out) and how many complaints are open, on both interfaces. The duty switches and the role pin say On or Off in words. An ad the manager cannot post says so on the page.
- **Where it shows.** The Team tab (a line a firm), the firm's page (a Manager fact), and the person's page. Ending the post keeps their role and their pay and gives their own work back.
- **The CTO.** A chief technology officer is the natural manager: the training bonus and the extra move a day. The way up's chief technology officer step and the hyperscaler's need for one are unchanged; the bulk change and the manager never take a hyperscaler's chief or staff away.
- **Save.** Part `g` of the people's line (`TalentStore`), written only when a firm has a manager and written after every older part, so an older save loads with none and an older version of the mod passes it over.
- **Checks.** `EconomyCheck --techstaff29` (`TechStaff29Checks.cs`): who goes first and in any order, the move changing nothing but the role, every refusal, each duty's rule, the balancing over 300 made-up firms, the save round trip with an old line and a damaged part, the option and its sources, the texts. Test: Options > Tests, **A tech firm's manager runs a week now**; with Developer diagnostics `Tech check (roles moved together, ...)` and `Tech check (manager, ...)` lines.

## Going Public

The hiring is the player's own: nothing is sent, and a rush is the player's own money at the player's own business (headquarters is found through `GoingPublic.Mine`). Nothing in it differs between machines: the price is a fixed share of a fee, with no roll.

## Cost

Nothing per frame. A rush is a click: one pass over the player's ads (twelve job ads and the searches, a few dozen records at most) when the Search tab is drawn, and one payment.

## Checks

`EconomyCheck --search-rush` (`SearchRushChecks.cs`, also in the full run): the price and its edges; which searches can be rushed; that a rush only ever brings a search forward, to tomorrow, by the days it saved, and never twice; that a rushed senior and crew search deliver by the day's own rules; that no rival or startup holds a search; the sources (one place decides, paid before the day moves, the question on every page, the kit's list of a search's candidates); the option, the money's key, the test, the Guide's figure and the texts; and, in all eleven languages, the names the texts send the reader to: the Guide's page on hiring bolds Open Roles' Jobs, Applicants and Search tabs, the Hire technicians button and the Infra tab as the language's own texts of them (and no other name), and the option's tip, the test's notice and What's new's sentence name Open Roles and its Search tab as the screen does (StandardCheck's RLO-TXT-013 reads the Guide's bold names in English only).

## Not seen in the game

Everything above is built and checked offline. Not seen in play: the line and button on a search's page, the question box, the band on the RLO interface and a search firm's candidates in its Applicants tab.
- The firm's manager on duty also answers the game's own rival offers to the firm's professionals, by the ceiling of the sector's own offers (`TechDirector.GameOfferDesk`), and a professional who asked for a raise and has an offer open has the offer answered first. The week says how many were lost to an offer and why. The sector's own approach is 2 per mille a day (one in about 500 days for a senior of average mood), 50 seniors giving about 0.7 offers a week; it was 6, which gave 2.1.

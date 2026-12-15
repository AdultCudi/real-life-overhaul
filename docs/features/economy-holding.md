# Economy: the holding company

## In a sentence

The **Group** app: a player with four businesses with a month of books, an HQ and its diploma puts them under one head office. The group pools their daily results in a ledger that covers a weak business, charges a head office that grows with the number of companies, and meets once a month in a board. Every paper is drafted in the app and signed at the owner's desk at the HQ.

## Where the code is

- Folder: [`Scripts/Economy/Holding`](../../Assets/Mods/RealLifeOverhaul/Scripts/Economy/Holding/) (`HoldingRules.cs`, `HoldingFile.cs`, `HoldingStore.cs`, `HoldingDirector*.cs`, `HoldingGame.cs`, `HoldingApp*.cs`), the kit's pages in [`Scripts/Ui/Ventures`](../../Assets/Mods/RealLifeOverhaul/Scripts/Ui/Ventures/) (`HoldingLive.cs`, `HoldingPages.cs`) and the wiring in [`Scripts/Wiring/Wiring.HoldingLinks.cs`](../../Assets/Mods/RealLifeOverhaul/Scripts/Wiring/Wiring.HoldingLinks.cs).
- Read first: `HoldingCatalogue.cs` (every number, with its unit and reason), then `HoldingRules.cs`.

## How it talks to other features

- It follows the credit side's second and the game's day event (`EconomyDirector.AfterDay`) like Brands. It has no Update.
- **The Company layer** asks `CompanyBridges.Covered`: a covered business raises no loss row in the Planner, and its manager's finance top-up is read one step higher (`PolicyCatalogue.CoveredStep`).
- **The tech sector** asks `TechBridges.GroupCover`: a funded firm's days of cash left count the group's cover, so a firm the pool stands behind is not offered the soft landing of a team sale (`ExitRules.Failing`, `ExitRules.Hire`).
- **The desk sessions** get two kinds while the group runs, "The paper in the tray" and "The board's monthly meeting", both held at the owner's desk at an HQ and never taken by a manager (`Wiring.HoldingLinks.cs`).
- **Business pressure's mood move** (`BusinessGame.Mood`) lifts the staff after a town hall or a written note.
- **The Planner** gets rows for a paper in the tray, a board that is due, a strained group, a lost seat and an unpaid head office.
- **The moving company**: `BusinessMoves` follows a business that moves into the group's records.
- Other features add what the group may do through `HoldingBridges.Targets` (rows on the Deals tab), `Draft`, `Sign` and `Requote`, and by taking a draft kind from `HoldingCatalogue.ExtraKind` up.
- It stands down in a Going Public session: no paper is drafted or signed, nothing is covered, no cost is charged and the days are not counted.

Option "Holding company", id `economy_holding`, under Running a business, on by default.

## What it does

- **The requirements** (`HoldingRules.Unlock`): four open businesses of the player's, the HQ not among them, each with 30 days of statements, taking 120,000 together over those days (at the start's prices); an open HQ with two workstations that have chairs; the game's HQ diploma; no question of the investors' board open and no tax return late; not a shared game.
- **The incorporation** costs 20,000, paid at the signing and booked as a deductible cost at the HQ. The paper is drafted on the Overview tab, its quote stands 14 days, and a price that has moved by more than 10 per cent is made again at the desk.
- **The pool** is a ledger and no cash: each morning the pooled businesses' profit of the day before (the game's own statement) goes into a ring of 30 days. The game has one wallet and one tax pool, so nothing ever moves between businesses. While the ledger stands over zero and the group is not strained a pooled business is covered. A switch in or out is made the next morning and starts a rest of 30 days.
- **The head office** costs 40 a day for each company, up to six companies; each company beyond adds a tenth to every company's cost, at most double. A further member of a merged company costs 40 per cent of a company.
- **Strain**: 14 days with the ledger under zero, or 7 days with the head office unpaid. A strained group costs half as much again, covers nobody, captures a tenth less and signs no deal. It ends after 7 days at zero or more.
- **Capture** is the share of every synergy the group keeps: 100 per cent less the span (3 per cent for each company beyond six), a culture clash and strain, plus or minus the board's course, between 40 and 110 per cent.
- **The board** meets every 30 days at the owner's desk once there are two companies: the course (integrate, steady or trim) and what the staff are told (town hall, note, nothing). A board not held in 45 days counts as steady with nothing said.
- **The seat**: if the HQ is closed, sold or moved over, the group has 30 days to draft a free new seat at another HQ, or it is dissolved with no cost.
- **Drafts**: one slot (`HoldingDraft`). Kinds 1 to 6 are the group's own (incorporate, merge, demerge, buy a business, buy a startup, reseat); a feature outside the group adds its own from `HoldingCatalogue.ExtraKind`.

```
Economy/Holding/        the first six are game-free and compiled by EconomyCheck
  HoldingCatalogue      every number, with its unit and reason; the enums that are saved
  HoldingFile           the group, its companies, businesses, draft, ring, held startups and log
  HoldingRules          requirements, joining, the pool, cover, strain, the head office, capture, the board, the seat, the draft
  HoldingStore          the save's line
  HoldingFacts          what the pages show, filled by the director
  HoldingView           what the pages say, once for both interfaces
  HoldingBridges        what the group asks of the rest of the mod
  HoldingGame           the only file that touches the game: the businesses and their statements, the HQs, the money, the notices
  HoldingDirector       the timer, the day, the draft and its signing, the board, the actions, the tests
  HoldingApp            the old interface's pages
Ui/Ventures/Holding*    the kit's pages
```

## Save

`reallife:economy_holding`, version 1, one line: `v=1^h:...^s:...^e:...^d:...^p:...^k:...^l:...` (the header, the businesses, the companies, the draft, the ring, the held startups, the log). New fields are appended to the end of a record and a part with a letter this reader does not know is skipped. `reallife:economy_holding_before_tests` holds the line as it was before the test tools changed it.

## Tests

Options, Tests: make the group now, draft the incorporation now, run a day of the pool, run fourteen days of loss, hold the board now, put the group back, and open the Group app on the kit. `EconomyCheck --holding` holds the rules, the save and the texts.

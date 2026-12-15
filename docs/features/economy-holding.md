# Economy: the holding company

## In a sentence

The **Group** app: a player with four businesses with a month of books, an HQ and its diploma puts them under one head office. The group pools their daily results in a ledger that covers a weak business, charges a head office that grows with the number of companies, and meets once a month in a board. Two companies can be merged into one and split again, and businesses that are linked save on hosting, supply, promotion, insurance and licences. Every paper is drafted in the app and signed at the owner's desk at the HQ.

## Where the code is

- Folder: [`Scripts/Economy/Holding`](../../Assets/Mods/RealLifeOverhaul/Scripts/Economy/Holding/) (`HoldingRules.cs`, `HoldingFile.cs`, `HoldingStore.cs`, `HoldingDirector*.cs`, `HoldingGame.cs`, `HoldingApp*.cs`), the kit's pages in [`Scripts/Ui/Ventures`](../../Assets/Mods/RealLifeOverhaul/Scripts/Ui/Ventures/) (`HoldingLive.cs`, `HoldingPages.cs`) and the wiring in [`Scripts/Wiring/Wiring.HoldingLinks.cs`](../../Assets/Mods/RealLifeOverhaul/Scripts/Wiring/Wiring.HoldingLinks.cs).
- Read first: `HoldingCatalogue.cs` (every number, with its unit and reason), then `HoldingRules.cs`.

## How it talks to other features

- It follows the credit side's second and the game's day event (`EconomyDirector.AfterDay`) like Brands. It has no Update.
- **The Company layer** asks `CompanyBridges.Covered`: a covered business raises no loss row in the Planner, and its manager's finance top-up is read one step higher (`PolicyCatalogue.CoveredStep`). It also asks `CompanyBridges.LinkShare` (the cross-promotion: `CompanyDirector.Halo` adds a share of a linked campaign's percent in the same district to a business's footfall), `CompanyBridges.CoverCut` (a merged company's premiums, in `CoverRules.Premium`'s `groupCut`) and `CompanyBridges.LicenceLead` (`CompanyDirector.LicenceFeeFor`: a renewal is free while the company's first business holds a valid licence of that kind).
- **The suppliers** ask `SupplierBridges.GroupShare` through `ISupplierWorld.GroupShare`: `SupplierEngine.GroupValue` adds the market value of the same supplier's running contracts at linked businesses to a quote's value for the volume tiers, by the capture.
- **The tech sector** asks `TechBridges.GroupCover`: a funded firm's days of cash left count the group's cover, so a firm the pool stands behind is not offered the soft landing of a team sale (`ExitRules.Failing`, `ExitRules.Hire`). It asks `TechBridges.GroupHosting` too: `TechDirector.HostingRate(place)` takes the group's link off a firm's hosting while the player's own cloud is up, never to under 45% of the list price. A firm with outside investors (`TechDirector.HasInvestors`) is never merged.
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
- **A merger** (`HoldingRules.Merge`) is organisational: two companies of the group become one, at most four businesses in all. The buildings, the staff, the stock and the names stay where they are; the books, the head office, the purchasing and the cover are one. It needs both companies in the pool for 30 days, neither resting, the group seated and not strained, and no tech firm with outside investors. The fee is 3 per cent of the two companies' value (60 days of profit, never under 15,000) and the integration a further 2 per cent paid over 60 days at the HQ, both deductible. The merged company's first business keeps the company and its name; a further member costs the head office 40 per cent of a company. A company that has merged waits 30 days before it merges again.
- **The clash** (`HoldingRules.ClashStep`): every employee of both companies loses 3 mood points for each step of culture distance at the signing and 2 on each of the next four Mondays, through `BusinessGame.Mood`. Retail, food and leisure are one step apart and every other pair two. A town hall at the signing halves it; at the board a town hall in force halves a Monday and a written note takes a quarter off. While it runs the capture falls 10 per cent for each step, at most 20.
- **A demerger** (`HoldingRules.Demerge`) splits a merged company 30 days or more after its merger: 5 per cent of its value (never under 25,000), not refunded. Each business comes back as a company of its own, out of the pool and resting 90 days from any merger or purchase (`HoldingRules.RestLeft` is the number stage B asks), and its staff lose half a merger's signing clash once.
- **The synergies**, each between linked businesses (both in the pool, or members of one company) and multiplied by the capture, together never more than 6 per cent of the linked businesses' takings (`HoldingRules.Benefit`): *cloud hosting* (a linked tech firm of the player's own cloud pays 10 points less than the 65 per cent its firms already pay at full capture, never under 45), *pooled purchasing* (see above), *cross-promotion* (a campaign gives the linked businesses of its district 5 per cent of its percent) and *group cover and licences* (a merged company's premiums fall 8 per cent for each further business, at most a quarter, and the first business's valid licence stands for the others' renewals). The data centres are warehouses and no subsidiaries, so the cloud counts as the player's own: a tech firm is linked when it has a link to another business. The Synergies tab shows each synergy, what it does now and what it has saved since the game was loaded (counted, never saved).
- **Drafts**: one slot (`HoldingDraft`). Kinds 1 to 6 are the group's own (incorporate, merge, demerge, buy a business, buy a startup, reseat); a feature outside the group adds its own from `HoldingCatalogue.ExtraKind`.

```
Economy/Holding/        the first six are game-free and compiled by EconomyCheck
  HoldingCatalogue      every number, with its unit and reason; the enums that are saved
  HoldingFile           the group, its companies, businesses, draft, ring, held startups and log
  HoldingRules          requirements, joining, the pool, cover, strain, the head office, capture, the board, the seat, the draft
  HoldingRules.Deals    mergers, demergers, the clash, the integration, the synergies and their cap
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

Options, Tests: make the group now, draft the incorporation now, run a day of the pool, run fourteen days of loss, hold the board now, merge the first two companies now, split the first merged company now, put the group back, and open the Group app on the kit. `EconomyCheck --holding` holds the rules, the mergers, the clash, the synergies, the cap, the save and the texts.

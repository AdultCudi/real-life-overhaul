# A seat on a rival tycoon's board

## In a sentence

A player who holds at least a twentieth of a rival tycoon's holding for a week can take a seat on its board, with one click on the tycoon's page in the Finance app: while the seat is kept that tycoon starts no new move against the player, and every move of theirs against the player that is announced or running ends the day the seat is taken.

A player asked whether a big enough stake in a rival on the rich list could make that rival unable to act against them.

## Who it is for

The three tycoons (Space Karen, Bald Luthor, The Zucc), each with a holding on the player's stock market. They are the only rivals on the rich list that act against the player: the six old fortunes never move, and the game's own nineteen rivals have no company to buy a stake in. Business pressure's anonymous rivals and the tech sector's competition are market competition and stay as they are.

## The rule (`Scripts/Rivals/RivalRules.Board.cs`, game-free)

- **The stake.** At least `RivalCatalogue.BoardBp` (500, a twentieth) of the holding's shares, the market's own first disclosure step (`ExtrasCatalogue.DiscloseStepBp`), so it is the figure the market already tells. It is under the smallest cap of one holder (a tenth) and under the float (a quarter), so it can be had at every setting of the holding option. Only the player's own shares count, as on the page's "Your shares" row.
- **The week.** The stake must have stood at or over the least on each rivals' day for `BoardWaitDays` (7). `BoardSince` is the first day of the run, and a day under it ends the run. A stake bought and sold within the week buys nothing. The seat can be asked a week after the run began (`BoardClaimable`).
- **Asking.** The player asks for the seat on the tycoon's page, in the game's own question (`GameConfirm`), and it costs nothing: the stake is the price (capital, spread, impact and the price risk). A notice says when it can be asked (`BoardEvent.Ready`, once).
- **What it does while held.**
  1. `RivalRules.Announce` skips a seated tycoon (`Seated`): the draw falls on the others, and with all three seated nothing is announced and the next day is asked again. The draw itself is the file's seed, so it is the same on every machine.
  2. `TakeBoard` ends every announced or running move of that tycoon that is aimed at the player (`RivalCatalogue.Hostile`: the nine kinds, not the loan and not the block of shares), as an Outbid ends one. The features read running moves from the file as they write, so the premium on buildings, the rent rise, the business near the player's, the price war and the lobbying stop at once; `Released` writes the customers and the buildings' prices again.
- **What it leaves.** A claim already in court, a block of the player's company the tycoon already holds, a bid already standing and an offer already in an employee's chat belong to other features and run on. The tycoon's own growth, loans, share buying, land and price on the market are not touched. The other tycoons are not stopped.
- **Losing it.** On a rivals' day with the stake under the least, with the holding off the market, or with the option off, the seat is lost. Losing it by selling closes the board to the player for `BoardRestDays` (30): no seat before then, and a stake held all through the rest opens the seat the day the rest is over. A takeover (`Defeat`) takes the seat with the tycoon. With the option off or the holding off the market the seat is dropped with no rest.

## The player's hands

1. Finance app, Rivals and the rich list, a tycoon's page (the old interface and the RLO interface). The page shows "Your shares in" the holding with a button to open it in the Stocks app.
2. The player buys in the **Stocks** app, with orders or the block trade.
3. The **Board seat** row on the page says where they stand: what they hold against what a seat needs, the day the seat can be asked, that they sit on the board, or the day the board opens again (`RivalText.BoardLine`, one function for both interfaces).
4. When it can be asked, a notice comes with the page as its action, and the answer **Take a seat on the board** is on the page, the sixth after the five counters. Its question says what it ends and what it does not.
5. A notice says how many moves were called off, and the City Ledger prints a piece the next morning in the tycoon's own quip (`RivalDirector.Paper`).
6. If the player sells under the least, the next rivals' day says the seat is gone and for how long the board is shut.

## The code

- `RivalCatalogue.cs`: `RivalCounter.Board = 5` (`Count` 6, a number the save keeps), the six-entry tables, `BoardBp`, `BoardWaitDays`, `BoardRestDays`, `Hostile`.
- `RivalModel.cs`: `Tycoon.BoardSince`, `BoardDay`, `BoardRestUntil`, `Seated`; `RivalWorld.Board` (the option).
- `RivalRules.Board.cs`: `BoardWatch` (once a rivals' day for each tycoon), `BoardWhy`, `BoardClaimable`, `BoardOpenDay`, `BoardLose`, `TakeBoard`, `Seated`. `RivalRules.Moves.cs` (`Announce`), `RivalRules.cs` (`RivalWhy` four new reasons, `Resume`), `RivalRules.Counters.cs` (`Defeat`).
- `RivalDirector.Board.cs`: `BoardPass` (after the holdings are read, before the rules, from `PlayDay`), `BoardQuote`, `BoardLine`, `TakeBoard`. `RivalDirector.Counters.cs` takes the seat before any money is asked for. No game member is new: the shares come through `RivalBridges.Holding`.
- `RivalPage.cs` (old interface) and `Ui/Money/FinanceLive.Rivals.cs` (the kit): the row and the answer. `RivalText.cs`: the texts' tables and `BoardLine`.
- The option `rivals_board` ("Board seat for a big stake in a rival", on) in `Core/Settings.cs`, the options page, `Meta/OptionsTree.cs` and the Guide's list in `RivalGuide.cs`. Off: no seat can be asked, one held is dropped, the page shows neither the row nor the answer, and the rivals behave as before.

## Save

The tycoon's line `T` of the `reallife:rivals` entry gets three fields at its end (`BoardSince`, `BoardDay`, `BoardRestUntil`) and its counter days a sixth number; a counter note of kind 5 is kept in the `C` lines. The version stays 1: a line from before loads with no seat, and an older version skips what it does not know (a counter of kind 5 is dropped by it). `Resume` moves the three dates on after days when nothing was played.

## Going Public

The rivals rest in a session (`_resting`): `PlayDay` does not run and `BoardQuote` answers "out", so no seat is asked, kept or lost there. Nothing new is sent, nothing of another player's is touched, and the draw is the seed's.

## Cost

Nothing per frame. Once a rivals' day: three reads of the market's holdings and a few comparisons (`BoardPass`, inside the director's one second timer). On a click, one read and a walk over the moves kept. The rows are written when a page opens.

## Checks and tests

`EconomyCheck --rivals-board` (also in `--rivals` and the full run, `RivalBoardChecks.cs`): the figures and their tie to the disclosure step, the run of days and its edges, four hundred days of draws with one seat, with all three and with the option off, what taking the seat ends and leaves, loss and rest, the save's line (an old one, a later one, a skipped stretch), a day's watch in time, the texts and the wiring in the sources. In Options > Tests: "take a seat on a rival's board (no shares needed)" and "lose the board seat"; "put the rivals back" restores the file. With Developer diagnostics on, each day with a run or a seat writes a "Rivals check (board seat ...)" line.

## Not built

Nothing is built for the tycoons against each other: every move is aimed at the player, so a seat of one in another's holding would change nothing in play. A tycoon who has a stake in the player's own company (the Stake move) is not given a seat for it: the stake is the attack.

# Economy: cash on you

## In a sentence

With the option on, part of the player's account is cash that they carry: street stalls, chess and fishing take only that, thieves can take only that, and the Banks and Finance apps show the account in its parts. The game's one wallet is never moved.

## Where the code is

- Folder: [`Scripts/Economy/Pocket`](../../Assets/Mods/RealLifeOverhaul/Scripts/Economy/Pocket/) (namespace `RealLifeOverhaul.Economy`).
- Rules, game-free: `PocketRules.cs`, `PocketCatalogue.cs` (every figure with its reason), `PocketKeys.cs` (the table of booking keys), `PocketState.cs`, `PocketStore.cs` (the save's line) and `Pocket.cs` (the facade every caller asks).
- The game's side: `PocketGame.cs` (the wallet and the day, read only; the notices) and `PocketDirector.cs` with `PocketDirector.Tests.cs` (the state of the save in play, the first filling, the once a second settle, the tests).
- Wiring: `Scripts/Wiring/Wiring.PocketLinks.cs` hands the pocket the investors' floor (`TechDirector.FloorNow`, as `GivingLinks` does).
- The hook: `Economy/BizBooks.cs`. `Book` asks `Pocket.Enter` before the one `GameManager.ChangeMoneySafe` and `Pocket.Leave` after it; the old body is `Send`, which keeps the literal call.
- The pages: `Economy/Banking/BankApps/BankApp.cs` and `Economy/Finance/FinanceApp.Overview.cs` (old interface), `Ui/Money/BanksBuild.cs`, `BanksLive.cs`, `FinanceFace.Overview.cs`, `FinanceLive.Overview.cs` (kit).
- Option: Money > Cash and ATMs (`economy_pocket`), off by default, on from the Realistic preset and in Hardcore. It needs the economy.
- Checks: `EconomyCheck --pocket` (`PocketChecks.cs`), part of the whole EconomyCheck run.

## Why it is a marked part and not a second wallet

The game has one number, `GameInstance.Money`. The game reads it in dozens of places and writes it through `ChangeMoneySafe` from a hundred, and Going Public writes it directly when a player rejoins or a company wallet merges. A second ledger held by the mod would duplicate or lose money on a rejoin, fail every game purchase while the account is rich, and vanish with the mod. So nothing is ever moved out of the wallet. The mod keeps one whole number, the pocket, and the pocket the player really has is

`Effective = min(stored, max(0, wallet - held for investors))`

read whenever it is asked. A fall of the wallet (rent, a rejoin, a merged wallet) lowers the pocket for good (`Pocket.Settle` writes the lowered figure back), and a rise never grows it back. The top bar always shows the whole wallet.

## What it changes

| Thing | With the option on |
|---|---|
| Coffee cart, street snack, chess stake, fishing bait | Cash only. Short of the price, the seller refuses and one notice says so (at most one in five real seconds). |
| Bus fare, drinks, an outing's round | The pocket pays what it holds and the account the rest. Never refused. |
| A busker's or vendor's takings, a chess win, a catch, found money, money got back from a thief, cash drawn on a card | The wallet gets it as always and the pocket grows by the same sum. |
| A mugger or pickpocket | Takes a share of the pocket only: three times the old share, never over 60 percent of it, within the same least and most. With less than the scene's gate on you nobody tries. |
| Everything else (the game's tills, rent, furniture, bills, a break-in, a scam call, fines, bail, the courts) | Paid from the account as always. `Crime.Cash` is still the whole account for them; the scenes' gates read `Crime.Carried`. |

Numbers (at the start's prices, scaled by `Prices.At`): start pocket 80 (never over what the account is free to give), 12 movements kept. The figures a cash machine uses (the day's limit of 500, the least of 10, the buttons 50 and 200, the fee of 3 at another bank's machine) are in `PocketCatalogue` and the rules for them in `PocketRules.Withdraw` and `Deposit`; the first stage builds no machine, and the test entries move cash with the same rules.

## The key table

`PocketKeys` lists each booking key and what it means to the pocket: `Only`, `First`, `In`, or nothing. A key that is not listed behaves as it always did. EconomyCheck proves every key is a text of the mod with its label, is booked through `BizBooks.Book` in the sources and is in one kind only. A new street spend that should be cash is given a kind there.

## Where it shows

- Banks app, Accounts tab, house bank, both interfaces: Your account, Cash on you, Free in the account, Held for your investors (only when over nothing), and a list of the last six cash movements (cash drawn on a card, taken by a thief).
- Finance app, Overview, both interfaces: the same three lines beside Cash.
- With the option off, neither app shows any of it and the old line "Your cash is held here." is back.

## Save data

Key `reallife:pocket`, version 1: `v=1^c=pocket|day|takenToday|seeded|told^m=day|kind|amount` (up to twelve `m` records, newest last). New fields go at the end of `c`; a missing field reads as nothing; an unreadable line is kept as it was (`SaveLines.Unreadable`). A save with no line starts unseeded and is given its first pocket the first time the layer is on. With the option off the line is kept and not read. Nothing else is saved.

## Per frame

`PocketDirector.Update` is one time comparison; once a second it settles the pocket against the wallet (a field read and a comparison). The hook costs one bool with the layer off, and one dictionary look-up with it on, per payment. Nothing is allocated per frame.

## Going Public

The pocket is the player's own save line and never goes over the network. The wallet is never moved by it, so Going Public's direct writes on a rejoin or in a merged wallet cannot disagree with it: the clamp absorbs them. Nothing of another player's is read or changed.

## Rivals and the city's people

They have no pocket. The game keeps no wallet for them and the mod's rivals and households keep abstract pools, so cash against account would change nothing for them.

## Tests

Options > Tests: Put 200 in my pocket, Empty my pocket, Rob my pocket now (the same function the scenes call), Check cash against the account. With Developer diagnostics on, each event writes one `Pocket check (...)` line with PASS or the reason.

## Merging with the beta

The beta's armed hold-ups and home invasions take from `Crime.Cash`; on the beta they should read `Crime.Carried` and call `Crime.Rob(..., carried: true)` for a thief who takes what a person carries. Black money can put cash into the pocket through a booking key listed `In`.

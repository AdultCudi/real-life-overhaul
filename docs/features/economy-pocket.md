# Economy: cash on you and the cash machines

## In a sentence

With the option on, part of the player's account is cash that they carry: street stalls, chess and fishing take only that, thieves can take only that, and a cash machine beside every bank's door takes cash out of the account into the pocket and puts it back. The Banks and Finance apps show the account in its parts. The game's one wallet is never moved.

## Where the code is

- Folder: [`Scripts/Economy/Pocket`](../../Assets/Mods/RealLifeOverhaul/Scripts/Economy/Pocket/) (namespace `RealLifeOverhaul.Economy`).
- Rules, game-free: `PocketRules.cs`, `PocketCatalogue.cs` (every figure with its reason), `PocketKeys.cs` (the table of booking keys), `PocketState.cs`, `PocketStore.cs` (the save's line) and `Pocket.cs` (the facade every caller asks).
- The game's side: `PocketGame.cs` (the wallet and the day, read only; the notices) and `PocketDirector.cs` with `PocketDirector.Tests.cs` (the state of the save in play, the first filling, the once a second settle, the tests).
- The machines: `Scripts/Economy/Pocket/Atm`: `AtmRules.cs` (the pure side and every figure of a machine, `AtmCatalogue`), `AtmPoints.cs` (where the machines stand, read from the city's list and put up near the player), `AtmDialog.cs` (the game's dialogue panel at a machine). `PocketDirector.Machines.cs` is the director's half that looks after them (the panel, the mark, the gate), and `CityLife/Activities/AtmActivity.cs` is the people who stand at them.
- Wiring: `Scripts/Wiring/Wiring.PocketLinks.cs` hands the pocket the investors' floor (`TechDirector.FloorNow`, as `GivingLinks` does), the interact-key arbiter (`JobDirector.AtmKey`) and the machine finder of the city's life (`AtmActivity.Machine`).
- The hook: `Economy/BizBooks.cs`. `Book` asks `Pocket.Enter` before the one `GameManager.ChangeMoneySafe` and `Pocket.Leave` after it; the old body is `Send`, which keeps the literal call.
- The pages: `Economy/Banking/BankApps/BankApp.cs` and `Economy/Finance/FinanceApp.Overview.cs` (old interface), `Ui/Money/BanksBuild.cs`, `BanksLive.cs`, `FinanceFace.Overview.cs`, `FinanceLive.Overview.cs` (kit).
- Option: Money > Cash and ATMs (`economy_pocket`), off by default, on from the Realistic preset and in Hardcore. It needs the economy.
- The prop: `atm` in the second bundle (`PropAssets/models/atm`, 290 triangles, the glow material so its screen reads at night). While the bundle lacks it a plain shape of the same size stands in (`Jobs/JobProps.cs`).
- Checks: `EconomyCheck --pocket` (`PocketChecks.cs` and `AtmChecks.cs`), part of the whole EconomyCheck run; `CullCheck` holds the machines' cull kind.

## Why it is a marked part and not a second wallet

The game has one number, `GameInstance.Money`. The game reads it in dozens of places and writes it through `ChangeMoneySafe` from a hundred, and Going Public writes it directly when a player rejoins or a company wallet merges. A second ledger held by the mod would duplicate or lose money on a rejoin, fail every game purchase while the account is rich, and vanish with the mod. So nothing is ever moved out of the wallet. The mod keeps one whole number, the pocket, and the pocket the player really has is

`Effective = min(stored, max(0, wallet - held for investors))`

read whenever it is asked. A fall of the wallet (rent, a rejoin, a merged wallet) lowers the pocket for good (`Pocket.Settle` writes the lowered figure back), and a rise never grows it back. The top bar always shows the whole wallet.

## What it changes

| Thing | With the option on |
|---|---|
| Coffee cart, street snack, chess stake, fishing bait | Cash only. Short of the price, the seller refuses and a notice says what is short and where the nearest machine is. Every refused press says it, and a booking that is tried again and again says it at most once in five real seconds. |
| Bus fare, drinks, an outing's round, a gift, money for somebody's time, money for a quiet night | The pocket pays what it holds and the account the rest. Never refused. |
| A busker's or vendor's takings, a chess win, a catch, found money, money got back from a thief, cash drawn on a card | The wallet gets it as always and the pocket grows by the same sum. |
| A mugger or pickpocket | Takes a share of the pocket only: three times the old share, never over 60 percent of it, within the same least and most. With less than the scene's gate on you nobody tries. |
| Everything else (the game's tills, rent, furniture, bills, a break-in, a scam call, fines, bail, the courts) | Paid from the account as always. `Crime.Cash` is still the whole account for them; the scenes' gates read `Crime.Carried`. |

Numbers (at the start's prices, scaled by `Prices.At`): start pocket 80 (never over what the account is free to give), 12 movements kept. The figures a cash machine uses are in `PocketCatalogue` (the day's limit of 500, the least of 10, the buttons 50 and 200, the fee of 3 at another bank's machine) and `AtmCatalogue` (reach, placement, retries, the walkers' pause); the rules for a request are `PocketRules.Withdraw` and `Deposit`.

## The key table

`PocketKeys` lists each booking key and what it means to the pocket: `Only`, `First`, `In`, or nothing. A key that is not listed behaves as it always did. EconomyCheck proves every key is a text of the mod with its label, is booked through `BizBooks.Book` in the sources and is in one kind only. A new street spend that should be cash is given a kind there.

## Where it shows

- Banks app, Accounts tab, house bank, both interfaces: Your account, Cash on you, Free in the account, Held for your investors (only when over nothing), and a list of the last six cash movements (cash drawn on a card, taken by a thief).
- Finance app, Overview, both interfaces: the same three lines beside Cash.
- With the option off, neither app shows any of it and the old line "Your cash is held here." is back.

## The cash machines

**Where.** One machine beside the door of every bank building of the city (a building whose special service settings are a `BankSettings`), against the wall on the pavement, three metres along the wall from the door, on the other side of it where that place is taken, then a step further along the same wall (`AtmCatalogue.Along`, eight metres at most: people who stand outside a shop all day took both near places, and no machine came), and facing the street (the search's first ray is turned square to the wall, `CitySpots.WallBearing`, so the place is the same each time). The city's list is read once a city load, a hundred and fifty buildings a second, whatever the player is doing; the machines stand in the city's list order, so every machine of a Going Public session stands at the same doors. A machine is put up when the player is within 120 m of its bank, where the street is in play. A bank whose frontage is blocked (a parked car, people) is asked again every ten seconds, then every minute after six tries. A machine is made solid to everyone on foot while the player is near it (`SolidFootprint`) and is drawn to the far band only (`CullRules.Kind.Atm`). With the option off the machines come down.

**The gate.** The layer needs at least one bank in the city that has a machine standing or has not been given up on (`AtmRules.Usable`). A bank is given up on when its frontage was asked for a machine six times and none stands (`AtmRules.GivenUp`), so a city whose banks all have blocked walls is not left with cash nobody can refill; the machines are still asked for, slowly, and the layer comes on as soon as one stands. A city whose list holds no bank, or a fault of the machines, leaves `PocketGame.On` false (`PocketDirector.MachinesOk`), so a player is never left with cash they cannot refill: the layer answers as the game does without it. While the list is still being read it is on.

**Using one.** Within 1.5 m of a machine, once a second, the game's own panel (`GameUi.WorldPanel`) shows the bank's name, "Cash machine" and what is on the player, with one button on the game's interact key. The key opens the game's dialogue panel face to face (a dialogue type of the mod's own, `reallife_atm_calldialogtype`, with the machine's name as its header, as the car park's pay machine does):

| Page | What it says and does |
|---|---|
| Main | The bank's name in one of four seeded greetings, what is on you, what is free in the account, what is held for investors (only when over nothing) and what is left to take today. Withdraw, Deposit, Leave. |
| Withdraw | The least, what is left today and, at a bank that is not the player's, the fee. Take 50, or a bigger sum: Take 200, Other amount (the game's text box over the panel), Back. |
| Taken | One of four seeded lines: the sum, the fee and what is on you now. Another, Leave. |
| Deposit | Put in all that is on you, or Other amount, or Back. Nothing on you says so. |
| Put in | One of four seeded lines. Another, Leave. |
| Refusals | Each in its own words: under the least, over the day (with the room that is left), money held for investors, an account that has not got it. Back, Leave. |

**The rules.** A withdrawal is judged by `PocketRules.Withdraw`: under 10 is refused, over 500 in a game day is refused with the room left, a sum the account has not got (counting what is already carried as gone from it, and the fee) is refused, and money held for investors is never given. When it is given, `Pocket.Withdraw` books the fee from the account (`reallife_transaction_atm_fee`, no address, through `BizBooks.Book`) and only then moves the pocket: a fee the account cannot pay refuses the request with nothing changed. The house bank (`BankTerms.House`, and its branches, which share its settings) charges nothing; any other bank charges 3. With no house bank known nobody is charged. A deposit moves the pocket back, never more than is in it. The wallet is not moved by the sum either way, which is why Going Public's direct writes cannot disagree with it.

**Finding one.** The Banks app's Accounts page has **Show the nearest cash machine** on both interfaces: it puts a mark on the game's destination guider at the nearest bank's machine (or its door while the machine is not up yet) and says whose it is; the mark goes when the player arrives or after four minutes. A stall that refuses a short player names the nearest bank (`reallife_pocket_short_at`). A passer-by asked for an ATM already points to the nearest bank (`Street`).

**People at the machines.** `AtmActivity` is an entry of the city's life (family Everyday, weight 8, 8:00 to 22:00): somebody walks in from out of view to the nearest standing machine within 40 m of the site, stands at it for 8 to 14 seconds (the `queue_wait` clip, the pause a seeded roll of the hour and the place) and walks off; now and then a second waits a pace behind and steps up as the first leaves. The machine is found through `AtmActivity.Machine`, set by the wiring; the entry is dealt only while a machine stands within reach of the street the player is in (`CityEntry.Suits`, `AtmActivity.Possible`), so with the option off the street's deals are the game's own. Rivals and the city's people have no pocket, so this is all they do at a machine.

## Save data

Key `reallife:pocket`, version 1: `v=1^c=pocket|day|takenToday|seeded|told^m=day|kind|amount` (up to twelve `m` records, newest last). New fields go at the end of `c`; a missing field reads as nothing; an unreadable line is kept as it was (`SaveLines.Unreadable`). A save with no line starts unseeded and is given its first pocket the first time the layer is on. With the option off the line is kept and not read: a save writes it as it was left, without bringing the pocket down to the wallet (`Pocket.Keep`). Nothing else is saved.

## Per frame

`PocketDirector.Update` is one time comparison; once a second it settles the pocket against the wallet (a field read and a comparison) and, with the option on, looks after the machines: a hundred and fifty list entries a second until the city's list is read, then a distance to each bank, at most one ask of the street and the panel when its words change. The hook costs one bool with the layer off, and one dictionary look-up with it on, per payment. Nothing is allocated per frame.

## Going Public

The pocket and the day's sum taken are the player's own save line and never go over the network. The wallet is never moved by a withdrawal or a deposit, so Going Public's direct writes on a rejoin or in a merged wallet cannot disagree with the pocket: the clamp absorbs them. The fee is an ordinary booking on this player's wallet. The machines are drawn from the city's list in its order, so they stand at the same doors on every machine; they are local objects, nothing is synchronised and nothing of another player's is touched.

## Rivals and the city's people

They have no pocket. The game keeps no wallet for them and the mod's rivals and households keep abstract pools, so cash against account would change nothing for them. The city's people use the machines for show (`AtmActivity`), nothing more.

## Tests

Options > Tests: Put 200 in my pocket, Empty my pocket, Rob my pocket now (the same function the scenes call), Check cash against the account, Open the cash machine here (the dialogue anywhere), Show the nearest cash machine (the mark) and Check the cash machines (banks found, machines standing, the gate). With Developer diagnostics on, each event writes one `Pocket check (...)` line with PASS or the reason.

## Merging with the beta

The beta's armed hold-ups and home invasions take from `Crime.Cash`; on the beta they should read `Crime.Carried` and call `Crime.Rob(..., carried: true)` for a thief who takes what a person carries. Black money can put cash into the pocket through a booking key listed `In`.

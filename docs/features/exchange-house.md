# The Exchange House

## In a sentence

An office tower of the city's own in Lower Manhattan where the player's bank is chartered and moved up a level, and where the player's company, bank and tech firms are taken to the market, signed at a desk at the door.

## Where the code is

- Folder: [`Scripts/Exchange`](../../Assets/Mods/RealLifeOverhaul/Scripts/Exchange/).
- Read first: `ExchangeOffice.cs` (the building), `ExchangeDirector.cs` (the door's panel and the one decision), `ExchangeDirector.Crowd.cs` (listing day), `ExchangeDirector.Tests.cs` (the five tests), `ExchangeDesk.cs` (the list window), `ExchangeRules.cs` and `ExchangeCatalogue.cs` (game-free, checked by EconomyCheck, `ExchangeHouseChecks.cs`, flag `--exchange-house`), `ExchangeGame.cs` (the one file that names the game's API).
- Option: Markets > The Exchange House (`exchange_house`, on, in New York only: `Meta/FeatureCities`). Off, the tower is nobody's special place and every paper is signed in its app as before.
- Save: one line, `reallife:place_exchange` (`street|number`, so a move is told once). The register, the prospectus draft, the crowd and the desk are never saved. An older save loads unchanged.

## How it talks to other features

- `Core/PaperDesk.cs` is the one door the features read: `PaperDesk.AtDesk` says that papers are signed at the Exchange House, `Go` sets the game's destination there, `Where` gives its address, and `Providers` holds each feature's papers. No feature names the Exchange folder.
- `Wiring/Wiring.ExchangeLinks.cs` reserves the tower from the start (so the university, the tech towers, the police stations and the hotels never take it), hands the market's word of a listing to the house (`PaperDesk.Listed`) and adds five providers:
  - the bank (`Economy/OwnBank/OwnBankDirector.Exchange.cs`): *Charter a bank* and the licence of the next level; the questions the Your bank app asks (`AskToFound`, `AskToMoveUp`) now live in the director, so the app and the desk share one copy;
  - the market (`Markets/MarketDirector.Exchange.cs`): *Engage advisers*, *Order the audit*, *File the prospectus*, and *List your bank* with its six offers;
  - the tech firms (`Tech/TechDirector.Exchange.cs`): a firm that can list opens a page of the stock market's largest banks, each with its retainer; a press does what the Exits page's *Engage the bankers* does. A firm merged into another by the boards' talks cannot list, and its line says whose cap table it is on.
  - the shareholders' meetings (`HoldingDirector.VotePaper`, `VoteSign`): while a listed firm's shareholders are to vote on a merger the boards agreed ([The holding company](economy-holding.md#the-boards-talks)), a line to read during the notice and then the paper *Hold the meeting*, with the chance, the fee and the cash part; with no vote called it adds nothing;
  - the register (`MarketDirector.PaperIsListing`, `PaperRegisterLine`, picked by `ExchangeRules.Register`): read only, under the papers that can be signed.
- `Core/PaperDeskUi.cs` is what the apps' button sites call: `Where()` (the line that says the address) and `Go()` (sets the game's destination and tells the player).
- The prospectus being written (share offered, least price, name) is `Markets/Listing/ListingDraft.cs`, held by the market's director, so the old Stocks page, the RLO interface's sheet and the desk read one draft. It is lost at a load and the defaults then stand.

## The building

The house stands in 13 10th Street, an office of size K1 and 33,155 sqm in Lower Manhattan, claimed and never stood (`SpecialBuildings`), when that tower is free. In most new games the city gives the tower a business of its own (the game's city generator fills the largest offices first and leaves only two of the fifteen of Lower Manhattan empty), and the house then starts in the largest free office, as below, and moves to the tower only if it frees. The first choice is told to nobody; only a later move is. It is reserved from the start, put on the game's card as the Exchange House ("Stock exchange and bank registry"), refused for rent, sale and takeover in the UI only, owned by the city on BizMan's page, and in the city map's search with its three occupants. It has a row on the city map (`exchange_house`, the coin glyph).

If a business moves into the tower, or the player rents or buys it, the house stands meanwhile in the largest free office of Lower Manhattan (else of any district; ties by the address in ordinal order, `SpecialNameBook.PickLargest`), after the utilities office, the courthouse and the police stations have chosen theirs. The move is told once; it goes back to its own tower when that frees. The choice is the same on every machine.

## At the door

Standing within 2.4 m of the door front, outside and on foot, the game's own panel (`GameUi.DoorPanel`) shows the name, a line and the button *Speak to the desk*. The desk is the game's list window (`GameUi.DeskList`): each provider's papers as lines with a figure and a button, greyed with the reason in words when they cannot be signed. A press closes the list, asks the same questions the app asks (the game's text box for a bank's name, then the game's question with the sums), does what the app's button does, and opens the desk again with the new state. Withdrawing an offer stays in the apps: it gives a paper up and signs nothing.

No new money: every sum is the one the apps show. The clerk's greeting is one of four by the day and the hour (`ExchangeRules.Variant`), and one of three on a listing day.

## The apps send the player

While `PaperDesk.AtDesk` is true, each button that would sign a paper in its app sends the player to the house instead, with a line that says the address, on both interfaces. The old interface: the bank's Found and Move up (`OwnBankApp`, `OwnBankApp.Tiers`), the Stocks app's Engage advisers, Order the audit and Publish (`MarketApp.Own`: the prospectus's button reads *Save the draft and go to the Exchange House*, the draft being the director's and kept as it changes), a tech firm's Engage the bankers (`TechApp.Exits`). The RLO interface: the same on its cards and sheets (`OwnBankBuild` and `OwnBankLive`, `StocksBuild.Own`, `StocksBuild.Extras` and `StocksScreen.Sheet`/`Extras`, `TechLive.Exits`); the bank's listing sheet leaves its six steps to the desk. Withdrawing stays in the apps. With the option off, with no building or no pavement, with a test holding the house away, every button is exactly as before.

## Listing day and the register

The market tells the house (`PaperDesk.Listed`, called from `MarketDirector.Heard` for a priced listing, never an announcement) when any company comes to the market: the player's whole company, a firm of theirs, their bank, a city company, a city startup, a rival's bank or lab. Only listings of the day count, so a load that replays days stands no crowd. From 09:00 to 17:00 that day two squares of pavement beside the door (4.5 by 3 m, alternately either side along the wall, their middles 1.7 m out from it because the door's front is at the wall itself) hold the game's own pedestrians (`PeopleGame.Zone`), one more square for each further listing, at most four. The squares are made and taken away only when the key changes (`ExchangeRules.CrowdKey`), never per frame, and are given back on every stop of the house.

The register on the desk is the last eight companies that came to the market, newest first, from the market's own news (a week deep): name, ticker, first price and day, a bank marked as chartered and listed. A stock that is gone is skipped. A listing of today's line says people are outside the door only while a crowd really stands there (`PaperDesk.CrowdNow`); at any other hour, or where no pavement could hold a square, it does not.

## Cost

A press asks each provider for its lines once, and the log's line of them counts the page just filled. A firm's worth goes through a year of every business's statements, so it is asked on that firm's own page and at the signature, never for each firm on the first page: a firm whose month is enough for a listing is always worth something, whatever its debt. The company's line reads the facts of its registrations once. The list makes the entries that fill its window with the press and the others over the frames after it. EconomyCheck: `--day-cost`.

## Tests

Options > Tests, under the stock market: *Exchange House: take me there*, *open the desk here*, *hold it away, or give it back*, *hold a listing day, or clear the crowd* and *check it*. Each works when pressed or says in a notice why it cannot. With Developer diagnostics the log has `Exchange check (office panel)`, `(crowd)`, `(desk)`, `(house)`, `(go)` and `(hold)` lines, each PASS or the reason.

## The one decision

`ExchangeRules.Way`: the desk when the option is on, the house is found with a door front, no test holds it away and nothing failed; otherwise the reason (option off, no building, no pavement at its door, held by a test, failed), with one log line, and the apps keep their buttons.

`ExchangeDirector.AtDesk` adds what the rule cannot know: the director still runs (its guard is not off and the component is on, and the feature's clean-up puts the panel, the window and the crowd away when the guard switches it off) and the game's list window for the desk was made (`DeskList.Failed`, found when the desk is first spoken to: from then the apps sign their own papers again). A provider whose papers cannot be read is left out of that opening only and asked again the next time. If the game's destination cannot be set, the notice gives the address and the desk is still there. A firm's page of banks is built with the Exits page's own refusals (`ExitBankersWhy`) and the cash, and is gone (the first page shows) once the firm has engaged bankers or listed.

## Going Public

Nothing is sent and nothing is added to the tape. The claim is the city's. The desk acts only on the player's own bank, company and firms; a guest's market acts keep the market director's own refusal, shown as the line's grey reason.

## Checks

`ExchangeHouseChecks.cs` (`--exchange-house`, and in the default pass): the permanent building by the game's own data, its reservation and refusal, the pick for 200 random orders and its time, what a building must have, what is registered whole, the one decision over every combination, the desk's line numbers at every edge, the prospectus draft, the listing day's key, squares and yaw, the register's choice, the eleven button sites read as text (each guarded by `PaperDesk.AtDesk`, the act kept in the else-branch), the layering as text, and the texts.

# The Exchange House

## In a sentence

An office tower of the city's own in Lower Manhattan where the player's bank is chartered and moved up a level, and where the player's company, bank and tech firms are taken to the market, signed at a desk at the door.

## Where the code is

- Folder: [`Scripts/Exchange`](../../Assets/Mods/RealLifeOverhaul/Scripts/Exchange/).
- Read first: `ExchangeOffice.cs` (the building), `ExchangeDirector.cs` (the door's panel and the one decision), `ExchangeDesk.cs` (the list window), `ExchangeRules.cs` and `ExchangeCatalogue.cs` (game-free, checked by EconomyCheck, `ExchangeHouseChecks.cs`, flag `--exchange-house`), `ExchangeGame.cs` (the one file that names the game's API).
- Option: Markets > The Exchange House (`exchange_house`, on, in New York only: `Meta/FeatureCities`). Off, the tower is nobody's special place and every paper is signed in its app as before.
- Save: one line, `reallife:place_exchange` (`street|number`, so a move is told once). The register, the prospectus draft and the desk are never saved. An older save loads unchanged.

## How it talks to other features

- `Core/PaperDesk.cs` is the one door the features read: `PaperDesk.AtDesk` says that papers are signed at the Exchange House, `Go` sets the game's destination there, `Where` gives its address, and `Providers` holds each feature's papers. No feature names the Exchange folder.
- `Wiring/Wiring.ExchangeLinks.cs` reserves the tower from the start (so the university, the tech towers, the police stations and the hotels never take it) and adds three providers:
  - the bank (`Economy/OwnBank/OwnBankDirector.Exchange.cs`): *Charter a bank* and the licence of the next level; the questions the Your bank app asks (`AskToFound`, `AskToMoveUp`) now live in the director, so the app and the desk share one copy;
  - the market (`Markets/MarketDirector.Exchange.cs`): *Engage advisers*, *Order the audit*, *File the prospectus*, and *List your bank* with its six offers;
  - the tech firms (`Tech/TechDirector.Exchange.cs`): a firm that can list opens a page of the stock market's largest banks, each with its retainer; a press does what the Exits page's *Engage the bankers* does.
- The prospectus being written (share offered, least price, name) is `Markets/Listing/ListingDraft.cs`, held by the market's director, so the old Stocks page, the RLO interface's sheet and the desk read one draft. It is lost at a load and the defaults then stand.

## The building

The house stands in 13 10th Street, an office of size K1 and 33,155 sqm in Lower Manhattan, claimed and never stood (`SpecialBuildings`). It is reserved from the start, put on the game's card as the Exchange House ("Stock exchange and bank registry"), refused for rent, sale and takeover in the UI only, owned by the city on BizMan's page, and in the city map's search with its three occupants. It has a row on the city map (`exchange_house`, the coin glyph).

If a business moves into the tower, or the player rents or buys it, the house stands meanwhile in the largest free office of Lower Manhattan (else of any district; ties by the address in ordinal order, `SpecialNameBook.PickLargest`), after the utilities office, the courthouse and the police stations have chosen theirs. The move is told once; it goes back to its own tower when that frees. The choice is the same on every machine.

## At the door

Standing within 2.4 m of the door front, outside and on foot, the game's own panel (`GameUi.DoorPanel`) shows the name, a line and the button *Speak to the desk*. The desk is the game's list window (`GameUi.DeskList`): each provider's papers as lines with a figure and a button, greyed with the reason in words when they cannot be signed. A press closes the list, asks the same questions the app asks (the game's text box for a bank's name, then the game's question with the sums), does what the app's button does, and opens the desk again with the new state. Withdrawing an offer stays in the apps: it gives a paper up and signs nothing.

No new money: every sum is the one the apps show.

## The one decision

`ExchangeRules.Way`: the desk when the option is on, the house is found with a door front, no test holds it away and nothing failed; otherwise the reason (option off, no building, no pavement at its door, held by a test, failed), with one log line, and the apps keep their buttons.

## Going Public

Nothing is sent and nothing is added to the tape. The claim is the city's. The desk acts only on the player's own bank, company and firms; a guest's market acts keep the market director's own refusal, shown as the line's grey reason.

## Checks

`ExchangeHouseChecks.cs` (`--exchange-house`, and in the default pass): the permanent building by the game's own data, its reservation and refusal, the pick for 200 random orders and its time, what a building must have, what is registered whole, the one decision over every combination, the desk's line numbers at every edge, the prospectus draft, the layering as text, and the texts.

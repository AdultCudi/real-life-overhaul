# Cold store and delivery days

## In a sentence

Under the living economy's master option **Living population**, the player fits the floor of a warehouse or a factory out as a cold room, chilled or frozen, that keeps far more pieces cold than fridges do; a **Cold store** tab says for each of their places what will spoil before it is used and offers the three presses that prevent it; and the player chooses the days of the week on which the game's repeating orders from importers and wholesalers, and the logistics routes, are delivered.

Players asked for it: food outlets and factories could not be kept supplied without the goods spoiling, a day's ingredients of one meal filled an industrial fridge, and orders came only once every seven days.

## Where the code is

- Folder: [`Scripts/Economy/Logistics`](../../Assets/Mods/RealLifeOverhaul/Scripts/Economy/Logistics/), beside the delivery trips and food spoilage it builds on ([delivery-trips.md](delivery-trips.md)).
- Read first: `ColdRoomRules.cs` and `DeliveryDayRules.cs` (every number and rule, game-free), then `LogisticsDirector.Cold.cs` (the state, the second, the hour, the presses) and `LogisticsGame.Cold.cs` (the only new file that touches the game's orders).
- Options, all on by default, in the options page's section of trips and spoilage: "Cold rooms and the stock planner" (`living_cold_rooms`) and "Bigger fridges at warehouses and factories" (`living_cold_fridges`), both needing "Food spoilage"; "Choose delivery days for orders and routes" (`living_delivery_days`), needing only "Living population".
- The save's line: `reallife:coldstore`.

```
Economy/Logistics/              the first four are game-free and compiled by EconomyCheck (LogisticsChecks.Cold.cs)
  ColdRoomRules                   sizes, pieces, prices, electricity, service and failure, the room each product takes, the fridges' factor, the sharing of the room
  SpoilPlanRules                  the planner: the rate of use, what is doomed at it, the most worth holding, a delivery's and a week's most
  DeliveryDayRules                the days as a mask, the choices offered, the day written on an order, a day's part, late orders, the week's limit, days taken up again
  ColdStore                       ColdState (the rooms, the choices of days, the late orders, the days off) and the save's line
  LogisticsGame.Cold              the rented floor, the money, the orders' days and amounts, the hold of the day's part, the presses' targets and orders
  LogisticsDirector.Cold          a room a second, the planner, the days of the hour, the late orders, the hour watch, the test
  ColdPage                        the page as lines: the planner, the room, the days; both interfaces and the door ask for these
  ColdTab                         the tab in the game's own BizMan, a copy of the game's tab button and two of its scroll views, as the Loyalty tab's
  ColdVisit                       the panel at the door of a warehouse or a factory, and its list window
  ColdGuide                       the feature's entry and the Guide page's figures
```

Hooks in other files: `Wiring/Wiring.LogisticsLinks.cs` (the late supplier, the hour watch, the managers), `Business/BusinessGame.cs` (`Delayed`), `Core/HourWatch.cs` (`Bringing`, `Standing`) and `Core/HourWatchGame.cs`, `Core/BusinessMoves.cs` (a business that moves), `Economy/Company/CompanyDirector.ManagerDecisions.cs` with `ManagerRules.Counted` and `CompanyBridges.OrderDays`, `RotaStock.cs` and `RotaGame.Stock.cs` (the week's order in parts in the rota's plans), `Utilities/UtilitiesBridges.cs` (`ExtraPower`) and `UtilitiesDirector.cs`, `SpoilRules.cs` (the frozen lives, the order cap by delivery), `SpoilState.cs` and `SpoilStore.cs` (a product's week of use), `TripRules.cs`, `TripState.cs` and `TripStore.cs` (a route's days), `TripsPage.cs` (the days and what trips cover in the game's own interface), and in the RLO interface `Ui/BizManRules.cs`, `Ui/BizMan/BizManScreen.Interior.cs`, `BizManScreen.Page.cs`, `Ops/BizManScreen.Plant.cs` and `Ops/BizManScreen.Trips.cs`.

## Where the player finds it

- **BizMan, the Cold store tab** of each of the player's shops, warehouses and factories, in both interfaces: the planner on the left, the cold room and the delivery days on the right.
- **The stock page** of a warehouse or a factory in the RLO interface: a Cold store button, and the planner's total on its status line.
- **The door** of a warehouse or a factory, on foot: a Cold store panel whose list window has the same presses.
- **A route's page:** the days it departs on, and a note on what trips cover. In the game's own interface both are in the list its Departures button opens.

## Cold rooms

1. **The floor** is the one the player rents and walks about in, by the building's size (`BuildingSizeData.squareMeters`: 690, 1,292, 2,184 or 2,610 square metres for the game's 75 warehouse buildings), never the area of the whole building it stands in (`Building.totalSqm`, 363 to 13,400).
2. **Sizes:** 10, 25, 50 or 100 per cent of the floor (`FloorShare`), 150 pieces a square metre. A tenth of the smallest floor is 69 square metres and 10,350 pieces, where an industrial fridge keeps 1,000. The floor stays in use as storage.
3. **Fitting out** costs $60 a square metre chilled and $120 frozen at the start's prices. A larger or a frozen room costs the difference only, so steps cost what the whole costs at once; a smaller or a warmer room gives nothing back.
4. **Chilled or frozen.** A chilled room keeps goods as long as a fridge does. A frozen one keeps produce and bakery 30 days, dairy and made food 45 and meat 90 at the usual shelf life (`SpoilRules.UsualFrozen`), each under the shelf life option's pace like every other life.
5. **Electricity:** 2.4 kWh a square metre a day chilled, 5 frozen. Where the building has a power account it is added to that account's use (`UtilitiesBridges.ExtraPower`), so it is on the building's own bill and nothing is booked twice. Otherwise it is booked once a day as a running cost at the city's price of a kWh.
6. **Service and failure.** A service is due every 30 days ($30 and $1.50 a square metre). Each day past it adds 2 per cent a day to the chance of failing, 40 at most, by a fixed roll of the place and the day. A failed room keeps nothing cold for three days, or until it is serviced, which then costs twice as much. The day it fails on still counts as kept, since the failure is rolled in the same seconds as the stock past its life is thrown out: a service before the next midnight saves the goods. A room whose building has its power cut off keeps nothing cold until the power is back, and the day of the cut counts as kept in the same way (`UtilitiesDirector.Carried`): power asked for that day is there by the next midnight and saves the goods. From the day a room stops until it works again the pages, the planner and the evening's gift to charity go by what the next turn of the day will find (`LogisticsDirector.NextTurn`). Each is told once.

## How much room a product takes

- Cold rooms and fridges count together. Their pieces are shared over the goods of the place by the **room** each takes, not by the piece (`ColdRoomRules.ShareVolume`). A finished piece takes ten tenths; lettuce, tomato, onion and grapes take 3, meat, dough, cheese and potatoes 4, milk 5 and butter 6. The ingredients of every recipe of the game so take less room than the pieces they make; the offline check walks the recipes as read from the game's own files (`EconomyCheck/ShopGoods/recipes-3682.json`, made by `recipes.py`).
- Every good gets the same share of its stock, the newest pieces first, so no ingredient of a recipe spoils because another took the room.
- With `living_cold_fridges` on, an industrial fridge or freezer keeps four times as much at a warehouse or a factory as at a shop: 4,000 pieces, and 2,000 for a small industrial freezer. A shop's and a staff fridge's count stays the game's.

## The planner

- A place's use of each product that spoils is counted for seven days (sold, used in production or sent on, never what was thrown out: `SpoilPlace.Used`). Its rate needs two completed days; until then the page says too little is known.
- `SpoilPlanRules.Doomed` walks the batches oldest first against that rate: a piece is used in time if the place comes to it by the day it expires. The page names the worst products first with how many pieces would spoil, how soon, and the most worth holding.
- **Send more often** gives each route that feeds the place the next choice of days, or one more run a day where it leaves every day already, and the place's orders the next choice of days. **Order less** lowers the targets of those routes to what is used while the goods keep, and the orders to a week's use, never more a delivery than is used before the goods expire. **More cold room** asks, then fits the next size.

## Delivery days

### What the game does

Read in the decompiled game of build 3682:

- The game delivers the orders from importers and wholesalers once a week. A repeating order's next day is always the next Monday (`DeliveryHelper.GetNextDeliveryDay`; on a Sunday from 20:00 the Monday after), and the deliveries run at 08:00 (`BusinessHelper.HandleWholesaleDeliveries`, `ImportPartnership.DoAllDeliveries`, called by `GameManager.RunMainGameTick`). Nothing in the game's own pages changes that day, only an urgent order comes tomorrow.
- A wholesaler delivers only to a building that takes wholesale deliveries (`DeliveryContractSettings` offers those with the tag `acceptswholesaledeliveries`: shops, cinemas and theatres). A factory is a warehouse building and has no such tag, so **the game gives a factory no wholesale deliveries**. An importer's product can be assigned to a warehouse or a factory (`PurchasingAgentProductsScrollerController`).
- The player's logistics routes are neither of these. They carry goods from a warehouse to shops, warehouses and factories, and from a factory to warehouses, other factories and exporters, and the mod runs them as trips each day. The mod's trips leave no factory out: a factory listed as a stop is served.

So a player who saw deliveries "only every seven days" and "none to the factories" was looking at importers' and wholesalers' orders, which trips never covered. The delivery days are the remedy for the first, and the pages now say what trips cover for the second.

### What the choice does

1. **The choices:** Monday only (the game's own), Monday and Thursday, Monday, Wednesday and Friday, Monday to Friday, or every day, for each place.
2. **The amount on an order stays the week's.** It comes in equal parts on the chosen days, the odd pieces spread so that the parts add up to it exactly (`Part`). More days bring fresher goods and not more of them. An importer's order set to a target tops up to it each time and is not split.
3. **A choice counts from the next Monday** (`Choose`). The week it is made in ends on the days it began with, so no week's amount comes twice or is cut short. The page shows the days in force and the days that wait.
4. **The day is written on the game's own order** (`nextDeliveryDay`) each game hour, never today's (`Written`), so the game itself delivers, charges and reports.
5. **The hold.** In the economy's hour, which runs inside the game's own before its 08:00 deliveries, the orders due today to places with chosen days are held to today's part (`HoldOrders`), and the game's end of the hour puts the week's amounts back in the same tick (`ReleaseOrders`). The second after, a save and the feature standing down put them back too, should that end not come. An amount the player has changed meanwhile is left.
6. **The game's weekly limits** hold as before. After a delivery on any day but a Monday the game cuts a wholesaler's standing amount to what the limit has left; the mod puts the amount back and holds each part within the limit itself (`Within`).
7. **Urgent and one-off orders** come whole, as the game has them.
8. **A purchasing agent who buys for several places** is delivered on the days of them all, and each place gets its part only on its own days.

### The features that touch the same orders

- **A late supplier** (business pressure) puts an order off by a day. The order is noted, left on its late day, and brings then every part it was due since, by the days that were in force on each of them (`PutOff`, `Stands`, `Parts`). The days in force before the last choice are kept for this (`DayPlan.Past`, `Since`).
- **The hour watch** brings what a stopped hour missed ([hour-watch.md](hour-watch.md)). The orders are held to the part of the day they were due around its bringing (`HourWatch.Bringing`), and it asks for the standing amount of a held line (`HourWatch.Standing`), so a late delivery larger than a week's does not raise the order.
- **A business the game's moving company moves** keeps its choice of days. The game gives its orders the new address, so the choice and the note of a late order go there too, over those of a business it replaced (`ColdState.Moved`, told by [`BusinessMoves`](startup-exits.md)). Without that an order on its way to a chosen day would come whole. The next hour's look writes the days at the new place. A move made in the 08:00 hour comes after its deliveries and before the amounts are put back; the game changes only the address on the same orders (`BizManTransfer.UpdateDeliveryContracts`, `UpdateImportPartnershipsIfNeeded`) and the hold keeps the lines themselves, so they get their amounts back. The cold room is part of its building and stays.
- **The rota's plans** count the goods of a place's orders in parts on its chosen days, so they do not say that a whole week's order finds no room on the Monday ([economy-rota.md](economy-rota.md)).
- **The mod's managers** still set the week's amount. Their cap for goods that keep a week or less counts the deliveries a week (`SpoilRules.OrderCap`), and they wait for a Monday's turn before they read the use from the game's counts (`ManagerRules.Counted`).
- **Switched off, or stopped by a fault:** the game's own Monday goes back on every order a chosen day stood on, and the choices stay in the save (`ColdState.Rest`). Switched on again before that Monday's delivery they go on as they stood; after it they count from the next Monday, for the week has come whole (`Resume`).

## The other owners

A rival shop pays the electricity of the cold store its fresh goods are kept in, 18 thousandths of its fresh sales a day (`RivalCold`), on its last valued day with the supply and spoilage it already pays ([delivery-trips.md](delivery-trips.md)). Its spoilage is as before.

## Going Public

Only the player's own places and orders are touched (`GoingPublic.Mine`). Nothing is sent. The rules are whole numbers and fixed rolls, so each machine works out the same. A guest's orders are delivered by the host's game, so delivery days wait for a guest and the option's row says so.

## The save

One line, `reallife:coldstore`, version 1, its records joined as the other features' are: `C` a cold room, `D` a place's days with the ones before them, `L` a late order, `O` the Monday from which the game's own deliveries run while the days are off. A save without it has no rooms and the game's Mondays. A route's days are an optional last field of its record in `reallife:trips`, and a product's week of use an optional record (`U`) in `reallife:spoilage`, so a save from before loads and writes as it did.

## Cost

Nothing a frame but one flag test while BizMan shows a business. One cold room is looked at a second, each once a game hour. The orders are read once a game hour, and the midnight hour is left out: the day's tidy is at 01:00. The planner is worked out when a page is laid out.

## Tests

- Options, Test tools, **Read each warehouse's cold store now**: each warehouse and factory with its floor, room, what would spoil and its delivery days, then the orders held to today's part and put back at once; nothing is paid or delivered. Each line ends with PASS or FAIL.
- In the log at 08:00 with Developer diagnostics on: `Delivery days check (the morning's deliveries): ... PASS`.
- `EconomyCheck --logistics` (`LogisticsChecks.Cold.cs`): the rooms on the game's four floors, prices, electricity, service and failure; the sharing over every recipe; the planner; the parts of an order for every choice; a model of the game's own 08:00 deliveries, hour by hour, in hundreds of runs of twelve to sixteen weeks with changed choices, moved businesses, late suppliers, stopped hours, weekly limits, and the option off and on; the save; the texts, options and wiring.
- `EconomyCheck --hour-watch`, `--managers` and `--util-pay` for the features beside it.

## What cannot be shown without the game

- How the tab, the stock page's button, the door's panel and the list window look.
- That the game's own 08:00 deliveries bring and charge the parts. They are read in the decompiled code and modelled in the checks, not run.
- What a large save's frame costs at the hour.

## Known limits

- The game's own pages of an importer's or a wholesaler's order show the week's amount and cost, not the day's part.
- A power cut means that building's own supply; the mod has no fault that takes a district's power.
- Delivery days switched off in the middle of a week leave out that week's parts still to come: the next delivery is the Monday's, whole.
- Played on without the mod, or with Living population switched off before the save is loaded, an order stays on the chosen day it last had: the game delivers it whole that once and goes back to its Mondays. With the mod back, the days go on as they stood, so the parts still to come that week come on top of it, within the game's weekly limits.
- The contracts of the mod's own Suppliers app keep their own dates, the first delivery the supplier's days after signing and the rest every seven days: their price, lateness, credits and settlement are counted by those weekly deliveries. The days' note and the Guide say so.
- An order of a business that another one was moved over follows the days of the business that came, so in the week of the move it may bring up to a week's amount too much or too little.
- A product's room is by name. A product of a game update or another mod takes a finished piece's room.

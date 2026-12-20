# Gym goods and flowers

## In a sentence

Four goods for the gym (a protein shake, protein bars, a tub of supplements and a shaker bottle) and fourteen potted flowers in many colours, made as items of the game's own kind, so that its market prices them, its districts want them, wholesale stores, importers and rivals carry them, and the player buys, stocks, sells and puts them down by hand like any other good.

## Where the code is

- Folder: [`Scripts/Goods`](../../Assets/Mods/RealLifeOverhaul/Scripts/Goods/).
- Read first: `GoodsCatalogue.cs` and `GoodsRules.cs` (both game-free), then `GoodsGame.cs` with its parts, then `GoodsDirector.cs`.

```
GoodsCatalogue      the eighteen goods, where each is sold, the shelves that show them, the game's good each stands in for
GoodsRules          Valentine's Day and Mother's Day in a year of any length, season and holiday factors, which rivals stock
                    a good, which shelves of a room sell one
GoodsLine           the save's line to text and back, and the journal that undoes a save's step
GoodsBlueprint      a blueprint's file without the goods' names, each kept beside its shelf or sign, and back
GoodsGame           the items made and registered; a city's trade given (shops' kinds, shelves' lists, importers, market) and taken back
  .Looks            prefabs and pictures handed to the game
  .Lists            what the wholesale stores and a few rivals of each district offer
  .Stands           the shelves and pallets the player buys from by hand, and the signs over them
  .Main             the fourteen flowers among the florist's main goods while the goods trade
  .Market           the goods on the market and in the interior designer's list, or not, with the option
  .Earn             what the rivals' shops earn with the goods, added to the day the game has valued
  .Blueprints       a blueprint cleaned as it is saved, and a shop furnished from one given its goods back
  .Save, .Load      the goods kept out of the places of a save's file where the game without the mod would trip, and put back
  .Strip            the goods out of a save for good
GoodsLook           on a good that is put down: gives it its model
GoodsShelf          on a shelf that can show goods: stands a good's models on it once it is stocked with one
GoodsDirector       the once-a-second look; the day's ratios and ranges, queued behind the turn of the day
GoodsGuide          the feature's entry, the option, the test buttons, the notice before a holiday
Wiring.CalendarGoods  the two holidays in the calendar
```

The models and pictures come from `PropAssets/scripts/goods_models.py` (Blender, headless): models in `PropAssets/models/goods_*`, part of the second props bundle (`reallife_props_2`), pictures in `Assets/Mods/RealLifeOverhaul/Bundles/goods_icons`.

## What the game does

- An item (`Item`, a ScriptableObject) is registered with `ItemsGetter.RegisterModItem` and kept through the game's own reload of its items. Every item that is a demanded retail product gets a `ProductMarketEntry` with a demand in each district, from the shops that offer it against `Item.GetOptimalProviders()`.
- A kind of shop sells what its `businessProducts` lists, each with an impact; a good of impact 1 is a main good, which the game reads in many more places (a new city's rivals, a logistics plan, what opens a shop). The main goods are a set made once for each kind (`BusinessType.GetPrimaryProducts`); a shop has customers only while it offers one of them (`BusinessHelper.IsThereAtLeastOnePrimaryProduct`).
- What a customer buys is worked out for every good on show by itself: customers x the good's `productSalesRatio` x the district's demand x the impact. More kinds of goods sell more to the same customers. How many customers an hour a shop can serve is the least of its goods' shelves (`BusinessHelper.UpdateCustomerCapacity`).
- A shop offers what its shelves are set to or stocked with (`cachedAvailableProducts`), and BizMan's deliveries list that and the main goods of its kind. What a shelf can be set to is its `Item.itemsThatCanShowcase`.
- A shelf shows a good by switching on the child of its `ItemsVisuals` named by the good's id (`ShelfController.SetItemToShow`).
- A prefab is found by `"Prefabs/<id>.prefab"` in `PrefabHelper.PrefabCache`, a picture in `ItemHelper.ItemIconsCache` with its address in `AddressableResolver`. The id is the part of an item's name after its first underscore.
- What a place offers to a contract or the mod interface is asked of `ContractItemsForSaleService` first, then of the place's own range. An importer has two lists: what it brings, and what it could bring with every product allowed.
- The room of a wholesale store or a rival's shop is built from its layout at each visit; a shelf that sells by hand has `PlayerItemPurchaserSettings`, and a hall hangs a `SignController` over the pallets of each good.
- At a load `CompatibilityItemValidator` takes items it does not know out of shops, vehicles, contracts and importers' orders. It pays back what the player paid for those in storage, in a vehicle and in a box that is carried, and for a piece that was carried in and put down; stock on a shop's shelves and tills goes unpaid, and so does a piece bought in the interior designer. It does not look at the market's entries and events, a place's offered range, prices, sales of past days, statements, orders and exports, the managers' plans, the thing in the player's hands itself (only at what is in it), or what lies in a shopping bag that was put down (cargo inside cargo).

## What the feature does

- **The goods**: red, pink and white roses, white and orange lilies, red, yellow and purple tulips, purple and white orchids, a sunflower, lavender, daisies and a succulent; a protein shake, protein bars, a supplement tub and a shaker bottle. The gym's energy drink is the game's own. They are registered at the game's start whatever the option says, so a save that holds one finds it.
- **Prices**: a good sells at three to four times its wholesale price, inside the range of the game's own goods of the kind (2.5 to 6 times); a flower costs about a quarter of its price. The game's own flowers and prices are not changed.
- **Where each is sold**: the florist sells every flower, the gift shop the roses and the orchids, the gym and the supermarket the four gym goods. None has the impact of a main good (`ImpactMost`). Where a district wants every good whole, a florist with all fourteen flowers on show takes a little over three times as much from a customer as with the game's goods alone, a gym with its four goods not quite twice as much; in a gift shop and a supermarket they are a side line.
- **A florist with the new flowers alone**: while the goods trade, the fourteen flowers are in the florist's set of main goods (`GoodsGame.Main`), so any one of them opens a florist to customers; such a shop stood empty before. Their impact stays what it was. BizMan's deliveries and a logistics plan list them for a florist from the start. The set also tells the game what a layout sells, and so what a rival opens where a good is in demand, so the florists' layouts are asked for before the flowers join it; BizMan's start page and a brand's standards (`BrandRules.Stock`) go by the game's own two. In a save begun before the game's build 2847 the best main good on show sets how many customers come, and the flowers count for that too.
- **Staff**: the goods ask for none of their own. The game's tills serve so many customers an hour whatever is in the basket (`RetailBusinessSimulator`), so a florist, a gift shop or a supermarket needs the staff it had, and a gym sells them without a till, as it does its energy drinks. What does grow is the shelf room: the good with the least of it caps the shop's customers (`ItemHelper.GetItemsSortedByCapacity`).
- **Where each is bought**: every wholesale store offers every good (deliveries), and has a pallet of each in its hall (by hand). The importers that bring the game's flowers, gifts, energy drinks and donuts bring the goods of the same kind, in both of their lists.
- **By hand**: when the player walks into a place that offers goods, its spare shelves sell them (`GoodsRules.Stands`): of two or more shelves with the same good, one may be given away, so nothing the place sold is gone from it. A given shelf has settings of its own, never the place's saved ones. In a wholesale hall a sign with the good's name and price is hung over its pallet, and the hall's own sign moves over the pallets that still sell what it names. Nothing of it is saved: the room is built anew at the next visit.
- **Rivals**: of a district's rival florists, gift shops, gyms and supermarkets one or two offer each good (`GoodsRules.RivalCap`), chosen by a number from the shop's address and the good alone, so the range is the same each day and on every machine. The district's demand for a good still leaves from 40 to 70 in a hundred to a player who joins them. A place the player rents, another player's shop and a list something else made are not touched.
- **What the rivals earn with them**: the game values each rival's shop once a day from its prices and the shelves of its layout, and its layouts are older than the goods. So the goods' part is worked out by the same sum (`GetEstimatedWeeklyIncome` over shelves of the goods alone, less the same over none, a seventh of it a day) and added to the day the game has just written (`GoodsGame.Earn`): a rival's income, what its shop is worth and when it closes follow. The suppliers' and the deliveries' costs come off the day afterwards (`Core/RivalBooks`). What is not added by six in the evening of the game's day is given up (`EarnDay`), so nothing holds those costs up for good (the game's skip of time runs at most 150 game minutes a second and 10 a frame, and its own valuing takes some eighty frames), and the day of a load stays as the game valued it.
- **On the shelves**: the rounded shelf (flowers, bars, tubs, bottles), the tiered display stand (flowers), the drinks fridges (shakes) and the product panel (bars, tubs, bottles). The game is handed copies of its own five shelf prefabs that carry `GoodsShelf`, which makes a good's row the first time a shelf is stocked with it, from the places of the game's own good of the kind.
- **At home and in a business**: the flowers, the tub and the bottle are furniture of the game's decoration kind. The prefab is a copy of the game's flower or gift carrying `GoodsLook`. Without the model (still being read, or missing) a good keeps the game's look and works the same.
- **Food spoilage**: the game's two flowers are cut flowers to `SpoilRules` and wilt after six days. The mod's goods are not in its table, so they never spoil: the new flowers stand in pots, and the gym goods are sealed.
- **Seasons and holidays**: tulips, daisies and white lilies sell best in spring, orange lilies, sunflowers and lavender in summer, orchids a little better in winter; roses and the succulent alike all year; gym goods most in winter and least in summer. A good's four seasons add up to its own sales. Valentine's Day and Mother's Day are the 45th and 133rd day of a 365 day year, scaled to the save's year, each with a run-up (ten days of 365, two at least) in which sales climb day by day. Each day the goods' `productSalesRatio` is written from its own value over the season and the holiday (`WriteRatios`); the holidays are in the calendar, and a player with a florist or gift shop of their own gets a notice when a run-up begins.
- **The option** (`goods`, on): off, the goods leave the shops' kinds, the shelves' lists, the importers, the ranges and the room the player stands in, and their ratios are their own again. They leave the market too, with their entries and the events about them, and the interior designer's list of furniture (`GoodsGame.Market`): an item is no demanded product while they are off, so Market Insider has none and midnight makes none. The entries are made anew when they come back. The items stay registered, so stock held stays valid and goes on selling, as at a demand of 100.

## The save

- With the mod a save loads exactly as it was. So that it also loads without the mod, each save's step (`SaveHook.KeepEssential`, whatever is switched off) takes the goods' names out of every place the game's own check does not look at, or writes them under the game's good each stands in for, and puts everything back in memory, the same objects in the same places, as soon as the file is written (`GoodsJournal`).
- `reallife:goods` says where each was: a version, the day, then a row a place or plan (the letters are listed in `GoodsLine.cs`). A row or cell a reader does not know is passed over. `reallife:goods_market` holds the objects kept whole (market entries and events, sales lines, prices) in the game's own serializer.
- A load puts them back before the city is built, and once more when it stands for places that come back with the city.
- "Prepare this save for removing the mod" makes every good the game's good it stands in for (a flower, an energy drink, a donut, a gift), and takes the goods out of every list that only names them.

## Blueprints

- A blueprint says what each shelf is set to and what each sign shows, and the game puts those names into a shop without asking whether it has such an item. In a game without the goods an installation firm would take its money, stop half way and come back the next day. So the moment a blueprint is saved, whatever the option says, its file is written again with the game's good each good stands in for and the good's own name in the piece's text (`worldSpaceTextValue`), which the game carries along and shows on no shelf or sign (`GoodsBlueprint`).
- Where the goods trade, a shop of the player's that an installation firm has furnished gets its goods back within a second: an empty shelf that still names the stand-in is set to the good. With the option off it stays as the game furnished it, and gets them when the option comes on or at the next load with it on.
- A good put down as furniture stays in the file: the game takes a piece it does not know out of a blueprint by itself.
- A blueprint saved with 1.0.52 or 1.0.53 may still name goods. "Prepare this save for removing the mod" cleans every blueprint on the machine; one already on the Workshop stays as it is until its maker saves and uploads it again.

## Going Public

Nothing is sent. The goods trade only where every machine has them: on a host whose session refuses players whose mods differ, and on a guest whose mods were found the same as the host's (`GoodsGame.Allowed`). What the rivals earn is added by the host alone, which keeps their books. Ranges, shelves and seasons are worked out on each machine from addresses and the calendar and match; a guest makes no market entries of its own.

## Cost

Nothing per frame. At the game's start eighteen items made and eighteen small pictures read; at a city load one walk over the city's places and five shelf prefabs copied; each day eighteen ratios written, the ranges made again ten places a step, and the game's own sum asked twice for each rival's shop that offers goods, a shop a step, all queued behind the turn of the day (`DaySpread`); at a save one walk over the places that compares names; at a blueprint's saving its file read and, if it names a good, written once more; at a visit to a place that offers goods one walk over the room's shelves. A shelf pays for a row of twelve to forty models only when it is stocked with a good.

## Not proven without the game

- That the goods' models stand well on the five shelves and in the hand, and how large they look beside the game's goods.
- That the signs hang where the hall's own do in every wholesale layout.
- That the game's lists show the pictures everywhere, and the sum of sales in a real shop.
- That the interior designer has no new flower, tub or shaker in its list with the option off, also after a switch in a city where it was open before.
- That a florist with the new flowers alone fills up on the day of a load, and how its longer lists look in BizMan's deliveries and in a logistics plan.
- A load of a save with goods with the mod taken out: the places the game's check does not look at were found by reading the decompiled game.

## Tests

- EconomyCheck `GoodsChecks.cs` (`--goods`): the table against the game's own items, shops, shelves and importers (`ShopGoods/goods-data-3682.json`, written by `goods_data.py`), what it earns a shop, each kind's main goods with and without the flowers, years of 60 to 365 days, the rivals' choice, when their shops are given what they earned (days from play to the skip of time, on slow and fast PCs), the shelves on made-up rooms and on every layout the game ships, the save's line and the journal, a blueprint's file on made-up pieces and on the game's own layouts, models and pictures on disk, texts in three languages, the wiring and the cost.
- ContractCheck covers the game's members the goods use (`goods_items`, `goods_prefabs`).
- Options, Test tools: "Say whether the gym goods and flowers are ready" and "Say how the season and holidays move flower sales today". Each writes a PASS or FAIL line to the log. With Developer diagnostics on, a city load writes "Goods check (city load)".

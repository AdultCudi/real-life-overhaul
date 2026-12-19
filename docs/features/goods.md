# Gym goods and flowers

## In a sentence

Four goods for the gym (a protein shake, protein bars, a tub of supplements and a shaker bottle) and fourteen potted flowers in many colours, made as items of the game's own kind, so that the game's market prices them, its districts want them, its wholesalers and importers supply them, and shops, shelves, rivals and homes use them like any other good.

## Where the code is

- Folder: [`Scripts/Goods`](../../Assets/Mods/RealLifeOverhaul/Scripts/Goods/).
- Read first: `GoodsCatalogue.cs` (the goods, their prices, seasons, holidays, the shops that sell them and the shelves that show them) and `GoodsRules.cs` (holidays, seasons, a rival's range), both game-free and run by EconomyCheck's `GoodsChecks.cs`; then `GoodsGame.cs` and `GoodsGame.Shelves.cs` (the only files that touch the game) and `GoodsDirector.cs`.
- The models: `PropAssets/scripts/goods_models.py` (Blender, headless) writes `PropAssets/models/goods_*` and the icons in `Assets/Mods/RealLifeOverhaul/Bundles/goods_icons`; the models are in the second props bundle (`reallife_props_2`).

```
GoodsCatalogue   the eighteen goods, where each is sold, the shelves that show them, the game's goods they stand in for
GoodsRules       Valentine's Day and Mother's Day in a year of any length, a good's season and holiday factor, a rival shop's range
GoodsGame        the items made and registered, prefabs, icons, shelves, products, wholesale, importers and rival lists, put back, and the save without the mod
GoodsDirector    the once-a-second look that applies the goods in a city and queues the day's ratios
GoodsGuide       the feature's entry, the option, the test buttons
GoodsText        the locale keys
```

## What the game does

- An item (`Item`, a ScriptableObject) is registered with `ItemsGetter.RegisterModItem`. The game keeps mod items through its own reload of its items (`ItemsGetter.OnItemsLoaded` puts them back). Every item that is a demanded retail product gets a `ProductMarketEntry` and a demand in each neighbourhood from the providers it has against `Item.GetOptimalProviders()` (`ProductMarketHelper.UpdateMarketDemands`), so a registered good is priced and wanted with nothing more.
- A business type sells what its `businessProducts` list; the game's customers choose from those by each good's sales ratio, the district's demand and the type's impact for it.
- A shelf shows a good by a container of the shelf's prefab named like the good's id (`ShelfController.SetItemToShow`); a good with none is drawn as the shelf's default good or a cardboard box. The shelf lists which goods it may show in `Item.itemsThatCanShowcase`.
- A prefab is looked up by `"Prefabs/<id>.prefab"` in a private cache (`PrefabHelper.PrefabCache`), which is emptied when a game ends; an item's prefab, a shelf's and a flower's are all found that way. The id of an item is the part of its name after the first underscore, so these items' names have none after `reallife_`.
- What a wholesale store, a rival's shop or a contract lists for sale is `BuildingRegistration.GetListOfItemsForSale()`, which a list set with `ContractItemsForSaleService.SetItemsForAddress` takes the place of. An importer lists the items of its `ImportExportSettings.itemsAvailable`.
- On every load the game checks each item name it finds in a save (`CompatibilityItemValidator`): one it does not know is removed and the owner is paid its wholesale price. A save with the mod's goods therefore still loads without the mod.

## What the feature does

- **The goods**: red, pink and white roses, white and orange lilies, red, yellow and purple tulips, purple and white orchids, a sunflower, lavender, daisies and a succulent; a protein shake, protein bars, a supplement tub and a shaker bottle. The game's energy drink is the gym's fifth.
- **Prices** keep the game's markup: a flower is bought at a quarter of its price (the dearer roses, lilies and orchids earn more a sale); a protein shake costs 1.60 and sells at 5.50, a tub of supplements 14 and 42. The game's own flowers and prices are not changed.
- **Registered at the game's start**, whatever the option says, so a save that holds one finds it. Their names are the locale keys `reallife_<id>`.
- **Where each is sold** (`GoodsCatalogue.Sold`): the florist (all flowers), the gift shop (the flowers, and the gym goods a little), the gym (all four goods, strongest), the supermarket (shakes, bars, tubs a little). These business types' product lists are extended at each city load and put back when the option goes off or the city is left.
- **Where each is bought**: the wholesale stores list every good; the importers that bring the game's flowers, gifts or energy drinks bring these too.
- **Rivals**: a rival's florist, gift shop, gym or supermarket lists the goods its kind sells. A good of strong impact is always listed; the rest by a number from the shop's address and the good alone (`GoodsRules.Stocks`), so the range of a shop is the same at every load and on every machine. A shop the player rents, another player's shop and a list something else made are not touched.
- **On the shelves**: five of the game's shelves (a rounded shelf, a tiered display stand, a drinks fridge, a large drinks fridge, a product panel) are copied once at each city load with a container for each good, made from the game's own good's places (thinned to at most 20 to 40) with the model's mesh scaled to fit them, so a stocked shelf shows the good. The shelf's list of goods it may show is extended.
- **At home and in a business**: a flower or a supplement tub or shaker is furniture of the game's decoration kind (a prefab copied from the game's flower or gift), so it is placed by the player as the game's flowers are. A good without its model (the models are read in the background; a failed read) keeps the game's look.
- **Seasons and holidays**: each flower has its own seasons (tulips and daisies in spring, sunflowers, lilies and lavender in summer, orchids in winter) and the gym goods sell most in winter and least in summer; the four seasons of each average out near its own sales. Valentine's Day and Mother's Day are placed in the year of the save (the 45th and 133rd day of a 365 day year, scaled to the year's length), with a run-up of about ten days of a 365 day year (two at least), and raise the sales of the roses (Valentine's Day) and the lilies, orchids and pink roses (Mother's Day). Each day the sales ratio of each good is written as its own, over the season and the holiday (`GoodsGame.WriteRatios`, queued behind the turn of the day).
- **The icons** are the PNGs in `Bundles/goods_icons`, put in the game's icon cache at each city load; the game's lists that ask for an icon with a fallback show the cardboard box instead.
- **The option** (`goods`, on): off, the goods are taken out of the shops' lists, the shelves, the wholesale stores, importers and rivals' ranges, and their ratios are set back to their own. The items stay registered, so stock held and saved names stay valid.
- **Removing the mod**: "Prepare this save for removing the mod" makes every name of a good in the save the game's own good it stands in for (a flower, an energy drink, a donut, a gift) and drops its market entries and events. A save not prepared loads all the same and the game removes them.

## Going Public

Everything is deterministic from the save and the calendar, and nothing is sent. The wholesale and rival lists are computed from addresses on each machine and match. A player's own shops are never listed for; they sell what they stock.

## Cost

Nothing per frame. At the game's start eighteen items made; a look once a second compares two numbers; at a city load a pass over the city's registrations, five shelves copied, eighteen icons read (small PNGs) and each day eighteen ratios written, queued behind the turn of the day (`DaySpread`).

## Not proven without the game

That the game accepts the items, that its market gives them demand in every district at once, that the shelf copies show the goods where the game's own do, that the icons show in each list, and that wholesale, importers and rivals list them. The checks read the tables, the rules and the wiring; the test buttons read the registered state.

## Tests

- EconomyCheck `GoodsChecks.cs` (`--goods` runs it alone): the catalogue (names the game cannot confuse, prices within the game's markup, seasons averaging out, where each is sold, shelves), the holidays and seasons over years of 60, 120 and 365 days, a rival's range, the models and icons on disk, the texts in three languages, and the wiring (made at the start, nothing per frame, put back, never the player's own place, the option, the save's step).
- Options, Test tools: "Say whether the gym goods and flowers are ready" (items registered, shops given them, shelves, wholesale stores, rivals, importers) and "Say how the season and holidays move flower sales today". Each writes a PASS or FAIL line. With Developer diagnostics on, a city load writes "Goods check (city load)".

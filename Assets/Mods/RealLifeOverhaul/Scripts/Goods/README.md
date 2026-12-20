# `Scripts/Goods`

Gym goods and flowers: four goods for the gym and fourteen potted flowers, made items of the game's own kind at its start, traded in its shops, on its shelves, by its wholesale stores, importers and rivals in a city, and kept out of the places of a save's file where the game without the mod would trip over them.

## Read first

- `GoodsCatalogue.cs`: the goods, their prices, seasons, holidays, where each is sold and the shelves that show them (game-free).
- `GoodsRules.cs`: the holidays, the season and holiday factors, which rival shops stock a good, which shelves of a room sell one and when the rivals' day gets what they earned (game-free).
- `GoodsLine.cs`: the journal of what a save's step did and the save's line of what it kept aside (game-free).
- `GoodsBlueprint.cs`: a blueprint's file without the goods' names, and what a shop gets back from one (game-free).
- `GoodsGame.cs`: the items, and a city's trade given and taken back. With its parts, the only files that touch the game:
  `GoodsGame.Looks.cs` (prefabs and pictures), `GoodsGame.Lists.cs` (the wholesale stores' and rivals' ranges),
  `GoodsGame.Stands.cs` (the shelves and pallets the player buys from by hand, and the signs over them),
  `GoodsGame.Save.cs` and `GoodsGame.Load.cs` (a save and a load), `GoodsGame.Strip.cs` (the goods out of a save for good),
  `GoodsGame.Blueprints.cs` (a blueprint saved, and a shop furnished from one), `GoodsGame.Earn.cs` (what the rivals' shops
  earn with the goods), `GoodsGame.Main.cs` (the flowers among the florist's main goods),
  `GoodsGame.Market.cs` (the goods on the market and in the designer's list of furniture, or not).
- `GoodsLook.cs`, `GoodsShelf.cs`: the components on a good that is put down and on a shelf that shows goods.
- `GoodsDirector.cs`: the city's once-a-second look, the day's ratios and ranges, the room the player walks into, the look after a save.
- `GoodsGuide.cs`, `GoodsText.cs`: the feature's entry, the option, the test buttons and the notice before a holiday; the locale keys.

The two holidays' lines in the calendar are in `Scripts/Wiring/Wiring.CalendarGoods.cs`; the suppliers' and the deliveries' costs wait for the rivals' earnings through `Scripts/Wiring/Wiring.GoodsLinks.cs`.

## Documentation

How it works, its rules and its tests: [Gym goods and flowers](../../../../../docs/features/goods.md).
How the code is laid out, and how features meet: [Architecture](../../../../../docs/reference/architecture.md).

Maintained by the Real Life Overhaul maintainer.

# `Scripts/Goods`

Gym goods and flowers: four goods for the gym and fourteen potted flowers, made items of the game's own kind at its start, traded in its shops, on its shelves, by its wholesale stores, importers and rivals in a city, and kept out of the places of a save's file where the game without the mod would trip over them.

## Read first

- `GoodsCatalogue.cs`: the goods, their prices, seasons, holidays, where each is sold and the shelves that show them (game-free).
- `GoodsRules.cs`: the holidays, the season and holiday factors and which rival shops stock which good (game-free).
- `GoodsLine.cs`: the journal of what a save's step did and the save's line of what it kept aside (game-free).
- `GoodsGame.cs`: the items, and a city's trade given and taken back. With its parts, the only files that touch the game:
  `GoodsGame.Looks.cs` (prefabs and pictures), `GoodsGame.Lists.cs` (the wholesale stores' and rivals' ranges),
  `GoodsGame.Save.cs` and `GoodsGame.Load.cs` (a save and a load), `GoodsGame.Strip.cs` (the goods out of a save for good).
- `GoodsLook.cs`, `GoodsShelf.cs`: the components on a good that is put down and on a shelf that shows goods.
- `GoodsDirector.cs`: the city's once-a-second look, the day's ratios and ranges, the look after a save.

## Documentation

How it works, its rules and its tests: [Gym goods and flowers](../../../../../docs/features/goods.md).
How the code is laid out, and how features meet: [Architecture](../../../../../docs/reference/architecture.md).

Maintained by the Real Life Overhaul maintainer.

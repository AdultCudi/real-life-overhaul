# `Scripts/Amenities`

Parks and courts on Uptown's and Cedar Heights' empty land: a green square on each of the three landmark blocks while their landmark waits, and a pocket park, a basketball court or a playground on each of the thirteen open runs of land for sale. Every piece is copied from the game's own, laid with Uptown's parks behind the loading screen, and goes the second the land under it is somebody's.

## Read first

- `AmenityRules.cs`: every plot and piece, and the one rule of giving way, game-free (checked by EconomyCheck's `AmenityChecks.cs`).
- `AmenityGame.cs`: the only file that touches the game's scene.
- `AmenityDirector.cs`: the second's look at the claims, and the registration with Uptown's ground (`GroundDirector.Amenities.cs`); `AmenityDirector.Crowds.cs` the people at the squares and the standing hoops; `AmenityCrowds.cs` their rules, game-free.

## Documentation

How it works, its rules, its tests: [Parks and courts on Uptown's empty land](../../../../../docs/features/amenities.md).
The district it stands in: [Uptown](../../../../../docs/features/uptown.md). The landmarks it waits for: [Uptown's landmarks](../../../../../docs/features/landmarks.md).

Maintained by the Real Life Overhaul maintainer.

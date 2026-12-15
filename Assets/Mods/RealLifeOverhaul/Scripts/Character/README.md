# `Scripts/Character`

Character quality: the detailed player in the city, the people they know in the same detail up close, a scalp under the player's hair, the hair finish, character-screen lighting, and the mod's garments in the game's own clothes grids.

## Read first

- `CharacterQuality.cs`: the entry points (city, character creation).
- `CharacterCatalogue.cs`: the new looks on offer, and whose picks they are.
- `ModLooks.cs`: the scalp underlay and any picked look on the characters that show the player.
- `PersonDoubles.cs`: the people the player knows in the game's detailed character, three at most. `PersonDouble.cs` is one of them, `PersonDoubleRules.cs` the arithmetic (game-free), `PersonDoubles.Tests.cs` the test that measures what they cost, `CharacterBridges.cs` who they are.

## Documentation

How it works, its rules and its tests: [Character quality](../../../../../docs/features/character.md).
How the code is laid out, and how features meet: [Architecture](../../../../../docs/reference/architecture.md).

Maintained by the Real Life Overhaul maintainer.

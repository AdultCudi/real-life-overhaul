# `Scripts/Economy/Holding`

The holding company: a group of the player's businesses under one head office at an HQ, its pool that covers a weak business, the head office's cost, the monthly board, mergers and demergers with their clash and integration, the four synergies, a rival's business or a startup bought and held or merged in, and the paper drafted in the Group app and signed at the HQ's desk.

## Read first

- `HoldingCatalogue.cs`: every number with its unit and reason.
- `HoldingRules.cs`, `HoldingRules.Deals.cs` and `HoldingRules.Price.cs`: the rules, the group's, the mergers' and synergies', and the purchases' (game-free).
- `HoldingDirector.Acquire.cs`: what the Deals page offers, the purchase drafted and signed, how it joins, the race and the startups held.
- `HoldingDirector.cs`: keeps it going.
- `HoldingGame.cs`: what is read from and done to the game.

## Documentation

How it works, its rules and its tests: [Economy: the holding company](../../../../../../docs/features/economy-holding.md).
How the code is laid out, and how features meet: [Architecture](../../../../../../docs/reference/architecture.md).

Maintained by the Real Life Overhaul maintainer.

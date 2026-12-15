# `Scripts/Universities`

The player's private universities: an academy of the player's chartered at its owner's desk, run from the Campus app's Universities tab and the three desk sessions (founding it, the term board, graduation day), marked on results day and judged by the council, with what it earns and where it ranks among the city's five other universities moving Standing. The league is run by the council and the education trusts by the same rules, and the City Ledger prints its table.

## Read first

- `UniversityRules.cs`: every rule, game-free (checked by EconomyCheck's `UniversityChecks.cs`); `UniversityLeague.cs` the city's other universities (their catalogue, their owners' weekly levers, the market in and out of a Going Public session, the chartering of the later one; checked by `UniversityLeagueChecks.cs`); `UniState.cs` its records, `UniversityStore.cs` the save's line, `UniversityKinds.cs` the three desk session kinds.
- `UniversityDirector.cs`, then its parts: `.Day` (the academies read, a day's pass), `.Market` (the charter and the levers), `.Sessions` (the three kinds' callbacks), `.Paper` (the City Ledger's pieces), `.Tests`.
- `UniversityGame.cs`: the only file that touches the game's registrations, employees, clock and money.

## Documentation

How it works, its rules, its tests: [Private universities](../../../../../docs/features/universities.md).
The desk sessions it holds its kinds in: [Desk sessions](../../../../../docs/features/desk-sessions.md). The schools whose calendar it shares: [Birchwood School](../../../../../docs/features/schools.md).

Maintained by the Real Life Overhaul maintainer.

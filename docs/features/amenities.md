# Parks and courts on Uptown's empty land

## In a sentence

The district's empty ground is no longer bare: while a landmark waits, its block is a green square with paths, a plaza, benches, lamps and a lawn of trees, and each of the thirteen open runs of land for sale is a pocket park, a basketball court or a playground, all copied from the game's own pieces, and every piece gives way to the land under it the moment somebody has that land.

## Where the code is

- Folder: [`Scripts/Amenities`](../../Assets/Mods/RealLifeOverhaul/Scripts/Amenities/) (namespace `RealLifeOverhaul.Amenities`). Read first: `AmenityRules.cs` (every plot and piece, game-free), then `AmenityGame.cs` and `AmenityDirector.cs`.

```
AmenityRules         game-free: the three squares and thirteen runs, each plot's pieces (kind, middle, turn, footprint, the lots under it),
                     the one rule of giving way (Gone), the plot's lots, a number mixed from the plot standing in for chance
AmenityBridges       what it asks of the rest of the mod (is a lot somebody's, can that be read yet); filled by Wiring.AmenityLinks
AmenityGame          the one file that touches the game's scene: finds the game's pieces (GamePieces), copies them, lays the paving, takes a piece away
AmenityDirector      the second's look: pieces over land somebody has go; the first look behind the loading screen; the registration with Uptown's ground
  .Tests             the test entry, one "Uptown check (amenities)" line
  .Cost              the frame cost test: the frame with the pieces and with them put out of the picture
AmenityText          the test notices' locale keys
AmenityGuide         the feature list's entry: the option, its reload, the Guide's figures, the test
```

The laying is called by Uptown's ground director with the parks (`GroundDirector.Amenities.cs`: three hooks the amenities fill in at game start), so it is behind the loading screen and before the walking ground grows round the pieces.

## The plots

All of it is fixed data from the plan's lots (`LayoutRules`), the same on every machine.

- **Three green squares**, the landmarks' own blocks 110, 111 and 113 (each a whole block of 8 or 9 lots, 70 by 85 to 89 m). Paths 3 m wide run from the west street to the east street and from the south end (4 m short of the block's edge: the first block backs on 1st Avenue's buildings) to the avenue. The first has a plaza of 17 m with the game's statue, the second a plaza of 22 m with the fountain, the third a maple at the hub of four paths on a lawn. Each has eight benches (four round the middle facing it, four along the paths facing them), six lamps, three bins, about ten bushes and a lawn of 12 to 22 trees on a jittered grid, none within 2.5 m of a path or 3.5 m of the block's edge.
- **Thirteen open runs** (five single spaces on a block's west street, 35 m back and 36 to 41 m along it), in the plan's order, run number n a **pocket park** (n modulo 3 is 0), a **court** (1) or a **playground** (2): five, four and four.
  - The pocket park: a path 2.4 m wide from the street's edge to a paved seat of 7.2 m with two benches facing each other, two lamps, a bin, four trees and four bushes.
  - The court: two of the game's half courts back to back, each with its hoop in from its baseline facing in (the same measures as Birchwood's court), the game's playground fence round them with a gate of 3.6 m on the street's side, a path of 3 m to the gate, two benches, a lamp, a bin and two trees.
  - The playground: the game's climbing frame in a square of the game's fence with a gate on the street's side, a path to it, two benches, a bin, three trees and bushes.
- **604 pieces** in all (the cap is `AmenityRules.PiecesMost`, 800): 153 on the squares' ground (55, 44 and 54), and on the runs' 15 in a pocket park, 52 at a court and 42 at a playground. Every piece is the game's own (trees, bushes, bench, bin, lamp, statue, fountain, half court, hoop, fence module, post, climbing frame) or a flat quad of its pavement material.

## Giving way

A piece lists every lot of the plan its footprint touches (`AmenityPiece.Lots`, never empty). It stands only while none of those lots is somebody's (`AmenityRules.Gone`): the player's land, a project or a development of the construction game, a building of the district on it or finished there, or a landmark's works begun on its site (`LandmarksDirector.WorksOn`, from the stage Building, the whole square at once). Once a second, while pieces stand and the district and the construction game's records are read, the director reads each of at most 91 lots once and takes away every piece with a claimed lot (`AmenityGame.Remove`: the object and a paving's mesh destroyed). The walking meshes keep the cut a fence or a tree left until the next load, inside land that is somebody's now. Pieces are never added in play, and nothing is saved: what stands is worked out from the plan and the claims, so a save from before loads unchanged, and a loaded save with land already claimed has those pieces put away in the game's late call, behind the loading screen.

One space of a run bought takes the pieces over that space and leaves the rest of the run as it was; a court may lose half its floor and a bench while its other half stays. Landmark blocks stay green squares while the landmark waits (also for good with the landmarks' option off) and go whole when the works begin.

## What is not built

- Plots in the game's own districts: the mod has no list of their empty plots, and a game update moves them.
- Land the player or a rival holds, or a developer: never dressed, and a piece over it goes.
- The tennis court of the game: whether a copy plays is known only in a game run.
- People at the courts and benches (the game's pedestrians standing there) and "Shoot hoops": stage 3 of this job. The pedestrians' walking ground covers pavements, the parks' paths and the campus only, and putting it over land that is later claimed would let people walk into buildings, so the crowds are stage 3's to place with their own rule.

## Option, saves, Going Public

- **Parks and courts on Uptown's empty land** (`uptown_amenities`, on by default, `Settings.UptownAmenities`, takes the next load). Off, nothing is laid and the ground is bare as before.
- No save field: the plots are derived from the plan and the claims.
- Going Public: laid from fixed data on every machine, nothing sent, nobody else's land touched; a claim is read from the machine's own records.

## Self-check lines, tests and offline checks

- **Test** (Options > Tests): **Uptown: parks and courts** writes `Uptown check (amenities): ... PASS` with Developer diagnostics on (plots and pieces laid against planned, standing, gave way, the game's pieces found, none standing over land somebody has), and shows a notice.
- **Test** (Options > Tests): **Uptown: frame cost of its parks and courts** (a check of the test run, at an open lot of the first block): the frame measured for 4 s with the pieces standing and 4 s with the one holder put out of the picture, within 120 m of a plot, against +0.5 ms; one `Uptown check (amenities frame cost): ... PASS` line. The pieces are shown again however it ends.
- The load's line says `Uptown: the parks and courts on the empty land: 16 of 16 plots laid (604 of 604 pieces ...) in N ms`, and with Developer diagnostics on a look that puts pieces away writes `Amenities check (giving way): ...`.
- "What is this ground?" adds how many pieces of a park, court or playground stand on the lot to Player.log's line.
- Offline, EconomyCheck `--amenities` (`AmenityChecks.cs`, also in the whole suite): the plots and their kinds, the pieces inside their ground and off each other, no tree on a path, the lots under every piece, the walking ground flooded from the street's edge to every bench, plaza, court and frame, the gate, giving way (none, all, one space, never another plot, the whole square at the works), the same twice, the frame cost's bound and the nearest plot, the sources and the texts.

## Not verified without the game

How the pieces look on the lots' ground; whether the walking meshes grown round them leave every bench and gate reachable by the player; the cut left in the walking meshes where a piece was taken away; the game's pieces being found by name at the owner's build (a missing one leaves its plot out and says so in Player.log); the frame cost test's figure (604 more pieces of the game's own, static, with LODs; the test measures it at an open lot, and the cap of 0.5 ms is a bound chosen like the copies' own, not a measurement).

# Districts

## In a sentence

The district view on the city map: ten layers in its filter list tint each district, with a key, a card and the districts in order.

## Where the code is

- Folder: [`Scripts/Districts`](../../Assets/Mods/RealLifeOverhaul/Scripts/Districts/).
- Read first: `DistrictRules.cs` (the layers, bands and colours, game-free: EconomyCheck runs it), `DistrictView.cs` (the one component) and `DistrictBridges.cs`.

| File | What it is |
| --- | --- |
| `DistrictRules` | the layers, their scales and five bands, the colours, the key's ranges; DistrictLog, the crimes reported by district (game-free: EconomyCheck runs it) |
| `DistrictBridges` | what it asks of the others, one reading per district (Wiring/DistrictLinks fills them in) |
| `DistrictGame` | everything it touches of the game: the map's district zones and their colour, the figures from the buildings, the mouse on the map |
| `DistrictPanel` | its window, a copy of the map's filter window beside it: the key, the card, the districts |
| `DistrictView` | the one component: the layer ticked (Core/MapPlaces.RegisterChoice), the map's opening and the day, the tint, the card, the crime log; the test buttons |
| `DistrictMonths` | the month's snapshot of every layer's figure, kept in the save once a calendar month, 12 at most, for "change this month" (game-free: EconomyCheck runs it) |
| `DistrictView.Kit` | the page on the map's dock (`Ui/MapDock`) and the names with their figures over the districts, in place of the old window while its switch is on |
| `DistrictGuide` | its options block and its feature entry (Guide figures from the rules) |

## How it talks to other features

- `Wiring/DistrictLinks.cs` gives one reading per district: the city's economy's income and footfall, Standing, the player's power and water and internet, and the council's building sites and voters.
- The layers are rows of the map's filter list through `Core/MapPlaces.RegisterChoice`; see [Map places](../reference/map-places.md).

## Logos for the names the mod gives

- The game finds a business's logo by its name, in its own files. The names the mod gives the shops of the mix and the leases of the office lots are in none of them, so every billboard and sign that came to one showed the game's "not found" picture, a question mark on a white oval. `Core/NameLogos.cs` has the game's own logo maker draw each such name once a session (a look from the name in `Core/NameLogoRules.cs`: one of eight colour sets, a font and a shape of the business's type) into the game's temporary folder, puts the result in the game's own cache of logos, and draws the billboards showing that business and the signs of its buildings again. The player's own businesses are the game's to draw and are never touched.

# Character quality

## In a sentence

Character quality: detailed player in the city, the people they know in the same detail up close for who switches it on, a scalp under the player's hair, character-screen lighting, and the mod's garments in the game's own clothes screens.

## Where the code is

- Folder: [`Scripts/Character`](../../Assets/Mods/RealLifeOverhaul/Scripts/Character/). The looks themselves are built by the asset pipeline in [`CharacterAssets`](../../CharacterAssets/README.md).
- Read first: `CharacterQuality.cs` (the entry points), `CharacterCatalogue.cs` (the looks on offer) and `ModLooks.cs`; for the people the player knows, `PersonDoubles.cs`.

| File | What it is |
| --- | --- |
| `CharacterQuality` | entry points (city, character creation); hair, looks and textures on every change of look, options |
| `CharacterCatalogue` | the new looks on offer (one row each); the picks, which belong to one character (the one being created, or the loaded save's: never PlayerPrefs) and give way, per kind, to a piece picked in the game's own screens |
| `GridLooks` | the mod's garments as entries of the game's own grids (Torso, Legs, Feet) with their colourways in its colour row: the creator's starter garments, the clothes screen's wardrobe and shop |
| `ModAssets` | the asset bundle: read once in the background, bind poses taken from the game's head mesh |
| `ModLooks` | puts the scalp underlay (and any picked look) on the characters that show the player; undoes itself |
| `PlayerDouble` | the player drawn with the game's detailed character set, posed from the player's skeleton |
| `PersonDoubles`, `PersonDoubles.Tests` | the people the player knows drawn the same way while they are close: the frame's work, the one step a frame behind a loading or black screen, the self-check lines; and the measuring test of the options page |
| `PersonDouble` | one of them: the copy, the dressing from their light body, the pose, and which of the two is on the picture |
| `PersonDoubleRules` | from how far away, who gets one of the three bodies, what a covered frame does, the budgets; game-free, checked by NavCheck |
| `CharacterBridges` | who the player knows and their light body made ahead: the two doors `Wiring.KnownPeopleLinks` fills |
| `HairLook` | puts the hair finish on the hair and beard of the characters that show the player; undoes itself |
| `HairWearers` | whose a drawn renderer of strand hair is, for the search behind the black screen at a door; game-free, checked by NavCheck |
| `HairFinish` | what a finished hair layer is (depth prepass, strand maps, gloss from the colour); game-free, the HDRP preview compiles it too |
| `CharacterLighting` | fill and rim light for character creation and the shop preview; undoes itself |
| `CharacterTools` | telling the two character sets apart, copying one inertly, sharper textures |

## How it talks to other features

- Leisure sells the mod's garments at the clothes rack ([Leisure](leisure.md#clothes)); the character creator offers the Everyday tier.
- Characters' looks for the street's people are built by `People/Looks`; when and how often is in [Performance](../reference/performance.md#when-characters-looks-are-built-peoplelooks).
- The people drawn in detail come from [family life](family.md) (the partner, and Mom at the wedding), the [social life](social.md) (friends and dates the player has met) and the [roommate](home.md), through `CharacterBridges`. The three casts stay the owners of the light bodies; each has a `Ready` that makes and dresses one on its shelf before it is put out.

## The people you know, in detail

The option **Detailed people you know** (`character_high_detail_people`, off to begin with, no reload needed) draws the people the player knows with the game's own detailed character while they are close, as the player's own figure is drawn. No body, face or garment of it is the mod's: each is a copy of the character the game photographs contacts with, dressed by the game's own code. Their hair gets the finish the player's has (`HairLook`).

- **Who.** The partner, Mom at the wedding, a friend or a date the player has met, and the roommate. Never a stranger, an official, a wedding guest or staff. Three at most (`PersonDoubleRules.Most`): three can be waiting at once, and no scene puts more than two of them close together.
- **When they are made ready.** Behind the loading screen and behind the game's black screens (a door, a journey, a night, the wedding), one step a frame: their light body on its shelf, a copy, a dressing. A copy or a dressing takes tens of milliseconds and cannot be cut finer, so none is ever made in play, and one black screen holds a quarter of a second of them. The engine has work of its own the first time a mesh is drawn, so whoever has just been dressed stands before the camera for that one covered frame and is taken back as the next one begins: they are not drawn for the first time as they come near. What is left waits for the next black screen, and whoever is not ready is in the simple model, as everybody was before.
- **From how far away.** From 9% of the picture's height until they fall under 7%: 18.7 m and 24.0 m at the 55 degrees of the on-foot camera. Not from 1.5 m behind the camera.
- **The light body stays the person.** It walks, holds things, is talked to and casts the shadow. Of its renderers only the merged mesh is kept off the picture, and only while the detailed one is on it, posed from the light one's skeleton in the same frame.
- **The face** is the one on their contact picture, rolled from the same seed on the same character. Somebody whose look was kept from the street (`PersonLooks`) has the game's plain face, as on their picture. Eyes that no look gives a colour are dark brown.
- **Who stays in the simple model.** Somebody met by chance, and somebody in other clothes since (the partner when the wedding is over), until the next black screen. Somebody whom no camera has drawn behind a screen yet, until one has. Everybody, while the hair finish is still to come: nobody is dressed before it, as they would get it later, in play. Somebody wearing a piece the detailed set does not have, or whose two skeletons do not line up within 0.25 m, as long as they wear that look.
- **A fault** switches this off alone for the session, with everybody in the simple model in the same frame and every copy switched off, one left half dressed too: the player's own figure and the hair go on. A fault while a light body is made ahead switches none of the three casts off.
- **Saved and sent: nothing.** It is how this computer draws them, in a Going Public session too. What the features keep of these people says who they are and what they wear.

`PersonDouble` has a pairing of the two skeletons and a pose copy of its own, written as `PlayerDouble`'s are. What is put right in one belongs in the other too.

What it costs is in [Performance](../reference/performance.md#what-a-person-in-the-detailed-model-costs-characterpersondoubles).

### Log lines

The first of each kind in a session is always written, with Developer diagnostics off too, and so is a later FAIL of a dressing, a pose or a screen; the rest needs Developer diagnostics on. They name a role, never a person. The F9 report has the same for everybody made, with the reason for each who is not drawn.

| Line | What it says, and when it is a FAIL |
| --- | --- |
| `Detailed people check (made)` | a body was copied, and how long that took (no verdict) |
| `Detailed people check (dressed)` | whose it is now, how long it took, and what it comes to: renderers, draws, triangles, bones. FAIL with a piece missing, under 24 bones, over 16 renderers or over 100,000 triangles |
| `Detailed people check (pose)` | the largest distance between a joint of the one skeleton and of the other. FAIL over 0.25 m, for somebody of ordinary size |
| `Detailed people check (loading screen)`, `(black screen)` | the steps taken behind one screen and the slowest, how many people were drawn for the first time behind it, and the longest frame of those, with the game's own work in it. FAIL if a step was taken in play, if a frame with more than one step went over 2 ms, over 250 ms behind one black screen, or if no camera draws anybody behind a black screen: they would stay in the simple model |
| `Detailed people check (drawn)` | as the last of them goes: the most at once, and the mod's own work a frame. FAIL over 0.1 ms on average |
| `Detailed people check (cost)` | the answer of the measuring test |

### The measuring test

On the options page under Troubleshooting, Test tools (there with **Show test tools** on, under Diagnostics): **Measure what detailed people cost here (about 20 seconds)**. Close the menu and stand still beside one of them. It shows everybody in the simple and in the detailed model in turn, seven windows of two seconds, reads the engine's own frame timing, and says in a notice and in the log what each person adds to a frame. PASS is up to 0.2 ms of the main thread and 0.5 ms of the graphics card a person; NOT SHOWN where a figure is over that by less than the pairs disagree, and the notice then asks for another run instead of giving figures; NOT JUDGED where the engine gives no time, and the notice says so. Run it alone: the graphics' own measuring test changes the picture meanwhile.

### Not yet seen in the game

- What a copy, a dressing and a first draw take, and so how much longer the first door is; what a person costs on a real graphics card.
- Whether the camera draws behind the loading screen. Where it does not, the line of the loading screen says so, and the first door does the first draws.
- The face of somebody met in the street beside another such friend: both have the game's plain face.
- Whether the change of model at 18.7 m catches the eye.
- Hands with a cup or a bouquet, a sofa, a table, a bed, the proposal, the wedding, a kiss, somebody knocked down, somebody getting into the car.
- Beside a vehicle the game fades people: the light body fades and the detailed one does not, as with the player's own figure.

## Rules for looks

- A look is accepted in the HDRP preview (`CharacterAssets/preview.ps1`), next to the game's own, at play distance and close up, never in Blender; code that decides how a look is drawn is kept game-free and listed in `CharacterAssets/PreviewProject/shared_sources.txt`, so the preview runs it too.
- New looks are meshes and textures only, in the one asset bundle, loaded once per session in the background.
  Materials are always copies of materials the game is already drawing with (never change shader keywords on them), only for the characters that show the player, and with a row in `Character/CharacterCatalogue`.

  The player's picks are kept by id in the save's modData, per save; a pick never outranks a piece the player then picks in one of the game's own screens (`CharacterCatalogue.Observe`).

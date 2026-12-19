# Prop assets

The props the mod places itself (cordon, stretcher, police and paramedic equipment, accident and crime-scene
dressing, and everything since), shipped with the mod as two asset bundles: the first modelled by script in Blender,
the second modelled by hand in Blender and exported (see "The bundles"). Parallel to `CharacterAssets\` and
independent of it: own scripts, own Unity project, own bundles.

```
sets.json                 THE BUNDLES: one row each, with its source, its limits and whether it takes new props
build.ps1                 everything, start to finish, every bundle (see below)
build_bundle.ps1          only the last step: a build folder -> its asset bundle, the check that it loads, its contents list
contents\<bundle>.json    what each shipped bundle holds (props, triangles, atlas, SHA-256), written with it (committed)
models\<id>\              the second bundle's props: a Blender export each (see "Adding a prop from Blender")
scripts\
  sets.py                 the bundle being built (PROPS_SET), its folders and limits, and the rules on its ids
  models.py               reads the models of a bundle: lists their pictures for the atlas, and builds each as a prop
  contents.py             writes contents\<bundle>.json once Unity has built the bundle
  test_models.py          two made-up models (a .glb and an .fbx) for build.ps1 -Test, which ships nothing
  atlas.py                paints a bundle's texture atlas (surface finishes, lettered faces, models' pictures) and says where each region is
  prop_kit.py             the modelling kit: box, lathe, tube, prism, loft, grid; atlas mapping; export; preview renders
  props.py                THE PROPS: one function each, and the list with triangle budgets
  city_props.py           the city-life props (tools, things carried, the coffee cart): same rules, listed by props.py
  life_props.py           the second round (things held, pushed and worn, job props, street furniture): likewise
  props_<name>.py         the later rounds, a module each (civic, service, events, everyday, garage, family, site, tow), with its
  paint_<name>.py           own painting module (what it adds to the atlas) and
  checks_<name>.py          its own measurements for check_life.py
  scenes.py               whole scenes made of the exported props: previews\scene_<name>.png
  build_props.py          builds every prop into build\ and renders previews\
  newer_props.py          ships props remade since the bundle was last built beside it (Bundles\props_newer), while Unity cannot build it
  check_life.py           measures the handles and heights that animation clips rely on; the build fails if one has moved
  overview.py             stacks preview sheets into one image
UnityProject\             a bare 2022.3 project whose only job is to turn a build folder into its bundle
previews\                 a render of every prop, and of a whole scene (committed: look at them)
CREDITS.md                source and licence of every asset
_reference\ _tools\ build\ build_*\     generated, git-ignored
```

## Run it

Needs Blender (`winget install BlenderFoundation.Blender`; made with 5.2) and Unity 2022.3.62f2 (the game's
version). The game is not needed. Then:

```
powershell -File PropAssets\build.ps1
```

It installs Pillow into `_tools\pylib` (nothing system-wide), then for each bundle of `sets.json` in turn paints its
atlas, builds every mesh into its build folder (`build\`, `build_2\`), renders `previews\`, builds
`Assets\Mods\RealLifeOverhaul\Bundles\<bundle>`, loads it back as a check and writes `contents\<bundle>.json`
(about two minutes a bundle, most of it Unity). `-Set second` builds one bundle; `-SkipPreviews` and `-SkipBundle`
shorten it. `-Test` makes two models in Blender, exports them as `.glb` and `.fbx` and takes them through the second
bundle's whole path into `build_test\`, Unity's load check included; nothing in `Bundles\` changes. The dotnet build
of the mod copies `Bundles\` into the installed mod folder. Commit each rebuilt bundle with its `contents\` list:
StandardCheck holds the one to the other by SHA-256.

**Look at the renders before committing.** `previews\<id>.png` shows the prop from the front and the back, then
beside a 1.8 m bar banded every 0.3 m. `scene_cordon.png`, `scene_cordon_street.png` and the `scene_*.png` of `scenes.py` (a precinct frontage, a bus stop
with its shelter and bus, a fire, a hotel frontage, a market, a film shoot, ...) show whole scenes. The
previews are drawn from the exported vertices, normals and UVs with the atlas's colour, metallic, smoothness and
occlusion, and nothing else: no Blender-only shading.

## How it is made

- **One atlas a bundle, two materials on each.** Every prop is one mesh with one material slot. All the props of a
  bundle share its `props_base` (the first's 4096 x 2048, colour) and `props_mask` (2048 x 1024, HDRP mask map:
  metallic, occlusion, -, smoothness). **Both sides of both must be powers of two:** Unity silently keeps any other size uncompressed
  (the 2048 x 1280 atlas shipped as RGBA32, 17.5 MB of video memory, not the 4.2 MB this file used to claim);
  the bundle check now fails if a texture is not BC7. The mod makes two materials on each bundle's atlas from the game's `HDRP/Lit` at run time, both instanced: `lit`, and
  `glow` (the same, lighting itself faintly in its own colours) for what must read at night. No normal map: the
  shapes carry chamfers and area-weighted normals instead, which is what gives the edges their highlight.
- **Swatches and decals.** A swatch is one surface finish whose patch gets dirtier towards the bottom; a part
  mapped onto it by height picks up grime and contact shadow where it meets the ground, with no unwrap. A decal
  is a painted face (the barrier board, a badge). The tape's row spans the whole atlas so it tiles along U. A swatch
  is 40 x 80 pixels (it was 56 x 96 until the tow truck and the tech buildings filled the atlas): it is read 7 px in from
  its edges, and a plain finish with its grime needs no more.
- **No colliders, scripts or materials in the bundle**, meshes are not kept readable, textures are BC7 with
  mipmaps. `PropLibrary` does nothing per frame.

## The bundles

`sets.json` lists the props bundles, in the order the mod reads them. Each has its own source folder, its own build
folder, its own atlas and its own limits; the build, the mod's `Core/PropLibrary` and StandardCheck (RLO-PERF-016) all
read that one table.

| bundle | source | takes new props | triangles | atlas | disk |
|---|---|---|---|---|---|
| `reallife_props` | the procedural modules (`scripts\props.py` and its modules) | **no**: closed, it keeps what it has | 130 000 | 4096 x 2048, fixed | 16 MB |
| `reallife_props_2` | `models\<id>\`, one Blender export each | **yes** | 100 000 | grows by powers of two from 256 x 256 to 2048 x 2048 | 8 MB |
| `reallife_props_site` (the set `site`) | the procedural modules `build` and `landmarks`: the building sites' props and Uptown's stadium | no: closed | 12 000 | 1024 x 512, fixed | 1 MB |
| `reallife_props_pets` (the set `pets`) | `models_pets\<id>\`, made by `scripts\make_pets.py`: the pets, moved by bones, and the things of their homes | no: closed | 45 000 | grows up to 2048 x 2048 | 6 MB |

**Which bundle a prop goes in.** A new prop goes in the second bundle (the last open row of `sets.json`; the `site` and `pets` rows after it are closed). A prop of
the first stays where it is; the build refuses a new id in a closed bundle. A prop's id is unique across the bundles:
the build refuses an id another bundle's `contents\` list holds, the mod uses the earlier bundle's if two ever did,
and StandardCheck fails on it. Callers never say which bundle: `PropLibrary.TryGet(id, ...)` looks in all of them.

**What the second costs.** Its atlas is as small as its props allow, so it costs video memory only for what it
holds (BC7, one byte a pixel, a third more for the mipmaps; the mask is half each way):

| atlas | colour | mask | in all |
|---|---|---|---|
| none (no props: what ships until the first model) | 0 | 0 | 0 |
| 512 x 512 | 0.33 MB | 0.08 MB | 0.4 MB |
| 1024 x 1024 | 1.3 MB | 0.3 MB | 1.7 MB |
| 2048 x 2048 (its limit) | 5.3 MB | 1.3 MB | 6.7 MB |

A 256 px picture is enough for a hand-held prop and 512 for a large one, so the full atlas holds some thirty to sixty
props; 6.7 MB beside the first bundle's 14.0 MB. Its 100 000 triangles are about 15 MB of meshes at most (the ten buildings it holds now, 83 786 triangles, are 12.8 MB in memory and 1.9 MB on disk). A missing
second bundle (an older install) costs nothing: the mod writes one warning and its props are drawn as their plain
shapes, as for any prop it lacks.

**Shipped.** The build copies all of `Bundles\` into the mod, the installer and the zip take the whole mod folder,
and the Workshop upload takes the release's whole folder; `INSTALL.md`, `RealLifeOverhaul.Build\Workshop\UPLOAD.md`,
the Workshop credits and `docs\reference\folder-map.md` name every bundle. StandardCheck holds all of it.

## Buildings: a model that draws with the game's own materials

A building is too big and too plain-walled for the atlas: brick, roofing and glass should look like the game's own, and tile
by the metre. A model's `<id>.json` therefore lists slots that the mod draws with a material of the game's, found by name at
run time, and the rest stay swatches of the atlas:

```
"game": {"swatch_brick": {"kind": "brick", "tile": 1.65}, "swatch_roof": {"kind": "roof", "tile": 4}, "swatch_glass": {"kind": "glass", "tile": 2}},
"split": [{"slot": "swatch_glass", "above": 7.5, "kind": "fence", "tile": 6.5}]
```

- **Kinds** are `brick`, `roof`, `glass` and `fence` (`models.py` GAME_KINDS, the same list as `CampusLookRules.Kinds`); the mod's
  `CampusLookRules.GameNames(kind)` names the game's materials of each, best first (Build 3682: `M_Bricks_01`, `M_Roof_02`,
  `M_GlassBlueHue`, `M_FenceWire_Occlussion`). A kind the game has none of is drawn as a plain colour, the model's own.
- **`tile`** is the metres one repeat of the game's picture covers. The model carries its UVs at world scale on its **second UV map**
  (1 unit a metre, box projected: it is exported as TEXCOORD_1); the build divides them by `tile`, so the picture repeats as the game's own
  walls do. The first UV map is ignored for these slots, which have no atlas region.
- **`split`** draws a slot's faces above a height (metres, Blender's Z) with another kind: the rooftop fence of the junior block is the model's
  glass slot, so the faces of it above 7.5 m become chain-link.
- **Submeshes.** The mesh gets one submesh for the atlas (all the swatch slots together, always the first) and one for each kind
  used, in that order; the catalogue row lists them as `parts` (`game`, a stand-in colour, metallic, smoothness, triangles), and the
  contents list carries `game` and `triangles` per part. One submesh is one draw call: a building is **4 or 5** (the atlas, brick, roof,
  glass and, for the junior block, the fence). The tangents are computed in the bundle (the game's materials use normal maps).
- **The mod** asks `PropLibrary.TryGetBuilding(id, ...)` for the mesh, the atlas material and the parts, finds each kind's material
  once, behind the loading screen, with one search of the game's materials in memory by name (never a scene search in play), and draws
  the mesh with an array of the atlas's material and the game's. Shared materials only; nothing is made per building.
- **Why not bake brick into the atlas?** An atlas region is drawn once and never tiled: a metre of brick would need a picture a
  metre wide, and a 40 m wall a 4096 pixel one, or a repeat the shader would have to be taught. The game's own brick is already in memory,
  tiles by its UVs, has its normal map, and costs one more draw call.
- **Orientation.** A model made for a plot keeps the front it has: **its front looks along -Z** in the mod (the plot's front, as
  `CivicWorks.StartPlot` has it), the origin the middle of the front wall's foot, the building extending back along +Z. That is a
  glTF front of +Z, so a building is exported as it is; nothing turns it. (A prop's front is +Y/+Z as the next section says; a building
  is the exception, its code (`Schools/CampusLookRules`) knows where its door and its walls are.)

The pipeline refuses nothing for a building's size: models up to 80 m a side (the glass corner tower's mast is 71 m) and 100 000 triangles a bundle are allowed, and a mesh
stays under 65 535 vertices (the main school's 14 786 triangles are 28 208). Its check stays: the sum of the parts must equal the
mesh and the build and the bundle's verify step fail on an empty part, a missing stand-in colour or a submesh count that is not the row's.

## The corner buildings (build mode)

Seven buildings for the block corners of build mode (`Scripts/Corners`, CornerRules), each a look over the copy engine's building
of the right type: its own look hidden, its door moved to the model's entrance, the shop letters drawn live by the mod (the
business's name on the model's sign anchors). **Pivot: the street corner at ground level**; front A along +X facing -Z, front B
along +Z facing -X, the building in the +X +Z quarter (the mod turns it by a quarter turn for each of a block's four corners).
`swatch_brick` is the game's `M_Bricks_01` and `swatch_glass` the game's glass (`M_Glass`, else `M_GlassBlueHue`), the rest
the atlas's swatches. A model with no second UV map (the bodega's and the diner's exports) has each face box projected at world
scale by the build. No levels of detail: the build refuses `_LOD` objects (one mesh, the budget is the limit), and each building
is one draw for each material it uses: the atlas, brick and glass, three at most.

| id | size (m) | triangles | draws | uses | entrance |
|---|---|---|---|---|---|
| `corner_bodega` | 15.6 x 24.5 x 13.6 | 6 425 | 3 | shops (homes above) | the cut corner |
| `corner_bank` | 19.8 x 20.2 x 17.8 | 9 488 | 2 | offices, shops | the cut corner |
| `corner_deco` | 20.8 x 61.2 x 18.8 | 14 396 | 2 | offices | the cut corner |
| `corner_loft` | 17.6 x 31.8 x 15.4 | 10 297 | 3 | warehouses, shops | front A beside the corner |
| `corner_prewar` | 21.6 x 33.7 x 22.0 | 14 036 | 3 | homes | the cut corner |
| `corner_diner` | 16.1 x 10.6 x 14.4 | 2 730 | 3 | shops | the cut corner |
| `corner_glass` | 23.3 x 70.7 x 21.3 | 5 168 | 2 | offices | the cut corner |

## Props of the Garage in the second bundle

| id | size (m, Blender: X across, Y along, Z up) | triangles | pivot | used by |
|---|---|---|---|---|
| `car_roof_box` | 0.78 x 1.60 x 0.34 | 356 | the middle of the underside, on the roof bars' feet line; the nose along +Y | `GarageCar.Fit` stands one on the roof bars of a car that has roof boxes (`RoofCargoRules.Layout` scales it across by the box's width and along by its length, never in height) |

## Adding a prop from Blender

1. **Model it** in Blender, in metres at scale 1: X right, Y forward, Z up. **The prop's front looks along +Y** (in
   Blender's Front view you see its back), and **the origin is its pivot**, at the world origin: for anything that
   stands, the ground under the middle of its footprint. Apply the object's rotation and scale (Ctrl A) before
   exporting. Unity gets (x, z, y) on the way out, so +Y forward becomes +Z, as for every prop.
2. **One mesh, one painted material.** Bake everything painted into one picture (256 px a side for a hand-held prop,
   512 for a large one, 1024 at most) on UVs that stay inside 0..1: the picture is drawn once into the atlas, never
   tiled. Plain finishes need no picture: name the material `swatch_<name>` after a swatch of `scripts\atlas.py`
   (`swatch_paper`, `swatch_cardboard`, `swatch_aluminium`, ...) and the faces get that finish with its grime towards
   the bottom. Metallic and smoothness come from the material's own values, or from `<id>_mask.png` (R metallic,
   G occlusion, A smoothness) beside the model.
3. **Hard edges.** Mark sharp edges in Blender (or shade faces flat); edges sharper than 50 degrees are hard anyway
   (`"sharp"` in the settings changes that). Normals are made by the kit from those, area weighted, as for the
   procedural props: no normal map.
4. **No LODs, no collision, no rig.** Export one mesh at the detail it needs at street distance: the budget is the
   limit. Objects named `*_LOD1` and the like, or `UCX_`/`UBX_`/`UCP_`/`USP_` collision meshes, stop the build; a
   caller that must be hit gives the prop a box from `PropLibrary.SizeOf(id)`. Props are static (the pets' own set is the one with bones).
5. **Export** to `models\<id>\<id>.glb` (glTF binary, the default settings, +Y Up on, with its picture packed in) or
   `<id>.fbx` (the default settings, the picture beside it as `<id>.png`; the build reads either back in Blender, so the axes come out as they were made). The id is the folder's
   name: lower case letters, digits and `_`, new to every bundle. Beside it, `<id>.json`:
   `{"budget": 400, "material": "lit", "pivot": "ground centre", "note": "what it is and how the code holds it"}`
   (`"glow"` for what must read at night).
6. **Build**: `powershell -File PropAssets\build.ps1 -Set second`. Look at `previews\<id>.png`, then commit the model's
   folder, `Bundles\reallife_props_2` and `contents\reallife_props_2.json` together. Add a row for it below, in a
   section for the second bundle, and ask for it by id in code (`PropLibrary.TryGet`), with a plain shape for while it
   is missing.

## Budgets of the first bundle (kept by the build: it fails if a prop, or the total, goes over)

| | limit | now |
|---|---|---|
| triangles, each prop | its own budget, beside its maker in the `PROPS` lists | see the tables below |
| triangles, all props together | 130 000 | 115 384 (233 props on 232 meshes: the two-wheelers are in the bundle whole and in parts, the city bus and the tow truck in parts; `bicycle_road_pedal` is drawn with `bicycle_city_pedal`'s mesh). It was 127 186 for 271 before the clean-up of 26 Oct 2026 (below) |
| materials | 2, shared by everything | 2 |
| textures | one atlas: 4096 x 2048 colour + 2048 x 1024 mask, BC7 (the bundle check fails on anything else); the two road paint pictures | 14.0 MB of video memory (10.7 + 2.7, and 0.7 for the road paint), 248 regions, 82 % of the atlas used (94 % before the clean-up) (swatches are 40 x 80) |
| meshes in memory | | 6.3 MB |
| bundle on disk | 16 MB | 10.2 MB, loaded once per session, asynchronously |

**Why the ceilings went up** (they were 30 000 triangles, a 2048 x 2048 atlas and 9 MB for 77 props). The first two
rounds were things in a hand and a cordon. The later rounds are a police station's frontage, bus stops and a bus,
a fire engine, hotels, street events, home and social life, a garage and a building site: 240 props, among
them vehicle bodies of 3 700 to 6 300 triangles. None of it is drawn unless a feature places it, a placed prop is one
instanced draw call with one of two materials, and a scene shows a dozen at most: the totals are what sits in memory,
not what is rendered. Memory is the real cost: about 6.3 MB of meshes and 14.0 MB of texture, where the game's own
city uses gigabytes. The atlas doubled in width only (BC7 keeps it at one byte a pixel). It is closed now: new props
go in the second bundle, with an atlas and two materials of its own ("The bundles").

### The clean-up of 26 Oct 2026

38 props nothing used were taken out of the first bundle (`sets.json`, `removed`, lists them): no code, design data,
clip, branch or worktree named them, whole or built from parts. 29 atlas regions only they used (or none did) went
with them, and the tape's row was halved to 76 px (about 1000 px a metre each way; it was 2000, 8 % of the atlas).
`bicycle_road_pedal` was the same mesh as `bicycle_city_pedal` and is now drawn with it (an alias in the catalogue,
`ALIASES` in `props_garage.py`: callers did not change). Every other prop kept its geometry and its regions; only
where each region sits moved. Gained: 11 802 triangles (127 186 to 115 384) and 12 points of the atlas (94 % to 82 %).
Kept on purpose: `civic_lamp_blue` (unused pixels, but the blue lamp's paint names it); the meshes heavy for their
size (handcuffs, duty belt, the bikes, the wheels) are all seen from a step away or closer, where fewer sides show.

### Working on one module

`PROPS_DEV=name[,name]` makes `atlas.py`, the build and the checks use the base props and only those modules, and
`PROPS_BUILD=<folder>` sends everything they write to a folder of one's own (`PropAssetsuild_*` is git-ignored).
With both set, several people can work on a module each at the same time without the others' files having to be
whole. Previews of single props: `blender -b -P scriptsuild_props.py -- id id`. A module may list `SIDES` (see the
end of `props.py`): those props also get `previews\<id>_sides.png`, six views beside what they go over or who uses them.

## The building sites' bundle (the set `site`)

The first bundle is full (2,814 triangles and 6 % of its atlas left), so the building sites' props (`scripts\props_build.py`,
painted by `paint_build.py`) go in a second one, `Bundles\reallife_props_site`, with an atlas of its own: 1024 x 512 colour
and 512 x 256 mask, BC7, holding the shared swatches of `atlas.py` and the module's own finishes only. `PROPS_SET=site`
(`build.ps1 -Set site`) switches the scripts to it: `atlas.py` paints that atlas, `build_props.py` builds only the second set's modules, `build` then
`landmarks` (budget 12 000 triangles; 6 350 used, the atlas 69 %), and they write to `PROPS_BUILD` (`build_second\`, git-ignored). Unity builds it with
`build_bundle.ps1 -BuildFolder build_second -BundleName reallife_props_site`; `build.ps1` does all of it after the first
bundle. The mod reads it beside the first (`PropLibrary`: its props have their own two materials on its atlas), and draws
each prop's stand-in (`Scripts\Civic\CivicProps.cs`) while the bundle is not installed. Building it takes a Unity licence,
as the first does; the first bundle is not touched by it.

| id | size (m) | triangles | pivot and facing | use |
|---|---|---|---|---|
| `tower_crane_mast` | 6.0 x 40.0 x 6.0 | 600 | ground centre | the tower crane below its slewing ring (`props_site.crane_mast`) |
| `tower_crane_jib` | 4.0 x 22.4 x 40.1 | 868 | **the slewing ring's middle**; the jib along +Z | the rest (`props_site.crane_slew`), let down by the ring's 40 m: SiteDresser hangs it 40 m up the mast and the engine's Animation turns it about Y (`Scripts\Civic\CraneSlew.cs`) |
| `site_cabin` | 6.06 x 2.6 x 2.93 | 232 | ground centre; door and windows on +Z | the welfare cabin against the yard's fence (`PlotRules.YardSpots`) |
| `site_toilet` | 1.18 x 2.28 x 1.31 | 124 | ground centre; door on +Z | beside the cabin |
| `site_stack_blocks` | 1.2 x 1.04 x 1.0 | 336 | ground centre | concrete blocks on a pallet |
| `site_stack_timber` | 1.0 x 0.57 x 3.6 | 168 | ground centre; along Z | sawn timber on bearers |
| `site_stack_rebar` | 1.0 x 0.32 x 4.0 | 300 | ground centre; along Z | bundled steel bars |
| `site_earthworks` | 10.0 x 0.37 x 10.0 | 800 | ground centre | the dig, stretched over a frame's footprint (`PlotRules.EarthSpot`) |
| `hammer` | 0.16 x 0.34 x 0.03 | 120 | the handle's end; the handle up | the tool of the clip `hammer_nail` |
| `stadium_stand` | 10.0 x 15.0 x 12.05 | 1 332 | ground centre; **its seats face +Z** (the pitch) | Crest Field's main stands (`props_landmarks.py`): a section of nine rows, the back wall to the street with the district's band and two gates, a roof held by two masts and their ties; sections stand side by side north and south of the pitch, stretched along X (`Scripts\Landmarks\LandmarkRules.Stadium`) |
| `stadium_end` | 10.0 x 7.6 x 9.05 | 984 | ground centre; its seats face +Z | the end stands west and east: seven rows, open to the sky |
| `stadium_corner` | 8.8 x 9.5 x 11.8 | 236 | ground centre; alike from every side | a stair tower in each corner of the bowl, stood unturned |
| `stadium_floodlight` | 5.6 x 34.0 x 1.97 | 104 | ground centre; its lamp frame looks down towards +Z | a mast at each outer corner, turned to the middle of the pitch |
| `stadium_lamps` | 5.4 x 2.84 x 1.18 (34 m up) | 144 | the mast's pivot | the frame's twelve lamps, the **glow** material, stood where the mast stands |
| `stadium_pitch` | 52.0 x 0 x 48.0 | 2 | ground centre, 4 cm up | the field: grass in stripes, a pitch's lines and a running track (`paint_landmarks.py`'s `stadium_pitch`), stretched to the field the stands leave |

## The pets' bundle (the set `pets`)

The nine pets and the eleven things of their homes (`docs\features\pets.md`) are in a bundle of their own, `Bundles\reallife_props_pets`, with
an atlas of its own (2048 x 2048 colour, 46 % used). They are 34 254 triangles, and the second bundle has no room for them beside its buildings. The
set is closed: it takes what the Pets feature needs and nothing else. It is the one set with moving models (`"skinned": true` in `sets.json`).

- **Made by script, whole.** `scripts\make_pets.py` makes every model into `models_pets\<id>\` (`blender -b -P PropAssets\scripts\make_pets.py`, or
  `-- pet_bed pet_cat_` for some of them, by name or by a name's beginning). An animal (`pets_dogs.py`, `pets_cats.py`, `pets_small.py`) is written
  as soft shapes joined into one skin (`pets_sculpt.py`) and painted from the point in space each texel covers (`pets_coat.py`), so there
  is no seam where a leg meets the body, in any pose. The things are plain parts in the atlas's own finishes (`pets_kit.Part`).
- **Full colours, no tints.** Each breed and each cat's coat is a model of its own. The coats are matt (a smoothness of 0.06 to 0.14 in the
  mask); only eyes, noses and the like shine.
- **Bones.** `RIG` in `make_pets.py` is the one table of the joints; `Scripts\Pets\PetRig.cs` holds the same numbers and EconomyCheck `--pets` compares
  them. A mesh carries its bind poses and at most four bones a point (`skins.py`, checked again by the bundle's load check) and stays
  readable. The bones are plain transforms the mod makes and turns: there is no clip and no Animator.
- **After a change of the rig or of how an animal moves** (`scripts\pets_pose.py` and `PetRig.cs`, always both): `python PropAssets\scripts\pets_table.py`,
  and commit `pets_table.json`. EconomyCheck fails until it is done.
- **Build**: `build.ps1 -Set pets`. A closed set refuses an id its `contents\` list does not hold, so for a new one delete
  `contents\reallife_props_pets.json` first; the build writes it again.
- **Look at it**: `blender -b -P PropAssets\scripts\pets_preview.py -- <out folder> [dog_shepherd cat_tabby ...]` draws each animal from the built
  bundle's own meshes and atlas, standing, sitting, lying, walking, at its bowl and from the game's camera, on one sheet.
  `pets_look.py -- <out folder> <animal>` draws one while it is being sculpted, without a build.
- **In the mod**: `Scripts\Pets\PetBody.cs` draws an animal with one `SkinnedMeshRenderer` on the bundle's shared `lit` material (the game's `HDRP/Lit`, as
  every prop). Without the bundle each is a plain shape of two pieces.

| id | size (m) | triangles | pivot and facing | use |
|---|---|---|---|---|
| `pet_dog_retriever` | 0.27 x 0.71 x 1.26 | 4 692 | ground centre; the nose along +Z | a golden retriever, 0.55 m at the shoulder; 21 bones |
| `pet_dog_terrier` | 0.16 x 0.39 x 0.52 | 3 532 | ground centre; the nose along +Z | a white and tan terrier, 0.30 m at the shoulder; 21 bones |
| `pet_dog_shepherd` | 0.27 x 0.84 x 1.17 | 4 256 | ground centre; the nose along +Z | a shepherd dog with a black saddle, 0.60 m at the shoulder; 21 bones |
| `pet_cat_ginger` | 0.13 x 0.35 x 0.67 | 3 702 | ground centre; the nose along +Z | a ginger cat, 0.25 m at the shoulder; 21 bones, one set of joints for the three cats |
| `pet_cat_tabby` | 0.13 x 0.35 x 0.67 | 3 702 | ground centre; the nose along +Z | a grey tabby |
| `pet_cat_black` | 0.13 x 0.35 x 0.67 | 3 702 | ground centre; the nose along +Z | a black cat |
| `pet_hamster` | 0.09 x 0.08 x 0.16 | 2 064 | ground centre; the nose along +Z | a golden hamster; 6 bones |
| `pet_budgie` | 0.07 x 0.17 x 0.18 | 2 346 | the perch under its feet | a green and yellow budgie; 5 bones (body, head, tail, two wings) |
| `pet_parrot` | 0.14 x 0.34 x 0.42 | 2 842 | the perch under its feet | a red parrot with blue and yellow wings; 5 bones |
| `pet_bed` | 0.62 x 0.06 x 0.61 | 392 | ground centre | the cushion an animal sleeps on, scaled to it |
| `pet_bowls` | 0.46 x 0.10 x 0.26 | 248 | ground centre | water and food on a mat; the nose comes down to the food (`eat` in the rig) |
| `pet_food_bag` | 0.30 x 0.48 x 0.14 | 36 | ground centre | a sack of food beside the bowls, and on the pet counter |
| `pet_litter` | 0.42 x 0.10 x 0.32 | 24 | ground centre | the cats' tray |
| `pet_scratch_post` | 0.36 x 0.56 x 0.36 | 272 | ground centre | the cats' post |
| `pet_cage` | 0.50 x 0.32 x 0.34 | 976 | ground centre | the hamster's cage: its floor 0.095 m up, with a wheel, a little house and a bottle |
| `pet_birdcage` | 0.42 x 0.67 x 0.35 | 676 | ground centre | the budgie's cage, its perch 0.26 m up |
| `pet_perch` | 0.51 x 1.10 x 0.38 | 212 | ground centre | the parrot's stand, its bar 1.05 m up |
| `pet_ball` | 0.09 x 0.08 x 0.08 | 232 | the ground under it | a toy, at home and on the pet counter |
| `pet_bone` | 0.06 x 0.04 x 0.19 | 252 | ground centre | a dog's toy |
| `pet_lead_grip` | 0.09 x 0.01 x 0.09 | 96 | the loop's middle | the handle of the lead in the player's hand; the lead itself is plain pieces from there to the collar (`PetBody.DrawLead`) |

## Using a prop

```csharp
if (PropLibrary.TryGet("cone", out Mesh mesh, out Material material))
{
    filter.sharedMesh = mesh;               // shared: never change it
    renderer.sharedMaterial = material;     // shared: never .material, never a property block per instance
}
else
{
    // not loaded yet, bundle missing, or no such prop: build the plain shape as before
}
Vector3 size = PropLibrary.SizeOf("cone");  // bounds in metres, zero if unknown
```

`PropLibrary.Load(context)` is called when the city loads and `Dispose()` when it unloads (`Core\RealLifeOverhaulMod.cs`).
It reads every bundle of `sets.json` behind the loading screen, once a session; an id is looked up in all of them.
The load takes a moment: a prop built in the first second of a city gets `false`. Either build props when they
are first needed (the cordon and stretcher already do) or check `PropLibrary.Ready`.

Unity axes: X right, Y up, Z forward. All sizes are width x height x length (X x Y x Z) in metres. Use scale 1
unless noted. Ground props have their pivot on the ground at the centre of their footprint.

### Cordon

| id | size | triangles | material | pivot and facing | use |
|---|---|---|---|---|---|
| `cone` | 0.36 x 0.75 x 0.36 | 274 | glow | ground centre; round | accents round a wreck |
| `tape_post` | 0.38 x 1.10 x 0.38 | 188 | glow | ground centre; grip loop spans X | a cordon post. **Tape ties on at 0.95 m** (`SceneCordon.TapeHeight`), the post is 1.10 m (`PostHeight`) |
| `tape` | 0 x 0.075 x 1.0 | 4 | glow | centre of the strip; runs along Z; reads from both sides | scale Z to the span: the lettering stretches with it, so use only for short gaps |
| `tape_4m` | 0 x 0.075 x 4.0 | 4 | glow | as `tape` | four repeats of the lettering. Scale Z by `length / 4`: undistorted at the cordon's 4 m spacing |
| `tape_4m_sag` | 0 x 0.145 x 4.0 | 32 | glow | centre of the strip **at the height of its ends**; hangs 0.07 m in the middle | the better-looking one; same scaling |
| `barrier` | 2.40 x 1.08 x 0.74 | 508 | lit | ground centre; the board runs along X, lettered on both faces | `LookRotation(road direction)` puts it across the lane, as now |

The tape is designed to run post to post, not cone to cone: a 0.75 m cone is too low to carry tape at a height
that reads as a barrier. Current code: position at the midpoint plus `TapeHeight`, `LookRotation(run)`, and
replace `localScale = (0.012, 0.075, length)` with `(1, 1, length / 4)`.

### Ambulance crew

| id | size | triangles | material | pivot and facing | use |
|---|---|---|---|---|---|
| `stretcher` | 0.60 x 0.87 x 2.03 | 1 698 | lit | ground centre; **head end at +Z**; flat of the mattress 0.70 m up (`Stretcher.BedHeight`), 2.0 m long (`HalfLength` 1) | replaces every piece `Stretcher.Build` makes except the sheet. The head section rises 10 degrees over the last 0.55 m (0.095 m at the end) under a pillow |
| `stretcher_sheet` | 0.56 x 0.36 x 1.96 | 768 | lit | **the stretcher's pivot**: child of the stretcher at zero | a covered body, head to toe. Replaces the `Sheet` object |
| `stretcher_blanket` | 0.56 x 0.37 x 1.32 | 480 | lit | the stretcher's pivot | feet to chest over someone carried as they are. Its top is 0.25 to 0.27 m above the mattress at hips and chest: a body lying flat fits under it, one lying awkwardly will poke through |
| `medic_bag` | 0.64 x 0.42 x 0.26 | 368 | lit | ground centre; emblem faces +Z and -Z | beside a kneeling paramedic |

### Police and paramedic equipment (on a character)

Parent to the bone with **local rotation zero** and the local position below, then tune by eye. The offsets are
measured on the game's detailed character in its bind pose (`_reference`, see "Fit to the character"), whose
hips, chest and skull bones are axis-aligned with the character there. They are a starting point: the street
characters have not been measured, and bones may carry a scale (divide the offset by `bone.lossyScale`, and
multiply the prop's local scale by its inverse to keep it life-size).

| id | size | triangles | material | pivot | bone (`HumanBodyBones`; rig name) | local position |
|---|---|---|---|---|---|---|
| `police_cap` | 0.23 x 0.14 x 0.31 | 492 | lit | centre of the band's lower edge; peak at +Z | `Head` (Skull) | (0, 0.113, 0) |
| `duty_belt` | 0.40 x 0.30 x 0.30 | 724 | lit | centre of the ring at half its height; buckle at +Z, holster at +X (right hip) | `Hips` | (0, 0.082, 0.029) |
| `badge` | 0.056 x 0.072 x 0.005 | 92 | lit | centre of its back; faces +Z | `UpperChest` | (-0.07, 0.143, 0.116) left breast |
| `chest_panel_police` | 0.11 x 0.04 | 12 | glow | centre, on the cloth; faces +Z | `UpperChest` | (0.07, 0.143, 0.116) right breast |
| `chest_panel_ems` | 0.09 x 0.042 | 12 | glow | as above | `UpperChest` | (0.07, 0.143, 0.116) |
| `back_panel_police` | 0.26 x 0.10 | 12 | glow | centre, on the cloth; **faces -Z**, already the right way round for a back | `UpperChest` | (0, 0.113, -0.111) |
| `back_panel_ems` | 0.26 x 0.10 | 12 | glow | as above ("PARAMEDIC") | `UpperChest` | (0, 0.113, -0.111) |
| `shoulder_radio` | 0.06 x 0.19 x 0.04 | 92 | lit | centre of its back (the clip); speaker faces +Z, cord hangs down | `UpperChest` | (-0.09, 0.193, 0.081) left collar bone |
| `handcuffs` | 0.20 x 0.012 x 0.08 | 424 | lit | ground centre, lying flat, closed | none (on the ground, or a hand) | |

- **Belt size.** The inside of the ring is an ellipse 0.150 m half width (X) and 0.118 m half depth (Z); the
  belt is 0.055 m high and 0.006 m thick. For another waist scale X by `halfWidth / 0.150` and Z by
  `halfDepth / 0.118`. The reference character measures about 0.145 x 0.11 at belt height over trousers.
- **Cap size.** The inside of the band is 0.076 m half width and 0.097 m half depth, 0.043 m high; the game's
  head measures 0.066 to 0.075 by 0.090 there, and the game's own hat 0.075. Hair is not hidden by it: use the
  game's `Hat` blend shape on the hair (as its own hats do) or a short style.
- The panels are curved to a 0.24 m radius. They sit on the cloth; push them out a few millimetres if they flicker.

### Accident and crime scene

| id | size | triangles | material | pivot and facing | use |
|---|---|---|---|---|---|
| `debris_glass` | 0.77 x 0.01 x 0.81 | 102 | lit | ground centre | glass round an impact; give it a random heading |
| `debris_plastic` | 0.64 x 0.06 x 1.16 | 160 | lit | ground centre | bumper and lamp fragments; random heading |
| `flare` | 0.03 x 0.03 x 0.29 | 116 | glow | ground centre; lies along Z, burning end at +Z | pair it with a light if it should light the road |
| `evidence_marker_1` .. `_4` | 0.09 x 0.125 x 0.084 | 8 each | lit | ground centre; number faces +Z and -Z | |

A high-visibility vest is not here: it would need skinning to the body, which is the character pipeline's job.

### City life (`scripts\city_props.py`)

Hand tools stand on the ground at their working end with their length along Y, because that is how the clips of
`CityAssets` hold them. **Do not parent them by hand:** the clip that goes with a tool carries its grip
(`ClipLibrary.TryGet(clip).Grip`, applied by `HeldTool.Attach`), measured on the game's hand bones. The heights
below are where the clips' hands are; the model and the clip must agree.

| id | size | triangles | material | pivot and facing | held |
|---|---|---|---|---|---|
| `broom` | 0.43 x 1.49 x 0.10 | 162 | lit | middle of the bristles' edge; the shaft is Y | right hand 1.04 m up, left 1.33 m (`sweep`, `broom_rest`). The bristles are cut to lie flat when the shaft leans 30 degrees back |
| `shovel` | 0.23 x 1.20 x 0.07 | 284 | lit | point of the blade; hollow faces +Z | left 0.84 m, right in the D-handle 1.17 m (`shovel_dig`); right only (`shovel_rest`) |
| `jackhammer` | 0.58 x 1.04 x 0.27 | 622 | lit | point of the bit; upright | a hand on each handle, 1.02 m up, 0.21 m either side |
| `stop_paddle` | 0.45 x 1.91 x 0.04 | 78 | glow | foot of the staff; STOP faces +Z, SLOW faces -Z | right hand 1.10 m up (`paddle_hold`) |
| `squeegee` | 0.36 x 0.42 x 0.03 | 156 | lit | end of the handle; the rubber is 0.42 m up, along X | right hand 0.07 m up (`squeegee_wipe`, `squeegee_rest`) |
| `clipboard` | 0.24 x 0.02 x 0.33 | 84 | lit | ground centre, lying flat, clip at +Z | on the left palm under its near left corner (`clipboard_write`) |
| `leaflet`, `leaflet_stack` | 0.105 x 0.148 | 12 each | lit | centre, lying flat | right hand, by its near edge (`leaflet_offer`); left palm (`leaflet_idle`) |
| `coffee_cup` | 0.09 x 0.12 x 0.09 | 118 | lit | ground centre | right hand round the sleeve 0.06 m up (`cup_hold`, `sip`, `counter_reach`) |
| `phone` | 0.07 x 0.01 x 0.15 | 28 | lit | centre, lying flat, screen up | upright: both hands at its lower corners (`take_photo`), the right hand alone (`selfie`), at the ear (`phone_answer`) |
| `cigarette` | 0.084 long | 42 | glow | the filter end; lies along +Z | right hand, between the fingers (`smoke`) |
| `bucket` | 0.31 x 0.28 x 0.31 | 246 | lit | ground centre | stands beside the window cleaner |
| `toolbox` | 0.47 x 0.24 x 0.23 | 252 | lit | ground centre; lies along X | stands beside a kneeling worker |
| `parcel` | 0.39 x 0.24 x 0.28 | 80 | lit | ground centre | no clip yet |
| `sandwich_board` | 0.60 x 0.93 x 0.46 | 100 | lit | ground centre; faces look along +Z and -Z | not placed yet |
| `coffee_cart` | 1.79 x 2.05 x 1.07 | 930 | lit | ground centre; **customers at +Z, vendor at -Z**; counter 0.975 m up, 0.80 m deep | `CoffeeCartActivity` |

### Life (`scripts\life_props.py`)

**The grip numbers are a contract with the clips of `CityAssets`:** a clip puts the middle of a palm at exactly
the point given, and the handle there is 0.025 to 0.035 m thick. `scripts\check_life.py` (a step of `build.ps1`)
cuts the built meshes at those points and fails the build if a handle is not there. All points below are in
Unity axes relative to the prop's pivot (x right, y up, z forward); the kit's (x, y, z) is Unity's (x, z, y).

Held (the clip's grip places them; do not parent by hand):

| id | size | triangles | material | pivot and facing | held |
|---|---|---|---|---|---|
| `mop` | 0.30 x 1.49 x 0.16 | 260 | lit | middle of the mop head on the ground; the shaft is Y | right hand 0.95 m up, left 1.28 m (on the black sleeve). The head lies flat when the shaft leans 30 degrees back (-Z), as the broom's does |
| `rake` | 0.46 x 1.55 x 0.05 | 624 | lit | middle of the tines' edge on the ground; the shaft is Y | leaf rake; right hand 0.95 m, left 1.30 m. The tips lie on the ground when the shaft leans 30 degrees back (-Z) |
| `paint_roller` | 0.27 x 0.45 x 0.09 | 408 | lit | end of the handle; the handle is Y | one hand 0.07 m up (handle 0.14 m long, 0.032 m thick). Roller 0.23 m along X, radius 0.045 m, centred 0.40 m up; its working side is +Z |
| `watering_can` | 0.20 x 0.36 x 0.64 | 498 | lit | ground centre of the body; spout and rose towards +Z, ending at (0, 0.30, 0.42) | by the bar over the top: it runs along Z, centred (0, 0.34, -0.02), 0.03 m thick, 0.11 m of it straight, 0.08 m clear above the body |
| `guitar` | 0.38 x 1.00 x 0.11 | 698 | lit | bottom end of the body, standing on its end, neck up; sound board faces +Z | fret hand wraps the neck (0.045 x 0.032 m) 0.78 m up; the strumming hand is over the sound hole at (0, 0.30, 0.05). Nut 0.86 m up; body 0.38 x 0.48 x 0.10 |
| `notebook` | 0.10 x 0.012 x 0.15 | 268 | lit | centre, lying flat; spiral at +Z, written page up | flat on a palm |
| `newspaper` | 0.58 x 0.40 x 0.05 | 128 | lit | bottom of the centre fold; stands across X; the reader is at -Z (inner pages), front and back page face +Z | hands at (-0.25, 0.13, 0) and (0.25, 0.13, 0). The fold is 0.03 m nearer +Z than the outer edges, so the sheet is 0.026 m behind those two points |
| `map_folded` | 0.44 x 0.30 x 0.04 | 48 | lit | bottom centre; stands across X; map print faces -Z (the reader), cover panel +Z | hands at (-0.19, 0.10, 0) and (0.19, 0.10, 0) |
| `umbrella` | 1.04 x 0.92 x 1.04 | 726 | lit | bottom of the handle; the shaft is Y | straight handle 0.13 m long, 0.03 m thick, held 0.06 m up. Canopy 1.02 m across (8 ribs), rim 0.62 m up, tip 0.86 m, ferrule to 0.92 m |
| `parcel_s`, `parcel_m`, `parcel_l` | 0.22 x 0.10 x 0.16, 0.38 x 0.24 x 0.28, 0.50 x 0.32 x 0.36 | 82, 86, 86 | lit | ground centre; label on top | a hand under each end along X. `parcel_m` is the size of the old `parcel`, which stays |
| `shelf_box` | 0.43 x 0.25 x 0.45 | 558 | lit | ground centre; open carton 0.40 x 0.25 x 0.30, its flaps folded down outside (the long ones stand 0.07 m out along Z) | in both arms, hands under the ends along X; tins inside, 0.05 m below the rim |
| `hand_truck` | 0.47 x 1.20 x 0.37 | 756 | lit | the ground under the middle of the axle; toe plate reaches +Z 0.26 m; wheels (radius 0.11 m) at x +-0.21 | two rubber grips 0.12 m long, 0.032 m thick, pointing back and up at 45 degrees, centred (-0.17, 1.14, -0.04) and (0.17, 1.14, -0.04) |
| `pushchair` | 0.52 x 1.02 x 0.85 | 1 195 | lit | ground centre of the four wheels; travels towards +Z | the bar along X from -0.26 to 0.26 at y 0.95, z -0.44 (0.03 m thick); hands on the grips centred x +-0.225 |
| `stretcher_push_bar` | 0.63 x 0.38 x 2.25 (from 0.59 to 0.97 m up) | 576 | lit | **the stretcher's pivot**: child of the stretcher at zero, like `stretcher_sheet` | a U-shaped bar at each end, clamped to the litter's tube: cross bar 0.03 m thick, 0.95 m up, 1.11 m from the middle; rubber grips at (+-0.225, 0.95, +-1.11). The stretcher's own mesh is unchanged |

For jobs:

| id | size | triangles | material | pivot and facing | use |
|---|---|---|---|---|---|
| `taxi_sign` | 0.36 x 0.155 x 0.12 | 132 | glow | ground centre (it sits on a roof); "TAXI" on its +Z and -Z faces | the lamp is 0.13 m high on a 0.025 m black magnetic base. A car's sides are its X: turn the sign so its faces look fore and aft |
| `flyer` | 0.148 x 0.007 x 0.21 | 64 | lit | centre, lying flat, printed side up, its head towards +Z (as `leaflet`) | one A5 flyer |
| `flyer_stack` | 0.15 x 0.21 x 0.02 | 60 | lit | **middle of the top edge: the stack hangs below the pivot**, upright; printed face +Z | a hand's worth, five uneven layers |
| `job_board` | 1.28 x 1.85 x 0.54 | 554 | lit | ground centre; **read from +Z**; the back is a plain board | help-wanted board: the board itself from 0.75 to 1.75 m, 1.08 m wide, on two posts with weighted feet |
| `mop_bucket` | 0.39 x 0.76 x 0.54 | 704 | lit | ground centre of the tub (0.36 x 0.37 x 0.50 on four castors); the wringer and its lever (to 0.76 m) at the -Z end | goes with `mop` |
| `guitar_case` | 1.08 x 0.52 x 0.58 | 969 | lit | ground centre of the lower shell (1.08 x 0.11 x 0.42, lying along X, neck end at +X); the lid stands open along -Z, leaning 10 degrees back | a busker's tips: coins and a note in it |
| `vendor_cart` | 1.67 x 1.19 x 0.84 | 2 070 | lit | ground centre; **customers at +Z, vendor at -Z**; counter 0.975 m up, 0.80 m deep (z -0.40 to 0.40), 1.50 m wide; wheels at +X, legs and push handle at -X | hot-dog cart, same service geometry as `coffee_cart`. No awning: stand `vendor_umbrella` beside or behind it (there is a socket on the counter at (0.66, 0.975, -0.31)) |
| `vendor_umbrella` | 2.11 x 2.35 x 2.11 | 792 | lit | ground centre, at the foot of the pole | market parasol, red and white, rim 2.0 m up, the valance hangs to 1.9 m |

Worn and street furniture:

| id | size | triangles | material | pivot and facing | use |
|---|---|---|---|---|---|
| `mail_satchel` | 0.40 x 0.76 x 0.38 | 608 | lit | **the upper-chest bone: the kit point (0, 0, 1.30)** of a figure standing at the origin facing +Y (Unity (0, 1.30, 0), facing +Z) | modelled as worn: parent to `UpperChest` at local zero with the body's rotation. The bag (0.11 x 0.28 x 0.36) hangs at the left hip, centred (-0.20, -0.42, 0) from the pivot; the strap crosses chest and back over the right shoulder, 0.195 m above the pivot. It was fitted to the measurements given (shoulders +-0.17 at 1.42 m, chest 0.30 x 0.20), not to the game's mesh: expect to nudge it |
| `step_ladder` | 0.47 x 0.72 x 0.75 | 440 | lit | the ground under the middle of the top platform; **climbed from -Z** | tread tops at (0, 0.24, -0.24) and (0, 0.48, -0.12), 0.40 x 0.09; platform top 0.72 m up, 0.28 m deep. One stands on the 0.48 m tread facing +Z. As specified the platform overhangs that tread (its edge is at z -0.14, its underside 0.19 m above the tread), so the shins meet it |
| `chess_table` | 0.70 x 0.83 x 1.58 | 1 540 | lit | ground centre of the table | table top 0.74 m up, 0.70 m square (the inlaid board and the pieces stand on it); two stools 0.34 m across, seats 0.45 m up, centred z -0.62 and +0.62. White plays from -Z |
| `fruit_stand` | 1.72 x 2.22 x 1.18 | 1 528 | lit | ground centre of the four posts; **customers at +Z, vendor at -Z** | six crates on a deck sloping to the customers; the vendor's flat counter strip is 0.975 m up, z -0.45 to -0.20; the awning slopes from 2.2 m at the back to 2.05 m at its front edge (z 0.68), where the valance hangs to 1.92 m |
| `newspaper_kiosk` | 1.79 x 2.40 x 1.52 | 730 | lit | ground centre of the booth (1.40 x 1.20); **serves at +Z** | sill 0.975 m up, reaching z 0.79; the opening is 0.90 m wide; the open shutters stand 0.2 m out either side; nobody is seen inside |

<!-- module: civic -->
### Civic (`scripts\props_civic.py`, painted by `paint_civic.py`, measured by `checks_civic.py`)

The police station, the bus stop and the hotel frontage. Three of them carry a plain area that the mod letters itself: keep the numbers below and the code together (`Law\Precincts.cs`, `Transport\BusStopDressing.cs`, `Travel\Hotels.cs`).

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `precinct_sign` | 1.80 x 2.90 x 0.08 | 516 | lit | ground centre; **read from +Z**; nothing behind z -0.04 | Law, precinct frontage. Two posts 0.07 square at x +-0.86, flat tops 2.90 m up; the right one (0.86, 2.90, 0) carries `blue_lamp`. Board 1.65 x 0.80 from 2.05 to 2.85 m, **its face at z +0.025**: POLICE in white centred 2.56 m up (letters about 0.28 m high), a white rule at 2.27 m, and under it a plain blue strip for the precinct's name, which the code letters at (0, 2.15, 0.027) in a box 1.50 x 0.17. A white border line runs 0.009 to 0.018 m inside the board's edge (2.059 to 2.068 m up at the bottom): it is under the lowest 3 mm of that box, where no letter reaches. Back plain blue with two steel rails |
| `blue_lamp` | 0.20 x 0.27 x 0.20 | 284 | glow | centre of its base (it sits on a post top); round | Law. Blue glass 0.17 across from 0.02 to 0.24 m, four glazing bars, a dark cap 0.20 across, a collar 0.068 across at the foot (the post is 0.07) |
| `precinct_desk` | 2.40 x 1.10 x 0.80 | 740 | lit | ground centre; **the public stand at +Z**, the officer at -Z | front counter: public shelf 1.10 m up (z 0.10 to 0.40), blue fascia with POLICE between two shields on the +Z face; the officer's writing surface 0.78 m up (z -0.40 to 0.16) with a monitor (its back to the public, top 1.095 m), keyboard, papers, phone, pen pot; a drawer pedestal at +X; the knee space is open from x -1.15 to 0.63. Not asked for by code yet |
| `precinct_bench` | 1.80 x 0.85 x 0.55 | 742 | lit | ground centre; **the sitter faces +Z** | waiting-room bench: five wooden slats, **seat top 0.46 m up** from z -0.21 to 0.27; back slats to 0.84 m leaning 5 degrees; steel frame on three bolted feet, an arm at each end 0.655 m up, a chrome cuff rail along the back 0.545 m up. Not asked for by code yet |
| `holding_cell_bars` | 3.00 x 2.40 x 0.10 | 1 098 | lit | ground centre; runs along X; the same from both sides | round bars 0.022 thick, 0.112 apart, in a frame 0.06 square with three flat rails (0.45, 1.20, 1.95 m); **the door is at the +X end**: clear opening x 0.53 to 1.44 (0.91 wide) under a transom 2.08 m up, shown shut, hinged at x 1.44 (three hinges on the +Z side), lock box 0.15 x 0.24 x 0.09 at x 0.54 to 0.69, 1.05 m up, a keyhole on both faces. No collider: give it a box 3.0 x 2.4 x 0.06. Not asked for by code yet |
| `notice_board` | 1.20 x 1.60 x 0.06 | 232 | lit | **bottom centre of its back** (it hangs on a wall: y 0 is its lower edge); faces +Z | aluminium frame, cork 1.09 x 1.49 under a blue POLICE NOTICES header: a WANTED poster with a face, a district map, community notices; one sheet curls off the board. Hang it with its lower edge about 0.9 m up. Not asked for by code yet |
| `flag_pole` | 1.71 x 6.00 x 0.34 | 558 | lit | ground centre of the pole (the base plate is 0.34 square); **the flag flies to +X** | tapered white pole 0.11 to 0.06 thick, gold ball, halyard and cleat (1.30 m up on the +X side); a city flag 1.46 x 0.90 from 4.87 to 5.78 m up, blue with a white band and a seal (no country's), waved in the mesh: it does not move. Not asked for by code yet |
| `police_shield_emblem` | 0.62 x 0.80 x 0.05 | 246 | lit | **centre of its back** (on the wall); faces +Z | a gold police shield 0.04 thick with a bevelled rim, blue enamel, a raised seal and a raised banner reading POLICE (letters 0.07 m: a plaque to be read at a door, not across a street). Not asked for by code yet |
| `station_awning` | 2.60 x 0.50 x 1.40 | 450 | lit | **the middle of its wall edge, at its underside** (as `hotel_awning`); reaches out along +Z | police-blue canvas sloping from 0.50 at the wall to 0.30 at the front, closed ends, white piping; POLICE in white on the front valance (letters 0.18 m, centred 0.16 m above the pivot); an aluminium frame under it that is meant to be seen. Hang it 2.3 m or more above the pavement (its underside is the pivot). Not asked for by code yet |
| `bollard` | 0.17 x 0.90 x 0.17 | 324 | lit | ground centre; round | cast-iron black, flared foot, neck rings, ball top, a white reflective band 0.44 to 0.52 m up. Not asked for by code yet |
| `bus_stop_sign` | 0.61 x 2.85 x 0.12 | 334 | glow | **ground centre of the pole**; the flag hangs to +X, its faces look along +Z and -Z | Transport, `BusStopDressing`. Pole 0.07 thick on a foot 0.12 across (the 0.61 and 0.12 are that foot; the stand-in has one of 0.16). Flag 0.50 x 0.62 x 0.03 centred (0.30, 2.42, 0), **faces at z +-0.015** (the code letters at +-0.019): blue, plain from 2.33 m up, where the route numbers go (white, at (0.30, 2.50), box 0.46 x 0.40); below that a white band with a bus and BUS STOP. A timetable case 0.26 x 0.36 centred (0.20, 1.45, 0), printed both sides |
| `bus_shelter` | 1.70 x 2.50 x 3.76 | 1 342 | lit | ground centre of its floor (1.4 deep along X, 3.6 long along Z); **open to -X (the road), back at +X**, the end panel at +Z | Transport. Six posts 0.07 square (x +-0.66; z +-1.76, and +-0.59 on the back), three bays of glass over a kick panel on the back, a screen 0.48 wide at the back corner of the -Z end, a framed panel at the +Z end with the route map and a poster on both faces (1.04 x 1.70, centred 1.32 m up). **Bench seat 0.46 m up**, 0.40 deep (x 0.20 to 0.60), from z -1.30 to +0.60, with a rail to lean on 0.80 m up. Barrel roof 1.70 x 3.76 reaching x -0.93 over the kerb (crown 2.50 m, underside of its fascia 2.27 m), a small BUS STOP plate on the fascia. The glass is opaque. The code adds no lettering to it |
| `hotel_sign` | 0.70 x 1.90 x 0.16 | 490 | lit | ground centre; face to +Z, its back to a wall | Travel, `Hotels.BuildSign`. Brass tube frame with an arched top and a ball finial on a weighted black base; a black board with HOTEL and three stars (centred 1.13 m up). **The name plate is 0.60 x 0.34 centred 1.50 m up, black on a brass backing, its face at z +0.080**: the code letters the name in cream at z 0.085. Nothing is in front of z 0.080 |
| `hotel_awning` | 2.40 x 0.45 x 1.40 | 520 | lit | **the middle of its wall edge, at its underside**; reaches out along +Z | Travel, `Hotels.BuildAwning` (hung 2.75 m up). Cream canvas with tone-on-tone stripes (one colour for all four tiers) curving down from 0.45 at the wall to a scalloped valance that hangs from 0.15 to 0.0 at the front and along both ends; a brass frame under it |
| `luggage_cart` | 1.10 x 1.75 x 0.60 | 1 804 | lit | ground centre; long side along X | Travel, `Hotels.BuildCart`. Brass birdcage trolley: carpeted deck 0.22 m up on four castors, a hoop at each end (x +-0.50) leaning in to a hanging rail 1.655 m up, a ball on each; on it a navy case, a tan leather case, an olive holdall, a hat box and one hanger |
| `suitcase` | 0.45 x 0.65 x 0.25 | 608 | lit | ground centre; standing, handle up | hard-shell case (light blue, ribbed on both broad faces, four wheels inside its height). **Carried by the bar over its top: along X, centred (0, 0.630, 0), 0.028 thick, 0.12 of it straight, 0.030 clear above the shell** (whose top is 0.585). For `carry_bag_walk` (right hand); not used by code yet |
| `street_bin` | 0.54 x 0.90 x 0.54 | 546 | lit | ground centre; round | Events, `FireScene` (`EventProps.Bin`): the flames are put 0.85 m up in the middle, so the top is open (rim 0.90 m, inside 0.45 across, litter in it 0.64 to 0.69 m up). Dark green, a gold band at 0.59 to 0.67 m and a thin one under the black rim |

Atlas: 18 regions (4 swatches `civic_iron`, `civic_grey`, `civic_lamp_blue`, `civic_leather`; 14 decals), 931 672 pixels with their gutters. Module total 10 834 triangles.
<!-- end: civic -->

<!-- module: service -->
### Service vehicles (`scripts\props_service.py`, painted by `paint_service.py`, measured by `checks_service.py`)

**The city bus is the mod's own vehicle** (`Transport/BusVehicle`), on no vehicle of the game's: its body and its parts
are props of their own that the code puts together, spinning and steering the wheels, sliding the door leaves and
switching a mesh of lit lamps for each group of them; without the bundle it builds plain shapes of the same sizes in
the same places. **The body has its inside and its roof is a prop of its own** (`city_bus_roof`, the ceiling under
it): a floor from end to end at the doors' threshold (0.33 m), walls below the windows, the closed cab, the wheel
housings over the axles (open on the wall's side, so that an arch looks into one), seats facing forward, poles, two
rails along the aisle with straps, the validator by the driver and a seat across the back. While the player rides,
the code stops drawing the roof whenever the camera is over it (it still casts its shadow), so the view from above
looks in. The rider's places (`Transport/BusInside.cs`: where board_step leaves them, the validator for pay_tap, the
two seats opposite the middle door for sit_bench, the strap for strap_hang, the paths between) are read from that file
by `checks_service.py` and measured on the mesh: the floor under every path with nothing over it, each seat 0.46 m up,
the lens and the strap where the clips put the hands. `scene_bus_inside.png` shows it from above with its roof off.

**Props newer than the bundle.** Building the bundle takes Unity and a licence. When it cannot be built, run
`newer_props.py <id> ...` after `build_props.py`: the listed props' meshes (the very files the bundle is built from)
and their catalogue rows go into `Assets\Mods\RealLifeOverhaul\Bundles\props_newer`, and the mod reads them after the
bundle and uses them in place of its own of the same id, with its atlas (so a remade prop may only use paints the atlas
already has: check that `build\atlas.json` has not changed). All of them or none. The folder's catalogue carries the
SHA-256 of the bundle file beside it, and the mod uses the folder only next to that very bundle: a folder left from an
older version is ignored (said once in the log). `build_bundle.ps1` removes the folder once a bundle has been built
with them in it. **The fire engine is a body that stands over one of the game's own traffic vehicles** while **all**
of that vehicle's renderers are hidden (`EngineLivery.Dress`), so it carries its own wheels. Both are lofted hulls
(cross-sections along the length, windows let in 2.4 cm with a chamfered surround), not boxes. **A body over a game's
vehicle is made to that vehicle: the same length, and its axles where that vehicle's are**, so that the hidden
vehicle's colliders and traffic footprint are the body's own and the wheels turn about the points the vehicle turns
about (a body with other axles slides sideways through every bend). Measured on the game's prefabs (wheel meshes, in
the prefab's own space):

| vehicle | mesh (X x Y x Z) | origin | axles (z) | tyre radius | used for |
|---|---|---|---|---|---|
| Mersaidi Dash | 2.33 x 2.60 x 6.66 | under the **middle** of the body (z -3.32 to +3.34) | -1.62 and +2.40 (wheelbase 4.02), track 1.69 | 0.38 | nothing now: the bus was a shuttle body over it until the mod had a bus of its own (`city_bus`) |
| Delivery Truck | 2.72 x 3.01 x 7.43 | under the **rear axle** (z -2.353 to +5.077) | 0 and +4.118, twins at the back | 0.42 | `fire_engine` |
| Freight Truck T1 | 2.89 x 4.00 x 10.98 | under the **rear axle** (z -2.98 to +7.99) | 0 and +6.876, twins at the back | 0.54 | nothing: an 11 m pumper is not believable; a repainted one is the stand-in |
| UMC Desert | 2.36 x 2.03 x 5.53 | under the rear axle (z -1.12 to +4.41) | 0 and +3.47 | 0.40 | nothing now (it carried the shuttle body where no Dash was to be had) |

The game's vehicles do not agree on where their origin is, so **the code never places a body by the vehicle's origin**:
it reads the vehicle's axles from its wheel meshes (`TrafficTools.Axles`) and puts the middle between the body's axles on
the middle between the vehicle's. The engine was first built 8.20 m long with a 4.70 m wheelbase for the Freight Truck
and stood at that truck's origin, which is its rear axle: 2.5 m behind the truck's middle. It is now the Delivery
Truck's size; `EventRoad.PickTruck` takes a Delivery Truck when the body is in the bundle and `EngineLivery` gives the
body to no other vehicle (any other is repainted, as without the bundle).

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `city_bus` | 2.82 x 2.94 x 10.90 (2.40 wide under the mirrors; from 0.11 to 3.05 m up) | 3 746 | lit | ground centre under the middle of the bus; nose to +Z; doors on +X | `Transport/BusVehicle` (`Shapes.Prop("city_bus")` under its shell, which leans and dips; its shadow is on). The mod's own low-floor midi bus, red (`BusVehicle.Livery`) with a grey skirt. **Axles at z +2.90 and -2.90** (`BusBay.BusAxleFront`, `BusWheelbase`) under arches 0.58 in radius with a rubber lip, and a box between the wheels so that nothing is seen through them: a front wheel steered 38 degrees stays inside its arch, 0.09 clear of the box. **Two doors on +X**, open in the side from the floor at 0.33 (`Floor`) to 2.63, centred z 4.45 and -0.55 (`FrontDoorAhead`, `MiddleDoorAhead`), 1 cm inside the leaves all round; a dark inside behind them (a floor with a yellow edge, yellow poles and a rail, a validator by the driver, two seats across from the middle door). Nothing stands out of the side where the leaves stand shut (x 1.21 to 1.25) or slide open (out to 1.32) but the mirrors, which hang outside them (1.34 to 1.41). **Flat black panels under the code's lettering**: the sign box over the windscreen, 1.72 x 0.30 with its face at z 5.45 (lettered at 5.465); over the first window behind the front door, 1.20 x 0.30 flush with the side at x 1.20 (lettered at 1.212); a box 0.54 x 0.30 at the back, its face at z -5.45. 10.90 long over those boxes (the bumpers stop 5 mm short of them), 3.05 high over the air-conditioning pod at the back of the roof (`Height`). A windscreen round the corners, a continuous window band, mirrors on arms from the roof's corners, the engine's grille across the back and up its left corner, the lamp units where the lit lamps go (below), CITY TRANSIT and fleet number 2417, a wheelchair sign at the middle door |
| `city_bus_wheel` | 0.30 x 0.96 x 0.96 | 346 | lit | the middle of the wheel; **its axle along X, the hub to +X** | `BusVehicle.Wheels`: at (+-1.02, 0.48, 2.90), the left one turned 180 degrees about Y; spun about X by the distance rolled and steered about Y (up to 38 degrees). Tyre 0.48 in radius and 0.30 wide; a steel wheel with ten holes and ten nuts round a hub cap, the nuts modelled over the painted ones so that it is seen to turn |
| `city_bus_wheel_twin` | 0.56 x 0.96 x 0.96 | 442 | lit | as `city_bus_wheel` | `BusVehicle.Wheels`: the rear pairs, one mesh each, at (+-0.92, 0.48, -2.90). Two tyres with a groove between them, 0.56 over both, the hub set deep in the outer wheel; its outer face is the bus's side (x 1.20). Where the bundle lacks it the code draws `city_bus_wheel` out to the pair's width |
| `city_bus_door` | 0.04 x 2.30 x 0.60 | 47 | lit | the middle of its lower edge; its outside to +X | `BusVehicle.Doors`: two in each door at (1.23, 0.33, the door's middle +-0.30), slid out 0.07 and along 0.56 away from the door's middle as it opens. Glass in a thin red frame with a rail across 1 m up and rubber on the edges, the same both ways round. Wholly open, the front door's forward leaf reaches z 5.61, 0.16 m past the nose |
| `city_bus_light_head` | 1.43 x 0.12 x 0 | 32 | glow | **the bus's own**: the ground under its middle, as `city_bus` | `BusVehicle.Lights`, all five: each is the lens of its lamps in `city_bus` again, 1.5 mm in front of it, in the glow material, and the code shows or hides the whole group (`checks_service.py` holds every face to its lens). These: the two round lamps of each headlamp unit, the units' middles at (+-0.66, 0.74), their faces at z 5.444; from dusk |
| `city_bus_light_tail` | 1.91 x 0.15 x 0 | 4 | glow | as `city_bus_light_head` | the third lens down in each back corner's unit, (+-0.90, 1.00), at z -5.444; from dusk |
| `city_bus_light_brake` | 1.91 x 1.74 x 0.01 | 6 | glow | as `city_bus_light_head` | the second lens down in each back unit, (+-0.90, 1.16), and the high lamp over the number, (0, 2.81): clear of the back lettering (2.52 to 2.72), where the plain shapes had it; while it slows and stands |
| `city_bus_light_left`, `_right` | 0.47 x 0.71 x 10.89 | 6 each | glow | as `city_bus_light_head` | the indicators of a side: the outer end of the headlamp unit (+-0.77, 0.74), the top lens of the back unit (+-0.90, 1.31), the repeater on the side (+-1.20, 0.80, 3.70) between the front wheel and the front door |
| `fire_engine` | 2.72 x 3.20 x 7.43 (body 2.50 wide; mirrors make up the rest) | 6 224 | lit | ground centre under the middle of the body; nose to +Z | Pumper for `Events/EventRoad.EngineLivery` (a child of the truck, scale undone, its axles on the truck's, the truck wholly hidden; its shadow is switched on, the truck's own went with its meshes). **Own wheels: axles at z +2.756 and -1.362 (wheelbase 4.118, the Delivery Truck's)**, tyres 0.51 in radius, twins at the back (`EngineLivery.BodyAxleFront`, `BodyAxleRear`). **Its own light bar** on the cab roof, the middle of its underside at (0, 3.006, 2.535), 1.50 long, top 3.20: the code adds `fire_light_bar` only to a truck without the modelled body, and shows `fire_bar_lens` over each end of this one in turn while the lights flash. **Pump panels on both sides** (the crew get out on whichever side the fire is): 1.30 x 1.48, centred z 0.756, from 0.66 to 2.14 up, at x +-1.22 (`PanelOut`, `PanelAhead`); `FireScene.PlanCrew` stands the pump operator at (+-1.72, 0, 0.756) facing the body, where `pump_panel`'s hands are on it. **Outlets** low on both sides at z -0.333, 0.76 up, reaching x +-1.34 (`OutletAhead`; the hose is laid from the ground 0.15 m outside the truck's colliders there). Short forward-control cab from z 1.406 to 3.535: the crew doors centred z 1.78 (`CrewDoorAhead`), the front doors over the wheels, z 2.136 to 3.455 (`FrontDoorAhead` 2.756; "FIRE DEPT / ENGINE CO. 7" on them); lockers behind roller shutters, the reflective band from 1.12 to 1.28 all round, "FIRE & RESCUE" 0.25 m high on both sides, chevrons on the back; on top a hose bed, two crosslays, a deck gun, a ladder (10 rungs) on the right and two suction hoses on the left. Total height 3.20 is inside what `TrafficEffects.RoofHeight` accepts (under 3.5), so the flasher's lights sit at 3.5, over the bar |
| `fire_bar_lens` | 0.60 x 0.13 x 0.30 (x 0.15 to 0.753) | 44 | glow | **the middle of the underside of `fire_engine`'s light bar** (that prop's (0, 3.006, 2.535)); the lens is at +X | The +X red lens module of the engine's light bar again, 3 mm proud of it all round, in the glow material: the engine is one mesh in the lit material, so nothing of it can light up by itself. `EngineLivery` puts one at the bar's pivot and a second turned 180 degrees about Y (the bar is the same front and back), both switched off; `BarFlash` (on the object of the two flashing lights, so only while an engine is out) shows the left one with the red light and the right one with the white, touching the two renderers only when the state flips |
| `fire_light_bar` | 1.30 x 0.17 x 0.28 | 316 | glow | centre of its underside; lies along X; the same from front and back | For a truck that has no modelled body (`EventPropsBar.Build`: on the roof over the middle of the truck's colliders). Two rubber feet, a black base rail, red lens modules either end and a clear one in the middle with ribbed faces. The code neither tints nor flashes it: the flashing is two point lights of `TrafficEffects.CreateFlasher` 0.3 m above the roof |
<!-- end: service -->

<!-- module: events -->
### Fires and street events (`scripts\props_events.py`, `paint_events.py`, `checks_events.py`)

Asked for by id in `Scripts\Events\EventProps.cs`, which builds a plain stand-in until the bundle has each. All points are in Unity axes from the prop's pivot. `EVENTS_FIT=1` adds two previews that are not for the bundle (`events_fit_crew`, `events_fit_runner`: the worn things on a dummy with the game skeleton's proportions).

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `hose_nozzle` | 0.07 x 0.09 x 0.47 | 554 | lit | the back of the barrel (the coupling ends 0.05 m behind it); points along +Z; the bale handle is on top (+Y) | fire crew (`FireScene`): gripped round the black sleeve at (0, 0, 0.06) and round the barrel at (0, 0, 0.30), 0.031 m thick at both; the jet leaves at z 0.42; the hose joins at z -0.05. `hose_hold` holds it there (right palm at 0.06, left under the barrel at 0.30) |
| `fire_helmet` | 0.30 x 0.18 x 0.40 | 552 | lit | centre of the rim's lower edge (the tip of the neck brim is the lowest point; the band's own lower edge is 0.01 m up); peak at +Z | `Head` bone, 0.085 m up and 0.012 m forward (`people.Wear(who, Helmet, Head, 0.085f, 0.012f)`). Inside of the band 0.082 m half width, 0.103 m half depth, centred on the pivot; brim reaches z +0.165 and -0.235. Hair is not hidden by it |
| `fire_air_pack` | 0.34 x 0.76 x 0.44 | 1 014 | lit | **the upper-chest bone** of a wearer facing +Z, as `mail_satchel` | `UpperChest` at local zero with the body's rotation (`Wear(who, AirPack, UpperChest, 0, 0)`). Fitted to the game skeleton's numbers, not to its mesh: straps cross the shoulders 0.24 m above the pivot, 0.105 m either side; chest straps 0.13 m ahead; back plate 0.116 to 0.138 m behind, the cylinder's back 0.27 m behind; waist belt 0.19 m below (the `duty_belt` ellipse, 0.156 x 0.120 inside, centred 0.03 m ahead); lowest point 0.505 m below. Expect to nudge it |
| `placard` | 0.56 x 2.19 x 0.03 (the mesh starts 0.70 m up) | 36 | lit | the stop paddle's: the fist is 1.10 m above the pivot; "FAIR RENT NOW" faces +Z, "HOMES FOR ALL" faces -Z | protesters and marchers (`EventPeople.CarryStaff`, at `placard_hold`'s grip). A lath 0.028 x 0.020 m from 0.70 to 2.15 m, a card 0.56 x 0.42 m stapled either side of it from 1.77 to 2.19 m |
| `banner_pole` | 0.72 x 2.20 x 0.03 (starts 0.70 m up) | 192 | lit | as `placard`; the cloth is to +X of the pole | the first two marchers of a parade. Pole 0.03 m thick with a brass finial; cloth 0.69 x 0.48 m from 1.68 to 2.16 m, gently waved, the same emblem on both sides (mirrored on the +Z side) |
| `runner_bib` | 0.22 x 0.17 x 0.02 | 12 | lit | **the upper-chest bone**; the number's middle is 0.134 m ahead of it and 0.07 m below; faces +Z | fun run (`Wear(who, Bib, UpperChest, 0, 0)`). Number 247, bowed to a 0.30 m radius (its side edges are 0.02 m behind its middle); one-sided |
| `film_camera` | 0.85 x 1.70 x 1.07 (z -0.59 to +0.48) | 1 474 | lit | ground centre of the tripod; the lens looks along +Z, 1.47 m up | film shoot. **Made for an operator standing 0.75 m behind the pivot on the lens's line** (where `FilmSet` puts them): eyecup at (0.032, 1.50, -0.59), pan bar's rubber grip at (0.227, 1.124, -0.391) pointing back, down and right, the focus whip's handle at (-0.135, 1.41, -0.295). Tripod feet 0.45 m out, one forward. `camera_operate` fits it |
| `light_stand` | 0.86 x 2.50 x 0.74 (z -0.49 to +0.25) | 1 006 | glow | ground centre of the stand; the lamp, 2.32 m up, shines along +Z | film shoot. A fresnel with barn doors on a three-section stand, cable down the mast, a sandbag on the rear leg. The whole prop is the glow material (one material a prop): the lens is the only bright part, the rest is black and steel and does not show. It casts no light: pair it with a light if the set should be lit |
| `directors_chair` | 0.55 x 1.10 x 0.45 | 456 | lit | ground centre; faces +Z | film shoot (`EventProps.Clapper`). The tall kind, as the stand-in was: seat rails 0.62 m up (the canvas hangs to 0.58), arms 0.86, back sling lettered DIRECTOR on both faces to 1.10; a script lies on the seat, so it is not for sitting on |
| `firework_rack` | 1.20 x 0.54 x 0.50 | 822 | lit | ground centre; lies along X | fireworks. Twelve mortar tubes (0.096 m across, mouths 0.53 m up) in two rows in a timber frame, capped, fused along the rows, a DANGER label on both long sides |
| `hose_coil` | 0.52 x 0.095 x 0.52 | 696 | lit | ground centre; lying flat | Fires (`EventProps.HoseCoil`): a rolled length of yellow delivery hose with its brass coupling at the outer end. Made by the lead to the stand-in's size; plain, reads as a rolled hose at street distance |
<!-- end: events -->

<!-- module: everyday -->
### Everyday (`scripts\props_everyday.py`, painted by `paint_everyday.py`, measured by `checks_everyday.py`)

All points are Unity axes relative to the pivot (x right, y up, z forward). Glass is opaque: a drink is the colour of the glass's lower part plus a flat surface inside. 35 props, 11 632 triangles, 30 atlas regions (496 000 px with gutters).

Home:

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `pan` | 0.44 x 0.059 x 0.26 (pan 0.26 across, 0.05 deep) | 282 | lit | centre of the base; handle along +X | `cook_stir`. The handle is a straight round bar 0.028 m thick from x 0.14 to 0.31 at y 0.045: grip centre (0.23, 0.045, 0), axis X (so the bar's top is 0.059 up). Red enamel, non-stick inside, an egg and bacon painted on the cooking surface |
| `plate` | 0.26 x 0.024 x 0.26 | 142 | lit | centre of the base | `eat_sit`. Dinner plate on a foot; steak, chips and peas painted on it (nothing modelled above the rim) |
| `mug` | 0.114 x 0.10 x 0.08 (body 0.08 across) | 216 | lit | centre of the base; C handle at +X, reaching x 0.074 | `drink_stand`. Held round the body 0.05 up: a plain cylinder 0.08 across from y 0.004 to 0.097. Coffee surface 0.012 below the rim |
| `run_checkpoint` | 1.60 x 1.40 x 1.60 | 596 | glow | ground centre; the flags' faces look along +Z and -Z | `Home\JogRun` (`Shapes.Prop("run_checkpoint")`, placed unrotated at the checkpoint). A blue ring 1.6 across (0.14 wide, 0.02 high, white dashes) and a feather flag 1.4 high at x -0.73 and +0.73, "CHECKPOINT" up each; 0.92 m clear between the flags |

Social (held: the clip's grip places them):

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `wine_glass` | 0.07 x 0.20 x 0.07 | 236 | lit | the middle of the stem (foot at y -0.085, rim at +0.115) | `cheers`. Held by the stem at the origin: a round bar 0.009 m thick, straight from y -0.066 to +0.028. Red wine to y 0.078 |
| `takeaway_box` | 0.14 x 0.09 x 0.11 | 122 | lit | the middle of the underside; printed sides face +Z and -Z | `eat_standing` (left palm). Open noodle carton, flaps up and out, noodles to y 0.076, a fork in it towards +X |
| `moving_box` | 0.45 x 0.35 x 0.35 | 94 | lit | ground centre; "FRAGILE" on +Z and -Z, a hand hole in each X end | Carried as `parcel_m`: a hand under each end along X (`OutingScene.BoxProp` is `parcel_m` today) |
| `newspaper_ledger` | 0.58 x 0.40 x 0.05 | 128 | lit | as `newspaper`: bottom of the centre fold, read from -Z, front and back page face +Z | Vertex for vertex the `newspaper` prop (hands at (-0.25, 0.13, 0) and (0.25, 0.13, 0)) with the front page "THE CITY LEDGER" (the phone contact's name is "City Ledger") |

Leisure:

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `fishing_rod` | 0.098 x 0.102 x 2.10 | 828 | lit | the butt of the handle; **the rod runs along +Z**, reel under it (-Y), crank on the left (-X) | `Fishing` (`LeisureProps`; the code takes the tip as 2.1 m along +Z). Cork handle 0.028 m thick on the Z axis from 0 to 0.56 (butt cap 0 to 0.02, reel seat 0.34 to 0.46: 0.029 thick, 0.032 at its two hoods). Hands at z 0.10, 0.40, 0.52. Spinning reel below at z 0.37 to 0.47, lowest point y -0.086; crank knob centred (-0.058, -0.056, 0.402). Blank 0.012 to 0.003 at the tip, five guides and a tip ring underneath. **0.098 wide, not 0.07: the knob at x -0.06 and the bail make it so** |
| `fishing_float` | 0.045 x 0.11 x 0.045 | 113 | lit | the waterline | Red above to 0.043, orange antenna to 0.07, white below to -0.04 |
| `fishing_line` | 0.004 x 0.004 x 1.0 | 8 | lit | one end; runs along +Z | Scale Z to the span (`Fishing.Frame` does). A four-sided pale thread, 4 mm across like the stand-in |
| `drink_glass` | 0.075 x 0.12 x 0.075 | 200 | lit | ground centre | `NightOut` (`Body.Play("sip", "drink_glass")`): held by the `coffee_cup` grip 0.06 up, where it is 0.069 across. Tumbler, amber drink to 0.086, three ice cubes |
| `clothes_rack` | 1.44 x 1.76 x 0.56 | 1 811 | lit | ground centre; rail along X 1.55 m up; **browsed from +Z**; "SALE" sign on top reads from +Z and -Z | `ClothesShop` (`LeisureProps`; its NavMeshObstacle 1.5 x 1.6 x 0.6 still fits). Rail 0.035 thick; seven garments at x -0.54 .. +0.54 every 0.18, hung across the rail (0.42 to 0.52 wide in Z, hems 0.49 to 0.86 up), each on a wire hook 6 mm thick: 0.17 m of clear rail between hooks for the hand of `browse_rack` |

Transport:

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `turnstile` | cabinet 0.30 x 1.00 x 1.20; **0.75 wide with the arms** | 592 | lit | ground centre of the cabinet; walked past along Z on its +X side, entered from +Z | Stainless cabinet, top 0.975 up; card reader on the top at (0, 0.975, 0.455), a go / no-entry display behind it to 1.00 and on both ends; tripod hub on the +X side 0.80 up, one arm level across the way out to x 0.60, 0.77 up. Not placed by code yet |
| `jerry_can` | 0.35 x 0.45 x 0.18 | 412 | lit | ground centre; spout cap at the +X top corner (to 0.45) | `refuel_hold`. Carried by the bar over the top: along X, centred (0, 0.415, 0), 0.03 m thick, 0.11 m of it straight, 0.03 m clear above the can's flat top (0.37 up). Red, pressed X on both sides |

Careers and business (none placed by code yet: each needs a line of placement):

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
<!-- end: everyday -->

<!-- module: family -->
### Family and driving school (`scripts\props_family.py`, `paint_family.py`, `checks_family.py`)

**The code is the specification** for the first seven: each has the pivot, facing and size of the plain-shape stand-in it replaces (`Scripts\Family\FamilyCast.cs` `FamilyProps.StandIn`, looked up at line 452; `Scripts\Licences\LicenceProps.cs` `Make`, looked up at line 49), and `checks_family.py` measures them on the built meshes. The other seven are **not asked for by code yet**: their numbers are their own contract. All points are in Unity axes from the prop's pivot (x right, y up, z forward). 14 ids, 7 254 triangles, 153 088 atlas pixels (13 regions: 9 decals, 4 swatches).

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `wedding_arch` | 2.10 x 2.50 x 0.30 | 1 930 | lit | ground centre; **dressed on its +Z face** (`Wedding.Place` turns +Z to the couple and the guests; the officiant stands 0.75 m in front of it) | Family, a wedding of tier 1 or more: white poles 0.054 m thick in two arches 0.17 m apart, **posts at x +-0.95** on foot plates, a diamond trellis in each side and rungs over the top; a garland with fifteen white and pink roses over the +Z crown, a white swag under it, a drop tied back with roses down each +Z post; a sprig with three roses on the -Z crown. 1.61 m clear between the drops, 2.03 m under the swag. Nobody walks through it |
| `flower_stand` | 0.40 x 1.20 x 0.40 | 870 | lit | ground centre; the same all round | Family, a wedding with flowers (four of them): an ivory column on a square plinth, **its top 0.26 m square at y 0.95**, a brass bowl, a dome of thirteen white and pink roses over a collar of twelve leaves to y 1.20 |
| `aisle_runner` | 1.10 x 0.018 x 1.00 | 80 | lit | ground centre; **its length is Z, laid end to end every 1.00 m** | Family, a wedding of tier 2: one metre of ivory cloth, hemmed along both sides (hems to y 0.018) with a gold line inside each hem and a few petals; open at both ends (z +-0.50, the same section at each), top only (nothing underneath). Lies from the ground up: on uneven paving a strip can sink, as the stand-in does |
| `cot` | 0.72 x 0.90 x 1.26 | 898 | lit | ground centre; **its length is Z**; pillow at the +Z end | Family, a child under three at home: beech cot on four castors, corner posts at (+-0.335, +-0.605) to y 0.90, **side rails along Z whose tops are y 0.885, centred x +-0.33** (0.04 wide, 0.05 deep), thirteen bars a side, solid end boards with a curved top, pale-blue mattress 0.60 x 1.12 with its top at **y 0.515**, a blue blanket over the -Z half, a white pillow at z 0.29 to 0.51. `rock_cot` stands at (+-0.68, 0, 0) facing the cot. `baby_bundle` at (0, 0.53, 0.0) lies on the blanket with its head towards the pillow |
| `high_chair` | 0.48 x 1.05 x 0.50 | 544 | lit | ground centre; **faces +Z** (the tray is at +Z) | Family, a child of one or two at home: beech high chair, four splayed legs (feet at (+-0.22, +-0.23)), pale-blue padded seat with its top at **y 0.645**, padded back to y 1.05 leaning 8 degrees, a white tray with a rim at **y 0.815** (0.44 x 0.24, z 0.01 to 0.25), a foot rest at y 0.34, a three-point harness with a red buckle. Nobody sits in it |
| `driving_school_sign` | 0.62 x 1.05 x 0.52 | 428 | lit | ground centre; **a face to +Z and one to -Z** (`DrivingSchool` turns +Z to the street; its middle is 0.55 m from the wall) | Licences, outside a driving school: a sandwich board, two white boards 0.56 x 0.90 in black frames leaning 12 degrees to a hinge bar at y 1.02 to 1.05, feet at z +-0.26, two steel stays. Each face: DRIVING SCHOOL (capitals 0.09 m), a learner plate 0.36 m across (white square, red L), LESSONS on a red band. Read across a street by its L, not by its lettering |
| `test_checkpoint_beacon` | 0.56 x 2.90 x 0.22 (x -0.11 to +0.45) | 314 | glow | **the middle of its base** on the ground; the flag flies to +X (the code does not turn it) | Licences, the practical test's next checkpoint, 2.4 m to the kerb side of the lane: a rubber base 0.22 m across, a teal post 0.09 m thick tapering to 0.07 at y 2.56 with two white reflective bands (y 0.95 to 1.13, 1.38 to 1.56), a yellow flag 0.44 x 0.28 on a staff from y 2.60 to 2.88, a teal knob to 2.90 |
| `ring_box` | 0.05 x 0.06 x 0.05 | 256 | lit | **centre of its base**; the lid stands open at the back (-Z), **the ring shows from +Z** | the tool of `propose_kneel` (and `_down`, `_up`): it comes with the clip (`JobBody.Clip` attaches a clip's tool at its grip), on the **right** palm. Red velvet ring box, open: base 0.05 x 0.05 x 0.018, lid 0.042 m high standing at the back, a gold ring with a stone upright in a white cushion. The lid is a little shorter than the base: it would not close |
| `baby_bundle` | 0.22 x 0.18 x 0.50 | 440 | lit | **the middle of its underside**; lies along Z, **head at +Z**, face up (+Y) | not asked for by code yet. A swaddled baby: white blanket with a pink edge across the chest, a face (nose, shut eyes), a pink hat. Held by `hold_baby` (attach at the clip's grip): **the left palm is under (0, 0, -0.10)**, fingers towards the feet, thumb to the bundle's +X; the head rests in the crook of the left arm |
<!-- end: family -->

<!-- module: garage -->
### Garage (`scripts\props_garage.py`, `paint_garage.py`, `checks_garage.py`)

40 props (15 and the 25 parts of the four bikes), 29 314 triangles, 12 atlas regions (280 064 px with gutters; `garage_fairing` is no longer on anything). **Made to what `Scripts/Garage` asks for by id: the code is the specification.** Every number below is `BikeCatalogue.All` (`BikeBody.cs`) or a constant of `GarageCar.cs` / `BikePlaces.cs`, in Unity axes from the prop's pivot (x right, y up, z forward); `checks_garage.py` measures them on the built meshes. The riders' clips are in `CityAssets\scripts\clips_garage.py`.

A two-wheeler's pivot is the vehicle's origin, **on the ground under its middle, which is not midway between the axles**. Each is built from the parts `BikeBody` moves, each about the point it is turned about, and is in the bundle **twice**: in those parts, which is what `BikeBody.Build` assembles for anything ridden or coloured (wheels spin, cranks turn with level pedals, fork and front wheel steer), and put together as ONE mesh under the bike's own id, for a bike that only stands on show in the model's own colour (`Build(..., still: true)`: one draw call) and for the sheets of `CityAssets` and `scenes.py`. `checks_garage.py` puts the parts where the code puts them and holds them to the whole. Both stands are folded: the code stands a parked bike upright and it is ridden like that.

**Paint.** What is in the bike's colour (frame tubes, mudguards, chain guard, tank, tail, side covers, fairing) is a part of its own in the parts build, `<bike>_frame_paint` and `<bike>_fork_paint`, mapped on the neutral swatch `garage_white`; the code draws those two with `PropLibrary.Tinted(colour)` (the atlas material times the colour, one shared material a colour; it divides by the swatch's (0.90, 0.90, 0.88) so that what is seen is the colour asked for). In the whole bike the same faces are on the colour's own swatch (`garage_teal`, `garage_red`, `garage_navy`), and `BikeDef.Colour` is those swatches to the digit (0x124D70, 0x9E090A, 0x090F2B), so a shop's display bike and the one ridden away are the same colour. The sport bike's fairing used to carry a decal (red over white with a swoosh): a decal across both cannot be tinted, so the fairing is now plain paint and the white belly pan a shell of its own lapped over it, with three slats for the vent.

| part | pivot | what |
|---|---|---|
| `<bike>_frame` | the vehicle's origin | everything fixed to the frame that is not in the bike's colour: saddle or seat, engine, exhaust, carrier, chain, stand, plate |
| `<bike>_frame_paint` | the vehicle's origin | the painted part of the frame; neutral, tinted by code |
| `<bike>_fork` | `HeadTop`, the top of the steering axis | the whole steering assembly: fork, yokes, bars, grips, levers, lamp, basket, mirrors |
| `<bike>_fork_paint` | `HeadTop` | its painted part (fork blades, front mudguard); neutral. `bicycle_road` has none: its fork is black |
| `<bicycle>_wheel` | the middle of the axle, axle along X | one mesh for both axles |
| `<motorbike>_wheel_front`, `_wheel_rear` | the middle of the axle, axle along X | the front one is a child of the fork |
| `<bicycle>_crank` | the bottom bracket | both cranks, the chainring and the pedals' spindles; the right crank forward, as `BikeBody.Pedals(def, 0)` has it |
| `<bicycle>_pedal` | its middle | one pedal, 0.09 x 0.03 x 0.075; the code keeps one level at each crank's end |

| | frame | frame_paint | fork | fork_paint | wheel(s) | crank | pedal |
|---|---|---|---|---|---|---|---|
| `bicycle_city` (triangles) | 340 | 234 | 565 | 176 | 444 | 88 | 44 |
| `bicycle_road` | 412 | 120 | 768 | | 444 | 88 | 44 |
| `motorbike_standard` | 1 326 | 264 | 990 | 48 | 524 front, 572 rear | | |
| `motorbike_sport` | 1 116 | 600 | 484 | 48 | 580 front, 572 rear | | |

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `bicycle_city` | 0.64 x 1.17 x 1.79 | 2 379 | lit | the vehicle's origin: the ground under its middle; front wheel to +Z | `BikeBody.cs` (CityBicycle; also stood in the docks and racks by `BikePlaces`). Town bicycle, teal step-through frame, mudguards, chain guard, carrier, wicker basket, lamp, bell. **Axles** (0, 0.34, -0.52) and (0, 0.34, 0.58), wheels 0.68 across. **Bottom bracket** (0, 0.29, -0.08), cranks 0.17; pedals 0.09 x 0.03 x 0.075 whose MIDDLE is on the crank circle at x +-0.13: the right one forward (0.13, 0.29, 0.09), the left back (-0.13, 0.29, -0.25). **Saddle top** (0, 0.93, -0.30). **Grips** along X, 0.03 thick, 0.11 long, centred (+-0.26, 1.14, 0.16), on a bar that rises and sweeps back from the stem. **Steering axis** from (0, 1.00, 0.36) down to (0, 0.70, 0.44). Teal (`BikeDef.Colour` 0x124D70); in parts it is whatever colour the code asks for |
| `bicycle_road` | 0.45 x 1.06 x 1.72 | 2 364 | lit | as `bicycle_city` | `BikeBody.cs` (RoadBicycle). Road bicycle, red diamond frame with a sloping top tube, black deep rims, derailleur, bottle; **a drop bar**: black-taped tops along X 1.00 up and 0.42 ahead of the pivot on a short forward stem, bending forward at x +-0.205 to the brake hoods (about (+-0.205, 1.02, 0.52), levers hanging in front) and down into the drops, which end at (+-0.205, 0.875, 0.43). **Axles** (0, 0.34, -0.49) and (0, 0.34, 0.55). **Bottom bracket** (0, 0.28, -0.07), cranks and pedals as the city bicycle's. **Saddle top** (0, 0.95, -0.29). **Grips: the tops**, along X, 0.030 thick, centred (+-0.13, 1.00, 0.42) (`BikeDef.Grip`): the one part of a drop bar that lies along X, which is what the game's hand rig holds; the hoods and drops are not held. **Steering axis** from (0, 0.99, 0.36) down to (0, 0.72, 0.43). No stand |
| `motorbike_standard` | 0.74 x 1.26 x 2.07 | 3 724 | lit | as `bicycle_city` | `BikeBody.cs` (StandardMotorbike). Naked roadster, navy tank, finned twin, exhaust and silencer on the right, twin shocks, mirrors (1.26 up; the bars are at 1.09), plate. **Axles** (0, 0.33, -0.651) and (0, 0.33, 0.723) (the game's scooter's), wheels 0.66 across, tyres 0.115 and 0.15 wide. **Seat top** (0, 0.83, -0.20), flat from z -0.325 to -0.115. **Pegs** round, along X, 0.032 thick, 0.08 long, centred (+-0.24, 0.34, -0.10). **Grips** along X, 0.034 thick, 0.12 long, centred (+-0.31, 1.075, 0.30). **Steering axis** from (0, 0.98, 0.40) down to (0, 0.80, 0.47); the fork legs run parallel to it through the front axle |
| `motorbike_sport` | 0.76 x 1.14 x 2.08 | 3 400 | lit | as `bicycle_city` | `BikeBody.cs` (SportMotorbike). Sports bike, red with a white belly pan, full fairing with smoked screen and twin lamps (fixed to the frame), tail cowl, upside-down forks, twin front discs; **clip-ons**: a bar clamped to each fork leg under the top yoke, running back and out to its grip. Axles as the standard. **Seat top** (0, 0.84, -0.22), flat from z -0.32 to -0.16. **Pegs** along X, 0.032 thick, centred (+-0.24, 0.38, -0.16). **Grips** along X, 0.034 thick, centred (+-0.27, 0.915, 0.42) (`BikeDef.Grip`), with their levers and reservoirs; the inner ends of the levers are just inside the fairing's rear lip, as on the real thing. **Steering axis** from (0, 0.96, 0.41) down to (0, 0.78, 0.48) |
| `helmet` | 0.28 x 0.31 x 0.32 | 506 | lit | **the Head bone** (the base of the skull); visor to +Z | `BikeBody.Helmet` (`BikeMount` puts it at the Head bone's position with the PLAYER's rotation, each frame). Full-face helmet, white, red stripe, smoked visor. From 0.080 below the pivot (chin) to 0.226 above. The head's middle is 0.113 above the pivot; the opening is 0.096 x 0.117 half sizes (a 0.076 x 0.097 head and 0.02 all round) and it is hollow to 0.208 above the pivot. Hair is not hidden: use the game's `Hat` blend shape |
| `wheel_5spoke` | 0.22 x 0.68 x 0.68 | 1 022 | lit | the middle of the wheel; **the axle along X, the outer face looking along -X** | `GarageShop.WheelIds`, `GarageCar.Wheels`: put in place of the car's own wheel (which is hidden), scaled (width / 0.22, radius / 0.34, radius / 0.34), and turned 180 degrees about Y on the car's right side. **A whole wheel, tyre included**: radius 0.34, 0.22 wide, rim 0.25 in radius with its lip 0.007 inside the outer sidewall, the back closed. Five thick silver spokes; brake disc and red caliper seen between them; chrome cap, five nuts |
| `wheel_mesh` | 0.22 x 0.68 x 0.68 | 1 128 | lit | as `wheel_5spoke` | the same wheel with a cross-laced gold mesh centre (ten pairs of spokes) in a polished lip |
| `wheel_steel` | 0.22 x 0.68 x 0.68 | 1 016 | lit | as `wheel_5spoke` | the same wheel with a pressed steel centre painted white, eight ventilation holes (painted dark, not cut through), chrome hub cap, five nuts |
| `car_spoiler` | 1.40 x 0.20 x 0.26 | 308 | lit | on the boot deck under the middle of its two feet; leading edge to +Z | `GarageCar.Fit`: at (0, DeckPostHeight, Rear + 0.26), X scaled by the deck's half width / 0.70. Raised wing, gloss black: aerofoil 0.12 to 0.17 up between two end plates, **top 0.18 above the pivot**, on two uprights at x +-0.42 whose feet are 0.056 x 0.19 and **reach 0.02 below the pivot** (into the deck, so that no gap shows on a deck sloping up to 25 degrees) |
| `car_roof_bar` | 1.20 x 0.13 x 0.06 | 212 | lit | on the roof under the middle of the bar, at the height its feet stand on; the bar along X | `GarageCar.Fit`: ONE bar, fitted twice, at (0, RoofFootHeight, z), X scaled by (the roof's half width + 0.04) / 0.60. Aluminium aero bar 0.080 to 0.110 up (**top 0.11 above the pivot**; it clears a roof crowned 0.06 over its feet) with a rubber strip and end caps, on two black clamp feet at x +-0.52 that **reach 0.02 below the pivot** |
| `car_bull_bar` | 1.00 x 0.60 x 0.14 | 648 | lit | the bottom centre of the hoop, 0.02 behind the front of its tubes; faces +Z | `GarageCar.Fit`: at (0, NoseLow + 0.05, Front + 0.07), X scaled by the nose's half width / 0.50, Y by the nose's height / 0.60 (0.72 to 1.07 on the cars it fits). Chrome tubular bull bar: outer hoop with its lower corners cut in, uprights at x +-0.275, rails 0.14 and 0.37 up, a dark slotted skid plate; two mounts at the uprights **reach 0.12 behind the pivot** at 0.14 up (into the nose). No round lamps: the Y scale would squash them |
| `bike_dock` | 2.60 x 1.25 x 0.18 | 938 | glow | ground centre, **0.80 behind the line of the hoops**; the bicycles stand on the pivot's line facing +Z | `BikePlaces.Dress` (`Shapes.Prop("bike_dock", root)`, then two city bicycles at x -0.8 and 0). Bike-share dock for three: a rail on the ground from x -1.14 to +1.46 at z 0.75 to 0.90, three wheel hoops 0.72 high at x -0.80, 0, +0.80 on the line z 0.80 (0.087 clear between their legs, a lock with a green light on each), a green pay post 1.25 high at (1.38, 0, 0.80) whose screen and numbered bicycle panel face -Z. A city bicycle at a hoop's x on z 0 has its front tyre between the legs, over the rail and under the hoop's top; its basket and lamp are above and behind the hoop |
<!-- end: garage -->

<!-- module: site -->
<!-- module: site -->
### Civic life, the courts, the station's back rooms (`scripts\props_site.py`, painted by `paint_site.py`, measured by `checks_site.py`)

**The code is the specification**: every id in the first three tables is asked for by the mod, which draws a stand-in of boxes until the bundle has it, and each model has that stand-in's size, pivot and facing (`Scripts\Civic\CivicProps.cs`: `Resolve`, line 157, asks `PropLibrary`; the stand-ins are `CivicStandIns.Build`, line 225. `Scripts\Justice\Courthouse.cs` line 229, `CommunityService.cs` line 334. `Scripts\Law\StationProps.cs` `Holder`, line 56, called from `StationInterior.cs` lines 805 and 813). All points are Unity axes from the pivot. The code letters nothing on any of these models. The four campaign colours are `CivicColours.Party(0..3)` to the digit (amber, teal, plum, olive), as swatches.

How the pieces go together (`Scripts\Civic\SiteDresser.cs`; `checks_site.py` holds the models to it):

- **Scaffold.** `scaffold_bay` every 2.40 m along a wall (`BayWidth`), its pivot 0.12 m off the wall (`WallGap`), deck top 2.40 m up. `scaffold_bay_upper` at the same pivot raised 2.40 m (`DeckHeight`), and another every 2.00 m above (`LiftHeight`). `scaffold_net` at an upper bay's pivot, `scaffold_fan` at a first bay's. Standards are at x +-1.175, not the stand-in's +-1.18: a bay's stand beside the next bay's instead of through them. Ledgers, boards, rails, toe boards, nets and fans run from x -1.20 to +1.20 and meet the next bay's.
- **Hoarding.** `site_hoarding` / `site_hoarding_notice` every 2.40 m, 0.12 m off the wall; nothing of them is further back than z -0.06.
- **Road works.** `trench_cover`, `asphalt_patch` and `road_marking` are 2.00 m long and laid four in a row every 2.00 m: each one's two ends are the same section, so they join. `manhole_open` where the cover was, `manhole_lid` lying 1.25 m further along the lane, `works_tent` over the hole with its open side to the pavement.

Campaign (`Scripts\Civic\CampaignWorld.cs` lines 276, 303, 343, 416, 570, 596):

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `campaign_poster_0` .. `_3` | 0.60 x 0.85 x 0.017 | 144 each | lit | **the centre of its back as the code hangs it** (0.012 m off the wall); printed side +Z | Election poster on a mount: a band of stars in the party's colour top and bottom, the candidate (a different head for each), VOTE (capitals 0.14 m). **The mount reaches 0.010 m behind the pivot**, to close the gap the code leaves at the wall; the print is 0.007 m in front |
| `campaign_board_0` .. `_3` | 0.60 x 0.93 x 0.46 | 272 each | lit | ground centre; the same on both faces (+Z and -Z) | `sandwich_board`'s frame in the party's colour: the candidate, VOTE (capitals 0.13 m), three stars |
| `polling_sign` | 0.60 x 0.93 x 0.46 | 216 | lit | ground centre; both faces alike | White A-board: POLLING PLACE on a blue band, VOTE HERE (capitals 0.125 m), a ballot going into its box. **No arrow** (the wish-list's): the code stands it 2.8 m along the wall from the door facing back at it, and it is read from both sides |
| `soapbox` | 0.60 x 0.30 x 0.45 | 576 | lit | ground centre | A wooden crate upside down: **the top is 0.30 m up and flat all over** (`CampaignWorld.BoxTop`; three boards 4 mm apart). Slatted long sides, panelled ends with a hand hole. `speech_gesture` keeps the feet inside 0.36 x 0.26 |

Building sites and road works (`Scripts\Civic\SiteDresser.cs` lines 382, 837 to 876, 945 to 952, 992 to 1010, 1054):

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `scaffold_bay` | 2.45 x 2.40 x 1.83 (the bay itself 2.40 x 2.40 x 1.80; the rest is base plates, couplers and sleeves) | 612 | lit | **the ground at the middle of its wall side**; it stands out towards +Z (z -0.015 to +1.815) | The first lift. Standards at (+-1.175, 0.06) and (+-1.175, 1.74) on base plates, ledgers 2.30 up, four transoms, **boarded deck from 2.37 to 2.40 up, z 0.09 to 1.71** (the code stands workers on it 0.80 out). One brace, across the wall side: the way through along X is clear below 2.0 m. Yellow sleeves on the street-side standards from 0.30 to 1.85 |
| `scaffold_bay_upper` | 2.43 x 2.00 x 1.81 | 528 | lit | as `scaffold_bay`, on the deck below | A lift above: the same plan, its own deck from 1.97 to 2.00 up; on the street side (z 1.69) guard rails 1.00 and 0.50 up and a toe board to 0.15, which guard the deck it stands on; spigot collars at the foot of the standards |
| `scaffold_net` | 2.38 x 1.96 x 0.012 | 192 | lit | as `scaffold_bay_upper`: the net is 1.80 m out, from 0.02 to 1.98 up | Green debris netting for one upper bay, the same from both sides, a little slack. Opaque |
| `scaffold_fan` | 2.40 x 0.81 x 0.88 (from 2.04 to 2.85 up) | 120 | lit | as `scaffold_bay` | The protection fan: boards sloping up 28 degrees from the first deck's outer edge (z 1.80, 2.41 up) to (z 2.60, 2.83 up), on two raking tubes from the street-side standards |
| `site_hoarding` | 2.40 x 2.40 x 0.10 | 214 | lit | ground centre of the stand-in's sheet: the mesh is z -0.06 to +0.04; painted side +Z | Blue painted panel, a white band from 2.23 to 2.37, a DANGER KEEP OUT sign 0.95 x 0.41 (capitals 0.14 m) centred 1.70 up, a hard-hat roundel either side; timber frame and concrete feet behind |
| `site_hoarding_notice` | 2.40 x 2.40 x 0.10 | 282 | lit | as `site_hoarding` | The same carrying the board instead of the warning sign: white, 1.20 x 0.80 centred 1.50 up, OPENING SOON (capitals 0.17 m), face at z 0.040 |
| `site_notice_board` | 0.90 x 1.80 x 0.45 | 484 | lit | ground centre; read from +Z | Two galvanised posts at x +-0.38 on weighted feet 0.45 long; board 0.90 x 0.65 centred 1.45 up, face at z 0.040: NOTICE (capitals 0.13 m) on a blue band, a site plan and a sheet of small print. The reader stands 0.9 m in front (`SiteDresser.Notice`) |
| `skip_bin` | 3.40 x 1.25 x 1.70 | 722 | lit | ground centre; its length along X | Builder's skip: sloped ends, rim rail, four lifting lugs, CITY SKIPS on both long sides (capitals 0.20 m), rubble and timber to 0.15 m under the rim |
| `road_sign_works` | 0.75 x 1.55 x 0.60 | 488 | lit | ground centre; face +Z | ROAD WORK AHEAD (capitals 0.16 m) on an orange board 0.75 square with rounded corners, bottom edge 0.775 up, face at z 0.026, on a steel stand with a sandbag over its back rail |
| `trench_cover` | 1.00 x 0.02 x 2.00 | 237 | lit | ground centre; lies along Z | 2 m of open trench: a painted trench 0.56 wide (cut sides, an iron main, a red duct) between two banks of broken surface with lifted slabs. Its ends join the next piece's |
| `asphalt_patch` | 1.20 x 0.012 x 2.00 | 18 | lit | ground centre; lies along Z | 2 m of fresh surfacing, rolled edges, sealed along both sides. Its ends join |
| `road_marking` | 0.10 x 0 x 2.00 | 30 | lit | the road under its middle; lies along Z; **flat, one-sided, 0.004 above the road** | Sprayed yellow setting-out line: two strokes with a break, a cross tick, an arrow head |
| `spoil_heap` | 0.90 x 0.35 x 0.90 | 192 | lit | ground centre; any heading | Earth and broken surface, its top off centre, slabs of asphalt in it |
| `works_tent` | 1.50 x 1.90 x 1.50 | 506 | lit | ground centre; **open at +Z** | Frame tent over an open cover: legs at (+-0.72, +-0.72), yellow walls on -Z and both X sides with a red and white reflective band 1.0 up, pyramid top with an orange valance (eaves 1.53), the door rolled up under the front eave. No floor; nothing inside below 1.3 m |
| `manhole_open` | 0.90 x 0.06 x 0.90 | 334 | lit | ground centre | A square of broken-out bedding 0.02 high, the iron frame standing 0.06 up (0.80 across outside, 0.62 inside), the shaft painted inside. It has no lid of its own |
| `manhole_lid` | 0.66 x 0.05 x 0.66 | 110 | lit | ground centre; round | Cast-iron cover lying flat: tread pattern, CITY SEWER, two key holes. The cover in place, and the one lifted out |

The courts and the station (`Scripts\Justice\Courthouse.cs`, `CommunityService.cs`; `Scripts\Law\StationInterior.cs`):

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|
| `courthouse_sign` | 1.42 x 1.95 x 0.42 | 856 | lit | ground centre; **read from +Z**; its back to a wall 0.30 m behind | The stand-in's sign made properly: two black posts at x +-0.60 on stone feet with brass ball finials to 1.95; a navy board 1.30 x 0.62 centred 1.52 up, face at z 0.025, lettered COURTHOUSE (capitals 0.14 m) and "EQUAL JUSTICE UNDER LAW" under a pair of scales; a brass cap over it. English only: the stand-in's translated lettering is not added to the model |
| `litter_pile` | 0.43 x 0.10 x 0.41 | 446 | lit | ground centre; any heading | A crushed drinks can, a ball of paper, a flattened carton, a paper cup on its side with its lid off, a sheet of newspaper, a crisp packet, three cigarette ends, all within 0.23 m of the pivot. `litter_pick`'s hand closes 0.55 m ahead of the player |
| `office_desk` | 1.40 x 1.16 x 0.70 (the top is 0.75 up; the rest is the screen) | 954 | lit | ground centre (the code stands it by its bounds: the footprint is exactly the top's); **whoever works at it stands at +Z**, its back to a wall | Wood top on a dark steel frame, three drawers on the right (x +0.24 to +0.66) facing +Z, a modesty panel at the back; a screen facing +Z showing a street map, keyboard, mouse, a case file, a tray of paper, a mug |
| `evidence_door` | 1.04 x 2.12 x 0.066 | 622 | lit | the floor under the middle of its back face (hung by its bounds); read from +Z | Closed grey steel door in a dark frame: a blue plate lettered EVIDENCE 0.70 x 0.16 centred 1.62 up (capitals 0.105 m: a door plate, not a street sign), lever handle and lock at x +0.34, 1.02 up, a keypad over it, kick plate, three hinges at x -0.455, a closer on the head. English only |

Not asked for by code (made for an earlier wish-list; kept because they are done):

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use / grips / which feature |
|---|---|---|---|---|---|

Atlas: 28 regions (5 swatches: `site_party_0` .. `_3`, `site_door`; 23 decals), 452 096 pixels with their gutters. One word is one strip that several props share (`site_vote` is on ten props), the stars are geometry. Module total 12 633 triangles.
<!-- end: site -->
<!-- end: site -->

<!-- module: tow -->
### The tow truck (`scripts\props_tow.py`, painted by `paint_tow.py`, measured by `checks_tow.py`)

**The mod's own rollback tow truck** (`Traffic/Tow/TowTruck`), on no vehicle of the game's, driven by the city bus's driver
(`Transport/BusDriver`). A cab-over truck 8.3 m long, its cab 2.26 m wide and its bed 2.40, on two axles 4.60 m apart, in the
livery of a firm of the city's own (Bridgeway Towing: white over a navy skirt, an amber stripe round the cab), an amber light bar
on its roof. **Its parts are modelled where they lie at rest, in the truck's own space**, so the code puts each on at the truck's
origin and moves the subframe and the bed from there: the subframe turns nose up about (0, 0.89, -4.45) by up to 13 degrees, the
bed slides back along it by up to 4.12 m (`TowRules.DeckPose`), and its tail then lies 4 cm over the road 8.89 m behind the
origin. `checks_tow.py` holds every figure `TowRules` and `TowTruck` use to the model's. **The wheels are the city bus's**
(`city_bus_wheel`, `city_bus_wheel_twin`) drawn at 0.45 / 0.48 of their size: no meshes of its own for them. `previews\scene_tow_loading.png`
shows the bed down with a car-sized box at its foot, `scene_tow_loaded.png` the bed up with one on it.

| id | size | triangles | material | pivot and facing | use |
|---|---|---|---|---|---|
| `tow_truck` | 2.71 x 2.61 x 8.16 | 2 996 | lit | **ground centre under the middle between its axles**; nose to +Z | `TowTruck` (`Shapes.Prop` under its shell, which leans and dips). **Axles at z +2.30 and -2.30** (`TowRules.AxleFront`, `AxleRear`), wheels at x +-0.98 (front) and +-0.90 (rear pair), 0.45 in radius. Cab from z 1.50 to 3.30, its roof 2.615 up; the bumper's face at z 3.42 (`TowRules.Nose`), its tow eyes and plate 6 cm beyond. **The light bar** on the roof, the middle of its underside at (0, 2.615, 2.40) (`TowTruck.BarAt`), 1.40 long: the code shows `tow_bar_lens` over each half in turn. **Control levers on both sides** at z 0.75 (`PanelAhead`), five knobs 1.00 m up reaching x +-1.24 (`PanelOut`): `TowService` stands the operator 0.46 m out from them for `pump_panel`. Lockers between the cab and the rear wheels, the chassis rails to z -4.55, the underride bar with red and white stripes, the ram's mount on the chassis at (0, 0.60, -1.00) (`RamFoot`). Nothing of the body behind the cab reaches the bed's underside (0.94 m) |
| `tow_truck_tilt` | 1.10 x 0.14 x 5.40 | 176 | lit | **the truck's origin**: modelled where it lies at rest | The subframe: two rails 0.10 m square at x +-0.40 from z -4.50 to 0.90, on the chassis rails, cross members, the pivot tube across at (y 0.89, z -4.45) (`TowTruck.TiltPivot`). The ram's head under it at (0, 0.84, -2.50) at rest (`RamHead`): the code draws the ram between the two |
| `tow_truck_bed` | 2.42 x 1.24 x 6.15 | 686 | lit | **the truck's origin**: modelled where it lies at rest | The bed: its top 1.06 m up (`TowRules.BedTop`) from its tail at z -4.85 (`BedTail`) to the headboard at 1.17 (`HeadBoard`), 2.40 wide, the underside tapering to a 3 cm lip over the last 0.55 m; steel planks with hazard stripes at the tail, edge rails, red and white strips along the sides, marker lamps. The headboard lettered on its back, two work lamps on it. **The winch** before the headboard: its cable leaves at (0, 1.18, 0.84) (`TowTruck.WinchAt`), where the code starts the cable it draws. A car up to 5.6 m long fits between the tail and the headboard less 0.30 (`TowRules.LongestCar`) |
| `tow_bar_lens` | 0.69 x 0.10 x 0.26 | 44 | glow | **the middle of the underside of the light bar** (`tow_truck`'s (0, 2.615, 2.40)); the lens is at +X | The +X half of the light bar again, 3 mm proud of it all round, in the glow material; the code turns a second one 180 degrees about Y for the other half and shows them in turn while the truck is at work, with two amber point lights over the bar |
| `tow_truck_light_head` | 1.58 x 0.11 x 0.00 | 32 | glow | **the truck's own origin**, as `tow_truck` | The lenses of the two headlamp units (the city bus's `svc_headlamp`, made 0.36 x 0.205) again, 1.5 mm proud: from dusk |
| `tow_truck_light_tail`, `_brake` | 1.88 x 0.11 x 0.00 | 4 each | glow | as `tow_truck_light_head` | The tail and the brake lenses of the two back units (the bus's `svc_bus_tail_lamp`, made 0.12 x 0.48), faces at z -4.66 under the bed's overhang |
| `tow_truck_light_left`, `_right` | 0.33 x 0.17 x 8.01 | 6 each | glow | as `tow_truck_light_head` | A side's indicators: the outer end of the headlamp unit, the top of the back unit, the repeater on the cab's side. Both blink together while the truck stands at work |

Atlas: 10 regions (2 swatches: `tow_blue`, `tow_amber`; 8 decals: the light bar, the doors, the headboard, the grille, the plate,
the deck, the side strips, the underride bar's stripes). The glass, the lamps and the wheels' faces are the service vehicles' regions.
<!-- end: tow -->
### The tech sector's buildings (`scripts\props_tech.py`, painted by `paint_tech.py`, measured by `checks_tech.py`)

**The code is the specification** (`Scripts\Tech\Sites\SiteProps.cs` asks `PropLibrary` for each id and draws a box of
the same size until the bundle has it; `Scripts\Tech\Sites\SitePlan.cs` and `RoomPlans.cs` lay them out). Nothing is
lettered on these models: the company's name on the logo wall and the cloud's name on the sign are the mod's own
lettering in the game's font. The racks' status lights are painted dark on the doors; `dc_leds_a` and `dc_leds_b` lie
exactly over them and the mod draws them in two materials of its own that it makes blink, out of step with each other.

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use |
|---|---|---|---|---|---|
| `dc_rack` | 0.60 x 2.00 x 1.09 | 116 | lit | ground centre of its 0.60 x 1.07 footprint; **front +Z at 0.535** (the handle 0.02 proud) | 42-unit rack of eleven servers; in rows, fronts on a cold aisle |
| `dc_rack_ai` | 0.60 x 2.00 x 1.20 | 216 | lit | ground centre; front +Z at 0.600 | AI accelerator sleds behind the door, liquid cooling's two pipes and manifold at the back |
| `dc_rack_network` | 0.60 x 2.45 x 1.09 | 172 | lit | as `dc_rack` | Patch panels, switches and their cables; a cable riser from its top to the tray 2.45 up |
| `dc_leds_a`, `dc_leds_b` | 0.04 x 1.55 x 0 | 28, 32 | glow (the mod's own) | **a rack's pivot** (0.065 forward on `dc_rack_ai`) | The doors' status lights, 0.002 m proud of the front, in two sets |
| `dc_cooling` | 1.80 x 1.96 x 0.90 | 70 | lit | ground centre; front +Z | Computer room air conditioner: louvres, panel, filter; at the end of a hot aisle |
| `dc_ups` | 0.80 x 1.90 x 0.85 | 58 | lit | ground centre; front +Z | Battery cabinet against a side wall |
| `dc_tray` | 0.46 x 0.58 x 2.00 | 252 | lit | **the middle of the tray's underside**; runs along Z | Ladder tray (0.40 between the rails) with a loom and a fibre duct, hanger rods 0.55 up; 2.45 m over a row, scaled along Z to the row |
| `dc_floor` | 2.40 x 0.02 x 2.40 | 12 | lit | ground centre | Four by four raised floor tiles; scaled to the panel |
| `dc_floor_vent` | 0.60 x 0.024 x 2.40 | 12 | lit | ground centre; runs along Z | Four perforated tiles, lying on the panels down a cold aisle |
| `dc_ops_desk` | 1.60 x 1.21 x 0.80 | 378 | lit | ground centre; **whoever works at it stands at +Z** | Operations desk, top 0.75, three screens of dashboards |
| `hq_reception` | 2.64 x 1.20 x 0.94 | 282 | lit | ground centre of its 0.90 deep footprint; **visitors at +Z** | Counter 1.10 up, the work surface 0.75 behind; a dark band across the front from 0.25 to 0.35 up (face at z 0.452) that the mod covers in the company's colour |
| `hq_logo_wall` | 3.42 x 2.61 x 0.30 | 156 | lit | ground centre; front +Z | Free-standing slatted wall; the dark plate 2.50 x 1.10, centred 1.60 up with its face at z 0.080, takes the company's colour and name |
| `hq_screen` | 1.60 x 0.95 x 0.06 | 58 | lit | **the middle of its back**; front +Z | Wall screen of dashboards, hung with its back on the wall |
| `tech_rack_small` | 0.60 x 1.20 x 0.82 | 114 | lit | ground centre; front +Z | A server closet rack in a tech office |
| `tech_bench` | 1.40 x 1.21 x 0.70 | 320 | lit | ground centre; whoever works at it stands at +Z | A developer's desk with two screens of code and a tower |
| `tech_whiteboard` | 1.81 x 1.21 x 0.08 | 74 | lit | the middle of its back; front +Z | A whiteboard with a sketch of a system and notes |
| `dc_sign` | 2.40 x 1.42 x 0.40 | 112 | lit | ground centre; read from +Z | Monument sign; a glass plate 2.00 x 0.60 centred 0.95 up, face at z 0.126, for the cloud's name |
| `dc_booth` | 1.84 x 2.42 x 1.84 | 220 | lit | ground centre; front +Z | Security booth glazed on three sides, its door at the back, SECURITY over the front |
| `dc_barrier` | 0.48 x 4.45 x 0.40 | 92 | lit | ground centre of the post | A vehicle barrier with its arm raised |
| `dc_fence` | 2.50 x 2.20 x 0.25 | 192 | lit | ground centre; runs along X | 2.5 m of security fence with an outrigger |

Scenes: `scene_server_room`, `scene_hq_lobby`, `scene_tech_office`, `scene_dc_frontage`. Atlas: 19 regions (4 swatches,
15 decals), 465 024 pixels with their gutters (the floor tiles at 128 x 128). Module total 2 966 triangles.
<!-- end: tech -->

## The second bundle's street furniture (`models\<id>\`, modelled in Blender)

| id | size (X x Y x Z, Unity) | triangles | material | pivot and facing | use |
|---|---|---|---|---|---|
| `atm` | 0.90 x 1.90 x 0.48 | 290 | glow | ground centre of the footprint; **the screen, keypad, card reader and cash drawer face +Z**, the back is a plain panel | a cash machine beside every bank's door (`Scripts\Economy\Pocket\Atm\AtmPoints`, the prop id `atm`): the plinth 0.10 m, the steel cabinet to 1.72 m, a blue header over the whole width to 1.90 m; a lit screen 0.44 x 0.40 m with three keys each side at 1.16 to 1.56 m, a keypad of twelve keys on a slanted shelf at 1.0 m, the card reader beside it, the cash drawer with its green light at 0.70 to 0.88 m. Plain finishes only (swatches `steel_dark`, `paint_blue`, `gloss_black`, `glass`, `aluminium`, `plastic_green`, `lens_amber`, `rubber_black`). The model script is kept outside the repository; the budget is 600. While the bundle lacks it `Jobs\JobProps` draws a box stand-in of the same size |

### Single props of the second bundle (Blender exports, one folder each in `models\`)

| id | size (m) | triangles | pivot and facing | use |
|---|---|---|---|---|
| `basketball` | 0.24 x 0.24 x 0.24 | 320 | the middle of the ball | Shoot hoops (`Scripts\Leisure\Activities\Hoops.cs`): in the player's right hand from the start of the throw to the release of `throw_ball`, then flown to the rim and let fall; its plain stand-in (`LeisureProps`) is an orange drum with a black band, of the same size |
| `goods_rose_red`, `_pink`, `_white` | 0.11 x 0.24 x 0.10 | 402 | ground centre of the pot; front +Z | the gym goods and flowers (`Scripts\Goods`), all eighteen made by `scripts\goods_models.py`, which also draws their pictures (`Bundles\goods_icons`): three roses in a pot. On a shelf a model is sized to the place of the game's own good (`GoodsShelf`), put down it stands as it is (`GoodsLook`) |
| `goods_lily_white`, `_orange` | 0.15 x 0.22 x 0.12 | 210 | the same | lilies in a pot |
| `goods_tulip_red`, `_yellow`, `_purple` | 0.11 x 0.24 x 0.10 | 288 | the same | tulips in a pot |
| `goods_orchid_purple`, `_white` | 0.15 x 0.23 x 0.12 | 362 | the same | an orchid in a pot |
| `goods_sunflower` | 0.12 x 0.26 x 0.11 | 252 | the same; the flower looks to the front | a sunflower in a pot |
| `goods_lavender` | 0.11 x 0.26 x 0.10 | 418 | the same | lavender in a pot |
| `goods_daisy` | 0.11 x 0.18 x 0.10 | 336 | the same | daisies in a pot |
| `goods_succulent` | 0.11 x 0.13 x 0.11 | 172 | the same | a succulent in a pot |
| `goods_protein_shake` | 0.07 x 0.18 x 0.06 | 112 | ground centre; the label faces +Z | a bottle of protein shake |
| `goods_protein_bar` | 0.16 x 0.15 x 0.06 | 156 | the same | protein bars in their box |
| `goods_supplement_tub` | 0.13 x 0.18 x 0.13 | 102 | the same | a tub of supplements |
| `goods_shaker` | 0.08 x 0.20 x 0.09 | 96 | the same | a shaker bottle |

## Fit to the character

`CharacterAssets\scripts\extract_reference.py <game data> PropAssets\_reference PropAssets\_tools\pylib` (needs
UnityPy in that pylib) reads the game's detailed character for measuring. Nothing from it is used by the build:
the two sizes taken from it are the constants `WAIST` and `HEAD` at the top of `props.py`, and the local
positions in the table above.

## Add a prop

1. Write a function in the module it belongs to, `scripts\props_<name>.py` (copy the nearest one), and add it to
   that file's `PROPS` with a triangle budget. A new finish or lettered face goes in the module's
   `paint_<name>.py` (`register` returns the swatches and the painters). Add them at the end: regions are painted
   in order from one random stream, so appending leaves every earlier region as it was. If a clip will hold the
   prop, add its grip to `checks_<name>.py`. A new module is three such files and its name in the `EXTRA` lists
   of `atlas.py`, `props.py` and `check_life.py`.
2. `python scripts\atlas.py` if the atlas changed, then `blender -b -P scripts\build_props.py -- <id>` and look
   at `previews\<id>.png`. Repeat.
3. `build.ps1`, add a row to the tables above, then the mod's own build.

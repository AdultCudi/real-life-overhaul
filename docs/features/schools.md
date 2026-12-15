# Birchwood School

## In a sentence

A school for ages 5 to 17 on the west square of Cedar Heights (Uptown's west half, a district of its own since 27 Oct 2026), built of the city's own designs and the game's own pieces, and the city's twelve schools as one market: the player may buy Birchwood School and any other school that is for sale, name them, and run them as a network (each with its fee, classes, teachers' pay, scholarships and headteacher) against four education trusts and the council, who run theirs by the same rules, with terms, results day, inspections and a league table in the City Ledger; the player's own children can go there.

## Where the code is

- Folder: [`Scripts/Schools`](../../Assets/Mods/RealLifeOverhaul/Scripts/Schools/) (namespace `RealLifeOverhaul.Schools`).
- Read first: `SchoolRules.cs` (every rule, game-free), `SchoolGrounds.cs` (the campus on its block, game-free), then `SchoolsDirector.cs`.

```
SchoolRules          game-free: the catalogue of twelve schools, families sharing the paying places, teaching, results day,
                     inspections, a name's drift, staffing, the pay war, money, worth and prices, the owners' week, the
                     calendar, a day's pass, the district's lift
SchoolState          game-free: a school's record (and its SportFile), the market's state, the City Ledger's news
SportRules           game-free: school sport: the pairings, styles, strength, the match model (and the player's match: the fixtures that wait for them, their plan), the table, the season, a day's pass, the owners' sport steps
SchoolStore          game-free: the line in the save (reallife:schools)
SchoolGrounds        game-free: the main school's lot, the hall and the junior block, the court, the green, the pitch, the
                     fence with its three gates, the families' squares
  Dressing           game-free: the court as two half courts with its fence, the paths, the lawns' trees, benches, table groups, bins,
                     climbing frames and planters, the eleven squares people gather in and when, the routes on foot, the two spots the player stands at for a match
SchoolsBridges       what it asks of family life and the council; filled by Wiring.SchoolLinks
SchoolsGame          the one file that touches the game: the clock, money, notices, the main school declared and cut, the
                     pieces copied, the hall and the junior block, the families at the gates, the guider, the traffic
  .Fixture           the player's match as the game sees it: the destination marker and the game's panel at the touchline or the court's side,
                     and each half as a sitting on the game's own activity panel
CampusLookRules      game-free: the three models' facts, the game's materials by name, where a model stands on a door or a plot, what is solid and carved, the load's lines
CampusLook           the game's side of the look: the materials found, the models stood (the main school over the copy engine's building, the blocks solid), measured, given back
SchoolFloors         the main school as the floors core holds it, the game's school on three floors
SchoolsDirector      the state and its timing, the save, the district save's view, the lift
  .Campus            the place at a load and once a second
  .Look              the models at a load (or when the bundles are read), the fallback to the copy engine's designs
  .LookTests         the look's two test entries
  .Market            a day's pass, the week's book and the player's levers (any school they run)
  .Network           buying and selling any school (after the game's question), the player's names for a school and their network
  .Sport             the sport's day once a second, what the player hears of it, the two sport levers, the two tests
  .Fixture           the player's matches: the fixtures that wait, the panel's words and presses, the kick-off, the two halves, the talk, the final whistle,
                     the public question about the court, the match test
  .Paper             the City Ledger's pieces
  .Tests             the test entries
SchoolsPage          the Campus app's Schools tab (asked through CareersBridges.SchoolsTab)
SchoolsText          the locale keys
SchoolsGuide         the feature list's entry: the option, the line, the Guide's figures, the tests, the clean-up
```

One line or a few each elsewhere: `Core/Settings.cs` (`uptown_campus`), `Meta/OptionsTree.cs` (its section after the landmarks'), `Meta/FeatureCities.cs`, `Core/FeatureOwners.cs`, `Core/RealLifeOverhaulMod.cs` (registered after the landmarks; the director before the made buildings'), `NewBuildings/NewBuildingsRules.cs` (its street, Birchwood Green), `Uptown/LayoutRules.cs` (the campus's square), `Careers/CampusApp.cs` and `CampusApp.Schools.cs` (the tab), `Careers/CareersBridges.cs`, `Family/FamilyBridges.cs`, `Family/Children*.cs` (the fee, reports and school run), `Wiring/Wiring.cs` and `Wiring/Wiring.SchoolLinks.cs`.

## The campus

On block 202, the plan's west square, which was meant as a park and never laid as one: 70 by 120 m between Birch Street, Elm Street, Uptown Avenue and Summit Avenue.

- **The main school** on Uptown Avenue: a made building of the copy engine (a K1 office's design picked by its id) at 1 Birchwood Green, a street of the mod's own, its front a forecourt back from the gate, three storeys, cut out of both walking meshes. What is seen of it is its own model ("The look" below); the building's door, floors, walls and click are the engine's. The floors core holds it with the game's own school on each floor (structure D1, layout GarmentDistrictSchool): the juniors, the middle school and the seniors, five classrooms a floor; its door panel opens school days from 07:00 to 18:00. The game's classroom doors there belong to its business school's diplomas, so their colliders are switched off once a floor is laid.
- **The hall** on Birch Street and **the junior block** on Elm Street: their own models ("The look" below), solid and cut out of the walking meshes, standing clear of the fence; the city's designs fitted to their plots are the fallback only.
- **The courtyard:** between the hall's back and the junior block's (15.4 m, `SchoolGrounds.Courtyard`): the court (below), the plaza north of it with two benches, a table group and two trees, and the strips beside the court's fence left open to walk.
- **The court:** the game's basketball court plane is a HALF court (7.73 by 5.13 m at the scale the game places it, its hoop 0.6 m in from its baseline, at the middle of it; the Skatepark stands two back to back). The campus stands two the same way, each stretched evenly by 1.55 to 11.98 by 7.95 m (15.9 m in all), each with the game's hoop at its baseline facing in (the backboard to the baseline), a net hung from the rim (a short twelve-sided cone drawn with the game's chain-link material: the game has no netted hoop it draws on its own, the Skatepark's and Sunset Park's being static batches, and the hoop prefab has a bare rim) and the game's playground fence round the court: whole on the south baseline and the long sides, open 3.6 m in the middle of the north baseline to the plaza. **The plane lies at 0.09 m**, over the block ground's grass top (0.0552 m, its mesh, Build 3682): at 0.03 m, as it was, it was under the lawn, which was why the hoops stood on bare grass. The pitch lies at 0.09 m too.
- **The playing field:** the building sites' bundle's pitch (Crest Field's), stretched evenly by 0.76 to 39.5 by 36.5 m at the north end, 6 m in from the north fence and 15 m from the east and west (`PitchNorth`, `FieldMargin` 5 m: a margin to walk and plant in). No new prop.
- **The fence:** the game's playground fence modules (Industry City's, 1.4 m each), end to end round the block in seven runs, open at the main gate on Uptown Avenue, the side gate on Elm Street and the field's gate on Summit Avenue; one carving box a run.
- **The families:** in the school run's hours (07:30 to 09:00 and 14:45 to 16:15, Monday to Friday) and on a term's open day, while the player is within 300 m, the game's own pedestrians gather on the pavements before the main and side gates (`PeopleGame` zones).
- **On the map:** a Schools row (the paper icon, shown in the street too as every claimed building's row is) with a marker at the main gate, and the school in the map's search by its name (the card's path).

## The card

The game's building card (BuildingResume) read the main school as the K1 office it is built from: "1 Birchwood Green, 30, 660 m2 (K1), 50, OFFICE, Neighborhood: Cedar Heights, CLOSED, right click for options", closed because the registration holds no business and so no hours (Player.log of 26 Oct 2026, a Friday at 14:56). The main school is now filed in the mod's one card path, `SpecialBuildings` (the university's, the precincts', the courthouse's and the hotels'), `SchoolsDirector.FileCard`: its **name** Birchwood School, its **kind** "School" (`reallife_schools_card_type`), the state line the game's own for a business (`buildingresume_open_closing_in_hours` and its three kin: "Open, closing in 4 hours" in green, "Closed, opening in 61 hours" in red) **by the school's own hours** (`SchoolRules.Open`: a school day, 07:00 to 18:00, whole game hours as the game's cards count them; the floors core's door opens by the same rule), **who runs it** in the card's owner line ("Run by the council", "Run by Meridian Schools", "Run by you", from the school's file) and the card's "click to enter" while it is open. `SpecialBuildings.Facts` gives an entry a callback the card asks once a second; `SpecialNames.Facts` writes the lines. Only what the card shows changes, never the save; with the option off the game's own card is back. The right-click options are the game's (the building's info in BizMan and, on the city map, set destination): renting is refused for every building of the mod's own book. The hall and the junior block are looks with no controller, so the game shows no card for them; the Schools row of the map's filters and the map's search list the school as the book names it.

## BizMan's page

The same building in the game's BizMan app (Player.log and the owner's screenshot of 26 Oct 2026, 1 Birchwood Green) read "OFFICE BUILDING", "Building owned by Undefined", "This building is not for sale", "Taken by Birchwood School", and on the right the game's form "Select the business you want to start" with an empty list and a Start Business button. The mod's one path for a building it holds in BizMan is `ClaimedPresentation` (`Core/ClaimedOffers.cs`: no offer to rent, buy or take over, the "Taken by" line); the school goes through it and no second path was made. The game writes "Undefined" because the registration of a made building has no owner (`BusinessHelper.GetBuildingOwnerDescription`), and it left the form to start a business up because the page only put out the rent, sale and offer boxes. Now, for a building the book holds and the player neither rents nor owns in the game's registration:

- **The owner** is the school's: `SchoolsDirector.SayCard` fills `SpecialFacts.OwnerName` (the city council, from `reallife_schools_owner_name_council`, or the trust's name) or `OwnerYou` (the player: their own name), asked through `SpecialBuildings.PageOf` when the page is written, and written in the game's own words (`building_rival_owner_description`, "Building owned by ..."). Never Undefined.
- **The form to start a business** (`StartBusinessUI`) is put out with the other boxes every frame the page shows the building (`TakenPageRules.OffersStart`), and the school's own line stands in the place of "Taken by": "Run by the council", "Run by Meridian Schools", and for the player "Run by you. Open the Campus app, Schools tab, to run it." (`reallife_schools_page_player`; the school is run from the Campus app's Schools tab, not from BizMan).
- **The kind of building** reads "School", the card's own words (`reallife_schools_card_type`), written over the game's "Office building" in the page's `BuildingTypeLabel` once the page is written. It is a line of text only: the game's own logic reads `Building.BuildingType`, which is not touched.
- **The hall and the junior block** are looks with no registration or controller of their own, so BizMan has no page for them.
- **The card's run-by line** is the hover card's (`BuildingResume.rivalBusinessOwner`, written by `SpecialNames` each second over the game's hourly rewrite). The panel in the owner's card screenshot (name, "School days, 07:00 to 18:00", OPEN, the three floors) is the door panel of the floors core, whose game box has three lines and no owner line, so it never showed one.

Checks: EconomyCheck `CampusPageChecks.cs`.

## The dressing

Laid with the campus behind the loading screen from the game's own pieces by the shared finder (`GamePieces`), game-free in `SchoolGrounds.Dressing`, deterministic, nothing per frame, each piece cut out of both walking meshes as the parks' trees are (`SchoolsGame.Obstacle`):

- **Paths** of the game's pavement material (the parks' way, `ParksGame.PavingMesh`, 0.09 m): the main gate to the main school's door (following the door where the copy engine puts it), along the front to each yard and down each yard; the side gate and the field's gate to the plaza, the court's opening and the field; the green's cross path from the side gate to the hall's and the junior block's north ends (their doors face Birch and Elm Street, 0.2 m inside the fence, so no path can reach them: the paths end at their ends).
- **Trees** (the Vegetation root's broadleaf, birch, beech and maple), **benches** (the pavement bench, found in Madison Square Park's group where its own root is not there at a load), **table groups** (Madison Square Park's round table with four chairs people sit on), **litter bins**, **climbing frames** (the Industry City playground's, the one piece of it not drawn in a static batch) and **planters** (the game's broadleaf bush: four on the forecourt 1.2 m in front of the main school's front wall at 13.5 and 17.5 m either side of its middle, two 1.0 m in front of the junior block's door).
- **Clear:** 0.9 m from the fence line, nothing in a gate's way, off the paths (the plaza's paved square aside), off the buildings' bodies, the court and the field.

There are no bicycle stands: the game's only one is its bike-share dock (`Prefab_BikeRentalStand`), which stood as a tall bare black slab on the green in the owner's screenshots of 26 Oct 2026 (the one at 64 m across and 73 m along the block), so the campus has none, and Uptown's street furniture no longer lays it either (the same copy; the cause was not visible from the scene's files: its materials, its LOD group or a shader may all be at fault, so it is left out rather than shown wrong).

## The people

The game has no child models: the people are its own pedestrians, adults and teenagers of its pools, so a pupil is as old as the game's youngest pedestrian; the families at the gates were always these. They gather in squares of ground, the game's own zones copied (`PeopleGame.Zone`), by the school's clock (`SchoolRules.CrowdMoments`), only while the player is within 300 m, none at night or at the weekend:

| Moment | Squares |
| --- | --- |
| School run (07:30 to 09:00, 14:45 to 16:15) and a term's open day | the pavements before the main and side gates, the forecourt before the main door |
| Morning break (10:30 to 10:50) | the plaza, the court, the two yards |
| Lunch (12:30 to 13:30) | the forecourt, the plaza, the court, the green's tables, the two yards |
| After classes (15:30 to 17:30) | the court and the field |
| A match of the player's school (15:00 until full time at 17:00, and as long as the player is at it) | the touchline along the pitch's south line (soccer) or the plaza at the court's open end (basketball), on top of the squares above |

The gates are the ways in and out: the walking meshes join the campus to the pavements there, and the fence is cut out of them everywhere else. The pedestrians' mesh got the campus only on 26 Oct 2026 (`LayoutPlans.NpcGround` took the parks' paths and not the campus's block, so the owner's Player.log said "people can walk 0 of 9 routes ... the player 9" and the lawns were empty while pedestrians walked the street): `LayoutPlans.Campus` now adds the campus's whole block to their plan as it is in the player's, reaching `ParksRules.PavementReach` over the pavements round it (NavCheck `UptownCampusWalkChecks`). A load, a few seconds after the campus stands, writes one line, `Schools check (campus reach)`: whether people (the NPC agent type) and the player can walk each of nine routes from a gate to the main door, the yards, the court, the plaza, the hall's and the junior block's ends and the field on the walking meshes as grown. No basketball or hoops activity exists in the game or the mod: a "shoot hoops" one would need a clip of the mod's own (a dribble and a shot, the game's animation controller has none for a ball), a ball prop (not among the game's pieces: a new prop, in `reallife_props_2`), a place the click starts it at, the game's own `PlayerActivityUI` panel with its skip and fast forward as the chess and fishing have, and an NPC side (the same activity on the court's squares); it is not built.

Every piece is the game's, found once a load behind the loading screen (the one of its name nearest a fixed place of the game's scene, never one in a static batch); a piece not found is left out with one line.

## The look

Birchwood School's three buildings are modelled by hand in Blender (not-in-repo, exported as glTF) and shipped as props of the second props bundle, `reallife_props_2` (`PropAssets/models/birchwood_main`, `_hall`, `_junior`; PropAssets/README.md, "Buildings"). `Schools/CampusLook` (the game's side), `CampusLookRules` (game-free) and `SchoolsDirector.Look` stand them behind the loading screen with the rest of the campus.

- **Materials, and why.** Each model is one mesh with four or five submeshes, so four or five draw calls: the bundle's atlas for the limestone, frames, sashes (swatch_sash, the dark green black of the city's old windows), door, copper, lamps and the rest of the small parts (one tiny 512 x 256 atlas for all three), and the game's own **brick** (`M_Bricks_01`), **roof** (`M_Roof_02`) and **glass** (`M_Glass`: opaque, metallic, grey-blue 0.48, 0.53, 0.56, smoothness 0.87, so it reflects the street and reads dark; the bright teal `M_GlassBlueHue` was the first choice and is the fallback), the junior block's rooftop fence the game's **chain-link** (`M_FenceWire_Occlussion`). Found by name once a load, in one search of the game's materials in memory behind the loading screen (never in play); a kind the game does not have is a plain colour from the model. The other way, baking brick into the atlas, cannot tile (an atlas region is drawn once), so a wall would need a huge picture; the game's brick tiles by the model's world-scale UVs, has its normal map and costs one draw call. Triangles: the main school 14,806, the hall 2,756, the junior block 3,684 (21,246 of the bundle's 60,000), 541 KB on disk (the 26 Oct 2026 re-export: window sashes in their own dark swatch, slimmer sills and lintels, wall lanterns, the JUNIOR SCHOOL letters raised above the canopy, the cone bushes taken out: the planters are the game's own bushes).
- **The main school** keeps its copy-engine building: its controller, door, floors, walls and the click. Its own look is hidden by the engine's own path (`CopyGame.HideLook`, what a construction site's new look does) and the model stands over it with its **door on the building's own door**: the model's door (its front face 1.55 m in front of the front wall, in the middle) is put at `entranceDoors[0].doorTransform` and turned to face the way that door faces, so the click, the walk to the door, the way in, the saved place indoors, the floors core's panel and the door reach rules are untouched. The model's body then stands where that puts it: within 9 m across and 6 m along of where the copy engine's footprint stood, else the model is not stood and the building keeps the look it has, with one line. Its walking-mesh cut is the model's body and its entrance bay (the copy engine's footprint is not its shape). The model joins the building's see-through fade (its hide list) and the city map shows the model's box.
- **The hall and the junior block** stand on `SchoolGrounds.Blocks()` plots, their front wall `Front + 0.5` m back from the block's edge so what stands out of it (the hall's porch, the junior block's canopy) ends inside the fence, in the middle of the plot's width, facing their street. Each has a box collider over its body, joined to the game's see-through fade through the same `CopyLook` the city's copies use, a carving obstacle, and the map's box. With the bundle or a model missing the copy engine's design is asked for as it was, with one line.
- **Lit and faded as the city's copies:** the renderers take the lighting settings (probes, reflections, rendering layer) of the main school's own copy, the layer is the buildings', they are joined to the district's far squares (`FarDistricts.Include`), and the see-through fade is the game's (the models' atlas material has no reveal, so what fades is the model as a whole when the camera is blocked: it is hidden to its shadow, as the game's building is).
- **Measured once a load**, one line in Player.log: each model's triangles and draw calls, the game's materials found (and how long the search took), the time to place all three, and what the design the main school's model replaced drew. Options > Tests has the comparison for the hall and the junior block (`Schools check (compare)`) and a test that stands the look again (`Schools check (look)`).
- **Nothing per frame.** Going Public safe: a local look, nothing saved and nothing sent; old saves are unchanged; with the mod removed the game is the plain game.

## The market

| School | Kind | District | First owner |
| --- | --- | --- | --- |
| Birchwood School | the campus | Cedar Heights | the council, for sale |
| Meridian Prep, Ashford House, Northbridge Academy, Calder College | private | Midtown, Murray Hill, Lower Manhattan, the Hamptons | the four trusts |
| The council's school of each district | free | the game's seven | the council |

- **Families** (3,000 of the city's children at schools their families pay for) share the private schools by each school's pull: its name squared, its fee against the fair fee (60 a day at the start's prices), its scholarships. A school takes what fits its places; the rest wait.
- **Teaching:** the head (35%), the teachers' skill (45%) and the pupils to a teacher against 18 (20%).
- **Results day** at the end of the summer term (two thirds through the year): teaching, intake (scholarships and a waiting list) and the name, with a year's luck of four points; the league table in the City Ledger.
- **Inspections** every 45 days a school: Outstanding, Good, Requires improvement or Inadequate.
- **The pay war** at each term's start: a school short of teachers takes them from the lowest payer when it pays a tenth more.
- **For sale:** a trust's school whose name stands under 70 (of 100), or that has lost money four weeks running; a council school whose name stands under 60; Birchwood always. At the start that is Meridian, Ashford and Northbridge and six of the council's seven (not Calder, not the Hamptons' school). A school's name over the limit takes it off the market.
- **Money** by the day: paying pupils' fees (scholars pay none) less pay, the head, the pupils' running costs and the buildings' upkeep; a council school lives on the council's grant. The council's grants lever (Civic) lifts or lowers its schools' teachers.
- **Worth:** 600 days of its profit, never under 12 million; its owner asks 115%; the trusts pay the player 90%, or offer 105% after the player has held it three weeks. The fee counts at the one the term's families chose the school at (`SchoolFile.TermFee`, set at each term's start and when a council school becomes independent): a fee raised in the term is not in the worth until the next term, so a school bought and put to the dearest fee the same day is not worth more for it. A fee brought down counts at once.

## A network

- **Buying:** the Schools tab marks a school for sale with a For sale chip; its page names the price (115% of its worth, never under the 12 million floor) and has a Buy button, which asks through the game's own question box before it takes the money. Not in a Going Public session. Any number of schools; the weekly book is one transaction for all of them.
- **A council school bought** becomes an independent school (`SchoolRules.Convert`): a fee of 40 a pupil a day (under the fair 60), at most 600 places, no scholarships, the pupils the families choose at once (never the council's thousand free pupils at a fee), upkeep of two and a half a place. Its free places for local families end; the council's other schools take everyone as before. Sold on to a trust it stays independent.
- **The group** (`SchoolRules.Network`, once a day, the same rules for the player and for a trust holding two schools or more): the back office takes 5 per cent off the non-teaching costs for each school after the first, 20 at most; the strongest school's own teaching lends a third of its lead to each weaker one, 6 points at most (`SchoolFile.Shared`); in the week's end a school short of teachers takes up to 4 from a sibling with spare ones (`Redeploy`), their skill blended and no pay premium; the pay war never runs inside a group. A school on its own is a group of one and nothing changes for it.
- **The kit's Schools tab** has everything the old page has (Buy and Sell after the game's question, a trust's offer, the levers, the head's hire, the rename buttons, Birchwood's children), each button calling the same `SchoolsDirector` method; the old page's and the kit's overview show the network. A school the player runs has its levers first in its detail (`CampusLive.Running`): a line each with the figure it stands at between its minus and plus, greyed at its bound; then Birchwood's children and the head with the week's candidates, a button beside each who is better than the head there is. The foot of the page keeps the sale, the two names and a trust's answer. Before 1.0.51 every step was a button at the foot: eleven rows of them stood over the school's own figures.
- **The trusts** buy too: every fourth week the richest trust that holds a school, has room (4 schools at most) and the money for the asking price buys the lowest-named council school that is for sale (`Trade`); never a school of the player's.

## School sport

Every school plays soccer and basketball against the others (`SportRules`, game-free; `SchoolsDirector.Sport.cs`), by one model for all twelve: a fixture of the player's school is played by the same function as the council's. The option is `schools_sport` (on); off, no match is played, no sport term counts and the saved sport figures stay as they were.

- **The calendar:** soccer on Wednesdays (weekday index 2, day 1 is a Monday), basketball on Fridays, school days only. A season is the game's year; the league tables start again when a new year's first day passes and the leader of each sport (with a match played) is crowned: a title, ten on its sport name, the City Ledger's piece. In a 60 day year soccer has nine rounds and basketball eight, so each school meets eight or nine of the other eleven ("a short league").
- **The pairings** are the circle method over the twelve ids (`SportRules.Pairing`): position 0 fixed, the rest turned by the week of the year, slot `i` against slot `11 - i`; every school plays once a round and each pair meets once in eleven rounds. A fixture of a school the player runs is on its own ground (home) when the other is not theirs.
- **A school's sport** (`SportFile`): funding level 0 to 4 (a pupil's day of money a level at the start's prices, only for a school that charges fees; start 1), sports scholarships 0, 5 or 10 per cent of places (no fee from those pupils, and the intake loses half a point per cent: they are picked for talent), a sport name 0 to 100 (start 50), points and games in each sport this season, titles, and the last match. **Strength** in a sport is 0 to 100: `(35 x teachers' skill + 25 x squad + 25 x funding score + 15 x name + 50) / 100`; at the start Birchwood stands at 47, Calder at 54, a council school at 47.
- **The match** (`SportRules.Play`, pure): each school has a style for each sport each season (attack, control or counter-attack, by hash) and a plan; counter beats attack, attack beats control, control beats counter, worth 8 either way; the home side has 4. The edge of a half is the strengths' difference plus those, plus the half-time talk in the second half (hold the lead, push on when behind, encourage when level, worth up to 5), plus 3 for the player at the touchline (see The touchline). Soccer goals in a half come from a Poisson table on the edge (mean 0.8 x 2^(edge/20), 0 to 6 goals); basketball scores 22 a half, three tenths of the edge over the match and up to eight points of luck, and a tie goes to the side with the higher edge. All by FNV-1a hashes of the day and the two schools. Measured by the checks: equal sides at home win 49 per cent, draw 24 and lose 27 in soccer; the right plan against the style wins about 67 per cent against 31 for the wrong one; a basketball side ten points stronger at home wins about 80 per cent.
- **Nobody at the touchline:** a school without a coach at the touchline plays by `SportRules.AutoPlan`: with the chance of its teachers' skill in a hundred the plan that beats the other's style, else control, and the talk by the rule above. Every match nobody goes to is played this way, at 17:00 on its day (`SportRules.FullTime`), by the same function as everyone's: all of the other schools' matches, and the player's when they do not come.
- **A result** gives three points for a win, one for a draw; the sport name moves +4, +1 or -3 (kept 0 to 100) and drifts a point a week toward 50 for a school that has not played for a week. The player hears of each match of their schools in a notice (four wordings each for a win, a draw and a defeat, with the figure that moved), one notice for all when they run more than two, and the City Ledger prints a match of theirs and every champion.
- **What the sport does to the market** (only with the option on): the pull of a school on the families is multiplied by `1 + (sport name - 50) / 500` (a tenth either way) and by `1 + scholarships / 100 x sport name / 50`; the funding is a cost, the sports scholars pay no fee, and they take half a point per cent off the intake's marks.
- **The levers, one set for all** (`SportRules.StepFund`, `StepScholar`; `SportRules.Policy`): the player's buttons (More and Less sports funding, More and Fewer sports scholarships, on both interfaces) call the same steps the trusts' weeks use. A trust raises its funding when its account holds more than eight weeks of the sport's cost and its sport name is under 55, lowers it when the account is in the red; it gives sports scholarships when places stand empty and its sport name is 50 or more, and takes them back with a waiting list of 15 per cent. The council's schools keep their funding and give none.
- **The pages:** the Schools tab's overview (old interface) has the two league tables, and a school's page the sport's rows (name, the two strengths, funding and its cost, sports scholarships, the place in each league, titles, the last match, the favoured plans); the kit's school detail has the same as pairs, bars and two table sections, with the funding and the sports scholarships among its levers.
- **Going Public:** the same line gives the same year on any machine (hashes of the day, the year and the ids, no clock, no `System.Random`); a lever is local, nothing is sent.

## The touchline

A match of a school the player runs is theirs to go to (`SchoolsDirector.Fixture.cs`, `SchoolsGame.Fixture.cs`); it is optional, and a match they do not go to is played by the rules at 17:00 as above.

- **Which matches wait:** a match of one of the player's schools against a school that is not theirs, not yet played (`SportRules.Waiting`), the two of their schools of the lowest ids at most a day; a third, and two of their own schools meeting, are played by the rules. Their school is the home side. Nothing waits with the option off, in a Going Public session (every match is played by the rules, no panel, no marker) or before the sport's pass has reached the day.
- **Where:** soccer at the touchline, the middle of the pitch's south line and 1 m outside it, on the path from the plaza to the field (`SchoolGrounds.Touchline`); basketball at the court's side, 0.9 m north of the court's north baseline, before the opening in its fence (`SchoolGrounds.CourtSide`). Fixed figures from the block's edges. At 14:30 a notice (four wordings) names the match and the place and the game's destination marker goes up on the spot; at 15:00 the match's people gather, the game's own pedestrians in two more squares, "the touchline" and "the court side", on top of the afternoon's.
- **The panel:** while the player stands within 3.5 m of the spot on foot with nothing else open, the game's own panel (`DoorPanel`, the neighbours' guards) shows "Birchwood v Calder", the sport and its kick-off, the other school's style and the player's plan. Its buttons are Change plan (attack, control, counter-attack in turn, kept for the next kick-off of that sport and saved), Kick off (open from 15:30 to 17:00) and, with two matches that day, Next fixture.
- **The halves:** Kick off offers the first half on the game's activity panel (`ShiftSkip.Offer`: 30 minutes of game time for soccer, 20 for basketball, with its skip and fast forward). Whole, it leaves half time: the panel shows the score and three buttons, Hold the shape, Push on and Encourage them (`SportRules.TalkEdge`). The talk starts the second half the same way, and at its end the match is entered by the rules' own function (`SportRules.Attended` with the player's plan and talk and the touchline's 3, then `SportRules.Enter`): points, the sport name, the last match, the City Ledger and a notice as for any match of theirs, and the panel shows the final score with a line of four wordings by the outcome for a minute. The first half does not depend on the talk, so the half-time score is the one the second half then builds on.
- **What the player's choices are worth:** the plan up to 8 points of edge, the talk up to 5, the touchline 3, the home side 4, against strengths of 45 to 55. Measured by the checks: the right plan wins about 67 per cent against about 31 for the wrong one.
- **Stopping and leaving:** a half stopped early records nothing and the match waits for another go; a second half stopped goes back to half time. A match left at half time is given up at 19:00 and played by the rules. While the player is at a match the day's pass leaves it alone (`SportRules.Pass`, the held bit); at 17:00 every other match is played. Everything is put away on every path: the player leaving, the option going off, a session starting, the campus standing down, the schools being put back by the test.
- **The court's question:** `SchoolsDirector.FixtureAtCourt(x, z)` is true while a basketball match of the player's schools is being played at Birchwood's court (15:30 to 17:00 on its day, longer while the player is at it) and the point is on the court's ground. Another feature (the city's courts) asks it to know that the court is busy.
- **The NPC side:** every other school's match is played by the same model with the same plan rule, one a week for each school; the trusts and the council never go to a touchline, and the player's choices change only their own school's result.
- **Cost:** nothing per frame. Once a second, with school sport on and the campus standing, the day's fixtures are looked at (a handful of comparisons and six pairings) and a distance test is made; the panel's words are made only while the player is within 40 m of the spot.

## Names

- **Rename the school** and **Name your network** use the game's own text box (`GameUi.TextBox.Ask`). A name is cleaned (no `; | ^ { } < >`, no control characters, one space between words, 28 characters at most), needs 3 characters and may not be another school's (any case). One function, `SchoolsGame.Name`, reads it: the pages, the notices, the City Ledger, the game's building card and BizMan page, the map's marker and the floors' place of Birchwood. The network's name shows as the one who runs the schools (the card's Run by line and the table's owner column).
- **A name is the player's own label:** it is saved in the schools' line, goes with the school when they sell it, is never sent, and the trusts' names are the catalogue's.

## The owner's rule: what the NPCs do

| The player | The trusts and the council |
| --- | --- |
| Buys a school that is for sale at its owner's asking price | the trusts buy at the same price: Birchwood from the council after 14 days, any school a trust keeps losing, now and then a council school |
| Runs several schools: the back office saves, the best lends its practice, staff move between them | a trust with two schools or more gets the same saving, lending and sharing from the same function |
| Sells it to the trusts, or takes their offer | the trusts offer for the player's school; it is never taken without the player |
| Sets the fee, opens and closes classes, sets pay and scholarships, hires a head | the trusts' week pulls the same levers by the same steps (`SchoolRules.Policy`), the council keeps its staff to the ratio |
| Pays more to take teachers | the pay war is one rule for all: a trust takes the player's teachers the same way |
| Enrols their children | the city's families fill every school's places |

## With the rest of the mod

- **Family:** a child of school age is enrolled from the Schools tab (`FamilyApi.SetSchool`: a private school to family life). The family's weekly charge takes the campus's fee instead of a private school's (none at the player's own), the reports and parents' evenings follow its results (`ISchoolBridge.StandingOf`), the school run and parents' evenings go to its main gate.
- **The Campus app:** a sixth tab, Schools: the league table with a For sale and Yours filter, a school's page (buying, running, naming and selling any school), the network overview and Birchwood's children, on both interfaces (`SchoolsPage`, `Ui/Work/CampusLive.Schools.cs`).
- **The City Ledger:** the opening, a sale, results day, an inspection of the campus or of a school rated outstanding or inadequate, the pay war when it touches the campus, an open day; a lead goes to the front page and the Ledger's Flare account.
- **Uptown's lots:** the campus's name lifts the traffic of the lots within 160 m (2, 4 or 6 points with a name of 600, 700 or 800), chained after the landmarks' (`DistrictBuildings.TrafficLift`): more customers and the game's price per square metre with them. None in a Going Public session.

## Saves

- One line, `reallife:schools` ("v=2^a:...^s:schools^g:network^p:sport^e:network name|season|fixture day|fixture mask|plan soccer|plan basketball^c:children^n:news"; version 2 added `g`, one record a school with its independence, the player's name for it, its group and the practice lent it, `p`, one record a school with its sport (funding, sports scholarships, the sport's name, points and games in each sport, titles, the last match packed), and `e`, the player's name for their schools together followed by the sport's season, which of the last fixture day's matches are played and the plan the player last chose at the touchline for each sport (-1 for none); a line of version 1 loads with no names, no independent school, every group one and the sport at its start, the first season beginning at the next fixture day; whether the sport option is on is never saved), and `reallife:schools_before_tests` while a test has changed something. Fields are appended at the end of a record; a newer line is read as far as this version knows it; a line this version cannot read is kept as it was read and nothing moves. An older save has no line: the campus opens on its next day's pass.
- The main school's door is named to the district save by the made buildings, the campus's street by this feature; its ground is Uptown's. The plain game never sees the street, and a save loads without the mod.

## Universities

The schools stop at 17. A university of the player's own (an academy chartered at its owner's desk) shares the schools' calendar (terms, results day, the hash for chance) and the same teaching weights; it is a separate feature with its own market, save line and option: [Private universities](universities.md).

## Going Public

- **Deterministic:** the market runs from the line and the day alone; chance is FNV-1a over the year and the school.
- **Nothing sent, nothing of another's changed:** in a session nothing is bought or sold, the player's children never change the market's figures, and the district's lift is off. A save that owns Birchwood alone keeps it on that machine.

## Options

- **School sport: soccer and basketball** (on, `schools_sport`), the second row of the same section: off, no match is played, the pages show no sport, and funding, sports scholarships and the sport's name count for nothing in the families' pull, the takings, the costs and the intake; the saved figures are kept.
- **Birchwood School in Uptown** (on, `uptown_campus`), in its own section after the landmarks' under the city's options: off, its pieces, the hall and the junior block go at once and the main school from the next load, the market rests and nothing of the campus is charged (a child there stays at a private school as family life has it).

## Tests (Options > Tests)

| Button | Line |
| --- | --- |
| What is this ground? (Uptown's entry, in the city expansion's run) | `Ground check (what is this ground)` |
| Birchwood School: census | `Schools check (census)` |
| Birchwood School: stand its own look again | `Schools check (look)` |
| Birchwood School: compare its look with the city's designs | `Schools check (compare)` |
| Birchwood School: take me to its gate | `Schools check (take me)` |
| (the load) the game's card, the routes walked | `Schools check (card)`, `Schools check (campus reach)` |
| Birchwood School: the school run now | `Schools check (school run)` |
| Birchwood School: results day now | `Schools check (results day)` |
| Birchwood School: an inspection now | `Schools check (inspection)` |
| Birchwood School: a term starts now | `Schools check (term)` |
| Birchwood School: make it mine | `Schools check (make it mine)` |
| Birchwood School: enrol my child | `Schools check (enrol)` |
| Schools: buy the three lowest schools for sale | `Schools check (network)` |
| Schools: name a school | `Schools check (name)` |
| Schools: play every fixture now | `Schools check (fixtures)` |
| Schools: end the season now | `Schools check (season)` |
| Schools: a match at the field now | `Schools check (match)` (also written at each kick-off, half time and full time of a match the player plays) |
| (the load) the touchline's and the court's spots on the walking meshes | `Schools check (touchline)`, `Schools check (touchline panel)` |
| Birchwood School: put everything back | `Schools check (back)` |

## Offline checks

EconomyCheck `SchoolChecks.cs`, `SchoolNetworkChecks.cs` (which schools are for sale, a council school made independent, the group's saving, lending and staff, the trusts' buying, names, the line with its new parts and without them, the sources), `SchoolSportChecks.cs` (the pairings and fixture days in years of 30, 60 and 120 days, style, strength, the plan triangle, the talk, the match's bounds and how often the stronger side and the right plan win, a result's points and names, the season's close once, a day's pass played once and not at all with the option off, the sport's terms in the pull, takings, costs and intake, the owners' steps, the line with its new parts and without them, the sources) `SchoolFixtureChecks.cs` (the two spots on the ground, the paths and clear of every piece, the people's squares, the fixtures that wait, the held match, the player's plan and talk and the touchline against the rules' own match, the people and the court's question by the clock, the plan in the save, the sources) and `CampusDressingChecks.cs` (`--schools` alone: the card's rule by the hours, the court, the layout, the people, the sources and texts) and NavCheck `GroundSurveyCheck.cs`.

## Not verified without the game

How the models look in the game (the game's brick, roof, glass and chain-link at the model's UV scale, the lamps, the limestone's grime), whether the game has the four materials by those names in memory at a load, where the main school's door puts its body against the copy engine's footprint, the models' lighting and fade next to the city's own copies, the junior block's fence (single sided?) and the copy engine's designs as the fallback (the hall's and the junior block's, side by side); the pieces' heights on the block's ground (the court plane, the hoops, the benches) and the court's markings when stretched; the fence's look and its carving; the floors core's panel at the main school's door; the families at the gates; the Schools tab's look in the Campus app; the card's lines on the game's own card (the colour, the state line and the owner line beside its other lines, a second's delay after a change of hour), the court's plane at 0.09 m (its markings stretched 1.55 times), the nets on the hoops (their size on the rim), the paving over the main school's forecourt slab (its height), the table groups' and climbing frames' turn and room, whether people walk the campus (the load's reach line), M_Glass on the windows. The network's buying and selling go through the game's question box, its names through the game's text box, its figures on both interfaces' Schools tab, and the effect of a group (the back office, the lent practice) over a year of days; none of it has been run in the game yet. Nor has the touchline: whether the spots are on the walking mesh and the game's panel opens over open ground at the player's height (the touchline and court's side lines in Player.log say), whether the game's activity panel takes a half with no workstation as the estate's repair does, the destination marker on the spot, the people's squares as spectators (the game's pedestrians cannot be told to watch), and a save and load mid-match (the match is played again from nothing or by the rules).

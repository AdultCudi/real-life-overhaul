# Street scenes: accidents, the emergency services and the street's people

## In a sentence

Staged traffic accidents with an ambulance and police response, the tow truck, hit-and-run chases, the player's crash consequences, people knocked down by cars, the pedestrian signals on the city's traffic light poles, and the pool of characters every street scene shares.

## Where the code is

- [`Scripts/Traffic`](../../Assets/Mods/RealLifeOverhaul/Scripts/Traffic/): staged traffic accidents with ambulance and police response, hit-and-run chases, player crash consequences. Read `TrafficAccidents.cs` first.
- [`Scripts/People`](../../Assets/Mods/RealLifeOverhaul/Scripts/People/): the mod's street characters and the scenes they play. Read `ActorPool.cs` and `ActorRole.cs` first.
- [`Scripts/Ragdoll`](../../Assets/Mods/RealLifeOverhaul/Scripts/Ragdoll/): people hit by cars: ragdoll physics, pedestrian collisions, the player knocked down. Read `RagdollSystem.cs` first.

### `Scripts/Traffic`

| File | What it is |
| --- | --- |
| `TrafficAccidents` | the orchestrator: what happens and when; owns the scene and clears it on every exit |
| `ResponseUnit` | one ambulance or patrol car taken from traffic (always the real ambulance, always the police body); put on the road only at a start the camera cannot see |
| `ResponseRules` | how fast help answers, as plain arithmetic (game-free; EconomyCheck's `--rescue29`): the delay before a unit is sent, how far off it starts, its speed, how long the drive takes, the crew's pace, how long a scene lasts, the words that say when help comes and the self-check's verdict |
| `ResponseWords` | what the player is told when help is sent for: the line (one of four, by a seeded roll) and when it comes, from the rules |
| `EmergencyDriver` | drives a unit along the road points: closes up and stops short of vehicles and people, never leaves the road or forces through; says what holds it up |
| `RouteGates` | red lights and closed lane points for a vehicle the mod drives like anybody else (the bus's rules, for the called taxi) |
| `ParkingRows` | a free spot in the game's own parking rows for a car the mod leaves at a kerb (the parked patrol cars, the stations' too): a street has room at the kerb nowhere else as a rule. The row is told of the car by a switched-off mesh collider its size, so the game's parking help is laid round it, and lays its spots again as the car goes |
| `ParkedCarPools` | the one way a car of the mod's is put on the game's layer of parked vehicles. The game gives what stands in the way of a player's car on that layer back to the pool of its name (a car bought or fetched, and every one of them at midnight, `VehicleHelper.DestroyBlockingVehicles`), and a name without a pool is an error that ends that midnight half done: so the car has a pool of its name, which puts it away, and its owner takes back the rest at the next look |
| `SceneParking` | the free-space tests (what a pose touches; a unit's whole body against every solid layer; a strip of road), and where a unit pulls up when a scene has no lane for it to stand in |
| `SceneCordon` | closes the road round a scene (the traffic system's own switch) with an apron for the response vehicles, says where they stand; tape and barriers with a wall along each, an opening wherever the ambulance crew's way crosses it and nothing standing on that way (SetCorridor), the cone taper, the gate (its hold line 24 m before the scene; held shut for a leaving unit, and for the crew), debris and evidence markers at the point of impact |
| `TrafficWatch` | self-check: stops a vehicle that bounces on the spot, and reports and removes a response vehicle left standing with its crew aboard or after its scene |
| `SceneObstacles` | cuts the vehicles standing at a scene out of the navigation mesh, so people on foot go round them |
| `TrafficEffects` | lights, sirens, the police body, fire, smoke, debris |
| `PursuitSight` | whether a patrol car still has the player in sight: shared by both pursuits |
| `PursuitPace` | how fast a patrol car after the player may go (0.95 of their car's top speed, 130 to 200 km/h) and how long it keeps at it |
| `PursuitBackup` | the second patrol car that joins a pursuit of the player after 45 s, if traffic has a car to give |
| `TrafficTools` | what all of these need from the traffic system; a vehicle's real footprint from its colliders |
| `Tow/` | the tow truck that takes a cleared scene's wrecks away (TrafficAccidents hands them over in Clear) |
| `Tow/TowService` | one truck at a time: held out of sight, sent, the operator's work, the wreck winched up and carried, taken off the road unseen; the wreck goes as before wherever this cannot be done; the test button |
| `Tow/TowTruck` | the mod's own rollback (props tow_truck, tow_truck_tilt, tow_truck_bed, the bus's wheels): solid, driven by BusDriver, its bed posed, its light bar and lamps, the winch's cable |
| `Tow/TowRoads` | where it stands (ahead of the wreck in its lane, come by the lane beside) and where it starts (out of sight, 70 to 280 m back): once per truck sent |
| `Tow/TowRules` | game-free (NavCheck/TowCheck): the bed's motion, a car drawn along the road and up the bed, the stretch it takes, the time it is said to take, when it may come and go |
| `CrashConsequences` | crashing the player's car matters beyond bodywork: liability when hitting another car (settled on the spot if the player stops, otherwise a matter for `PolicePursuit`), injuries at speed, and an ambulance to hospital after a severe crash; a crash is the car hitting something, by the speed into it (`CarContacts`, `CarContactRules`: never the road, a kerb or its load). With `crash_two_wheelers` on the same code hooks a bicycle, the game's scooter or a motorbike (the `ScooterController`'s own NWH component, once per vehicle): damages at a rate of 0.6 against a car's 2.5 (330 kg of machine and rider against 1400), a rider hurt from 7 m/s (25 km/h) where a driver is from 10, the serious and hospital speeds the same (`TwoWheelerRules`). `CrashConsequences.Apply` is the one place all of it is decided, and the test button "A crash at 45 km/h on this two-wheeler" plays it. The bike is left where it stopped (`VehicleTow.LeftBehind` gives a scooter back as nothing while a rider option is on); "My vehicles, Bring it here" gets one of the player's own bikes back A vehicle with no NWH component to listen to is taken as hooked all the same (a warning in the log, nothing looked for again each frame). A rider's crash is never put on a car's insurance record and asks no policy (`CrashConsequences.LastCrash`). |
| `PolicePursuit` | what happens after the player's car hits a traffic car: a few seconds to stop and settle it, or a hit-and-run with a patrol car on the trail |
| `RoadChase` | one car running from one patrol car, from the moment it bolts until it is stopped or lost: the hit-and-run's and the reckless driver's chase |
| `CordonRules` | who is inside a cordon, and where they are put outside it, as plain geometry (game-free: NavCheck's `CordonCheck.cs`) |
| `Crossings` | the city's marked pedestrian crossings, and whose turn it is there, for a few subtractions and no physics query |
| `Signals/` | the red hand and the green man on the city's signal poles (`PedSignals`, `PedSignalGame`, `PedSignalRules`, its tests): see [Pedestrian signals](#pedestrian-signals) |
| `Reckless/` | accidents that happen for a reason, where the player can see them: a reckless driver (`RecklessDrivers`, `RecklessCar`), a jaywalker (`Jaywalker`), and the rules of the live street (`StreetRules`: the horn, the officer) |
| `Solid/` | traffic sees people in the road: somebody in the road is a real obstacle to every traffic car near the player (`SolidStreets`, `SolidBrakes`, `SolidRules`, its tests) |
| `Drivers/` | the city's drivers: each traffic car near the player reads its lane ahead and is slowed in good time, to reach the game's own sensor or stop line at walking pace; a gap kept behind the player's car and room to park; hold lines that let the player out of a space or reverse into one (`CityDrivers` and its parts, `DriverBrakes`, `DriverGame`; `DriverRules` is game-free: NavCheck's `DriverCheck.cs`) |

### `Scripts/People`

| File | What it is |
| --- | --- |
| `ActorPool` | the twelve characters every scene shares: created once, reused in the same outfit, hidden when out of view; four may be out only to be seen and give way to any scene |
| `Uniforms` | the one outfit every officer wears and the one every paramedic wears: named garments, fixed colours; the hi-vis shirt |
| `ServiceKit` | what is worn with a uniform, on the bones: badge, belt, radio, cap, POLICE / PARAMEDIC panels, the medic bag; fitted to the measured body, the cap to the measured head (band above the brow, peak above the eyes); the cap only where it is asked for (`CapFitted` says it is on) |
| `OfficerCapRules` | what an officer wears on the head by the "Police officers wear caps" option (`police_caps`): nothing with it off, else the modelled cap, else the game's hat (the hat again where the kit refused the cap); when a dressed officer is to be dressed again; the verdict of the self-check line (game-free: EconomyCheck's `CopCapChecks.cs`) |
| `Stature` | how tall a character stands, from its joints and measured crown; the scale that makes officers 1.86 m (women 1.76 m) and no paramedic short |
| `BonePose` | aim a bone, reach a hand to a place: shared by KneelPose, SupinePose and Crime/CuffPose |
| `StreetActor` | one character: walk, stand, pose, kneel, gesture |
| `KneelPose` | down on one knee, set on the bones by hand (the game has no such animation); costs nothing to hold |
| `SupinePose` | flat on the back along a bed, for an animated character or a ragdoll at rest: what the stretcher lays its passenger in |
| `ActorRole` | one person's part in a scene; safe to use when nobody could be had |
| `StreetSpots` | where people can stand: beside car doors, on stretches of pavement |
| `StreetReach` (`CityLife`) | the one test of every spot picked by a ring of pavement or a choice of a traffic car (crimes, accidents, fires, street events, errands): on the walking mesh with a whole route from the pick's centre, not longer than three times the straight line or 80 m more (`StreetReachRules`), so nothing is put beyond a closed road, a fence or the city's edge. The mesh is the pedestrians' and runs through the game's invisible walls (`City Bounds Colliders`, StreetProps layer), so a place the player must reach (`ForPlayer`: crimes, accidents, car scenes, fires, events, a lead job, community service, rallies) is also cast along the route against the layers the player collides with, ignoring people, vehicles and moving bodies, and refused if the obstacle cannot be walked round within 4 m; one line in the log says so. Ambient people use the plain test |
| `StreetPeople` | who counts as a person on the street besides the walking pedestrians: the game's standing and sitting people, from its pools' parents (once a second, only while asked) |
| `AccidentCast` | drivers, paramedics and officers at a traffic accident (run by Traffic/TrafficAccidents) |
| `CrewWay` | the ambulance crew's one way from the rear doors to the casualty and back, planned and tested pose by pose before anyone sets off, and the fixed layout beside the casualty (stretcher, who kneels where) |
| `CrewPath` | that way as plain geometry (no engine types; checked outside the game): a line with rounded corners laid out by distance, the crew's pose at any distance along it, what it sweeps over, how near that comes to a point, a box or a length of tape |
| `SceneWitness` | an unhurt driver or bystander at a scene: checks the casualty, phones, looks for help; out to the kerb the moment the tape is up or the paramedics are out, and gives their account there |
| `SceneOfficer` | one officer's jobs at a scene: one on traffic at the barrier (stepping out of the open lane to wave a unit through: the scene's own ambulance leaving that way, or an ambulance, fire engine or patrol car with its lights on coming up it: `TrafficAccidents.Wave`, `CordonRules.Pass`); the other at the casualty, setting out evidence markers, taking the witness's account, at the cordon's opening |
| `Stretcher` | the ambulance crew's wheeled stretcher: one, built once; wheeled along a CrewPath, moving its crew with it frame by frame (no navigation agent finds a way), swung where a corner will not do; its passenger laid straight (SupinePose) under a blanket, or a covered form |
| `PeopleAhead` | the people a mod-driven vehicle must brake for whom physics cannot see |
| `RoadsideStop` | the crew of a patrol car at a stopped car: a ticket at the window, or an arrest (Crime/ArrestSequence) |
| `StreetCrime` | the old name for street incidents; forwards to Crime/CrimeDirector |
| `BeatPatrol` | a pair of officers walking a beat near the player, most of the time |
| `PolicePresence` | a patrol car parked at the kerb with its officers by it, in a free spot of the game's parking rows (`ParkingRows`) or else beside a lane, and an officer at a junction |
| `ICasualty` | someone lying at a scene who is not one of its cast (a person hit by a car) |

### `Scripts/Ragdoll`

| File | What it is |
| --- | --- |
| `RagdollRig` | builds a ragdoll on a character's bones (bodies, colliders, joints) and strips it again |
| `Ragdoll` | one character as a ragdoll: animated to physical, frozen at rest, restored completely |
| `RagdollSystem` | the six ragdolls there are, for full characters and the game's plain standing figures alike, and up to eight bodies that lie on without physics when a seventh person goes down (removed out of view); the only per-frame work, and only while someone is down |
| `PedestrianTakeover` | borrows one of the game's pooled pedestrians and gives it back (walking, or through the pool) |
| `Casualty` | one person who was hit: lies, gets up angry and walks off, or stays until taken away |
| `PedestrianIncidents` | rolls what a hit does by speed, looks after the casualties, stages traffic hitting someone |
| `CarStrikes` | notices the player's car running into people (positions, not collisions): walkers, standing figures (StreetPeople) and the mod's own, everyone in the sweep, one log line per batch. A rider is a person's strike target as ever (you only knock people over); with `crash_two_wheelers` on a reckless car meets the rider's box (`PlayerCar`), and the notice says "run into you" (`reallife_streets_crash_player_bike`) |
| `PlayerKnockdown` | the player on foot hit by traffic: brief ragdoll, then shaken, injured or hospital |

## How it talks to other features

- One large street scene at a time: `TrafficAccidents.IsActive` is one of the flags [`Wiring.Scenes`](../reference/wiring.md#one-street-scene-at-a-time-wiringscenes) puts side by side.
- Roads are closed only through `SceneCordon` (and Civic's roadworks by the same rule); the bus, the taxi and the tow truck share its driver, `EmergencyDriver`.
- Crime scenes cast their people through `People/ActorPool` and `ActorRole`, as every scene does.
- `PolicePursuit` arrests and summons through Justice; see [Who does what at an arrest](../reference/wiring.md#who-does-what-at-an-arrest).

## Pedestrian signals

Each of the game's signal poles has two square faces for people on foot. The game never lights them and has no picture for them, so a player asked how anybody could know there was a red signal (December 2026).
With **Pedestrian signals show the light** on (`crossing_signals`, the default), a face that people cross in front of shows a red hand or a green man.
It goes by the very lamp those people wait for, the cars' red: lit, they may walk. The game's walkers and `offence_cross_red` read the same one ([Crime](crime.md)), so the signal, the walkers and the officer agree.

### Whose light a face shows

`PedSignalRules` (game-free: EconomyCheck's `SignalChecks.cs`), in this order:

1. **The game's own crossing** in front of the face (`Crossings`): its people walk the way the face looks, to within 26 degrees, it begins between 2 m behind the face and 9 m ahead, and its middle line is within 4.5 m to the side. The nearest wins.
2. **A walkway over a lane at lights**, where the game has linked no crossing (most of Industry City, a few corners of Manhattan): the nearest lane that runs across the way the face looks, up to 20 m ahead and 8 m to the side, with walking ground over it within 12 m of its stop line or of where it leaves the junction. The face shows the light of that lane's road. Wherever both rules can be asked the second names the first one's road (336 faces, never another road, nothing for 8).

A face stays dark, as the game made it, where nobody crosses in front of it, where the crossing's lamp is one that no junction ever switches (its people never get a light either), and where another face in the same place is lit already (two poles of the city's stand in one spot).
Measured in the game's own scene file (Build 3682): 438 of the 628 faces of 314 standing poles light, 338 by a crossing and 100 by a walkway, at 83 of the 92 junctions with lights; 60 are dark for a lamp never switched, 124 for nobody crossing, 6 for a twin.
`EconomyCheck/SignalCity.txt` holds those poles, junctions, crossings and lane ends, and the checks run the rules over the whole of it (`EconomyCheck --signals` runs them alone). Uptown's copied crossings add up to 458 more.

### How a figure is told

The traffic system calls a function for each road of a junction whose lights change, the game's own one switching that road's lamps (`Manager.SetTrafficLightsBehaviour`). `PedSignalGame.OnLights` takes its place: it calls the game's first, outside the mod's guard, so that the lamps change whatever becomes of the figures, then turns that road's figures (`PedSignals.Changed`).
There is no Harmony patch and no look at a lamp in between. The first state is read from the lamps as the figures are lit, and nothing is saved.
In a Going Public session a guest's junctions are switched by the host's word through the same function, so the guest's figures follow the guest's lamps; the mod sends nothing.
The game cannot say who else has asked to be told: should another mod ask after this one, its function is the one called and the figures stop turning. No mod known to this one does.

### The figures

A figure is one small object under its pole, 0.30 m across on a face of 0.334 m, 1.2 cm off it and inside the visor: 12 flat quads for the hand, 13 for the man (`PedSignalRules.Hand`, `Man`: tables, so a retouch is a table edit).
All share two meshes and two materials, which are copies of the car lamps' own with the glow taken down to 2,458 nits for the red and 1,475 for the green. The lamps' 230,000 comes out of the game's picture as white with a coloured halo, right for a lens, but a hand and a man would look the same.

### What it costs

- **Per frame, nothing.** No component, no `Update`, no coroutine and no place in another class's frame: the checks read the sources for it.
- **A light that changes:** one look in a table and a count a road, and two references written for each of its figures, four at the most. It happens at the junctions near the player alone, every few seconds each.
- **Drawn:** a figure is in the first two of its pole's own levels of detail, so the engine does not draw it beyond 70 m or so. From the end of every lane at lights, sixteen ways round, there is 1 in view on average, 4 or fewer in 95 views of 100, and 13 at the most. Each is two small draws of 24 or 26 triangles, with no shadow.
- **Nearer with fewer details:** **Detailed models distance** (`render_lod_reach`, 25% to 100% of the game's) shortens the poles' levels of detail, and the figures' reach with them: 17 to 19 m at 25%, less than the width of the widest crossings (some 21 m). The Guide page says so and gives the distance at the player's own setting (`PedSignalRules.SeenAt`). The Visuals section's `visuals_detail` changes nothing here: the render pipeline [does not go by it](../reference/performance.md).
- **Put up:** once a city, behind the loading screen. Where that could not be, or the option is switched on in play, at most a millisecond a frame (`DaySpread`).

### When it stands down

- The pole's second level of detail is a mesh that can be read, and the eight corners of its two faces must be where they were measured, to a centimetre (`PedSignalRules.FaceCorners`). In a game update that moved them no figure is put up, and the log says so once.
- The contract's part `crossing_signals` holds the three things of the game's it stands on.
- With the option off the figures are hidden and the junctions have the game's own function back, exactly as without the mod.
- "Reset the mod's data in this save" runs every feature's clean-up, which does the same, and then goes on with the mod: the figures light again at the end of it (`ResetData` in `FeatureList`), if the option is on.

### In the log, and the tests

One line a city says how many signals show their light, on how many poles, and what putting them up took (`Signals: ...`).
With Developer diagnostics on there are two `Signals check (...)` lines: as they are put up, every face accounted for, and at the first light that changes, the figures against their lamp.
**Change the nearest junction's lights** gives the green to the road whose turn is next at the junction of the nearest figure (refused in a Going Public session, whose lights are the other players' too). The game goes on from the road it had itself reached, so a junction of three roads or more must change twice by itself before the test moves it again; a second press before that would leave two roads green, and is refused with that reason. **Pedestrian signals near me** compares every figure within 60 m with its lamp, and its log line says how many of the city's are being drawn.

## Rules the street scenes keep

- Help answers like an emergency, on every road path alike: a staged accident, a person knocked down by traffic or by the player, a 911 report, the fire engine and its patrol car, and an officer sent to an arrest (`Traffic/ResponseRules`; 27 Nov 2026, after a player wrote that the services got there at a saunter).
  Until then a unit was sent 5 to 13 s after the accident (the patrol car 3 to 22), started up to 170 m of road away and drove at 14 m/s (50 km/h, the traffic's own pace, so no quicker than the cars it came up behind), and its crew carried the bag and wheeled the stretcher at the 1.2 m/s of a walking clip.
  Now the ambulance is sent 3 to 6 s after the call and the patrol car 3 to 9 s (3 s behind the ambulance on a single lane); a 911 report sends whoever is waiting within a second.
  A unit starts 100 to 130 m of road from its place (the patrol car 100 to 140), at a start the camera cannot see (`ResponseUnit.Spawn(..., unseen: true)`: a start that shows is walked again, and the unit is tried again 2 s later, twice, before it takes any start), and drives at 22 m/s (79 km/h; the fire engine 18) with the planning of a fast drive (`EmergencyDriver.Urgent`: bends slowed for before them, a car ahead stopped behind in room).
  It does not stop at red lights (the mod's driver never asks `RouteGates`), passes in the lane beside when held up and has standing traffic moved on (`MakeWayRules`), as before.
  A patrol car that will chase keeps the chase's own pace.
  It takes about 16 s from the accident to the ambulance at the scene (about 26 s before), and the notice that says help is coming says so in words (`within half a minute`) that are kept even for the farthest start the road can give.
  The crew carries the bag and pushes the stretcher at 1.8 m/s, the same clips played 1.5 times their own speed (an `ActivityAnimator.MatchSpeed` matches a clip to the ground up to 1.6 times); paramedics and officers with free hands run (the game's run) to a place more than 6 m off, and jog back to the ambulance without the stretcher; treatment takes 6 to 11 s over somebody hurt, a parked unit stays 14 to 50 s, and the scene clears sooner.
  The game has no light bar, siren or priority of its own on its ambulance or police car (its decompiled code names none): the mod's lights and siren, fitted when the unit is put on the road, are what shows, and **Sirens on emergency vehicles** (on) is their one switch.
  The player's own crash that ends in hospital is the black-screen ambulance, not a vehicle that is driven, and its text says it reaches them in moments.
  One `Traffic check (response)` line is written as each unit parks: the unit, its road to the place, how long after the call it was sent, how long it took to be there against what its drive needs, its top speed, its lights and its siren, and PASS or `FAIL, why`.
  In a Going Public session a guest's traffic is the host's: none of it runs there (`TrafficTools.Ready`), nothing is sent, and no other player's vehicle is touched.

- People come from `People/ActorPool` only, through an `ActorRole`, and never more than twelve at once, of whom at most four are only there to be seen (`ActorRole.EnterPresence`: officers on the beat, by a parked car, at a junction).
  Those are taken back without warning the moment a scene needs a character, so whoever owns one must cope with finding nobody behind the role.

  A scene must work when the pool gives it nobody, tick its people on a timer (not per frame), and release every one of them in every way it can end.

- The stretcher and its crew never go anywhere by a navigation agent.

  It is wheeled along a line worked out beforehand (`People/CrewPath`), and it is the stretcher that moves its crew (`Stretcher.Wheel`): every frame it puts whoever pushes on the line, itself an arm's length ahead pointing from them to its own place on the line, the second of a pair beside its leading end (the near hand on that rail), all on the ground height the line was given.

  Agents are only told the speed, for the walk to play to (`StreetActor.Convey`).
  So nothing on the navigation mesh (a wall's cut, a vehicle's, an edge) can turn the crew aside, hold it up or stop it short, and there is no "own route" to fall back on.
  The few steps between the places they work at beside it are walked the same way (`Stretcher.Walk`: round the bed's corner, round the casualty's head or feet).

  With `stretcher_push_bar` in the bundle the hands are on its grips (0.225 m either side, 0.95 m up, 1.11 m from the middle: where `push_cart` holds a rail for someone 1.55 m from the middle), and the crew kneel to lift 0.10 m further out than that, clear of the bar.

  Nobody at the stretcher has anything else in a hand: the medic bag rides on the bed (`ServiceKit.Stow`) and is in a hand only while its owner walks without the stretcher.

- The ambulance crew has one way out and back (`People/CrewWay`), planned once when the ambulance has stopped, and everything else agrees with it.
  Corners are rounded to 1.2 m and the last stretch is straight for the stretcher's own reach, so it ends exactly on its place pointing exactly along it.

  Every pose on the way (the bed, whoever pushes, whoever walks beside it) is tested before anyone sets off against vehicles and fixtures (0.3 m to spare), the tape (never run along, crossed in one opening), and the casualty's own body (0.2 m).

  It tries both sides of the ambulance and of the casualty, straight, square through an end of the tape, or by a place to one side; on the carriageway and out of any lane traffic is let past in first, and only then over a pavement or through that lane (held shut meanwhile: `SceneCordon.HoldForCrew`).

  Two last moves: a run-in round a corner onto the body's own line; or, where the casualty lies across a road too narrow for that, a swing-in (straight at their side to 2.1 m off their line, then a quarter turn into place with the crew at the bed's ends).

  Back by the same places, round behind the ambulance and up to the rear doors square, leading end 0.25 m from them (swung square on the spot where there is no room to turn).
  The layout at the casualty is fixed from the body's axis (`CrewWay.Lay`): the stretcher parallel, head to head, 0.55 m away; whoever treats at the chest on the other side; the second at the head or hips.

- The cordon stands clear of that way (`SceneCordon.SetCorridor`): no post, cone or barrier within 0.3 m of anything of the crew on it, no tape across it, an opening at least 2.6 m wide wherever it crosses a side, the near end's own opening where it crosses that end.
  Tape that already stands clear is not touched.

  When tape is run again, a place is never judged by a navigation mesh that the tape's own walls are still cut out of (that moved every post in off its line, onto the crew).
  Traffic let past a scene waits at a hold line 24 m before it, behind where the ambulance stands, never beside its rear doors.

- A crew's step ends when it has been done, never on a clock: the stretcher at the end of its line, both at their places, the lift played.
  The ambulance does not drive off from under its crew (only the scene's hard limit ends that).
  A step that is well overdue may be finished at once only when both of the crew are out of the player's sight.

  Each step writes one `People: crew check (...)` line with what was measured, what is allowed, and PASS or FAIL: set off, through the opening, parked beside, lifted, set off back, back through the opening, loaded; the cordon adds its own `Cordon: run round the ambulance crew's way ... PASS/FAIL`.

- Nobody but the crews and the casualty is inside the tape: a witness or passer-by goes out to the kerb the moment the tape is up or the paramedics are out (`SceneWitness`), and gives their account there; the place they wait is never on the crew's way.
- A fine for people struck is taken at the roadside only up to the share of the cash in hand a court's fines are bounded to (`PolicePursuit.Roadside`: 35 %, never bounded below 250, `JusticeLaw.Bound`); the rest is left to the court case, which credits what was paid, and the toast says so.
- Ragdolls come from `Ragdoll/RagdollSystem` only (six at once: 11 bodies each while falling, nothing simulated at rest; when all are in use the one who has lain longest gives up their place) and are ended through it on every path.
  A character must never be moved, shown, hidden or animated while it is one (`StreetActor.Limp`, `RagdollSystem.Holds`), and a pedestrian borrowed from the game goes back through `PedestrianTakeover` with nothing of ours left on it.

- The city's drivers (`Drivers/CityDrivers`) never set anything on a traffic car or a lane point: a car is slowed only by a change of velocity each physics step with the traffic system's own acceleration step taken back (`DriverBrakes`), and held for the player only by a trigger the traffic system itself stops for (a hold line, tagged as the game's own parking room is), reported gone to it when it comes down (`Manager.TriggerColliderRemovedEvent`).
  Everything is given back at once (`CityDrivers.ReleaseAll`) when the option is off, the street is paused, the player goes indoors, on a Going Public guest's machine (whose traffic is the host's), on a fault and when the mod closes; a car the mod drives itself, or one `Solid/` brakes for somebody, is left alone.
  One `Traffic check (...)` line per event with developer diagnostics on: a car that began to slow (one in ten seconds at most), the room left behind the player parking, a car that let the player out, a hold line up and down, and once a minute what the looks cost.

- A vehicle driven by the mod (`EmergencyDriver`) never touches anything: it brakes for vehicles and for people (`PeopleAhead` covers those without a collider), moves over only into another lane of the road graph, never steers off its road points and never forces through.

  The one exception is a car being stopped at the roadside, which pulls in to the kerb side of its own lane first (`EmergencyDriver.PullOver`), and only where `SceneParking.KerbRoom` found that strip to be carriageway, nobody's lane and free of everything.
  Held up near its goal it stops in lane and its crew walks.

  A response vehicle parks on its own route, where `SceneCordon.Stand` puts it: in a lane the wrecks block, on the scene's own carriageway, the ambulance nearest the casualty and outside the tape, nose to the scene.

  Never at a kerb, on a parking strip or across a crossing: the place is tested before it sets off with its whole body and 0.3 m all round against every solid layer (`SceneParking.Standing`: vehicles, sign posts, hydrants, poles, a sign overhanging the road), and one that fails is moved back along the unit's own lane only (`TrafficAccidents.SettleStand`).
  Distances to a place are measured along the route, never as the crow flies.

  Traffic standing in a unit's way is what gets moved (`TrafficAccidents.ClearTheWay`), not the place.

- A unit with its crew aboard leaves, forwards, within seconds.

  The loaded ambulance goes at once, siren on: the tape is taken in (`SceneCordon.Lower`), bystanders are sent to the kerb and the officers are called back.
  It drives on along its own lane: straight through where the scene is if that lane is clear, or round the wrecks by a lane beside them if that is (the gate held shut for it: `SceneCordon.HoldGateShut`, given back on every path).

  Otherwise the wrecks standing in its lane are taken off the road first (out of view at once, in view after five seconds).

  The patrol car is the last to go: when the ambulance is past the scene and the patrol car's own lane through it is clear, it drives off while the road is still closed, and the road is given back when both are away.
  With a wreck still in its lane it waits for the scene to clear and drives off through it.

  No unit is ever handed back to the traffic system standing: it is driven until it is clear of the scene and moving along a lane (which may be after the scene has ended: `TrafficAccidents.TickDepartures`), or taken off the road out of view.

- A departure is a plan, not a hope, and the two units never wait on each other.
  Where the patrol car stands is settled against the ambulance's way out when the units are scheduled (`TrafficAccidents.PlanDeparture`): at the far end only if it stands clear of that line by both half widths and 0.4 m, else behind the ambulance in its own lane.

  A unit leaving through the scene by a lane checked for it does not pull out to pass (`EmergencyDriver.MayPass`): the lane beside is the other unit's.
  A driver that is out of its lane and held up goes back to its own lane when that is clear.

- A lit unit held up (`EmergencyDriver.Lit`: the ambulance, the patrol car, the fire engine) is made way for in turn (`Traffic/MakeWayRules`, the rules; `EmergencyDriver.Way`, the driver's part): a lane left, a lane right, and held 2.5 s two lanes left and right with a lane point looked for twice as far off; a bus of the mod's own held up behind something that stands still goes round it after 2 s instead of 30 when a lit unit comes up behind it, and one standing at a stop with no bay pulls away (`TransitBus.StandsInTheWay`); standing traffic in its way is taken off the road as an accident scene's units do (`MakeWay.ClearStanding`); a fire engine held up near enough stands where it is and its crew walks the rest; the tow truck gives a wreck up after 40 s held up.
  A hold of 4 s is written once as an `Emergency way` line (what holds it, the ways past and why each failed), and its end once.

  A leaving ambulance held up by the patrol car has it moved at once (`GiveWay`): officers called aboard, driven off ahead of it, or backed along its own lane when the two are nose to nose (the one case in which a unit reverses).
  "Could not be moved" does not exist for the mod's own vehicles.

- No response vehicle is taken off the road where somebody may see it (in the camera's view, or within 45 m of it): one that cannot get away stays, says so once (`departure check (... held up): FAIL`), keeps trying to drive off, and is removed only out of sight.
  `TrafficWatch` (`Guard`) still reports any response vehicle that does not move for 25 s.

  An ordinary ambulance from the traffic pool that comes within 90 m of a scene is taken off the road out of view, so that only the scene's own stands there.
  Each step of a departure writes one `Accident: departure check (...)` line with what was measured and PASS or FAIL: planned, units parked, ambulance set off, ambulance past the scene, patrol car set off, patrol car past the scene, road reopened.

- The traffic system's springs have no damper: what steadies a car is the traffic system replacing its velocity every physics step, which stops the moment the car is ignored (`SetVehicleIgnored`).
  A vehicle the mod holds is therefore always either driven (`EmergencyDriver` bleeds off its vertical speed) or kinematic (`Pin`, `ResponseUnit.Park`), never left standing unparked; it goes back only through `TrafficTools.ReturnToTraffic` / `Remove`, which put its body right and log its state.

  Nothing solid and immovable is left where traffic can end up on top of it (a body at rest gives way to a vehicle over it: `Ragdoll.YieldToVehicles`).
  `TrafficWatch` reports and stops whatever bounces anyway.

- Tape, posts, barriers and cones stand on the carriageway only: never on a pavement or a kerb, never through anything solid (vehicles, street furniture, buildings, steps).
  Cones are a taper upstream of an end, beyond the response vehicles, laid when those are in and taken in when one leaves.
- A vehicle that shows its driver in the cab (the delivery truck) has that figure hidden while the driver is on the road as one of the scene's people, and shown again when the car is let go (`TrafficAccidents.EmptySeat` / `Unpin`).
  So has any further vehicle of a crash the road was closed for (the third car, whose driver nobody plays): nobody sits at the wheel of a wreck through the scene.

  Only cars and SUVs are rolled; a rolled car is frozen flat on its side, roof or wheels, never leaning.

- Nobody is laid down where the whole length of a body is not clear of every vehicle (`AccidentCast.BodyClear`); a casualty on the stretcher lies along it on their back (`SupinePose`).
- A scene says in the log, once per transition and never per frame, what each unit and crew is doing (dispatched, held up, parked at N m, crew out, stretcher up, loaded, left), so that a run can be diagnosed from `Player.log` alone.
  A scene is planned to clear inside two and a half minutes (a severe one 100 to 140 s, a person knocked down 90 to 130); only a casualty still being seen to can take it past that, and never past five.


- A scene leaves the road and the traffic as it found them on every way out, traffic shut down included: a car the mod holds is handed back or taken off the road (the game's own clearing skips cars with a scripted route), and `TrafficAccidents.Recheck` looks again on the next tick out of doors and says so if anything was left.
- Nobody gestures at nobody: conversational gestures play only while the person spoken to is standing with them.
  A scene is worded as what it is (one car is never "two drivers").
- Roads are closed only through `SceneCordon`, which remembers exactly which road points it switched off and opens those again on every exit path (`TrafficAccidents.Clear`).

  Nothing else may touch `temporaryDisabled`, with one exception: `Civic/RoadClosure` closes one lane beside roadworks by the same switch and the same discipline (only points that were open, never one somebody else has shut, only a stretch with no junction and with every way in shuttable where traffic has another way to go; exactly those points opened again on every path out).

- Officers and paramedics wear `People/Uniforms` and the equipment of `People/ServiceKit` (pieces on bones: no component, collider or shadow, hidden with the body, removed when the character is dressed as anyone else) and nothing else; civilians stay random.
  An ambulance is only ever a response vehicle (`TrafficTools.IsAmbulance`): never a wreck, a runner or a suspect, and no other vehicle stands in for one.

- A civilian who stands for somebody who works at a place is one person at every visit (`People/StaffLookRules`, 24 Nov 2026): a Car Showroom's salesperson (the employee on shift, by the game's id and sex for them), a data centre's technicians (its place and their number) and the people at a fitted floor's desks and meeting tables (the floor's seed and their number).
  They are asked for by a seed (`ActorRole.EnterAs`, `EnterPresenceAs`); `ActorPool.Dress` rolls their look with the game's own generator from that seed alone, on a body put back as the game makes one, with the game's random sequence put back after, and chooses nothing of it. The look is not worn out on the shelf: the pool hands that body out again as it is (`StaffLookRules.Rank`), and gives it to anybody only when nobody else is free. Before that each was whoever the pool had free, so they were somebody else at every visit. Visitors and customers stay anybody.
  `EconomyCheck --staff-looks` (`StaffLookChecks.cs`, also in the full run): the seed, the shelf's order, a shelf played through thirty visits, and the sources.

- Officers wear a cap unless **Police officers wear caps** (`police_caps`, in the Police section of the options page, on) is off. Then `ActorPool.Dress`, the one place that dresses an officer, leaves the game's hat slot empty and fits no modelled cap, whichever cap they would have worn (`OfficerCapRules.First`); every officer of every scene, patrol and station follows it.
  Only the cap is left off: the hair, the height (`Stature` takes the crown as measured before the modelled cap is hung on it) and the rest of the kit are as they were, and the cap's own fit (`ServiceKit.FitCap`) is not touched.
  It stands apart from the Police main switch: officers stand at stations and crime scenes without it. No preset touches it, as it is a look and not a difficulty.
  The pool remembers the value each person was dressed for (`StreetActor.CapsOn`). When the option moves, the page's switch tells the pool at once (`ActorPool.CapsChanged`), and a preset, an import or a reset does so through `Settings.Changed`: an idle officer dressed for the other value is dressed again on the shelf, one look at a time at `Looks`' pace and out of sight (`ActorPool.Tending`; a civilian's worn look, which is only for variety, waits instead for the black screen of the next door, `ActorPool.AtDoor`). An officer a scene is about to be handed is dressed again first if the shelf has not caught up (`ActorPool.Take`, which also prefers one that is up to date), so nobody goes out in the wrong cap. An officer already out keeps what they wear until their scene ends.
  With Developer diagnostics on, each officer dressed writes one `People check (an officer's head)` line: the option, the modelled cap on the kit and what the hat slot holds, PASS or FAIL.

- What the people option gates. **People at accidents and scenes** (`people`) is for the characters at scenes: the drivers, paramedics and officers at an accident (`AccidentCast`), the officer who steps out at a traffic stop (`RoadsideStop`), the fire and street scenes, custody, and the staff at the stations.
  The street police are not its business: the parked patrol car with its crew, the officer at a junction (`PolicePresence`) and the foot patrols (`BeatPatrol`) follow **Police**, **Police on the streets** (`police_presence`) and **How often officers patrol** (`patrol_frequency`) alone, through `PatrolOptionRules`.
  `patrol_frequency` runs from 0 to 10: 0 is no foot patrols near the player (a patrol under way is sent off when it, or `police_presence`, is set to 0), and the patrol still scales with `police_presence` (at presence 0 nothing walks or parks).
  The older `patrol_officers` switch is gone: `Settings.MovePatrol` reads it once when the options load, a player who had it off now has `patrol_frequency` saved at 0, and the key is deleted (an older version's settings file with a `patrol_officers=0` line does the same in `Presets.Import`).
  `ActorPool.Prewarm` makes the four officers behind the loading screen when only the street police want them; the civilians and paramedics are made ahead only with the people option on.
  The options page greys neither police row for People, so a player can keep the police and leave the people at accidents off.
  With Developer diagnostics on, the first look of the beat patrol writes one `Patrol option check (the older switch taken)` line, PASS or FAIL.
  Checked by `EconomyCheck --patrol-option` (`PatrolOptionChecks.cs`, also in the full run).

- People stand and walk at street level: positions come from `StreetSpots` (which refuses any walkable point that is not at the height of the ground beneath it) and they travel only by their navigation agent.
  Poses use animations the characters have (`StreetActor.Knows`) or `KneelPose`; a pose the animator lacks is skipped, never substituted blindly.

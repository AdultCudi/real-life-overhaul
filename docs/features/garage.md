# Garage

## In a sentence

A custom shop for cars in the game's repair bays (paint, finishes, fitted parts and performance parts) and bicycles and motorbikes made from the game's scooters, to hire, buy and ride.

## Where the code is

- Folder: [`Scripts/Garage`](../../Assets/Mods/RealLifeOverhaul/Scripts/Garage/).
- Read first: `GarageDirector.cs` (the one component that ticks), `GarageCatalogue.cs` (paint chart, parts and every price, game-free), `GarageCar.cs` (one car wearing its build) and `TwoWheelers.cs`.

| File | What it is |
| --- | --- |
| `GarageDirector` | the one component that ticks: builds onto spawned cars, underglow after dark, the timers of the lists and panels, the test buttons; GarageSummary ("My vehicles", in the game's list) |
| `GarageBay` | the game's own panel in a repair bay with one more line and a "Garage" button (RepairBayOverlay); the workshop's list; GarageList (the one list window the Garage's screens share) |
| `GarageWash`, `WashRules` | the game's car wash in a bay kept from holding a car for good: stand-ins for a car's missing spray and wash sound, and a watch that ends a wash that has stopped (WashRules, WashWatch game-free) |
| `GarageCatalogue` | paint chart, finishes, performance parts with effects and trade-offs, every price; GarageBuild (one car's build, one line of text) (game-free) |
| `GarageState` | the save's part: builds by vehicle id, which scooters are two-wheelers; GarageBridges (what other features may set or ask) |
| `GarageFit` | every car body as measured (roof, boot deck, nose) and which fitted part goes on which car |
| `GarageCar` | one car wearing its build: paint through the game's own property blocks, lamps, underglow, fitted parts, brakes, tyres, springs, weight; puts all of it back |
| `GarageTuning` | power, gearing and drag for a build through CarModel; the hook for Driving/CarTuning; the shop's before-and-after figures, the figures page's numbers |
| `TuningRules` | the gear change parts' sums, the figures page's units and how a figure stands, what a build fetches when its car is sold (game-free; NavCheck's TuningCheck) |
| `GarageSaleGame` | a car with work on it sold through the game's item panel: the work's worth paid on top of the game's price |
| `GarageShop` | the repair bays, the turntable camera, the shop's pages in the game's list (on the RLO interface the garage strip, `Ui/Garage`, draws that list: the same rows, prices, buttons and refusals, pressed through the list's own pick, as for the workshop, My vehicles and a stand's rack), the game's colour picker, the bill; GarageDragArea (the invisible drag surface of the turntable view) |
| `GarageText` | a locale key in, the line out |
| `Driving/Sound/*` | the recorded car sounds: engines by kind, the exhausts' and turbos' sounds, the turntable's revving (see "Recorded car sounds") |
| `TwoWheelers` | bicycles and motorbikes as re-bodied scooters: making, removing, hiring, buying, energy, helmet, falls; the game's panel at a dock, rack or stand, the stand's list, the game's marker on one |
| `BikeMount` | one scooter as a bicycle or motorbike: body, numbers, the rider's seat, hands and feet; LegIk |
| `BikeBody` | the four models (BikeCatalogue) and their stand-in bodies built from tubes and rings (MeshMaker) |
| `BikePlaces` | bike-share docks, bicycle racks, motorbike stands: where they go and what stands there |
| `ScooterHold`, `ScooterHoldRules`, `ScooterRentals` | a scooter rented from the game's stands kept while the player is indoors until midnight of its rental day, then taken back once out of sight: the game's own away-clock put back once a second, the rental day kept in modData (ScooterHoldRules and ScooterRentals game-free; EconomyCheck `--scooter-hold`) |
| `ModCars`, `ModCarCatalogue` | the cars made for the mod: their vehicle types, their prefabs made from a game car at each load, the sale at a dealer's stand, and the save written as that game car (see "The mod's own cars"; the catalogue and the save's line are game-free) |
| `OtherCars`, `OtherCarRules` | the cars other mods brought, as the Car Showroom's market may deal in them: each read once a load, its materials matched to the game's shaders in place, stocked only when it can be stood and painted as the game's own cars are (see "Other mods' cars"; the rules are game-free, EconomyCheck `--other-cars`) |
| `RoofCargoRules`, `RoofCargoGame` | roof boxes and the room of a car: the rules (the copy's type name and its way back to the model's, which cars take boxes, where a box stands on a roof, the room and the take-off rule) and the one place that meets the game: a copy of a vehicle type with room for four stacks more, found by the game under the model's name and `_roofbox`, given to each car by the walk and to every vehicle of the save, and given back (see "Roof boxes and the room of a car"; the rules are game-free, EconomyCheck `--roof-cargo`) |
| `DealWorkRules`, `DealWork`, `DealWorkGame` | work ordered with a car at the game's dealership, at the stands and in the Car Showroom: the rules (the bill, the verdict, the figures, the frame check, the new car, what the work is worth after; game-free), the owner of the order (made when the purchase panel opens or at Choose and Fit out, kept by the shop's first row, paid once the car exists) and the one file that touches the game's purchase panel, its showcase car, the phone's menu and the player's vehicle list (see "Work ordered with a car") |
| `DealerRules.Work`, `DealerGame` (Economy/Dealer) | the Car Showroom's side of the same order: what the showroom pays and what the market values it at (game-free), and the one file that reaches the shop (`FitOut`, `WorkKept`, `FitWork`) |
| `BikeClearRules` | where a bike may be left: what it may not be left in, the places tried round it, whose may be moved (game-free) |

## How it talks to other features

- `GarageBridges` is what other features may set or ask: wet roads (`Wiring/LifeLinks.cs`), wear and insurance read by `Transport/CarOwnership`, the motorcycle licence (`Wiring/LicenceLinks.cs`), and Driving told when the handling parts on a car change (`PartsLaid`, `Wiring/Wiring.DrivingLinks.cs`).
- Performance parts tune the car through `Driving/CarModel`; see [Driving](driving.md).

Car customisation and two-wheelers, in `Scripts/Garage`.
Everything is kept in the save's modData, keyed by the vehicle's own id; the vehicles in the save stay exactly what the base game made, so a save loaded without the mod shows stock cars and ordinary scooters.

## How the game paints a car (read from its files with `GarageAssets/scripts/extract_vehicles.py`)

- Every player vehicle is **one body mesh on one material** of the shader `Shader Graphs/SH_Vehicle` (18 materials, one per model; the scooter too).
  Paint, glass, lamps, trim, number plate and the wheels all share that material's one texture; a mask in the texture says where the paint is.
  The wheels are separate renderers on the same material.
- `CarFeatures.SetColor(VehicleColor)` writes three properties into a `MaterialPropertyBlock` on each of `CarFeatures.bodyMeshes`: **Tint** (`Color_3d0f0cdbe6b74be28a1a5be5bab71dea`), **FresnelColor** (`Color_f78fac473bac467092fb27521e9f71ea`, the colour the paint turns at a glancing angle) and **FresnelPower** (`Vector1_481fa2a8a5e94165a039319bfd512b76`).
  It is called once, from `VehicleController.SetVehicleInstance`, with the `VehicleColor` whose name is in `VehicleInstance.vehicleColorName` (chosen at the dealership).
  Dirt is a fourth property, `_Dirtiness`, written the same way (get block, set, set block), so ours survive it.
- The shader has **no metallic, clear-coat or per-part property**.
  What else it has: `SmoothnessBoost` (`Vector1_41991b689ccf4932ad504975ac34399a`, one gloss factor for the whole material), `_EmissionColor` (the colour of every lamp), and the lamp and indicator strengths the game drives itself.

So: **paint** is Tint in any colour, a **finish** is FresnelColor + FresnelPower + SmoothnessBoost, **lamp tint** is `_EmissionColor` and the colour of the car's own headlamp `Light`.
All through the same property blocks, once per change.

And these cannot be done on the game's cars, and are not offered: **window tint** (the glass has no material or property of its own), **wheel colour** (the rims are in the shared texture, outside the paint mask), **number plate text** (the plate is painted into the body texture), **two-tone roofs, stripes and liveries** (one material and one UV atlas per car; a flat stripe laid over a curved bonnet either floats or cuts into it, on every car differently).

A matte finish dulls the glass and trim too, because SmoothnessBoost is material-wide; the shop says so.

## The custom shop

At every repair bay the game has (the `GasStationTrigger`s its `GasStationController`s list as repair stations: auto repair shops and truck garages).
Drive a car of your own into a bay, stop, and use the "Garage" button of the game's panel there (see [Car ownership](transport.md#car-ownership)); "Custom shop" is the second entry of its list.

The car is held where it stands: its pedals taken off the keys, its body frozen the way the car wash freezes it.
The mod's own camera goes onto a turntable round it (drag on the free part of the screen to turn, wheel to move in and out).

The game's list window stands left of the middle, clear of the game's task panel, phone and item panel, with the car seen to its right (the camera stands a fifth of its distance to the left of its line to the car).

That window is `GarageList`: a copy of the window the game lists its subway stations in, 1,100 wide with entries of 150 so that an entry can say what a part does.

Its first page has the bill ("Pay"), one entry per page below, and "All stock"; a page has "Back" and one entry per choice, whose button reads "Chosen" and is off for the one in the cart.
Every choice is on the car at once; the lines under the headline show the money, the bill and the car's figures before and after.

A colour of one's own is mixed in the game's own colour picker (`UIs.customColorPicker`, the one its interior designer uses: the car is repainted as the colour moves; its button keeps the colour, and also adds it to the game's list of the player's colours, which is what that picker does; closed any other way, the paint is as it was).

**Pay** keeps the build; **Cancel** (the list's yellow button or the game's cancel key, or getting out, or walking away) puts the car back as it came in; **All stock** takes everything off.

Every way out goes through `GarageShop.Close`: the pedals given back, the car's hold let go, the game's camera given the view, the drag plate taken off, the list and the colour picker closed. The shop closes itself when the driver leaves the seat, the city loads, the pause menu, the map or the phone's menu comes up, or the option is switched off. When the feature is switched off, on the options page or by the guard after its faults, its clean-up (`GarageDirector.LetGo`, in `Meta/FeatureList`) closes the shop and the lists at once: after the guard's switch the director's timer never runs again to do it. With the feature off after its faults, the bay's panel has the game's own buttons again (repair, wash, fuel), not none.

### The car wash in a bay

The game's wash (`CarController.WashCoroutine`, from "Wash" on the bay's panel) holds the car and the player first (the vehicle navigation blocker `WashingVehicle`, `SetFreeze`), then plays its sound and shows its spray, and lets both go only at its end, 3 to 4 seconds later. A car built without a spray or a wash sound of its own (another mod's; a player's report of 20 Oct 2026, a Porsche of another mod) makes the coroutine fail at its first line after the hold: nothing lets go, the car does not drive, the player cannot get out, and only loading the game again helps.

So, as the bay's panel lists its buttons for a car, a car that lacks either is given a stand-in (an empty object kept switched off, a silent sound source; `GarageWash.Ready`, once a car, read and written through the contract's optional `WashSpray` and `WashSound`), and the game's own wash runs to its end on it. Whatever else stops a wash (the car's object switched off mid-way), the bay's quarter-second look watches the player's washing car (`WashWatch`): a wash still under way 4 seconds past the longest wash, in game time, has stopped, and is ended as the game's end does: not washing, the spray off, the sound stopped, the car's hold and the player's blocker let go (the custom shop's own hold left to the shop while it is open), the car clean. One `Garage:` line says so. A second wash pressed at once is known by its dirt starting at the top again, and timed from its own start.

Work is instant: the game has no notion of a car that is away being worked on, and a car hidden or taken out of the save's vehicle list for a few hours would be a save the base game cannot account for.

| page | what | price |
|---|---|---|
| Paint | 42 chart colours in six families of seven shades (an entry per family, written in the shade chosen, whose button steps to the next shade), the colour it was bought in, or any colour mixed in the game's colour picker | 600 chart, 900 mixed, times the body factor |
| Finish | gloss, satin, matte, metallic, pearl | 150 / 300 / 500 / 700 / 1 200, times the body factor |
| Lights | lamp tint: standard, warm white, ice blue, rally yellow; underglow kit in seven colours | 150; 400 (another colour later 100) |
| Body | boot spoiler, roof bars, roof boxes, bull bar: each only on the bodies it fits; other wheels when the prop bundle has them | 450, 350, 1 500 times the body factor, 600; wheels 1 200 |
| Parts | one part in each of nine slots (below); an entry's button steps to the slot's next part | a multiple of the part base |
| Figures | the dyno sheet: every figure as standard, as the car came in and with this visit's work (below) | |

Body factor: economy 1, saloon 1.2, utility 1.4, van 1.5, luxury, sports and trucks 2.
Taking a fitted thing off costs 50.
Half of everything spent on a car counts as value added (`GarageBridges.ValueAdded`).

**Fitted parts are placed from each body's measured shape**, not its bounding box: `GarageAssets/scripts/extract_fit.py` reads every triangle of every car body and writes one row per car into `GarageFit.cs` (roof: where it is level, its height at the bars, its half width, the height under the feet; boot deck: height, slope, half width; nose: its low and high edge, half width, bonnet height).

A **spoiler** is offered where the boot deck slopes under 25 degrees and is at least 0.25 m below the roof (AF90, 112, Mimic, limousine, MGA GT, S500, Fanton, Pony), **roof bars** where the roof is level for 0.9 m (everything but the sports cars and the trucks), a **bull bar** on SUVs, pickups and vans (Nunavut, V150, Desert), as tall as the upright part of the nose allows.

**Roof boxes** stand on the bars on the 15 bodies that take bars and have room to add to, and add four stacks of cargo room (below). The body table is read through `RoofCargoRules.Base`, so a car wearing boxes (whose type is a copy's) is its model's body.

The Mersaidi Dash has no measured body (its prefab is built differently) and gets none; neither does a car from another mod.
Stand-ins are plain black shapes from `Core/Shapes`; the modelled parts replace them without a code change when the prop bundle has them (wish-list below).

## Performance parts

Layered on the per-car model of "Cars" above: a build **divides the 0-100 km/h time and multiplies the top speed**, and `CarModel.Solve` finds the power, gearing and drag for the new targets.

Brakes, tyres, springs, weight and the engine's note are changed on the car itself (NWH: `brakes.maxTorque`, the wheels' friction grip, spring force and length, damper rates, the axles' anti-roll force, the body's mass, the engine sound's pitch and volume), recorded first and put back exactly.

Part base by kind: economy 1 000, saloon 1 800, utility 2 500, van 2 000, truck 3 500, luxury 4 500, sports 6 000.

| slot | part | x base | effect | cost in use |
|---|---|---|---|---|
| Engine | Stage 1 / 2 / 3 | 1.0 / 2.2 / 4.0 | acceleration +6 / +12 / +20 %, top speed +2 / +4 / +7 % | wears 5 / 12 / 25 % faster; stage 3 insurance +10 % |
| Exhaust | Sports / Straight-through | 0.5 / 0.9 | acceleration +3 / +5 %, top +1 / +2 %, higher and louder note | straight-through is not street legal |
| Turbo | Turbocharger / Big turbo | 2.5 / 4.5 | acceleration +10 / +18 %, top +5 / +8 % | wears 10 / 22 % faster; big turbo insurance +10 % |
| Gearing | Short / Long final drive | 1.2 | acceleration +7 %, top -8 % / acceleration -6 %, top +6 % | |
| Brakes | Sports / Race | 0.8 / 1.8 | brake torque +25 / +50 % | race: wears 5 % faster |
| Tyres | All-weather / Sports / Semi-slick | 0.7 / 0.6 / 1.2 | wet grip +15 % / dry +10 %, wet -10 % / dry +20 %, wet -25 % | semi-slick: wears 8 % faster |
| Suspension | Sports springs / Coilovers / Lift kit (SUVs, pickups, vans) | 0.9 / 1.8 / 1.0 | stiffness and anti-roll +25 % and 2 cm lower / +50 % and 4 cm lower / +10 % and 4 cm higher | |
| Weight | Lightened interior / Stripped out | 1.0 / 2.5 | weight -5 / -10 % (as much quicker) | stripped out: insurance +5 % |
| Gear change | Quick shift gearbox / Sequential gearbox | 0.8 / 2.0 | each change of gear takes 0.6 / 0.35 of its time | sequential: wears 4 % faster |

The gear change parts are the NWH gearbox's `shiftDuration` (no drive while a change is under way), and claim no gain of their own: car performance finds the power for the build's targets with its kind's own change (0.12 s for sports cars to 0.45 s for trucks) and then gives the car the quicker change (`TuningRules.ShiftSeconds`: never longer than standard, never under a quarter of it, never under 0.05 s, an instant box left instant), so what the quicker change saves is what the model and the car do with it. A car whose first gear already reaches 100 km/h (a strong sports car on the tyres it has) gains nothing to 100 km/h, only between gears above it. With car performance off, the Garage writes the change itself on the game's own gearbox and puts it back only while the value is still its own, as it does the ratios and the limiter. A build line gives the slot the number 8, after the eight before it, so a line written before it reads as before and an older version of the mod passes the field over.

However the parts stack, a build is never asked for more than 1.6 times the acceleration or 1.25 times the top speed.
A car is lowered only inside the travel its own suspension already uses (at most a quarter of what is left of the spring at rest, never more than 5 cm), and never into the 12 cm of bump travel a kerb needs.
The springs part stands the car its height lower or higher at rest whatever the spring under it, on that spring's own curve (the Mersaidi Dash's rises): a stiffer spring sinks less under the same weight, so its length is chosen for the height (`Driving/HandlingModel.FitSpring`), and the roll centre moves with the body. The weight part's lighter car is carried at the same height and frequency (its springs take the weight's factor too), so it never stands higher and rolls over sooner. The dampers take the square root of the springs' and the weight's factors, so a stiffer spring or a lighter car swings as little as before.
With car handling on (docs/features/driving.md, Handling), the parts act on the handling: Driving lifts them off before it changes a car and lays them back on top (`GarageCar.LiftHandling`, `LayHandling`, through `Wiring.DrivingLinks`), so a part is never under the handling and never applied twice. The brakes part raises the deceleration only as far as the tyres take it: the handling sets the axles' brake shares again for the parts on top. When the Garage itself lays the parts on the car being driven or takes them off (a build bought or put back, the road turning wet or dry, the shop's preview, a save loaded), it tells Driving (`GarageBridges.PartsLaid`, filled in by `Wiring.DrivingLinks`; never as Driving lifts and lays them), which from the next frame works out what they change with the handling left on (docs/features/driving.md, Handling), so the brake shares and the held full pedal are always those of the parts on the car; the road turning wet or dry under a build with no tyres part changes nothing. What the brakes part, the weight part and the tyres part add to the car's own full pedal is held where the front springs would keep less of their travel than the handling holds them to (`HandlingModel.HeldForTravel`, docs/features/driving.md, the front springs' travel), because the dive grows with the deceleration: on a very softly sprung car (the Vord V150, the Lytte L6, the Mersaidi Dash) the shop's brakes add less than their factor, and the shop's stopping figure says so; the springs part changes none of it: the hold is reckoned on the handling's own springs and dampers, scaled for the weight part alone, so the shop's stiffer springs are not counted as more room for the brakes.
"Wet" is the game's rain unless a Weather feature sets `GarageBridges.RoadIsWet`.

The shop shows 0-100 and top speed from the model (when the player sits in the car and car tuning is on) and the stopping distance from 100 km/h from the brakes, tyres and weight (with car handling on the car, by the handling's own model: the axles' brake shares, the tyres' grip along and the eased pedal's rise, `Driving/HandlingModel.ShopStop`); what is applied is logged once per car and build ("Garage: ..."), and "Measure this car" times the real thing.

**The hook for `Driving/CarTuning`** (two lines; until they are there, `GarageTuning` does the same work itself after CarTuning has run: an engine power modifier, the gear ratios, and the difference in drag as its own force, each put back exactly; with car tuning off it falls back to the power modifier and the game's speed limiter):

```csharp
// CarTuning.Update, the end of the "options" expression: a build that changes is a change of options
    | (Mathf.Clamp(Settings.CarAcceleration, 70, 150) << 10) | (GarageTuning.Stamp << 18);
// CarTuning.Apply, after "float topKmh = ..." and before CarModel.Solve
GarageModifiers garage = GarageTuning.Claim(car.vehicleInstance); seconds /= garage.Acceleration; topKmh = Mathf.Min(topKmh * garage.TopSpeed, MaxTopKmh);
```

The first call of `Claim` makes `GarageTuning` stand down for good, so the two never both apply.

A straight-through exhaust driven above 36 km/h is noticed by the police now and then (a look every 30 s, 8 %, once a day at most): `GarageBridges.PoliceNotice("exhaust", 120)` if a Crime feature has set it, otherwise a fine of 120 through `Crime.Fine`.
For a Transport feature: `GarageBridges.WearOf(id)`, `InsuranceOf(id)`, `ValueAdded(id)`, `LoudnessOf(id)`, `IsTwoWheeler(id)`, and `GarageSummary.Lines` for a garage page of its own.

### The figures page

"Figures", under the parts on the shop's first page, is the dyno sheet: one entry per figure, each saying what it is as standard (the factory's car with no work), now (the build paid for) and with this visit's work (the cart), or only what has changed: power and torque at their peaks (`CarModel.PeakPower`, `PeakTorque`: the model's own engine, as the game's engine reckons its peak, at full boost; kW and hp), 0 to 100 km/h and top speed (the model's run), the gear change, the stop from 100 km/h (as below), the weight, the ride height against standard (`GarageCar.RideChange`: the same spring fit the parts make, over the car's wheels, so a car the kerb's travel holds up says so), the tyres' dry and wet grip, the running costs, and what the work adds to the car's price when sold. Readings within the model's rounding count as one (`TuningRules.Compare`). Power and acceleration need the player at the wheel with car performance on, as the headline's figures do, and say so otherwise; with car performance off, power and torque are the game's own engine times the parts' power factor. Three runs of the sums when the page is opened or clicked, never per frame.

### Selling a car with work on it

The game buys a car back through its item panel at its own price (`VehicleInstance.GetSellingPrice`: the type's price times the difficulty's selling share, less its repair cost, plus its paid cargo) and knows nothing of the work on it. With the option "Custom shop work counts when a car is sold" (`garage_resale`, on by default) the buyer pays the work's worth on top: half of what was spent on the car (`GarageCatalogue.Resale`), in the car's condition as the game priced it (what it pays for the car itself, its cargo apart, against a perfect one), as its own transaction ("Custom shop work sold with a car") with a notice.

The game books its sale, then removes the car through `VehicleHelper.Delete`, which tells `VehicleHelper.onVehicleDestroyed` first (`ItemPanelUI.ClickSell`). `GarageSaleGame` listens there once (one guarded delegate, on as the Garage starts, off as it goes) and pays only when the game's newest transaction is the sale of that very car (`TuningRules.IsSale`: the game's own sale type, the car's type name, its price within a unit): a tow, a hire out, a car taken back by a lender or another mod's sale books no such line and fetches nothing. The build is forgotten before the money is given, so it is never paid twice. Only the player's own car (`GoingPublic.MineVehicle`): another Going Public player's car is sold on their own machine, by their own mod. Nothing is sent; the money is the game's own transaction on the player's own account, as the shop's bill is.

## Recorded car sounds

The option "Recorded car sounds" (`garage_sounds`, on by default) gives the car the player drives, and the car on the shop's turntable, real recorded engines; everything else keeps the game's own sound.
The code is in [`Scripts/Driving/Sound`](../../Assets/Mods/RealLifeOverhaul/Scripts/Driving/Sound/), the files in [`Sounds`](../../Assets/Mods/RealLifeOverhaul/Sounds/) with [`SOURCES.md`](../../Assets/Mods/RealLifeOverhaul/Sounds/SOURCES.md) (every file's recording, author, licence, cut, changes and measurements).

| File | What it is |
| --- | --- |
| `CarSoundRules` | the engines' loops and their revs, the crossfade, load, the exhausts' and turbos' sounds, the shop's revs, the squeal (game-free; NavCheck's CarSoundCheck) |
| `CarSoundBank` | reads the 33 clips once a session from the mod's folder (UnityWebRequestMultimedia, in the background as the mod starts) |
| `CarSoundCar` | one car playing its recorded engine on sources of the mod's own on the car's own sound holders |
| `CarSoundGame` | the one place that meets NWH: the SoundManager, the engine, the wheels, the throttle key |
| `CarSoundDirector` | which car plays, every way back to the game's own sound, the self-check lines, the test button |
| `CarSoundBridges` | what it asks of the Garage (Wiring/CarSoundLinks): the build's exhaust and turbo, the turntable's car |

**The engines** (`CarSoundRules.VoiceFor`): economy cars and saloons a small petrol four (a Ford Ranger's 2.5, recorded at the engine), luxury cars, SUVs, pickups and the two muscle cars (Vord Pony, the Mustang GT of another mod) a V8 (a Chevrolet 350), the other sports cars a sports engine (an Audi R8's V10), vans and trucks a diesel (a four-cylinder diesel recorded under the bonnet while driven).
Each is a set of loops cut from steady holds of a real engine: idle, low, mid and high (the petrol has idle, low and high: its recording holds three speeds), each above idle with an off-throttle loop beside it.

| engine | loops at (rpm, from each recording's firing frequency) |
| --- | --- |
| petrol | 855, 2 076, 2 928 |
| V8 | 996, 2 177, 2 766, 3 611 |
| sports | 804, 1 970, 2 767, 4 062 |
| diesel | 783, 1 227, 1 650, 2 577 |

**How it plays.** The game's NWH sound system has one engine source (`EngineRunningComponent`: one clip, pitched by `RPMPercent * pitchRange + pitchOffset`, its volume by load, its distortion set on the whole engine mixer group) and cannot cross between recordings.
So the loops play on audio sources of the mod's own, added to the car's own NWH source holders (`SoundManager.engineSourceGO`, `exhaustSourceGO`, `otherSourceGO`) on its own mixer groups (`engineMixerGroup`, `surfaceNoiseMixerGroup`), with its spatial blend, Doppler level and master volume, so the game's volume, the in-car muffling and the falloff apply as to its own.
Meanwhile the game's engine note, pops, turbo whistle and flutter and skid sources on that car are muted (`AudioSource.mute`, nothing else of them changed) and the note's distortion (`maxDistortion`) is 0; both are given back.
Once a frame, from the powertrain (`engine.OutputRPM`, `ThrottlePosition`, `idleRPM`, `revLimiterRPM`): the loops keep their recordings' ratios to each other, with the idle loop at the car's idle (moved up together if the top loop would be pitched past 1.6 at the rev limit, the idle never deeper than 0.75); two neighbours cross over equal-power across the middle half of their span on a scale of ratios, each pitched by the revs over its own; on and off the throttle cross equal-power by the throttle.
A loop with nothing to play is stopped.

**The parts.** The exhaust and turbo of the Garage's parts page are heard (on the turntable the cart, else the build, and stock with the Garage's performance parts off):

| part | price (x part base) | trade-off | sound |
| --- | --- | --- | --- |
| stock exhaust | | | the engine as recorded |
| Sports exhaust | 0.5 | | 1.2 times as loud, a little lower, rawer off the throttle, the odd pop after lifting off from high revs |
| Straight-through exhaust | 0.9 | not street legal (fines) | 1.4 times as loud, lower, raw off the throttle, pops and bangs after lifting off |
| Turbocharger | 2.5 | wears 10 % faster | whistles as boost builds (spool 0.6 s), flutters on lifting off with boost |
| Big turbo | 4.5 | wears 22 % faster, insurance +10 % | slower (1.0 s), lower and louder whistle, bigger flutter |

The parts page says how each sounds, and the shop's lines say to hold the throttle key: on the turntable the revs are the sound's own, rising towards 85 % of the rev limit while the key (the player's own throttle binding, through NWH's input providers) is held and falling back to idle when it is let go, so a build is heard before it is paid for.
Tyres: a recorded squeal, as loud as the game's own skid sound reckons the slip of the loudest wheel, on the surfaces where the game plays a skid.

**Every way back.** The game's own sound comes back the frame it is no longer wanted: getting out or into another car, the shop closing on a car nobody drives, a load (`LoadScene.isLoading`), the city going (the director's end), the option or the Garage off, a fault (logged; off for the session); a car that is gone takes the mod's sources with it.
Only the local player's own car is ever held (`GoingPublic.MineVehicle`); traffic (Gley's `EngineSoundComponent`), the bus, the tow truck and the two-wheelers are never touched. Nothing is saved and nothing is sent.

With Developer diagnostics on: `Car sound check (entering a car)` (the engine, clips in memory of 33, the mod's sources, the game's sources quieted) and `Car sound check (leaving a car)` (the game's sources back as they were).
Options, Tests: "Check the recorded car sounds".
Not verified in the game: the loudness against the game's own engine (`EngineVolume` 0.7), the game's cars' idle and rev limit (read live; the loops are placed on them), how the turntable's revving sounds with the car frozen.

## Two-wheelers

The game's electric scooter is an NWH vehicle with a motorcycle module (lean, steering), a 45 kW engine, one forward gear, 250 kg, a 45 km/h limiter, and a rider the game attaches to it in a standing pose with the hands on its bar.

**A bicycle or motorbike here is one of those scooters**: made with `VehicleHelper.CreateAndSpawnVehicle(new VehicleInstance("ba:vehicletype_electricscooter"), ...)`, ridden with `ScooterController` untouched, saved in the save's own vehicle list. modData says which ids are what (`reallife:garage_bikes`).
`BikeMount` then, on the spawned object only:

- **body**: the scooter's renderers are set not to draw (`forceRenderingOff`; nothing is removed) and a body is built under it (`BikeBody.Build`): the modelled bike when the bundle has it, else a stand-in of tubes, rings and boxes in three shared meshes per part (a diamond frame, spoked wheels, bars, saddle, cranks and pedals; or tank, seat, engine, forks, exhaust, fat tyres).

  Either way wheels turn with the speed, the fork and front wheel steer, the cranks go round with level pedals while the rider pedals.
  The modelled bike is put together from its parts (`<id>_frame`, `_fork`, `_wheel` or `_wheel_front` / `_wheel_rear`, `_crank`, `_pedal`: at most nine renderers, all shared meshes), each on the object `BikeMount` turns; nothing turns while nobody rides.

- **colour**: what is painted (frame tubes, mudguards, tank, tail, fairing) is a part of its own on a neutral swatch (`<id>_frame_paint`, `<id>_fork_paint`) drawn with `PropLibrary.Tinted(colour)`: the atlas material with its base colour multiplied, ONE shared instanced material per colour (never per bike, no property blocks), gone with the library's other materials when the city unloads.

  The colour is `BikeRecord.Colour`, else `BikeDef.Colour`, which is the colour the whole model is painted in the atlas (city 0x124D70, road and sport 0x9E090A, roadster 0x090F2B).
  A bike that only stands on show in that colour (`Build(..., still: true)`: the shops' racks) is the whole model as one mesh, one draw call; the docks' bicycles are in the share scheme's blue, so they are parts.

- **grips**: `BikeDef.Grip` is per model and measured on its bar by `PropAssets\scripts\checks_garage.py`: the town bar's rubber grips, the TOPS of the road bicycle's drop bar (0.13 either side of the stem: the one part of a drop bar that lies along X, which is what the game's hand rig holds), the roadster's bar, the sport bike's clip-ons under the top yoke.
- **numbers**: a bicycle gets a small "engine" behind the pedals (1.2 or 1.6 kW for the scooter's 250 kg), almost no engine braking, a bicycle's rolling resistance, air drag sized so that steady pedalling holds 38 or 50 km/h (24 and 32 before 0.1.4, which felt slow against the city), and no engine sound.

  A motorbike gets power, final drive and drag from `CarModel.Solve` for its targets, the limiter off and 1.6 times the brakes.
  Logged once per kind ("Two-wheelers: ...").

- **rider**: the game's own riding pose, moved so that the hips are over and just above the seat (fitted to the character's own hip height), the hands on our grips through the game's own hand rig, and after the animation each frame the legs put on the pedals (following the cranks) or the footpegs (`LegIk`, knee forwards).

  A helmet follows the head on a motorbike once the player owns one, turning with it (`BikeMount.HeadSquare` reads from the avatar's T-pose how the Head bone's own axes stand to the character; if the avatar does not say, the helmet keeps the player's heading as before).

  With the clip bundle the mod's own loops are played instead, chosen by what the rider is doing (`BikeDef.Ride`, `Coast`, `Stand`; `BikeMount.Pose`: three comparisons a frame while ridden, the engine told only on a change that has lasted 0.3 s, 0.1 s to set off):

  | | riding (a bicycle: pedalling) | freewheeling | stopped (under 0.35 m/s, no throttle; riding again over 0.8 m/s) |
  |---|---|---|---|
  | city bicycle | `cycle_ride` | `cycle_coast` | `cycle_stand` |
  | road bicycle | `cycle_ride_road` | `cycle_coast_road` | `cycle_stand_road` |
  | roadster | `moto_ride` | | `moto_stand` |
  | sport bike | `moto_ride_sport` | | `moto_stand_sport` |

A model's own clip missing, the town bicycle's or the roadster's is used; none at all, the game's pose.
On a bicycle the feet stay on the pedals through `LegIk` while riding and freewheeling; stopped, the clip has the left foot on the ground, so `LegIk` is faded out over 0.3 s and the cranks are brought round (backwards, as on a freewheel) to the right pedal forward, where the clip's right foot is.

The bike itself stays upright (the game's scooter physics): the stopped clips lean the rider, not the machine.

| model | at | price | goes |
|---|---|---|---|
| City bicycle | bike-share docks (hire 15, back to any dock by the end of the next day, else collected with a 25 late fee, always charged, as a tow is); racks outside supermarkets | 350 | about 38 km/h, 0.06 energy a second of pedalling |
| Road bicycle | racks outside supermarkets | 900 | about 50 km/h, 0.08 energy a second |
| Motorbike | stands outside car dealerships (at repair garages if the city has no dealership open) | 7 500 | 0-100 in 6.0 s, 150 km/h |
| Sport motorbike | the same stands | 18 000 | 0-100 in 4.5 s, 190 km/h |
| Helmet | the same stands | 120 | riding without one: a look every 30 s above 18 km/h, 10 %, once a day, fine 60 |

Docks stand beside every other one of the game's scooter stands (eight at most), racks outside up to five supermarkets, stands outside up to four dealerships: found once per city load, in a fixed order, each on pavement with room for the whole thing.

Within 3.5 m of one the game's panel over a place (`GameUi.WorldPanel`) names it and has one button on the game's interact key: "Hire" (with the fee), "Return" (seated on a hired bicycle that stands), or "Browse", which opens the game's list with what the rack or stand sells (buy, a helmet, sell an owned one standing by for half its price).
`GarageDirector.TakesInteractKey` is true while the panel is up.

Holding the throttle is pedalling: it costs energy through the game's own `EnergyHelper`, never below 14; a worn-out rider has half the push; letting go coasts.
A motorbike asks `GarageBridges.HasMotorcycleLicence` (null: yes) only at the sale: the dealer warns in a sentence if it is no and sells all the same.
Riding unlicensed is policed by Licences (the warning on getting on, the roadside check: fine, tow, arrest the third time).
A rider is policed as a driver (red lights, riding against the traffic, and for a motorbike speeding and the pavement) and a crash into a car costs damages: see [Crime](crime.md#two-wheelers) and [Street scenes](street-scenes.md). The Garage only answers two questions for it, `GarageBridges.TwoWheelerKind` and `TopKmhOf`.

Coming off (most of the speed lost in one physics step, or the bike on its side while moving) calls `GarageBridges.RiderFalls(speed)` if a Ragdoll feature has set it, otherwise the bike stops and the rider is on their feet.
Traffic sees a ridden two-wheeler as it sees a ridden scooter: the game puts its collider on the vehicles layer.

**Where one is put, and finding it.** A place faces along its pavement, so "beside it" is the shopfront on one side and the kerb on the other.

A bike handed over is therefore stood **along the pavement** from the place (2.6 m, 3.4 m, then the corners, the sides last), and a spot must pass four tests: ground under it (`BikePlaces.StandHeight`: the ground ray, or the pavement's own surface where that is higher), pavement (only if no pavement spot is free is level ground in sight accepted), room for the whole bike (`Fits`), and **a clear line from the place to it** (`BikePlaces.Seen`).

The last one matters: `Fits` asks whether a box touches anything, a wall is a skin of triangles, and a box wholly behind a shopfront touches nothing, so a spot indoors "fits" (v0.35.0 tried the sides first, without the line: a motorbike bought at a stand a step out from a dealership wall could be made behind that wall, the likeliest reason the first one bought was never seen).

The test buttons and "Bring it here" use `BikePlaces.SpotAhead`: 2.2 m in front of the player on the ground under that point, side on, in their sight.

**Where a bike is left.** The game holds a scooter nobody is on wherever its rider got off (`ScooterController.ExitVehicle` turns its physics off and freezes it), and asks nothing about room. A rider who comes off against a parking meter or a post (the step that stops the bike is the one its box went into the thing), or pulls up with the bars over a meter's head, left the bike in it; got on again, its boxes were inside the meter and it could not be ridden out (a player's report, 19 Oct 2026). So the moment a bike is got off (the game's own way off, a fall, the dock's return: all come through `TwoWheelers.Frame`) and the moment it is got on, `TwoWheelers.Unpin` asks `BikeMount.Pinned` whether its frame box or its bars box, each less a 3 cm skin, is in anything solid (`BikeClearRules.Pins`: street furniture, buildings, vehicles; never the ground, people or zones), leaving out its own colliders and the player. A bike of the player's own (`GoingPublic.MineVehicle`) found in something, out of doors, is stood upright, facing as it was, on the nearest of 40 places round it (`BikeClearRules.Place`: rings of 0.5 to 2.6 m, either side first) that is pavement level with it (else ground within a step), clear of solid things and people, with no wall between (`BikePlaces.Unwalled`). With none clear it stays, and "Bring it here" is the way out. The same check is made once as a bike of the player's is found in a loaded save, so one a save left in a wall is stood clear, and a ridden bike's body is switched to continuous collision detection (`BikeMount.Sweep`, the game's own mode put back when the rider is off) so that at speed it cannot be carried through a thin wall in one physics step (a player's report, 28 Nov 2026). Two box queries per getting off or on; NavCheck's BikeClearCheck checks the rules and when they are asked.

**Its weight once ridden.** The scooter's centre of mass and inertia are the game's own: `VariableCenterOfMass` writes them (an inertia of 234.4, 208.3 and 67.7 kg m²) each time the game lets a scooter go (`VehicleController.SetFreeze(false)`, as the player gets on). `BikeMount` keeps them before its boxes change and writes them back after each change, and does both only while the body is free to turn (`BikeRules.KeepMass`, `BikeRules.PutMassBack`): the game holds every scooter nobody is on frozen (`SetFreeze(true)`, every constraint), and Unity freezes a body's turning by setting its inertia about that axis to zero, which the physics takes as infinite. A bike dressed while it stood, as every one is after a save loads, kept that zero and wrote it back as it was got on: its front wheel steered and it went straight on, with only a few centimetres of sideways slide (a player's report, 19 Oct 2026; every model, since 0.27.5). Now they are kept when a bike is made, if its body is free then, and again each time it is got on, when the game has just let it go; nothing is written into a bike the game holds. Getting on writes `Two-wheelers: turning check (got on): ...`: the PASS with Developer diagnostics on, a FAIL always. NavCheck's BikeTurnCheck checks the rules, the sources, and a model of what the game and the mod do to the body for every way back on (saved standing or in the saddle and loaded, bought, got off and on, fallen from, stood back and held, dressed again).

**Thrown into the air** (a player's report, 14 Dec 2026: a motorbike launched high on hitting something unseen; 1.0.48's log line, `Two-wheelers: the ... was thrown upwards in one step`, has not come in yet, so the cause of that launch is not proven). What the code can be shown to do: the engine pushes a body out of a collider it starts a step inside at up to its own 10 m/s (`Rigidbody.maxDepenetrationVelocity`), which is a launch, and the game puts a scooter on the Vehicles layer and lets it go (`EnterVehicle`: the frame box's layer, `SetFreeze(false)`) a physics step or more before `TwoWheelers.Frame` tells the mod it is ridden. So `BikeMount.Bound` lowers the push-out speed of the bike's body to 3 m/s (`BikeRules.Depenetration`, never raising a lower one; the rider's ragdoll uses 3 as well) as the bike is dressed, and `Detach` gives the game's own back; nothing is checked per frame. The bars box, wider and higher than the frame box, was switched on wherever the rider got on, so a rack, a bench or a meter beside the saddle pushed the bike out of it: `BarsOn` now asks `Boxed` (the clear-place check's own query, `BikePlaces.PinMask`) first, and a box that would stand in something solid stays off, logged once, and is tried again after the clear-place move and four times a second (`BarsWhenClear`) until it is clear. The box is tried at the rigidbody's own position and rotation (the transform is interpolated and trails the body by up to a physics step), the transform only when there is no body. The retry catches its own faults: one is logged once, ends the wait and leaves the box off for that ride, so the retry cannot switch the Garage off. Switching the box off tells traffic first, in a try of its own: with the traffic system gone (quitting, unloading the city) the fault is logged and the box goes off all the same, so getting off, a fall and the way out of the city never stop there. While a box waits it costs one box query four times a second, nothing while it is on or the bike is not ridden. `Detach` lets go of the rider, the bars box, the helmet and riding clip, and the collision detection each in a try of its own, then gives back the push-out speed, box, mass and looks, and `GarageDirector.PutEverythingBack` lets go of the two-wheelers (`TwoWheelers.Dispose`, the ridden bike's getting off) in a try of its own before the loop, then goes on to the next bike when one fails. The bookkeeping (the game's push-out speed kept and given back once, the bars box's wait) is `BikeLaunchRules`, which the bike runs and NavCheck runs. A launch's log line and the ride's report now say whether the bars box is on, waiting or off, the push-out speed set and how far the body is from the transform, and a waiting box that goes on logs the seconds it waited. Read and found harmless: the mod's only forces on a ridden bike are the air's hold against its motion and a bicycle's push along it; the rider's capsule comes back at the saddle only after the game has frozen the bike (`ScooterController.ExitVehicle` freezes it with `SetFreeze(true)` in the same call), so it can push the rider but never the bike; a parked patrol car's box (People/PolicePresence, Law/PrecinctFrontage) is switched on only where `SceneParking.Stands` finds nothing solid in it, and the mod's trigger stand-ins and hold lines are triggers the wheels' casts and the bike's boxes never meet. Not excluded by reading: a launch by the wheels' own suspension on a collider of the game's, and the engine's continuous detection against a seam of the game's ground slabs. NavCheck's BikeLaunchCheck runs models of the push-out speed and the bars box on those rules and reads the sources of every BikeMount file; it does not show that the cap stops the reported launch, and a push against another body or from several contacts at once is not covered by it.

- The game marks the player's cars on the map and, within 100 m, on the street (`CityMap.AddPoi`, set on `VehicleController.poi`); it leaves scooters out on purpose.
  `BikeMount.Mark` gives ours that same marker under their own name; the game hides it while it is ridden and destroys it with the vehicle.
- On buying, hiring, a test button, "Show me" and "Bring it here" the game's own destination marker (`GameUi.GuideMark`: the guider the game marks a job's destination with) is on the bike for 20 s (30 s for "Show me"), until the player is within 3 m, on it, or indoors; the toast says how far and which way.

  A job or an outing that has that marker keeps it, and the bike's is asked for again four times a second.
  Nothing per frame.

- "My vehicles" gives every two-wheeler its address, district and distance, with **Show me** and **Bring it here** (on foot, out of doors; free from within 25 m, otherwise 20; one the game no longer has in the world is made again, the same sort and colour).
- An owned one found behind a building's wall when a save loads (`BikePlaces.Walled`: pavement near it, a wall between) is said once, with the way out.
- Parking: a two-wheeler's `parkingState` is `Undefined`, so the game's hourly public-parking charge and its parking tickets ("electric scooter") skip it.
- A car's own space in the car park under a building, bought or rented without the building, is [Parking spaces](parking-spaces.md); the Car Showroom's suppliers by kind of car are [Car suppliers](car-suppliers.md).
- The log says everything about one that is made, and again two seconds on ("Two-wheelers: made ...", "two seconds on ..."): position, heading, tilt, the ground found under it, pavement or not, how many of the body's renderers are drawn, forced off or without a material, their bounds, how many of the scooter's own are hidden or still drawn, active state, layer, scale, collider layer, rigidbody, physics, map marker.

  One that is no longer where it was put (fallen, flown, on its side) is stood back once and held as the game holds a parked scooter.

**Saving.** The game removes a scooter four hours after it was last looked at (`AutoDestroyVehicle`); on ours that component is switched off, and they are saved with `lastSeen` empty, so with the mod they stay.
Without the mod they are scooters, and the game clears them away by its own rule once they have been seen and left.

**A scooter rented from the game's stands.** The game hires these out for one fee (`VehicleSpawnerController`, no return, no running charge) and takes one away again once it has not been seen for its type's `autoDestroyAfterMinutes` (`AutoDestroyVehicle`, asked every frame, whatever the player is doing). The clock starts when the scooter leaves the camera, and a building the player walks into is out of its sight, so a class (a degree's is four hours) or a film that outlasts the limit came out to no scooter, with no word. A rental lasts the game day it was made on. With the option "Keep a rented scooter indoors until midnight" (`garage_scooter_hold`, on by default, needs the Garage) `ScooterHold` marks each such scooter seen now once a second while the player is inside a building and its day has not ended, so the game's count starts afresh when they step out (`ScooterHoldRules.Holds`: a scooter the game takes away by that clock, on the street, not ridden, not one of ours, rented today). Once midnight has passed it is no longer held, and the first second it is out of sight with nobody on it, indoors or out, asleep or awake, `ScooterHold` takes it back as the game does (`AutoDestroyVehicle`: the object destroyed, the instance removed from the save's `VehicleInstances`, unless the game would keep it for paid cargo) and tells the player once, by a notice, that the day's rental ended at midnight (`ScooterHoldRules.Returns`). One being ridden stays, and goes when it is left out of sight. The game keeps nothing on a vehicle that says when it was rented (`lastSeen` is the away-clock, set and cleared by sight), so `ScooterRentals` keeps the day each was first seen in modData (`reallife:garage_scooter_days`, `id|day` lines, forgotten with the scooter at save): saving and loading cannot stretch a rental, and a scooter with no line, rented before this or in a save from 1.0.26 or earlier, takes the day it is first seen, so nobody loses one on updating and it ends at the next midnight. Only the save's own vehicles are read and only the player's own object is destroyed, so in a Going Public session no other player's is touched. With the option off nothing is held and nothing is taken back: the game's rule is its own. The limit is a figure in the game's vehicle data, which is read at run time and not written down here. EconomyCheck `--scooter-hold` models a stay of any length, a night's sleep, a ride over midnight, a reload and the option off against the game's own test.

An owned one that went that way is stood back where it was last left, the next time the save is loaded with the mod.
A build is dropped from modData when its car is no longer in the save (sold).

Not done: carrying a bicycle; a phone entry of its own for "My vehicles" (it is one of the Garage's lists in the game's window, from the workshop's list and the options page, and `GarageSummary.Lines` for another feature's page; a car is an entry to read with its button off, a two-wheeler has an entry for "Show me" and one for "Bring it here").

The item panel still calls a two-wheeler an electric scooter, because to the game it is one.

Not verified in the game (it could not be run): that the v0.35.0 motorbike was behind the wall (the code allows it and nothing else found does; the log line above settles it), whether the pavement's ground collider is on a layer the ground ray sees (hence `StandHeight`), and how the scooter's physics settles one that is made with nobody on it. That a frozen scooter reads an inertia of zero is from Unity's own documentation of `Rigidbody.inertiaTensor` (rotation constraints are made by zeroing the inertia about the frozen axes), not measured in the game; the turning check's line says what a bike got on has.

## The mod's own cars

A car made for the mod is a vehicle type of its own, registered through the game's mod interface (`ModdingAPI.RegisterModVehicleType`) at the game's start, so the game names it, prices it, sells it on, taxes, tows, parks, paints, dirties and dents it as one of its own. The first is the **Halden Pip**, a small city hatchback (`ModCarCatalogue.HaldenPip`).

**The prefab.** The game makes a vehicle from `Prefabs/Vehicles/PlayerVehicles/<the type's name after its underscore>.prefab` (`VehicleHelper.CreateAndSpawnVehicle`, `GameManager.SpawnPlayerVehicles`, through `PrefabHelper`). `ModCars.Prefabs` makes that prefab at every load: a copy of the game car the model is built on (`ModCarDef.Donor`, the Honza Mimic for the Pip), kept under an object that is switched off so it never wakes, with the mod's body, wheels, collision shape and the eight textures of the game's vehicle shader in place of the game's, and the wheels, wheel controllers, the doors' approach points, the loading and refuelling points, the head lamps' light, the smoke, the car wash's sprays, the obstacle box and the parking helper moved to the model's measures. It is then put into the game's own lookup (`PrefabHelper.PrefabCache`, a line of the game contract, `mod_car_prefabs`). Engine sound, gearbox, lights, indicators, damage, dirt and washing are the game car's own, untouched. The engine's power, the brakes' torque and the limiter take the model's figures.

**The files.** Meshes and textures only, exported from Blender (the scripts are kept outside the repository) into `GarageAssets/cars/<id>/` and built into `Bundles/reallife_cars` by `GarageAssets/build.ps1` (Unity 2022.3.62f2, nothing of the game's needed; `GarageAssets/contents/reallife_cars.json` lists what it holds). While that bundle is not built, the mod reads the same files as they are from `Bundles/cars_newer/<id>/` (textures then uncompressed); `build.ps1` removes that folder once the bundle stands. The first time the bundle is built, its name goes into `Core/BundleShaderRules.Bundles` in the same commit (StandardCheck RLO-PLT-003 holds the shipped files and that list together, and `EconomyCheck --mod-cars` fails until both agree). The paint's mask (the colour texture's alpha) is a ramp through the shader's own window at every edge (`ModCarCatalogue.PaintFrom`, `PaintTo`, set on the material), which is what keeps a window's edge clean of the texels' steps. One atlas of 1024 a car: colour with the paint's mask in its alpha, metal, occlusion and smoothness, normal, the lamps' glow with its two masks, and the dirt.

**The model's standard.** A car of the mod's is modelled to stand beside the game's own (the Honza Mimic's body has 6,578 triangles, a wheel of it 504): glass set back into its seals, lamp clusters cut into the body with reflectors, a daytime strip and lenses as geometry, a grille and an intake with real depth and slats, door mirrors with an arm and a glass face, door handles, wipers, plates, an exhaust, and wheels of 24 sides with spokes that stand across a dark well. What only reads as a line is drawn: shut lines, the fuel flap, the hollow behind a handle. Each lamp's glow and its switch in the two masks come from the same faces that are the lamp, so mask and geometry cannot drift apart. Bodies have 6,300 (Pip), 6,382 (Marlow), 6,536 (Marlow Estate), 6,156 (Drover), 5,712 (Carrier), 5,974 (Tarn) and 6,502 (Ember) triangles, wheels 544 to 570; `EconomyCheck --mod-cars` holds every car's body to 6,600 and a wheel to 570. The glass is the game's own in numbers, read from its cars' textures (neutral dark grey, smoothness 0.945, 0.28 metal), with a slight curve in the normal map so a pane mirrors the sky as curved glass does. Each car also has its line in the driving model (`Driving/CarCatalogue`: kind, 0 to 100, top speed, seats) and its measured row for fitted parts (`Garage/GarageFit`: roof, boot deck and nose), so the Figures page is exact and a spoiler or roof bars sit on the real shape; the check holds both to the catalogue. A car's paint finish follows the game car it is built on (plain on most, metallic on the Drover as on the Vord V150), and a working car carries the game's own switches for one (`ModCarDef.FitsFlatbed`, `TaxDeductible`, `Destinations`).

**The save.** The game reads a vehicle's type without asking whether it is there (`PlayerHelper.GetTotalAssetsWorth`, `TaxHelper.ForcePayCurrentTaxes`, `BuildingHelper`, `MovingServiceHelper`), so a save that named a type of the mod's would fault on a machine without the mod. In the game's save event every car of the mod's therefore takes the name of the game car it is built on, and `reallife:garage_cars` in modData says which vehicles to turn back (`id|type|game car` a line); the names go back the moment the game logs that its file is written, or the frame after. At a load the cars are turned back before the city is built (`DistrictSaveEntry`, the main menu's unload), or in the city for a load that did not pass the main menu, where a car the game already made is made again in place (the one the player sits in waits for the next load). Without the mod, with an older one, without the files, after a game update that moves the lookup, or in a Going Public session, the player has that game car, and the line is kept for the load that can turn it back.

**The sale.** At the stands outside car dealerships (`TwoWheelers.Shop`), below the motorbikes, where the dealership has a bay of its own (the game's first custom position of the building, where it stands a car bought inside): paid as the game's cars are (`ba:transaction_vehiclebought`), stood in that bay in a colour of the game's chart, refused while a vehicle stands there. Selling one on is the game's own (the item panel, 80 % of the list price less the repair).

| model | price | built on | figures (the game's own units) |
|---|---|---|---|
| Halden Pip, city hatchback | 6 500 | Honza Mimic | top speed 65, power 52, brakes 3 000, turn radius 30, tank 42, cargo 6 |
| Halden Marlow, family saloon | 19 000 | Vord Tiara Vic | top speed 75, power 95, brakes 4 000, turn radius 35, tank 62, cargo 10 |
| Halden Marlow Estate, estate car | 24 000 | Vord Tiara Vic | top speed 72, power 95, brakes 4 000, turn radius 35, tank 62, cargo 16 |
| Halden Drover, pickup | 29 000 | Vord V150 | top speed 70, power 98, brakes 4 500, turn radius 40, tank 80, cargo 18; takes the flatbed trolley, tax deductible, two delivery stops |
| Halden Carrier, panel van | 21 000 | UMC Desert | top speed 60, power 68, brakes 3 000, turn radius 38, tank 120, cargo 20; takes the flatbed trolley, tax deductible, two delivery stops |
| Halden Tarn, off-roader | 38 000 | UMC Nunavut | top speed 65, power 120, brakes 5 000, turn radius 36, tank 95, cargo 16; parks itself, takes the flatbed trolley, two delivery stops |
| Halden Ember, sports coupe | 58 000 | Vord Pony | top speed 85, power 140, brakes 6 000, turn radius 34, tank 60, cargo 4; a luxury car to the game |

Option `garage_mod_cars` (on): off, none is sold; the types stay registered, so a car already owned stays what it is.

The player's Car Showroom deals in them too: while the sale is on and outside a Going Public session they are in the list its market draws from (the wholesaler's new cars, owners' offers, the auction, the rivals), at their list price like any game car (`ModCars.Stocked`, `DealerGame.Models`). With the sale off or in a session no new one is listed or made, and a listing of one is refused before any money moves. A car of the mod's on a lot that stands as the game car it is saved as (a session, a load in the driving seat) is still the car paid for (`ModCarCatalogue.StandsAs`, read by `CarStandRules.Verdict`). Cars other mods brought are dealt in too, once their materials are matched (see "Other mods' cars").

With "Developer diagnostics" on: `Cars check (load, ...)` at each load (how many cars the save names, turned back, left), `Cars check (prefab)` for each model made (triangles, wheels, track and wheelbase, whether the collision shape was found).

Offline: `EconomyCheck --mod-cars` (figures inside the game's ranges, no must-buy, the exported model against the code's measures, every asset the code asks for by name in what ships, the size a car adds, the save's line and its round trip, the quiet failure, the showroom's list and its verdict on a car standing as its game car).

Not verified in the game: everything that needs the car on the road (see the test list of its release).

## Other mods' cars

A car mod registers a vehicle type of its own (`ModdingAPI.RegisterModVehicleType`; its name carries the mod's prefix, `empiremustanggt:vehicletype_mustanggt`) and a prefab the game finds by file name in any mod's bundle (`Prefabs/Vehicles/PlayerVehicles/<the name after the first underscore>.prefab`, `PrefabHelper`). The game remaps such a car's shaders (`AssetService.RemapShaders`) in one spawn path only, `VehicleHelper.CreateAndSpawnVehicle`. A car made again from the save (`GameManager.SpawnPlayerVehicles`, when the player walks into a building where one stands, and at a load) is a plain copy of the prefab as its mod built it, so a car that looked right when bought could come out pink or broken the next time. That is why the Car Showroom used to leave every other mod's car out of its market, and why the owner said it "involves shaders to match".

`OtherCars` (the one game file for this; cost per frame none, no `Update`) reads each such car once a load, behind the loading screen: `ModCars.Ready` calls it before the city is built (the main menu's unload) and again in the city for a load that did not pass the menu, and the second call for the same save does nothing. Per car, in order:

1. `OtherCarRules.Fit`, from what the type and its prefab say. First failing fact wins: **NotACar** (a hand vehicle, a scooter, a thing spawned in the player's hands, no fuel tank, a truck or untouched kind in the driving model, a name with "deliveryjob", a price under 1,000), **TooDear** (over 5,000,000, a typo that would skew every draw), **NoPrefab**, **NoController** (no `VehicleController`), **NoBody** (no body collider at `CarHolder/Colliders/BodyCollider` that the game reads, or no `CarFeatures` with a body mesh), **WrongSize** (the collider's larger side 2.4 to 6.4 m, the smaller 1.2 to 2.8 m: a lot's place is 6.2 by 3.4 m).
2. `BundleShaders.Match` over the one prefab every spawn path copies: each material that came in the other mod's bundle is given the game's own shader of its name, found by name and then among the shaders in memory (one search for the whole batch), keeping its properties, keywords and render queue. Each change is recorded first (`ShaderSwap`). This is the same work the mod does for its own bundles, with the record kept.
3. `OtherCarRules.Look`: **NotDrawn** if a material is left on a shader this graphics device does not draw and the game has none of that name, **NoPaint** if no body mesh wears a material with the vehicle shader's paint property (`Color_3d0f0cdbe6b74be28a1a5be5bab71dea`, `GarageCar.TintId`): the market names a colour for every car and the car must show it.
4. `OtherCarRules.Pick`: at most 12 models of other mods are in the draw (ours are 7, the game's about 17), those with the smallest FNV-1a hash of the type's name, so every machine with the same mods picks the same, whatever order they loaded in. The rest are **Capped**.

A car that does not end Offered has its swaps put back at once (a material another stocked car wears too stays matched), so a car left out is exactly as its mod made it, and the log names it once with the reason: `Other cars check (<type>): <n> materials, <n> shaders, <n> repointed to the game's own, <n> left; body <l> x <w> m; paint yes|no; price <p>: OFFERED` or `LEFT OUT (<reason in words>)`, then `Other cars check (load): <k> car(s) of other mods, <m> offered, <o> left out: PASS`. These lines are written whatever Developer diagnostics says (they answer a report of pink cars); with no car mod installed nothing is written and the load pays one pass over the vehicle type names.

`OtherCars.Stocked(type)` is true with the option on (`economy_dealer_other_cars`, default on) and the Economy and the Car Showroom on too (a child option stays set while its parent is off, so the matching and the market ask all three), outside a Going Public session, and for a car that passed. The showroom asks it through `DealerBridges.OtherCarStocked` (wired in `Wiring.DemandLinks`): `DealerGame.Models` lists the car in the market's draw (so the wholesaler, the private owners, the auction, the rivals and the customers' part exchanges all deal in it, on the same seeded rules as any game car, at the price its own mod gave it and the showroom's usual shares of it), and `DealerGame.Knows` refuses a listing or an arrival of a car that is no longer stocked before any money moves (the notice `reallife_dealer_refuse_model` already existed; a paid car that cannot stand is paid back as ever, `CarStandRules`). The showroom reads its models again when `OtherCars.Stamp` moves (a load that reached the Garage after the showroom, the option off, a session beginning or ending). A car whose mod ships no words is named plainly (`OtherCarRules.Tidy`: "Mustanggt") in every page of both interfaces, since `DealerGame.CarName` is the one function that names a car.

Given back as found: `OtherCars.Release` puts every swap back (shader, keywords, render queue) at the head of each load, when the option goes off, once a second after the Car Showroom or the Economy goes off (`OtherCars.Follow`, from the Garage's walk), and for a car left out. A fault part-way through the matching gives back the swaps of every car already read, and of the car it stopped at, whichever list holds them (`GiveBack`), and marks the cars `Faulted`. The cars are read only at a load, so switching the option, the showroom or the Economy on mid-session offers nothing until the next load (the tip and the Guide say so, and the test says "read when a save loads"). The game's own spawn path remaps a copy of the materials (`Renderer.materials`), so a car bought or made in the showroom keeps its own look when the swaps go back; only a car made again from the save (`GameManager.SpawnPlayerVehicles`) wears the shared ones, and without the matching it wears them unmatched. The swaps are in memory only: nothing of another mod's car is written to a save or sent over the network, and no vehicle of another player is read. With the option off the other mods' cars look exactly as their mods made them and nothing is listed.

Not done, on purpose: the game's own car dealers do not sell other mods' cars (that would change what the game's shops sell; no one asked); a car whose body takes none of the game's colours is left out rather than sold in its factory colour; glass of a mod car (Empire Motors nudges renderers with queue 2,500 or more after a spawn, `VehicleGlassFixer`) is not touched, and is the next lead if a stocked car shows dark glass. Removing a car mod while the save holds its cars is the game's own concern, as for any removed car mod; this feature cannot rename another mod's cars in the save as it does for its own (there is no donor car).

Options > Tests: **Cars of other mods: what the showroom offers** (a notice with the counts, each car's line again in the log) and **Put the next car of another mod on my first showroom's lot** (made through the showroom's own way, at no cost, round the offered cars in turn; walk out and in again to see the car made anew from the save).

Offline: `EconomyCheck --other-cars` (the constants against the lot, every verdict alone and in order, the choice of twelve in three shuffles and under a Turkish culture, the plain names, the log's lines, the sources: nothing per frame, the swaps recorded and restored, the showroom's three questions, the option and its tests, the texts).

Not verified in the game (no car mod was on the machine that built this): whether a given car's glass, lamps and dirt look right after the match, whether `Shader.isSupported` is the right test for a mod's own custom shader, and the size of a game car's body collider against the bounds above. The log line of each car says what was found.

## Roof boxes and the room of a car

A car with roof bars can carry roof boxes, which add four stacks of cargo room (`RoofCargoRules.Extra`, the post's own number): a Honza Mimic goes from 8 stacks to 12, a Vord V150 from 20 to 24.
In the custom shop, Body page, the row "Roof boxes" follows "Roof bars". Fitting the boxes also puts the bars in the cart, so one press is one bill (the bars' 350 and the boxes' 1,500 times the body factor, 375 a stack on an economy car); taking the bars off takes the boxes off.
It is offered on the 15 bodies that take bars and have room to add to (not a sports car or truck, not the limousine or the delivery job's van, which the game's own contracts name exactly). A refusal reads in the row, on both interfaces: "does not fit this body", "Roof boxes are switched off", "Not in a Going Public session", and, on a car holding more stacks than its model's room, the notice "The car holds N stacks and holds M without the roof boxes. Unload some first." Nothing is ever deleted: the shop will not take the boxes off, and `Pay` checks again before anything is paid.
The box is drawn on the bars from the prop `car_roof_box` (a closed hard shell, 1.60 x 0.78 x 0.34 m, scaled across and along from the measured roof by `RoofCargoRules.Layout`, long enough on a long roof to cover both bars), or a shell and a lid of plain shapes while the prop is not in `reallife_props_2`; only with "Custom shop looks" on. The room does not depend on that option.
Not built: drawing each stack of cargo as a crate on the roof (a closed box hides it).

**How the game keeps a car's room.** One whole number on the vehicle TYPE (`VehicleType.maxCargoCapacity`), shared by every car of the model and found by name, and read two ways that must agree: through the car's instance (`VehicleInstance.VehicleType`, by `vehicleTypeName`) and through its controller's own field (`VehicleController.vehicleType`). So a car with boxes gets a type of its own: `RoofCargoGame.TypeFor` makes a copy of the model's (`Object.Instantiate`, every serialised field and tag kept) named the model's name and `_roofbox`, with the room raised, and registers it through the game's mod interface (`ModdingAPI.RegisterModVehicleType`, as the mod's own cars are), lazily, the first time a car needs one. The game finds a car's prefab, icon and collider by the id between the first and second underscore of the name, so the copy is drawn as its model with no prefab of its own. `EconomyCheck --roof-cargo` proves that for all 24 bodies.
The Garage's once-a-second walk (`RoofCargoGame.Align`) gives each of the player's cars (`GoingPublic.MineVehicle`) the type it should have, instance and controller both; the save's other vehicles (a van parked in a warehouse slot) are given theirs at a load and whenever the builds, the option or a session change (`AlignInstances`). A car appearing in the world shows its model's room for up to a second.
Every reader of a type name that compares it, looks it up, stores it or draws its picture reads it through `RoofCargoRules.Base`, which turns a copy's name back into the model's: `GarageFit.TryGet`, `CarCatalogue` (`For`, `Seats`, `SeatsKnown`, `IsGameCar`), the credit desk's financing of a car, the Estate hire book (saved), the car showroom's verdict, the rivals' memory of the player's car, the sale of a car with work on it, the household's car name, the buy and private driver pictures, the tow and bus-stop collider reads, the engine's voice and the measurement. A copy's text (a car's name is its type's name looked up in the language tables) is written into every table with the model's text, once a language (`RoofCargoGame.Texts`).

**Save, load, Going Public.** The build's part is the letter `c` in the `k=` field of the build line (`GarageBuild.RoofCargo`; read only where the bars are too): an old save loads as before, an older mod ignores the letter. A copy's name is never written to a save: `ModCars.OnSave` writes a car with boxes as its model (a car of the mod's own as the game car it is built on, with its line) and puts the copy's name back after the write, on the game's own "written" line, as it does for the mod's own cars. Without the mod, or with the option off, the file has base names and the game loads stock cars. In a Going Public session no copy is wanted: the walk reverts every one within a second of a session starting (the save in that window is written with base names regardless), the shop's row says why, and the build and its `c` stay saved and take effect again outside a session. Nothing is sent over the network. Everything borrowed is given back on every path: the option off, the Garage letting go or switching itself off (`GarageDirector.LetGo`, `PutEverythingBack` call `RevertAll`), a game that would not take the type (the feature stands down with one log line), leaving the city.

**What it changes elsewhere, on purpose.** Capacity is capacity everywhere the game and the mod read it: the car's panel ("6/12"), Manage Cargo, delivery trips' room, the Online staff van, and the Hustles' van-or-pickup test (`HustleCatalogue.VanCargo` 14): a BIMA 320 (10 + 4) or a Vord Tiara Vic (12 + 4) with boxes passes it. No drag or top speed penalty (the price and the unload-before-removal rule are the trade-off). No NPC side: vehicle capacity is only used by the player's own vehicles, rivals and the city move goods as figures with no vehicle or cargo list. The game compares a car's type name exactly in two places, so a copy's name is kept off the car there. At the private driver's garage the car the player sits in has its model's name from the frame the drop-off zone goes active (`RoofCargoGame.Frame`, `AtDriversGarage`): eight of the thirteen cars the three contracts name take boxes, and the dropped car is summoned by that name; it has its room back within a second of driving out. The starter van is held by the tutorial's warehouse lesson (`LessonHolds`, until the entry `tutorial_quest_warehouse_driver_objective_2` is done with the tutorial on), and the shop's row says so in words.

Option `garage_roof_cargo` (on): off, the shop does not offer them, a fitted box adds nothing and is not drawn, every copy is given back; the build keeps it.

## Work ordered with a car

At the game's own car dealerships the purchase panel of a motor car has a **Custom work** button (the post "More cars", 3 Nov 2026: "being able to customise the car in the dealership (engine power, brakes, etc.)"). It opens the custom shop's own pages for a car that does not exist yet: Paint, Finish, Lights, Body, Parts, Figures and All stock, with the shop's own prices (`DealWorkRules.Bill` is `GarageCatalogue.Price` from a stock car, with the shop's test of a chart colour) and none copied. The first row is **Keep this order** instead of Pay. The game's own **Buy** is untouched: its price, its car, its showcase animation. Once the game has made the car the mod pays the work with the shop's own transaction (`reallife_transaction_garage`), writes the build for the new car's id with `Spent` set to the bill (so the car sells on at the shop's half) and asks the director to put it on at once (`GarageDirector.WalkNow`). No money moves for the work before the car exists, so a refused purchase (a car in the way, not enough money) costs nothing and leaves the order standing.

**Where it is offered.** The panel of a `ShowcaseVehicleController` whose vehicle type is a motor vehicle of a kind the catalogue knows (`DealWorkRules.Offer`): not a scooter, a hand truck or a boat, and not the phone's vehicle contracts. With delivery to a warehouse switched on there is no button and a kept order is dropped with a notice, because the car comes later. The Buy button is switched off, as the game greys it, while the money does not cover the car and the work together, and given back on every way out and when the order is kept empty; the player is told once how much is missing, and the RLO interface's line under the price says it too (`DealWorkRules.Missing`). The game's own Interact key buys without the button, so the money check cannot stop it: the car is bought, the work is not paid for (nothing is booked for it) and the player is told so. On the old interface the button is a copy of the game's Cancel button put beside it once per city (`DealWorkGame.Install`, under Cancel's own parent so the kit's concealing of the panel takes it with the rest); on the RLO interface it is a full width button under the delivery, over the cars of the lot and Cancel and Buy, with a line of what was ordered (`UiVehicleBuy.WorkCommand`, 617), and the order's pages stand right of the purchase panel (`GarageShopScreen.Lay`). Both press the same `DealWorkGame.Clicked`.

**What the showcase car shows.** `GarageCar.OfShowcase` makes a `GarageCar` of the showcase car's `CarFeatures` object (the object the vehicle's own `CarFeatures` sits on, so the body table's rows are in its space): paint, finish and lamp tint through the same property blocks the game's own colour cells write, always. The fitted parts (spoiler, roof bars, roof boxes, bull bar) and the underglow only where the showcase's frame fits the shop's table: `DealWorkGame.Measure` takes the corners of every body mesh's bounds in that object's space, and `DealWorkRules.FrameFits` wants the rear and front within 0.35 m of the row's, the half width within 0.25 m and the scale 0.97 to 1.03 on every axis. The check line (`Garage check (dealership order)`) prints what was measured against the row, so the two margins, a first guess, can be set from Player.log. Wheels are never drawn at the showcase (they need the car's own wheel objects): the rows say "Shown on the car when it is handed over". The game's colour cells write over the mod's paint; the director's tick sees the colour change and puts the order on again (`DealWorkGame.Watch`). Everything is given back when the order ends: `GarageCar.Clear`, the component destroyed, the game's own `ResetColor`. The figures page reads 0 to 100 km/h and top speed from the model's standard for a new car of the kind (`CarTuning.Targets`, with car tuning on) through the shop's sums (`DealWorkRules.Figures`); power, torque, stopping, weight, ride height and the gear change read "unknown" until the car is owned.

**The hand-over.** The snapshot of the player's vehicle ids is taken when the order is made, at Keep and every quarter of a second while the order waits, never at the Buy press: the game's persistent Buy call runs before a listener the mod adds and has already made the car and put it in the save's vehicle list. The Buy listener (`DealWorkGame.OnBuy`, made once, kept in a field) only arms the order for four seconds, and so does the tick when the game's showcase animation is running with an order kept, which is how a car bought with the Interact key (the game calls its purchase without the button) is found too; the director's tick finds the one id the snapshot does not hold with the ordered type (`DealWorkRules.NewCar`; more than one is "no work fitted, nothing paid"), pays, writes and ends. A second press the game ignores arms nothing new. When the panel closes with an order kept, as Escape right after Buy does before the next look, the order looks once more for the new car before it ends (`DealWork.PanelClosed`).

**Going Public, saves, the option.** The order is local memory and never saved: a save made with the panel open is a save without an order. The new car is in the player's own list (`GoingPublic.MineVehicle` reads that list), the build is written to the machine's own mod data and nothing is sent, so other players see the stock car. Option `garage_order_work` (on, needs the Garage): off, there is no button and no listener acts; work already on a car stays.

### At a stand

In the list of a motorbike stand that sells the mod's own cars (`TwoWheelers.OpenPanel`) each car has a second row under its Buy row: "<car> with custom work" with the button **Choose** (`ChooseWork`). It opens the same order pages in the same window (`GarageShop.OpenOrder` with no showcase car: there is no car to look at at a stand, so the pages show prices, figures and words, paint and finish are offered without a swatch of the car's own colour, and the car is seen as it is handed over, in the bay). The stand's list closes for the pages and **Keep**, or the pages' own Cancel, opens it again (`DealOrder.Back`, used once, so the list it opens cannot call it again). The order is kept in `DealWork` (`DealOrder.Source = Stand`, with the stand's `Place` so the pages close when the player walks seven metres away or gets on something) and the car's Buy row then says "With the work, together ...". `ModCars.Buy(car, place, order)` checks that the player has the car and the work together before any money moves, pays the car and has it made as before, and only then pays the work with the shop's own transaction and writes the build to the new car (`DealWork.Fit`): a car the game could not make gives its price back and the work was never booked. A stand's order ends with the purchase, when the stand's list is left (`TwoWheelers.ListClosed`, unless its own pages are taking the window), or when the option goes off.

### In the Car Showroom

On a **new** car's page of the Market tab (both interfaces, `DealerApp.Market` and `DealerLive.Market`) a **Fit out** button opens the order pages for the car's model. The phone's menu is closed first (the shop closes itself under a menu, `GarageList.MenuUp`), and Keep or Cancel call `DealerDirector.Open(TabMarket, "list:<id>")`, the same call a notice's click makes, so the phone opens on the same car's page again with the order beside the price: "With custom work ...: ... Together with the car ...", and what the car would then be worth and asked at. The question before **Buy** names the work and the sum. Only a new car from the wholesaler or a supplier is offered work: a used car or a lot at the auction is somebody else's car as it stands, and the custom shop still refuses a stock car, so work cannot be added to a car on the lot.

- **One order at a time.** Beginning an order for another car lets a kept one go, with a notice that names its car (`DealWork.Begin`); a stand's order and the showroom's end when the list or the phone is left.
- **What the pages show.** The Keep row, the totals and the short line of a Car Showroom order show what the showroom pays (`DealOrder.Charge`, the same `DealerRules.WorkCost` the market page and the question use), not the shop's list price; the figures a car cannot give yet say they are read once the car is yours.
- **Cost.** The showroom pays the shop's list price for the work (`DealWorkRules.Bill`), less the discount a respected showroom has on new cars (`DealerRules.WorkCost`, the wholesaler's perk, never above the list price), in one transaction with the car (`DealerDirector.Buy(listing, yard, price, withWork)`: `DealerGame.Take(price + work)`, one line, the cost of the car is all in). A car that cannot be made gives all of it back (`CarStandRules.Refund`).
- **Worth.** `StockCar.Work` is the shop's list price of the work. The market values it as it values the car's own list price (`DealerRules.WorkWorth`: the work's price times the car's worth share for its kilometres and condition), so work is worth most on a new car, fades as the car is used and never pays more than it cost (the order pages' worth row reads `DealWorkRules.WorthAfter`: the shop's list price in the Car Showroom, the shop's half at a stand or the item panel). `DealerDirector.Worth(StockCar, level)` adds it, so the asking price, the buyers' worths, the offer chance and the app's figures all follow it. A buyer compares a fitted car with the other dealers' plain cars by `DealerRules.PlainAsking` (the asking price in the share of the plain car's worth), so work never marks a car down against plain rivals. With the 1 % discount and the 5 % mark-up a car sold on returns the cost of its work plus a few per cent, thinner than the cars' own margin and a loss if it sits unsold: no money machine.
- **A car on order.** `DealerDelivery` carries `Work` and the build's line (`Build`, with the build's own separator written as a comma so the line's record mark stays whole); the work is fitted by `DealerGame.FitWork` when the car is stood on the lot, once, and a car sold on its way with no showroom left is paid for its work too (`SellOnTheWay`). A car whose model cannot be stood is given back whole, work included.
- **Leaving.** A car the showroom sells or removes forgets its build first (`DealerGame.RemoveCar`), and its sale line, `itemSoldInfo = car name (showroom)`, is never a sale at the item panel (`TuningRules.IsSale`), so the work is never paid twice.
- **Save.** `DealerStore` version 3 appends `Work` to a car's record and `Work` and `Build` to a delivery's; a version 2 line reads as before, with no work, and a field it cannot read reads as none.
- **NPC side.** Nobody else buys at a stand or at the game's showcase. The city's other dealers are lists of prices, not cars on a lot, so a prepared rival car would have no look; parity is left at their seeded bias on prices, and the buyers' comparison treats a fitted car like with like.

Not built: the phone's vehicle contracts, which make the car at once but have no showcase car to look at; a new brand of car, which is art, not code.

## Wish-list (assets that replace a stand-in with no code change)

Props, in `Bundles/reallife_props` (and `car_roof_box` in `Bundles/reallife_props_2`) under these ids (metres; +Z forwards, +Y up):

| id | size | pivot | notes |
|---|---|---|---|
| `car_spoiler` | 1.40 wide x 0.18 high x 0.26 deep | on the boot deck under the middle of its two feet (feet at x = +-0.42) | scaled in X to the deck; dark, satin |
| `car_roof_bar` | 1.20 wide x 0.11 high x 0.06 deep | on the roof under the middle, feet at x = +-0.52 | one bar; two are fitted; scaled in X |
| `car_roof_box` | 0.78 wide x 0.34 high x 1.60 long (along the car) | the middle of the underside, on the bars' feet line | one closed roof box with a tapered nose, a lid line, latches and two rubber pads; scaled across and along from the roof, never in height; in `reallife_props_2` |
| `car_bull_bar` | 1.00 wide x 0.60 high x 0.14 deep | bottom centre of the hoop; the mounts reach 0.12 m behind it | scaled in X and Y |
| `wheel_5spoke`, `wheel_mesh`, `wheel_steel` | radius 0.34, 0.22 wide | centre of the wheel, axle along X, outer face at -X | a whole wheel, tyre included: it replaces the car's own; scaled to each car's wheel |
| `bicycle_city`, `bicycle_road` | 1.78 long x 1.14 high x 0.56 wide | ground under the middle; wheels (radius 0.34) at z = -0.52 / +0.58 (road -0.49 / +0.55); saddle top 0.93 at z -0.30 (road 0.95, -0.29); grips at (+-0.26, 1.14, 0.16) (road: the tops of its drop bar, +-0.13, 1.00, 0.42); bottom bracket (0.29, -0.08) (road 0.28, -0.07) | delivered whole and in parts (`_frame`, `_frame_paint`, `_fork`, `_fork_paint`, `_wheel`, `_crank`, `_pedal`): see [`PropAssets/README.md`](../../PropAssets/README.md), "Garage" |
| `motorbike_standard`, `motorbike_sport` | 2.05 long x 1.10 high x 0.75 wide | ground under the middle; wheels (radius 0.33) at z = -0.651 / +0.723 (the scooter's own); seat top 0.83 at z -0.20 (sport 0.84, -0.22); grips (+-0.31, 1.075, 0.30) (sport: clip-ons, +-0.27, 0.915, 0.42); pegs (+-0.24, 0.34, -0.10) (sport +-0.24, 0.38, -0.16) | whole and in parts (`_frame`, `_frame_paint`, `_fork`, `_fork_paint`, `_wheel_front`, `_wheel_rear`) |
| `helmet` | 0.27 x 0.29 x 0.30 | the base of the skull (the Head bone), +Z the face | full-face |
| `bike_dock` | 2.6 wide x 1.25 high x 0.2 deep | ground centre, 0.80 m behind the hoops' line (the bikes stand at the pivot, front wheels in the hoops) | three hoops 0.8 m apart, a pay post at +X |

Clips, in `Bundles/reallife_anim` (Humanoid, in place, loops; the table under "rider" above, the numbers in [`CityAssets/README.md`](../../CityAssets/README.md), "Garage"):

- `cycle_ride`: seated upright, the ground of the clip 0.93 m below the saddle surface, hands forward at 1.14 m, legs anything (they are placed on the pedals afterwards);
- `moto_ride`: seated, seat 0.83 m up, feet on pegs 0.34 m up and 0.24 m out, hands on bars at 1.075 m and 0.50 m ahead of the hips;
- for each model its freewheeling and stopped loops, and the road bicycle's and sport bike's own riding loops.

Sounds: a freewheel tick and a bell for bicycles, an air tool for the shop.

## Testing

Options, "Custom shop and two-wheelers": open the custom shop on the current or nearest car wherever it stands; a random full build (free); restore to stock; "Read the tuning figures of my nearest car" (the shop on its figures page, and `Tuning check (figures): ...: PASS` in Player.log: every figure read is a number, the build's change never slower and its weight never heavier than standard, the ride inside the shop's limits); "Check the tuning on the car I drive" (`Tuning check (car driven)`: the gear change the physics has against the one the build asks, and the engine's peak); "What the work on my nearest car fetches if sold" (`Tuning check (sale)`: the game's price, the work's worth within its share, the sale listened for; nothing is sold); "My vehicles";
 a city bicycle, road bicycle, motorbike or sport motorbike 2.2 m ahead, side on, with the marker on it.
Roof boxes: "Fit roof boxes on my nearest car (free)" (`Roof cargo check (car)`: the room before and after, the instance's and the controller's type, the prefab id the model's), "Check the save of a car with roof boxes" (`Roof cargo check (save)`: no vehicle would be written under a copy's name) and "Take the roof boxes off my nearest car" (`Roof cargo check (off)`: the room back, or the refusal when the car holds too much). With "Developer diagnostics" on, `Roof cargo check (type)` when a copy is made and `Roof cargo check (load)` at each load and whenever the builds, the option or a session move the room.

Work ordered with a car: with a car's purchase panel open at a dealership, "Order work on the car in the dealership panel" keeps a random full order for it and shows it on the showcase car (`Garage check (dealership order test)`: the car, the build, the bill, the frame), and "Check the dealership order" runs the rules on that car, or on a game car with none open, and on the real save (`Garage check (dealership order test)`: the bill is the shop's price, the figures are the sums of the parts, the snapshot finds no new car and the one made-up id added to it) and buys, pays and writes nothing. With Developer diagnostics on, `Garage check (dealership order)` lines say what was measured and what happened at each step.
Work at a stand and in the Car Showroom: with a motorbike stand's list open, "Order work at a stand" keeps a random full order for the first car it sells and writes the list again with it (`Garage check (stand order test)`); "Order work for a new showroom car" keeps a random order for the first new car on today's market and buys it at the first showroom with room, which spends the money like the dealership's other tests do, and checks that the money left was the car and the work together and that the car, or the car on order, carries the work and its build (`Dealership check (test, work with a new car)`). The money order and the sources are held offline by `--deal-work` and `--dealer` (`DealWorkChecks.cs`, `DealerWorkChecks.cs`) and by NavCheck's `DealWorkCheck.cs`.
A button that cannot do it says why (`Core/TestRefusal`: not loaded, option off, no car of yours within 20 m, not a car, a job's or hire company's vehicle, shop already open, in a vehicle, no clear ground, indoors, traffic not running).
`Player.log` has one line for each thing applied.

The shop and "My vehicles" asked for on the options page open when the menus are closed (the game's list stands on the HUD, which is not shown under a menu), and a notification says so.

With "Developer diagnostics" on: `Garage check (wash)` when a car is given stand-ins for the wash; `Garage check (custom shop list)` when the shop's list opens, on each page and when it closes (with why); `(choice)` for every choice with the bill; `(place panel)` when the game's panel comes up or goes at a dock, rack or stand; `(stand list)`, `(my vehicles)` and `(marker)` likewise.
Not verified in the game: how the list reads at 1,100 wide with entries of three lines.

Roof boxes, not verified in the game (checked offline only): that `Object.Instantiate` of a vehicle type keeps its tags and `HasTag` answers as the model's (`Roof cargo check (type)`); that `RegisterModVehicleType` takes a type named after a game one with a suffix; that no screen of the game lists the copy as a model; that the game's remap of a mod type's shaders, which it runs for every car made through `CreateAndSpawnVehicle` once its type is a mod type, leaves a game car's paint alone; that driving and the car's handling are laid again once, and given back first, when the car in the seat is given its copy; how the box sits on each of the 15 roofs (the Marlow's 1.08 m and the Mimic's are the tight ones); a Going Public session with a roofed car, a save and a second load, and the Manage Cargo window's count.

That a name written in a dark colour is readable (a colour darker than 22 % grey is lightened for the name only).
That the game's colour picker draws over the HUD outside its interior designer.
That the turntable's drag surface, the first object of the HUD's canvas, takes the drag where nothing of the HUD is in front of it.

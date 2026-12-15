# Travel and lodging

## In a sentence

Hotels the player can stay in, and holidays bought at the game's own travel agencies.

## Where the code is

- Folder: [`Scripts/Travel`](../../Assets/Mods/RealLifeOverhaul/Scripts/Travel/). The files are listed in the code block below.
- Read first: `TravelDirector.cs` (the one component, with its watchdog), `TravelCatalogue.cs` (every number and name, game-free) and `TravelState.cs`.

## How it talks to other features

- `TravelBridges` has doors to Home, Social, Law (Justice), Transport and Leisure, each with a working default. `Wiring/LifeLinks.cs` fills in Justice, Home and Social; see [Bridges](#bridges).

`Scripts/Travel/`: hotels the player can stay in, and holidays bought from the game's travel agencies.

```
TravelCatalogue  every number and name: rooms, the eight hotel slots, trips, events, prices (game-free)
TravelState      what a save remembers, one line in modData under "reallife:travel"; the no-repeat dealing (game-free)
TravelBridges    the doors to Home, Social, Law, Transport and Leisure, each with a working default
TravelEffects    money, hunger, energy and travel's own happiness modifiers, through the game's systems
TravelText       lines from en.json with their {names} filled
Hotels           which buildings are hotels; sign, awning, luggage cart, the one doorman, the city-map icons
HotelStay        the room as a list, sleep through the game's time skip, checkout; HotelReception is the desk's list
Holidays         agencies, the agent, tickets, the trip as a list, the Hamptons weekend, burnout, the trade fair
Holidays.Flights booking and changing a flight, the clock of its messages, check-in, the marker (partial class)
FlightRules      check-in's window, the timetable, the stages, the fees, the ticket's days (game-free)
Terminals        the game's airport and harbour, found once a load from their taxi destinations; the one file that reads them
TravelAgentDialog.Flights  the agent's pages for the day, the hour, the confirmation and a held flight (partial class)
TravelDirector.Gate        the game's panel at the terminal, check-in's button and the guider's marker (partial class)
TravelPhone      the "Trips" contact (the page) and the agency's own number
TravelDirector   the component: save and load, ticks, the game's panel at a door, the watchdog, the test buttons
```

## What the game has

- **No hotels.** Residential buildings cannot be entered unless rented (`cantenterunlessrented`); pressing the door of one opens the rent screen or says "private property".
- **Travel agencies** are an office business type (`ba:businesstype_travelagency`, skill `ba:skill_travelagent`) that the player or the AI can run.
  Its one product is `ba:itemname_hourlytravelconsultantfee`, sold to simulated customers only (`spawnCustomers` is off): the player can never buy anything there.
  The mod's agent is met at such a building's door, whoever owns it, while it is open.
- **The Hamptons** (`ba:neighborhood_thehamptons`) is part of the one city scene, reached by road and by its own subway station (`TheHamptonsStation`).
  Its houses are size `t` plots that rent for 4,768 a day; its shops are on its own Seventh Avenue; there is a theater at Ocean Crest Road 1 and a cinema at Harbor Street 1.
  There is an Airport Avenue (one warehouse). The airport itself is scenery in the Hamptons (`TheHamptons/Airport`, a terminal hall and a car park) with a taxi destination named "airport", and the harbour is the yacht club with one named "harbor"; neither has a door, an interior or flights, and no runway object exists. The mod's flights use the two destinations (see [Flights](#flights)).
- **The casino boat** (`CasinoBoatManager`, the building at Pier 5) is in harbour on Fridays from 18:00 to 22:00.
  A ticket from the ticket house plays the game's own boarding sequence, skips to midnight and puts the player in the casino interior; at 05:00 on Saturday they are put ashore.
  So the player already rides it, on the game's terms and timetable only.

  Travel does not touch it: the mod's cruise is a different ship, played in cards.

- **Being away.** Nothing in the game needs the player present except their own two hands: businesses trade through their employees' shifts, and every tick of the time skip (`TimeMachine` runs `GameManager.RunMainGameTick`) is a full tick of the simulation.
  Stock that runs out stays out unless a delivery contract or a logistics manager refills it, to-do tasks pile up (`BuildingRegistration.Alerts`), rent and wages are charged daily.

  The daily accounts are `GameInstance.financialSummaries` (`totalBusinessProfit` and one statement per business).

- **Sleep** is `EnergyHelper.SetCurrentEnergyRegen` (bed 0.35 energy a minute, car 0.30, bench 0.25) times `energyRegenMultiplier` (the default plus a bed's quality / 100), run by the time skip.

## Prices

Set against the game's own figures, read from its data files: the smallest apartment (54 m2) rents for 31 a day in Industry City, 34-39 in Lower Manhattan, 40-48 in the Garment District, 55-63 in Murray Hill, 79-95 in Hell's Kitchen and 134-138 in Midtown; 96 m2 for 54-261; 204 m2 for 115-529; 589 m2 for 364-1,455.
The cashier job pays 25 an hour; staff start at 12 to 18.

| room | a night | sleep | rough night | refund of unused prepaid nights |
|---|---|---|---|---|
| hostel: bed in a dorm | 45 | bench rate, multiplier -0.1 | 45 % | none |
| hostel: private single | 75 | car-seat rate | 25 % | none |
| mid-range: standard double | 150 | bed rate | 5 % | 50 % |
| mid-range: deluxe | 230 | bed rate, +0.2 | never | 50 % |
| luxury: king room | 480 | bed rate, +0.4, comfort modifier (+6 for 24 h) | never | 70 % |
| luxury: corner suite | 900 | bed rate, +0.6, comfort modifier | never | 70 % |
| cottages: bedroom / whole cottage | 210 / 380 | bed rate, +0.15 / +0.35 | never | 50 % |

Times the hotel's own factor (Industry City and Lower Manhattan 0.85, Murray Hill 0.95, Midtown 1.2), times 1.2 on Friday and Saturday nights, times the season (the weather's own, quarters of the year the player chose, counted from spring: city hotels 1.15 in summer and 0.9 in winter, the cottages 1.4 and 0.75), times the Leisure bridge's demand for the day.

Seven nights or more cost 0.8 of that every night, fourteen or more 0.72.
On deposit the first night is paid at the desk and the rest, 5 % dearer, at checkout.
Late checkout (16:00 instead of 11:00) is 30 % of a night, free in a luxury room.
Eight stamps are a free night worth up to 250. A night is stamped as it begins, so a stay in progress counts; a package's nights give none.

A hostel bed costs what the cheapest apartment rents for and sleeps worse, so it is a stopgap, never the better deal: a week of it (36 a night) is still dearer than renting in Industry City.
A mid-range room costs a day's rent of a mid-sized apartment in the same district, a luxury room a day's rent of a large one, and a beach week about twelve days of the cashier job.

Extras: vending sandwich 8 (+25 hunger), room service 32 (+60) or 65 in a luxury room (full), cottage hamper 28, minibar 12 or 18 (+12 hunger, +3 energy, four a day), laundry 8 / 25 / free, dinner through the concierge 85, dinner in the village 60.
Every amount on this page is at the start's prices: the rooms, the extras, the loyalty night's cap, the trips, a splurge, the suitcase and what a trip's event gives or takes are all asked for through `Prices.At`, so they move with the city's price level, and the room's list shows what it charges (`TravelCatalogue`, checked by EconomyCheck's TravelPriceChecks).
Nothing pays the player anything, and every effect is capped (hunger at full, one mood a day).

| trip | days | economy | first class | splurge a day | dear / cheap season |
|---|---|---|---|---|---|
| Weekend in the Hamptons (real) | 2 nights | 520 | 910 | - | summer / winter |
| Coast cruise | 3 | 1,500 | 2,850 | 160 | summer / autumn |
| Ski trip | 4 | 2,900 | 5,220 | 220 | winter / summer |
| Miami beach week | 5 | 2,400 | 4,320 | 180 | winter / summer |
| Europe tour (jet lag) | 7 | 5,600 | 9,800 | 300 | summer / winter |
| Trade fair (by invitation) | 2 | 900 | 1,440 | 140 | autumn / summer |

Dear season x1.25, cheap x0.85.
A companion adds 70 %, insurance 8 %.
A suitcase is 120.
A trip falls through at the gate 6 % of the time: all of it back with insurance, 40 % without.
A ticket is good for seven days; handed back or expired it returns everything with insurance and half without.

## Hotels

Eight places (`TravelCatalogue.Hotels`).
A city hotel is the residential building of its district, of the sizes its slot names, with the highest traffic index (ties by street name, then number) that the player neither rents nor owns: static data only, so it is the same building in every session, and a booking remembers the slot, not the address.

With the game's data as shipped: the Bobbin Hostel at Fourth Avenue 1 (Garment District), Dockside Bunks at Twenty-first Street 23 (Industry City), Hudson Court Hotel at Second Avenue 8 (Hell's Kitchen), the Battery Row at Fourth Avenue 45 (Lower Manhattan), Murray Hill Arms at Sixth Avenue 18, the Broadway Grand at Broadway 13 (Midtown), the Meridian Tower at Second Avenue 14 (Hell's Kitchen).

Seabreeze Cottages is a board by the Hamptons theater (Ocean Crest Road 1; failing that the cinema, then Seventh Avenue 5).

Every hotel's building is held from the game's own letting while it stands empty ([the game's own letting](../reference/map-places.md#the-games-own-letting-leaves-them-alone)): the residential swaps leave it as it is.
The log line "Travel: hotels:" lists what was picked.

At a hotel's door the game's own panel over a place (`GameUi.WorldPanel`, through `GameUi.DoorPanel`) names the hotel and says what is on offer: "Reception" on the interact key (off while a room is held), and "Go up to your room" on the secondary key when the room is booked there.
The mod's own door key stands aside while it is up.

Reception is a `GameUi.TravelList` (`HotelReception`): page one has an entry per room type with tonight's rate, the week's rate and how many are left; a room goes to page two (Back, an entry that steps the nights, Pay now, Leave a deposit).
The result is a notification, and a booked room is gone up to at once.

The room is a list as well (`HotelStay`): an entry per choice with its cost or effect under the name and the button off, with the reason, when it cannot be done (sleep, nap, wake-up call, shower, room service or the vending machine, minibar, laundry, rest, messages, the concierge (luxury), a beach walk and dinner in the village (cottages), extend, late checkout, check out, go out).

Sleep, nap and rest keep the game's own time skip; that hides the HUD, so the list is put away while it runs and the skip's own Cancel button is the way to get up.
What a choice did is a notification.
The player never moves: they stand at the door, held by a navigation block of the game's own.

The list is one window shared by reception, the room and a trip (`TravelDirector.Window`, a `DeskList`).
The mark that points to a hotel is the game's destination marker (`GameUi.GuideMark`).

If the game's list cannot be copied (one "Game UI:" line says so): reception is the game's dialogue panel as before, the room sleeps the night at once and puts the player outside, and a trip is played through taking it easy each day.

Log lines (with Developer diagnostics on): "Travel check (door panel): ...: PASS", "Travel check (reception list): the game's list is open: ...: PASS", "Travel check (room list): ...", "Travel check (trip list): ...", "Travel check (choice): ...".

Not checked in the game: any of the above.
The wording of the panel and the list, how the game's list looks with 20 entries of two lines, whether its tall entries (a trip's text) fit, whether Cancel closes the room list as meant, and that the marker takes the guider when no job has it.

## Holidays

At an open travel agency's door, or by phone once one has been visited (from the start in a city with no agency).
The Hamptons weekend is real: setting off books the cottage from that night and the player travels there themselves; a night slept there makes it a holiday.

The others are played in the same list: departure, a page a day (take it easy, explore, splurge; each with an event from a pool of 72 that does not repeat), a day of game time skipped after each, and a return page that reads what the businesses made from the game's accounts. The departure card of a trip checked in at a gate adds one sentence when a car of the player's stands within 150 m of them (`FlightRules.CarLeft`): the car stays where it was left and the city's parking rules go on while the player is away.

The agent's page of a trip, and the page of each day offered, ends with one sentence for each kind of promise that falls in the days away (`Holidays.PlansWarning`): the family's dated plans, the parties booked (with the money paid, which a party missed loses; called off first, part of it comes back), and the calls a client waits for after a hack at the firm's desk (left unanswered, the client's claim chance stays whole). The agent only says so; nothing is refused.

Before booking the agent says what is being left: how many businesses, what they made a day over the last week, open problems, the rent that carries on.

**Family.** With "Suitcase, insurance, a companion, trade fairs" on and family life running, the agent offers the family as one more way to travel beside each companion: the partner (while the two are together) and the children at home, a price for each head (`TravelCatalogue.TripPrice(trip, day, first, adults, children, insured, coach)`: a grown person 70% more, a child 40%, the coach seat for each head). The ticket keeps them (`TravelState.KinAdults`, `KinKids`, a comma list of names, at most three), the trip's events name the partner (or the first child), and when the trip ends the family bridge (`ITravelFamily`, wired in `LifeLinks` to `FamilyApi.HolidayFamily` and `HolidayTogether`) gives time together by family life's own rules (`Family/HolidayRules`): the partner's affection and the home's harmony as after a date, more for a longer trip, and each child's closeness, those who are still family only.
**A holiday that rests every need** ("A holiday rests every need", `holiday_rest`, off by default because free needs change the balance). A trip fills hunger and energy to the top and hygiene to full (through home life's door) as it begins, each morning (after the day the game skips) and when it ends, which for the Hamptons weekend is when the room is given up; a mood of the holiday's own (`reallife_happinessmodifier_travel_holiday`, twelve hours, enough to fill happiness, which the game sums from its moods) stands for entertainment. Stress is cleared as before and the jet lag's cost stays. Off, a day still brings three meals (hunger to 70).

Trips that leave from a gate are booked for a day and an hour: see [Flights](#flights).

Burnout: every day with a business to run or a job taken counts; after 18 a friend says so, after 24 a mild modifier (-6) stays until a holiday is taken (an afternoon's rest in a hotel room takes three days off the count).

## Flights

"Holidays leave from the airport" (`holiday_flights`, on by default). The ski trip, the Miami week, the Europe tour and the trade fair leave from the game's airport, the coast cruise from the game's harbour; the Hamptons weekend stays a drive out to the cottages. Off, or with no terminal found, or in a Going Public session that shares the clock, a trip begins where the player stands, as before (`Holidays.Gated(trip)` is the one test).

**The game's airport and harbour.** Both are scenery in the Hamptons with a taxi destination each (`Buildings.TaxiDestinationData`, `nameKey` "airport" and "harbor", district `ba:neighborhood_thehamptons`) and no interior, no door and no flights of their own. `Terminals.cs` is the one file that reads them: found once a city load behind the loading screen (`ScenePrewarm`, `SceneFinds`), by the key of the name and the district, the lowest by position if a game update adds a second; the player stands where the game's taxi puts a rider down (`GetNavMeshTargetPosition(0)` of the `EntityController` on the destination's object: the airport's `TaxiDestinationController`, the yacht club's `ViewBlockingEntity` whose own NavMeshTarget lies 22 m from the building; only with none, the navigation mesh in front of the building). Nothing found: no flight is sold and one line says so with Developer diagnostics on. The contract part is `airport_gate`.

**Booking.** After the class, insurance and who comes, the agent's page ends in the day and the hour: the days run today, tomorrow, +2, +3, +5, +7, +10 and +14 (`FlightRules.DayChoices`), a flight can be booked while its check-in still has three hours to run (`Notice`, 210 minutes), and each trip's hours are on `Trip.Departures` (ski 7, 10, 14; Miami 7, 11, 15; Europe 10, 18, 21; trade fair 7, 9, 12; cruise 11, 15). The fare is the fare of the flight's day, so a flight in the peak is dear. Before a day is picked, the agent's pitch and the ways-to-travel page quote the lowest fare of the days on offer (`LowestFare`) and say that the fare follows the day; each day's page and the Book button carry the fare taken. A flight is named by its weekday and, from the second day on, by the count (`TravelText.When`: "Saturday at 07:00, in 3 days"). The ticket then holds `FlightDay`, `FlightMinute`, `FlightMissed`, `FlightStage` and `FlightChanges` in `reallife:travel` (keys `fday`, `fmin`, `fmiss`, `fstage`, `fchg`, written after the old ones and only when not zero; an old save reads as a ticket with no flight, and an old mod skips the keys).

**On the phone.** A Planner entry "Flight: {trip}" at the terminal's door with the check-in window (the Calendar lists the Planner's travel source); the Trips contact says the flight and offers "Show me the way", which marks the terminal with the game's guider (`GuideMark`); Getaways Travel texts the player four hours before the flight (`HeadLead`, never between 23:00 and 06:00: then at 21:00 the evening before), and again as a last call an hour before if the player is not at the terminal. Each stage is sent once (`FlightRules.NextStage`: after a long skip only the latest due stage fires), with one of four variants picked by the flight itself. The guider leads to the terminal from the first message until check-in closes.

**At the terminal.** The game's panel (`DoorPanel`, kind 4 of `TravelDirector.Door.cs`) stands at the arrival point while the player is on foot within 9 m (`Terminals.Reach`): the airport's name, the flight, and the check-in's state (opens at, open until, closed). **Check in** is on the interact key and works only while check-in is open (150 minutes before the flight to 30 before: `CheckInOpens`, `CheckInCloses`). It runs `Holidays.Depart(atGate: true)`: the refusals of setting off (trips off, Going Public, a warrant, bail or court date, not secludable) and the 6 percent fall-through are the same; then the existing trip list opens at the terminal, with the departure card in the air's own words and "Wait for boarding" when the flight is later (the game's time machine takes the clock to the flight, `BoardRoutine`). A direct "Set off now" for a gated trip is refused with the way to the gate.

**The way back.** The trip ends where it began: the player has not moved, and the welcome-back line says so. The car left in the lot is where it was parked, and while the trip runs no car break-in is rolled against it (`OffscreenCrimes.OnNewHour` waits for `TravelState.Away` to clear; the mod has no other rule that fines or tows a parked car of the player's: the game's own parking round tickets an illegally parked car as it does on any day, and the bus bays only move a car to a free space nearby).

**A missed flight.** When check-in closes with nobody checked in the agent texts "left without you", the Planner entry is marked missed and the ticket is kept three more days (`MissedGraceDays`, counted from the flight). The agent's page then offers "Change the flight" (the same day and hour pages) and "Hand it back" (all back with insurance, half without). A change more than six hours ahead costs 10 percent of the fare paid (nothing with insurance), a later one or one after a miss 25 percent (10 with insurance), plus any rise in the fare between the days, never a refund of a fall; fees round to ten dollars. The message sent at the miss, the held ticket's page and the Planner name the fee before that rise and say that a dearer day adds to it; the day page and the charge carry the whole. After the grace days the ticket expires by the old rule. An old ticket with no flight is offered "Choose a flight", once, for nothing unless the flight's day has a dearer fare than the day the ticket was bought for (`Holidays.ChooseQuote`: the rise is paid as a change fee and added to what a hand-back refunds a share of). The texts that send the player to the travel agent say "Ring the travel agent" only while the agent is a phone contact (`TravelPhone.CanRing`), else "Visit a travel agency" (`TravelText.Ring`).

**Checks and tests.** `FlightChecks.cs`, flag `--flights` and in the default run: the windows (across midnight too), the timetable and the days offered, the stages and their once-only order, the fees, the expiry, the save with an old record, the source reads (the search only behind a loading screen, the clock without allocation, the option off) and the texts. Options > Tests: "Book a flight in four hours", "Clock to last call" and "Clock past check-in". Log lines with Developer diagnostics on: "Travel check (terminal)", "Travel check (flight)" and "Travel check (check-in)".

**Rivals at the airport.** A rival who is doing well now and then goes on a trip from the same terminal and is seen there on the first morning and the last evening, so the rivals do what the player does; the rules, numbers and checks are in [rivals-seen.md](rivals-seen.md) under Trips by air. They stand beside the arrival point and never in the player's way.

**Risks only a game run can show.** Whether the arrival point is a good place to stand and the panel is seen from it (`Terminals.Reach` is the one number to tune); whether the harbour can be walked to (if not, `TravelCatalogue.CruiseGate = TripGate.None` keeps the cruise's old set-off, nothing else changes); the kit's dialogue with the longer flight pages. The runway and an expansion area reached by air are not built: the game has no runway object and no second area to fly to.

## Bridges

Everything other features do for travel goes through `TravelBridges`; each is taken over with one line and handed back by setting null:

```csharp
TravelBridges.Home = new MyHome();            // ITravelHome: Freshen, Laundry, Rest, Holiday, HighStressDays, HasBed
TravelBridges.Social = new MySocial();        // ITravelSocial: Companions, TripTogether, Souvenirs, TableBooked, MissedWhileAway
TravelBridges.Justice = new MyJustice();      // ITravelJustice: MayLeaveTown, MissedWhileAway
TravelBridges.Transport = new MyTransport();  // ITravelTransport: CoachToHamptons, RideCoachToHamptons, CallCar
TravelBridges.Leisure = new MyLeisure();      // ITravelLeisure: PlayGolf, DinnerOut, DemandToday
TravelDirector.SuggestHotel("reallife_travel_suggest_locked_out");   // locked out, evicted: where the nearest bed is
```

Without them: freshening up and laundry are a small mood once a day, rest is the relaxed modifier, the one companion is the mod's Friend contact, souvenirs go to Friend and Mom (a thank-you text and a mood each), nobody is refused travel, there is no coach, and the concierge's car and the golf button are not shown.

## Wish-list for the asset pipeline

Plain shapes stand in until these ids are in `Bundles/reallife_props`; the code asks `PropLibrary` first, so no code changes when they arrive.

| id | size (w x h x d) | pivot | notes |
|---|---|---|---|
| `hotel_sign` | 0.70 x 1.90 x 0.16 | ground centre, face to +Z | pavement sign against a wall; leave a plain plate 0.60 x 0.34 centred 1.50 m up on the +Z face (0.085 m in front of the pivot plane): the hotel's name is lettered there in code. As built the plate's face is at z 0.080 with nothing in front of it, so the lettering at 0.085 is 5 mm proud and does not flicker; its box is 0.56 x 0.30, 2 cm inside the plate all round |
| `hotel_awning` | 2.40 x 0.45 x 1.40 | the middle of its wall edge, at its underside | reaches out along +Z; hung 2.75 m up on a wall measured flat; one neutral colour (four tiers share it) or light canvas |
| `luggage_cart` | 1.10 x 1.75 x 0.60 | ground centre, long side along X | brass birdcage trolley with two cases and a bag on it |
| `suitcase` | 0.45 x 0.65 x 0.25 | ground centre, handle up | hard-shell case; and a grip for `carry_bag_walk` (right hand) so it can be carried: not used by code yet |

## Not done

- The suitcase is bought and changes what trips bring home, but is never seen: no prop in the hand on the way to the cab (`HeldTool` with `carry_bag_walk` needs the modelled case and its grip).
- No postcards or photographs are saved.
- The trade fair gives a mood only (+4 for 48 h): no supplier discount or marketing boost, because no mechanism of the game's was found that could be given one safely.
- Golf in the Hamptons and a coach there exist only through the Leisure and Transport bridges.
- The Trips page is a phone contact with pages, not an app icon on the home screen.
- No flight leads to a new area and there is no runway: the game's airport has no runway object, and the game's own expansion (a JFK area, a second city) is not in this build.

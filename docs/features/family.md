# Family

## In a sentence

A partner who moves in, an engagement and a wedding, children, the wider family and the hard times, each part optional.

## Where the code is

- Folder: [`Scripts/Family`](../../Assets/Mods/RealLifeOverhaul/Scripts/Family/).
- Read first: `FamilyDirector.cs` (the one component), `FamilyState.cs` (the save), `FamilyBalance.cs` (every cost and threshold) and `FamilyBridges.cs` (what other features implement, call and may read).

| File | What it is |
| --- | --- |
| `FamilyDirector` | the one component: a tick a second; its parts `.Prompt` (the key prompt, the objective, questions), `.Sequences` (fade, time skip, the photograph, scenes), `.Tests` (the test buttons) and `.HardTimes` (the difficult moment's test button) |
| `FamilyScene`, `FamilyModifiers` | the base of a staged scene; the moods in the game's happiness registry |
| `FamilyState` | per-save state as one JSON string in modData |
| `FamilyBalance` | every cost, threshold and time scale |
| `FamilyBridges` | ISocialBridge, IHomeBridge, ITravelBridge, ILeisureBridge, ILawBridge and FamilyApi: what other features implement, call and may read |
| `Partner` | who the partner is: Social's person when its bridge is set, else the one record the default keeps |
| `FamilyCast` | the family's own three characters (seeded looks, formal or day wear) and FamilyProps (wish-list props with plain-shape stand-ins) |
| `FamilyPlaces` | the city's own buildings by kind of business (jeweller, planner, florist, hospital, school, theatre, restaurant...), the home, floor spots indoors |
| `HomeLife` | the timetable, moving in, routines, their share of the rent, chores, support, evenings out; `.AtHome` (the partner shown at home) and `.Places` (where they stand or sit, the cot and the high chair) |
| `Errands` | somewhere to be on a day (a scan, a dinner, the wedding, a school play) or to shop: marker, objective line, prompt at the door, what a miss does |
| `Courtship` | the ring at the jeweller, the answer and its odds; ProposalScene |
| `WeddingPlanner`, `WeddingDay`, `WeddingScene` | the plan (venue, size, extras, date, deposit, invitations, postponing, cold feet), the day itself, the ceremony |
| `Children` | deciding, pregnancy and adoption, the nursery, the day and the week, costs; `.Arrival` (appointments, birth, adoption), `.Growing` (milestones, school starting, birthdays), `.School` (school events, parties), `.Tests` |
| `WalkScene` | the pushchair walk |
| `Relatives` | Mom and the in-laws, the four family dinners of the game's year, next of kin |
| `HardTimes` | the difficult moments (ten questions with two answers, asked as they always were), counselling, time apart, coming home, divorce and custody |
| `HardTimesWatch` | when a difficult moment comes and which: what is going on, read once a game hour and once a game day, handed to the rules; the optional line it keeps in the save |
| `HardTimesGame` | the one place the difficult moments read the game: the money and its last seven midnights, the player's own places, the home's address, inside a business of their own |
| `HardTimesRules` | game-free (EconomyCheck, `HardTimesChecks.cs`): each cause's level, each moment's causes, the hour, the days between, how long a cause must last, the rest, the save's line |
| `HardTimesBridges` | `IHardTimesBridge`: what home life, careers, the social life, travel and the economy know of the player's days |
| `FamilyPhone` | the Family, Someone special and in-laws contacts and their calls; `.Choices` (everything that can be done from a conversation) |
| `FamilyPage` | the Family page's five pages |
| `FamilyTalk / FamilyText / FamilyCalendar` | conversations and menus, text and its fillers, what happens by the hour and the day |
| `HeldTextRules` | game-free (EconomyCheck, `FamilyHeldTextChecks.cs`): the family texts kept for the morning, how many, and how late one may still go out |
| `ChildYearRules` | game-free (EconomyCheck, `ChildYearChecks.cs`): a child's year (1 to 52 weeks of seven days), a child's age counted in whole days of it, the day of the next birthday, how long a pregnancy and an adoption take and how far apart their texts fall |
| `OutingRules`, `Outings*`, `OutingsGame` | days out with a child: `OutingRules` is game-free (EconomyCheck, `FamilyOutingChecks.cs`: who may be offered what by age, what a day out is worth inside and outside the three day gap, the hours, when a round of golf counts, the next landmark, the office day's three ways and lunch bill, who asks); `Outings` (with `.Offer`, `.Done`, `.Office` for the day at the player's office and `.Nudge` for the child's ask) is the director, an armed day out being an errand of the family's own; `OutingsGame` is the one file that reads the game (the Hamptons house, the golf round, the treat's meal) |
| `SchoolRideRules`, `SchoolRideGame` | game-free (EconomyCheck, `SchoolRideChecks.cs`): how a child gets to school (you, the private driver, the city bus), what applies when a choice cannot run, the bus fare and the closeness of each; and the one file that reads the driver contract and asks the bus network for a stop near the home (`Children.Ride.cs` is the dialog, the morning and the week) |

## How it talks to other features

- `Wiring/FamilyLinks.cs` fills in Social (the partner is Social's person), Home (care when ill, broken nights) and Law (whether the player is locked up); see [The bridges](#the-bridges-familybridges-familyapi).
- `Wiring/Wiring.HardTimesLinks.cs` fills in `HardTimesBridges.Life`: what home life, careers, the social life, travel and the economy know of the player's days, for the difficult moments.
- Travel and Leisure have no matching door, so they stay at their defaults.

A partner who moves in, an engagement and a wedding, children, the wider family, and the hard times (`Scripts/Family`).
Everything is optional: the group "Family" on the options page has a switch for the whole of it and one each for the partner being shown at home, engagement and wedding, children, relatives, and hard times (chores, arguments, separation, divorce: off, and none of them ever happen).

Nothing depends on who anybody is: the partner is whoever the player is seeing, in any pairing, and the default introduction follows the "Who you are interested in" choice (anyone / women / men), which the social life follows too.

**What family life puts on screen.** Everything is the game's own interface; the mod draws nothing of its own.
A prompt ("buy a pushchair", "talk to Sam", "go in to the scan") is the game's panel over a place (`GameUi.DoorPanel`, a `WorldPanel` with one button): over the partner when the prompt is about them (`Follow`), otherwise over the player.

The first line says what it is, the button says the verb (`reallife_family_button_*`, one for each prompt key) and the game writes the player's key after it and runs it on that key or a click.

The objective (where to be and until when, the pushchair walk, the aisle) is the headline and first line of a copy of the game's job panel at the top right (`ShiftCard`); one notification stands in if that copy cannot be made.
The place markers were already the game's own destination marker (`FamilyPlaces.Guide`) and are unchanged.

Cost: nothing per frame; the director's one-second tick (five a second in a scene) tells the panel only what changed, and the texts are rebuilt only when the prompt or the objective changes.
A fault in the button's action switches family life off for the session with one log line, as before.

If the game's panel is showing another place the prompt waits and is tried again on the next tick; there is no other fallback for a prompt, because the same errands are listed on the Family page and the objective still shows.
Log lines with diagnostics on: `Family check (prompt panel): <prompt key>: the game's own panel is up: PASS` and `Family check (objective card): ... PASS`.
None of this has been seen in the game.

State is one JSON string in the save's modData (`reallife:family`, `FamilyState`); the moods are happiness modifiers with the mod's prefix, so `Core/ModState` takes them out of the save like the rest.
A save made with the mod loads without it.
A family text written between 22:00 and 08:00, or in a time skip (`FamilyText.Message`), is kept for the morning in that state (`FamilySave.Held`, `HeldTextRules`: at most 12, the oldest let go first, each sent at most a day after it was written), so a save and quit at night keeps it: it goes out with its notice on the first day hour, at once after a load made in the day. Each player's own save holds their own; nothing of it is sent over Going Public.
What the save proper does keep is what the mod's other contacts already keep: three phone contacts (Family, Someone special, The in-laws) and transaction lines.

## What can be shown, and what is state

**Children are never shown as walking characters.** The game's people are adults: `AppearanceAgeHelper` clamps age to 18..80 and age only fades the wrinkles of the head material in (`_Fade`, 18 to 60).

There is no height or proportion value in `CharacterData` (gender, colour, strength, fatness, age, elements), no child mesh under either gender model, and the only way to make somebody small is to scale the whole rig, which gives a small adult (adult head-to-body proportions, adult face, adult clothes) and looks wrong.
So:

- a baby or toddler is a **pushchair** on a walk (the modelled prop, pushed by the player with `push_cart` on the arms over the game's own walk), a **cot** and a **high chair** standing at home (modelled; clean plain-shape stand-ins without the bundle), with the swaddled `baby_bundle` lying in the modelled cot while a child is under one (`FamilyProps.Tuck`: a piece of the cot object, pooled with it), and a **sound** now and then as a notice;
- a school-age child is a name and an age on the Family page, school reports, drawings on the fridge (messages), a school play at a real theatre and a parents' evening at a real school to go to, birthdays, and days out with the player (golf, fishing, a landmark, the pictures, a treat, a day at the office), each done by hand at the place;
- no scaled-down adult is used anywhere.

**The partner is shown** at home (while the player is in that home and the timetable says they are in) and in three scenes: the proposal, the wedding, the pushchair walk.

They stand and walk; they never sit or lie: the game's chairs are driven by its customers' behaviour trees and its beds by its own sleep activity, neither of which one of our characters can use reliably, so "asleep" and "in bed" are state and a notice.

The family's own pool is **three characters** (`FamilyCast`: the partner, and for a wedding the officiant and one guest of the family's).
A wedding borrows up to four more from the living city's pool when it has them free, as guests in the clothes they stand in.

Everybody is the living city's kind of person (`CityPerson`): moved only by the navigation agent, standing only on spots found and tested for room (`CitySpots` out of doors; `FamilyPlaces.Floor` on the home's own navigation mesh, with room to the nearest edge and a complete path from the player).

Out of doors people walk in from out of view and are taken away out of view; a wedding is set out and struck under a cut to black.
At home they are there when the player walks in, or come in at the door when it is not being looked at.

## Living together

- **Moving in** needs the two of you close enough for long enough (default bridge: affection 60 and seven days together; Social: its own "partner" stage) and a home of the player's own (a rented residential building) with floor for the household: 30 m2 for two and 15 more per child (`HomeFloor.Of`: the one home's own floor, `BuildingSizeData.squareMeters`, 54, 96, 204 or 589 m2 and a Hamptons house's whole floor, never `Building.totalSqm`, which is all the floor of the building; a flat bought in the Property app counts as large as it was sold where that is more; a home whose size the game does not give counts as big enough).
- **Timetable** by what the partner does for a living (`HomeLife.Where`): office hours for most, earlies and lates for a nurse or a paramedic, evenings for a chef, mornings for a barista.
  With Social keeping the partner, what they do is their job in People (`PersonInfo.JobKey`, `PartnerJobRules`): a job Family knows keeps its hours (a cook or a bartender a chef's evenings), the rest work office hours, each with its own day's pay; a retired partner stays at home and brings in nothing.
- **Half days** as the player prospers (`PartnerWork`, rules in `PartnerWorkRules`, its own switch "Partner cuts back at work as you prosper"): once the game's daily income has been $800 or more for seven days in a row (`IncomeRules`: the family keeps the last seven days' figures, and the worst of them counts; every step of prosperity the partner goes by wants such a week and cash in hand) and the player has $10,000 in cash at the start's prices, a partner who lives with them texts to ask to cut back, and the talk waits for the two of them at home. A yes makes their working day four hours from its start and halves their pay, so their share of the rent, and is followed by three warm texts over the next days (`PartnerGlad`: from the next day, three and six days on). The partner's words about the player's fortune (`PartnerVoice`, rules in `PartnerVoiceRules`) come between 09:00 and 21:00: none for 7 to 12 days after moving in, then 5 to 10 days apart, each a text in their thread and a notice with their name that opens their messages. An ask stays open a week, with a reminder on the fifth and sixth day; after the seventh it lapses, as a no, and while one is open nothing else is raised. It is talked over face to face at home: speaking to the partner opens it first, and their prompt says they want to talk. Warm words after a yes follow their own days; a no is asked again 30 days later; "back to full days" undoes it. Every new partner, or none, starts on full days. Off, nothing is asked and their days are full.
- **Money between them** (`PartnerWealth`, rules in `PartnerWealthRules`, its own switch "Partner reacts to your wealth"): how the partner leans comes from Social's Supportive and Envious traits, or for the default partner from their seed (about one in five each). At each new step of the player's prosperity (the daily income held all week and the cash: 200 and 2,500, 800 and 10,000, 2,500 and 50,000, 5,000 and 100,000, 20,000 and 500,000 at the start's prices; one reaction for steps skipped) they text: proud (harmony +4, affection +2), envious (harmony -5, affection -2) or simply pleased (harmony +1). From the third step (2,500 a day and 50,000) on, an envious partner's home loses 0.15 harmony a day for each step from there (half once married) and a supportive one's gains 0.1. Every new partner reacts afresh. Off, nothing happens.
- **A bigger wish** (`PartnerWish`, rules in `PartnerWishRules`, under the same switch): once the game's daily income has been $5,000 or more for seven days in a row and the player has $100,000 in cash at the start's prices, a partner who lives with the player and still works asks once, by a text, either to stop working or to retrain for the job they always wanted (which, and which job, from their seed; never the job they have). Stopping: no work and no pay, undone by "back to work" face to face at home. Retraining: 20 days at home without pay, then the new job, its timetable and its pay on full days, told by a text. While the social life keeps the partner the job they always wanted is one of People's (`PartnerJobRules.DreamKey`, by the same seeded rule), and a yes makes it their job in People too (`ISocialBridge.PartnerJob`), so People, their texts and Flare name the new job. A no is asked again 30 days later; a yes is never asked again of that partner. A new partner starts afresh. While they earn nothing (stopped, or retired in People) the player can ask them face to face at home to chip in for the rent: with harmony at 60 or more they put a quarter of a week's pay at their old job towards it each week for four weeks; otherwise they would rather not (harmony -3), and the player can ask again 14 days later.
- **Expectations** (`PartnerExpect`, rules in `PartnerExpectRules`, its own switch "Partner expects more as you prosper"): at three levels of the daily income held all week and the cash ($2,000 and $25,000, $5,000 and $100,000, $20,000 and $500,000 at the start's prices; `IncomeRules`) a partner who lives with the player expects a home of 60, 100 and 160 square metres and an evening out at least every 14, 10 and 7 days. Each is said once by a text at a new level, through the partner's voice: one a day at the most (`PartnerVoice`), the asks for a car and an allowance with a notice that opens that talk. A home too small loses 0.4 harmony a day after 10 days' grace, and finding one big enough gives +5 and a thank you; evenings out further apart than expected lose 0.3 a day (counted from the move in if there has been none). A home whose size the game does not give is never too small. They also expect a weekly allowance of $200, $1,000 and $2,500 at the three levels: it is typed in the game's text box from a family conversation (any amount to $10,000 a week, rounded to tens; their ask for one, talked over face to face, opens it too), paid each week and booked under the budget's other costs, and gives +1.5 harmony a week when it is what they expect and -2 when it falls short (said once at each new level). From the first level they want a car of their own (met once one is theirs: `PartnerCar.Has`) and from the second a second home (at least two homes of the player's): each is asked for once by a text, going without loses 0.3 harmony a day after 14 days' grace, and having it gives +5 and a thank you. A new partner starts afresh. Off, nothing is expected and no allowance is paid.
  Meeting a wish also brings them closer (affection +2 for a home, +2 for a car, +3 for a second home; +0.5 a week for an allowance that is enough, +1 when it is half as much again). The allowance they expect follows how they are with money (Social's traits: envious 150 %, careful 70 %, generous 80 %; the default partner by their seed), half again when they earn nothing or a quarter more on half days, a quarter more once married (and a shortfall then costs half as much), and $100 a week more for each child at home unless a nursery or a nanny is already paid for. The car (`PartnerCar`) is really handed over: talked over face to face at home (their ask for one opens it first), they ask for the player's dearest car not being driven, once another, and with none to spare a new one at the game's price, from the cars on sale, dearer the richer the player is. A car handed over stays in the save (the player's on paper, so a save without the mod keeps it) but is kept out of the city as a car out on hire is (at once after a load too; one bought for them is saved at the door of the building the player bought it in, never at an interior's coordinates), and insurance, registration, credit, licences, roadside help and the custom shop leave it alone (`PartnerCar.Is`); asked back, it costs 5 harmony and 3 affection, it is left at the nearest free repair bay as the game's tow would (made again from its save entry, since a car of theirs has no object in the city; one bought for them comes back as the model they asked for), and they do not ask again for 30 days. While it is theirs it has no parking state (`ParkingState.NotAvailable`): the game bills every saved car by its parking state each hour whether or not it is in the city, so the player is never billed for it. With the switch off it is the player's again at once (`PartnerCar.Release`): in the city where a load made it, or else left at the nearest free repair bay as when it is asked back, with a notice; in a Going Public session, or with no bay free, it waits for the next game hour. Not in a Going Public session: no car is wished for or offered there, and an ask for one still open is dropped.
  An evening out of their own about one day in five.
- **With the social life** the partner is one of People's: the Family contact is made all the same (`FamilyPhone.Setup`, whatever the home life options), because the walk, a proposal away from home and a wedding in the open air are asked for out of doors, where only the phone is at hand. There are more ways in at home. Talking to the partner at home has the whole list; the **Family** button in the home fridge's panel (`HomeFridgeButton`, `FamilyPhone.Board`) opens the family's page and the list without the partner, leaving out what needs them in the room; the partner's own People call has **Family matters** (`FamilyPhone.CallMatters`): making the home the player stands in theirs, counselling, time apart (call, come home, part or divorce) and the in-laws (Mom's, their favour). "Ask them to move in" in the partner's People call moves them in through family life (`FamilyPhone.MoveInFromPeople`, `HomeLife.MoveIn`: the home, its room, the rent share), and People's marks follow. Standing in another home of the player's, rented or owned, the partner's messages in People have a **Make this our new home** button (`FamilySms`): the player's text, then theirs, and it is the family home if it has room. The button's click is the mod's, so it is taken off before every save and put back five seconds after; a save never has it. A save from before that was without the Family contact gets it on its next load, with its welcome text; one that has it keeps its thread.
- **One day for People's partner** (`HomeLife.Where`, rules in `PartnerJobRules.Asleep`/`Work`): while the social life keeps the partner, the family's day is People's. They sleep by People's hours (a night owl from 02:00 to 10:00, anyone else from 23:00 to 08:00) and work on weekdays through the longer busy stretch around the hours People has them free (free 17 to 23: 8 to 17; a night owl free 11 to 18: 18 to 02), cut to four hours on half days and gone once they stop, retire or study. People asks the family back whether they are free (`SocialPerson.FreeOf`), so a call, a text or a plan never finds them asleep or at work when the family has them at home, or the other way round. Without the social life the family's own trades keep their hours.
  Asleep 23:00 to 06:00.
  At home for three days after a child arrives.
  Short days if they are the one looking after small children.
- **At home**: they stand by what the game calls a cooker, fridge, coffee machine (a cup held, a sip now and then), a sofa, television, armchair or bookshelf (reading the paper, or watching), and clear floor up to four places in all (`FloorAtLeast`); every minute or so they walk to another of those places, and where they cannot (one place only, the way blocked, the player close by) they do something else where they are: the paper, a nod at the screen, a cup, the baby. At night they lie in the home's bed by the game's own `LayOnBed` (`CityPerson.Lie`, `LieDown`): walked there at bedtime, or put there when the player comes in at night; in a bed 1.3 m wide or more beside its sleeping place, so the player can lie down too, and from a bed for one they make way while the player is in it; in the morning they get up (`WakeUp`). Coming home while the player is in, they come in at the door the player used when it is not looked at, or else at one of their places out of sight a few steps off (`ComeIn`). On coming in the player finds them at any place out of the doorway's way, not always the same one, and on a seat if it is beside one.

  With a baby under a year old they hold it (`hold_baby`) at some of them, and a place beside the cot, where they rock it (`rock_cot`), is one of the places.
  Up to two of the places are beside something to sit on, and there they sit down (see [Sitting](#sitting-peopleseatingcs-the-partner-at-home-a-bench-on-a-walk)).

  They wave and greet the player at the door (lines by the hour and by how the player is), and within reach, facing them, the interaction key opens a conversation: both stand, face each other and animate (`talk_a` / `talk_b`).

- **Conversation**: a chat about what has really happened (the player ill, a shift worked today and what it paid, the baby, rain, a low mood, the wedding or the birth being days away), cooking together and an evening in front of the television, an evening out.
  With People on, the chat face to face at home is People's own (`SocialFaceChat`, through `ISocialBridge.ChatInPerson`): its topics and two answers, worth what a chat face to face is, two topics, then the rest of the conversation.
  Cooking together goes to Home's cooking (`IHomeBridge.CookTogether`, `CookingTogether`): once the conversation is over the cooking list opens on what the home's fridges hold and the leftovers, the player cooks the dish at the cooker with the cooking's animation while the partner stands in the kitchen, a portion that would be put by is the partner's, and the evening counts when it is served; a list closed without a dish, or a dish refused, counts nothing and it can be asked again. Without Home: a few lines, a meal and a mood.
  Watching together sends the partner to the seat nearest the television (`WatchSeat`), beside the player if they are on it: they wait there up to 60 game minutes (`WaitMinutes`; then a text and 2 harmony off), and once the player sits down within 2.6 m the evening counts and lasts 90 game minutes (`WatchMinutes`).
- **Money**: every evening at 18:00 their share comes in as its own income line: the smaller of half the day's rent and 35 % of their day's pay, never more than 600 (in a home with no rent: a fifth of their pay, at most 60).
  Halved while they work short days for the children.
- **Chores** (`Chores`, `ChoreRules`): asked only when it is really so (fewer than 4 units of food in the fridges and portions put by, tidiness under 40, the player's hygiene under 25, face to face only, or a car's own dirt over 0.6), at most one at a time and two days apart, with Friction on. Both at home, the partner comes over and opens the talk with it (yes, or not now: -1); asked while apart, or left unanswered three hours, it comes as a text, as agreed. It counts once it has really changed (8 units of food, tidiness 70, hygiene 70, the car's dirt 0.15) by its day (a shower that day, the rest the day after next): +4 and thanks; not done: a text and -2. **neglect** (four days with not a word and the home cools, with a text every third day; while Social supplies the partner, its calls, texts, outings and meetings with them count as a word too, through the bridge's `PersonInfo.LastContactDay` and `TalkRules.LastTalked`), **broken promises** (standing them up, missing an appointment), and **arrests** (`FamilyApi.PlayerArrested`, told by `Wiring.Arrests.FamilyHears` once as it happens; only with a partner) all move "harmony", the one figure for how things are at home (0..100, shown on the Family page in words).
- **Support**: ill and at home in the evening, with the partner there (shown in the home, where they are shown at all), they look after the player (Home bridge; default eight hours off the illness and a mood); after a bad day (happiness under 35) they say something that helps.
- **Evenings out**: Leisure bridge, else Social's outing, else dinner at the nearest real restaurant: the game's destination marker, a key prompt at its door, the bill (90), two hours skipped, and a line.
  Not turning up is noticed.

## Sitting (`People/Seating.cs`): the partner at home, a bench on a walk

**What the game has to sit on, and how it seats its own people.** Looked for in the decompiled game:

- every chair, armchair, sofa, stool and indoor bench a player can place is a `Controllers.SeatController` (an `ItemController`), with one or more sitting positions (`SittingPosition`: one that is free, or null) and its own record of which are taken (`Occupied`, `OnSittingChanged`);
- the city's street benches are `OutsideBenchController`, each with `sittingPosition` (the player's) and `aiSittingPosition` (where the game itself seats a pedestrian while the bench is near, `_npc`);
- a person is seated by `ThirdPersonCharacter.SitOnChair(seat)` (the game's own sitting pose, the navigation agent off, the body on the seat's position and turned as it is, the seat told it is taken) and taken off it by `ThirdPersonCharacter.Reset()`.
  Its customers, its employees and the player in its own activities all go through those two.
- beds are the game's sleep activity's and are not seats: nobody of the mod's lies down.

So nobody of the mod's is posed on a seat by the mod.
`Seating` uses the game's two calls, and adds what they leave open: where the person stood (they stand up there, on the mesh, and not wherever the agent lands), and what "free" is.

```csharp
bool   CityPerson.Sit(Transform seat)     // anybody from a cast: the family's partner, a companion, a city person
void   CityPerson.Rise()                  // safe at any time; also done by WalkTo, Work, Reset and Surrender
bool   CityPerson.Seated
Seating.IsSeat(item)                      // an ItemController that is a SeatController
Seating.Free(item)                        // a sitting position of it with nobody on ANY of its places, or null
Seating.InReach(from, seat)               // within 2.4 m: near enough to sit down without being seen to jump
Seating.Bench(near, within)               // the nearest OutsideBenchController (one physics query: on a slow timer only)
Seating.SecondPlaceFree(bench)            // its pedestrian's place is empty (the game's own field, read when asked)
new PlayerSeat().Sit(player, seat) / .Stand() / .Seated   // the player, held by the game's own RestActivity blocker
```

Rules kept: a whole-body clip is never played on somebody seated (`CityPerson.Work` stands them up first), nobody walks off a seat with the agent off (`WalkTo` stands them up first), and a person given back to a pool or knocked down is stood up first (`Reset`, `Surrender`), so every existing way out of every scene already gets people off seats.

**The partner at home** (`HomeLife`).
`Scan` makes up to three of the partner's ten places "beside a seat" (`MaxSeats`, `MaxSpots`): any `SeatController` in the home with a clear piece of floor by it that is not in the doorway (`Usable`: 1.2 m from the entry, 0.9 m from the other places, within 2.5 m of the seat, on the same mesh).

When they have walked to such a place (`Settle`) they sit down if `Seating.Beside` gives a free position by the game's own rule for joining somebody on a seat (`SeatController.CanSit`: the other end of a sofa the player is on) within reach, for 70 to 160 seconds (`Mode.Sitting`); otherwise they stand there as in the living room.

They get up (`GetUp`: back where they stood) when that time is over and the player is not right beside them, when it is time to leave or to go to bed, when the seat is switched off or taken away, when a scene takes them over (`Hand`), and when the player presses Talk: the panel is offered over them seated, and they stand up to talk.

While seated they have the game's sitting pose and nothing in their hands.

**A bench on a walk** (`OutingScene`).
On a walk, every second and a half while both are on foot and within 6 m of each other, `Seating.Bench` looks 4.5 m round the player for a street bench; with one in reach the game's panel offers "Sit down" (`reallife_social_button_sit`), once a walk.

On the button: the player is seated on the bench's own place (`PlayerSeat`); the companion on its second place if the game has no pedestrian there and it is in reach, otherwise they stand by, facing; the bench's `spawnPedestrians` is switched off meanwhile and put back, so the game seats nobody on top of them.

After four seconds the companion says something and the panel offers "Get up"; after 90 seconds they get up by themselves.
A rest counts as 40 m of the walk's 160.
They are got up at once by anything that wants the player (`Wiring.Scenes.PlayerHeld`: an arrest, a panel of the mod's; the hospital), when the scene is cut (a time skip, a door) and when it ends in any way (`LeaveBench` in `Cut` and `End`).

Outings that go indoors are as they were: the door, the fade, the time passing.
Nobody sits at a table, and the Guide says so.

Cost: nothing per frame.
The home is scanned once on entering, as before; the partner's tick is the family's once-a-second one; the bench query is one `OverlapSphereNonAlloc` every 1.5 s of a walk and nothing otherwise.

Log lines with diagnostics on: `People check (seat): this home has N place(s) to sit among M ...`, `... the partner sat down on <item>, 0.00 m from where they stood, for N s: PASS`, `... the partner stays standing by <item> (in use, or out of reach)`, `... the partner got up after N s (<why>): PASS`, `... a street bench is N m from the player on a walk: sitting down is offered`, `... the player sat down on a street bench; the companion sat down beside them`, `... up from the street bench (<why>): the player is free to walk: PASS`.

Not checked in the game: any of it.
To look at first: that one of the mod's characters takes the game's sitting pose at all (they are the game's own character type, but from the mod's pool) and sits at the right height on each kind of seat.
That the player seated outside the game's own activity keeps the camera and can click the panel's button.
That standing up puts both back on the pavement.

Whether the game's bench panel ("rest") still opens on a click while the player sits there through the mod.
A screenshot of the partner on a sofa and one of the two on a bench settle the look.

## Engagement and wedding

- **The ring** is bought inside a real jeweller (`ba:businesstype_jewelrystore`): a key prompt opens the counter conversation with four rings (1,200 / 4,500 / 12,000 / 30,000).
- **The proposal** is wherever the player chooses: "ask them to come" from the Family contact brings the partner walking in from out of view to the player; at home they are already there.

  The player goes down on one knee when they choose to: `propose_kneel_down` once (2.8 s, held on its last pose), then the `propose_kneel` loop the moment that is over (`JobBody.Chain`, stepped by the director's tick of the body), with `ring_box` open on the right palm at the clips' grip from the first frame.
  The question is asked when the box has come up (the clip's `present` mark).

  After the answer they get up with `propose_kneel_up`, the box still in the hand, and it is put away when they stand.

  (A bundle without the way down fades into the loop from standing; one without the loop uses the mod's `kneel_work`, empty-handed.) The partner steps round to 1.25 m in front of them first (where the clips look for a face) and has stopped before the knee goes down, so the two face each other; their answer is `propose_react_yes` or `propose_react_unsure`.

  The answer is theirs: base odds from how close the two are and how things are at home, plus the ring (up to +0.22), plus the moment: an evening +0.08, a weekend +0.04, a dry sky out of doors +0.04 (rain -0.08), the end of a night out the same day +0.10, the player dressed in clothes the game calls formal +0.05, the small hours -0.15, an argument in the last two days -0.20.

  Too soon (under 14 days, or not close enough) is always "not yet".
  A "not yet" says what would have helped and costs nothing but a week before asking again.

- **Planning** at a real event planning agency's counter (they add 15 %, send the invitations and order the flowers) or by the two of you from the phone (the invitations are then yours to send from the Family contact, the flowers yours to order inside a real florist).

  Venue: a registry wedding at the city offices (the tax office stands in for a town hall, which the city does not have) 500, an open-air wedding on the spot where the player stands when they choose it 1,500, a restaurant 6,000, a theatre 12,000.
  Size: simple x1, classic x1.8, grand x3.2.
  Flowers 800, music 1,200, catering 85 a guest.
  A day 7, 14 or 21 days ahead (`FamilyBalance.WeddingLead`; nearer when the option "Days a stage of a relationship takes, at most" is under 21: 1, 2 and 3 days at one day).

  A quarter is paid as a deposit, the rest on the day.

- **Guests**: Social's close people, or by default Mom, the old friend (Alex) and the in-laws, plus a crowd by the size (4 / 14 / 30).
  Without invitations only the family comes.
- **Outfits**: the partner, the officiant and the family's guest wear what the game tags Formal (their own face and hair, from the same seed as every day).
  The mod's wardrobe (`Character/CharacterCatalogue`) has no formal wear yet; the player wears what they choose, and being dressed formally counts at the proposal.
- **The day** (11:00 to 20:00): the destination marker, and at the venue a key prompt.

  Under a cut to black the ceremony is set out on the pavement outside the venue's doors (every place tested for room; if the essentials do not fit it says so, and after two such failures the next press holds a small ceremony told rather than shown): officiant at the front, guests in rows, and by what was paid for an arch (classic and up), flower stands (flowers), a runner down the aisle (grand).

  The partner walks up the aisle; so does the player.

  Vows with a choice of two, their vow, then the rings: `ring_present` on the player and `ring_receive` on the partner, started together.
  They are made for a pair facing 1.10 m apart, so during the officiant's welcome the partner takes the step that makes it so (`CityPerson.StepTo`); if the two do not end 0.98 to 1.22 m apart the player's half plays alone, as before.

  Then the pronouncement, and applause: the officiant and the family's guest clap, the borrowed guests clap and `cheer_loop` by turns, each starting a little later than the last, and the partner plays `cheer`.
  A photograph follows (the HUD hidden for two frames; saved under `RealLifeOverhaul_shots` in the game's data folder).

  The first dance is `slow_dance_a` on the player and `slow_dance_b` on the partner, 0.45 m apart and facing, started together for 8 s; the partner takes the step in, and the pair is played only if the gap really reached is within 0.10 m of that, else it is left out.
  Then the screen goes dark for the reception (four hours) and everybody is taken away unseen.

  Then the bill is settled, the gifts counted (about 140 a guest times the root of the size), and the story of the party told.

- **Married**: a lasting mood (+10, renewed daily while home is not unhappy), next of kin, and the offer of a honeymoon: Travel bridge, else three days skipped (a day at a time) for 2,500 and a four-day mood.

  Put off, it stays in the Family contact's "Things to do" until it is taken or `HoneymoonWindowDays` (60) days after the wedding (`HoneymoonOpen`); `HoneymoonTaken` is set when it is paid for and given back if the trip is called off, and is cleared by the next wedding.
  A save from before the flag counts as taken if its memories hold the trip.

- **No dead ends**: the day can be put back a week (10 %), called off (the deposit is kept; still engaged), the engagement broken off (still together, badly hurt).
  A missed day moves itself three days once and is forgiven; missed twice, the booking is lost.
  Cold feet the night before: the player's own (talk it through, or sleep on it) or theirs (reassure them at the venue, or give them a week at no charge).

  Walking away mid-ceremony strikes the set under a cut; the day can be begun again while it lasts.

- A kind of place the city does not have at the time (its businesses change hands) never blocks anything: rings and flowers are then ordered by telephone from the Family contact, an appointment whose building cannot be found is kept from home, and a wedding whose venue has gone is held wherever the player stands.
- The casino boat is not offered as a venue: boarding it is a sequence of the game's own with its own time skip, and nothing of ours can be set out on it.

## Children

- **Deciding** is a talk at home: both must want it.
  The partner may not be sure (about one in five); they need time, not persuading, and have come round by a second talk ten days later in a happy home.
  Then: a baby (carried by either of you: it is asked) or adoption (a baby, a toddler, or a child of school age).
- **Pregnancy**: three quarters of a child's year (21 days at the default scale, 273 at 52 weeks), six days at the least.
  The partner's texts about it come every four days at the default scale and further apart in step with a longer year (`ChildYearRules.TextGap`), so a pregnancy has about five at any year of four weeks or more (a text every four days would have made 68 at 52 weeks).
  A scan at a fifth and at half way (120 each), a birth class at three quarters, each an appointment at a real hospital or clinic with the marker, a prompt and an hour or two skipped.

  **The nursery**: a cot (450, inside a furniture store), a pushchair (380, a gift or clothing shop), supplies (220, a supermarket), each a prompt inside a real shop of that kind.
  **The birth** (1,800): "it is time", seven hours to reach the hospital, a long night there, then a name (as many second thoughts as wanted).

  Missed, the child is born all the same and the player is told to come home; if the player is the one carrying, it cannot be missed.

- **Adoption**: papers filed in person (1,500; a law firm, else the tax office), a home visit a third of the way through (be at home that day), the call, the day to meet.
  The wait is three fifths of a child's year (17 days at the default scale, 218 at 52 weeks), six days at the least, and its texts are spaced as a pregnancy's are.
  A missed day is simply moved.
- **Then**: three days at home (a mood, and the partner there all day).
  Broken nights for the first half year unless there is a nanny, every other night when the partner lives in (Home bridge; default a mood).
  Who looks after children under five: you (energy every day, closest to them), the partner (short days, half their share of the rent), a nursery (900 a month a child), a nanny (2,200 a month).

  Check-ups at a quarter, one, two and four years (80); pushchair walks until three.
  Milestones kept as dated memories (first smile, sat up, first word, first steps, first sentence, out of the pushchair, first day at school, lost tooth, rode a bike, ten, thirteen, a first job).
  School from five: public (free) or private (1,500 a month, better reports).
  The school run some weekday mornings for whoever wants it, or the private driver or the city bus for the child the player hands it to (see **How the children get to school** below).

  A report every third of a year.
  Drawings on the fridge between three and nine.
  A school play a year from six to eleven and a parents' evening a year, both to attend.
  Birthdays (cake at home, a party at home for 150, or at a restaurant for 600) with a present from Grandma.
  Pocket money from six (0 / 10 / 25 / 50 a week).

  A college fund (500 a time; 40,000 pays for all of it); grown up at eighteen.
  Monthly figures are charged a quarter each week.
  Up to three children.

- **How the children get to school** (`SchoolRideRules`, `Children.Ride.cs`, `SchoolRideGame`; the option **How the children get to school**, `family_school_ride`, on by default, in the family section).
  From the Family contact, each child at school and under eighteen has a line "How does {child} get to school? Just now: ..." with a **Change** button: the offers come in turn (you, your private driver, the city bus) in the same shape as the care of the under-fives, each saying what it needs and costs, and **Choose this** or **Something else**. A choice that cannot run says why and does not choose: no paid driver contract, too young for the bus, the city buses switched off in the options, the stops not laid out yet (`SchoolRideGame.Pending`: ask again in a minute) or no stop near the home (`SchoolRideRules.BusRefusalKey` picks the words; only the last tells the player to move closer, and a home in the Hamptons, where the bus network has no stop, has a word of its own).
  - **You**: as the school run always was. On a weekday between 7 and 9, once a day, a roll at 35 percent (`SchoolRideRules.YouChance`) gives the first child under twelve who goes this way an errand to the school (the campus gate for a child at Birchwood); done, they are 3 closer and the mood lifts. Missing it costs nothing. From twelve (`SchoolRideRules.YouRunsUntil`, `GoesAlone`) a child goes in alone and no run is ever asked, so choosing you brings them no closer: the offer, the Family page, the fall back words and the Guide say so, and only the driver or the bus keeps an older child closer.
  - **Driver**: needs the player's private driver contract (`PrivateDriverHelpers.GetActiveContract`, read only in `SchoolRideGame`) with its last fee paid (`activePrivateDriverContractUnpaid` false). Nothing extra to pay: the game already charges the contract each day. No errand for that child; they are 0.4 closer for each school morning. The driver's car is not summoned: the game's private driver path finder is capped and allocates, and nobody rides it.
  - **Bus**: from nine years old (`SchoolRideRules.BusFrom`) and only with a stop of the city bus network within 350 metres of the home door (`FamilyBridges.BusStopWithin`, given by `Wiring/FamilyLinks.cs` from `TransitMap.Nearest`, nothing when the buses option is off; while the stops are still being laid out after a load it answers `SchoolRideRules.UnknownMetres`, which is never kept, and the answer for the day is forgotten when a save is loaded or left, when the buses are switched and when the home changes). The fare is `Prices.At(3)` a school day for five days a week (`FamilyBalance.BusFarePerDay`), added to the school figure of the weekly bill (`Children.WeekCharges`, `RideFare`, at the parent's share) under the school transaction; 0.2 closer for each school morning. No errand. For a child whose costs the parent shares the offer says the player pays a share of the day's fare, and the button shows the week at that share.
  - A choice that cannot run on a morning falls back to the player's own run for that morning (`SchoolRideRules.Effective`); the stored choice stays. The Family contact says so at most once a week (`FamilySave.LastRideTold`), in one of four lines for the driver or the bus. Once a week with the bill the contact says how the week went, one word for the driver and one for the bus, each naming every child who went that way: "all week" in one of four lines when each of them was taken every school morning of it (`ChildRecord.RideKept`, counted by the morning's pass, zero again each week and when the choice is changed), else a line about part of the week. The bus word and the dialog's week figure are the bill's own: every bus child at the parent's share (`Children.ShareOf`).
  - The Family page's row for each child has a second line saying how they get to school, or that it cannot run just now.
  - A week by closeness: about 5.25 by your own run (35 percent of five mornings at 3), 2 by the driver and 1 by the bus, so taking them yourself stays the best for the child and the others buy back time.
  - Save: `ChildRecord.Ride` (0 you, 1 driver, 2 bus) and, after the day-out fields, `ChildRecord.RideKept` (the week's mornings the choice ran) are fields of a child's record and `FamilySave.LastRideTold` the last of the family's, under the same `reallife:family` key and version; an older save loads with 0, the player's own run. A figure outside 0 to 2 reads as the player's own run.
  - The option off: every child is on the player's own run, exactly the old morning (one roll, the first child under twelve), no row, no line, no fare; the stored choices are kept, not erased.
  - Not built: a yellow school bus with a route of its own (the game has no child models and the mod's buses are the game's `TransitBus`; the city bus does the job), and any scene at the stop: nobody is seen waiting at the child's stop and no pupil boards a bus. The bus is a choice, a fare and a little closeness, nothing more.
  - Going Public: the household, the contract and the fares are the player's own machine's; nothing is sent and nobody else's contract or vehicle is touched. Self-check lines: `Family check (school ride): ...` with Developer diagnostics on, for the stop's distance and for each fall back.
  - Tests: *School run: hand the oldest child to the driver* (needs a paid contract), *School run: run a school morning now*, *School run: the driver lapses* (the contract read as not running for one morning).
- **Days out with the children** (`OutingRules`, `Outings.cs`, `Outings.Offer.cs`, `Outings.Done.cs`, `OutingsGame`, `Wiring/Wiring.FamilyOutingLinks.cs`; the option **Days out with the children**, `family_outings`, on by default, a sub-option of Children).
  From the Family contact each child of three or over at home has a line "{child} would like a day out with you" and a **Plan a day out** button. The pages that follow are the kinds that child's age and the city allow, one at a time with **Something else** for the next (a full turn later the landmark is the next nearest), each saying where, what it costs and what the player does; **Plan it** arms it. The first page moves on by one with every day out, so it is not always golf.
  - Armed, a day out is an errand of the family's own (`Errands`, a `Quiet` spec: the objective under the top bar, the game's marker, the Family page's coming up and the Planner show it, and no key prompt). At most one is armed at a time. It is refused when its day, or the day its window opens on (tomorrow when armed in the evening), is a weekend with the other parent (`OutingRules.WindowAway`, `OutingRules.WithOtherParent`). A day out at a point carries its place on the errand (`Errand.X/Y/Z` and the text key `Tag` of its name) and the marker goes to the point.
  - Golf (8 and over, `out_golf`): at the golf course (Leisure's `golf_course` landmark), only for a player who rents or owns a Hamptons house (`Building.IsHamptonsHouse`, size t, read in `OutingsGame.HamptonsHouse`, the player's own buildings only; it is the test of the game's own way to the course, the exit zones of the golf clubhouse at 1 Hamptons Turnpike, `OwnsAHamptonsHouseExitCondition`, and not the private fence's flag, which only eight of the sixteen houses a player can hold carry); without one golf is not a page of the offer at all (`Outings.Pages`; the Guide says why, and the refusal text stays at the point a plan is armed in case the house was given up meanwhile). The player drives to the course, clicks a free station and presses the game's own "Play golf" or "Pass the time". `Outings.Tick` watches the round, once a second only while a golf day out is armed (`GolfPlatformController.PlayingInstance` for the aiming round, the player's activity being a `GolfActivity` for the pass the time): it counts when it has run 30 real seconds (aiming) or 30 game minutes (pass the time) (`OutingRules.GolfCounts`) and is credited when it ends. The game charges its own fee.
  - Fishing (6 and over, `out_fish`): the nearest waterside landmark, then Leisure's own five casts; credited by `Activities.Finished` for Fishing when it was played out. A landmark (3 and over, `out_sights`): the nearest landmark 120 m or more away that the player has not yet seen (Leisure offers no selfie at a seen one) and is no golf course, hospital or casino pier; credited by `Activities.Finished` for Sightseeing. The pictures (4 and over, `out_film`): the nearest cinema (else a theatre), a seat for 45 game minutes or more; credited by the new `Activities.Watched` (the business, the film's stars and the minutes) raised where Leisure gives its verdict. A treat (3 and over, `out_treat`): the nearest restaurant or coffee shop, a key at the door, a fade and an hour, the player fed to 80 at the least, two heads at `Prices.At(14)` each (28 at the start's prices) under the day out's own transaction (`reallife_transaction_family_outing`, as is the office lunch), counted in the Family page's budget as everything else (`FamilyState.MoneyOut`).
  - What it is worth (`OutingRules.FullGain`, `Worth`): golf 7, fishing 6, a landmark 4, the pictures 5 (6 for a great film), a treat 4 points of closeness, and the Joy mood, when the child's last day out (`ChildRecord.LastOuting`) was three days ago or more or never. Inside the three days a third of it, never under 1, and no mood. A day out that ran out of its window (today to 22:00, golf to 20:00; armed from 19:00, golf from 16:00, tomorrow from 09:00) costs nothing: it is let go and no closeness is taken off. The first of each kind with a child is a memory (`OutingKinds`, one bit a kind), and the notice names the child and the points. Every kind has three lines for a whole gain and one for a third.
  - The Family page counts each child's days out (`ChildRecord.Outings`) and when the last was. The menu also has **Call it off** while one is armed, and a pointer line to the travel agent for a family trip (the trip itself is the travel agent's, built in 1.0.26).
  - The places come from Wiring through `FamilyBridges.Outings` (`IOutingsBridge`: `Place`, `Allowed`, `GolfFee`), from Leisure's landmarks, which are found behind the loading screen; a kind whose Leisure option is off, or whose place the city lacks, is not offered. `Wiring.FamilyOutingLinks` subscribes `Activities.Finished` and `Activities.Watched` once with delegates it keeps, and takes them off again. The golf fee is read once when the landmark is found (`LeisureVenues.GolfFee`).
  - Save: `ChildRecord.LastOuting`, `Outings`, `OutingKinds`, `Visits`, `FamilySave.OutingNudgeDay` and `Errand.X`, `Y`, `Z`, `Tag` are the last fields of their records under `reallife:family`, version 1; an older save reads 0 and none. The option off: no menu line, an armed day out is dropped at the next tick, Leisure's endings are ignored, no page line.
  - NPC side: none. The city's households already go to the same restaurants, cinemas and courts by the economy's rules, and the game's own NPC golfers stand at the course's stations; a child's closeness and a day out are the player's own and the mod's NPCs have no children records. Going Public: every figure is a function of the day and the child's record, nothing is sent, and only the player's own buildings count for the Hamptons house.
  - **A day at the office** (a desk session: `Outings.Office.cs`, `Wiring/Wiring.FamilyVisitLinks.cs`, `OutingRules.Office*`; the session kind `family_visit`, needs **Desk sessions**). In one of the player's own offices (the five tech firm types, a web agency, a graphic designer, a headquarters, a law firm; the game's marketing and recruitment agencies are special services the player can neither found nor rent, so they are not listed). With no desk there (a new firm holds none: buy a computer workstation with its chair and keep it off the rota) the first visit says so once, in the same warning the other kinds give the owner's desk lists **A day at the office with the children**: click the desk, choose **Show them round** (45 game minutes in all, +6), **Lunch with the team** (75 minutes, +8, lunch paid at `Prices.At(14)` a head for each child and the player, through the day out's own transaction, counted in the Family page's budget; the panel's lines say "up to" the points and that a third comes inside three days of a day out, and that lunch is paid when you begin) or **Let them sit at your desk** (30 minutes, +4), and sit the minutes with the game's own skip and fast forward. Every child at home of five or over (not with the other parent, not grown) comes and is credited, each by the same gap rule as the other days out (a third inside three days, no mood), counted as a day out on the Family page; the first office day of each is a memory. It is once a day (`EveryDays = 1`). It is a *quiet* kind (`SessionDef.Quiet`): no manager holds it, no desk is marked for it and nobody is reminded of it, so the desks behave as before for every other kind. The panel's page names the children and says why when it cannot be held (family life or the option off, no child old enough at home, the children with the other parent this weekend); a lunch the player cannot pay for is refused when **Begin** is pressed, before any time is sat (`SessionDef.Refuses`, `Outings.OfficeCannotPay`), and again at the end of the sitting should the money have gone meanwhile, when the day stays free. The kind is on the sessions' list only while family life and **Days out with the children** run (`FamilyBridges.OfficeVisit`, told by the family director's one-second tick, taken off when they stop), so with the option off no desk offers it.
  - **The ask** (`Outings.Nudge.cs`): once a week at most, a child of three or over who is not close (closeness under 55) and has had no day out for eight days or more (or ever) tells the Family thread, in one of five lines picked by the day and the child, that they have been asking when the player is free. Never for a child who has a day out armed, on a weekend with the other parent, or with the option off. The day is kept in `FamilySave.OutingNudgeDay`.
  - **First job**: a child who has been to the player's office twice or more (`ChildRecord.Visits`) has their sixteenth birthday's milestone told as a summer job at the player's office (`reallife_family_memory_first_job_office`) instead of a first weekend job. Nothing else changes.
  - Tests: *Days out: plan the next one now* (the next kind in turn that the city has a place for, ignoring age, the Hamptons house and the hour), *Days out: complete the planned one now* and *Days out: hold the day at the office here now* (inside one of your offices with its desk, makes the office day due for the visit and opens its panel; elsewhere the nearest office is marked, and a notice says why when it cannot). Self-check lines: `Family check (outing): ...` and `Family check (golf): ...` with Developer diagnostics on.
- **A pushchair walk** (from the Family contact, out of doors): 220 m wherever the player likes, the pushchair in front of them, the partner alongside when they are home and free; small sights on the way; the key ends it early (half way counts).
  Good for the mood, the child and the two of you.
- **Time scale**: one year of a child's age per four in-game weeks by default (the option "Weeks per year of a child's age": 1 to 52 weeks of seven days).
  52 weeks is 364 days, the most whole weeks inside the longest year the game allows (365), so a child's year can be as long as a long game year: every game year of 60 to 365 days that divides by 28 (by 7 for the weeks, by 4 for the four seasons of Alcware Seasons: 84, 112 and so on to 364 days, eleven of them) can be matched exactly, and a child then has their birthday on the same day of the game's year every year.
  The game's own year (`gameVariables.daysPerYear`, 60 days) is used only for the holiday calendar.
  `ChildYearRules` is the one table every reader goes through: `Children.DaysPerYear`, the slider's ends and the Guide's figure all read it, and a value outside 1 to 52 reads as the nearest end.
  - **Ageing** (`Children.Grow`, through `ChildYearRules.Aged`) is counted in whole days of the child's year and divided once in double precision, so a child is exactly N days older after N days, a year older after exactly seven times the weeks, and the same whether the day's round hands over one day or a fortnight.
    It was once a sum of one share a day in single precision, which came a day late somewhere at every length of year (at the default, a first birthday on day 29). An age between two days (an adopted baby's, or one an older save kept) is taken to the nearest day.
  - **Birthdays**: `ChildYearRules.BirthdayIn` and `Turning` give the Family page's and the Calendar's day and age from the same day count, so they never differ by a day; the Calendar lists them up to the one at which a child grows up (`FamilyBalance.GrownUp`) and no further.
  - **Pregnancy and adoption** take a share of the child's year (`ChildYearRules.Span`) and their texts are spaced in proportion, as above.
  - **School years**: school from five, check-ups, reports (every third of a year), drawings, the school play and the parents' evening (a year apart) and the milestones are all ages in years, so they follow the year at any length. The schools' terms and results day follow the game's year (`Schools`).
  - **By the day, not by the year**: what the children cost (the nursery, the nanny, private school and pocket money, charged each week), the energy of looking after a small child, broken nights and how fast closeness drifts are counted by the in-game day, so a longer year holds more of them.

## Wider family, hard times

- Mom texts at every milestone, sends small presents (250 for a new grandchild, 40 a birthday), and drops by on some Sundays.
  The in-laws arrive with the engagement as a contact of their own: a chat, advice that reads the household as it is, and now and then a favour asked (a lift, a hand with a move, a loan of 300 repaid in a week).
- Four family dinners a year on the game's own calendar (at 22, 47, 72 and 97 % of its year, one table: `DinnerRules`): Mom writes the day before and on the day, saying where and how. With a household (a partner living in, or a child at home) it is at home, 15:00 to 23:00, begun at the prompt inside (120 for the food, three hours). Otherwise it is at Mom's, four hours: from midday her own call (either dialog, through `PhoneContacts.MomsDinner`, wired in `Wiring/FamilyLinks`) and the Family contact's call open on **Go to Mom's**, and it is first of Things to do. Options, Tests, **Family dinner today** sets today as a dinner day, ready at once.
  Missing one costs nothing but the dinner.
- Next of kin is a line on the Family page (the partner once married, Mom otherwise; it can be changed) and nothing else.
- **Difficult moments** are questions with two answers, ten of them, asked in the game's question box as they always were; which answer is the better one differs.
  Each comes of what is going on in the player's life (`HardTimesWatch`, `HardTimesRules`), read once a game hour (the evening at ten, the small hours, the household, home life, careers, the social life, travel) and once a game day (the money), never at random:

  | the moment | what brings it |
  |---|---|
  | "home by seven, it is past ten" | evenings not home at ten while the partner was (two or more in a week, tonight one of them), nights away, long hours; a new child makes it worse; only for two who live together |
  | "where do you go?" | days without a call, a text, a visit or a word at home (three living together, four apart), stress at home life's "Stressed", sleep owed past "Short of sleep", long hours (home life's hours on a job, careers' burnout), nights away |
  | "you forgot what today was" | the partner's birthday (the social life) or the anniversary (the wedding day, else the day they began, each of the game's years) with no word by six in the evening; a date, an appointment, counselling, the birth or the wedding missed, or an outing of the social life stood up or kept waiting, and no time together since |
  | "the bank statement" | a purchase of a quarter or more of the money in hand (a building, a car, shares, anything that is not a running cost or the family's own), in the red at midnight and still, owing more than is owned, a loan of 5,000 or more this week, or most of the week's money gone; for two who live together, are engaged or married |
  | "your mother rang me" | meals skipped or a poor diet (home life's), with Mom in the phone; for two who live together |
  | "a wet towel on the bed" | a messy home, a new child, stress or too little sleep; and with nothing wrong at all, now and then: about one day in forty, three weeks after the last moment at the least |
  | "you always say sorry" | two or more quick sorries in a row within a fortnight, while something is still wrong |
  | "the shop gets the best of you" | evenings and nights at the player's own business (living at it); for two who live apart, a business owner who is never seen |
  | "we were supposed to leave" | an hour late for a child's school play, parents' evening or party, or for a holiday dinner at Mom's |
  | "the plan for the new place, another one" | a new place taken besides the one they have, or the home moved, within five days |

  When: a lasting cause must have lasted (a strong one at once or a day later, a middling one a day or two, a mild one two or three; a day sooner in a tense home, under 40, a day later in a warm one, from 70), each moment has its hour of the day (the evening; ten or eleven for coming home late; at once for an outing), and two moments are two days apart at the least, three in a home that is so so and five in a warm one (two for a strong cause).
  A moment airs everything wrong at the time: those troubles rest a week to nine days and come back together if they are still there, while something new can come up sooner.
  Which of the fitting moments comes, and its hour, vary a little with the partner and the day; the same state gives the same moment on every machine.
  A cause gone by its hour (they talked, made up with time together, the money came back) brings nothing.

  None comes on the wedding day, and a trip the partner came along on is time together.
  The options: "Arguments, time apart and divorce" off (as the Relaxed preset sets it) and nothing is read and no moment comes; relatives off, no call from Mom; children off, no new child; a part of home life off, none of its figures count; the social life off, family life's own last word and the anniversary only.
  Saved: one optional line in the family's state (`FamilySave.Hard`: the evenings and nights out, when each cause began and last aired, the places counted, the broken promises, the sorries); a save without it starts with nothing remembered, which brings no moment.
  In a Going Public session: the local player's own family, money and buildings only (`GoingPublic.Mine`); nothing is sent.
  Counselling (180 a session at a clinic, an hour) is offered from the Family contact while harmony is under 60 (`FamilyBalance.HarmonyCounsel`, "a little tense" and lower) or the two are apart, and mends the most the first times.
  Harmony under 15 for five days and they move out; time apart can also be asked for.

  A call a day, counselling and a little time bring harmony back, and at 55 they can be asked home.
  After a week apart either may end it: married, that is a divorce with a settlement of a fifth of the cash in hand, at most 250,000, never a business; unmarried, a parting with nothing to settle.

  The children stay with the player and spend every other weekend, or every weekend, with the other parent, who then pays half of what the children cost.
  Nothing in any of this harms a child.

## Children of a night

A child that came of a night (Social/Love, see [Social life](social.md#seeing-more-than-one-person-nights-scandals-scriptssociallove)) is a real child of the family whose other parent is not the partner: `ChildRecord.OtherParent` and `OtherIndex`. If the player is involved the child is at home and `WeekCharges` charges the player half (`1 - SupportShare`) of what it costs, the other parent the rest; a partner's children keep going by the bond. If the player pays support the child is `Away`: it lives with the other parent and is on the Family page, has birthdays and milestones as dated memories, but is not counted at home (`AtHome`, `Smallest`, `AnyUnder`), has no check-up, school run, play, party, cot or high chair, and no care cost. `Children.ArriveFromNight` adds it inside `MaxChildren` and `Settings.FamilyChildren`; `Children.Room` says how many more a night may bring. Separation and divorce are Family's own: a partner caught with somebody else who lives with the player, is engaged or married leaves through `HardTimes.Separate` (`FamilyAffairs.Separate`), and the partner at home waits through the ask `confront` (`PartnerVoice`, `FamilyAffairs.Raise`).

## Mom's own contact (`MomRules`, `MomContact`)

- The option **Mom gets in touch by herself** (`family_mom_contact`, on by default, in the family area but not grey with the family switch: she is the social life's too) decides whether Mom ever starts a contact.
  Off, she never texts, rings, drops by, brings somebody to meet the player, writes about the dinner or a birthday, or is dealt as a life event. She stays in the phone and her call is the player's, so a call to her works as ever.
- With it on there is one rule for every feature that speaks for her: at most one contact a day (`MomRules.May`, the day kept in `ModState.LastMomContactDay` and saved). Before it, each feature had its own cap and they stacked:
  the social life sent her texts (one a person a day, but also a ring, an outing's invitation, a favour asked, a stranger introduced, a drop-by at the player's shop and, on top, the day after an outing), the life events dealt her
  texts (21 of them, any waking hour) and the family sent the dinner invitation, the dinner day's text, a Sunday visit and a text of a missed dinner. All of these could meet on one day.
- Where it is asked: `SocialLife.SendText` (every text of the social life to her, unless it answers what the player did or agreed to, passed as `reply`), `SocialDirector.StartRing`, who is picked to text (`Reachable`), the arrest
  reaction, `Visitor` and the visit's start, `LifeEventRunner.ReadContext` (her events need `Need.Mom`, which now also needs her to be allowed) and `Run`, and the family's `Relatives` texts. Words about the player's own news
  (an engagement, a child) and her gift wait on the option alone, since they answer it, and count as her contact for the day.
- Nothing is kept for her while it is off: the day-after text she owes is let go, the family's flags (`LastHolidayTold`, `LastHoliday`) are set whether or not the text goes, so switching it on again brings one contact a day and no burst.
  The dinner at Mom's still stands on the calendar and her table is still set, so the player can call her and go over; hard times does not count a dinner nobody told of as late, nor say she rang the partner.
- Checks: `--options4` (`Options4Checks.cs`).

## The phone

- **Family**: five short pages (household, the family, coming up, memories, budget) and "things to do", one at a time with "do it", "something else" and leaving, which is every decision above.
- **The partner's texts** come from Family's stand-in partner contact while Social does not keep the partner, and from the partner's own contact in People while it does (`FamilyPhone.PartnerContact`, through `ISocialBridge.PartnerContact`), so they are always a text in a thread and never only a notice.
- **Someone special** (only while Social does not keep the partner): ask a friend to introduce you to someone, and from then on ring them: a chat a day, an evening out, and the same things to do.
  Who they introduce follows the option **Who you are interested in** (anyone, women or men: `Settings.FamilyInterest`), which is the social life's too (see [Social life](social.md#who-the-player-can-fall-for-romancerules)).
- **The in-laws**: a chat, advice, or the favour they asked.
  With the phone contacts option off, "Test: open the Family page" opens the same page face to face.

## The bridges (`FamilyBridges`, `FamilyApi`)

Each is null until its owner sets it (`FamilyBridges.Social = mine;` when its own state is loaded, back to null when it unloads); until then Family uses its own default.
All calls are from the main thread.

| bridge | its owner implements | Family's default without it |
|---|---|---|
| `ISocialBridge` | `Active`, `Ready`, `TryGetPartner(out PersonInfo)`: the one person the player is dating or partnered with (Stage 4 or 5: name, look seed, sex, affection and trust 0..100, days together); `Changed(FamilyEvent, affection, trust)`: what happened to the two (moved in, engaged, married, argued, shared time, broken promise, separated, divorced...), with a suggested change in points; `StartOuting(kind, done)`: "dinner" (true if it started; `done(true)` when it went well); `ClosePeople(list, most)`: who would come to a wedding. It calls `FamilyApi.PartnerChanged()` when the partner changes outside Family's flows and may call `FamilyApi.SharedTime(points)` | one partner record in the family state (a name, a look seed, affection), met and rung through "Someone special" |
| `IHomeBridge` | `CookTogether`, `WatchTogether`, `CareWhenSick(partner)`, `BrokenNight(wakings)`, `HealthVisit(reasonKey)`: true if Home did it its own way | a few lines, a meal, a mood; eight hours off the illness; the "up in the night" mood |
| `ITravelBridge` | `Honeymoon(partner, days, done)` | 2,500, three days skipped, a mood |
| `ILeisureBridge` | `DateNight(partner, done)`, `FamilyOuting("school_play" or "birthday", child, done)` | dinner at a restaurant's door; the play and the party as an errand and a skip |
| `ILawBridge` | `InCustody` (a cell or a prison term; family life waits) | nothing is known; arrests are told with `FamilyApi.PlayerArrested(severity 1..3)`, which `Wiring.Arrests.FamilyHears` calls once for each arrest (1 a night in the cells, 2 when a case is open for it) and each prison sentence (3), only with a partner |
| `IHardTimesBridge` (`HardTimesBridges.Life`) | `Days(ref HardSigns, partner)`, once a game hour: home life's hours on a job, stress, sleep owed, meals skipped and diet, how tidy the home is (each while its part is on); careers' burnout; the social life's last call, text or meeting with the partner, their last outing, the last stand-up or lateness, their birthday; travel's trip with the partner. `Money(ref HardSigns)`, once a game day: net worth as the Finance app shows it, the businesses, and from the game's transactions of the last three days the largest purchase and what was borrowed | unknown, and no moment comes of it; family life's own records and the game's money (in hand, its last seven midnights) still count |

`FamilyBridges.Wed(married, partner)` tells the engagement and the wedding, and `FamilyBridges.Moment(kind, name)` the partner moving in (kind 0, from `HomeLife.MoveIn`, so the Tests button makes it too) and a child's arrival (kind 1 born, 2 adopted, from `Children.Announce` at the three places the name is final: an adopted child who already has one, the name accepted, the eighth try). A birth the player missed tells nothing. Both are for Flare's moments (`Wiring/FlareLinks.cs`) and are null while Flare is off.

`Wiring/FamilyLinks.cs` fills in Social, Home and Law.
Social: the partner is Social's person who is dating or with the player; `Active` is Social's option, `Ready` is "its people are read" (Family waits for that before reading who the partner is); `StartOuting` answers false, so Family runs its own evening, because Social's outings are planned with a venue and a time by its people.

Home: `CareWhenSick` shortens Home's illness by eight hours, `BrokenNight` adds half an hour of sleep debt for each waking; Home has no routine for cooking or television for two, or for recording a health visit, so those keep Family's default.
`ITravelBridge` and `ILeisureBridge` have no matching door (a trip is bought at the travel agent's desk, and a leisure activity is the player's own at a venue), so they stay at their defaults.

A partner who is engaged, married or living in and is not Social's person stays on Family's own record (`Partner.Kept`); a dating stand-in with nobody from Social to replace them ends when Social is on, and the "Someone special" contact is not made again (an existing one answers and says where the partner is).

`FamilyBridges.Outings` (`IOutingsBridge`: where golf, fishing and a landmark are, whether the kind's Leisure option is on, the course's fee) is filled by `Wiring/Wiring.FamilyOutingLinks.cs`, which also tells `FamilyApi.OutingDone(kind, score, played)` of Leisure's endings; without it no day out that needs a place is offered and a treat still is.

`FamilyApi.HolidayFamily` and `HolidayTogether` are Travel's doors: who of the family could come on a holiday (the partner while the two are together, the children at home, by name), and what coming home together does (`HolidayRules`: the partner's affection and the home's harmony as after a date, more for a longer trip, each child's closeness, those still family only).

`FamilyApi` is safe to read at any time: `HasPartner`, `LivesTogether`, `Engaged`, `Married`, `Children`, `PartnerName`, `WeddingToday`.
`FamilyDirector.TakesInteractKey` is true while one of its key prompts is up (the mod's own E/F on doors stands aside, as it does for a job's prompt).

## Cost

Nothing per frame while nobody of the family's is out and no prompt is up beyond a few comparisons.
One tick a second (five a second during a staged scene): the hour and the day compared, the home looked at only while the player is inside a building, the errand list only while it has entries.
The home's furniture is read once on walking in.
The difficult moments: once a game hour a few dozen field reads, one pass over the city's building registrations and the save's line rebuilt; once a game day the economy's walk over the game's last days of transactions.

Looking for the nearest building of a kind is one pass over the city's buildings when a conversation asks or an errand becomes due.
A fault in any tick is logged once and switches family life off for the session; the save is left as it was.

## Test buttons

A button that does nothing says why.

- Partner moves in now (needs a rented home; with Social absent a partner is made up on the spot).
- Partner asks to cut back now (needs a partner who lives with you and the switch on): the text, then the talk face to face at home.
- Partner hears how well you are doing now (needs a partner and the switch on): their text and its effect, by how they lean.
- Partner shares a bigger wish about work now (same needs): the text, then the talk face to face at home.
- Partner says what they expect now (needs a partner who lives with you and the switch on): the first level's home and evenings out.
- Propose here (a ring is supplied; the answer is a real roll at 90 % or better).
- Start wedding planning (engaged at once if need be).
- Hold the wedding here, now (a classic wedding with everything, out of doors; free: no bill is charged and no presents come in, `WeddingScene.Free`).
- Start a pregnancy / move it on a step (scan, scan, class, birth).
- Start an adoption / move it on a step.
- Add a year to the children's ages.
- School run: hand the oldest child to the driver (needs a child at school and a paid private driver contract); run a school morning now (needs a child at school); the driver lapses (the oldest child on the driver falls back to you for a morning and it is told).
- Days out: plan the next one now (the first child at home, whatever their age; the next of the five kinds in turn that the city has a place for); finish the planned one now (credits it as a played one); hold the day at the office here now (opens the office day's panel at your desk). Each says why in a notice when it cannot.
- Pushchair walk now (needs a child under three).
- A difficult moment from what is going on: the one that fits best now, whatever its hour and the days since the last (its cause is in Player.log); with nothing wrong between the two, a notice says so.
- Open the Family page.
- Clear all family state.

## Wish-list for the asset pipeline (no code change needed)

Clips (played by name when the bundle has them, the fallback in brackets until then): `propose_kneel` (the mod's `kneel_work`): down on the right knee, right hand held up and forward at chest height with a small box, head up, held as a loop.
`propose_react_yes` (`clap`): hands to the mouth, a step back, a nod, 2.2 s once.
`propose_react_unsure` (`talk_a`): a hand to the chest, a small shake of the head, 2.2 s once.

`ring_present` (`job_hand_over`): takes the other's left hand and slides a ring on at 1.05 m, 3 s once.
`cheer` (`wave_hello`): both arms up, once.
**All five are delivered and played, and so are** `propose_kneel_down`, `propose_kneel_up`, `ring_receive` and `cheer_loop` (see [Engagement and wedding](#engagement-and-wedding)).
**Played since:** `slow_dance_a` / `_b` (the first dance, after the wedding photograph), `hold_baby` and `rock_cot` (the partner at home), `cheer_once` (a busker's listener, the chess onlooker).
Still wanted: `sit_sofa` (only if seats are solved).

Props (drawn from the prop bundle by these ids when present; plain shapes from `FamilyProps` until then, origin on the floor, facing +z, metres): `wedding_arch` (2.1 wide, 2.4 high, 0.3 deep, flowers along the top), `flower_stand` (a pedestal 0.95 high with an arrangement, 0.4 across), `aisle_runner` (a strip 1.1 wide by 1.0 long, laid end to end), `cot` (0.72 x 0.9 x 1.26), `high_chair` (0.48 x 1.05 x 0.5).

`bouquet` and `birthday_cake` were never used (no clip held the one, a birthday is told, not shown) and were taken out of the props bundle on 26 Oct 2026 as nothing placed it; a feature that wants it models it anew in the second bundle (PropAssets/README.md, "Adding a prop from Blender").
`ring_box` comes with the kneeling clips and `baby_bundle` lies in the cot (both delivered and used).
Still wanted: `toy_box`.

## Not verified in the game

Written against the decompiled code and never run: whether a home's interior has a navigation mesh for the game's NPC agent type (the player's is tried second; with neither the partner is not shown and it says so in the log).
How the game's Formal clothes look on a seeded face.
That the sizes of real apartments make 30 m2 for two a sensible bar.
The look of every clip on the partner indoors.

Turning the player's body to face the partner at the altar (set once on the character's transform while they are held).
The three-day time skip of the default honeymoon.
The photograph with the game's HUD objects switched off for two frames; the plain-shape stand-ins' materials indoors.
Which of the game's business types a given save actually has (a kind the city lacks is said so, and the conversation offers what there is).
The difficult moments' readings in play: the evening read at ten (or the first game hour after it, past a time skip) and the night in the small hours, the partner's hours, a move seen from the home's address, the social life's partner matched by name; built and checked offline only.

## Clashes looked for, and what was done

The game's own bindings are the JSON in its `BigAmbitions.InputSystem.PlayerInput` (one asset, always enabled; which code polls an action decides where it counts) plus a few hard-coded keys.
Its driving keys beyond these (throttle, brake, gears, handbrake) are in an NWH asset that is not in the decompiled code, so that column is not complete.

| key | the game | the mod | verdict |
|---|---|---|---|
| Enter | Confirm: a question's yes, the game's panels | the "Garage" button of the game's panel in a repair bay | the game's own routing (`OverlayUI.OnPlayerActionPressed`); the mod reads no key for it. The Garage key (K, earlier B) is gone |
| F | Interact | `Interact` | by design: the mod's prompts stand aside while the game shows its own (`TakesInteractKey`, and the game's overlay) |
| E | rotate the camera right (the game's own pedestrian camera) | `InteractAlt` | only while the game shows no interaction of its own (`JobKeys.InteractDown`); the Events prompt lacked that test and has it now |
| V, G | nothing | `CameraToggle`, `GentleThrottle` | free |
| Left Alt | snap in placement and the interior designer | `FreeCursor` | different screens |
| Right mouse | right click | `LookBehind` (driving) | the mod feeds the game's own right-button state, as before |
| F7, F8 | hide the interface / free camera, in the game's debug builds or with `-console` only | `PerfProbe`, `PerfBench` (Shift) on F7; nothing of the mod's on F8 | no clash in a normal game |
| F9, F10 | nothing | `CharacterReport`, `PhotoMode` | free |
| 1, 2, 3 | tools in the interior designer | a row of three choices (leisure, transit, the theory paper, the cell, the courts' panel); photo mode | one at a time: a choice row is on screen only while its owner has the player, and none of them with the designer open |
| Space, Enter, Tab, Esc, N, M, T, P, O, I, Q, C, H, [ ], F1, F2, F5, F12, Backspace, Left Shift | the game's | nothing of the mod's outside photo mode (paused) | free of the mod |

F3 is the walk key now (`Walk`, [Walking](walking.md)), checked against every key of the game's, the mod's and the system's by ContractCheck's `KeyClashChecks.cs`, which prints the keys still free.
Free in both for a future action: F11, the digits 4 to 0, and ' / \ - =. F4 is left alone (Alt+F4 closes the game), F6 is Empire Motors', and ; is a fallback key of a vehicle input the game carries. The letters L, U, Y, Z, J and X are used only inside photo mode, R only in the game's placement.

# Pets

## In a sentence

The player adopts a dog, a cat, a hamster or a budgie at the animal shelter, or buys a young one or a parrot at the pet shop, names it and keeps it at home in sight, feeds, plays with, grooms, trains and cleans up after it by hand with the interact key, walks a dog on its lead past the city's other owners, has it seen by the vet, may insure it, shows a dog in the city's ring and sells pet goods in a shop of their own, until it dies of old age, told well ahead and remembered; or never, if the player wants it so.

## Where the code is

- Folder: [`Scripts/Pets`](../../Assets/Mods/RealLifeOverhaul/Scripts/Pets/) (namespace `RealLifeOverhaul.Pets`). The kit's page is `Scripts/Ui/Ventures/PetPages.cs` (game-free) and `PetsLive.cs`; the city's dog walkers are `Scripts/CityLife/Activities/DogWalkActivity.cs`; the wiring is `Scripts/Wiring/Wiring.PetLinks.cs`.
- Options, all under "Pets": the feature itself (`pets`, on by default; off, nothing of it runs and the animals wait in the save as they are), "No animal grows old or dies" (`pets_ageless`, off by default) and "People walk their dogs in the city" (`pets_city`, on by default).
- Models: the bundle `Bundles/reallife_props_pets`, made by `PropAssets/scripts/make_pets.py` ([The pets' bundle](../../PropAssets/README.md#the-pets-bundle-the-set-pets)).
- Checks: EconomyCheck `--pets` (`PetChecks.cs`), and the pets' page of `--insurance`.

```
PetCatalogue                  every figure, each with its unit and its reason: the kinds, the traits, the needs, the vet, the walk, the show, the counter
PetSave, PetStore             the records and the save line reallife:pets (version 1)
PetRules                      game-free: needs, mood, bond, the day, the vet's bill, the policy, the offers, the landlord, the show, the counter
PetRig                        game-free: the animals' joints and how a dog, a cat, a hamster or a bird is held and moves
PetFacts                      what the pages read
PetBridges                    what it asks of the family, the household, the roommate, Flare, the rivals and Insurance
PetDirector (+ parts)         the timer (a second), the hour, the day; Home, Walk, Places, Counter, App, Facts, Tests
PetBody                       one animal in the world: it walks, follows, sits, lies, eats, looks at the player; the only Update of the feature
PetPlace                      the shelter, the pet shop and the vet's practice, each on a floor of a building of the city
PetGame                       the one file that touches the game: the clock, the home, the shops, the money
PetApp                        the app in the game's own frame; the kit's page is Ui/Ventures/PetPages
PetGuide, PetModifiers, PetText   the Guide page and the options, the moods, the words
```

## What the player does

1. **Takes an animal home.** The Pets app shows the way to the Animal shelter and the Pet shop (Care, then the way there). The week's animals stand beside the desk: three at the shelter, four at the shop, new ones every seven days. The interact key at the desk opens the game's own panel: the animal, its age and nature, **Adopt** or **Buy** (the price with its things and the landlord's deposit is said before anything is paid), **Next animal**. Then the player types a name.
2. **Looks after it by hand.** At home each animal has its place: a cushion, bowls and a food bag, a litter tray and a scratching post, a cage with a wheel, a birdcage, a perch, its toys. Beside one the panel offers **Feed**, **Play**, **Groom** (or a stroke) and **More**: teach a trick, take for a walk, clean up, stroke. The player kneels for it, and the animal turns to them.
3. **Walks a dog.** **Take for a walk** puts it on its lead beside the player. The walk's own line counts the metres; the dog stops to sniff and is given its time, sights are told, and another owner's dog met on the way makes both glad. The walk ends at home, or by hand anywhere: the dog then trots off home by itself.
4. **Sees the vet.** At the practice's desk: the check every animal needs once a year, a dog's or a cat's jabs with it, or the cure of an illness, for the bill shown.
5. **Insures it.** Basic or full cover, on the Vet and cover tab of the Pets app or on the Pets tab of the Insurance app; the two are the same policy.
6. **Shows a dog.** Enters it at the shelter's desk up to 5 days before a show, brings it there on the day between 9:00 and 17:00 on its lead, walks a lap of 30 m round the ring and stands still for the judge.
7. **Sells pet goods.** Sets up a pet counter in a shop of theirs from the Pets app, builds it on twice, and at the grooming table grooms customers' dogs by hand.

The app has five tabs: Your animals (each one's page: its needs, mood, bond, age, what it has done; **Rename**, **Never grows old**, **Find it a new home**), Care (the cupboard, the home and its landlord, who may feed and walk them, the ways to the three places), Vet and cover, Dog show and Pet counter. Each ends on how it works and on the pointer to the Guide.

## The animals

| Kind | Shelter | Shop | Its life in years | A check | Jabs |
| --- | --- | --- | --- | --- | --- |
| Retriever | 140 | 850 | 11 to 14 | 70 | 45 |
| Terrier | 110 | 700 | 13 to 16 | 60 | 40 |
| Shepherd | 150 | 900 | 10 to 13 | 75 | 45 |
| Ginger cat | 90 | 450 | 13 to 17 | 55 | 40 |
| Tabby cat | 80 | 520 | 13 to 17 | 55 | 40 |
| Black cat | 70 | 400 | 13 to 17 | 55 | 40 |
| Hamster | 15 | 30 | 2 to 3 | 25 | none |
| Budgie | 20 | 45 | 6 to 9 | 35 | none |
| Parrot | not there | 650 | 25 to 35 | 50 | none |

Money in this page is at the start's prices and moves with the city's (`Prices.At`). Each animal has two of eight natures (playful, calm, greedy, shy, loyal, curious, lazy, noisy), drawn from the save and the animal. They change how fast it grows hungry or bored, how quickly it grows close, and what it does when left to itself.

A home holds four animals at the most, and by its floor: a dog takes two places, another animal one; there are two places and one more for each 40 square metres over 30, eight at the most. In a rented home 18 of 100 landlords allow no animal and 14 no dog, by the address alone; the first animal there costs a deposit of 3 days' rent, given back when the last one goes or the player moves to a home of their own. A player who moves in with an animal the landlord does not allow pays 2 days' rent a month for it.

## What they need

Food, fun and the coat run down by the hour and the mess at their place grows, at each kind's own rate, exact over any run of hours, so a time skip costs the same as waiting. Mood is worked out of them, with health, an illness and the bond.

- **A meal** comes out of the cupboard. A bag holds 14 and costs 22 at the shop, or 26 ordered to the door for the next day. One meal a day keeps an ordinary animal well; a greedy dog wants more.
- **The bond** grows with what the player does by hand, sooner with a loyal animal than a shy one, and slowly goes when nobody has looked after it for more than 3 days. It decides how often the animal comes to the player, how quickly it learns, and part of a show's score. An animal that knows the player and is in a fair mood is company: a small happiness in the game's own list.
- **Tricks**: a dog and a parrot learn them, about 17 lessons to learn them all.
- **Neglect**: an animal that starves or lives in filth loses its health each day and is told of; it falls ill three times as easily.

**The people at home** help if the player lets them (the Care tab): the partner, the household's cleaner, cook or butler, a roommate and the children of school age feed a hungry animal at 8:00, and all but the children walk a bored dog at 18:00; the staff also clean up. An empty cupboard costs the player a meal they buy on the way. What they do keeps an animal well and its bond from fading, but builds none, and their walks are not counted among its walks with the player. A child at home, however small, is company for an animal: a little fun a day. When an animal comes home the partner says what they think of it, the children are glad, and later the home (or a neighbour) has a word about the mess or the noise, once in 30 days at the most.

## Illness, age and goodbye

- An animal falls ill 7 days in 1,000, three times as often when it is old, three times when neglected and twice when its check is 14 days overdue. After 4 days an illness turns serious; from the 9th day a serious one may end its life. Each step is told.
- The vet's bill is the check, the jabs when due and the cure (45, or 160 for a serious illness, whose check costs double). Basic cover is 12 a month an animal and pays 60% of a cure over the first 40, 2,500 a year at the most; full cover is 24 and pays 85% of the whole bill over the first 20, 9,000 a year at the most. An old animal costs half as much again. Nothing is paid for an illness that began before the cover or in its first 3 days, and a policy ends after two premiums missed running. The visits it answered are in the Insurance app's claims.
- Old age is told twice, at 72 and at 92 hundredths of an animal's life. Its death is told with its name and its age, it is remembered in the app, and the player grieves for four days (the game's happiness list). "Never grows old" keeps one animal as it is; the option keeps all of them, and then no illness ends a life either.

## The show

On every 20th day. A dog must be grown, well and have learnt 20 of 100 in tricks; the entry is 60. Its score is its tricks, bond, coat and health, 60 more for a coat groomed that day or the day before, a little for its breed and the day's form. Nine dogs are in the ring with it, up to three of them the rival tycoons' own (one each while they are in business). The first three places win 600, 250 and 120, and the first a trophy.

## The pet counter

In a gift shop, a supermarket, a greengrocer's, a florist's or a hairdresser's of the player's; one counter in all.

| Level | Cost | What it brings a day |
| --- | --- | --- |
| Pet goods | 1,800 | goods for 6% of the shop's day |
| Pet goods and grooming | 3,200 | goods for 10%, and grooming for 40% of the goods again |
| Pet goods, grooming and animals | 5,500 | goods for 15%, grooming, and about 220 for animals |

The goods cost 55% of what they sell for, and the sales move with the district's love of animals (70 to 140%, its own in every save). A shop that was shut sells none. From the second level customers bring their dogs while the player is in the shop and it is open: grooming one by hand earns 35, up to three a day. Takings and costs are booked at the shop.

**The rivals.** Two of the three rival tycoons sell pet goods too, drawn from the save; each takes 9% of the counter's trade while in business, has a dog in the ring, and says so on their panel of the Rivals page. In a Going Public session, where the rivals are other players, there are none.

## In the city

Now and then somebody walks a dog along a street near the player, the first stretch toward them, and stops while it sniffs (`DogWalkActivity`, two entries of the city life catalogue). The player with a dog of their own meets them: the dogs greet, the owner turns and says something. A pet that comes home, a dog that wins and a goodbye are moments for the player's own Flare account, as drafts they may post.

## What it costs to run

- Nothing exists far away. The animals' bodies and things are made when the player comes in at home or at one of the places, or starts a walk, and taken out when they leave; the city's dogs are a pool of two, inactive between walks.
- **At most four skinned animals are in a street at once**: the city's two, the player's own, and one sent home that is gone within 25 seconds. At home there are the player's own, four at the most; at the pet shop the week's four, and the player's dog when it comes along on its lead.
- An animal beyond 60 m is not drawn, its bones rest and no floor is looked up under it (`CullRules.NearBand`, looked at twice a second): only its place goes on, a few sums a frame. One near but out of the camera's view has its bones at rest too, and its skin is not worked out (`updateWhenOffscreen` is off). The sums that pose a walking dog (`PetRig.Solve`) are in closed form; EconomyCheck measures their time and that they allocate nothing.
- One look a second (`PetDirector.Tick`), needs by the hour, the day's round through `DaySpread`, a piece a frame, never in the midnight frame. The panels are the game's own box, one for all of the feature.
- The bundle is read once a session behind the loading screen with the other props' (`PropLibrary`). Without it the animals are plain shapes of two pieces, the city's walkers stay away, and the log says what is missing.

## How they move

There are no animation clips. `PetRig.Solve` gives every joint of a dog or a cat from a few shares (sitting, lying, going, the head down, the tail up) and the place in its stride: the paws first, then the legs between them and the body by the lengths of their bones. A paw that is down stays where it came down while the body goes over it. The front legs are nearly straight, so the ground a paw covers is never more than 0.66 of the shoulder's height; a faster animal has its paws in the air for longer, not further under it. Paces from a stroll to a run beside the player are checked: the paws keep their height and do not slide, the knees stay below the hips, and sitting and lying down go without a jump.

The same sums are in `PropAssets/scripts/pets_pose.py`, which draws the previews. `pets_table.py` writes the poses of both into `pets_table.json`; EconomyCheck compares the game's with them and fails when either side has changed since.

## Going Public

Every draw is a hash of the save's seed, the animal and the day, so a load changes nothing. Nothing is sent to other players and nothing of theirs is read. A guest cannot take an animal home or change the cover: the home is the host's.

## The save

`reallife:pets`, version 1, in parts: the head (the seed, the last day and hour, the cupboard, the bag on its way), each animal (34 fields, its name last and escaped), the memories (the newest 12), the policy and its last 8 claims, the show, the counter, the household (who may help, the deposit, the remarks made once). Every figure is put inside its bounds on reading, a newer version's fields are passed over, and a line that cannot be read is kept as it was. A save from before has none, and nothing is asked of it.

## Tests

Options, Tests: an animal comes home now; a year goes by for your animals; one of your animals falls ill; fill the animals' food cupboard; the dog show is today; somebody walks a dog near you; a customer's dog at the grooming table; put the animals back as before.

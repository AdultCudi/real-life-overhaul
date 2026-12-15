# Wealth: gifts, paid plans, paid silence, the hospital's fast lane, paid guests and a giveaway on Flare

## In a sentence

The player can give the people they know a gift, from flowers to a ridiculous one, and each person answers by who they are (most say thank you, a proud person is insulted by a grand gift from somebody they are not close to, a gold digger finds a small gift small, a romantic is moved, a kind soul is embarrassed), with all the gifts of a month giving a person at most ten points of affection and three of trust and a greedy person leaning for more weeks after a lavish gift; money can also make time for the player (somebody who says no to plans on a rough day, or has no free hour, may take money to come after all, or be insulted) and keep an awkward night quiet (the person who knows of it may take money, refuse, be insulted and tell, or come back for more); the rival tycoons pay for secrets too and some do not hold; and at the doctor's desk of a hospital or clinic, when the wait is a real one, the game asks whether the player would pay to go in at once. The player can also pay people to come to a party, fill the room with hired guests and keep a VIP table at a nightclub's bar (its own page, parties.md), and post a cash giveaway on Flare that brings followers, costs real money, is drawn six hours later and is chased by the city (the last section of this page); a rival tycoon gives prizes away too. Nothing here works on everybody, and nothing is for family, for somebody the player is with, or for anybody under 21.

## Where the code is

- Folder: [`Scripts/Wealth`](../../Assets/Mods/RealLifeOverhaul/Scripts/Wealth/) (namespace `RealLifeOverhaul.Wealth`). It has no app and no page of its own: everything is done where the player already is. The call's gift is `Scripts/Social/PersonDialog.Wealth.cs` (with one line each in `PersonDialog.cs`: the menu's "gift", the birthday's present and the answer to a hint); a person's page is `Scripts/Social/PeopleDialog.cs` (History, Money, then "Something else"); the hospital's door is `Scripts/Home/DoctorFast.cs` with `HomeDirector.Routines.cs` and `WaitingRoomActivity.Minutes`; the wiring is `Scripts/Wiring/Wiring.WealthLinks.cs`.
- Option: "Gifts, paid plans and paid silence" (`wealth`, on by default). Off: no "A gift" button, no offer of money for time, no "Keep it quiet", no hint or demand, no secret of a rival, no question at the hospital's desk; what is in the save stays.
- Checks: EconomyCheck `--wealth` (`WealthChecks.cs` for the gifts, the hospital, the save, the sources and the texts, `WealthPaidChecks.cs` for paid plans, silence and the rivals), and the same checks in the whole run.

```
WealthCatalogue            every figure, each with its unit and its reason
WealthRules (+ .Gift, .Paid, .Hush)  game-free: a person's temper, who the paid doors are shown to, the one answer to money offered, a gift's price, bar, answer, warmth and window, the hospital desk's day, the offers for time, what a knower asks and when they tell, a tycoon's look
WealthState, WealthStore   the records and the save line reallife:wealth (version 1)
IWealthWorld               everything the steps read from or do to the game: the cash, the clock, the cast, the texts, the one place for an ask
WealthDesk (+ .Gift, .Day, .Paid, .Hush, .Days)  game-free: a gift from the first reason it is refused to the warmth it earns, the hour's look at who leans for more or asks again, Buy it and Not this time, an offer for time and its booking, an offer of silence, the demands, the day's pass (knowers, tycoons) and the paper's pieces
WealthRules.Party, WealthDesk.Party, WealthDirector.Party   game-free: who takes a fee to come to a party (the one answer to money, kind PaidGuest) and the door the party's wiring asks
WealthKeys                 the locale keys of the lines that come in variants, and the one seeded pick
WealthDirector (+ Tests)   the timer (a second), the hour's pass and the day's, the save, the hospital's two doors, the knowers and the paper, the tests
WealthTalk                 the gifts and the offers of silence one at a time, in the game's own dialogue panel (a call and a person's page alike), and the answers to a hint and to a demand
WealthGame                 the one file that touches the game: the cash through the mod's one booking call, the cast, the texts
WealthGuide                the entry in the feature list, the options row and the Guide's facts
```

## What the player does

1. **A gift on a call.** Press **Something else** until **A gift**. The gifts show one at a time, each with its price under the button and **Something else** for the next: flowers (25 at the start's prices), a present (60), a fine gift (250), a lavish gift (1,500) and a ridiculous gift (12,000). The person answers in their own words; only then is the money taken.
2. **A gift from a person's page.** In People, **History**, then **Money** (shown when the player can help them with money or give them a gift), then **Something else** until **A gift**. The page says how many gifts the player has given them and when the last was.
3. **A birthday.** On the day, the call's **Birthday** button first gives the remembered birthday as before. Its second step is the present, which is the second gift of the list (60), and **Something else** shows the rest. For somebody too far from the player to be given a present, and with the option off, it is as it was.
4. **A hint.** A greedy person who is given a lavish gift or more texts a few weeks later about something they cannot stop thinking about. Ringing them shows what it is and its price: **Buy it** (the same gift at today's price) or **Not this time**.
5. **Money for somebody who says no to plans.** Call somebody and press **Make plans**. When they say no (a rough day, or no free hour of theirs) the line has two buttons: **Make it worth your while** and **Another time**. The first shows three offers one at a time, with their prices: a little (50 at the start's prices), well (150) and a lot (500); **Offer more** shows the next. They answer by who they are. A yes goes on to the plan as usual, found at an hour they would be at work if need be (never in their sleep and never outside the outing's own hours), and the money is taken only once the plan is made. A no costs nothing. An insult costs 4 points of affection and 2 of trust, a rude word is remembered, and an envious or greedy person tells people (a little business standing and a few followers, only once the city knows the player's name, once a week at most). A greedy person who takes money for their time twice within 30 days says "not for free" for 45 days.
6. **Keep it quiet.** An awkward or regretted night while the player is with somebody else is known to the other person. Press **Something else** on a call until **Keep it quiet**, or find it on their page (People, History, Money). Three offers: half of what they would ask, what they would ask (1.5 in 100 of the cash the player can spare, between 300 and 30,000 at the start's prices) and double. A yes keeps them quiet for 120 days. A no costs nothing and may be tried again after 7 days. An insult costs 10 points of affection and 6 of trust and half of the insulted tell at once; an envious or greedy person insulted always tells. Somebody never paid may tell of their own accord (about 18 in 100 over the 40 days after the night, 33 in 100 if envious or greedy). A greedy person who was paid texts again 25 to 55 days later and asks one and a half times the last sum: **Pay up**, or **Refuse** (six in ten tell at once, the rest let it go a little less fond). After the third payment in all they say it is the last time.
7. **The hospital.** At the doctor's desk of a hospital or clinic, on the game's own interact key, when the wait would be 20 minutes or more the game's question box asks whether to pay 60 (at the start's prices) to go in now. **Pay and go in now** opens the consultation at once (its fee is paid on top, as always). **Wait my turn**, and closing the box, open the waiting room.

## The rules

**Who the person is** (`WealthRules.TemperOf`, from the save's seed, the person and their traits, never drawn at the moment of asking). Proud: one person in five. Greedy: a gold digger, or somebody who is neither generous nor a kind soul and rolls it (a quarter). Sentimental: a kind soul or a romantic. The passion is read through the social life's own rule (`SocialPassionRules.Of`) by the caller and passed in, because a trait read at once is false for a person whose passion has not been rolled yet.

**The gifts** (`WealthRules.Gift.cs`):

| Gift | Price | Closeness it needs (0 to 100) | Affection / trust before who they are |
| --- | --- | --- | --- |
| Flowers | 25 | 10 | +1 / 0 |
| A present | 60 | 20 | +4 / +1 |
| A fine gift | 250 | 40 | +6 / +1 |
| A lavish gift | 1,500 | 55 | +8 / 0 |
| A ridiculous gift | 12,000 | 65 | +9 / -1 |

- Shown only when the person's closeness (familiarity, affection and trust together) reaches the bar, so nobody is bought out of being a stranger. The fine, lavish and ridiculous gifts are shown to people who are 21 or over only. The small two show whenever the wallet holds their price (above the investors' floor); the dearer three show only when the spare cash is three times their price, so a ridiculous gift shows only for somebody who can afford to be ridiculous.
- The answer, by the first reason that holds: **too much** (below the bar, a minor offered a dear gift, a kind soul offered a ridiculous one: nothing taken, nothing lost); **cross** (a proud person who was quarrelled with in the last fourteen days and is offered a real gift: nothing taken, nothing changed); **offended** (a proud person offered a lavish gift or more by somebody they are less than 70 close to, or anybody who is not a gold digger offered a ridiculous gift by somebody less than 80 close to: nothing taken, three points of affection lost, a rude word remembered); else they **take it**.
- A taken gift earns warmth bent by who they are: a gold digger finds flowers and a present a point smaller and the three dearer gifts half as much again, a romantic is moved by the first three (half as much again), a kind soul is embarrassed by the two grandest (half). The ridiculous gift costs a point of trust from everybody but a gold digger.
- **A window.** The first gift starts a person's window of 30 days. All the gifts of the window give at most 10 points of affection and 3 of trust. After that the gift is taken gladly, the line says nothing more moves, and the money goes. A gift adds no familiarity and nothing to what the two did together, so it never promotes anybody who has not earned it: a person whose shared things are under a stage's bar is not promoted by gifts alone.
- **A quarrel mended.** A gift that is more than flowers, to somebody the player stood up, was rude to or did not repay in the last 14 days, takes those memories off (a break-up stays), at half the warmth. The party's quarrel check reads the same memories, so they are no longer kept from a party.
- **Leaning.** A greedy person given a lavish gift or more texts a hint 20 to 40 days later (seeded), and the player's one place for an ask (the social life's `SocialOffer`, kind `Wealth`, which waits 48 hours) holds it. It is sent only when no other ask waits and no plan is made, at most one such ask in 14 days over the whole cast, at most three hints from one person, and in the hours the social life lets people text; a text that cannot go takes the ask back, and the next hour tries again. An unanswered hint costs nothing. The first **Not this time** is free, every later one costs a tenth of a point of affection.

**The one answer to money** (`WealthRules.Takes`, `Answer`, `OffendBand`). The same function will decide every other door that offers a person money (time, silence, a fee to come): the odds of a yes from the kind's base and the offer's step, plus 200 for a gold digger, 150 for a greedy person, 100 for a flaky person (pay for time) or a careful one (silence), minus 300 for a proud person, 150 for a kind soul and 100 for a friend who is 60 close or more (pay for time), held to 0 to 950 in a thousand; then a band of offence (100 in a thousand, 300 for a proud or sentimental person, none for a fee to come to a party); else they decline. The paid doors are never shown for family, for somebody the player is dating or whose partner they are, or for anybody under 21 (`Offerable`).

**The hospital** (`WealthRules.FastPrice`, `FastOffered`, `DeskStrict`). The price is 60 at the start's prices, three quarters of the visit's fee, for 20 to 35 minutes saved. The question is put only when the wait is 20 minutes or more (an appointment kept is seen within minutes and needs no fast lane), the wallet holds the visit's fee and the price and the investors' floor, and the desk is not strict: one day in six it will not hear of it, the same all day however often the desk is clicked. The desk builds the waiting room first (its constructor asks Health about the appointment once and only once) and reads its `Minutes`; the offer never calls `DoctorVisit.Wait` itself, which marks an appointment kept. Nobody else queues in the waiting room, so there is no other side to it. Health is on hold: this adds no clinic, no service and no health rule, only a fee in front of a wait that exists.

**Money for time** (`WealthRules.Paid.cs`, `WealthDesk.Paid.cs`). Kind rough day (base 450 in a thousand) or busy week (300), the step adds 0, 150 or 300, and who the person is bends it as for every door. One roll for the same save, person, reason, step and day (`PaidRoll`), so a reload of the day gives the same answer and each step is a draw of its own. `PaidAnswer` takes nothing; the dialog holds the agreed price and `PaidBook` takes it in `PersonDialog.Agree` only after `MakePlan` succeeded, after a check that the wallet holds it. `SocialRules.FirstSlot`, `SocialLife.NextSlot`, `NextOpenSlot` and `PlaceAndHour` take a trailing `ignoreWork` (false by default, checked against the old code over a sweep) which a paid call passes so that their free hours are not read. A paid plan is an outing like any other: it earns what an outing earns, and stands them up like any plan if the player does not come. It ends at the door: for a week after they took the money the love life has no offer from them to go on after an evening (`WealthRules.PaidCompany`, `LoveLinks.PaidCompany`), as a paid guest at a party never had one.

**Silence** (`WealthRules.Hush.cs`, `WealthDesk.Hush.cs`). The knower is a record in the Wealth store (`k:`), made when `LoveNight.Settle` calls `LoveLinks.NightKnown` for a night that is awkward or regretted while the player is taken (a warm, wanting, got-around or free night makes none: a night that got around is already out). It exists only while the love life's option for nights is on and the clock is the player's own. `WealthDesk.Days` makes the day's pass once for every day since the last (five at most): an unpaid knower tells with 5 in a thousand a day for 40 days (10 for an envious or greedy one), a paid one is quiet until their 120 days run out, an ask nobody answered lapses (three in ten tell). Telling is `LoveLife.Gossiped`: the chance the partner hears rises for ten days and their suspicion rises, the closest friend texts at once when the hour allows, and `Scandal` runs (the paper, Flare and a dent, by how known the player is, one scandal in a week); the knower's own text follows. The demands share the one place for an ask with the gifts' hints (`SocialOffer.Wealth`) and its fortnight.

**The rival tycoons** (`WealthDesk.RivalPass`, `RivalSecret`, `Stories`). Each tycoon who is forward looks once in 45 to 59 days; one look in ten pays for a secret: a thousandth of their worth, held to 10,000 to 400,000 at the start's prices, and only what really leaves them (Giving's `RivalPay`, which keeps their floor), never in a Going Public session. Whether the secret holds is the very table the player meets for the usual person offered the ask, so about four in ten do not. One that does not comes out 10 to 30 days later and the City Ledger prints it the morning after (`GOSSIP:`, three variants). Nothing is told of one that holds.

## Paid guests at parties

The party's own page (docs/features/parties.md, "Paid guests, a hired crowd and a VIP table") asks Wealth one thing: whether somebody who said no to an invitation takes a fee to come instead. The answer is the engine's one table, kind `PaidGuest`: 50, 65 or 80 in 100 for an ordinary person at the three levels of pay, a proud one 20 points less, a gold digger and a greedy person more, a kind soul 15 less, and no offence band, so a fee never insults anybody. The roll is drawn from the party file's seed, the party's id and the person (`WealthRules.SaltPaidGuest`, a stream of its own), so the page's preview and the booking agree and nobody else's draw moves. Never family, never somebody the player is dating, never anybody under 21 (`WealthRules.Offerable`). Wealth books no money for it: the fee is part of the party's one cost, taken by `PartyDesk.Host`. The option is "Paid guests and VIP tables at parties" (`wealth_party`, in a section of its own on the options page): off, `WealthDirector.PartyOn` is false and the party's bridges answer no. Checks: `EconomyCheck --party-paid`.

## Money

Every gift, offer and the fast lane leave the wallet through `BizBooks.Book` only, in `WealthGame.PayNow`, and only from the cash over the investors' floor (the floor is `Wiring.GivingLinks.Reserved`, the same figure Giving reads). A refusal never costs money: the person answers first, and money for time is taken only when the plan is made. Four transaction keys, each with its label: `reallife_transaction_wealth_gift`, `_fast`, `_paid` and `_hush`.

## The save

`reallife:wealth`, version 1: `v=1^h:seed|lastDay|lastAsk|lastTalk^p:record;record^k:record;record^r:record;record`. A person's record is the person's place in the cast, the window's start and what it has given (tenths of a point), gifts taken, the day and tier of the last, hints made, the day the next is due and its tier, the nos, then how many times they took money for their time, the day of the last and the day their "not for free" ends. A knower's record (`k`) is the person, the day of the night, its state (silent, hushed, told, done), payments taken, the day and sum of the last, the day they may ask again, the day the player was last turned down, the day their quiet ends and the sum they are asking now with its day. A rival's (`r`) is the tycoon, the day they next look, the day a secret comes out and what they paid. New fields were added at the end of a record and the two new parts by this stage; a line from the first stage loads unchanged. A part this version does not know is kept as it was read and written back. Every figure is held inside its bounds and every number is written in the invariant culture. The seed is chosen once a save and kept.

## Going Public

The cast and the wallet are the player's own machine's, so gifts and money for time work in a session. A night cannot pass under a shared clock, so nobody knows of one and Keep it quiet is not shown; the rivals rest in a session, so none pays for a secret. Nothing new is sent. The hospital desk is the player's own wallet and time.

## The NPC side

The city's people do not give each other presents in the mod (the social life keeps how each person stands with the player and nothing between two of its people), and the rival tycoons' gifts are Giving's. Nobody else queues in a waiting room. So there is no NPC side to a gift or to the fast lane. The rival tycoons do pay for secrets, by the same table the player meets, at a believable rate and seeded by the save, and a secret that fails reaches the paper. The city's other people have no wallet and no secret of their own to pay for.

## Tests (Options, Tests)

- **Give the chosen person each gift in turn**: the next gift they are shown, with real money, and their answer.
- **Have the chosen person hint at a gift**: the hint goes out now and the call answers it.
- **Ask the hospital desk's fast lane question now**: the game's question box as the desk puts it, with nothing taken.
- **Try the three offers for time on the chosen person**: what they would answer today to a little, well and a lot after a rough day. Nothing is taken.
- **Make the chosen person know of an awkward night**: Keep it quiet is then offered on a call and on their page.
- **Make somebody paid to keep quiet ask for more now**: their text goes and the call answers it.
- **Have a rival pay for a secret that gets out**: a tycoon pays and the City Ledger prints it in tomorrow's paper.
- **Put gifts back as before the tests**.

With Developer diagnostics on, every gift, hint, no, offer for time, offer of silence, demand, secret of a rival and offer at the desk writes one `Wealth check (...)` line with PASS or the reason.

## The giveaway on Flare

The player can post a cash giveaway on Flare from their own account, and a rival tycoon now and then gives one away from theirs. It is its own option, **Giveaways on Flare** (`wealth_giveaway`, on by default; it needs `wealth`, Flare, Living population and Flare in the city, and the options row says so), with its own Guide page (`reallife_guide_wealth_give`) and no save line: a giveaway is a post of the player's.

### Where the code is

- Rules, game-free: `Scripts/Social/Flare/FlareGiveRules.cs` (compiled by EconomyCheck). Director: `FlareDirector.Giveaway.cs` (the sheet's chips and line, the pool, the entrants, the draw, the rival's pool, the tests), with a few lines in `FlareDirector.Posting.cs` (`Compose` pays the pool before anything is posted and puts it back if the post never went up; `Built` counts the entrants right after `FlareRules.Post` and before the residents hear the post) and `FlareDirector.Live.cs` (the draw in the hour's existing `Out` step beside the invitations, and the rival's post in `Tycoons`).
- The one game file for the money is `FlareGame.cs` (`PayGiveaway`, `RefundGiveaway`): through `BizBooks.Book`, from the cash over the investors' floor, as the transaction `reallife_transaction_wealth_giveaway`.
- Bridges: `FlareBridges.Give.cs` (`Reserved`, `TycoonPay`, `Press`, `FriendWon`), wired in `Scripts/Wiring/Wiring.WealthFlareLinks.cs` to Giving's floor and rival pay, Standing's press and the social life. Each reads the option on every call.
- Both interfaces: the kit's compose sheet (`Ui/Flare/FlareScreen.Compose.cs`, group 23, with `FlareScreen.Sheet.cs` letting a giveaway post with no typed words) and the old Flare's (`FlareApp.Compose.cs`, after the tags).
- Checks: EconomyCheck `--wealth-give` (`WealthChecks.Give.cs`), and the same checks in the whole run.

### What the player does

1. **Post.** In Flare, **Post**, a post of now (not a moment, a report, a review, an announcement or a reply) has a **Giveaway** group of chips after the poll: none, then the sizes the player can afford (spare cash of twice the pool): 3 winners of 25, 5 of 100, 10 of 250, 25 of 1,000 and 100 of 5,000 at the start's prices. The line under it says what it costs and what it should bring. Words the player types stay theirs; with none the post says what is won ("Like and share this and win ...").
2. **Refused in the sheet**, with the reason where the chips would be: a second giveaway within seven days, a day whose three counted posts are made (a fourth would bring nobody new), a guest of a session, Flare in the city off, or too little spare cash.
3. **The pool is taken when Post is pressed**, as a promotion is, before anything is posted. The post goes up as an ordinary post with the tag `giveaway`.
4. **The city chases it.** The entrants are the post's reach plus one stranger for each 8 of pool (at most 20,000). 40% of them follow to enter and 70% of those stay: new followers, never more than three times the account's followers plus 100. A post that went down badly gains nobody and the prize is spent all the same. A prize under 40 in front of 200 or more entrants is doubted by most and a fifth of the new followers back out. The city's replies are 3 to 12, most of them "pick me". A pool of 50,000 or more is talked of as showing off (Standing's press).
5. **The draw**, six game hours after the post, in a notice: how many won and what the post brought. One giveaway in six is partly taken by bots (a fifth of the winners are fake accounts: the notice says so and the money is spent all the same). A friend who liked the post and is 21 or over may be one of the winners: they come two points closer and send a text.

### A giveaway is a post

Its `Arg` is the size plus 100 while it waits for the draw and plus 200 once drawn. 10 to 29 would have been read as a friend's life topic by the comment threads, so a giveaway never uses them. The one-a-week rule, the draw and the replies key on the `Arg`, never on the tag (anybody can type #giveaway). A game saved between the post and the draw draws it at the next hour step after the load, because the state is the `Arg`; a post older than three days is no longer drawn. A guest's older RLO reads it as an ordinary post with typed words.

### The NPC side

A rival tycoon who posts and has no move to announce gives away on 8 days in 100 of those they post. The size is the largest of 3 and 4 whose pool is at most 5 in 10,000 of their worth and no more than what they can spare over the worth that grows back to (so it is never made up the next morning); never the biggest. The pool is taken through Giving's rival pay when the post is made, and **if less than the pool could be taken, or the option is off, the post is one of their ordinary lines**, never a claim that is not true. Each of the three has three lines of their own. The paper does not print it. Rivals rest in a session, so none gives there. The city's influencers have no wallet in the mod (their giveaways for a business remain the paid campaign), and the people the player knows and the city's well known people have no giveaways among themselves: there is no money between two of them in the mod.

### Going Public

A giveaway is the player's own account on their own machine. Its words are typed words and its `Arg` a plain number, which the session already carries for every post. A guest posts none and draws none; the host's machine does.

### Tests (Options, Tests)

- **Post a giveaway and draw it now**: the smallest giveaway posted for real and drawn at once, or a notice saying why not.
- **A rival tycoon gives a prize away now**: the first rival's prize paid from their worth, or a notice saying why not.

With Developer diagnostics on, a giveaway going up, its draw and a rival's each write one `Flare check (...)` line with PASS or the reason.

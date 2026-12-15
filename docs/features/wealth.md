# Wealth: gifts and the hospital's fast lane

## In a sentence

The player can give the people they know a gift, from flowers to a ridiculous one, and each person answers by who they are (most say thank you, a proud person is insulted by a grand gift from somebody they are not close to, a gold digger finds a small gift small, a romantic is moved, a kind soul is embarrassed), with all the gifts of a month giving a person at most ten points of affection and three of trust and a greedy person leaning for more weeks after a lavish gift; and at the doctor's desk of a hospital or clinic, when the wait is a real one, the game asks whether the player would pay to go in at once.

## Where the code is

- Folder: [`Scripts/Wealth`](../../Assets/Mods/RealLifeOverhaul/Scripts/Wealth/) (namespace `RealLifeOverhaul.Wealth`). It has no app and no page of its own: everything is done where the player already is. The call's gift is `Scripts/Social/PersonDialog.Wealth.cs` (with one line each in `PersonDialog.cs`: the menu's "gift", the birthday's present and the answer to a hint); a person's page is `Scripts/Social/PeopleDialog.cs` (History, Money, then "Something else"); the hospital's door is `Scripts/Home/DoctorFast.cs` with `HomeDirector.Routines.cs` and `WaitingRoomActivity.Minutes`; the wiring is `Scripts/Wiring/Wiring.WealthLinks.cs`.
- Option: "Gifts and a fast lane at the hospital" (`wealth`, on by default). Off: no "A gift" button, no hint, no question at the hospital's desk; what is in the save stays.
- Checks: EconomyCheck `--wealth` (`WealthChecks.cs`), and the same checks in the whole run.

```
WealthCatalogue            every figure, each with its unit and its reason
WealthRules (+ .Gift)      game-free: a person's temper, who the paid doors are shown to, the one answer to money offered, a gift's price, bar, answer, warmth and window, the hospital desk's day
WealthState, WealthStore   the records and the save line reallife:wealth (version 1)
IWealthWorld               everything the steps read from or do to the game: the cash, the clock, the cast, the texts, the one place for an ask
WealthDesk (+ .Gift, .Day) game-free: a gift from the first reason it is refused to the warmth it earns, the hour's look at who leans for more, Buy it and Not this time
WealthRules.Party, WealthDesk.Party, WealthDirector.Party   game-free: who takes a fee to come to a party (the one answer to money, kind PaidGuest) and the door the party's wiring asks
WealthKeys                 the locale keys of the lines that come in variants, and the one seeded pick
WealthDirector (+ Tests)   the timer (a second), the hour's pass, the save, the hospital's two doors, the tests
WealthTalk                 the gifts one at a time, in the game's own dialogue panel (a call and a person's page alike), and the answer to a hint
WealthGame                 the one file that touches the game: the cash through the mod's one booking call, the cast, the texts
WealthGuide                the entry in the feature list, the options row and the Guide's facts
```

## What the player does

1. **A gift on a call.** Press **Something else** until **A gift**. The gifts show one at a time, each with its price under the button and **Something else** for the next: flowers (25 at the start's prices), a present (60), a fine gift (250), a lavish gift (1,500) and a ridiculous gift (12,000). The person answers in their own words; only then is the money taken.
2. **A gift from a person's page.** In People, **History**, then **Money** (shown when the player can help them with money or give them a gift), then **Something else** until **A gift**. The page says how many gifts the player has given them and when the last was.
3. **A birthday.** On the day, the call's **Birthday** button first gives the remembered birthday as before. Its second step is the present, which is the second gift of the list (60), and **Something else** shows the rest. For somebody too far from the player to be given a present, and with the option off, it is as it was.
4. **A hint.** A greedy person who is given a lavish gift or more texts a few weeks later about something they cannot stop thinking about. Ringing them shows what it is and its price: **Buy it** (the same gift at today's price) or **Not this time**.
5. **The hospital.** At the doctor's desk of a hospital or clinic, on the game's own interact key, when the wait would be 20 minutes or more the game's question box asks whether to pay 60 (at the start's prices) to go in now. **Pay and go in now** opens the consultation at once (its fee is paid on top, as always). **Wait my turn**, and closing the box, open the waiting room.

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

## Paid guests at parties

The party's own page (docs/features/parties.md, "Paid guests, a hired crowd and a VIP table") asks Wealth one thing: whether somebody who said no to an invitation takes a fee to come instead. The answer is the engine's one table, kind `PaidGuest`: 50, 65 or 80 in 100 for an ordinary person at the three levels of pay, a proud one 20 points less, a gold digger and a greedy person more, a kind soul 15 less, and no offence band, so a fee never insults anybody. The roll is drawn from the party file's seed, the party's id and the person (`WealthRules.SaltPaidGuest`, a stream of its own), so the page's preview and the booking agree and nobody else's draw moves. Never family, never somebody the player is dating, never anybody under 21 (`WealthRules.Offerable`). Wealth books no money for it: the fee is part of the party's one cost, taken by `PartyDesk.Host`. The option is "Paid guests and VIP tables at parties" (`wealth_party`, on its page of options among the parties' own): off, `WealthDirector.PartyOn` is false and the party's bridges answer no. Checks: `EconomyCheck --party-paid`.

## Money

Every gift and the fast lane leave the wallet through `BizBooks.Book` only, in `WealthGame.PayNow`, and only from the cash over the investors' floor (the floor is `Wiring.GivingLinks.Reserved`, the same figure Giving reads). A refusal never costs money: the person answers first. Two transaction keys, each with its label: `reallife_transaction_wealth_gift` and `reallife_transaction_wealth_fast`.

## The save

`reallife:wealth`, version 1: `v=1^h:seed|lastDay|lastAsk^p:record;record`. A person's record is the person's place in the cast, the window's start and what it has given (tenths of a point), gifts taken, the day and tier of the last, hints made, the day the next is due and its tier, and the nos. A part this version does not know is kept as it was read and written back. Every figure is held inside its bounds and every number is written in the invariant culture. The seed is chosen once a save and kept.

## Going Public

The cast and the wallet are the player's own machine's, so gifts work in a session. Nothing new is sent. The hospital desk is the player's own wallet and time.

## The NPC side

The city's people do not give each other presents in the mod (the social life keeps how each person stands with the player and nothing between two of its people), and the rival tycoons' gifts are Giving's. Nobody else queues in a waiting room. So there is no NPC side to a gift or to the fast lane.

## Tests (Options, Tests)

- **Give the chosen person each gift in turn**: the next gift they are shown, with real money, and their answer.
- **Have the chosen person hint at a gift**: the hint goes out now and the call answers it.
- **Ask the hospital desk's fast lane question now**: the game's question box as the desk puts it, with nothing taken.
- **Put gifts back as before the tests**.

With Developer diagnostics on, every gift, every hint, every no and every offer at the desk writes one `Wealth check (...)` line with PASS or the reason.

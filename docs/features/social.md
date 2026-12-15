# Social life

## In a sentence

Up to 400 people the player knows (Mom, an old friend, and everybody met in the street, at work, online and at evenings out), things to do with them, texts and calls, and the morning paper, the City Ledger.

## Where the code is

- Folder: [`Scripts/Social`](../../Assets/Mods/RealLifeOverhaul/Scripts/Social/). Flare, the city's social media app, is in its [`Flare`](../../Assets/Mods/RealLifeOverhaul/Scripts/Social/Flare/) subfolder.
- Read first: `SocialDirector.cs` (load and save, the one scene), `SocialModel.cs`, `SocialRules.cs` and `SocialState.cs` (the records, the rules and the save, game-free) and `SocialCatalogue.cs` (names, outings and every line).

| File | What it is |
| --- | --- |
| `SocialModel` | the cast's records, the plan, what waits for an answer: game-free |
| `SocialRules` | stages, what things are worth, neglect: game-free |
| `RomanceRules` | who the player can fall for: the sex they are interested in, an age inside the window the two age options set: game-free |
| `SocialInterests`, `SocialFriendsRules`, `SocialFriendsStore` | what each person is into, hints, the quiz of meeting their friends and what it is worth, their save: game-free |
| `SocialImpression` | first impressions: trust at a first meeting from the player's name: game-free |
| `SocialHintGame`, `SceneQuiz`, `SocialCardText` | the hints in chats, texts and the People page; the quiz in the dialogue panel; the figures on a card |
| `SocialState` | the social part of the save: game-free |
| `SocialCatalogue` | names, jobs, traits, outings, every line anybody says: game-free |
| `SocialLife` | what happens between the player and a person, with its consequences in the game; the optional links (ISocialLaw, ISocialWellbeing) |
| `SocialDirector` | load and save, the one scene; its parts `.Contact` (who gets in touch, the day's round), `.Meetings` (people on their way), `.Lose` (losing touch, a full cast making room), `.Plan` (the plan, the phone ringing), `.Scene`, `.Ui` (the card, the prompt, the marker) and `.Tests` |
| `SocialHooks` | the calls other features make into the social life |
| `SocialScene` | the base of a scene: talking face to face, walking off |
| `MeetScene` | somebody walks up |
| `OutingScene` | a plan kept, with parts `.Meeting` (getting there, hello), `.Walk`, `.Ride`, `.Boxes` (helping them move) and `.After` |
| `PersonDialog` | the call to or from a person; its parts `.Composer` (a topic answered in the player's own typed words) and `.CallBack` (a call back opens on what they just texted) |
| `SocialFollowRules`, `SocialFollowCatalogue` | a call back: which text it opens on, the subject of every text that reaches a person's thread, its line and answers; the day after an outing: game-free |
| `SocialComposerRules` | when a call's topic is typed, what typed words are worth, what they say (its parts `.Reading` and `.Words`: the words of all nine languages) and what that gets back, which lines go on RLO Texts' card: game-free |
| `SceneDialog` | the conversation in the street; SceneTalk |
| `PeopleDialog` | the People page |
| `SocialTalk` | topics from what happened |
| `SocialPhone` | contacts, the paper's desk (LedgerDialog) |
| `SocialCast` | the two characters, wearing the look of whoever they stand for |
| `SocialBody` | the player's own body in a scene: held, a gesture, a cup, a box |
| `SocialPlaces` | venues by business type, streets, places to wait, walk in from and walk off to |
| `News` | the log any feature reports to (News.Report), and the desk that writes the paper |

## How it talks to other features

- Any feature reports to the paper with `News.Report(kind, where, detail, amount)`; see [The City Ledger](#the-city-ledger-news).
- The social life asks the law and the home through `ISocialLaw` and `ISocialWellbeing` (`SocialLinks`), filled in by `Wiring/LifeLinks.cs`.
- Networking ([networking.md](networking.md)) is told who is met and by whom (`SocialLinks.Met`), says what somebody does as they are met (`SocialLinks.Position`), hears of the day's round (`SocialLinks.DayDone`) and puts its favour first under Something else on a call and its lines on the People page (`SocialPhone.Network*`), through `Wiring/Wiring.NetworkLinks.cs`.
- Family takes the partner from here (`Wiring/FamilyLinks.cs`), Justice a close friend for court and prison visits, Travel a companion for a trip.
- Flare's links are `Wiring/FlareLinks.cs`, `FlareLiveLinks.cs` and `FlareInviteLinks.cs`; see [Wiring](../reference/wiring.md).
- Flare's moments are drafts of the player's own life (`FlareSource`, drafted in `FlareDirector.Milestones` each hour or by `FlareDirector.Happened`): photos, outings, a promotion or a new job, a degree at the ceremony or the day after a missed one, a diploma or certificate of the mod's (told as it happens, `CareersBridges.Finished`), one of the game's own seven diplomas (the food safety course, auto mechanic, Basic Management, market demands, headquarters, office businesses and product manufacturing: `FlareGame.DiplomasDone` is read once an hour and `FlareRules.DiplomasNew` finds the bits not seen before, kept in `FlareFile.DiplomaSeen`, so an account or a diploma from before is no news and one finished late at night or just before a save is not missed), a car bought (any `ba:transaction_vehiclebought` since the last hour, `FlareGame.CarBought`, read up to the minute `FlareFile.CarSince` that the save keeps), an engagement or a wedding (`FamilyBridges.Wed`), the partner moving in (`FamilyBridges.Moment`, kind 0: `FlareSource.MovedIn`), a child born or adopted (`FamilyBridges.Moment`, kinds 1 and 2: `FlareSource.Parent`, Arg 1 for an adoption, told when the child's name is final, never for a birth the player missed), and a business's opening. A business's opening is drafted in the first hour it is open for custom (`FlareRules.ShopOpening`, kept in `FlareShopSeen.Opened`), not when it is taken on. They are the player's alone, and the player's own are the only ones shared in a Going Public session (`FlareNetShare.GuestSource` takes sources up to `LastSource`). Rival tycoons post by their own rules. A friend who follows the player posts about a day in 300 of 1,000 (`FriendPostChance`), and 40 of 1,000 of those posts (`MilestoneChance`, on rolls of its own from the account's seed) are a milestone of the friend's own, `LifeTopic.Milestone`: a new job, a car, a course finished or a flat, in two wordings each. These stay in the player's own feed and are never shared.

People the player knows, things to do with them, and a morning paper (`Scripts/Social`).
Everything is on the street or on the phone: the cast is never put indoors (the game loads an interior as a place of its own), so an outing at a business is played to its door and from its door, and the time inside passes with the game's own time machine.

## The cast

A save starts with eight people (`SocialRules.BaseCast`), rolled once from a seed and then stored whole (name, look, traits, job, district, free hours, birthday), so a later change to the name lists renames nobody.
One per way of meeting:

| who | met | how |
|---|---|---|
| Mom | known from the start (the contact `reallife-mom` the mod always had) | family: never less than a friend |
| Alex | known from the start (`reallife-friend`) | an old friend |
| six others | walking up to the player in the street | after leaving a gym (35 %), after a job shift that paid (30 %), after the second coffee bought at a cart (50 %), outside the player's home (15 %) or own shop (20 %), after a `ModState.Helped` moment (60 %); or brought along by a friend |

Once a place's first person is met, the place keeps bringing somebody new (`SocialDirector.Newcomer`, rolled by `SocialCatalogue.MakeNew` from the cast's seed and the slot, `SocialRules.SlotSeed`), and so do meetings online, at an evening, through a friend or a roommate, in the street and on Flare, up to `SocialRules.MaxCast` (400) people a save.

A new person is made only when they are about to be met, with a full name nobody of the cast has (each name is one contact); one made but not met is the next met from that place.
A new face comes at most once a game day (`SocialRules.MeetGapDays`).

With a big cast only the circle gets in touch of its own accord (`SocialRules.InCircle`): family, a partner, anyone met in the last 14 days and the twelve closest (`SocialRules.CircleBar`).

The others are kept and can be called, but never text, ring, wish their own birthday or drift away with a notice; with twelve or fewer met everybody is in the circle, as before.
The chance an hour that somebody gets in touch grows with the circle and stops at twelve (`SocialRules.TextChance`).

Flare's friends follow and like posts by a bit each, so only the first 31 people of the cast can follow the player there.
Whoever comes walks in from pavement out of view, stops in front of the player, waves and waits to be spoken to (45 s; they follow a little if the player moves on, then give up).

The conversation is the game's own dialogue panel with both of them facing and talking (`talk_a` / `talk_b` in turn); "Swap numbers" puts them in the phone as a contact whose id is their name.
A look is the game's own appearance system run from the person's seed (`AppearanceSetter.RandomizeElements(gender, skin, casual, seed)`), so Dana looks like Dana every time; `SocialCast` has two bodies at most and rebuilds one only when it is needed for somebody else.

## Losing touch (`SocialDirector.Lose`)

A player who met everybody early asked for a way to lose an acquaintance; with every slot taken, asking for a number in the street only ever got "maybe next time".
A person's page in People has Lose touch under More about them (`PeopleDialog.LoseTouch`).
When somebody cannot go, the page says why, the first reason that holds (`SocialRules.LoseBlockOf`, its lines `SocialCatalogue.LoseBlocks`):

| reason | why |
|---|---|
| family (Mom) | family stays, however long it has been |
| the old friend (Alex) | the phone's own friend contact, which the mod had before the social life |
| dating or a partner | that ends with a talk (`SocialRules.BrokenUp`), not by drifting apart |
| lives with the player | a roommate, somebody answering the roommate notice (`SocialLinks.LivesWith`), or a partner who moved in |
| a plan | a plan with them, or them out with the player, dropping by or bringing somebody along now |
| money | the player owes them, or they owe the player |
| Flare | one of Flare's influencers is one of the cast (`SocialLinks.OnFlare`, `FlareCast.IsOne`) |

No feature makes a social person an employee or a boss, so neither is a reason.
Otherwise the call ends and the game's own question box asks (`SocialDirector.AskLoseTouch`, through `Core/GameConfirm`, as the game's Contacts app asks before it deletes a contact).
A yes (`SocialDirector.LoseTouch`) takes their contact and thread off the phone as the game's own delete does (`SocialPhone.Remove`), lets Flare go of them (`FlareRules.Forget`: their posts and replies and the player's replies to them, drafts about them, tags, likes and the follow) and RLO Texts of what they remembered, and puts somebody new into their slot, rolled from the one who leaves (`SocialRules.ReplaceSeed`, `SocialCatalogue.MakeRolled`), not met yet, to be met where they would have been.
The slot keeps its number, so nothing else of the save changes shape: the first eight stay in the record every version reads, and an older version reads the newcomer as somebody still to meet.

Once all `SocialRules.MaxCast` (400) slots are taken and everybody is met, the acquaintance longest without a word who drifted away at least `SocialRules.DriftLoseDays` (60) days ago, and whom nothing holds, goes by themselves when somebody new is wanted (`SocialDirector.MakeRoom`, `SocialRules.LongestDrifted`), with a notification; not with "Relationships fade" off.
With nobody to make room, the cast is full: a street talk that went well ends with "You seem to know half the city already" (`StreetLine.NumberFull`) and the game's notification says to lose touch with somebody first, and People says the life is full.

## Asking somebody's age in the street (`StreetAsk.Age`)

A player asked to ask people in the street how old they are, as they can ask what they do, rather than read it on the People page afterwards.
Street talk offers "How old are you, if you don't mind me asking?" (or "Can I ask how old you are?", by the person's seed) as it offers what they do: from the start among the rest, and as a follow-up after what they do (after whether they like it), their name and their work (`StreetRules.FollowUp`). Typed words ask it too ("how old", "your age", "what year were you born": `StreetSay`). It is asked once a day (`StreetMemo.AgeTold`); asked again by typing, they repeat the number (`StreetLine.AgeAgain`).

The answer always says the age, so it is never a refusal to be asked round again (`StreetRules.AgeLine`, `AgeRapport`):

| who | answer | rapport |
|---|---|---|
| most people | plainly (`AgeGive`), or, the playful and the cheeky and anybody with a sense of humour once the talk is warm (score `AgeTeaseFrom`, 2), after making the player guess (`AgePlayful`) | +1 |
| the careful and the envious (`StreetRules.AgeForward`), until the talk is warm (score `AgeForwardWarmAt`, 2) | shortly ("That's a bit forward. 41, if you must know.", `AgeCool`) | -1 |
| ...once it is warm | plainly | 0 |
| anybody cool to the player (score under `AgeCoolBelow`, -1) | shortly | 0 (-1 if they find it forward) |

The number is the person's real age as the mod holds it: the figure's own (its look's age in days, `StreetGame.Age`, kept within the cast's 18 to 85), and for somebody the player already knows, the People page's (`StreetBridges.AgeOf`, `SocialTalk.AgeOf`). Met in the street, the age they gave is the one their People page shows: `StreetLinks.MeetInStreet` now makes the age true from the day they were met (`SocialPerson.AgeDay`), where a seat rolled on the first day used to add every birthday since.

The answers are written lines in every RLO Texts pack (`StreetCards.Aged`): no data version has a card for them, and adding one to data v6 would change the contract the shipped packs were trained on. A card belongs to the next data version.

Test: Options, Street talk, "Street talk: ask the nearest passer-by their age" (`StreetDirector.TestAge`) stops the nearest person within 8 m with time to talk, today's answer forgotten, and the blue button asks their age. The answer writes `Street talk check (age)`: the age said and how, and for somebody the player knows the People page's age, PASS or FAIL; swapping numbers afterwards writes the same check against their new People page.

## The age in a talk's header (`TalkAgeRules`, `TalkAgeGame`)

A player asked to be able to know how old somebody is when talking to them (15 Nov 2026: "you never know if you are talking to a 70 years old grandma ... or a 20 years old college student"). The header of a talk with a person now says it, in the game's own panel and on the RLO interface.

| talk | what it says |
|---|---|
| a call or a face-to-face talk with somebody the player knows (`PersonDialog`, `SceneDialog` once they are met) | their exact age, the one People shows (`SocialTalk.AgeOf`): "34 years old" |
| street talk with a stranger (`StreetDialog`) | the ten years their age falls in, "in their twenties" (`TalkAgeRules.BandKey`: the late teens, then each decade) |
| ...once they have said how old they are (`StreetMemo.AgeTold`), or are somebody the player knows | the exact age, the figure asking gives (`StreetDirector.AgeShown`) |

Both come from the person's own age in the mod's data, never from the figure on screen, so the header agrees with what asking gives; nothing about how ages are made changed. The header is the game's own: a page of the mod's dialogs that is a text page gets the key `reallife_talk_head` ("{who}, {age}") from `Guard.Entry` (`TalkAgeGame.Mark`), and the values go into the panel's header label a frame later (the page fades in over a second, so nothing raw shows). A talk's constructor shows its first page before the game sets the controller's dialog, so it holds `TalkAgeGame.Making(this)` meanwhile. The RLO interface's conversation (`DialogScreen`) names the person as it always did and puts the age under the name, before where the talk is held. Every talk the mod runs with one named person whose age it keeps has the header: street talk (and the vendors at carts, `StreetDirector.TalkTo`), calls with people (`PersonDialog`), meetings, introductions and outings (`SceneDialog`), the partner's call (`PartnerDialog`) and every face-to-face talk with the partner (`FamilyDialog` opened with their character beside them, or for a ring, the wedding planner, a wedding day's talks: `FamilyTalk.Open(..., partner: true)`; the age is People's through `TalkAgeGame.Partner`, wired in `FamilyLinks`, or their look's where Social keeps none), and the flatmate's call and talk at the flat (`RoommateCallDialog`, `RoommateDialog`, the age the mod keeps for them). Not headed, because the mod keeps no age for the person or there is no one person: the in-laws, the Family page and the fridge board, Mom's and Alex's plain calls with Social off, the household staff's menu, and the firms' and services' desks (the bank, the doctor, the recruitment agency, the builder, the driving school, the city hall, the legal counsel, the taxi, the garage, the travel agent, the hotel desk, a rival's greeting). The mod draws no hover or greeting card of its own for a person on the street or one the player knows (the person's card on the kit is an employee's at their station, whose age the game keeps), so there is none to change.

Cost: a string and one short coroutine per page of a talk with a person; nothing a frame. Checks: EconomyCheck `--age-driver` (`AgeDriverChecks.cs`).

## Who the player can fall for (`RomanceRules`)

Players found that the people they could ask out were often twice their age, that more men than women came up whatever they were, and that asking out worked for one character and not for another.
The cause was one roll.
Whether somebody "could become more than a friend" (`SocialPerson.Compatible`) was made when the person was dealt, from a coin flip and an age under 50, so it ignored their sex, the player's wish and the player's own age.
A person met as a street figure or a Flare face kept it while their sex and age were replaced by the figure's (up to 64 in the street, 82 on Flare).
A stranger's answer to a flirt in the street was a second, unrelated roll (`StreetStranger.Compatible`, adults 21 to 60) that never reached their record, so a warm answer to a flirt could be followed by no Ask them out, ever.
The sex roll itself is even: about half of everybody dealt is a woman (EconomyCheck `--romance`: 18,000 people of first casts and 16,000 later ones for each wish), so nothing deals men more often.
What a player sees is a first cast of six, where four of one sex is common, and a roll for being open that did not care which.

One rule now judges everybody, every time it is asked (`SocialRules.Romantic`, game-free; `SocialLife.Romantic` asks it with the player's wish and age of today):

| they are | rule |
|---|---|
| open to a romance | `SocialPerson.Compatible`: a roll made when they were dealt, or (a street figure) talked to; nothing else about them follows from it |
| of a sex the player is interested in | the option **Who you are interested in** (Options, Friends and social life; `family_interest`, saved under the id it had as Family's option; anyone by default): `RomanceRules.SexFits`, a woman for "women", a man for "men", everybody for "anyone" |
| inside the player's age window | `RomanceRules.AgeFits`: an adult (`AgeLeast`, 18) at most `RomanceRules.Younger` years under and `RomanceRules.Older` years over the player's age in years (`SocialLife.PlayerYears`), their age being the one the People page shows today (`SocialRules.AgeOn`); with the player's age not known nobody is ruled out for it. Both sides are 8 (`AgeGap`) unless the two options below move them |

The gap is the one the city's own people pair up by (`Population/LifeRules.AgeGapMost`, which `RomanceRules.AgeGap` reads), so the player is held to what the city's couples keep.
They pair only within it, and a few in a hundred are of the same sex (`LifeRules.SameSexShare`), as the player's "anyone" allows.
EconomyCheck runs the population for two years and holds every couple, generated and formed, to the gap.

Where it is asked:

- **The phone.**
  Ask them out is offered only to a friend or closer the rule allows (`PersonDialog.Menu`), and asking decides by it (`SocialRules.WouldDate(person, romantic)`), then by affection 60 and trust 45 as before.
  A person's page in People (`PeopleDialog.Page`) says "They could be more than a friend." while the player has no partner and the rule allows, so a player who cannot move on from friends can see who can.
  Somebody the player is already dating or with is never parted from them because the rule would now say no: only affection and trust end it.
- **The street.**
  A stranger is open with `StreetRules.CompatiblePercent` (45 in a hundred), of any age.
  `StreetRules.Romantic(stranger, facts)` weighs their sex and age against `StreetFacts.Interest` and `PlayerAge`, which `StreetLinks.Facts` fills.
  The flirt is on offer only for people of the sex the player is interested in (`StreetRules.Offered`) and works only with somebody the rule allows (`StreetRules.Answer`); typed flirting at anyone else gets the usual no.
  A stranger who swaps numbers brings their roll (`StreetMeet.Compatible`, set on the record in `StreetLinks.MeetInStreet`), so what the phone allows is what the talk showed.
- **Flare.**
  `FlarePerson.Compatible` is the rule's answer (`FlareLinks.People`): a post that tags somebody the player could fall for makes a partner jealous, as before.
- **New people.**
  `SocialCatalogue.MakeCast`, `MakeNew` and `MakeRolled` take the player's age and wish (the load of a new cast, `SocialDirector.Newcomer`, losing touch with somebody), and whoever is open to a romance is made to fit (`FitToPlayer`): of the sex the player asked for when the caller left the sex open, and of an age one year inside the gap, from 7 under the player's to 7 over it (`RomanceRules.AgeNear`, `AgeMargin`; never under 18).
  Never on the gap's edge: the person's birthday and the player's are different days, so somebody made exactly 8 years away would be 9 years away from their birthday to the player's, and out of the window for part of every year, with Ask them out and the People line going and coming back.
  Somebody rolled on the edge is made again like somebody beyond it (`RomanceRules.AgeSteady`), so nobody the mod makes for the player ever leaves the window at a birthday (EconomyCheck `--romance` runs three years of days for every pair of birthdays).
  The age is rolled from the person's own seed on a stream apart, so no other roll of the cast moves: a cast dealt without the player's age and wish is the cast every version dealt, and the first eight still hold at least two people open to a romance.
  Everybody not open is a man or a woman as the roll fell, whatever the wish, so the world is not all one sex.
  When the caller asks for a man or a woman (a figure in the street, a face on Flare), that is who they are.
- **A face met.**
  A seat of the cast that takes the age of a face (a stranger who swaps numbers in the street, a city person who says yes on Flare, a roommate who moves in) takes it as of the day it is taken, through `SocialRules.SetAge`: `SocialPerson.Age` is years on `AgeDay`, and an age set alone would leave `AgeDay` on the day the seat was dealt, with every birthday since added to an age that is already today's (a woman of 30 on Flare shown as 40 on People, out of the window of a player of 28).
  `StreetLinks.MeetInStreet`, `FlareInviteLinks.MeetOnline` and `RoommateLinks.MakeFriend` all call it, and EconomyCheck reads the wiring for any other place that sets a person's age alone.
- **Saves.**
  Nothing in a record is changed or saved for it: people already in the cast are judged as they are today, so one who does not fit the player is a friend only (an heir who takes over, an older player and a changed wish work the same way).
  Going Public: nothing here is shared or sent; the wish, the player's age and the cast are this machine's.

Not changed: Family's own stand-in partner (the "Someone special" contact while Social does not keep the partner) is still 24 to 37, drawn from its seed, but follows the wish (`Partner.Meet(Settings.FamilyInterest)`).

Self-check (Developer diagnostics): `Social check (romance)` for each new person open to a romance, with their sex and age, the player's and the wish, PASS or FAIL.
The test "Move the chosen person one stage closer" (`SocialDirector.TestAdvance`) asks the same rule before it starts a dating.

## The pace of a relationship (`SocialRules.StagePace`)

A player (27 Nov) found every stage from dating to the wedding far too long and asked to finish each in a day; the owner promised a slider.
One option under Friends and social life, **Days a stage of a relationship takes, at most** (`romance_stage_days`), from 1 to 21 (`StageDaysLeast`, `StageDaysMost`), 21 by default, which is every wait as it always was.

- `SocialRules.StageDays` holds it; only `StagePace(days)` moves it, kept between 1 and 21. `Settings.RomanceStageDays` is the saved option, handed over when the settings load, by the slider and by `SocialLife.ApplyWindow`.
- `Paced(full)` is a wait at the full pace kept to the option: dating to partner `PartnerDays` (14), the dates asked `PartnerDates` (4, never more than the days), moving in `MoveInDays` (21), asking out again `AskOutGapDays` (5). Family's own: `FamilyBalance.MoveInDaysTogether` (7), `ProposeDaysTogether` (14), `ProposeAgainDays` (7) and the three wedding dates `WeddingLead` (7, 14, 21 ahead, kept to the option times their place, so a short pace offers 1, 2 and 3 days).
- The figures follow (`Earnable(floor, full, days, perDay)`): a stage asks no more than the stage before asked plus what its days can earn, `DayAffection` (8) and `DayTrust` (3) a day, so at one day official asks affection 68, trust 48 and one date, moving in trust 73, and from 9 days up nothing is different from before. The check `--love-stages` shows that three of the poorest outings and a chat earn more than a day's figures.
- The People page's next step, the call's waits ("ask me again in N days") and the Guide's facts all read these values. The city's own couples and the rivals do not read the option.

## Why Ask them out is missing (`SocialRules.AskOutWhy`)

A player (29 Nov) had a close friend at affection 100 and trust 94, single, with the sex and age options fitting, and Ask them out never appeared.
The rule was not wrong: half of everybody is rolled not open to romance when they are made or met (`SocialPerson.Compatible`), and nothing said so.
`AskOutWhy` is the one rule behind the menu (`LoveHooks.MayAskOut` is "no reason holds") and gives the first reason that holds: together, not open, the sex option, the age options, with a partner and the second-relationship option off (or a second already), not yet a friend.
`LoveHooks.WhyLine` makes it one plain line (`reallife_social_why_*`): the People page shows it where it shows "They could be more than a friend", and the call shows it under the greeting. Both are dialogue text, so the old interface and the kit show it alike. Family and somebody not met get no line.

## The age window (`RomanceRules.Window`)

A player (24 Nov) asked for "a slider for age range limit in case some people find it too broad or too narrow".
Two options under Friends and social life, beside "Who you are interested in": **Partners younger than you, at most** (`romance_younger`) and **Partners older than you, at most** (`romance_older`).
Each is in years, from 2 to 25 (`RomanceRules.WindowLeast`, `WindowMost`), 8 by default (`AgeGap`, the gap the city's couples keep), so nothing changes for a player who leaves them alone.

- `RomanceRules.Younger` and `Older` hold the window; only `Window(younger, older)` moves it, and it keeps each side between 2 and 25 so a saved value from nowhere never rules everybody out.
  `Settings.RomanceYounger` and `RomanceOlder` are the saved options.
  `SocialLife.Interest` (asked beside the wish and the player's age by every judge: the cast, a new person, the street, Flare, the People page) hands the options to the rules (`SocialLife.ApplyWindow`), so a value moved by a preset or a reset is never stale.
- `AgeFits`: an adult, at most `Younger` under and `Older` over.
  `AgeSteady` and `AgeNear` keep everybody the mod makes for the player one year inside each edge (`AgeMargin`), each side by its own number of years, and never under 18.
  `FitToPlayer` draws a person made on or past either edge again, from their own seed on the stream it always used.
  Overloads take the window as arguments, for the checks.
- Somebody already dating the player, or with them, is never parted by a narrower window: Ask them out is the only thing that reads it, and only for somebody the player is not with.
- The city's own couples (`LifeRules`, `AgeGapMost` 8) are not the option's business.
- Checks: EconomyCheck `--romance` (`RomanceWindowChecks.cs`) runs fourteen windows, asymmetric ones among them, over every pair of birthdays for three years, the cast, new people and the redraw.

## Meeting the friends as a game (`SocialInterests`, `SocialFriendsRules`, `SceneQuiz`)

A player (26 Nov) asked for hints to be dropped in dates and for the friends to ask what the player and the person have in common, right answers giving big trust gains and wrong ones the opposite.

**How "Ask to meet their friends" played before.** `PersonDialog.Introduce` was offered to a friend or closer while anybody was left to meet (`SocialDirector.AnyStranger`), and needed trust 40.
It queued an introduction (`QueueIntroduction`): the next time the player was on foot in the street the person walked up with somebody of the cast not yet met (a real cast member, or a new one made by `Newcomer`) chosen by `SocialFriendsRules.Bring`: of the sex the people met so far have fewer of (Mom not counted; on a tie by the day), never somebody the player turned down in the last 30 days, whoever brought them (`SocialPerson.TurnedAwayDay`, saved in `reallife:social_friends`; set when the player brushes them off, leaves without swapping numbers or leaves the offer unanswered), and `MeetScene` (Kind.Introduction) ran `SceneDialog`: the friend says who they are, the new person says hello, the player is warm, cool or brushes them off, and swaps numbers.
It gave the person trust and affection for it (`Change(1, 2, 1)`, the memory `Introduced`) and the new person the usual first figures.
Texts of "I want you to meet" (`TextIntro`) queue the same thing.

**Interests.** Each person has nine things (`InterestKind`: a show, a hobby, a sport, music, a dream trip, a food loved, a food hated, a plan, a pet hate), twelve to be for each kind.
They are never saved: `SocialInterests.Roll` makes them from the person's seed (`SeedOf`, kept in `SocialPerson.InterestSeed` once used, so a new look never changes them) with a generator of its own (`InterestSalt`), so no other roll of the cast moves and a save made before it gets its people's things when it loads.
What is saved is which kinds the player has heard (`SocialPerson.Heard`, a bit each), when (`InterestHintDay`), the last introduction (`IntroDay`) and the quizzes (`Quizzes`, `QuizBest`), in the key `reallife:social_friends` (`SocialFriendsStore`; nothing is written for a player who never uses it).

**Hints.** With the option **Meet the friends quiz** on (`friends_quiz`, on by default) people let one thing slip at a time (`SocialHintGame`): after the opening line of a chat on an outing (`SceneDialog.Chat`) or a call (`PersonDialog.Chat`) through one call, `SocialHintGame.Weave`, and now and then as a text of their own in the day's round (`SocialDirector.Contact`).
Chances: 0.30 an outing chat, 0.22 a call chat, 0.14 a text on a day they would text about something ordinary; one a day a person; nothing from a stranger, three kinds at most from an acquaintance, six from a friend, all nine from anybody closer.
The first time ever a notice says where it is kept; the People page's person page has a section "Things you know about them (n of 9)" (`SocialHintGame.KnownLines`), and nothing of it with the option off.

**The quiz.** When the friend is there to make the introduction and the option is on, `SceneTalk.QuizFor` makes a `SocialQuiz` and `SceneQuiz` plays it in the game's dialogue panel (so both interfaces show it) between the friend's introduction and the new person's own hello: three questions about the person, each about another kind, each with three answers (the panel's three buttons), one true.
A kind the player heard is shown as known ("You remember ... mentioning it: ..."): a sure answer.
The player may say "Maybe another time", which plays the introduction as it was.
Each answer changes the person's figures at once and is told by the friends' banter (eight right and eight wrong lines, four for a sure answer).

| | familiarity | affection | trust |
|---|---|---|---|
| a right answer, at a friend | +1.5 | +3 | +4 |
| a wrong answer | +0.5 | -2 | -3 |
| three right, on top | +2 | +4 | +4 |
| three wrong, on top (they laugh) | +2 | +4 | 0 |

At a close friend everything is worth a quarter more, at somebody dating or a partner half more (`Stake`).
Three right is the memory "You knew them better than their friends did" and the perfect lines; none is "a lovely disaster" with its own lines and memory.
The verdict page then carries the person's own reaction (four lines for each score).
The new person's first standing from the answers (`SocialFriendsRules.Standing`, added to the figures they start with if numbers are swapped): three right +10, +10, +8; two right +5, +5, +4; one right nothing; none affection +4 and trust -4.
A card like an outing's follows (`SocialCardText`, `MeetScene.QuizCard`): the answers right, the three figures with "(44 of 45 for dating)", and the first standing.
Who it is open to: a friend or closer (what the button already needed) with trust 40, once every `IntroGapDays` (10) game days a person; with the option off there is no wait and the words are the old ones.
If there was no room for two on the pavement the new person comes alone and there is no quiz.

**Probe.** None; the rules are game-free and checked offline (`--friends29`, `Friends29Checks.cs`).

## First impressions (`SocialImpression`)

A player (26 Nov): "Some trust should be inferred from your reputation."
Whoever the player meets, in any way (every one goes through `SocialLife.Meet`; the cast's first eight and a roommate who moves in are not first meetings), starts with trust moved by what they could have heard, from the mod's own measures through `SocialLinks.Repute` (`LifeLinks.Repute`): Law's public standing and record (`Standing.Public`, `HasRecord`, `Charged`), Standing's recognition, integrity (charity and good deeds raise it, bribes lower it) and scandal, and the Flare followers.

| factor | trust |
|---|---|
| public standing above 55 / below 55 | +1 for each 9 points (up to +5) / -1 for each 11 points (up to -5) |
| renown (recognition 35, 55, 75), when the standing is 55 or more / under 40 | +1, +2, +3 / -1, -2, -3 |
| Flare followers 200 / 2000, unless the standing is under 40 | +1 / +2 |
| integrity 60, 75 / 40 or less, 25 or less | +1, +2 / -1, -2 |
| a record / an open case / a scandal | -3 / -1 more / -3 |

The sum is held to -10 and +10 (`SocialImpression.Most`).
A short line says it when numbers are swapped ("Your name gets around: Trust +6", "{first} has heard about you, and not the good parts: Trust -5").
The option **First impressions follow your name** (`social_first_impressions`, on) switches it; off, a first meeting gives exactly the figures every version gave (`SocialImpression.Start`).

## The relationship model (`SocialRules`)

Per person: familiarity, affection, trust (0 to 100), today's mood, last contact, up to six memories, what they would like to do.
The People page (`reallife-people`, a contact that is called) shows all of it.

| stage | reached when | lost when |
|---|---|---|
| acquaintance | numbers were swapped | (drifts: familiarity under 8 and ten days without a word; a call brings them back) |
| friend | familiarity 30, affection 30, trust 20, two things done together | any of the three 10 below that |
| close friend | 60 / 60 / 55, five things done together, known ten days | any of the three 10 below that |
| dating | asked on the phone; they say yes at affection 60 and trust 45, only somebody the player could fall for ([the rule](#who-the-player-can-fall-for-romancerules); about half of a new cast of six are open to it, never fewer than two), one at a time | affection under 35 or trust under 25: they end it |
| partner | asked; yes at affection 80, trust 70, fourteen days of dating and four dates | as above |
| living together | asked; yes at trust 85 and twenty-one days as partners. Text and state only: a daily mood, their texts | with the break-up |

Worth: a first chat of the day +3 familiarity, +2 affection (half as much again face to face; +1 more if they texted since yesterday and the player is getting back to them).
A warm answer +1.5 affection, a curt one -2.
An outing +6 to +8 familiarity, affection by how much it is their kind of thing (0.7 to 1.4), +2 to +5 trust; on time +2 trust.

Over 20 game minutes late -3 trust, -2 affection (twice that for somebody punctual, nothing for somebody who runs late themselves).
Late is counted from the game minute the player first stood at the place or within 11 m of whoever waits there (`OutingScene.NotePlayer`, `SocialDateRules.LateBy`), never from the hello or from when the other turned up: somebody who arrives after the player, by their own time or because they took long to be put out, never makes the player late, and the player who has been there is not sent the "where are you" text.
Not turning up within 75 minutes -12 trust, -10 affection and a text; when the player was at the place in time and the other never appeared, nobody is stood up and the plan is off with "could not make it" (`SocialDateRules.StoodUpByPlayer`).
Calling a plan off -1 / -1, at under an hour's notice -4 / -3.
A favour done +8 trust, +4 affection.
A rough day or no free hour of theirs ends a call about plans with their line; for an adult who is not family, not the player's partner or somebody they are dating, that line has a second button, **Make it worth your while**, and three offers of money for their time ([Wealth](wealth.md): 50, 150 and 500 at the start's prices), answered by who they are; a yes goes on to the plan, found at an hour even if it is a work hour (`SocialRules.FirstSlot`'s `ignoreWork`, never in their sleep), and the money leaves only when the plan is made. A birthday remembered +8 affection, +3 trust, forgotten -4. The present on the day is the second of [Wealth](wealth.md)'s five gifts (60 at the start's prices, +4 affection and +1 trust before who they are), and "Something else" shows the others; a gift is "A gift" in the call's menu, and a greedy person's hint at one waits in the one place for an ask (`SocialOffer.Wealth`, 102) and costs nothing if it is never answered.
Being arrested -4 trust with everybody (family -2, the supportive -1).

A favour asked -2 trust, a third within a week -5 and a refusal.
Borrowed money not returned in ten days -10 trust.
Neglect: after 3 (partner), 4, 7 (friend), 10 (close friend) or 6 (Mom) days without a word, -1 familiarity, -1 affection, -0.5 trust a day.
With "Relationships fade..." off nothing is ever lost.

The Law feature is asked only through `ISocialLaw` (`SocialLinks.Law`, null until somebody sets it): with a record and a reputation under 60, people who are punctual, careful or reliable lose 0.3 trust a day.
The Home and health feature is told through `ISocialWellbeing` (`SocialLinks.Wellbeing`, null likewise): stress down after a good outing, a meal eaten.

## Things to do together (`OutingScene`)

A plan is agreed on the phone (they offer what they would like first, then the rest; a place within 1.8 km is found then and named; two times are offered from their free hours and the place's): one plan at a time, saved.
The place and the hour are found together (`SocialLife.PlaceAndHour`): the place must be open for the whole outing by its business's own week of hours (`SocialPlaces.OpenFor`, `SocialRules.OpenThrough`), another of the nearest is taken when one is shut, up to eight of their free hours are tried, and with every place of the kind shut they put a walk forward instead (`reallife_social_plan_shut_walk`); the second time offered is open too. Flare and street invitations find theirs the same way.
An hour before, a reminder and the plan on screen with a marker (the game's own guider, so it is on the city map too).

They may cancel by text beforehand (5 % plus traits, mood and rain; never the reliable) and would still like to another day.
They arrive on their own time (the punctual early, the late late: `SocialPlan.Arrives`, a time of its own a few minutes before or after the one agreed) and, if the player is there first or would see them appear, walk in from out of view; otherwise they are waiting.

See  [Arriving, and what holds a scene up](#arriving-and-what-holds-a-scene-up).

| outing | where (the game's business types) | a head | inside | needs |
|---|---|---|---|---|
| coffee | coffee shop | 6 | 25 min; both come out with a cup (`cup_hold`, `sip`) | |
| a meal | fast food restaurant | 24 | 70 min; fills by the game's burger saturation (70, read from `ItemsGetter` through `OutingDef.MealItem`), capped at 100 | |
| drinks | nightclub | 32 | 110 min; outside again, if it went well, a toast (`cheers`, a `wine_glass` each) | friend |
| the cinema | cinema, theater | 18 | 130 min, rested as in the game's own cinema seat (its `RestActivity`): through the skip no walking drain and the bench's recovery at the default multiplier (`OutingDef.SeatedRest`, `OutingScene.Rest`), given back when the skip ends, when the outing ends and when the feature faults | |
| a workout | gym | 15 | 60 min, -14 energy | |
| a look round your business | a business the player rents | | 30 min | friend |
| a walk | outside any business, at a place near one of Leisure's sights (its parks, squares and waterfronts, through `SocialLinks.NearSight`) when there is one within reach, else anywhere | | 160 m walked with them beside the player, at the player's own pace (`SocialDateRules.PartnerPace`: the speed the game has set on the player's agent, kept between the game's walk and run figures, a little more behind them and the run when far behind; the game's walk, 1.2 m/s, is a third of the jog the player goes at); twice on the way they talk as they walk (`walk_talk` / `walk_talk_l` by the side they are on, upper body over the game's walk); by one of the game's street benches the panel offers "Sit down", once a walk, and a rest counts as 40 m (Family,  [Sitting](family.md#sitting-peopleseatingcs-the-partner-at-home-a-bench-on-a-walk)) | |
| a drive | outside any business | | 650 m driven with them in the back, then pull over | friend, a car |
| a lift (favour) | from one address to another | | to the door they name; petrol money | |
| helping them move (favour) | between two doors 22 to 75 m apart | | three boxes carried (`carry_box_hold`; the box is `moving_box` when the bundle has it, else `parcel_m`) | friend |

The greeting line is chosen by the days since the player last had any contact with them, a call, a text answered, an outing, a drop by or help given, or failing one since they met (`SocialDateRules.ApartDays`, read when the scene or call begins, before that contact is noted, and kept in the scene's `_apart`): "it's been too long" needs ten days, "so much to tell you" five, and the partner's "I missed you today" one; the other lines fit any gap, so two outings on one day never say either (`SocialCatalogue.GreetClose` and `GreetLove` hold a pool for each span).
RLO Texts' own greeting is not given the days apart, so a greeting or text of the model that speaks of a long time apart ("too long", "ages", "stranger": `SocialDateRules.SpeaksOfTimeApart`) is dropped for the written one when the gap is under five days (`OutingScene.OpenTalk`, `TextsPhone.KeepToTheDays`).
The same days choose the other lines that speak of time: a call's opener ("it had been a while", "finally, I've been saving things up", Mom's "lost your phone"), what is said on parting after an outing or a drop by ("let's not leave it so long next time"), the goodbye of a call ("don't be a stranger") and the news text "I hadn't said hello in a while" are each kept to five days or more (`SocialCatalogue.CallFriendBy`, `PartingBy`, `ChatByeBy`, `TextNewsBy` and the rest, one pool for each `GreetSpan`; every pool keeps lines for no days). The old friend's own lines, and his texts that spoke of a long time, say nothing of time apart.

Greeting: the greeting clips are made for two people facing 0.80 m apart.
So on hello the player is held where they stand and whoever is met walks the last steps up to them (`CityPerson.StepTo`: to 0.80 m on the line between the two, the agent's own stopping distance allowed for; four and a half seconds at most), and both turn to each other.

Then both halves start at the same moment: `social_cheek_kiss` for a partner (dating or married); a real hug for close friends and family (`social_hug_a` on the player, `social_hug_b` on the other, whole body, its full 2.6 s: they finish 0.35 m apart with their arms round each other); `social_handshake` for everybody else (upper body).

A whole-body greeting is played only if the two really ended 0.70 to 0.90 m apart; otherwise the upper body's `social_hug` / `social_handshake` at 0.65 to 1.0 m as before, and failing that `wave_hello` on both.
Then the dialogue panel: a chat about something that really happened (see below) and who pays (my treat, split, or theirs if it was their idea or they are generous).
A place found shut on the day (temporarily closed, a fire, an inspection: what cannot be known when the plan is made) becomes a walk.

Afterwards: what they thought, a card with what it cost and did (the card is one notification of up to 11 lines: the cost, energy, mood, the three figures, the stage; the kit's card takes up to `UiNotices.BodyLines` (18) lines of body, where it showed six and cut it after Mood or Affection), each figure with a step ahead saying how far it stands from it, as "Trust +2 (44 of 45 for dating)" (`SocialRules.Next`: the friend's figures 30, 30 and 20, the close friend's 60, 60 and 55, the date's affection 60 and trust 45 for somebody the player could fall for while they have no partner, the partner's affection 80 and trust 70, moving in trust 85; none for a figure the code asks nothing of), a word and a wave, and they walk off out of view (after a good outing with a wave over the shoulder as they go: `goodbye_wave_walk`, the right arm over the game's walk).

The toast after drinks (`OutingScene.RaiseToast`): `cheers` is made for two facing 1.05 m apart (at that distance the two bowls meet at its `clink` mark, 0.8 s; at 0.80 m they pass each other), so the player is held, the other steps to 1.05 m, both turn, and both start it together with the glass at the clip's grip.

Only if they really stand 0.97 to 1.13 m apart, otherwise a word (`talk_a`) as after any other outing.
The glasses stay in the hands (the clip ends holding one) until the goodbye.
Walking out on it costs; being taken away from it (a time skip, hospital) does not.

### Arriving, and what holds a scene up

Whoever is met is put out when the player is within 130 m of the place and their own time has come.
Where they stand is found and tested (`SocialPlaces.Standing`: pavement within 1.5 m of the front of the door with room, else a ring of 1.2 to 5 m; from the third try any pavement within 6 m).

If the player would see them appear (there first, or looking that way from under 60 m) they walk in instead: from pavement out of view 14 to 40 m off (`SocialPlaces.WalkIn`), by a route that was measured (`NavMesh.CalculatePath`, complete, 45 m at most: a point 30 m away across the road can be a block's walk) and then confirmed by their own agent (`SocialCast.Walk`).

"Here comes Mom" is shown only once she exists and is walking.
The walk is bounded: if the route ends short, or 40 s have gone, they are put at the place (nobody looking at them or at it), or put nearer out of view and walk again (twice at most, 25 s each), or stop where they are.

Wherever they stand, that is where they are met: the mod's marker (`SocialScene.MarkPerson`: their first name and the distance) is on them from the moment they are out until hello is said, they wave at 11 m and the prompt comes at 3.4 m.
With no way in to be found in four tries they appear by the door as soon as the player looks another way (after six seconds more, regardless).

One log line per person put out: position, distance to the player, distance to the navigation mesh, the route's length and whether it is whole.

The director asks once a tick what, if anything, has the player (`SceneBreak`, one value per condition); every ending is logged with that value and what the scene was doing, and whatever the player had been told about is called off with one notification saying why and what becomes of the plan.

| what happens | before hello | after hello |
|---|---|---|
| the player goes into the venue, or any other building (`Indoors`) | held, not ended: they wait where it was agreed. If they are due and the player is within 130 m (by the door of the building they are in) they are put by the venue's door facing the street while nobody can see, and a notification says "Mom is here, waiting outside Five Cups"; the marker is on them when the player comes out | held: they wait outside. A text after 40 s ("I'm still outside"), gone after 100 s (as being left behind: -4 affection, -3 trust). Timers do not run meanwhile |
| the street is not running for 6 s (`StreetNotReady`: an activity fast-forwarding) | held, as above (nobody is put out meanwhile) | held, as above |
| time is skipped by something else (`TimeSkip`) | held; on the way out the usual clock applies (stood up after 75 game minutes) | ended: cut short, no blame, part of the credit, said with the reason |
| a shift of the mod's jobs (`JobShift`) | ended, the plan kept and said so ("still on: outside Five Cups at 09:00"); the scene comes back when the shift is over | ended: cut short, said with the reason |
| hospital, death (`Hospital`, `PlayerDead`) | ended, the plan kept and said so | ended: cut short, said with the reason |
| a load, the game going (`Loading`, `NoGame`, `Shutdown`) | ended, logged; the plan is in the save | ended, logged |
| the option switched off (`OutingsOff`, `SocialOff`) | the plan is dropped and said so, nobody is stood up | ended: cut short |
| a delivery job of the game's own (`currentPlayerMission`) | nothing: the player is free on the street. Only the game's destination guider is left to the job; the mod's marker shows the way | nothing |
| the game's standing objectives ("pay off your bank loans") | nothing: they are not missions (`currentPlayerMission` is only ever a delivery or food-delivery job) | nothing |
| driving up | they wave at 11 m; "Park up and walk over" within 40 m (a drive or a lift: pull up beside them) | |
| arriving early | "You are early. Mom will be here about 08:57"; she comes at her own time, walking in | |
| arriving late | a text 20 game minutes after the time ("I'm outside Five Cups. Are you far?"; not once the player has been at the place), over 20 late costs trust, stood up at 75 with a text | |
| rain | may make them cancel beforehand (by text; a walk more than the rest); once somebody is out the scene plays as it is | a walk goes on |
| met a little way from the door (they had stopped short, or the player went to meet them) | hello is said there | they walk to the door from there (up to 30 s), or the walk starts there |

Somebody walking up to the player (`MeetScene`: a stranger, an introduction, a friend dropping by) is put out the same way: measured route, one log line, the marker on them, sent on again if their route ends short of the player.
They wait outside a door the player went through for as long as they would have waited to be spoken to (45 s).

Whenever they give up or are cut off the player is told ("Dana saw you were busy and went on their way").

There is no "bar", "restaurant" or "park" in the game's business types: drinks are at a nightclub, a meal at a fast food restaurant, and a walk is along the pavement wherever the player leads, starting near one of Leisure's sights when the city has them.

`OutingScene.Food` runs once, at the settlement behind its `_settled` guard, whether the company went well or badly: Home is told a meal was eaten, and fullness rises by the item's saturation unless the game already reads the player full. A called-off plan, an aborted scene and a closed restaurant give no food. Hunger is set directly, because the game's food-eaten event would record the meal a second time. The saved plan is cleared at greeting (`Arrived`) and the scene is not saved, so a load can't serve it twice. Coffee and drinks keep their own effects. With Developer diagnostics on, one `Social check (meal)` line gives the hunger before and after.

Indoors nobody sits: the game's chairs are there, where the cast does not go.

On a walk the two can sit on a street bench (Family,  [Sitting](family.md#sitting-peopleseatingcs-the-partner-at-home-a-bench-on-a-walk)), in the game's own sitting pose; `sit_chat_a` / `_b` are made for a seat of the mod's own and are played by the living city's two friends on a bench (`BenchChatActivity`).

## Talking, texts and calls

A chat (`SocialTalk`) picks one of twenty topics that fit right now, never the one that person talked about last.

The topics: the player's crash, arrest or knock-down and the street it was on; an accident or crime of the last day (from the news log); the best shop's takings or loss yesterday (the game's own `FinancialSummary`); the shift worked today (`JobDirector.EarnedToday`); being ill (`ModState.IsSick`); a break-in; the weather; their own day, job and district; the last thing done together; their birthday coming.

Each has two answers and a reaction to each.

### Typing on a call (the composer)

On a call, with an RLO Texts pack that can answer this person now and "Type your own words in calls" on (`social_composer`, default on, under the social life's options; it needs RLO Texts on), a topic they raise is answered in the player's own words rather than with its two answers (`PersonDialog.Composer`, `SocialComposerRules`):

- The topic's entry has "Type a reply" (the game's own text box, `Core/GameUi/TextBox`, as Flare and street talk use it: placeholder "What do you say?", at most 160 characters) and "Something else". The words sent show as "You: ..." with only the hang-up button, and their answer follows. The box is kept for the call: hung up, the phone put away or Esc, and `Core/GameUi/ConversationWatch` closes it with the game's own close within a quarter of a second (the game itself closes its box only with the box's own buttons, and a box left up took every key; issue 22). Every text box of the mod's is kept so: for the call or talk that asked, else the phone page, the dialogue panel or the options page that was open, and it goes through a door and on a load too (`TextBoxRules`, checked in EconomyCheck's TextBoxChecks).
- What typed words are worth is settled the moment they are sent, and never from what either side wrote: they are worth the topic's warm answer (its first, the friendly one: `SocialComposerRules.TypedWarm`), through the same `SocialTalk.Answer` as the choice. So a day's chat is worth exactly what it was: the talk once a day (`SocialRules.ChatHad`: a second call that day is "we covered everything"), two topics a call (`SocialRules.CallTopics`), the warm answer each. Typing can never be worth more than choosing.
- What typed words say is read by the game's own rules (`SocialComposerRules.Read`, game-free, as street talk and Flare's invitations read their words), over the words of all nine languages at once, so an answer reads the same whichever of them it is typed in: good news, bad news, a bare yes or no, or nothing clear. The words are made plain first (lower case, accents off, "don't" as "dont", "I'll" as "i", a stretched "goood" or "noooo" without its stretch, a smiley or an emoji as the sign it is, a Chinese character a word of its own). Strengtheners ("very", "really", "kinda") change nothing; turns ("not", "never", "pas", "nicht", "не", 不, the Turkish "değil" after its word) make the next good or bad word the other, so "not bad" is good and "not great" bad; set phrases are read whole ("could be better" is bad, "can't complain" good, "so so" not clear); after "but" every word counts double; a clause that asks ("are you ok?") counts for nothing, but what comes before a question back ("fine thanks, you?") does. More good than bad is good news, more bad than good bad news; anything else is not clear, never bad for want of a word.
- Each topic says what a bare yes or no means to its question (`SocialTopic.YesIs`, `NoIs`: a yes to "Be honest, is {shop} holding up?" is good news, a yes to "Are you ill?" bad), and what it answers good news and bad (`TypedGood`, `TypedBad`): its own reaction where it fits that reading ("Look at you! ..." for the shop's good news), else glad lines (`reallife_social_typed_glad_*`) or sorry lines (`reallife_social_typed_sorry_*`). Anything not clear gets a neutral line (`reallife_social_typed_neutral_*`), never the line for bad news; good news never gets a sorry, bad news never a glad line, and typed words never get the cool answer's hurt reaction (they are worth the warm one). A player once typed "very good! holding all our money!" to the shop's loss and got "Ouch. Thanks for telling me...": typed words then always took the warm answer's reaction, which for that topic is the line for bad news.
- Their answer is asked of RLO Texts off the game's thread (`Wiring/TextsCalls`), at the queue's first priority with a hold of 6 real seconds: data v3's answer to a message (`friend.dm.answer`, `partner.dm.answer`: the person's own card, as their texts have it, with the call's last three lines and the typed words last). Words that do not come in time, fail the checks, speak of chat ("message", "Flare": the card was trained on Flare messages) or read the other way from the typed words (`SocialComposerRules.Against`: good news answered as bad, or bad as good) give way to the written answer the reading picked. The game decides what the words say; the model only words the answer. A call hung up meanwhile lets them go.
- The typed words are made one clean line (`TextCheck.Typed`: no line breaks or control characters, no text markup, none of the card's turn markers, at most 160 characters) before they are shown or put on the card.
- The two answers, exactly as before, whenever the composer cannot answer: no pack, RLO Texts or its messages from people off, the game in a language the pack does not write (any but English for a pack before data v6), the model loading or failed, a machine that writes only what is asked well ahead, a pack of data v2 (it has no such card), and Mom (no pack has a card that answers what is said to her). The choice is made again at every topic, so a model that fails mid-call gives the next topic its two answers.
- Plans, birthdays and gifts, paying back, asking out, making it official, moving in, borrowing and introductions stay buttons under "Something else": each is a rule of the game, and typing never triggers one.
- With Developer diagnostics on, one `Social check (composer)` line for each topic (typed or the two answers, and why) and each typed message (what it was read as, the written answer that picked, what it counted as, measured against the rule's own figures, and the words' card and time or why the written answer was shown). Nothing is sent anywhere: the words are this machine's and change nothing in a Going Public session.

What the next pack would need for Mom, and for a call of its own, is said in [RLO Texts' notes below](#what-a-later-pack-could-add-to-calls).

They get in touch themselves (`SocialDirector.Hourly`: each waking hour a chance of 9 % plus 2 % per person known): an invitation, a favour (a lift, a loan repaid or excused in five to nine days, help moving), news of their day, an introduction, or a reaction to the player's crash, break-in, arrest or wealth (10 k, 50 k, 250 k, 1 M, 5 M: the supportive are pleased, the envious are not). Before the hour's chance, the day after an outing with them they text about how it went (see below). With RLO Texts on, a pack or not, the partner, Mom or a close friend also texts after the player's own big news (a new business, a graduation, a wedding, a baby, the company listed, a court case, a big win or loss: `Texts/TextsDirector.City`), through these same texts and their limits, and whoever texted today, from any feature, is not the one asked.

Texts are the game's own: a `TextMessage` in that contact's thread, with the game's "new message" notification.
Never more than "Most texts in a day" (3) from everybody together, one a person a day, none from 22:00 to 08:00, none at all with the switch off (what must be said, such as a plan called off, is then a notification).

Somebody close may ring instead: a prompt for 22 s and a notice, and the call opens in the contacts app with what they rang about. The interaction key or the prompt's button answers, so does a click on the notice (unless a call or conversation is already open), and so does calling them from the phone while it rings (`SocialDirector.TakeRing`). While a screen hides the prompt (the phone open, a menu) the ring waits for it, two minutes at most, so opening the phone never lets it lapse unseen.
An invitation or favour is answered by calling them.

### What they ask, and what they do not say twice (`SocialAskRules`)
- The tour of the player's business is asked only of a player who has a business (`SocialPlaces.BusinessHeldDays`: the businesses Finance counts, theirs alone in a session), one they have had for two days (`TourHeardDays`). Nobody wishes for it with none (`MayWish`). Somebody whose wish it is asks for a coffee meanwhile (`InviteKind`).
- Each person asks once: `SocialPerson.TourAskDay` keeps the day, a person asks again only after 30 days (`TourAgainDays`) when it was turned down or not answered, and never once shown round (`TourDay`, set when the tour scene ends). Ringing them searches the whole city for the player's business (`PersonDialog.Asked`), so the call that answers it finds it. Both days and `LastLine` are saved as fields 48 to 50 of a person's record; a save without them loads.
- No text of the social life is the line the person sent last (`SocialLife.SendText` through `SocialLines.After`, `SocialAskRules.Next`): another line of its pool that fits the player (Core/LineNeeds), else none, but for a report of something that happened (a loan repaid, a plan called off).
- A friend's written comment under a post of the player's is never the words they wrote under the player's post before (`FlareDirector.FriendLine`, `FlareRules.ReplyLine`).
- EconomyCheck `--premises` also reads every line the mod sends of its own accord for what its words take for granted (a business, staff, a partner, children, a job, a degree, followers, shares) and wants each to say what holds it: Core/LineNeeds, a life event that needs a business, or a line of `PremiseHeld`.
### Calling back after a text (`PersonDialog.CallBack`)

When somebody texts and the player rings them back, the call opens on what they wrote about, whichever feature sent the text:

- The record is their own thread in the game's phone (`SocialPhone.Thread`, the game's `Contact.messagesQueue`): every text a person of the social life gets lands there, the social life's own, RLO Texts' news and gossip it sends, the family's (Mom, the partner, the old friend's wedding invitation), life's little moments (`reallife_ev_fr*`, `fm*`) and travel's (a nudge to take a break, a souvenir's thanks), each with its written line's key, its values and its time. When RLO Texts worded a text, its message keeps the written line's key beside the words (`t_key`, set in `Wiring/TextsPhone`), so its subject is known too. One choke point, read once a call, and no feature needs a bridge for it.
- The subject (`SocialFollowCatalogue.Of`): of the newest of their texts that has one. Every text the four features can send has a subject but a welcome, an invitation or a favour asked (the call answers those already), plans and where somebody is waiting, a break-up, their own birthday (the call wishes it), the waters breaking, the partner's asks and wishes (talked over at home), the partner's answer to the player's own text about a new home, and the family's own contact's and the in-laws'. Each subject has a line of theirs that refers to it ("Did you get my message about the garage door? Your father still says he can fix it.") and two answers of a kind: one of the twenty topics' where they fit (the crash, the arrest, a bad day...), or a kind of its own (`reallife_social_follow_<kind>_a`, `_b`, `_ra`, `_rb`).
- When (`SocialFollowRules.Pick`): on the day the text came or the next game day, and only a text newer than the last one a call opened on. The person keeps that text's game minute (`SocialPerson.FollowedAt`, saved), so it is spent once shown: hanging up or loading the save never plays it again.
- What it is worth: it is the call's first topic, through the topics' own reckoning (`SocialTalk.Answer`): the day's chat once, two topics a call, the warm or the cool answer's worth. After the day's chat on an earlier call it is said and answered, and worth nothing more. It moves no money and settles nothing a text already settled; an invitation or favour still to answer and a plan that is on keep their own way, before it. A call they make (the phone ringing) is not a call back.
- With a pack and "Type your own words in calls" on, the player types the answer, as to any topic: the card (`friend.dm.answer`, `partner.dm.answer`) has their line about the text in its thread, and with a pack of data 6 its memory says what they texted about ("texted you about the garage door, today"). Mom's calls keep their two answers, as before.
- With Developer diagnostics on, one `Social check (call back)` line a call: the text it opened on (its day, hour, key, the feature that sent it, the subject and how it is answered), or why the call opened as always.

The day after an outing they may text about how it went (`SocialFollowRules.NextDay`, `SocialDirector.NextDayText`): Mom's, the partner's after a date or a friend's line, good or bad, from 09:00 on the day after, while they are awake and have not texted or been in touch that day; a good one's thanks sent the same day says it already. The outing is kept on the person when it ends (`SocialPerson.AfterDay`, `AfterKind`, `AfterWell`, `AfterPlace`, saved) and let go after the day after. It is one of the social life's own texts, with their limits; with a pack, a friend's good one is worded as their thanks for the outing (`friend.thanks`, every pack's card), and the rest keep their written lines. Its call back opens on it too.

### What a later pack could add to calls

The packs' intents are fixed by their data version, so the composer uses what data v3 already has. A later data version could add:

- `mom.dm.answer` (voice `mom`, Mom's face, `news: Mom answers what you said`), so Mom's calls are typed too. Until then her calls keep their two answers.
- Better still, a call's own cards, `friend.call.said`, `partner.call.said` and `mom.call.said`: channel `spoken` (a call, not a Flare message), at most 140 characters, `write: spoken: on the phone`, history the last three lines of the call oldest first (their line, the player's, theirs, with the player's typed words last), and an optional fact `topic: {topic}` naming what they brought up (the crash, the shop's takings, their birthday coming). Trained on the same rows as `friend.dm.answer` with the call's framing, they would never speak of messages or Flare.

Each would be registered in `Texts/TextIntents.cs` with its data version and the generator's fixtures, and `Texts/TextsMapRules.Answering` would name it; the composer asks `TextsHub.WhyNot` with the pack's data, so an older pack keeps the cards it has.

And to texts (none of it is asked of a pack now, so every card keeps the shape and size the packs were trained on):

- The last lines of the thread on a text's card (`history:` with one or two of their earlier texts, oldest first). Today a text's card carries what that person last texted about as a memory line (`talked`/`text`, `Wiring.TextsMemoryFacts.Texted`), the form data 6 knows: the packs answer a thread's last line, so a thread on a text's card would change what the text says.
- Cards of their own for the day after an outing that went badly (`friend.after.bad`), a date (`partner.date.good`, `partner.date.bad`) and Mom's (`mom.after.good`, `mom.after.bad`): each would be registered in `Texts/TextIntents.cs` as data 7 with fixtures, and `Texts/TextsMapRules.Phone` would map `reallife_social_text_nextday_*` to them. Until then their written lines are used.
- `mom.dm.answer`, so a call back to Mom (and any call to her) could be typed.

### Texting back (not built yet)

A reply to a person's text from their thread, rather than a call, would take:

- A button of the game's own under their newest text, as `Family/FamilySms` puts one under the partner's: the click is the mod's, so it comes off before each save and goes back on after, and a save that is read never has it. Only on a text of today or yesterday that has a subject (`SocialFollowCatalogue.Of`) and is not answered yet: the person would keep the minute of the text answered, as `FollowedAt` keeps the one a call opened on, and a call back and a reply would spend the same text.
- Without a pack, two written answers to choose from, warm and cool, as a call's topic; with a pack and "Type your own words in calls" on, the player's own words through `Core/GameUi/TextBox`.
- With a pack, a card of its own (`friend.dm.reply`, `partner.dm.reply`, `mom.dm.reply`, data 7, with fixtures in the generator's spec): the call's `*.dm.answer` cards are spoken, and the packs trained on them would answer as on a call.
- The player's words in the thread as the player's (`TextMessage.isFromPlayer`), their answer a few game minutes later as theirs (in the morning if they are asleep), counted in the day's texts as every text of theirs but sent at the cap too, since the player asked. Worth what a topic's answer on a call is (`SocialTalk.Answer`: the day's chat once), never money.
- Each player's own thread: nothing sent in a Going Public session.

## The City Ledger (`News`)

`News.Report(NewsKind kind, Vector3 where, string detail = null, int amount = 0)` from any feature: a slot in a fixed array of 48, no allocation, no lookup, a return at once when neither the paper nor the social life is on.
Call sites today: `TrafficAccidents` (accident staged with its severity, pedestrian down, hit-and-run), `CrimeDirector` (a crime staged, by catalogue id), `CrimeScene.Conclude` (an arrest), `OffscreenCrimes` (break-in, car break-in), `CrashConsequences` (the player's crash), `PlayerKnockdown`, `PoliceAttention.BeginCustody`.

Each morning after six the paper is written once (`News.Compose`): the worst two things of the last day with the street (the nearest building's address) and hour (on a day of four or more, the worst one and a count of the rest), the weather, a business piece from the player's own books, a piece about somebody the player knows, and one or two of forty fillers that do not repeat until all have run.

It arrives as messages from the `reallife-ledger` contact (one notification) and is read out when that contact is called.
The log, the paper and the fillers seen are in modData.

### Milestones, sector leaders and rivals beaten (`LedgerStories`, `LedgerLeads`)

Read when an edition is first printed (`LedgerDirector.Stories`), kept when it is written again, behind the option `ledger_stories` ("Company milestones and rivals in the City Ledger"). A rival tycoon's company is a rival's holding on the market (`LedgerCompany.Rival`: one of the mod's tycoons' holdings, or one of the game's own rivals' listed under its name), and is told as a player's company is:
- A rival tycoon the player took over (`Tycoon.DefeatedDay` in the edition's window, the cost from the rivals' counter note, the break-up money until it is paid): a front page business story in one of three versions, drawn from the rivals' seed, the day and the rival, or a plain one without the cost. It replaces the rivals' own one line of the same takeover.
- A listed company's market value at the last close against the ladder (100 and 250 million, 500 million, each billion to ten, then 25, 50 and 100 billion): a player's company has one story for the highest figure it passed (front page weight from a billion), a rival tycoon's holding one for the highest figure it passed too (`ledger_mile_rival`, the markets page), a city company one for its first billion. The city's companies start between about 140 million and 58 billion, so every figure can be reached.
- The city's most valuable company: it changes hands only when the leader is 2% ahead of the holder (or the holder left the market); a player's company has its own stories for the first time, again, and losing it, and a rival tycoon's holding taking it has one of its own (`ledger_top_rival`).
- A sector's leader (`LedgerLeads.Pass`, run before the milestones so the record of who was on the market is still the morning before's): the most valuable listed company of each of the market's 24 sectors (`LedgerCompany.Sector`). Another company takes the lead only when it is 5% ahead of the holder (`LeadBp`; a tie goes to the lower id), and is told only when both were on the market at the edition before and the holder is a major company, worth at least the ladder's first figure (100 million). A holder that left the market or the sector, a company new to the market and a sector's first morning move the lead without a story. Four stories, on the markets page: a player's company taking the lead (`ledger_lead_own`, "MILESTONE"), a player's company losing it (`ledger_lead_lost`), a rival tycoon's holding taking it (`ledger_lead_rival`) and one of the city's companies taking it (`ledger_lead_city`, at most two a morning: `CityMost`; the others move the lead unprinted). The company passed is named, so a player's company that overtakes a rival's holding is the paper's "industry leader beats a major rival".
- A takeover completed by a listed bidder (the bidder stays on the company that left): a business story naming the buyer, in place of the markets' line.
- The record is `LedgerState.Marks` (the highest figure per company, whether it was ever first) and `TopId`, one `M|` line of `reallife:ledger`, and `LedgerState.Leads` (the company that led each sector), one `L|` line. A save without a line sets every company, or every sector, where it stands on its first morning, with no story; an older version leaves the lines alone.
- Going Public: the host prints them from the shared market and they go to guests in the edition as any piece; nothing new is on the market's tape. A guest following the host's paper keeps its records in step quietly (the leaders too), and sends its own rival's story (a piece about its player) with its other pieces. A sector's lead is worked out from the shared market in the same order on every machine.
- Self-check (Developer diagnostics): `City Ledger check (milestones and rivals)` once an edition, with the new sector leaders in it. Test: "Put a takeover, a milestone and a sector lead in the City Ledger" (the player's company in its sector against the most valuable other company there, else the most valuable company that has another in its sector; nothing of the record changes).
- Checks: EconomyCheck's `--ledgerstories` (`LedgerStoriesChecks.cs`, `LedgerLeadsChecks.cs`).

## Seeing more than one person, nights, scandals (`Scripts/Social/Love`)

Players asked for double dates and the chance of being caught, one night stands with different outcomes, drunken hook-ups, accidental pregnancies and scandals (24 and 26 Nov 2026). Marriage and divorce already existed (see [Family](family.md#engagement-and-wedding)); the Guide now tells the whole path, and the partner's page in People says what comes next after living together (`LoveLinks.NextStep`, from `FamilyAffairs.NextStep`: the ring, the proposal, the wedding planner, hard times).

| File | What it is |
| --- | --- |
| `LoveRules` | every rule, game-free and seeded: the catch chance and what raises it, signs, what each answer is worth, when a night is offered, its outcome table, the pregnancy gate, support, a scandal's scale |
| `LoveFile`, `LoveStore`, `LoveState` | the save under `reallife:love`: the second person, suspicion, who found out, the nights, the children; new fields at the end of their line, a line of a later version kept |
| `LoveCatalogue` | every line's key, in pools picked by a seeded roll |
| `LoveHooks` | the few questions the social life asks: may somebody be asked out while taken, who is the second, who is quiet |
| `LoveLife` | an outing rolled, the signs, being found out, the talk and what each answer does, scandals, the daily round |
| `LoveNight`, `LoveTalk`, `OutingScene.Love`, `SocialDirector.Love` | the offer, the night under a black screen with the game's time machine, the morning told in the panel |
| `LoveBabies` | the news, the choice, the birth into Family's children, support |

**The second person.** With the option **Seeing more than one person** (`love_seeing`) on, Ask them out is on the menu while the player has a partner, for a friend or closer who is open to a romance. The phone warns first ("You are with Sam. Ask Jo out anyway?", `PersonDialog.AskOut`). A yes makes them the second (`LoveHooks.BeginSecond`, before their stage is set so Family goes on seeing the first as the partner; `SocialState.Partner` is the first, and the second only when nobody else is with the player). Each is secret from the other. The second can reach dating and partner but never moves in. Off: Ask them out is offered only to a single player, as before.

**Being found out.** Every public outing with one of the two (all but a lift, a move and a look round a business) is rolled for the other (`LoveLife.OutingDone`, a seeded roll). The chance (`LoveRules.Chance`, per mille, at most 850) is the kind's own (a far walk 8, drinks 58), plus 80 for their district (50 for a walk), 35 for their free hours, 28 for each of up to three friends of both (the old friend, a flatmate, anybody met through a friend), 110 for a post on Flare that tags the person (`LoveHooks.Tagged`), 30, 110 or 230 for two plans one day, near in time (180 minutes) and near in time and place, 55 for the envious, 35 for the careful, 25 for the punctual, 1.5 per point of suspicion, 180 while a night that got round is still talked of, 45 for somebody who lives with the player (30 more late at night); less 30 for a denial that held. Just beyond the catch is a sign: an odd text from them ("Who was that at the cinema?"), a friend's word, a text about a picture, and after two plans close together a notice that plays it for laughs. Each sign adds 20 suspicion, which falls 3 a day.

**When they have found out** they text and wait: by call, or at home if they live with the player (the same ask as the partner's other questions, `FamilyAffairs.Raise`; speaking to them opens the talk). After four days unanswered they give up. The talk has four answers: confess and ask forgiveness, deny it, or "Say it is over", which asks in the game's question box who it is over with. A denial can hold (not a child, thinner for a friend's word or a post), but a lie found out or a second chance already used costs twice. Forgiving is a seeded roll (`LoveRules.ForgiveChance`) by their affection and trust, Supportive and Generous (more), Envious, Careful and Punctual (less). The figures that moved are shown on a card as an outing shows them. A partner who lives with the player, is engaged or married leaves through Family's own separation (`HardTimes.Separate`, then its divorce flow); nobody else leaves through a second flow of ours. The other person may hear and react, and may leave. Mom, and the in-laws where there are any, hear and say so. New memories (`MemoryCode.Night` to `CoParent`, at the end of the enum) are brought up in later calls as topics of their own (`LoveTalk.Topic`).

**Nights.** With **One night stands** (`love_hookups`) on, after a drinks outing that went well, or a good party (`LoveLinks.PartyGuest`, from `PartyDesk.Settle`), somebody open to a romance with the player (a friend or closer, not the partner, adults both) may offer to go back to theirs or to the player's (`LoveRules.OfferChance`: affection, mood, the hour, drink, traits; at most one a day, not twice with one person in six days). A drinks outing now counts two drinks (Leisure's own state, so tipsy and its drink-driving rules see them). The player may say not tonight, or suggest their own place, and they say yes by `YesChance` (more the more they have had). The night: the game's black screen, the clock to the morning (`LoveRules.NightHours`), the energy as a bench's, then the morning told in the panel with nothing described. The outcome is a seeded roll weighed by the person (`LoveRules.Weights`): warm (they text next day), awkward (they keep quiet six days), regret (the player's mood dips), wants more (an offer to date, answered on a call), got round (feeds the first partner's catch chance, a friend's text) or a small mishap (18 to 48 at the start's prices, `reallife_transaction_love_mishap`). An awkward or a regretted night while the player is with somebody else is known to the other person (`LoveLinks.NightKnown`, set by Wiring for [Wealth](wealth.md)), who can be paid to keep it quiet; if it comes out, `LoveLife.Gossiped` does what a night that got round does (the partner's chance of hearing rises for ten days, the closest friend texts) and a scandal may follow. No night passes under a Going Public shared clock.

**Surprise pregnancies** (`love_surprise`, needs Family's children): a few in a hundred (22 per mille, more after drinks, less for the careful), only for a woman and a man, the one who carries 18 to 44, and only with room under Family's three children. The news comes by text part of the way through (`LoveRules.NewsDay`, by the child's year). The player chooses: be involved (the child is at home and the other parent pays half of what it costs, as after a divorce), pay support (the child lives with them, `Away`, and 400 a month goes by the bank through `reallife_transaction_love_support`, 500 from school age), or stay out of it (a confirmation first; it costs with Mom, on Flare and in integrity). The child joins Family's list through `Children.ArriveFromNight` with `OtherParent` set; the home's routines skip a child who is away (`FamilyState.AtHome`, `Smallest`, `AnyUnder`, the check-ups, the school run, the cot and chair, the allowance's count). When the player is the one who carries, the choices are to tell them and raise the child together, or alone. The player's partner hears at once of a child the player is involved in, and by chance of the rest.

**Scandals.** A secret that comes out (found out in public, a child of a night) is gossip among friends for anybody. By how known the player is (Standing's recognition, `LoveRules.Scandal`): from a local name the City Ledger may print a story (`LoveCatalogue.StoryAffair`, `StoryChild`, finished pieces with no names through `News.Report(NewsKind.Story)`), Flare's followers fall by some per mille and a scandal draws a few more (`FlareDirector.Gossip`), and from a known name business standing takes a small dent that fades by itself (`FameDirector.PrivateScandal`, customers 2 to 4 points). A story is printed once a week at most. A story stays on this machine (a Story is not a `LedgerShare.CityKind`).

**Options:** `love_seeing`, `love_hookups`, `love_surprise`, in the options section Seeing people (the social section already holds its ten rows). With all three off everything is as before. **Going Public:** the love life is this machine's own, nothing is sent. Self-checks (Developer diagnostics): `Love check (catch)`, `(found out)`, `(offer)`, `(night)`, `(child)`, `(scandal)`. Checks: EconomyCheck `--love29` (`LoveChecks.cs`).

## Rules kept

- Nothing in the save the game cannot load: `reallife:social*` strings in modData, and contacts made exactly as `Phone/PhoneContacts` makes its own (id, description key, the call dialog set again on every load).
- The first eight are in `reallife:social_people` as every version wrote them, and a save loads if all eight are there; everybody after them is in `reallife:social_more`, one line each with the same fields, which an older version never reads or writes, so going back a version and forward again keeps them. A line of it that cannot be read is kept as it was read and its slot stays taken.
- A roommate who is one of the later people is saved in full in the roommate's field 15, and as no friend in field 14, which is what an older version reads.
- Each person's record (`reallife:social_people`) ends with the minute of the text a call back last opened on and the outing still to be texted about the day after (fields 43 to 47, after the age's day): an older version reads the fields it knows and leaves these; an older save reads as no text taken up yet and no outing waiting.
- Idle cost: three comparisons a frame; once a second a few more.
  A scene ticks five times a second; per frame only its marker, its key and (via the living city's service) a turn on the spot.
  No per-frame allocation.
- Two characters at most, the social life's own; placed only where `SocialPlaces.Standing` / `JobSpots` / `CitySpots` found and tested room; they move only by their navigation agent; everything is given back in `End`, which the director calls once on every way out, and again by `Cast.ReleaseAll` / `Body.Release`.
- A fault is logged once, the scene is ended with everything given back, and the social life is off for the session.
- A scene that is held up costs one question a tick (`Holding`); the street is asked about only every second and a half, and only before hello with the player indoors.

## Test buttons (Social)

All say why when they cannot (indoors, the street not running, a scene on, a shift, nothing near).
The outing ones play the real thing (walk-in, marker, hello, the activity) and record nothing.
`SocialDirector.TestOutingWithMom()` is "an outing with Mom, here, now": a walk agreed for the pavement where the player stands (`SocialPlaces.Here`, any pavement within 8 m, no business needed), on foot or from a car.

Its label is `reallife_social_test_mom`, and its row is in the chain in `Core/RealLifeOverhaulMod.cs`: `.AddButton("reallife_social_test_mom", () => SocialDirector.Instance?.TestOutingWithMom())`.
"Test: a walk with the chosen person, here" does the same thing for the chosen person (Mom until another is chosen): it is agreed for the pavement where the player stands, and looks for a business only if there is no pavement within 8 m.

"Call the chosen person now and type the chat" (`reallife_social_test_composer`, `SocialDirector.TestComposer`) opens a call at once, in the game's contacts app, with the chosen person or else anybody met whose chat today is still to come; press Chat and the first topic is the shop's loss ("Be honest, is {shop} holding up?"), whatever has happened, with "Type a reply": good news gets a glad line, bad news the sorry one, anything else a neutral line. It says why when it cannot: typing in calls switched off, no pack running (or RLO Texts' messages from people off, or the game in a language the pack does not write), or nobody it can be (Mom has no typed chat, and the others have had today's chat).

"The chosen person texts me, and I call them back" (`reallife_social_test_followup`, `SocialDirector.TestFollowUp`) puts a text in their thread as each feature does, in turn the social life's, the family's, life's and travel's (where that feature texts this person, else the social life's), and opens the call at once: it should open on what they wrote about. An invitation, favour or plan of theirs comes first, and a notice says so.

"The chosen person texts me about yesterday's outing" (`reallife_social_test_nextday`, `SocialDirector.TestNextDay`) sends the day after's text now, in turn as if the outing went well and as if it went badly; no outing is recorded.

"Lose touch with the newest acquaintance and check the place is free" (`reallife_social_test_lose`, `SocialDirector.TestLoseTouch`) lets go of the newest acquaintance nothing holds (`SocialRules.NewestLoseable`), without the question, and checks that their slot holds somebody new and not met, that their contact is gone and that somebody is left to meet: the notice and the log line `Social check (lose touch)` say PASS or FAIL. It says why when nobody can go.

## One face for one person

Mom and Alex are two fixed characters, like Uncle Fred: one table, `FixedPeople` (Phone/Contacts/FixedPeople.cs), gives each a gender, an age and a look seed, the same for every player in a new game, an old game and an old save. Nothing about them is rolled or seeded by the save. The social life's record (`SocialCatalogue.FixLook`), every scene that stands them in the world (`SocialCast`, `RoommateCast`, `FamilyCast`'s Mother), the phone and Flare pictures and the contact catalogue read that table alone. Alex is a woman, as the player met her at the start. To give one of them another face by hand, change the table and nothing else.

Everyone else the mod keeps has one stored look per save: the record's `Seed` (and `Look`, if met in the street). A roommate who is one of the social life's people keeps a copy of that record; `RoommateRules.Mend` makes the copy follow the record (the one the player met first), when the save is read, before they are shown at home and before their picture is drawn (`RoommateDirector.Mend`). The partner is drawn at the age of the social life's record at home, on the phone and out (`Partner.LookAge`). A save with two looks for one person is put right on load (`SocialState.Read`, `RoommateDirector.Load`): one log line a person (`People: Alex's look put right in ...`) and one notice (`reallife_social_looks_again`); once saved, nothing is repaired or said again.

"Alex and Mom look the same everywhere" (`reallife_social_test_looks`, `SocialDirector.TestOneLook`) compares each in the social record a gathering dresses from, a roommate's copy made wrong on purpose and mended as a load mends it, and the phone picture, against the table: the log line `Social check (one look per person)` and the notice say PASS or FAIL. The characters themselves are not stood in a scene by this test.

## On screen: the game's own interface (Social)

The mod draws nothing of its own for the social life (`SocialHud` is gone).
None of this has been seen in the game.

| screen | what it is now | if it cannot be made |
|---|---|---|
| the plan ("Coffee with Mom", the line and the time) | the headline and two lines of a copy of the game's job panel at the top right (`ShiftCard`), shown while a scene is on, from an hour before the plan | the line goes out as a notification each time it changes |
| the place, or the person to meet | the game's destination marker (`GameUi.GuideMark`), moved when the place moves by more than a metre. It was the game's marker already; the mod's own plate for a person is gone | not shown while a delivery job of the game's or a job of the mod's has the marker; tried again every tick |
| "say hello", "talk", "pick up a box", "put it down", and the phone ringing | the game's panel over the person (`GameUi.DoorPanel`, following them), or over the player, with one button the game labels with the key (`reallife_social_button_*`) | tried again every tick while the game's panel shows another place |
| what an outing cost and did | one of the game's notifications, 11 seconds | none needed |

Cost: no per-frame work of the mod's.
The scene still ticks five times a second; what is on screen is brought up to date on that tick and the panels are told only what changed.
The key is no longer read by the mod: the game runs the button on its key or a click.
Log lines with diagnostics on: `Social check (prompt panel)`, `Social check (plan card)`, `Social check (marker)`, each ending PASS or FAIL.

## Not verified in the game (Social)

The game could not be run for the changes of 0.36: that a character can be put on the street and walks while the player is inside a building.
What `GlobalReferences.walkingSpeedWalk` is (the 40 s and 45 m bounds assume about 1.2 m/s).
That the navigation agent's own route agrees with the pedestrians' filter (it is asked, and refused if not).

How the marker on somebody looks beside an incident's marker (they are separate plates; the social one keeps 85 px lower at the top edge).
The wording and length of the new notifications on screen.

Typing on a call has not been seen in the game: that the game's text box opens over a call in the contacts app and hands its words back while the call is open, how "You: ..." and the model's answer look in the call's thread, and how long a pack takes to answer on the owner's machine (the hold is 6 s, then the written answer).

Losing touch has not been seen in the game: that the game's question box comes up over the phone once the People call ends, and that the Contacts app's list drops the contact at once while it is open.

A call back has not been seen in the game: that the person's thread in the game's phone holds every feature's texts as read here, how their line about a text reads in the contacts app's call, and the texts the day after an outing.

## Wish-list (drop in by id, no code change)

**Delivered and played:** `social_handshake`, `social_hug`, `social_hug_a` / `_b`, `social_cheek_kiss`, `cheers` (with `wine_glass`), `walk_talk` / `walk_talk_l`, `goodbye_wave_walk`, and the prop `moving_box`.
**Delivered, not played by Social** (each needs a scene or a placement that does not exist here): `box_lift_with` / `_b` (the boxes of a move are carried one each), and the props `beer_bottle`, `popcorn_tub`, `gift_box`, `flowers_bunch`, `gym_bag`, `newspaper_ledger`.
**Played by the living city instead** (see [Clips nothing played](city-life.md#clips-nothing-played)): `sit_chat_a` / `_b`, `eat_standing` with `takeaway_box`, `point_show`, `phone_answer`.

Clips (Humanoid, in place, from and back to the standing idle unless said):

| id | length | loop | what |
|---|---|---|---|
| `social_handshake` | 1.8 s | once | right hand out to a hand 0.80 m ahead at 1.05 m, two shakes, back. Made for two people facing 0.80 m apart; marks `grip` 0.5, `release` 1.3. Played on both, upper body |
| `social_hug` | 2.6 s | once | a step in, arms round somebody 0.80 m ahead (finishing 0.35 m apart), a pat, a step back. Played on both, upper body today: as a whole-body clip it needs the root to stay put |
| `social_cheek_kiss` | 1.6 s | once | for a partner: lean in from 0.80 m, back |
| `sit_chat_a`, `sit_chat_b` | 6 s | loop | seated on a seat 0.45 m up, talking / listening: for when benches can be used |
| `cheers` | 1.8 s | once | right hand lifts a glass from 1.05 m to shoulder height, a small forward tap, back; prop `wine_glass`; mark `clink` 0.8 |
| `eat_standing` | 3.4 s | once | a bite from something held in the right hand; prop `takeaway_box` in the left |
| `walk_talk` | 5 s | loop, upper body | head turned 25 degrees to the left, small right-hand gestures: over the game's walk, for the one on the right (a mirrored `walk_talk_l`) |
| `point_show` | 2.2 s | once, upper body | an open hand sweeping from the left to straight ahead: "this is my place" |
| `phone_answer` | 1.6 s | once, upper body | phone from the pocket to the right ear; then the game's `TalkingPhone` |
| `box_lift_with` | 2.2 s | once | one of two lifting a long box together, mirrored pair |
| `goodbye_wave_walk` | 1.4 s | once, right arm | a wave over the shoulder while walking away |

Props (pivot at the grip unless said): `wine_glass` 0.07 x 0.20 x 0.07, pivot the middle of the stem.
`takeaway_box` 0.14 x 0.09 x 0.11, pivot the middle of the underside.

`beer_bottle`, `popcorn_tub`, `gift_box`, `flowers_bunch` and `gym_bag` were made for this list and, as nothing placed them, taken out of the props bundle on 26 Oct 2026 as nothing placed it; a feature that wants it models it anew in the second bundle (PropAssets/README.md, "Adding a prop from Blender").
`moving_box` 0.45 x 0.35 x 0.35 printed "FRAGILE" (until then `parcel_m`), ground centre.
`newspaper_ledger` (the `newspaper` prop with the Ledger's masthead), as `newspaper`.

## Passions and moments (`SocialPassionRules`, `SocialMomentRules`)

Players asked for NPC traits that decide how a person reacts, a quest to find them out, and event pop ups on outings (Nov 2026). Each person has, besides their two traits, one **passion** of ten: Social butterfly, Cinephile, Career focused, Gold digger, Kind soul, Clubber, Loves uniforms, Child of the Earth, Romantic, Fitness minded. They are bits of `SocialTrait` above 2048 (`PassionMask`), so a save's traits number is wider and an older version ignores them. The twelve old traits and their display are untouched (`SocialCatalogue.TraitNames` stays twelve long).

| passion | what it does (all small tilts, `SocialPassionRules`) |
|---|---|
| Social butterfly | coffee x1.6, drinks x1.5, meal x1.4, anything else x1.2; a chat or call worth half as much again; a party x1.5; neglect bites two days sooner and 0.5 affection a day more; brings friends along (+0.12 on the introduction roll) |
| Cinephile | cinema x1.5 and +2 affection, +1 familiarity |
| Career focused | a moved or missed plan costs half; +2.5 after a promotion (10 days) or a new business (14); the look round the shop x1.2 and +2; a partner waits for 4 times the cash and income before asking to cut back and never asks to stop (`PartnerWorkRules.Scale`, `PartnerWishRules.MayAsk`); neglect two days later |
| Gold digger | affection by the player's net worth tier (-0.9 to +3.6), +3 for a luxury car, +2 when the player pays for both, -1.2 split, -2 theirs; trust grows at half; -3 and a text the day money falls a tier, -0.3 a day while broke |
| Kind soul | +2.5 after charity this month, +2 after a good turn this week, -1.5 while they remember rudeness |
| Clubber | drinks x2; coffee and walks -1.5; lateness costs nothing |
| Loves uniforms | +4 affection and +1 trust when the player wears a work uniform (`JobUniform.AnyOn`) |
| Child of the Earth | arriving on foot +1.5, by bike +2.5, by bus or subway +2; a petrol car -3 (-4 luxury), an electric one nothing; walks x1.4, +1.5 at a sight |
| Romantic | walks x1.4 (+1 at a sight), a meal +1.5, a birthday or anniversary x2 and +2, a gift +3 |
| Fitness minded | workouts x2; fitness 70 or more +2 (+3 on a workout or walk), under 30 -1.5; a poor diet at a meal -1 |

How the player arrived is read at the hello (`SocialArrivalNote`: the car seen in the last 6 game minutes with its engine and `isLuxuryCar`, a two wheeler, a bus or subway ride ended within 14, else on foot). Fitness and diet come through `ISocialWellbeing` (`FitnessLevel`, `DietBand`, -1 unknown, no effect), net worth from the books, charity from Giving, the uniform from Jobs, all in `Wiring/Wiring.TraitLinks.cs`.

**Rolling and finding out.** The passion is a hash of the person's seed on its own stream (`PassionSalt`), never a draw from the cast's generator, so no other roll moves; for Mom only the four that suit a mother, and never one that clashes with a trait (a homebody a clubber). Old saves get theirs when they load (`SocialState.ReadPassion`). It is saved in the traits number; `PassionFound`, the clues, the last moment, whether it had one and a text owed are fields 51 to 55 of the person's record, and `RiseDay` and `HelpedDay` fields 12 and 13 of the main record. It acts from the first day and stays hidden until clues reach the bar: 4 points for an acquaintance, 3 for a friend, 2 for a close friend, partner or family, at most 3 from one outing. Clues come from outings that touch it, a text where they let it slip (one in five days at most, 40 in 100 on a day), a moment they weighed in on, and a gift. A partner shows it of themselves after 7 days (12 dating). People says "There is more to Dana than you know" (with a hint once there is a clue) until a notice, a memory and the page name it.

**Moments.** After an outing that went well (coffee, meal, drinks, cinema, walk, drive, workout, the look round the business), `OutingScene.Moments` may open the game's own dialogue panel (`SceneDialog` hands over to `SocialMomentTalk`): a situation and three reactions, 48 moments, six for each outing, tense, sweet and silly. Rule for the first outing: none. After that a seeded 50 in 100 roll from the person's seed and the outings shared, never right after one, so about one outing in three. Each reaction has a style (bold, kind, funny, calm, generous, tender, lively); its score is the tone's worth of the style, mood x0.3, +0.3 for a friend, their old traits and their passion. Tiers: loved 2.0 (familiarity +1.5, affection +4, trust +1.5), liked 0.9 (+1, +2.5, +1), flat -0.3 (+0.5, +0.5, 0), sour (0, -2, -1). A generous reaction may cost money. The reply, the figures and the next step ("44 of 45 for dating") show in the panel, the person remembers it (`MemoryCode.MomentSweet`, `MomentTense`, `MomentSilly`) and texts about it a day later. A passion that weighed in gives a clue. Test outings always have one and record nothing.

Options (Friends and social life): `social_passions` (Hidden passions) and `social_moments` (Moments on outings), both on. Off, every rule hands back today's game (EconomyCheck `--traits29`). Test: Options, Tests, "Social: find out the chosen person's passion". Self-checks (Developer diagnostics): `Social check (passion)` and `Social check (moment)`.

# Morning deliveries kept whole

## In a sentence

The game brings its wholesale and import deliveries once a day, at 08:00, in the one pass it runs for that hour. When something earlier in that pass throws, no delivery of the morning comes, the dates of the orders stay in the past, and the next hour looks normal. The mod watches the hours, brings what a stopped hour missed the same morning, gives an order that was already stuck when the save loaded a new day without bringing or charging it, does the game's pricing plans first so one bad plan no longer ends the pass, and writes down what it found.

## Where the code is

- Folder: [`Scripts/Core`](../../Assets/Mods/RealLifeOverhaul/Scripts/Core/). `HourRules.cs` is game-free (the rules, the hour marks, the log line), `HourWatchGame.cs` is the one file that touches the game, `HourWatch.cs` is the component (a one-second timer and two handlers, no Update).
- The game's per-contract delivery and its arrival notice come through `GameContract` (`WholesaleDeliver`, `ImportNotify`, part `hour_watch`), so a game update that renames them switches the net off with one line in the log instead of an error.
- Texts: `reallife_hourwatch_note_late` (deliveries came late) and `reallife_hourwatch_note_stuck` (orders were stuck on a day that has passed), in English, Portuguese and Chinese.
- Checks: EconomyCheck `--hour-watch` (`HourWatchChecks.cs`, `HourPricingChecks.cs`).

## What the game does

One hour of `GameManager.RunMainGameTick`: the clock moves on, the hour event `GlobalEvents.onNewHour` runs every handler on it (the game's own scene objects and other mods), then the game's helpers, then `PricingManagerHelper.RunHourly` (each pricing plan with a manager that is due, 08:00 by default), then on Mondays the market shortages, then at 08:00 `BusinessHelper.HandleWholesaleDeliveries` and `ImportPartnership.DoAllDeliveries`, then the rest, and last the game event `ba:gameevent_newhour`. A throw anywhere stops the rest of the pass, and the clock has moved already.

Both delivery loops move a record's next day before they deliver it, so an order whose day is in the past and that is still on was not reached. A regular order always comes on a Monday (`DeliveryHelper.GetNextDeliveryDay`), an urgent one the next day. The game's own rule for a day in the past is `DeliveryHelper.EnsureDeliveryDayIsNotInPast`: the next day.

## What the mod does

**It watches the hours.** The hour event opens an hour for the mod and the game's own end of the hour closes it. An hour that opened and never closed, or one the mod's handler never saw (another mod's handler threw before it), is a stopped hour. A time skip that runs many hours in a frame shows its stopped hour at the next look. Nothing runs per frame: a timer once a second keeps the two handlers on their events, and the lists are looked at once a game hour.

**It brings what was missed while it was watching.** An order of the player's that is on and whose day has passed its delivery hour is brought the same morning by the game's own steps, each record in a try of its own, never a second delivery or charge: the record's next day moves first, as the game does, so a contract that threw half way is left, logged with its stack, and the others still come. A null or hollow entry is taken out of the game's list and logged by place. Another player's records are never touched, and a Going Public guest does nothing.

**An order stuck from before is not brought.** The mod takes the day the clock shows when it first sees a save. An order whose day is before that day was stuck from before the load, whatever hours pass in the seconds before the mod's first look (the game's clock runs on while the mod waits for the world to be up). It is not brought and not charged: the player may have bought the goods elsewhere since, and a load must not spend a seven figure sum before they can open BizMan. It is given a new day instead, and the player is told once, how many orders, that they have a new one, that BizMan shows it on each order, and that Urgent Order brings one sooner. An order due on the load's own day, with 08:00 behind the clock, is brought now like one missed while watching.

**The new day is not always tomorrow, because the weekly limits run from Monday to Monday.** A regular order goes to the game's own next regular day, the Monday. On any other day a wholesale delivery cuts each line's standing amount to what is left of the week (`BusinessHelper.DeliverWholesaleContract`), for every Monday after, and below nothing when a Monday's counts were never turned. A late import delivery uses up the limit of the Monday after it, because `itemsOrderedThisWeekByImporter` is cleared only at the end of a Monday's pass. An urgent order, which the game itself sets for the next day, goes to the next 08:00: today before 08:00, tomorrow from then on. It stays urgent, a repeating order stays repeating, and nothing else of it changes.

**The week's counts follow the Monday.** Let M be the latest Monday whose 08:00 is behind the clock. An order that is stuck or missed and whose day is on or before M was never reached by M's pass, so its week's counts were never turned: they are turned once, also when today is not a Monday, a late import plan makes the importers' week clear once, after the look's late plans are delivered and before the plans of later days (the game clears it at the end of the Monday's pass, before the Tuesday's), and a late contract brought after M's own day is brought with each line's standing amount kept as M's delivery would have left it. A late order's counts are turned whatever they are, so a stale last week's count goes with them, as the game's unconditional turn would. On a Monday after 08:00 every other record's counts are turned if they are not nothing, which in a healthy game they never are, so nothing happens.

**A regular order that comes on another day keeps its amounts.** The mod's own business events can put a Monday's order on the Tuesday (a late lorry, or a change of supplier: `BusinessGame.Delay`), and the game's own repair of a day in the past can put one on any day. The game then delivers it and cuts each line's standing amount to what is left of the week, as it does for an urgent order, so a shop that orders the weekly most would get nothing on the Mondays after. In the hour event of a delivery morning that is no Monday's the mod keeps the lines of the player's regular contracts due that day, and at the end of the hour, or at the next look when the hour stopped part way, puts each line that came back to the amount it had and counts what came to the week before. An urgent order is the player's own choice of the day and keeps the game's rule.

**A brought order keeps the day the game would have given it.** The game sets a repeating order's next regular day at the pass that delivers it, at 08:00, never in the order lock of Sunday 20:00 to Monday 08:00. An order brought late, in the lock, is put on the day that pass would have set (the Monday), not a week on. An order only given a new day at a load goes to the game's own next regular day, the lock included, as any order set at that moment would.

**Pricing plans first.** The game's pricing step runs before the deliveries and moves a plan's next update before it works, so a plan that throws (a shop whose business type the game does not know, or whose building the city lacks, as a mod that is no longer switched on leaves) throws again at its 08:00 every day and takes the day's deliveries with it. In the hour event, before the game's own step, the mod updates each plan of the player's that has a manager and is due with the plan's own update, each in a try of its own, so the game's step finds it not due. A pricing manager's update that stops on a shop left by a mod that is no longer switched on no longer takes the day's deliveries with it. A null plan is taken out of the list. A fault is written once a plan a day with the district, the headquarters, the shops the game cannot place and its stack. If a plan is still due after its try the mod leaves it, and the delivery net above brings the deliveries.

**What the player and the log see.** One notice, at most once a day, when deliveries came late; one notice, once a load, when orders were stuck. One line in Player.log each time the watch acts: the day and hour, which hour stopped if known, how many orders were due and brought, how many were given which day, the entries taken out, the places that threw, the counts turned, and a pointer to the game's own error just above it.

## Going Public

Only the host's own game does any of this. A guest's lists, a plan of another player's and a record that names a business of another player's are never read as the player's own.

## Cost

No Update. A one-second real-time timer keeps the two handlers on their events. The hour event is one assignment and a few comparisons for each pricing plan; the plan's update itself, once a day a plan, is the game's own work done a moment earlier in the same tick. Once a game hour one pass over the contracts and plans, a few integer operations a record; whose a record is needs no look at the save's businesses outside a Going Public session. The pricing step is timed in the hot spots under its own name.

## Tests

EconomyCheck `--hour-watch` models the game's pass as steps (the stop in a helper, before the mod's handler, a plan that throws, a null entry, a contract that throws half way) and holds the watch to it: the report reproduced and brought once, a stuck save loaded on every kind of day (Tuesday, Monday evening, 07:00, a Friday, the Tuesday after), the next 08:00 running and stopped, a time skip over a Monday, a healthy save loaded on every day and hour of a week changing nothing, the game's next regular day against the rules' twin, and the notices' words.

## Not made, and why

- **The weekly limit message.** When a delivery is cut by the importers' weekly limit the game sends a message from its private `SendAmountExceededNotification`, reading two private static collections that its own pass fills. Reaching them by reflection for a text is not worth the risk, so that message is not sent for a delivery the mod brings. The delivery itself is cut as the game cuts it.
- **A purchase-event market effect for a late delivery.** The game's large purchase events are not made for a delivery the mod brings.
- **A second delivery for a skipped week.** An order stuck for several weeks gets one delivery, as the game's own rule does.

## Not verified in the game

Built and checked offline. The cause of the report (a pass that never reached the loops on three different days) is not proved: the candidates are a throw before them in the pass (another mod's handler, a helper, a pricing plan) or an earlier record that throws. The pricing plan is a proved way to the same fault, not the proved cause of the report. The line the watch writes, with the game's own error just above it, is what will settle it.

# Support companies

## In a sentence

A support company is a kind of tech firm that answers customers: the player opens one in an office, staffs it with support agents, team leads, support engineers and account managers, hands the support of their other firms' products to it, sells service levels, and signs support contracts with the city's companies and the rivals' products. The city has four providers of its own that every outside client is with otherwise, and the rivals' products feel the support they buy as the player's do. It runs under the tech firms ([Tech firms](tech-firms.md)), with its own option.

## Where the code is

- Rules, figures and save, game-free: `Scripts/Tech/Support/`. `SupportCatalogue.cs` (every figure, with its unit and reason), `SupportFile.cs` (a product's record, a company's desk, a contract), `SupportRules.cs` (the team's day, the sharing out, satisfaction, churn, the money, the mending of records, the day), `SupportRules.Offers.cs` (fees, shopping, offers, signing, ending), `SupportRules.Rivals.cs` (the city's providers and what bought support does to a rival's product), `SupportRules.Plan.cs` (the team plan), `SupportStore.cs` (the save line), `SupportCard.cs` (what a card shows: lines, steps, buttons), `SupportPlanViews.cs` (the plan as a section).
- The game's side: `TechDirector.Support.cs` (start and stop, the day inside the firms' day, the booking, the notices, the hand-over, the level, support only, signing, the desk sessions' results), `TechDirector.SupportPage.cs` (the three cards, what to do next, a press), `TechDirector.Support.Tests.cs`, and `SupportGame.cs`, the one file that touches the game's types (dated transactions and the statement's rows).
- The pages: the game's own frame `TechApp.Support.cs` and the RLO interface `Scripts/Ui/Tech/TechLive.Support.cs`. Both draw the same `SupportCard` and press the same `TechDirector.SupportAct`.
- Wiring: `Wiring/Wiring.SupportLinks.cs` (the two desk sessions), and the support company named where the office sessions list their business types.
- The kind of firm: `FirmKind.Support` (7), the business type `reallife:businesstype_supportcompany` (`ProCatalogue.SupportType`, `TechTypes.SupportCompany`), three roles of the Support family in `TalentCatalogue` (37 support agent, 38 support team lead, 39 support engineer) beside the account manager, and its place in `Staffing/StaffTable.Support.cs`.
- Option: Support companies (`tech_support`), under the tech sector, on by default. Entry in the feature list and the Guide's facts: `SupportGuide.cs`.

## The team

`FirmsRules.Join` adds each person's time of the day before to `Crew.AgentDays`, `LeadDays`, `FixerDays` or `ManagerDays`, in thousandths of a full working day of eight hours (`FirmsRules.DayMille`): eight hours are one person, four are half of one, and the owner's minutes at a desk are counted by the same rule. Every capacity, cut, account and plan is worked from that time, and the pages write it in people (`FirmsRules.PeopleText`: "4", "4.5"). Any role of the Support family but the lead and the engineer is an agent, so an IT support technician and a customer success manager answer as agents do.

- An agent answers 30 tickets a day at basic service (`FirmsCatalogue.TicketsPerPerson`). A team lead coaches 8 agents, and a coached agent answers 15 per cent more (`SupportRules.Capacity`).
- A support engineer takes 2.5 per cent of the tickets out for good, up to 30 per cent with all of them (`Cut`).
- An account manager looks after 1,000 business customers or 25 enterprise customers of products at standard service; premium asks for twice as many (`ManagersAsked`). People, basic service and outside contracts ask for none.
- The owner's own work at a desk counts as the firm's people do: IT support as an agent, a seller once they are an account manager (`OwnRules.DeskRank`).

### Days off

A firm is judged by the last day its people were at work (`FirmsRules.Counted`, `Standing`; `FirmPlace.Team` beside `FirmPlace.Crew`, which stays what they did yesterday). Those who answer customers (agents, leads, engineers and account managers together) and those who build are told apart, since they may keep different days.

- **A day off** is a day with nobody there, or with under half of the last day's work (the one agent who came in on a Saturday). **A day with fewer people** has at least that and under nine tenths of it (`FirmsCatalogue.WeekFull`). Both go by the last day at work, up to two of each in any seven days (`WeekOff`), so a weekend with half the team is judged no worse than one with nobody.
- A day off goes by it only for a team away on no more than three of those seven days (`WeekAway`). A team that comes in one day in three, or one day a week, is judged by its days as they are after its first days off.
- So a team from Monday to Friday is judged by its last day at work on every day of the week: its clients get what they were promised, its fee is whole, its plan asks for nobody more and a hand-over or a signature is taken on a Sunday. A working day nobody came in on costs that day alone. Of a four day week's three days off, one is a day with nobody.
- A smaller team is the team after two days at most, at once where a weekend has used the two. After a week with nobody there the team is forgotten, and the first day anybody is back counts at once.
- The firms' day keeps it, once a day, with the firm (`Firm.AtWork`); a page works it out from that and yesterday's crew. What goes by it: the support company's day, its pages and plan, the hand-over, the signature and the queue review a manager holds, and the plans of the firms that build ([Tech firms](tech-firms.md)). A product whose maker answers it with no say in its support (no record) is still judged by each day as it is, as before.

### The team plan

A support company's page has the **Team plan** of the other firms' products ([Tech firms](tech-firms.md)), by this feature's own sums (`SupportRules.Plan`, the section in `SupportPlanViews.Section`). It is for the work asked of the company now (`SupportPool.Load`: basic tickets before the engineers take any out), for a hundred tickets where nothing is asked yet, or for the number the player sets: **Tickets a day wanted**, the same slider, steps and **Type a number** as a product's pace, kept in the same field (`Firm.Want`).

- **Agents and leads** (`TeamFor`): the fewest people at work a day whose `Capacity` in a usual week answers the tickets left after the engineers' cut. A lead is planned from the seventh agent of a group, since with fewer to coach one more agent does more.
- **Account managers**: those the products handed over ask for now. A number of tickets says nothing about whose accounts they are, so it does not scale them.
- **Support engineers** count as they are, with what one more would save, in agents, until they take out the most they can.
- Each role stands beside who was there on the last day at work, with the people to take on or those beyond the plan; a line says how much of the plan's tickets that team answers in a usual week, and the rule of thumb gives the agents a hundred tickets take at each level. Nobody more is planned for two days off a week (see Days off).

A product on support only has no plan (`TechDirector.PlanSection`), and takes no share of the points another product's plan says it will get, as on the firms' day.

## A product's support

A product on sale that is no game has a say in its support (`SupportRec`, kept only while it says something): the service level it is sold at, the support company it is handed to, and whether it is on support only. A product with no record is supported as it always was. A product back at basic service with its own team keeps its record until its customers are over the support it had (`SupportRules.IsDefault`): their satisfaction goes 4 points a day towards the 55 per cent every product starts at, whatever the team answers, and then the record goes. So taking a product back from a support company and handing it over again wipes nothing.

- **Hand-over.** The product's card picks one of the player's support companies; the company needs an agent on its last day at work. The product keeps its level. Its maker's own support people no longer answer it.
- **Service level.** Basic, standard or premium, with the product's own team too. A ticket takes 100, 150 or 250 per cent of a basic answer (`EffortMille`). The maker's pages and the manager who gives out roles ask for the support people its tickets take at that level, after its engineers' cut (`TechDirector.SupportNeed`, `SupportRules.PeopleFor`). Satisfaction moves 4 points a day (`SatStep`) towards the level's aim (55, 70, 85 per cent), which unanswered tickets pull down to 30 per cent of itself and, for business and enterprise products at standard or premium, too few account managers to 60 per cent (`Aim`).
- **Churn.** `ChurnMille` is 1,275 less half the satisfaction plus a quarter of the support charge: basic at its aim is 1,000 (churn as it was), standard at its aim 945, premium 895. Tickets left unanswered raise churn first, by up to 100 per cent, as no support at all did (`Churn`).
- **The support charge.** Customers pay 8 per cent at standard and 18 per cent at premium on top of the price (`ChargeDay`): takings at the maker, booked as `reallife_transaction_tech_support_charge`.
- **Support only.** No engineering points go to the product (its share is read as none in the firms' day), so its makers work on the firm's other products, and its churn is 15 per cent higher (`OnlyChurn`).

## The queue

Each provider's team shares its day out between what asks it (`SupportRules.Run`, `Allocate`): the products handed to it and its contracts at work, or, for a maker, its own products that have a record (the others are answered first, as before). The order is the company's (`SupportDesk.Policy`): by customer type with enterprises first, all alike, or consumers first; within a class every item gets the same share of what it asked. A week on the queue answers 10 per cent more and adds burnout each day worked; a week on root causes raises the engineers' cut by half and takes 5 per cent of the agents' day.

## Money

- A support company bills the maker for each ticket answered (6, 9 and 15 dollars at the start's prices) and a month's account work for each customer (`BillDay`, `AccountFee`). Between two firms of the player's this is one sum a pair a day, booked as a cost at the maker (`reallife_transaction_tech_support_fee`, row `reallife_books_tech_support`) and as a credit at the support company (`reallife_transaction_tech_support_recharge`, row `reallife_books_tech_support_recharge`). It is no sale: neither side is takings or marked for tax, so the group's, the company's and the tax pages count nothing twice. The company's thirty days of it are kept on its desk record (`In30`) for its page.
- An outside contract earns its fee a day by the cover it was given and is billed every 30 days: the support company's takings.
- **The income options** (`TechProfitRules`): **Other tech company income (%)** moves what an outside client pays (`FeeOf`, `OutsideTicket`) from the day a contract is signed. An offer that waits is named at what it would be signed for now (`FeeNow`) on both interfaces and in the desk session; a signed contract keeps its fee. What the player's own firms bill each other is a transfer and stays, and the customers' support charge is a share of the product's month, so it follows that product's own figure.

## Outside clients

- **Who.** The city's companies that a tech firm can work for (`CityClient`) and the rivals' products with at least 300 customers of which a hash lets 40 per cent buy outside (`BuysOutside`).
- **Offers.** A client shops for 14 days in each 120 (`Shopping`). A support company with a team is asked on about 7 per cent of days at a middling name, more with a better one. On one such day in three the asker is a rival's product if one is shopping and free (`RivalAsks`), otherwise a company in six picks (`Make`). An offer waits 7 days; a company holds 3 offers and 12 contracts.
- **The fee** (`FeeOf`): the tickets at the level's ticket fee plus 25 per cent, and a retainer by the client's size and level, times the term's factor (six months 110 per cent, a year 100, two years 92), at the other tech companies' income option.
- **Signing.** In the Contract talks session at the owner's desk (the term, the level a step up or down, sign, decline or leave), or on the page while desk sessions are off. The talks are about the offer picked on the company's page while it is open, and else about the one that runs out first (`SupportLead`). What the firm cannot sign (no agent on its last day at work, twelve contracts, an offer that has run out) is refused before the hours are spent (`SessionDef.Refuses`). Held where no panel can be shown, they sign a year at the level asked only if the team still answers what that level promises with the client added (`SupportRules.Keeps`), and leave the offer waiting otherwise.
- **Service.** A client expects 60, 75 or 90 per cent of its tickets answered by its level. A day under that is counted, a day at it takes one off; at two the player is told, at six the client is lost, with what it owed since the last bill, and the firm's name falls 4 points. A term run out adds 0.6 of a point. Ending early pays the days served (they stay owed on the contract, and the company's next day bills them with the rest: `Settle`) and costs 2 points. A client that left, lapsed, was declined or was ended does not ask the same firm again for 90 days (`Holds`).

## The city's providers and the rivals

Four of the city's companies sell support (`SupportCatalogue.RivalProviders`) and answer 93 to 99 per cent of their clients' tickets. A client that is not under contract with the player is with one of them, chosen again each time it shops by a hash of the client and its cycle, the same on every machine, so nothing of it is saved or sent. A rival's product that buys outside has its churn multiplied by what its support makes of it (`RivalChurn`, held between 900 and 1,150 thousandths), from the player's contract if one holds it, from its provider otherwise. The providers are a support company's competitors (`CompetitorRules`), and its page lists them with what each holds.

## The pages

- **A product's page** (both interfaces): the Customer support card with who answers, the level and its charge, what the tickets take in agents and account managers, the cover, satisfaction and churn, the fee within the group, and the buttons Hand its support over, Take its support back, Put on support only and Back into development.
- **A support company's page**: what to do next with its button, the team, its team plan, the queue by customer type, the money of the last day and the last 30 days, the order of answering, the team's week, the products handed to it, its contracts and offers, and the city's providers. The RLO interface has an overview with three figures and two tables and a Support section, and no Products section, since the company makes none. The sector's own page of a firm, where a page shows a firm of any kind, counts a support company's agents as its team.
- **Desk sessions**, in the game's work panel at the owner's desk: the Support queue review (weekly, a manager may hold it) and Contract talks (while an offer waits, the owner's alone). With these two a support company holds ten kinds of session, the office's own among them.
- **Staff and roles**: the support company and its four lines.

## Older saves

A save from before has no `reallife:tech_support` line (version 1) and loads with nothing handed over, every product at basic service and no client: every figure is as it was. New fields are appended to a record and a field cut off reads as its default. The last day at work and the week's days off are one field appended to the firm's own record in the firms' line (`Firm.AtWork`): a save from before has none, and its first days are judged as they are until a day at work is counted. A record whose product is gone or whose company is no support company any more is mended at the start and each day (`SupportRules.Mend`), and a product handed to such a company goes back to its own firm's team with a notice. A company moved to another building takes its records with it (`MoveRules.PartSupport`).

With the option off nothing is handed over, offered, charged or changed, the rivals' products are as before (`SupportRules.Calm`), and the saved line stays in the save, untouched.

## Going Public

The records, the contracts and the money are each player's own and never leave the machine. Which provider a client is with is worked out from the client alone. The rivals' day is the host's, so a guest's contract with a rival's product pays as any other and does not move that product.

## Cost

Nothing per frame. The day is one pass over the records, the providers and the contracts inside the firms' day, timed under "Tech: day, support": 0.05 ms for six support companies, 48 products at a level and 60 contracts, and 40 bytes allocated in a hundred days, measured offline. A page is written when it changes or is pressed.

## Tests

Options, Tests: a product's support handed to the first support company, its queue as it stands, an outside client asking for a quote, the first waiting offer signed for a year, and what was billed between the player's own firms on the last day. With Developer diagnostics on, each day logs "Tech check (support, day N)" with PASS when the fees paid and received are the same sum.

## Checks

`EconomyCheck --support` (`SupportChecks.cs`, `SupportChecks.Day.cs`, `SupportChecks.Plan.cs`, `SupportChecks.Week.cs`, `SupportChecks.Feelings.cs`, `SupportChecks.Sources.cs`, also in the whole run): the catalogue, the team's day, the sharing out by each order, satisfaction and churn at every level, the money within the group to the cent, contracts from the offer to each kind of end, offers by the firm's name and by kind of client, the providers and the rivals' churn, the records' mending and moving, customers who remember the support a product had when it is taken back and handed over again, a support company moved during the day, the save both ways and an older save, the roles and the desk, the income options' reach, the team plan against every team tried by hand and against the day itself (the team it names answers everything, one person fewer does not), the days off (weeks of a Monday to Friday team, a lost day, a four day week, one day in three, a thin weekend, a smaller team, a closed firm) and the client's whole fee for them, the people a product asks for at its level, the talks' refusal and choice, the sector's page of a support company, the day's cost, the texts in three languages and the sources where the parts join. The same flag runs the neighbours the new kind of firm touches: the competitors, the staff reference, the businesses' lines, the firms' internet and the careers' hiring run.

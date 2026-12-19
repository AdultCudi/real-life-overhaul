# `Scripts/Tech`

The tech sector and the professions: tech firms of the player's own, hiring, the infrastructure (data centres and the cloud), the player's professional staff, the city's tech sites and ventures. Each part has its own option and its own line in the save.

## Read first

- `TechDirector.cs`: keeps every part going; each part in partial files of its own (the apps' actions in `.Roles`, `.FirmsApp` and `.Deals`).
- `TechBridges.cs`: what it asks of the others.
- `TechDirector.Seating.cs`, `Firms/SeatRound.cs`, `Firms/SeatPlan.cs`, `Firms/SeatShifts.cs`: a professional at a tech firm without a shift given a free desk and a week of shifts, on the game's hour, newest first; the rounds and the week are game-free, the one file that touches the game's schedule is `SeatShifts` ([New hires](../../../../../docs/features/staffing.md#new-hires-a-role-and-a-seat)).
- `Firms`: the firms, one folder a part (Hiring, Infra, People, Sites, Venture).
- `Hiring`: the labour market, the player's ads, applicants and offers, a search firm's search and its rush, a hire's notice bought out ([Hiring professionals](../../../../../docs/features/tech-hiring.md)).
- `Studio`: the game studio under Living population, from the concept at the desk to its life after launch ([The game studio](../../../../../docs/features/game-studio.md)).
- `Titles`: the names of products and games: the rules a typed name is cleaned by and the made-up names of each kind and genre, the player's and the rivals', with the director's part in `TechDirector.Titles.cs` ([The game studio](../../../../../docs/features/game-studio.md), Names).
- `Sector`: the other tech firms under Living population: shared markets from the city, rivals by the same rules, the city's IT work, data centres' demand and fourteen desk sessions ([The tech firms' markets](../../../../../docs/features/tech-firms.md)).
- `Partners`: a product of the player's tech firm with a partner, a listed company or a startup, signed at the firm's desk: its work points, money and sales, its share of the takings by the work each side puts in, and who carries the costs; the rules, file, store and the screens' data (`PartnerViews`) are game-free, `PartnerGame.cs` is the only file that touches the game, the director's part is `TechDirector.Partners.cs`, `.PartnerDesk.cs` and `.PartnerPage.cs`, the two interfaces draw it in `TechApp.Partners.cs` and `Ui/Tech/TechLive.Partners.cs`, and the city's own backings and alliances are `Rivals/RivalryRules.Allies.cs` ([Partnerships](../../../../../docs/features/tech-partnerships.md)).
- `Deploy`: the products of the player's tech firms put to work for city companies and departments: four marks, offers, the client meeting at the desk, three ways to be paid, support and result, what a deal does to its client (an own business's customers, a listed company's share price, a department's trust), the rival side, and what goes wrong (attacks, the incident call at the desk, suits through the courts and the liability cover) ([Products at work for clients](../../../../../docs/features/tech-deployments.md)).
- `Research`: a tech firm's lab: points earned from its engineers' time and its scientists, spent with money on technologies for its products, and the rivals' labs by the same rules; the rules, tables and save are game-free, the day is `TechDirector.Research.cs`, the one file that touches the game is `ResearchGame.cs`, and the save line is `reallife:tech_research` ([Tech research](../../../../../docs/features/tech-research.md)).
- `Support`: the support companies: a kind of tech firm that answers customers for the player's other firms and for outside clients, with service levels, one queue shared out by customer type, a team plan in tickets a day, contracts signed at the desk, the city's own providers and the rivals' products that buy support; the rules, file, store and the cards' data (`SupportCard`) are game-free, the day is `TechDirector.Support.cs`, the one file that touches the game is `SupportGame.cs`, and the save line is `reallife:tech_support` ([Support companies](../../../../../docs/features/tech-support.md)).
- `Venture`: the startups and the player's firms raising; `FirmAccount.cs` is the money the investors put in, the floor the wallet must keep, the board and the wind down ([Startup money](../../../../../docs/features/startup-money.md)).
- `Sites/TowerFloors.cs`: the tech companies' towers on the floors core ([Floors](../../../../../docs/features/floors.md)): a building held a tower, a company a floor, the game's own panel at its door and its lift; the lobby and the rest of a company's floor are `TechSites`' own, laid again by the core's lift.

## Documentation

How it works, its rules and its tests: [Wiring (TechLinks.cs)](../../../../../docs/reference/wiring.md).
How the code is laid out, and how features meet: [Architecture](../../../../../docs/reference/architecture.md).

Maintained by the Real Life Overhaul maintainer.

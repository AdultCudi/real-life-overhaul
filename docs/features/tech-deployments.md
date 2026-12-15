# Products at work for clients

## In a sentence

A software, AI or security product of the player's tech firm can be taken on by a city company or a city department: the client rates it by four marks, offers a deal, the owner signs it at the firm's desk, the client pays each month in one of three ways and expects a result, and the firm's engineers must keep the deal supported. A player asked for it ("Business-to-Business Impact System"). This page covers the offers, the signing and the pay, what a deal does to its client (the player's own businesses, a listed company, a department) and the rival side. Failure (hacks, the incident call, claims) comes in the last stage of the same branch.

## Where the code is

- Folder: [`Scripts/Tech/Deploy`](../../Assets/Mods/RealLifeOverhaul/Scripts/Tech/Deploy/); the director's part in [`TechDirector.Deploy.cs`](../../Assets/Mods/RealLifeOverhaul/Scripts/Tech/TechDirector.Deploy.cs), the desk meeting's answers in `TechDirector.Deploy.Desk.cs`, the tests in `TechDirector.Deploy.Tests.cs`, the effects on the client and the rivals' news in `TechDirector.Deploy.Effects.cs`; the meeting as a desk session in [`Scripts/Wiring/Wiring.DeployLinks.cs`](../../Assets/Mods/RealLifeOverhaul/Scripts/Wiring/Wiring.DeployLinks.cs); the pages twice: in the game's frame (`Scripts/Tech/Deploy/TechApp.Deploy.cs`) and on the RLO interface (`Scripts/Ui/Tech/TechLive.Deploy.cs`).
- Option: **Products at work for clients** (`tech_deployments`, on, under the Tech section, needs **Tech firms**). Off, nothing is offered, no row or card is shown and no meeting is held; the deals already in the save stay in it, inert, and come back with the option.

```
Tech/Deploy/                    all but DeployGuide, TechApp.Deploy are game-free and compiled by EconomyCheck (TechDeployChecks.cs)
  DeployCatalogue                 every figure with its unit and reason, the 40 briefs (never reuse a number: it is saved on the deal)
  Deployment                      the deal, the file, the marks, the inputs the day reads
  DeployRules                     the four marks, the fit, the rating, the value, the three ways of being paid
  DeployRules.Offers              the day's offers, the caps, exclusivity, the push at the table, signing, ending, lapsing, mending
  DeployRules.Day                 a deal's day: support, the result, the floor, the pilot month, the bill, the term, the renewal
  DeployRules.Effects             what a deal does to its client: the base it reaches, the lift, the customers an own business gains, the mood and the trust, the own businesses gone
  DeployRules.Rivals              the rival side: who serves a client, its window, who takes a lapsed offer, the rivals' news, the card a page shows
  DeployGame                      the one file that touches the game: the player's businesses as clients, their takings, a loss booked at one
  DeployStore                     the save line "reallife:tech_deploy"
  DeployViews                     every page as data (a deal's page, a product's card), shared by both interfaces
  DeployBridges                   what it asks of the rest of the mod (the desk sessions, business pressure's promotion figure)
  DeployGuide                     the feature's entry, its tests and the Guide page's figures
```

## How it plays

1. **The product's card.** On a product's page in Tech, Products, a card "What clients see" shows its four marks out of 10 (Accuracy, Reliability, Security, Price), up to three clients that would take it or come near (with the mark that falls short and what it asks), and how many deals it has at work. A game, an app, a consumer product or a product with fewer than 4 features says why it is offered nowhere.
2. **An offer.** Each day an eligible product (a service, licence or AI model for businesses, on sale, 4 features or more, from a software studio, an AI lab, a cybersecurity firm or a consultancy) may be put to a client whose brief it meets on every mark to 70 per cent of what the brief asks. The day's chance is 35 per mille at a firm name of 500 and no sellers, lifted by the name and the sellers. A notice says who wants what and the yearly value, and the offer is a row in Tech, Contracts, after the contracts. It waits 7 days. A firm holds at most 3 open offers, a product `3 + features / 6` deals (at most 8), a firm 16 at work, the file 64 records.
3. **Who asks.** A department (14 briefs, from the City Treasury to the Department of Parks) or a listed company of a trade (26 briefs: a growth brief and a security brief for each of 13 trades). A department's share of the offers is 100 per mille and an eighth of the firm's name, at most 225, and none while an audit holds public work back. A software, web or design company or a holding is never a client.
4. **The deal's page.** The client's brief in its own words, the four marks against what it asks (a warning where one falls short), the yearly value, what each way of being paid would give at today's marks, the terms and the money. **Go to the desk** sets the office as the destination.
5. **The meeting at the desk.** At the firm's office, clicking the owner's own desk lists **Client meeting**. Three questions: how to open (take the offer as it stands, push for more, or pass), how the client pays, and the deal (plain, exclusive, or a pilot month first). Only a meeting sat whole signs. With desk sessions off, the deal's page asks the same three things and has **Sign the deal**; both call `TechDirector.DeploySign`.
6. **Pay.** A deal runs 12 months and is billed monthly. **Flat licence** pays 800 thousandths of the year's value, billed in advance at the table. **Fee for each use** pays about 1000, billed in arrears, with the city's cycle (a recession cuts it) and half the lift. **Share of the gain** pays 1250 at a result of 800, in proportion to the lift against a good product's, at most twice that, nothing at nothing. **Exclusive** pays 30 per cent more, takes no other client in that trade for that product, and is refused for a small listed company. A **pilot month** pays half, and the client stays only if the result averaged 600 or more (else it leaves, with no penalty). A company pays 14 days after a bill, a department 25.
7. **The deal takes the engineers.** Before the firm's own products get theirs, each deal takes engineering points a day: 1, 2 or 4 by the size of a listed client and 3 for a department. A day short costs 15 thousandths of the result (at most 20 days' worth).
8. **The result.** What the marks give, less the drift (none for 90 days after the product's last feature, then a thousandth a day, a model two, at most 250) and the shortfall. A month's result moves the firm's name (900 or more +10, 700 to 899 +6, under 400 -10). A result under 3.5 for 30 days running makes the client cancel (name -60). A deal that averaged 600 or more is offered a renewal in its last month, a twentieth dearer. The player may end a deal early after the game's question box (name -30). A withdrawn product's deals wind down within a month, with no claim.

9. **Your own businesses as clients.** A business of the player's that is one of the game's own, takes customers (business pressure must be on) and sold something yesterday may be offered a deal for its trade, at 150 per mille of the offers while the player has one. A growth product brings it per cent more customers equal to a tenth of the deal's lift in thousandths, at most 6, through the same chain of ambient figures the city, the company, the brands, Flare, the rivals and the faults use: `TechDirector.DeployFootfallOf` is a dictionary look-up by place, the link wraps the figure before it and puts it back on disconnect, and the promotion figure is written again through `BusinessDirector.Footfall` the day a deal changes it (signing, a new result, ending, the option off). The fee comes out of the business's own books the day it is billed; an own business is never exclusive and never sues. A loss at it (stage 3's incidents) is booked as a running cost under `reallife_transaction_tech_deploy_loss`. A business that is sold ends its deal quietly. With business pressure off no own business is offered a deal, and a deal already at work says so on its page.
10. **A listed company.** What the product reaches is a division of its turnover (a small company 2 per cent of it, a mid 1, a large 0.3), spread over the money year. The lift is a modelled figure on the deal's page ("takings up 4.8%, about so much a month"), and the gain since signing is kept on the deal. The share price moves through the market's own tape (`TechBridges.Stock`): 15 basis points when it signs, 8 up or down at a month's end (a month of 7 or better, a month under 4), 25 down when it cancels, at most 400 in all either way, and the deal remembers how far. No company's earnings or fair price changes. The City Ledger prints the signing and a month of 9 or better, and a cancellation.
11. **A department.** What the product reaches is 1,200,000,000 cents a year of its work. Its page says what the product did in the department's own words (assessments faster, permits cleared faster and so on, one text for each of the eleven departments that lift). A good month earns one point of the public's trust (`TechBridges.Fame`), and the deal remembers the total. The council's own budget is never changed.
12. **The rivals.** While the tech markets run, other firms' products already serve clients. For each client and lane a hash of a fixed seed says whether one does (four pairs in ten, 400 per mille) and which of the rival products that meet the brief (accuracy at 60 per cent of what it asks, sold to businesses) it is. The player's offer is made to such a client only inside its shopping window (14 days of each 360, staggered by hash) or while the rival's result at the brief is under 6 by the player's own rule on its marks and its drift. An offer nobody answers is lost to that rival (or the best that meets the brief) and says so; a renewal, an own business's offer and an offer with the markets off simply lapse. Each day each rival product draws 6 per mille for a signing (60 per cent), a good month (25) or an incident its product did not contain (15) at a client picked by hash, and one piece at most goes to the paper, moving a listed client's price the same figures as the player's. Nothing of this is saved or reads anything of the player's: it is the same on every machine and after every load.

## The numbers

Every figure is in `DeployCatalogue` with its unit; the Guide page reads them from there. A deal's value is `Base * price tier * (800 + rating / 5) / 1000 * the brief's scale` (cents a year at the start's prices): a small listed client 4,000,000, a mid 11,000,000, a large 32,000,000, a department 15,000,000. A support point at a result of 800 then earns 0.96, 1.3, 1.9 and 1.2 of the project rate (11,000 a point) for a small, mid, large client and a department, always above the managed service's 6,600, so a deployment pays a little better than the work for hire it takes the points from, for a product that has to stay good.

## Going Public

The player's deals are local and never sent, and an own client is only a business of the player's own (`GoingPublic.Mine`). The part adds no network message. The offers are rolled from the file's own seed and the game day, so a reload gives the same offers. The rival side is a pure function of a fixed seed, the shared rival products and the shared day, so every machine in a session says the same incumbents, windows and news. The market mood goes through the existing tape, which a guest follows and an older RLO never reads.

## Older saves

No line, no deals. A line of a newer version is read as far as it can be and kept as it was. Records are appended to at the end only.

## Cost

Nothing per frame: no `Update`. The deployments' day runs once in the tech director's day pass (hot spot "Tech: day, deployments") over at most 64 deals, the firm's products, the player's businesses and at most 32 rival products. The Ambient link is a dictionary look-up by place when business pressure writes a figure, and returns at once when no deal has customers to give.

## Tests

Options > Tests: **Offer a product to a client now**, **Sign the first offer**, **Let a month of a deal pass**, **A rival makes the news at a client**; each works when pressed or says why not.

## Checks

EconomyCheck `--techdeploy` (`TechDeployChecks.cs`): the catalogue and the briefs' words, the marks, the fit and the offer line (with a negative control), the day's offers and their caps, exclusivity, the class mix, the three ways of being paid over a whole term, the pilot and the push, drift, shortfall, the floor, the renewal, a withdrawn product, mending, the income band, every page's text and placeholders, the save, and the sources. The second part (`TechDeployChecks.Rivals.cs`) holds the rival side (incumbents the same on repeat and on a second instance, their share of the pairs, the windows, the rivals' marks being the player's functions, the gate on offers, a lapsed offer's taker, the news and its bounds, nothing of the player's changed), the effects (the customers, the base, the gain, the mood and the trust with their bounds, a month's note, a sold business), the own offers, every effect and rival line of every brief, class and stage, and the sources of the Ambient link, the game file and the stories.

## Left for the last stage

Hacks and incidents at a client (the attempts, the incident call at the desk, the loss booked at an own business through `TechDirector.DeployBookLoss`, a listed company's mood of minus 35 and a department's minus 2 points of trust), claims through the courts and the liability cover, cancellation claims, and the final Guide and docs.

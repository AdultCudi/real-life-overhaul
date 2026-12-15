# Tech research

## In a sentence

Each tech firm of the player's that makes products has a lab. It earns research points from its engineers' time, its scientists and its kind of firm, and the player spends them, with money, on technologies that change how the firm's products sell and what they cost to run. The listed companies and the city's startups research too, by a plan. It runs under the other tech firms' shared markets ([Tech firms](tech-firms.md)) and has its own option, Tech research. A game studio's lab has a tree of its own for its games, the review at the owner's desk asks what the lab does with its work, and the rivals learn from a lead that is published.

## Where the code is

- Rules, tables and save, game-free: `Scripts/Tech/Research/`. `ResearchCatalogue.cs` (every figure, with its unit and reason), `ResearchTable.cs` (the 60 technologies of the five trees), `ResearchEffect.cs` (what a lab has learned, as changes in thousandths), `ResearchFile.cs` (the labs, their technologies and projects), `ResearchRules*.cs` (points, quotes and projects, the day, the review, the rivals' plans, what a manager chooses and what a lab tells, `ResearchRules.Games.cs` for the third question, the rivals learning and the rival studios, `ResearchRules.Year.cs` for the year test), `ResearchStore.cs` (the save line `reallife:tech_research`), `ResearchViews.cs` and `ResearchViews.Lab.cs` (the lab's page as data, the same for both interfaces), `ResearchGuide.cs` (the feature list entry, the Guide's figures and the five tests). The one file that touches the game is `ResearchGame.cs` (the wallet, the booking and the way to the desk).
- The game's side: `Scripts/Tech/TechDirector.Research.cs` (start and stop, the day, the project, the notices), `TechDirector.ResearchPage.cs` (what the pages read and press, the question Accept asks, the notices nobody asked for), `TechDirector.ResearchDesk.cs` (the review at the desk), `TechDirector.ResearchGames.cs` (what a studio's lab has learned read into its games, the third question, the rivals learning, the paper's lines), `TechDirector.ResearchTests.cs` and `TechDirector.ResearchYear.cs` (the tests), `Scripts/Wiring/Wiring.ResearchLinks.cs` (the desk session).
- The pages: the RLO interface `Scripts/Ui/Tech/TechLive.Research.cs` (the Research section of a firm), the game's own frame `Scripts/Tech/Firms/TechApp.Research.cs` (a section on the firm's page and the lab's page). Both read the same `ResearchViews` and press the same director methods. A product's page says what research gives it, and a firm's rivals page lists the rival labs.
- Option: Tech research (`tech_research`), under Tech firms, on by default. The effects live in the markets' day, so it does nothing with them off.

## The model

A lab holds a bank of research points, a research share, what it owns and what it is working on. A technology belongs to a tree of one kind of product (Service, App, Licence, Model, and the studio's Game tree), has two or three levels, may need others first, and has a price in points and money and days on a bench. A firm gets the tree of every kind of product it makes. Every technology changes figures that already exist, through `Product.Edge` (a struct set each morning, never saved): the rules read it where they work the figure, so a product with no research is run to the digit as it was. Numbered features stay as they are: a technology changes how the features sell and cost to run.

## The Game tree

A game studio's lab has the Game tree, ids 501 to 512, in the same three branches. Build: Engine tools, Art pipeline and Design tools raise the craft of the studio's engineers, designers and producers (+0.2, +0.3, +0.5 points at the three levels, kept in thousandths so a fraction of a point is carried and counted), and the Studio engine upgrade adds craft and cuts the work a new game needs by 2 to 3.5 per cent (it needs the studio's own engine built, and the card says so with the price still shown). Run: Build automation leaves 3 to 7 per cent fewer bugs, Netcode cuts server cost by 10 to 25 per cent, Anti-piracy the share who pirate by 3.5 to 9 per cent, Live operations adds 1 to 2 per cent copies after the launch window. Grow: Community tools make news excite 5 to 15 per cent more, Wishlists and demos lift the game's appeal by 1 to 3 per cent, Localisation adds 1 to 2 per cent copies and Modding support adds 1 to 2 per cent copies and a little appeal. The costs are the common table times 1.3 (the whole tree is 25,584 points, $383,760 and 630 bench days). A technology works on every game of the studio from the day it ends; the work of a game is fixed at its greenlight and a game keeps it. The figures were measured with the studio's own ten-year sim and are the design's tables scaled to it: a whole tree is worth 22 to 23 per cent of a studio's takings over ten years at years of 365 days and 27 to 29 per cent at 60, a researcher makes 102 to 122 per cent of a studio that does not research (up to 128 per cent at 60-day years) and keeps 104 to 138 per cent of its profit, because a studio keeps about 45 per cent of what it takes. A studio's payback stays inside 120 to 360 days. A studio is offered only its own tree, and a software firm never the Game tree.

## Points

A day's points are the engineers' points left after the client contracts times the research share (0 to 40 per cent, a tenth a step, none at first), plus the scientists' part (a research scientist 0.6 of a point a day on top of their other work, a machine learning engineer or data scientist 0.25), times the kind of firm's bonus, the review's state and how hard the lab is pushed. The products lose exactly the points the lab takes. Fractions are kept, so a firm of one engineer is not rounded to nothing, and the share is read on the day, so nothing is banked as a rate. A firm's first lab starts with 20 points for each feature its products already have, at most 1,500, once.

## Projects

`ResearchRules.Quote` gives the price before the player is asked and again at the moment they accept: points, money (15 dollars a point at the start's prices, scaled by the city's price level, booked at the firm as `reallife_transaction_tech_research` and counted as research and development for the quarter's relief), days, and the reason it cannot be started (the option, no lab, a top level, a need, a project already on it, no bench, short of points, short of money). One project may take a technology up several levels at 5 per cent off for each level past the first. The pace buys days with points (fast 0.6 of the days for 1.5 of the points, rush 0.35 and 2.5, at least 3 days). A firm has one bench and one more for each 15 professionals, at most 4. After a whole tree the lab can research generations without end.

## The pages

The Research section of a firm (kit) or the lab's page (the game's frame, opened with Open the lab on the firm's page): the bank, the day's income by source, the research share with what it costs the products, the review's state and Show me the desk, the technologies by branch with each one's level and state, the picked technology's card with the figures it moves, what it needs (a tick each), the level and pace with the price said beside them, the reason it cannot be started and Accept, which asks the game's own question first. `ResearchViews` is the one source of every line, so the two interfaces cannot differ in what they say. A notice of the lab opens the page.

## The review at the owner's desk

`Wiring.ResearchLinks` registers one session, Research review, while the part runs: due every 14 days, at the owner's own desk in the office of a firm that has a lab, and a manager may hold it. Question one, where the lab pushes (Build, Run or Grow: projects of that branch begun in the fortnight take 15 per cent fewer days); question two, how hard (steady, a crash of 30 per cent more points that leaves 6 per cent technical debt, or careful, 10 per cent fewer points that pays 4 per cent debt down). A review lifts the lab's points by 15 per cent for the fortnight; a lab that goes 28 days without one drifts and earns 10 per cent fewer. A manager's review lasts as long as their skill allows, steers to the branch of the oldest project (else the one with most to learn) and is steady, careful when the firm's debt is over 400 thousandths, never a crash (`ResearchRules.SoundBranch` and `SoundHard`).

## The third question: what the lab does with its work

The review asks last what the lab does with what it learned, and the choice stands until the next review (`LabFirm.Publish`, saved). Publish gives the firm's name 2 per cent, once, for work finished since the lab last published or patented (`LabFirm.Fresh`), so a fortnightly review cannot farm it; the rivals close a fifth of the gap to the lab each month. Patent takes 30 per cent of the points of the last project begun (`LabFirm.LastRp`) in money at 15 dollars a point, from the wallet first, booked as research and development; the rivals close 3 per cent of the gap each month. If the wallet is short the lab keeps its work in house and the notice says so. Keep it in house costs nothing and the rivals close a tenth. A manager keeps it in house and never spends the owner's money. `TechDirector.ResearchPublish(place, answer)` is the one method (0 publish, 1 patent, 2 keep). The lab's page says what the lab does with its work, and the paper tells when a lab with new work publishes or patents and when a lab finishes every technology of a tree.

## What a lab tells

`ResearchRules.Remind` says, once, that the bank can pay for a first technology (one firm a day), that a review is due, and that the lab has drifted, only for a lab the player has taken up. What has been told is saved in part `k` of the save line. The rival companies' first results, a project begun and a project finished are told too.

## The rivals

Every rival product has a lab number (`RivalProduct.Lab`), set 180 days behind its own income the first day and filled each day from its team's points. A deterministic plan of 18 steps for each of 15 styles and four trees turns the number into what it has learned, at a part of a player's strength, and it stops at the second level of the second tier. A step finished in a market the player sells in is a notice and a tier 2 step a line in the City Ledger. The number is the 18th field of the rival record, which Going Public guests read from the host; an older reader reads the first 17.

## Ties to the neighbouring features

Three rules join the labs to the features beside them, each reading one number the lab already makes (`TechDirector.ResearchTies.cs`, `HoldingDirector.Lab.cs`, `DeployRules.cs`, `PartnerRules.Research.cs`). With the option off, or with nothing learned, each is a no-op and every figure is what it was.

- **The marks a client rates a product by** (Products at work for clients). `DeployRules.Marks` reads the product's `Edge`: Accuracy is the features' appeal times one plus `Edge.Appeal`, never past 1,500. Reliability gains a quarter of the outage cut (`-Edge.Outage / 4`, at most 62 thousandths, never past 1,000). Security closes `-Edge.Breach` of the gap to 1,000 (at most 325 thousandths of it). Price is not touched. A rival's marks (`DeployRules.RivalMarks`) go through the same three functions on its own `Edge`; a rival has no breach channel, so its Security stays. No field is added to a deal: the marks are worked from the product each day, so a deal signed keeps the marks it was signed at as before.
- **The holding company's pooled lab** (the fifth synergy). Each firm's lab asks the group once a day (`TechBridges.LabPool`) how many thousandths of its own points the labs linked to it add. The group answers from yesterday's incomes (`TechDirector.LabIncomeOf`, kept for a day with no pooling, and kept in the save line so the first night after a load pools too), so the order the labs are asked in changes nothing. It gives `HoldingCatalogue.LabPoolMille` (100 thousandths) of the other linked labs' income by the group's capture, at most `LabPoolMost` (500 thousandths) of the firm's own, and it counts into the six per cent cap at the points' wage value (3,125 cents a point at the start's prices, by the price level) with what the other synergies saved: the gift is cut to the room the cap has left. Linked means in the pool, or in one merged company, so a lab that is out of the pool gives and gets nothing, and a strained group captures a tenth less. The lab tells back what it was given (`TechBridges.LabPoolGave`) for the Synergies tab, which shows the row as the other four, with yesterday's gift in points.
- **Partnerships.** A rival whose company or startup is a partner of one of the player's firms does not learn from that firm's lab while the deal runs (`TechBridges.ResearchPartnered`, set by the partnerships, read by the rivals' learning). A partner's points never enter the lab: `ResearchDay` reads the firm's own crew.

What the ties are worth at most (measured by `EconomyCheck --research-ties`, a whole tree at the top level on a product of its kind, the firm's security at 600):

| Tree | Appeal (after the curve) | Accuracy | Reliability | Security |
|---|---|---|---|---|
| Service | +9.0% | +90 | +62 | +110 |
| App | +2.7% | +27 | +46 | +42 |
| Licence | +22.0% | +220 | +62 | +104 |
| Model | +15.5% | +155 | +62 | +113 |

The marks are in thousandths (1,000 is 10 out of 10); the Accuracy figures are those of a product whose features' appeal is 1,000. The pooled lab: two linked labs of equal income give each other 10 per cent; the most any lab gets is 50 per cent of its own; three labs of 12, 7 and 21 points a day over thirty days earn 19.9 per cent more together. A point is worth 31.25 of wages at the start's prices, so a lab of 10 points a day given the most is worth 156 a day to the cap, and the cap (6 per cent of the linked businesses' takings, less the other synergies) cuts it where the group is small.

## The city learns

Every 30 days, on the host or a lone player, each rival whose lab is behind the player's lab that has spent most on its tree closes a share of the gap (100, 200 or 30 thousandths, by what that lab does with its work). A rival in its first 180 days learns nothing, a lab is never lowered or taken past the end of its plan, and a rival partnered with the firm learns nothing from it (`TechBridges.ResearchPartnered`). A step it crosses is the same notice and City Ledger line as a step it earned. The rival studios research too: their releases score a point higher for each 400 (indie), 300 (mid) or 200 (big) days since the labs began, at most 6, from `ResearchFile.FirstDay`, which is saved and moved on by the days the part stood still (the days it did not run are not counted); a guest never rolls releases and applies the host's.

## Older saves

A save with no line loads empty; every product, feature, customer and price stays as it was. Labs open with the heritage, no share set. The rivals start 180 days after the update. With the option off, nothing is earned, spent or applied and the clocks stand still; the days it was off are given back on switching it on.

## Going Public

The player's labs, technologies, projects and reviews are the player's own and never leave the machine. The rivals' labs are the host's, carried in the rival record.

## Cost

Nothing per frame. The day is one pass over the labs (one a firm, at most 512 firms, 60 technologies and 4 projects each) timed under "Tech: day, research", one table walk a product a morning and one over the rivals. A page is written when it changes, a click does a quote.

## Tests

Options, Tests: give the first lab 1,000 points, finish its projects now, hold a review now (a manager's three sound answers), show the rivals' labs, and a year of the labs now, which works the first lab and every rival's lab through 365 days on copies (the lab takes the cheapest technology it can whenever a bench and the points allow, `ResearchRules.Year`) and tells the projects, the points, the money and how far the furthest rival gets, changing nothing. Each says in a notice why it cannot run. With Developer diagnostics on, a line for each lab opened, project begun and ended, review held and rival step says PASS.

## Checks

`EconomyCheck --research-ties` (`ResearchTieChecks.cs`, also in the whole run): the marks with nothing learned to the digit, at each cap and extreme and for every tree, the rivals' marks, the pooled lab with no other lab, forty linked labs, capture at its least and most, a strained group, pool out, a merged company, the order of the labs, the cap and the price level, the partners, the words and the sources where the ties are joined. `EconomyCheck --research`: the catalogue, points, quotes and projects, effects by figure, neutral means identical, the appeal curve, the rivals, the balance over ten years, the save, the review, the option off, the sources, the exploits, the desk, what a manager chooses, the reminders, the page's lines, the words, the wiring of both interfaces, and the time. `--research-print` prints the measured balance, the studio's tables too. The Game tree, the third question, the rivals learning, the studio edge, the year and the pages' lines are held in `ResearchChecks.Games*.cs` and `ResearchChecks.Finish.cs`. The balance bands: the rival labs leave a firm that does not research at least 92 per cent of its ten-year profit, a researcher makes 95 to 125 per cent, a whole tree is worth 20 to 32 per cent of the last year's takings, and payback stays within its kind's band.

## The measured balance

Measured with the sector's and the studio's own ten-year sims (`--research-print`), eight seeds, years of 365 days and of 60. Each figure is in thousandths of the same firm with no lab and the rivals' labs off, unless it says otherwise.

| a firm that makes | rivals' labs leave a firm that does not research | a researcher keeps | a whole tree is worth (last year's takings) |
|---|---|---|---|
| a business service, small | 963 | 1,142 (payback 360 days against 330) | 1,303 |
| a company service, small | 993 | 1,061 (131 against 126) | 1,211 |
| an app for people, small | 952 | 1,031 (362 against 314) | 1,306 |
| licences, small | 969 | 1,070 (17 against 16) | 1,227 |
| a model for companies, small | 985 | 1,115 (366 against 366) | 1,213 |
| a business service, twice the engineers | 975 | 1,200 (314 against 297) | 1,224 |
| a company service, twice the engineers | 994 | 1,147 (171 against 168) | 1,214 |
| an app, twice the engineers | 988 | 1,042 (333 against 306) | 1,075 |
| licences, twice the engineers | 951 | 1,188 (15 against 14) | 1,210 |
| a model, twice the engineers | 979 | 1,230 (548 against 548) | 1,222 |

At years of 60 days the same firms read 965 to 994 left to a firm that does not research, 1,016 to 1,199 for a researcher and 1,075 to 1,312 for a whole tree. The bands: the rivals' labs leave at least 920, a researcher 950 to 1,250, payback within its kind's band or 15 per cent later, a whole tree 1,200 to 1,320 for the sims' firm (1,050 to 1,320 for the larger).

A game studio, takings over ten years (indie, mid, big): a whole Game tree adds 23.1, 22.5 and 22.8 per cent at years of 365 (27.9, 27.5 and 29.1 at 60, band 15 to 32); a researcher makes 102.6, 115.9 and 122.4 per cent of a studio that does not research (104.4, 120.3 and 127.9 at 60, band 95 to 132) and keeps 104 to 138 per cent of its profit, never under 95; the payback of the studio's capital is 126, 203 and 143 days plain and 133, 171 and 114 with a researcher (band 120 to 360, 15 per cent more allowed). A single Game technology pays back in 50 to 500 days at its first level (Build automation 53, Anti-piracy 210, Community tools 513 for an indie studio at years of 365), 700 to 1,900 at later levels and 750 for the engine upgrade, so a small studio picks and a large one buys all.

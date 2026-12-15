# Partnerships between tech firms

A product of one of the player's tech firms can take a partner: a listed company that makes software or AI models, or a running startup of the city. The deal is signed at the firm's own desk in the session "Partnership talks". The partner puts work points on the product, may bring money up front and its own sales, and takes a share of the product's takings by the work each side has put in. The player chooses who carries the product's hosting and marketing. It runs under Living population, Tech firms rebuilt (the sector) and its own option "Partnerships between tech firms" (`tech_partners`, default on). Off, no talks are held, no deal advances, and a deal already signed stands still in the save: its clocks are given back when the option is on again, so nothing lapses meanwhile.

Code: `Scripts/Tech/Partners` (rules, file, store, text, views and guide are game-free; `PartnerGame.cs` is the only file that touches the game), `TechDirector.Partners.cs` (the day's work, the approach, ending a deal), `TechDirector.PartnerDesk.cs` (the session) and `TechDirector.PartnerPage.cs` (what the screens show and press), `Wiring/Wiring.PartnerLinks.cs` (the session's registration), `Tech/Partners/TechApp.Partners.cs` (the old interface) and `Ui/Tech/TechLive.Partners.cs` (the kit), and for the city's side `Tech/Rivals/RivalryRules.Allies.cs`. The checks are `EconomyCheck --partners` (`PartnerChecks.cs`, `PartnerChecks.More.cs`, `PartnerScreenChecks.cs`).

## The deal

One deal is one product and one partner, on four terms agreed at the desk, each a choice of three:

| Term | Choices | What it sets |
|---|---|---|
| Help | A light hand (0.5 times), a full partner (1 times), a lead partner (2 times) | The partner's points a day as a ratio of the points the firm's own people put on the product, never above the partner's cap |
| Brings | Their people only; money up front; money and their sales | The advance, and the sales reach |
| Costs | Shared as the work is; they carry all; you carry all | Who pays the product's hosting and marketing |
| Term | Six months, a year, two years | Billing months (`CalendarRules.BillingMonthDays`), the one clock |

A partner that is a startup has no money to put up front: it brings its people, and its sales if asked.

**Who can partner.** A listed company with a team in the shared markets (`SectorCatalogue.CompanyTeam` above nothing: six of the twelve), or a startup with a running product that no listed company has bought. A product that is a game is the studio's. A listed company takes part in two deals at once, a startup in one (`PartnerCatalogue.SlotsCompany`, `SlotsStartup`).

**The partner's points.** `PartnerRules.Points`: the firm's own points on the product (at least `SoloFloor`, 16, so a firm with nobody building still gets a start) times the help, never above the partner's cap: a listed company's team times four (Signpost Search 800 a day), a startup's whole team (24 to 96). The points join the product's build in the sector's day (`TechDirector.Sector.cs`, `SectorProductDay`); their faults are the firm's crew's. They are never counted as the firm's own research and development, so the relief and the cap on it are not touched.

**Effort and share.** A ledger holds what each side has put in since signing: `Mine` (the firm's points a day, plus a head start, the work already built into the product) and `Theirs` (the partner's points, plus the worth of its advance and of its sales spread over the term). The partner's share of the takings is `Theirs / (Theirs + Mine)` in thousandths, plus 80 when it sells the product too, plus 150 when it carries all the costs, less 100 when the firm does, kept between 100 and 600. It is worked each day from the ledger and never saved. With 200 points against 100 the partner has a third. A partner that has put nothing in has no share.

**What it brings and costs, each day.** `PartnerRules.Settle` splits a day's money to the cent, at the start's prices (the books take it at today's prices): the share of the takings, the part of it that earns the advance back first (never paid out) and the rest paid as a cost of the firm (`reallife_transaction_tech_partner_share`), and the part of the hosting and marketing the partner carries, booked as money in at the firm (`..._partner_costs`, a takings key). The advance is three months of the firm's own build cost on the product (`AdvanceDays` 90) booked as capital in (`..._partner_advance`). Signing costs a fee of 80 points of work (2,500 dollars at the start's prices), less up to half with Law.

**Awareness.** A partner that sells the product adds 400 thousandths of awareness, 550 when it sells in the product's market, next to the launch channel's boost and never above 700 together (`TechDirector.Sector.cs`).

## On the screens

Both interfaces draw the same data (`PartnerViews`, game-free; the director writes it into one page object when a screen is written): the kit as a `TechCard`, the old interface as an `InfoBox` section. Nothing is read in a frame.

- **A product's page, card "Partnership".** Without a deal it says what a partner does and lists up to eight partners (a step on the kit, the game's selector on the old interface), best fit first: a partner that sells in the product's market and has a better name than the firm's, then the listed companies by their name, then the startups. Each is written "Name: Keen", "Name: busy" or "Name: said no". Under the one chosen: the points a day it would put on the product for a light hand, a full partner and a lead partner (never above its cap), whether it sells in the market and the awareness its sales would add, the advance on offer (a startup has none), the signing fee, and how it would answer the usual terms (Hard, Open or Keen; as a figure too with Developer diagnostics or Law 40). A partner that is busy or said no says the day it will talk again. "Ask {partner} to the table" is `TechDirector.Ask`: the approach is kept 14 days and the way to the firm's desk is marked on the map. With an approach waiting the card also offers "Show me the way" (marks it again) and "Call off the talks" (takes the approach back). The choice of partner is kept in the director, so both interfaces agree.
- **With a deal** the card says who it is with and until when, the terms agreed, the work each side has put in, the points the partner puts on the product today, its share of the takings and of the costs, the advance and how much of it is earned back, and what has been paid and carried. "End the partnership" asks the game's own question (it names the notice and any advance to be given back) and gives the notice; under notice the card says the day and offers nothing. In the last 30 days "Sign again" asks the same partner to the table to renew.
- **A new product** asks "Look for a partner", no until changed (a step on the kit, the selector on the old page). Yes asks the partner that fits best and can be asked to the table as soon as the product is started (`TechDirector.NewProduct(..., seek)`), or says none is free. A game takes no such question: the studio pitches its own.
- **A firm's Rivals page** has the card "Partners and allies": the firm's deals, the city's backings and alliances and the last deal that ended, six lines at the most (`PartnerViews.City`). On the kit it is the side card of the Rivals table; on the old interface a section of the Competitors page.

## The city's side

The city's listed companies take part by the same rules (`RivalryRules.Allies`, saved in part `y` of `reallife:tech_rivals`; it runs on the host or a lone player only and never reads or changes a record of the player's: the world holds the player's deals as figures, `RivalryWorld.Partners`). At most three allies at once, backings and alliances together, each lasting six billing months:

- **A backing**: a listed company that sells in the market of a funded startup (120 days of money, at seed or later, with a product, not bought, not allied and with no deal of the player's) backs it, at 1 in a thousand a day for each such startup. The startup has three tenths of the backer's marketing a day and a sixth of its team added (a buy adds half and a quarter, so a backing is the smaller thing; `RivalryCatalogue.AllyBackMarketing`, `AllyBackPoints`). When it ends the backer buys the startup three times in ten by the existing path (`VentureRules.Sell` at the sector's price, the player's own holdings paid by the waterfall, then `Back`), otherwise it goes on alone. A startup that fails, or is bought by another company, ends its backing at once.
- **An alliance**: two listed companies that each have room build together, at 1 in a thousand a day for each pair. Each company has a sixth of the other's team added, spread over its own rival products. Not in a market where either has a deal of the player's.
- **At most one new ally a day.** A listed company takes part in two deals at once, the player's and the city's together; a company the player has two deals with takes no ally. A startup takes one backing or one deal of the player's. The player's page counts the city's allies when it says a partner is busy.
- **Told** as a reaction of kind `ReactKind.Partnered` (11): a line in the City Ledger, a notice against a firm only when the backed startup sells into a niche the firm sells in, and a line on a founded firm's "Coming at you".
- **The copy rule.** A rival whose company or startup is a partner of one of the player's firms does not copy that firm's lead while the deal runs.
- With the option off the allies stand still in the save and push nothing; the pushes are never saved.

## At the desk

From the product's page the player asks a partner to the table (`TechDirector.Ask`): the approach is kept 14 days, one for each firm, and the way to the firm's desk is marked on the map and told. At the owner's own desk, the session "Partnership talks" (not delegable: a manager does not sign a partnership) asks the four terms. At the end of the sitting the partner answers by one seeded roll against its odds (`PartnerRules.Accept`: 500, plus twice Relationships, plus Selling and Law, plus a quarter of the firm's name above 500, less what is asked, moved by the agreement on costs and the term, less 60 when the partner sells in a market the product is behind in, plus 100 for a startup, plus 40 for a product with customers; kept between 50 and 950). The roll is on a stream of its own, so it is the same on every machine and for every reload. The fee is paid only when the partner says yes. A no costs nothing: the partner will not talk about that product for 30 days and the notice says whether the firm's name or the ask was the reason. A deal in its last 30 days can be renewed by asking its own partner again; the new term begins where the old one ends.

## How it ends

`PartnerRules.EndWhy`, once a day before the firms' day, in this order: the product or firm is gone, the partner is gone (a startup that is not running, or one a listed company bought), a notice the player gave has run out, the term's last day, the firm's name under 300 for 30 days running. The player can call a deal off: a notice of 30 days runs, everything goes on, then it ends. What the advance has not earned back is given back (booked as capital out, at no address when the firm is gone, so closing a firm never keeps a partner's money) when the player ends it or the product or firm is gone, and let go when the term runs out or the partner leaves. Calling off is refused, with the sum, when the wallet cannot cover it. Every end writes a line in the log (twelve kept) and a notice. The features built stay in the product.

## Save

`reallife:tech_partners`, version 1, in `TechWriter`'s format: part `h` (seed, next id, last day, first day), `d` the deals (a record per deal, new fields appended at the end), `a` the approaches, `c` the refusals, `l` the log. A save without the line loads with nothing; a record with fields past the known ones reads; an unknown part is kept; a deal for a product that is gone is dropped on load. The city's allies are part `y` of `reallife:tech_rivals` (the next ally's number is appended to its header `h`): an older save has none, an older RLO ignores the part, and a reaction of kind 11 is read back clamped to the last kind a build knows.

## Going Public

Deals are the player's own, on their own firms, in their own save. Nothing new is sent over the network. A guest in a session has no city startups to partner with and the city's allies do not run for a guest: the host's city is the host's.

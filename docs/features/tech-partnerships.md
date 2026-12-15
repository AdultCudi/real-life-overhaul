# Partnerships between tech firms

A product of one of the player's tech firms can take a partner: a listed company that makes software or AI models, or a running startup of the city. The deal is signed at the firm's own desk in the session "Partnership talks". The partner puts work points on the product, may bring money up front and its own sales, and takes a share of the product's takings by the work each side has put in. The player chooses who carries the product's hosting and marketing. It runs under Living population, Tech firms rebuilt (the sector) and its own option "Partnerships between tech firms" (`tech_partners`, default on). Off, no talks are held, no deal advances, and a deal already signed stands still in the save: its clocks are given back when the option is on again, so nothing lapses meanwhile.

Code: `Scripts/Tech/Partners` (rules, file, store, text and guide are game-free; `PartnerGame.cs` is the only file that touches the game), `TechDirector.Partners.cs` (the day's work, the approach, ending a deal) and `TechDirector.PartnerDesk.cs` (the session), `Wiring/Wiring.PartnerLinks.cs` (the session's registration). The checks are `EconomyCheck --partners` (`PartnerChecks.cs`, `PartnerChecks.More.cs`).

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

## At the desk

From the product's page the player asks a partner to the table (`TechDirector.Ask`): the approach is kept 14 days, one for each firm, and the way to the firm's desk is marked on the map and told. At the owner's own desk, the session "Partnership talks" (not delegable: a manager does not sign a partnership) asks the four terms. At the end of the sitting the partner answers by one seeded roll against its odds (`PartnerRules.Accept`: 500, plus twice Relationships, plus Selling and Law, plus a quarter of the firm's name above 500, less what is asked, moved by the agreement on costs and the term, less 60 when the partner sells in a market the product is behind in, plus 100 for a startup, plus 40 for a product with customers; kept between 50 and 950). The roll is on a stream of its own, so it is the same on every machine and for every reload. The fee is paid only when the partner says yes. A no costs nothing: the partner will not talk about that product for 30 days and the notice says whether the firm's name or the ask was the reason. A deal in its last 30 days can be renewed by asking its own partner again; the new term begins where the old one ends.

## How it ends

`PartnerRules.EndWhy`, once a day before the firms' day, in this order: the product or firm is gone, the partner is gone (a startup that is not running, or one a listed company bought), a notice the player gave has run out, the term's last day, the firm's name under 300 for 30 days running. The player can call a deal off: a notice of 30 days runs, everything goes on, then it ends. What the advance has not earned back is given back (booked as capital out, at no address when the firm is gone, so closing a firm never keeps a partner's money) when the player ends it or the product or firm is gone, and let go when the term runs out or the partner leaves. Calling off is refused, with the sum, when the wallet cannot cover it. Every end writes a line in the log (twelve kept) and a notice. The features built stay in the product.

## Save

`reallife:tech_partners`, version 1, in `TechWriter`'s format: part `h` (seed, next id, last day, first day), `d` the deals (a record per deal, new fields appended at the end), `a` the approaches, `c` the refusals, `l` the log. A save without the line loads with nothing; a record with fields past the known ones reads; an unknown part is kept; a deal for a product that is gone is dropped on load.

## Going Public

Deals are the player's own, on their own firms, in their own save. Nothing new is sent over the network. A guest in a session has no city startups to partner with: the host's city is the host's.

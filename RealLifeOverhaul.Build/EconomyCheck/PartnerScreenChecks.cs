using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// Partnerships, the screens and the city's allies (Scripts/Tech/Partners/PartnerViews, Scripts/Tech/Rivals/RivalryRules.Allies): the card of a product in each of its states, the question of a
// new product, the firm's Partners and allies, the city's backings and alliances over ten years (never more than three, never a company in more than two deals, never a record of the player's),
// the end of a backing, the pushes, the copy rule, the save's part y and an old save, the options off, and the two interfaces read as text. Game-free. --partners runs these with the rest.
internal static partial class Program
{
    private static void PartnerScreenChecks()
    {
        PartnerCardChecks();
        PartnerCityViewChecks();
        PartnerAllyRuleChecks();
        PartnerAllyEndChecks();
        PartnerAllyPushChecks();
        PartnerCopyChecks();
        PartnerAllyStoreChecks();
        PartnerScreenSourceChecks();
        PartnerScreenTextChecks();
    }

    // ---------------------------------------------------------------- the card of a product

    private static PartnerSource CardSource(Partnership deal = null, int day = 200, int picked = 0, bool figures = false)
    {
        var s = new PartnerSource { Product = "Brightsheet", Firm = "Acme Software", Day = day, Deal = deal, Own = 40, Month = 10000000L, Law = 20, Figures = figures, Picked = picked };
        if (deal != null)
        {
            s.DealCap = PartnerRules.Cap(deal.Kind, deal.Who, 0);
            s.DealPoints = PartnerRules.Points(s.DealCap, s.Own, deal.Help);
        }
        else
        {
            var list = new List<PartnerChoice>();
            PartnerRules.Candidates(new PartnerFile { Seed = 5 }, PartnerSightFor((int)SectorMarket.Apps, 500, day: day), list);
            s.Choices = list;
        }
        return s;
    }

    private static string PartnerLineText(ViewLine l) => l.Key + "|" + string.Join(",", l.Pairs ?? new string[0]);

    private static void PartnerCardChecks()
    {
        var fmt = new PlainWords();
        var page = new PartnerPage();
        // no deal: the about line, the partners listed best fit first, what the picked one would give, the fee and the odds, and the button that asks
        PartnerSource seek = CardSource();
        PartnerViews.Card(page, seek, fmt);
        Check(page.Shown && page.DealId == 0 && page.Count == 6 && page.Names.Count == 6 && page.Lines[0].Key == "reallife_tech_partner_about" && page.Names[0].Key == "reallife_tech_partner_option",
            "partner card: without a deal it says what a partner does and lists the six partners, best fit first");
        PartnerChoice first = seek.Choices[0];
        string[] keys = page.Lines.Select(l => l.Key).ToArray();
        Check(keys.Contains("reallife_tech_partner_fig_points") && keys.Contains("reallife_tech_partner_fig_reach") && keys.Contains("reallife_tech_partner_fig_advance") && keys.Contains("reallife_tech_partner_fig_fee")
              && keys.Contains("reallife_tech_partner_fig_odds") && !keys.Contains("reallife_tech_partner_fig_odds_figure"), "partner card: it gives the points, the reach, the advance, the fee and the odds as a word");
        ViewLine advanceLine = page.Lines.First(l => l.Key == "reallife_tech_partner_fig_advance");
        Check(advanceLine.Pairs.SequenceEqual(new[] { "partner", first.Name, "amount", fmt.Money(PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsMoney, PartnerKind.Company, 10000000L, 0)), "product", "Brightsheet" })
              && PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsMoney, PartnerKind.Company, 10000000L, 0) == 9000000L,
            "partner card: the advance it quotes is the one the desk would book, the work figure or what the product's takings back");
        PartnerSource nothing = CardSource();
        nothing.Month = 0;
        PartnerViews.Card(page, nothing, fmt);
        string[] nothingKeys = page.Lines.Select(l => l.Key).ToArray();
        Check(nothingKeys.Contains("reallife_tech_partner_fig_advance_nothing") && !nothingKeys.Contains("reallife_tech_partner_fig_advance") && nothingKeys.Contains("reallife_tech_partner_fig_fee"),
            "partner card: a product that takes nothing is told it has nothing to be advanced against, not a figure");
        PartnerViews.Card(page, seek, fmt);
        ViewLine points = page.Lines.First(l => l.Key == "reallife_tech_partner_fig_points");
        Check(points.Pairs.SequenceEqual(new[] { "partner", first.Name, "light", "20", "full", "40", "lead", "80", "cap", first.Cap.ToString("N0") }) && PartnerRules.Points(first.Cap, 40, 0) == 20
              && PartnerRules.Points(first.Cap, 40, 2) == 80, "partner card: a firm of 40 points is told 20, 40 and 80 points a day");
        Check(page.Buttons.Count == 1 && page.Buttons[0].Act == PartnerAct.Ask && page.Buttons[0].Enabled && page.Buttons[0].Pairs.SequenceEqual(new[] { "partner", first.Name })
              && page.Buttons[0].PlainKey == "reallife_tech_partner_button_ask_plain", "partner card: one button asks the picked partner to the table");
        PartnerViews.Card(page, CardSource(figures: true), fmt);
        Check(page.Lines.Any(l => l.Key == "reallife_tech_partner_fig_odds_figure") && !page.Lines.Any(l => l.Key == "reallife_tech_partner_fig_odds"), "partner card: with diagnostics or Law the odds are a figure");
        PartnerViews.Card(page, CardSource(picked: 99), fmt);
        Check(page.Picked == 5, "partner card: a pick past the list is brought to the last");
        PartnerViews.Card(page, CardSource(picked: -4), fmt);
        Check(page.Picked == 0, "partner card: a pick before the list is brought to the first");
        // a partner that is busy or said no: listed with its reason, the button cannot be pressed
        PartnerSource shut = CardSource();
        shut.Choices[0].Why = PartnerWhy.Refused;
        shut.Choices[0].Until = 230;
        shut.Choices[1].Why = PartnerWhy.Busy;
        shut.Choices[1].Until = 260;
        PartnerViews.Card(page, shut, fmt);
        Check(page.Names[0].Key == "reallife_tech_partner_option_refused" && page.Names[1].Key == "reallife_tech_partner_option_busy" && page.Lines.Any(l => l.Key == "reallife_tech_partner_why_refused"
              && l.Pairs.Contains("230")) && !page.Buttons[0].Enabled, "partner card: a partner that said no is listed so, says until when, and cannot be asked");
        shut.Picked = 1;
        PartnerViews.Card(page, shut, fmt);
        Check(page.Lines.Any(l => l.Key == "reallife_tech_partner_why_busy" && l.Pairs.Contains("260")) && !page.Buttons[0].Enabled, "partner card: a busy partner says the day it has room");
        // a startup brings no money
        PartnerSource st = CardSource();
        st.Choices = new List<PartnerChoice> { new PartnerChoice { Kind = PartnerKind.Startup, Who = 4, Name = "Helio Labs", Cap = 48, Sells = true, Reach = 550, Odds = 800 } };
        PartnerViews.Card(page, st, fmt);
        Check(page.Lines.Any(l => l.Key == "reallife_tech_partner_fig_advance_none") && !page.Lines.Any(l => l.Key == "reallife_tech_partner_fig_advance"), "partner card: a startup says it has no money to put up front");
        // none to ask, and a product that takes no partner
        PartnerSource none = CardSource();
        none.Choices = new List<PartnerChoice>();
        PartnerViews.Card(page, none, fmt);
        Check(page.Shown && page.Count == 0 && page.Lines.Any(l => l.Key == "reallife_tech_partner_none") && page.Buttons.Count == 0, "partner card: no partner to ask says so and has no button");
        PartnerSource cannot = CardSource();
        cannot.ProductWhy = PartnerWhy.Product;
        PartnerViews.Card(page, cannot, fmt);
        Check(page.Lines.Count == 1 && page.Lines[0].Key == "reallife_tech_partner_why_product" && page.Lines[0].Tone == ViewTone.Warn && page.Buttons.Count == 0,
            "partner card: a product that cannot take a partner says why and no more");
        // the approach is waiting at the desk: the way and the call off join the button
        PartnerSource waiting = CardSource();
        waiting.Approach = new PartnerApproach { Place = "Firm~1", ProductId = 1, Kind = 0, Who = Signpost, Day = 195 };
        waiting.ApproachName = "Signpost Search";
        PartnerViews.Card(page, waiting, fmt);
        Check(page.Buttons.Select(b => b.Act).SequenceEqual(new[] { PartnerAct.Ask, PartnerAct.Way, PartnerAct.CallOffTalks })
              && page.Lines.Any(l => l.Key == "reallife_tech_partner_approach" && l.Pairs.Contains((195 + PartnerCatalogue.ApproachDays).ToString())),
            "partner card: an approach waiting at the desk says until when and offers the way and the call off");
        // a running deal
        Partnership deal = PartnerDeal(help: PartnerCatalogue.HelpFull, brings: PartnerCatalogue.BringsMoney, costs: PartnerCatalogue.CostsThey, term: PartnerCatalogue.TermYear, who: Signpost, day: 100,
            advance: 11250000);
        deal.Mine = 200000;
        deal.Theirs = 100000;
        deal.Recouped = 3000000;
        deal.Paid = 700000;
        deal.Carried = 400000;
        deal.Id = 12;
        PartnerViews.Card(page, CardSource(deal), fmt);
        string[] dealKeys = page.Lines.Select(l => l.Key).ToArray();
        Check(page.DealId == 12 && page.Names.Count == 0 && dealKeys.SequenceEqual(new[]
              {
                  "reallife_tech_partner_deal_with", "reallife_tech_partner_deal_terms", "reallife_tech_partner_deal_effort", "reallife_tech_partner_deal_points", "reallife_tech_partner_deal_share",
                  "reallife_tech_partner_deal_advance", "reallife_tech_partner_deal_paid"
              }), "partner card: a running deal says with whom, the terms, the effort, the points, the share, the advance and what was paid");
        Check(PartnerLineText(page.Lines[2]) == "reallife_tech_partner_deal_effort|partner,Partner,mine,66%,theirs,33%" && PartnerLineText(page.Lines[4]).Contains("carry,100%"),
            "partner card: the player's 200 against 100 reads two thirds and a third, and a partner that carries all costs carries all (" + PartnerLineText(page.Lines[2]) + ")");
        Check(PartnerLineText(page.Lines[5]).Contains("owed,$" + ((11250000 - 3000000) / 100).ToString("N0")) && page.Lines[5].Tone == ViewTone.Plain, "partner card: the advance not yet earned back says what is owed");
        Check(page.Buttons.Count == 1 && page.Buttons[0].Act == PartnerAct.End && page.Buttons[0].Danger && page.ConfirmTitle == "reallife_tech_partner_confirm_end_title"
              && page.ConfirmBody.Key == "reallife_tech_partner_confirm_end_owed" && page.ConfirmBody.Pairs.Contains("days") && page.ConfirmBody.Pairs.Contains(PartnerCatalogue.NoticeDays.ToString()),
            "partner card: a running deal can be ended after a question that names the notice and what is given back");
        deal.Recouped = deal.Advance;
        PartnerViews.Card(page, CardSource(deal), fmt);
        Check(page.Lines.Any(l => l.Key == "reallife_tech_partner_deal_advance_back" && l.Tone == ViewTone.Good) && page.ConfirmBody.Key == "reallife_tech_partner_confirm_end_body",
            "partner card: an advance earned back in full is good news, and ending owes nothing");
        deal.Advance = deal.Recouped = 0;
        PartnerViews.Card(page, CardSource(deal), fmt);
        Check(!page.Lines.Any(l => l.Key.Contains("deal_advance")), "partner card: a deal with no advance says nothing of one");
        // the last days: sign again; a notice: no end button and the day
        PartnerViews.Card(page, CardSource(deal, day: deal.End - PartnerCatalogue.ExpiringDays), fmt);
        Check(page.Buttons.Select(b => b.Act).SequenceEqual(new[] { PartnerAct.Again, PartnerAct.End }) && page.Lines.Any(l => l.Key == "reallife_tech_partner_deal_renew"),
            "partner card: in the last thirty days the deal can be signed again");
        PartnerViews.Card(page, CardSource(deal, day: deal.End - PartnerCatalogue.NoticeDays + 1), fmt);
        Check(page.Buttons.Select(b => b.Act).SequenceEqual(new[] { PartnerAct.Again }) && page.ConfirmBody == null, "partner card: with fewer days left than a notice runs there is nothing to end, only to sign again");
        PartnerViews.Card(page, CardSource(deal, day: deal.End - PartnerCatalogue.ExpiringDays - 1), fmt);
        Check(page.Buttons.Select(b => b.Act).SequenceEqual(new[] { PartnerAct.End }), "partner card: a day before the last thirty there is no sign again");
        deal.Notice = 280;
        PartnerViews.Card(page, CardSource(deal, day: deal.End - 10), fmt);
        Check(page.Buttons.Count == 0 && page.Lines.Any(l => l.Key == "reallife_tech_partner_deal_notice" && l.Tone == ViewTone.Warn && l.Pairs.Contains("280")),
            "partner card: under notice it says the day and offers nothing, not even an end twice");
        deal.Notice = 0;
        PartnerSource renewing = CardSource(deal, day: deal.End - 5);
        renewing.Approach = new PartnerApproach { Place = "Firm~1", ProductId = 1, Day = deal.End - 6 };
        renewing.ApproachName = "Abacus";
        PartnerViews.Card(page, renewing, fmt);
        Check(page.Buttons.Select(b => b.Act).SequenceEqual(new[] { PartnerAct.Way, PartnerAct.CallOffTalks }),
            "partner card: a renewal waiting at the desk offers the way and the call off in place of signing again, and no end: the term runs out first");
        // a card is written again from the same page, whole, each time
        PartnerViews.Card(page, CardSource(), fmt);
        string a = string.Join("/", page.Lines.Select(PartnerLineText));
        Check(page.DealId == 0 && page.Lines[0].Key == "reallife_tech_partner_about" && page.ConfirmBody == null && page.Count == 6, "partner card: the page is cleared whole when it is written again");
        PartnerViews.Card(page, CardSource(), fmt);
        Check(a == string.Join("/", page.Lines.Select(PartnerLineText)), "partner card: the same state writes the same lines");
    }

    private static void PartnerCityViewChecks()
    {
        var fmt = new PlainWords();
        var into = new List<ViewLine>();
        PartnerViews.City(into, null, null, null, fmt);
        Check(into.Count == 1 && into[0].Key == "reallife_tech_partner_city_none", "partner city: nothing at all says so");
        var deals = new List<PartnerViews.DealLine> { new PartnerViews.DealLine { Partner = "Abacus", Product = "Brightsheet", Until = 400 } };
        var allies = new List<PartnerViews.AllyLine>
        {
            new PartnerViews.AllyLine { Kind = RivalryCatalogue.AllyBacking, Company = "Signpost Search", Other = "Helio Labs", Until = 500 },
            new PartnerViews.AllyLine { Kind = RivalryCatalogue.AllyAlliance, Company = "Shopfront Online", Other = "Ledgerline Payments", Until = 520 }
        };
        PartnerViews.City(into, deals, allies, new PartnerEnded { Day = 300, Called = "Tallyrow", Product = "Old" }, fmt);
        Check(into.Select(l => l.Key).SequenceEqual(new[] { "reallife_tech_partner_city_deal", "reallife_tech_partner_city_backing", "reallife_tech_partner_city_alliance", "reallife_tech_partner_city_ended" })
              && into[1].Pairs.SequenceEqual(new[] { "company", "Signpost Search", "other", "Helio Labs", "day", "500" }),
            "partner city: the firm's deals, then the city's backings and alliances, then the last deal that ended");
        var many = new List<PartnerViews.DealLine>();
        for (int i = 0; i < 9; i++)
        {
            many.Add(new PartnerViews.DealLine { Partner = "P" + i, Product = "Q" + i, Until = i });
        }
        PartnerViews.City(into, many, allies, new PartnerEnded(), fmt);
        Check(into.Count == PartnerViews.CityLines && PartnerViews.CityLines == 6, "partner city: never more than six lines, whatever there is to say");
        PartnerViews.City(into, null, allies, null, fmt);
        Check(into.Count == 2, "partner city: the city's allies alone are two lines");
    }

    // ---------------------------------------------------------------- the city's allies

    private static RivalSim AllyNew(int seed, int startups, bool on = true)
    {
        RivalSim s = RivalNew(seed, startups, NicheCatalogue.Cafes, 600, false);
        s.R.Since = 0;
        s.W.AlliesOn = on;
        for (int n = 0; n < NicheCatalogue.Count; n++)
        {
            s.W.Soft[n] = 0;   // no niche is big, so no company comes in or buys a startup of its own accord: only the allies are being proved
            s.W.Ai[n] = 0;
        }
        return s;
    }

    private static string AllySignature(RivalSim s)
    {
        return string.Join(",", s.R.Allies.Select(a => a.Id + ":" + a.Kind + ":" + a.Company + ":" + a.Other + ":" + a.Startup + ":" + a.Start + ":" + a.End)) + "|" + s.R.NextAlly + "|"
               + string.Join(",", s.R.Log.Select(l => l.Day + ":" + l.Kind + ":" + l.Rival)) + "|" + string.Join(",", s.V.Startups.Select(t => t.Id + ":" + t.State));
    }

    private static int AllyYears(RivalSim s, int days, Action<RivalSim, int> each = null)
    {
        int start = s.Day;
        for (int d = 1; d <= days; d++)
        {
            RivalryRules.Day(s.W, start + d, null);
            each?.Invoke(s, start + d);
        }
        return start + days;
    }

    private static void PartnerAllyRuleChecks()
    {
        Check(ReactKind.Partnered == 11 && ReactKind.Count == 12 && ReactKind.LineKeys.Length == ReactKind.Count && ReactKind.LineKey(ReactKind.Partnered) == "reallife_rival_line_partnered",
            "partner allies: the new kind of reaction is number 11, with a line for the firm's page");
        RivalSim s = AllyNew(31, 6);
        int most = 0, started = 0, backings = 0, alliances = 0, selfAlly = 0, overFull = 0, twoANight = 0, told = 0, badCompany = 0, badBacking = 0, badTerm = 0;
        var seen = new HashSet<int>();
        AllyYears(s, 3650, (w, day) =>
        {
            most = Math.Max(most, w.R.Allies.Count);
            int fresh = w.R.Allies.Count(a => seen.Add(a.Id));
            started += fresh;
            twoANight += fresh > 1 ? 1 : 0;
            told += w.W.Told.Count(t => t.Kind == ReactKind.Partnered);
            for (int c = 0; c < HiringCatalogue.RivalFirms.Length; c++)
            {
                overFull += w.R.AlliesOf(c) > PartnerCatalogue.SlotsCompany ? 1 : 0;
            }
            foreach (RivalryAlly a in w.R.Allies)
            {
                badCompany += PartnerRules.Partners(a.Company) && (a.Kind == RivalryCatalogue.AllyBacking || PartnerRules.Partners(a.Other)) ? 0 : 1;
                badTerm += a.End - a.Start == RivalryRules.AllyDays ? 0 : 1;
                selfAlly += a.Kind == RivalryCatalogue.AllyAlliance && a.Company == a.Other ? 1 : 0;
                if (a.Start == day)
                {
                    backings += a.Kind == RivalryCatalogue.AllyBacking ? 1 : 0;
                    alliances += a.Kind == RivalryCatalogue.AllyAlliance ? 1 : 0;
                    Startup su = a.Kind == RivalryCatalogue.AllyBacking ? w.V.StartupOf(a.Startup) : null;
                    badBacking += a.Kind == RivalryCatalogue.AllyBacking && (su == null || su.Stage < (int)RoundStage.Seed || !su.Alive) ? 1 : 0;
                }
            }
        });
        Check(started > 20 && backings > 0 && alliances > 0, "partner allies: over ten years the city's companies back startups (" + backings + ") and build together (" + alliances + "), " + started + " allies in all");
        Check(most == RivalryCatalogue.AlliesMost, "partner allies: never more than three at once, and three is reached (" + most + ")");
        Check(overFull == 0, "partner allies: no company is ever in more than two deals");
        Check(twoANight == 0 && told == started, "partner allies: at most one new ally a day, and each is told (" + told + " of " + started + ")");
        Check(selfAlly == 0 && badCompany == 0 && badBacking == 0 && badTerm == 0, "partner allies: a company is never allied with itself, only companies that put a team on products take part, a backed startup is alive and past its seed, a term is six months");
        RivalSim again = AllyNew(31, 6);
        AllyYears(again, 3650);
        RivalSim third = AllyNew(31, 6);
        AllyYears(third, 3650);
        Check(AllySignature(again) == AllySignature(third) && AllySignature(again) == AllySignature(s), "partner allies: the same seed gives the same allies, the same log and the same sales on every run");
        RivalSim other = AllyNew(32, 6);
        AllyYears(other, 3650);
        Check(AllySignature(other) != AllySignature(s), "partner allies: another seed gives other allies");
        // the option off: nothing starts, nothing ends, nothing is pushed
        RivalSim off = AllyNew(31, 6, on: false);
        AllyYears(off, 1200);
        Check(off.R.Allies.Count == 0 && off.R.NextAlly == 1 && !off.R.Log.Any(l => l.Kind == ReactKind.Partnered), "partner allies: with partnerships off the city forms no ally");
        var held = new RivalryAlly { Id = 1, Kind = RivalryCatalogue.AllyAlliance, Company = Signpost, Other = Abacus, Start = 100, End = 150 };
        off.R.Allies.Add(held);
        AllyYears(off, 400);
        Check(off.R.Allies.Count == 1 && off.R.Allies[0] == held, "partner allies: with partnerships off an ally stands still, it does not end behind the player's back");
        // the player's deals fill a company's slots with the city's
        RivalSim slots = AllyNew(31, 6);
        slots.W.Partners.Add(new RivalryPartner { Kind = PartnerKind.Company, Who = Signpost, Place = "Mine~1", Market = (int)SectorMarket.Apps });
        slots.W.Partners.Add(new RivalryPartner { Kind = PartnerKind.Company, Who = Signpost, Place = "Mine~2", Market = (int)SectorMarket.Apps });
        int signpostAllies = 0;
        AllyYears(slots, 3650, (w, day) => signpostAllies += w.R.AlliesOf(Signpost));
        Check(signpostAllies == 0, "partner allies: a company that has two deals of the player's takes no ally of the city's");
        RivalSim oneSlot = AllyNew(31, 6);
        oneSlot.W.Partners.Add(new RivalryPartner { Kind = PartnerKind.Company, Who = Signpost, Place = "Mine~1", Market = (int)SectorMarket.Apps });
        int mostSignpost = 0;
        AllyYears(oneSlot, 3650, (w, day) => mostSignpost = Math.Max(mostSignpost, w.R.AlliesOf(Signpost)));
        Check(mostSignpost <= 1, "partner allies: a company with one deal of the player's has room for one of the city's, and no more (" + mostSignpost + ")");
        // the markets of a deal keep an alliance out of them: a company with a deal in a market is not allied with another that sells in it
        int market = 0;
        while ((SectorCatalogue.CompanyMarkets[Abacus] & (1 << market)) == 0)
        {
            market++;
        }
        RivalSim control = AllyNew(31, 6), clashed = AllyNew(31, 6);
        clashed.W.Partners.Add(new RivalryPartner { Kind = PartnerKind.Company, Who = Abacus, Place = "Mine~1", Market = market });
        int sharing = 0, clash = 0;
        AllyYears(control, 3650, (w, day) => sharing += w.R.Allies.Count(a => a.Kind == RivalryCatalogue.AllyAlliance && a.Start == day && (a.Company == Abacus || a.Other == Abacus)
                                                                              && (SectorCatalogue.CompanyMarkets[a.Company] & SectorCatalogue.CompanyMarkets[a.Other] & (1 << market)) != 0));
        AllyYears(clashed, 3650, (w, day) => clash += w.R.Allies.Count(a => a.Kind == RivalryCatalogue.AllyAlliance && (a.Company == Abacus || a.Other == Abacus)
                                                                            && (SectorCatalogue.CompanyMarkets[a.Company] & SectorCatalogue.CompanyMarkets[a.Other] & (1 << market)) != 0));
        Check(sharing > 0 && clash == 0, "partner allies: a company with a deal of the player's in a market is not allied there (" + sharing + " such alliances without the deal, " + clash + " with it)");
        RivalSim startup = AllyNew(31, 6);
        foreach (Startup su in startup.V.Startups)
        {
            startup.W.Partners.Add(new RivalryPartner { Kind = PartnerKind.Startup, Who = su.Id, Place = "Mine~1", Market = (int)SectorMarket.BusinessSoftware });
        }
        AllyYears(startup, 2000);
        Check(!startup.R.Allies.Any(a => a.Kind == RivalryCatalogue.AllyBacking) && !startup.R.Log.Any(l => l.Kind == ReactKind.Partnered && l.Amount == RivalryCatalogue.AllyBacking),
            "partner allies: a startup that has a deal of the player's is not backed by the city");
        var city = new int[HiringCatalogue.RivalFirms.Length];
        city[Abacus] = 2;
        Check(PartnerRules.Busy(new PartnerFile(), PartnerKind.Company, Abacus, city, null, out int until) && until == 0, "partner allies: a company the city has taken twice is busy to the player's page, and the page has no day for it");
    }

    private static void PartnerAllyEndChecks()
    {
        // a backing runs to its last day, then the backer buys the startup exactly when its own roll says so
        int bought = 0, ran = 0, matches = 0;
        for (int seed = 1; seed <= 300; seed++)
        {
            RivalSim s = AllyNew(seed, 2);
            RivalProduct r = s.Rival(0);
            Startup su = s.V.StartupOf(r.Startup);
            s.R.Allies.Add(new RivalryAlly { Id = 5, Kind = RivalryCatalogue.AllyBacking, Company = Signpost, Startup = su.Id, Start = s.Day - 100, End = s.Day + 1 });
            s.R.NextAlly = 6;
            RivalryRules.Day(s.W, s.Day, null);
            bool before = s.R.Allies.Any(a => a.Id == 5) && su.State == (int)StartupState.Running;
            RivalryRules.Day(s.W, s.Day + 1, null);
            bool roll = TechRandom.Mille(s.W.Seed, 5, s.Day + 1, RivalryCatalogue.AllyEndRoll) < RivalryCatalogue.AllyBuy;
            bool buy = su.State == (int)StartupState.Acquired;
            ran++;
            bought += buy ? 1 : 0;
            matches += before && s.R.Allies.All(a => a.Id != 5) && buy == roll && (!buy || (s.R.RecOf(r.Id) != null && s.R.RecOf(r.Id).Backer == Signpost && s.W.Sales.Count == 1)) ? 1 : 0;
        }
        Check(matches == ran, "partner allies: a backing runs to its last day, then it is over, and the backer buys the startup exactly when its own roll says so (" + matches + " of " + ran + ")");
        int hits = 0;
        for (int seed = 1; seed <= 10000; seed++)
        {
            hits += TechRandom.Mille(seed, 5, 400, RivalryCatalogue.AllyEndRoll) < RivalryCatalogue.AllyBuy ? 1 : 0;
        }
        Check(hits > 2500 && hits < 3500 && bought > 0 && bought < ran, "partner allies: over ten thousand seeds the end of a backing is a buy between 25 and 35 in a hundred (" + hits + ")");
        // a startup that failed, or was bought by another company, ends its backing at once and nobody buys it twice
        RivalSim g = AllyNew(77, 2);
        Startup gone = g.V.Startups[0];
        g.R.Allies.Add(new RivalryAlly { Id = 1, Kind = RivalryCatalogue.AllyBacking, Company = Abacus, Startup = gone.Id, Start = g.Day, End = g.Day + 180 });
        VentureRules.Sell(g.V, gone, 0, VentureRules.NoteFailed, g.VNotes);
        RivalryRules.Day(g.W, g.Day + 1, null);
        Check(g.R.Allies.All(a => a.Startup != gone.Id) && gone.State == (int)StartupState.Failed && !g.R.Log.Any(l => l.Kind == ReactKind.Bought), "partner allies: a backed startup that fails ends the backing, with no sale");
        RivalSim h = AllyNew(77, 2);
        Startup sold = h.V.Startups[0];
        RivalProduct soldProduct = h.F.StartupProduct(sold.Id);
        h.R.Allies.Add(new RivalryAlly { Id = 1, Kind = RivalryCatalogue.AllyBacking, Company = Abacus, Startup = sold.Id, Start = h.Day, End = h.Day + 180 });
        h.R.RecFor(soldProduct.Id).Backer = Shopfront;
        RivalryRules.Day(h.W, h.Day + 1, null);
        Check(h.R.Allies.All(a => a.Startup != sold.Id) && sold.State == (int)StartupState.Running, "partner allies: a startup another company bought ends the backing, and the first backer does not buy it too");
        // a startup the player's group holds outright is not sold behind its back: a running backing on it ends at the purchase with no sale, and none is begun on it
        int heldSold = 0, heldKept = 0;
        for (int seed = 1; seed <= 300; seed++)
        {
            RivalSim hs = AllyNew(seed, 2);
            Startup held = hs.V.StartupOf(hs.Rival(0).Startup);
            hs.R.Allies.Add(new RivalryAlly { Id = 5, Kind = RivalryCatalogue.AllyBacking, Company = Signpost, Startup = held.Id, Start = hs.Day - 100, End = hs.Day + 1 });
            hs.R.NextAlly = 6;
            RivalryBridges.Held = id => id == held.Id;
            try
            {
                RivalryRules.Day(hs.W, hs.Day + 1, null);
            }
            finally
            {
                RivalryBridges.Held = null;
            }
            heldSold += held.State == (int)StartupState.Acquired ? 1 : 0;
            heldKept += held.State == (int)StartupState.Running && hs.R.Allies.All(a => a.Id != 5) ? 1 : 0;
        }
        Check(heldSold == 0 && heldKept == 300, "partner allies: a startup the group holds outright is never bought by its backer, and the backing ends (" + heldSold + " sold, " + heldKept + " of 300 kept)");
        RivalSim backs = AllyNew(31, 6);
        RivalryBridges.Held = id => true;
        try
        {
            AllyYears(backs, 2000);
        }
        finally
        {
            RivalryBridges.Held = null;
        }
        Check(!backs.R.Allies.Any(a => a.Kind == RivalryCatalogue.AllyBacking), "partner allies: a startup the group holds outright is never chosen for a backing");
        string partnersSrc = PartnerSource(@"Tech\TechDirector.Partners.cs");
        Check(partnersSrc.Contains("!RivalryRules.Kept(_rival, r) && !RivalryBridges.HeldNow(s.Id)"), "partner allies: a startup the group holds outright is no partner to have, and a deal with one ends as the partner gone");
        RivalSim al = AllyNew(78, 2);
        al.R.Allies.Add(new RivalryAlly { Id = 3, Kind = RivalryCatalogue.AllyAlliance, Company = Signpost, Other = Abacus, Start = al.Day, End = al.Day + 10 });
        RivalryRules.Day(al.W, al.Day + 9, null);
        bool still = al.R.Allies.Any(a => a.Id == 3);
        RivalryRules.Day(al.W, al.Day + 10, null);
        Check(still && al.R.Allies.All(a => a.Id != 3), "partner allies: an alliance runs to its last day and is over on it");
        Check(RivalryRules.AllyDays == RivalryCatalogue.AllyMonths * CalendarRules.BillingMonthDays && RivalryCatalogue.AllyMonths == 6, "partner allies: a term is six billing months, the one clock");
        // the player's own record is never touched: the rules take the world, which holds the deals as figures
        string rules = PartnerSource(@"Tech\Rivals\RivalryRules.Allies.cs");
        Check(!rules.Contains("PartnerFile") && !rules.Contains("FirmsFile") && !rules.Contains("Partnership ") && !rules.Contains("Notifications") && !rules.Contains("UnityEngine") && !rules.Contains("new System.Random"),
            "partner allies: the city's side names no record of the player's, no game type and no unseeded dice");
        Check(Regex.Matches(rules, @"TechRandom\.(Mille|Range)\(").Count == 3 && rules.Contains("RivalryCatalogue.AllyEndRoll") && rules.Contains("RivalryCatalogue.AllyBackRoll") && rules.Contains("RivalryCatalogue.AllyPairRoll"),
            "partner allies: every roll is seeded, on a stream of its own");
    }

    private static void PartnerAllyPushChecks()
    {
        RivalSim s = AllyNew(41, 3);
        RivalProduct r = s.Rival(0);
        s.R.Allies.Add(new RivalryAlly { Id = 1, Kind = RivalryCatalogue.AllyBacking, Company = Signpost, Startup = r.Startup, Start = s.Day, End = s.Day + 180 });
        RivalryRules.Prepare(s.W, s.Day + 1);
        Check(r.PushMarketing == SectorCatalogue.CompanyMarketing[Signpost] * 300 / 1000 && r.PushPoints == SectorCatalogue.CompanyTeam[Signpost] * 150 / 1000 && r.PushMarketing > 0 && r.PushPoints > 0,
            "partner allies: a backed startup gets three tenths of its backer's reach and part of its people (" + r.PushMarketing + ", " + r.PushPoints + ")");
        Check(SectorRules.RivalMarketing(r) == SectorCatalogue.StartupMarketing + r.PushMarketing
              && SectorRules.RivalPoints(s.F, r) == SectorCatalogue.StartupTeamSeed + SectorCatalogue.StartupTeamPerStage * r.Stage + r.PushPoints, "partner allies: the sector reads the push as it reads a buy's");
        RivalProduct other = s.Rival(1);
        Check(other.PushMarketing == 0 && other.PushPoints == 0, "partner allies: a startup nobody backs is pushed by nobody");
        s.W.AlliesOn = false;
        RivalryRules.Prepare(s.W, s.Day + 3);
        Check(r.PushMarketing == 0 && r.PushPoints == 0, "partner allies: with partnerships off the backer's push is gone the same day");
        s.W.AlliesOn = true;
        s.R.Allies.Clear();
        RivalryRules.Prepare(s.W, s.Day + 4);
        Check(r.PushMarketing == 0 && r.PushPoints == 0, "partner allies: an ally that ended takes its push with it, as it is never saved");
        // an alliance: each company has part of the other's team spread over its products
        s.R.Allies.Add(new RivalryAlly { Id = 2, Kind = RivalryCatalogue.AllyAlliance, Company = Signpost, Other = Abacus, Start = s.Day, End = s.Day + 180 });
        RivalryRules.Prepare(s.W, s.Day + 5);
        RivalProduct[] mine = s.F.Rivals.Where(x => !x.Startups && x.Company == Signpost).ToArray(), theirs = s.F.Rivals.Where(x => !x.Startups && x.Company == Abacus).ToArray();
        int nSignpost = s.F.Rivals.Count(x => x.Company == Signpost), nAbacus = s.F.Rivals.Count(x => x.Company == Abacus);
        Check(mine.Length > 0 && theirs.Length > 0 && mine.All(x => x.PushPoints == SectorCatalogue.CompanyTeam[Abacus] * 150 / 1000 / nSignpost)
              && theirs.All(x => x.PushPoints == SectorCatalogue.CompanyTeam[Signpost] * 150 / 1000 / nAbacus && x.PushMarketing == 0),
            "partner allies: in an alliance each company has part of the other's team over its own products, and no reach");
        Check(mine.Sum(x => x.PushPoints) <= SectorCatalogue.CompanyTeam[Abacus] * 150 / 1000, "partner allies: the points lent are never more than a sixth of the other company's team in all");
        // under what a buy adds, for every company
        bool under = true;
        for (int c = 0; c < SectorCatalogue.CompanyTeam.Length; c++)
        {
            under &= SectorCatalogue.CompanyMarketing[c] * RivalryCatalogue.AllyBackMarketing / 1000 <= SectorCatalogue.CompanyMarketing[c] * RivalryCatalogue.BackMarketing / 1000
                     && SectorCatalogue.CompanyTeam[c] * RivalryCatalogue.AllyBackPoints / 1000 <= SectorCatalogue.CompanyTeam[c] * RivalryCatalogue.BackPoints / 1000
                     && SectorCatalogue.CompanyTeam[c] * RivalryCatalogue.AllyAlliancePoints / 1000 <= SectorCatalogue.CompanyTeam[c] * RivalryCatalogue.BackPoints / 1000;
        }
        Check(under && RivalryCatalogue.AllyBackMarketing < RivalryCatalogue.BackMarketing && RivalryCatalogue.AllyBackPoints < RivalryCatalogue.BackPoints, "partner allies: every push is under what a buy adds");
        // a startup that is bought has the buy's push alone: its backing ended with it
        RivalSim b = AllyNew(41, 3);
        RivalProduct rb = b.Rival(0);
        b.R.Allies.Add(new RivalryAlly { Id = 1, Kind = RivalryCatalogue.AllyBacking, Company = Signpost, Startup = rb.Startup, Start = b.Day, End = b.Day + 1 });
        VentureRules.Sell(b.V, b.V.StartupOf(rb.Startup), 1000000, VentureRules.NoteAcquired, b.VNotes);
        b.R.RecFor(rb.Id).Backer = Signpost;
        RivalryRules.Day(b.W, b.Day + 1, null);
        RivalryRules.Prepare(b.W, b.Day + 2);
        Check(b.R.Allies.Count == 0 && rb.PushMarketing == SectorCatalogue.CompanyMarketing[Signpost] * RivalryCatalogue.BackMarketing / 1000, "partner allies: a startup that is bought has the buy's push alone");
    }

    private static void PartnerCopyChecks()
    {
        // a rival whose startup is the partner of the player's firm does not copy that firm's lead; a partner of another firm, or no partner, does
        int[] copying = new int[3];
        for (int mode = 0; mode < 3; mode++)
        {
            RivalSim s = RivalNew(41, 2, NicheCatalogue.Shops, 800, true);
            s.R.Since = 0;
            s.W.AlliesOn = true;
            s.P.Features = 4;
            for (int d = 0; d < 5; d++)
            {
                RivalStep(s);
            }
            RivalProduct r = s.Rival(0);
            r.Features = 3;
            s.P.Features = 9;
            if (mode > 0)
            {
                s.W.Partners.Add(new RivalryPartner { Kind = PartnerKind.Startup, Who = r.Startup, Place = mode == 1 ? "Mine~1" : "Elsewhere~1", Market = (int)SectorMarket.BusinessSoftware });
            }
            RivalStep(s);
            copying[mode] = s.R.Log.Count(l => l.Kind == ReactKind.Copying && l.Rival == r.Id);
        }
        Check(copying[0] == 1 && copying[1] == 0 && copying[2] == 1, "partner copy: a startup in a deal with the player's firm does not copy it, one in a deal with another firm does (" + string.Join(",", copying) + ")");
        var w = new RivalryWorld();
        w.Partners.Add(new RivalryPartner { Kind = PartnerKind.Company, Who = Abacus, Place = "Mine~1", Market = 1 });
        w.Partners.Add(new RivalryPartner { Kind = PartnerKind.Company, Who = Abacus, Place = "Mine~2", Market = 3 });
        var company = new RivalProduct { Company = Abacus };
        var startup = new RivalProduct { Company = -1, Startup = Abacus };
        Check(w.PartnersWith(company, "Mine~1") && w.PartnersWith(company, "Mine~2") && !w.PartnersWith(company, "Mine~3") && !w.PartnersWith(startup, "Mine~1") && w.PartnerDeals(PartnerKind.Company, Abacus) == 2
              && w.PartnerMarkets(Abacus) == ((1 << 1) | (1 << 3)) && w.PartnerMarkets(Signpost) == 0, "partner copy: a company is a partner of the firm it has a deal with, and a startup with the same number is not it");
    }

    private static void PartnerAllyStoreChecks()
    {
        var f = new RivalryFile { Since = 40, NextBake = 3 };
        f.Allies.Add(new RivalryAlly { Id = 4, Kind = RivalryCatalogue.AllyBacking, Company = Signpost, Startup = 18, Start = 100, End = 280 });
        f.Allies.Add(new RivalryAlly { Id = 6, Kind = RivalryCatalogue.AllyAlliance, Company = Shopfront, Other = Abacus, Start = 120, End = 300 });
        f.NextAlly = 9;
        f.Say(new RivalryReaction { Day = 120, Kind = ReactKind.Partnered, Name = "Shopfront Online", Niche = -1, Amount = RivalryCatalogue.AllyAlliance, Other = "Abacus Lane Software" });
        string line = RivalryStore.Write(f);
        RivalryFile g = RivalryStore.Read(line, out _);
        bool same = g.Allies.Count == 2 && g.NextAlly == 9 && g.Since == 40 && g.NextBake == 3;
        for (int i = 0; same && i < 2; i++)
        {
            same &= PartnerSameFields(f.Allies[i], g.Allies[i]);
        }
        Check(same && g.Log.Count == 1 && g.Log[0].Kind == ReactKind.Partnered && g.Log[0].Amount == RivalryCatalogue.AllyAlliance && g.Log[0].Other == "Abacus Lane Software" && RivalryStore.Write(g) == line,
            "partner allies: both kinds of ally and a reaction of the new kind come back from the save as they went in");
        // an old save has no part y and a two field header
        string old = Regex.Replace(line, "~y:[^~]*", string.Empty);
        Check(!old.Contains("~y:") && old != line, "partner allies: the part is its own, so an old save is the line without it");
        string oldHeader = Regex.Replace(old, "~h:([^~|]*)\\|([^~|]*)\\|[^~]*", "~h:$1|$2");
        RivalryFile loaded = RivalryStore.Read(oldHeader, out _);
        Check(oldHeader != old && loaded.Allies.Count == 0 && loaded.NextAlly == 1 && loaded.Since == 40 && loaded.NextBake == 3 && loaded.Log.Count == 1, "partner allies: an old save loads with no allies, its other parts as they were");
        RivalryFile twice = RivalryStore.Read(RivalryStore.Write(loaded), out _);
        Check(twice.Allies.Count == 0 && twice.NextAlly == 1, "partner allies: an old save written again is still without allies");
        // a kind of reaction past the ones this build knows is read as its last
        string newer = line.Replace("|11|", "|13|");
        Check(newer != line && RivalryStore.Read(newer, out _).Log.All(l => l.Kind >= 0 && l.Kind <= ReactKind.Count - 1), "partner allies: a kind of reaction this build does not know is read as its last");
        // hostile records
        string wild = "v=1~y:1|9|-4|99|-3|5|-6;2|0|3|3|0|1|2;3|1|3|3|0|1|2;4|0|1|-1|7|1|2;5|0|2|-1|7|1|2;6|0|2|-1|8|1|2;7|0|0|-1|9|1|2;8|0|0|-1|10|1|2";
        RivalryFile w = RivalryStore.Read(wild, out _);
        Check(w.Allies.Count == RivalryCatalogue.AlliesMost && w.Allies.All(a => a.Company >= 0 && a.Company < HiringCatalogue.RivalFirms.Length && a.Kind >= 0 && a.Kind <= 1)
              && w.Allies.Select(a => a.Id).Distinct().Count() == w.Allies.Count && w.Allies.Select(a => a.Startup).Distinct().Count() == w.Allies.Count,
            "partner allies: records out of range, doubled or past the most are brought in or dropped, never more than three");
        Check(RivalryStore.Write(f) == RivalryStore.Write(f), "partner allies: the same file writes the same line every time");
    }

    // ---------------------------------------------------------------- the screens, read as text

    private static void PartnerScreenSourceChecks()
    {
        string[] files =
        {
            @"Tech\Partners\PartnerViews.cs", @"Tech\Partners\TechApp.Partners.cs", @"Ui\Tech\TechLive.Partners.cs", @"Tech\TechDirector.PartnerPage.cs", @"Tech\Rivals\RivalryRules.Allies.cs",
            @"Ui\UiScreens.TechPartners.cs"
        };
        bool noFrame = true, noLong = true;
        foreach (string file in files)
        {
            string text = PartnerSource(file);
            noFrame &= text.Length > 200 && !Regex.IsMatch(text, @"\b(Update|LateUpdate|FixedUpdate|OnGUI)\s*\(") && !text.Contains("Coroutine") && !text.Contains("FindObjectsBy") && !text.Contains("Physics.");
            noLong &= text.Split('\n').All(l => l.TrimEnd('\r').Length < 200);
        }
        Check(noFrame, "partner screens: nothing of the screens or the city's allies is a frame callback, a coroutine, a search or a physics query");
        Check(noLong, "partner screens: no line of the new files is 200 columns or more");
        string kit = PartnerSource(@"Ui\Tech\TechLive.Partners.cs"), old = PartnerSource(@"Tech\Partners\TechApp.Partners.cs"), views = PartnerSource(@"Tech\Partners\PartnerViews.cs");
        Check(!views.Contains("UnityEngine") && !views.Contains("Notifications") && !views.Contains("TechText.") && !views.Contains("SaveGameManager"), "partner screens: the lines are data and name no game type");
        Check(kit.Contains("_d.PartnerCard(p, W)") && old.Contains("_director.PartnerCard(p, _studioWords)"), "partner screens: both interfaces read the card from the director's one page of data");
        Check(kit.Contains("_d.PartnerPickAt(") && old.Contains("_director.PartnerPickAt(") && kit.Contains("_d.PartnerAction(") && old.Contains("_director.PartnerAction("),
            "partner screens: both interfaces choose and press through the same two calls");
        Check(kit.Contains("_d.PartnerCity(place, W)") && old.Contains("_director.PartnerCity(place, _studioWords)"), "partner screens: both interfaces read the firm's Partners and allies from one list");
        Check(kit.Contains("_d.PartnerSeekOffered(kind)") && old.Contains("_director.PartnerSeekOffered(kind)") && kit.Contains("_newSeek") && old.Contains("_newSeek"),
            "partner screens: both interfaces ask Look for a partner of a new product, no until it is changed");
        Check(kit.Contains("Ask(TechText.T(page.ConfirmTitle)") && old.Contains("GameConfirm.Show(title, body"), "partner screens: ending a deal asks the game's own question on both");
        string products = PartnerSource(@"Ui\Tech\TechLive.Products.cs"), pages = PartnerSource(@"Tech\Firms\TechApp.Pages.cs"), kitRivals = PartnerSource(@"Ui\Tech\TechLive.Contracts.cs");
        string oldRivals = PartnerSource(@"Tech\Firms\TechApp.Rivals.cs");
        Check(products.Contains("partner = PartnerCard(p)") && products.Contains("right.Add(partner)") && pages.Contains("WritePartnerCard(box, p);"), "partner screens: both product pages carry the card");
        Check(products.Contains("_d.NewProduct(place, kind, (Segment)segment, scope, typed, turn, seek, wide)") && pages.Contains("_director.NewProduct(place, kind, (Segment)segment, scope, typed, turn, seek, wide)")
              && products.Contains("PartnerSeekStep(card, kind);") && pages.Contains("WritePartnerSeek(box, kind);"), "partner screens: both new product pages ask the question and pass the answer on");
        Check(kitRivals.Contains("TechCard side = PartnersCity(place);") && oldRivals.Contains("WritePartnerCity(box, m.Place);")
              && kitRivals.Contains("side.Section(TechText.T(\"reallife_research_card_rivals\"))") && kitRivals.Contains("_m.Side = side?.Build();") && !kitRivals.Contains("_m.Side = labs.Build();"),
            "partner screens: both firm pages of rivals carry Partners and allies, and the kit's keeps them above the rivals' labs when the firm has a lab");
        Check(PartnerSource(@"Ui\Tech\TechLive.Rivals.cs").Contains("ReactKind.LineKey(x.Kind)"), "partner screens: the founded firm's page says each reaction by its kind, a backing included");
        string screen = PartnerSource(@"Ui\UiScreens.Tech.cs");
        Check(screen.Contains("TechPartnerKeys()") && screen.Contains("\"reallife_rival_line_partnered\""), "partner screens: the Tech screen's keys hold the partnership texts");
        var keys = new HashSet<string>(Regex.Matches(PartnerSource(@"Ui\UiScreens.TechPartners.cs"), "\"(reallife_[a-z0-9_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value));
        var used = new HashSet<string>(Regex.Matches(views + kit, "\"(reallife_[a-z0-9_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value));
        Check(used.IsSubsetOf(keys), "partner screens: every text the pages use is in the Tech screen's keys (" + string.Join(", ", used.Except(keys).Take(3)) + ")");
        string director = PartnerSource(@"Tech\TechDirector.PartnerPage.cs"), desk = PartnerSource(@"Tech\TechDirector.PartnerDesk.cs"), ask = PartnerSource(@"Tech\TechDirector.Partners.cs");
        Check(desk.Contains("PartnerRules.Busy(_partners, a.Kind, a.Who, _cityBusy, _cityStartups, out _)") && ask.Contains("PartnerCandidates(firm, p, day)") && director.Contains("s.CityBusy = _cityBusy;"),
            "partner screens: the city's deals count against a partner's room on the page, in Ask and at the desk");
        string rivalry = PartnerSource(@"Tech\TechDirector.Rivalry.cs");
        Check(rivalry.Contains("_world.AlliesOn = _partnersOn;") && rivalry.Contains("_world.Partners.Add(new RivalryPartner") && rivalry.Contains("case ReactKind.Partnered:"),
            "partner screens: the world is told if partnerships are on and what the player's deals are, and a new ally is told");
        string firmsApp = PartnerSource(@"Tech\TechDirector.FirmsApp.cs");
        Check(firmsApp.Contains("int turn = 0, bool seek = false") && firmsApp.Contains("PartnerSeek(p);"), "partner screens: a product started with yes asks the partner that fits best");
        Check(director.Contains("Notifications.Show(NotificationType.Warning, \"reallife_tech_partner_note_seek_none\"") && director.Contains("PartnerGame.Route(p.Place)"),
            "partner screens: no partner free is told, and the way is marked again on request");
        Check(!kit.Contains("_d.Partners") && !old.Contains("_director.Partners"), "partner screens: the screens never read the deals' file, only the director's pages");
        string store = PartnerSource(@"Tech\Rivals\RivalryStore.cs");
        Check(store.Contains("w.Part('y');") && store.Contains("Records('y')") && store.Contains("Add(file.NextAlly)"), "partner screens: the allies are saved in part y of the competition's line, the next id after the others");
    }

    private static void PartnerScreenTextChecks()
    {
        string en = System.IO.File.ReadAllText(SourcePath(@"..\Locales\en.json"));
        string views = PartnerSource(@"Tech\Partners\PartnerViews.cs"), kit = PartnerSource(@"Ui\Tech\TechLive.Partners.cs"), old = PartnerSource(@"Tech\Partners\TechApp.Partners.cs");
        string director = PartnerSource(@"Tech\TechDirector.PartnerPage.cs"), rivalry = PartnerSource(@"Tech\TechDirector.Rivalry.cs"), catalogue = PartnerSource(@"Tech\Rivals\RivalryCatalogue.cs");
        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string text in new[] { views, kit, old, director, catalogue })
        {
            foreach (Match m in Regex.Matches(text, "\"(reallife_(?:tech_partner|rival_line_partnered)[a-z0-9_]*)\""))
            {
                keys.Add(m.Groups[1].Value);
            }
        }
        foreach (Match m in Regex.Matches(rivalry, "\"(reallife_rival_(?:news|note)_(?:partnered|allied)[a-z0-9_]*)\""))
        {
            keys.Add(m.Groups[1].Value);
        }
        var missing = keys.Where(k => !en.Contains("\"" + k + "\":")).ToList();
        Check(missing.Count == 0 && keys.Count > 45, "partner screen texts: every key of the screens and the city's allies (" + keys.Count + ") is in en.json (" + string.Join(", ", missing.Take(3)) + ")");
        var words = new Dictionary<string, string>();
        foreach (string key in keys)
        {
            Match m = Regex.Match(en, "\"" + Regex.Escape(key) + "\": (\"(?:[^\"\\\\]|\\\\.)*\")");
            if (m.Success)
            {
                words[key] = System.Text.Json.JsonSerializer.Deserialize<string>(m.Groups[1].Value);
            }
        }
        var bad = words.Where(w => w.Value.Contains(" - ") || w.Value.Contains('–') || w.Value.Contains('—') || w.Value.Contains('!') || w.Value.Contains(';') || w.Value.Contains("  ")).Select(w => w.Key).ToList();
        Check(bad.Count == 0, "partner screen texts: no dash, exclamation mark, semicolon or double space in any of them (" + string.Join(", ", bad.Take(3)) + ")");
        var longNotice = words.Where(w => (w.Key.Contains("_note_") || w.Key.Contains("rival_note")) && w.Value.Length > 240).Select(w => w.Key).ToList();
        Check(longNotice.Count == 0, "partner screen texts: no notice is over 240 characters (" + string.Join(", ", longNotice.Take(3)) + ")");
        // the placeholders each line may hold are the ones the views write into its pairs
        var allowed = new Dictionary<string, string[]>
        {
            { "reallife_tech_partner_deal_with", new[] { "partner", "since", "until" } }, { "reallife_tech_partner_deal_notice", new[] { "partner", "day" } },
            { "reallife_tech_partner_deal_terms", new[] { "help", "brings", "costs", "term" } }, { "reallife_tech_partner_deal_effort", new[] { "partner", "mine", "theirs" } },
            { "reallife_tech_partner_deal_points", new[] { "partner", "points", "cap" } }, { "reallife_tech_partner_deal_share", new[] { "partner", "share", "carry" } },
            { "reallife_tech_partner_deal_advance", new[] { "amount", "back", "owed" } }, { "reallife_tech_partner_deal_paid", new[] { "partner", "paid", "carried" } },
            { "reallife_tech_partner_deal_renew", new[] { "partner", "days" } }, { "reallife_tech_partner_approach", new[] { "partner", "firm", "day" } },
            { "reallife_tech_partner_about", new[] { "product" } }, { "reallife_tech_partner_none", new[] { "product" } }, { "reallife_tech_partner_option", new[] { "name", "mood" } },
            { "reallife_tech_partner_fig_points", new[] { "partner", "light", "full", "lead", "cap" } }, { "reallife_tech_partner_fig_reach", new[] { "partner", "reach" } },
            { "reallife_tech_partner_fig_advance", new[] { "partner", "amount", "product" } }, { "reallife_tech_partner_fig_advance_nothing", new[] { "partner", "product" } }, { "reallife_tech_partner_fig_fee", new[] { "amount" } },
            { "reallife_tech_partner_fig_odds", new[] { "mood", "odds" } }, { "reallife_tech_partner_button_ask", new[] { "partner" } },
            { "reallife_tech_partner_confirm_end_", new[] { "partner", "product", "days", "owed" } }, { "reallife_tech_partner_city_", new[] { "partner", "product", "company", "other", "day" } },
            { "reallife_tech_partner_note_talks_off", new[] { "partner", "product" } }, { "reallife_tech_partner_note_seek_none", new[] { "product", "firm" } },
            { "reallife_rival_line_partnered", new[] { "company", "rival" } },
            { "reallife_rival_news_partnered", new[] { "company", "name" } }, { "reallife_rival_news_allied", new[] { "company", "name" } },
            { "reallife_rival_note_partnered", new[] { "company", "rival", "firm", "niche" } }
        };
        var strays = new List<string>();
        foreach (KeyValuePair<string, string> w in words)
        {
            KeyValuePair<string, string[]> rule = allowed.FirstOrDefault(a => w.Key == a.Key || (a.Key.EndsWith("_") && w.Key.StartsWith(a.Key, StringComparison.Ordinal)));
            if (rule.Key == null)
            {
                continue;
            }
            foreach (Match m in Regex.Matches(w.Value, @"\{([a-z]+)\}"))
            {
                if (!rule.Value.Contains(m.Groups[1].Value))
                {
                    strays.Add(w.Key + " {" + m.Groups[1].Value + "}");
                }
            }
        }
        Check(strays.Count == 0, "partner screen texts: every placeholder is one the lines are given (" + string.Join(", ", strays.Take(3)) + ")");
        // the Guide page names every fact it uses, and says the screens and the city
        string guide = PartnerSource(@"Tech\Partners\PartnerGuide.cs");
        string page = System.Text.Json.JsonSerializer.Deserialize<string>(Regex.Match(en, "\"reallife_guide_tech_partners\": (\"(?:[^\"\\\\]|\\\\.)*\")").Groups[1].Value);
        Check(page.Contains("# On the screens") && page.Contains("# The city's companies") && page.Contains("{partners_allies_most}") && guide.Contains("\"partners_allies_most\""),
            "partner screen texts: the Guide page tells the screens and the city's companies");
        foreach (string name in new[] { "Partnership", "Partners and allies", "Look for a partner", "Ask to the table", "Show me the way", "Call off the talks", "Sign again", "End the partnership" })
        {
            Check(page.Contains("<b>" + name + "</b>") && en.Contains("\": \"" + name + "\""), "partner screen texts: the Guide page names " + name + " as the screen does");
        }
    }
}

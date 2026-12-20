using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul.Tech;
using ProductKind = RealLifeOverhaul.Tech.ProductKind;

// The support companies with the two parts that came beside them: the tech companies' income options (what an outside client pays is at the figure, what the player's own firms bill each
// other is not, and an offer is named at what it would be signed for) and the team plan (a support company's own, held to the day itself: the team it names answers every ticket and one
// person fewer does not; and no plan for a product on support only).
internal static partial class Program
{
    private static void SupProfit()
    {
        try
        {
            TechProfitRules.Set(100, 100);
            var plain = new Dictionary<string, long>(StringComparer.Ordinal);
            Action<Action<string, int, int, int>> each = act =>
            {
                for (int size = 0; size < 3; size++)
                {
                    for (int level = 0; level < SupportCatalogue.Levels; level++)
                    {
                        for (int term = 0; term < SupportCatalogue.TermsKinds; term++)
                        {
                            act(size + "/" + level + "/" + term, size, level, term);
                        }
                    }
                }
            };
            each((key, size, level, term) => plain[key] = SupportRules.FeeOf(SupportCatalogue.SizeTickets[size], size, level, term));
            bool rule = true, follows = true, ai = true;
            each((key, size, level, term) =>
            {
                long tickets = (long)SupportCatalogue.SizeTickets[size] * SupMonth * SupportCatalogue.TicketFee[level] * SupportCatalogue.OutsidePremium / 1000;
                long retainer = (long)SupportCatalogue.SizeRetainer[size] * SupportCatalogue.LevelRetainer[level] / 1000;
                rule &= plain[key] == (tickets + retainer) * SupportCatalogue.TermFee[term] / 1000 && plain[key] > 0;
            });
            foreach (int percent in new[] { 50, 80, 250, 400 })
            {
                TechProfitRules.Set(100, percent);
                each((key, size, level, term) => follows &= SupportRules.FeeOf(SupportCatalogue.SizeTickets[size], size, level, term) == plain[key] * percent / 100);
                TechProfitRules.Set(percent, 100);
                each((key, size, level, term) => ai &= SupportRules.FeeOf(SupportCatalogue.SizeTickets[size], size, level, term) == plain[key]);
            }
            Check(rule && follows && ai, "support income options: an outside client's fee is the rule's own at 100 and follows the other tech companies' figure from 50 to 400 for every size, level and term; "
                                         + "the AI labs' figure leaves it");
            // between the player's own firms nothing moves: it is a transfer. The customers' charge is a share of what they pay, so it follows the product's own figure.
            var f = new FirmsFile { Seed = 3 };
            Product saas = Saas(f, Segment.Business, 10, 2000), model = Saas(f, Segment.Business, 10, 2000);
            model.Kind = (int)ProductKind.Model;
            TechProfitRules.Set(100, 100);
            long bill = SupportRules.BillDay(60000, 0, 1000, SupportCatalogue.Premium, 1, 120), month = SupportRules.BillMonth(saas, SupportCatalogue.Standard, 0);
            long charge = SupportRules.ChargeDay(saas, SupportCatalogue.Premium), chargeModel = SupportRules.ChargeDay(model, SupportCatalogue.Premium);
            TechProfitRules.Set(400, 200);
            long chargeAt = SupportRules.ChargeDay(saas, SupportCatalogue.Premium), chargeModelAt = SupportRules.ChargeDay(model, SupportCatalogue.Premium);
            Check(bill > 0 && month > 0 && SupportRules.BillDay(60000, 0, 1000, SupportCatalogue.Premium, 1, 120) == bill && SupportRules.BillMonth(saas, SupportCatalogue.Standard, 0) == month,
                "support income options: what a support company bills the player's other firms is a transfer, the same at any figure");
            Check(charge > 100 && Math.Abs(chargeAt - charge * 2) <= 1 && Math.Abs(chargeModelAt - chargeModel * 4) <= 3,
                "support income options: the support charge is a share of what the customers pay, so it follows its product's own figure (a model the AI labs')");
            // an offer is named at what it would be signed for now, whatever the figure was when the client asked; a signed contract keeps what was agreed
            TechProfitRules.Set(100, 100);
            var offer = new SupportContract { Id = 1, Place = "s", Volume = 55, Size = 1, Level = SupportCatalogue.Standard, Stage = (int)SupportStage.Offered, Offered = 10, OfferEnd = 17 };
            offer.Fee = SupportRules.FeeOf(55, 1, SupportCatalogue.Standard, 1);
            long asked = offer.Fee, same = SupportRules.FeeNow(offer);
            TechProfitRules.Set(100, 300);
            long named = SupportRules.FeeNow(offer);
            SupportRules.Sign(offer, 1, offer.Level, 12);
            long agreed = offer.Fee;
            TechProfitRules.Set(100, 50);
            Check(asked > 0 && same == asked && named == asked * 3 && agreed == named && SupportRules.FeeNow(offer) == agreed && offer.Fee == agreed && SupportRules.FeeNow(null) == 0,
                "support income options: a page names an open offer at what it is signed for on the year's term it is quoted on, also after the figure moved, and a signed contract keeps its fee");
            Check(asked != agreed, "support income options twin: the fee kept since the client asked is not what is signed at another figure");
            // the Guide's price for a ticket is the fee's own: a month of tickets at it and the retainer make the fee of a year's term
            bool ticket = true;
            foreach (int percent in new[] { 100, 250 })
            {
                TechProfitRules.Set(100, percent);
                for (int level = 0; level < SupportCatalogue.Levels; level++)
                {
                    long retainer = TechProfitRules.OfOther((long)SupportCatalogue.SizeRetainer[1] * SupportCatalogue.LevelRetainer[level] / 1000);
                    ticket &= Math.Abs(55L * SupMonth * SupportRules.OutsideTicket(level) + retainer - SupportRules.FeeOf(55, 1, level, 1)) <= 55L * SupMonth;   // a cent a ticket of rounding at most
                }
            }
            Check(ticket, "support income options: the price of a ticket the Guide names is the one the fee is made of, at the figure");
        }
        finally
        {
            TechProfitRules.Set(100, 100);
        }
        string page = ModSource(@"Tech\Support\TechDirector.SupportPage.cs"), director = ModSource(@"Tech\Support\TechDirector.Support.cs"), live = ModSource(@"Ui\Tech\TechLive.Support.cs");
        string offers = ModSource(@"Tech\Support\SupportRules.Offers.cs"), rules = ModSource(@"Tech\Support\SupportRules.cs"), guide = ModSource(@"Tech\Support\SupportGuide.cs");
        Check(Occurs(offers, "TechProfitRules.OfOther(") == 2 && !rules.Contains("TechProfitRules") && page.Contains("\"fee\", TechText.Cents(Level(SupportRules.FeeNow(c))), \"days\"")
              && MemberText(director, "internal string SupportTalksSubject(string place)").Contains("SupportRules.FeeNow(c)") && live.Contains("Cents(Level(SupportRules.FeeNow(c)))")
              && guide.Contains("SupportRules.OutsideTicket(level)"),
            "support income options: the figure is read in the outside client's price alone; the offers on both interfaces, the talks at the desk and the Guide name the price at it");
    }

    // ---------------------------------------------------------------- the team plan

    // The fewest people a load takes, by trying every number of leads with every number of agents on the rule of the day itself.
    private static int SupLeast(long load)
    {
        int least = int.MaxValue;
        for (int leads = 0; leads < least; leads++)
        {
            for (int agents = 1; agents + leads < least; agents++)
            {
                if (SupportRules.Capacity(SupCrew(agents, leads), SupportCatalogue.ModeSteady) >= load)
                {
                    least = agents + leads;
                    break;
                }
            }
        }
        return least;
    }

    private static void SupPlan()
    {
        bool answers = true, fewest = true, groups = true, rising = true;
        int before = 0, tried = 0;
        string wrong = string.Empty;
        for (long load = 1000; load <= 3000000; load += 6500)
        {
            SupportRules.TeamFor(load, out int agents, out int leads);
            int least = SupLeast(load);
            bool does = SupportRules.Capacity(SupCrew(agents, leads), SupportCatalogue.ModeSteady) >= load;
            answers &= does;
            fewest &= agents + leads == least;
            groups &= leads == 0 || agents >= leads * SupportCatalogue.AgentsPerLead - 1;
            rising &= agents + leads >= before;
            before = agents + leads;
            tried++;
            wrong += (!does || agents + leads != least) && wrong.Length < 120 ? load + ": " + agents + "+" + leads + " for " + least + "; " : string.Empty;
        }
        SupportRules.TeamFor(0, out int none, out int noLead);
        SupportRules.TeamFor(8L * 34500, out int full, out int one);
        Check(answers && fewest && none == 0 && noLead == 0 && full == 8 && one == 1,
            "support plan: the team named for a load answers it, with the fewest people of any team of agents and leads (" + tried + " loads tried by hand" + (wrong.Length > 0 ? "; " + wrong : string.Empty) + ")");
        Check(groups && rising, "support plan: a lead is planned only with seven agents or more to coach, and more tickets never take fewer people");
        // against the day itself: the team the plan names answers everything that is asked, and one person fewer of a role that is asked for does not
        FirmsFile ff = SupFirms(out Product people, out Product business, out Product enterprise);
        var f = new SupportFile { Seed = 7 };
        foreach (Product p in new[] { people, business, enterprise })
        {
            SupportRec rec = SupportRules.Rec(f, p.Id, 10);
            rec.Place = "s";
            rec.Level = p == people ? SupportCatalogue.Basic : p == business ? SupportCatalogue.Standard : SupportCatalogue.Premium;
        }
        SupRunning(f, "s", 2, 160, SupportCatalogue.Premium, 10);
        bool holds = true, needs = true, shares = true, loads = true;
        long load0 = -1;
        string said = string.Empty;
        foreach (int fixers in new[] { 0, 3, 12, 15 })
        {
            Crew now = SupCrew(5, 1, fixers, 1);
            SupportPool pool = SupPlanDay(f, ff, now);
            load0 = load0 < 0 ? pool.Load : load0;
            loads &= pool.Load == load0 && (fixers == 0 ? pool.Load == pool.Demand : pool.Load > pool.Demand);
            SupportPlan r = SupportRules.Plan(now, pool, 0);
            int a = r.Need[SupportCraft.Agent], l = r.Need[SupportCraft.Lead], m = r.Need[SupportCraft.Manager];
            shares &= Math.Abs(r.Share - pool.Cover) <= 1 && r.Share < 1000 && r.AsAsked && r.Wanted == (pool.Load + 999) / 1000 && r.Asked == r.Wanted;
            SupportPool then = SupPlanDay(f, ff, SupCrew(a, l, fixers, m));
            holds &= then.Cover == 1000 && then.AccountCover == 1000 && SupportRules.Plan(SupCrew(a, l, fixers, m), then, 0).Share == 1000 && a > 5 && m > 1;
            needs &= SupPlanDay(f, ff, SupCrew(a - 1, l, fixers, m)).Cover < 1000 && SupPlanDay(f, ff, SupCrew(a, l, fixers, m - 1)).AccountCover < 1000
                     && r.More(SupportCraft.Agent) == a - 5 && r.Spare(SupportCraft.Agent) == 0 && r.More(SupportCraft.Manager) == m - 1;
            said += (said.Length > 0 ? ", " : string.Empty) + fixers + ": " + a + "+" + l + "+" + m;
        }
        Check(holds && shares, "support plan: on a day of its own the team the plan names answers every ticket and looks after every account, and the share it gives yesterday's team is the share the day "
                               + "answered (engineers: agents, leads and managers " + said + ")");
        Check(needs, "support plan twin: with one agent fewer tickets are left, and with one account manager fewer accounts are; the people to take on are just the difference");
        Check(loads && load0 > 0, "support plan: the work asked is counted before the engineers take their share out, so a plan asks no less of a team for having them twice");
        // engineers: what one more would save is the work their extra share takes off the agents, and nothing past the most
        SupportPool idle = new SupportPool { Load = 4000000 };
        SupportPlan few = SupportRules.Plan(SupCrew(10, 1, 2), idle, 0), most = SupportRules.Plan(SupCrew(10, 1, 12), idle, 0), past = SupportRules.Plan(SupCrew(10, 1, 30), idle, 0);
        Check(few.Cut == 50 && few.NextTenths == SupportRules.AgentTenths(4000000L * SupportCatalogue.FixerCutEach / 1000) && few.NextTenths > 10 && most.Cut == SupportCatalogue.FixerCutMost
              && most.NextTenths == 0 && past.NextTenths == 0 && most.Need[SupportCraft.Agent] < few.Need[SupportCraft.Agent],
            "support plan: what one more support engineer would save is the agents' work in the share they would take out, none once they take out the most they can");
        // a number the player wants, kept and stepped as a product's pace is; nothing asked yet
        SupportPool some = new SupportPool { Load = 90000 };
        SupportPlan wanted = SupportRules.Plan(SupCrew(4), some, 450), little = SupportRules.Plan(SupCrew(4), some, 3), huge = SupportRules.Plan(SupCrew(4), some, 9999999);
        SupportPlan fresh = SupportRules.Plan(SupCrew(0), null, 0), freshIdle = SupportRules.Plan(SupCrew(9), new SupportPool(), 0);
        SupportRules.TeamFor(450000, out int agents450, out int leads450);
        Check(!wanted.AsAsked && wanted.Wanted == 450 && wanted.Asked == 90 && wanted.Need[SupportCraft.Agent] == agents450 && wanted.Need[SupportCraft.Lead] == leads450 && little.Wanted == PlanRules.Least
              && huge.Wanted == PlanRules.Most && huge.Need[SupportCraft.Agent] > 500,
            "support plan: a wanted number of tickets is planned as a product's pace is, held from 10 to 20,000, beside what is asked now");
        Check(fresh.AsAsked && fresh.Asked == 0 && fresh.Wanted == PlanRules.Hundred && fresh.Need[SupportCraft.Agent] == 4 && fresh.Need[SupportCraft.Lead] == 0 && fresh.Share == 0
              && freshIdle.Wanted == PlanRules.Hundred && freshIdle.Spare(SupportCraft.Agent) == 5 && freshIdle.Share == 1000 && fresh.Need[SupportCraft.Manager] == 0,
            "support plan: where nothing is asked yet the plan is for a hundred tickets a day");
        SupPlanPages(wanted, few, most, fresh, freshIdle);
    }

    // A steady day of a support company at "s" with a crew, worked out and not booked: its pool.
    private static SupportPool SupPlanDay(SupportFile f, FirmsFile ff, Crew crew)
    {
        var day = new SupportDay();
        SupportRules.Preview(f, ff, new List<SupportProvider> { SupCompany("s", crew) }, 11, day);
        return day.Pools["s"];
    }

    private static void SupPlanPages(SupportPlan wanted, SupportPlan few, SupportPlan most, SupportPlan fresh, SupportPlan idle)
    {
        var words = new PlainWords();
        ViewSection asked = SupportPlanViews.Section(few, words), typed = SupportPlanViews.Section(wanted, words), full = SupportPlanViews.Section(most, words), empty = SupportPlanViews.Section(fresh, words),
            spare = SupportPlanViews.Section(idle, words);
        ViewChoice c = asked.Choices[0], t = typed.Choices[0];
        ViewChoice product = PlanViews.Section(PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Crew = new Crew { Engineering = 400 }, Left = 900, Now = 400 }), "Kind", words, true).Choices[0];
        Check(PlanViews.Is(asked) && asked.Choices.Count == 1 && c.Slider && c.Picked == 0 && c.LabelKey == "reallife_sup_plan_label" && c.TypeKey == "reallife_sup_plan_type_placeholder"
              && c.Options.Count == PlanRules.Choices && c.Options[0] == "reallife_sup_plan_want_now" && t.Picked == PlanRules.ChoiceOf(450) && t.Options[t.Picked] == words.Whole(450)
              && product.LabelKey == "reallife_plan_label_wanted" && product.TypeKey == "reallife_plan_type_placeholder" && product.Options[0] == "reallife_plan_want_team" && product.Options.Count == c.Options.Count,
            "support plan pages: the section is drawn and its number set as a product's plan is, under its own words; a typed number shows as it is kept");
        ViewLine agent = asked.Lines[1], spared = spare.Lines[1];
        Check(asked.Lines[0].Key == "reallife_sup_plan_for_now" && typed.Lines[0].Key == "reallife_sup_plan_for_wanted" && TechPointsPair(typed.Lines[0], "asked") == words.Whole(90)
              && empty.Lines[0].Key == "reallife_sup_plan_for_hundred" && agent.Key == "reallife_sup_plan_role_short" && agent.Tone == ViewTone.Warn
              && TechPointsPair(agent, "need") == words.Whole(few.Need[SupportCraft.Agent]) && TechPointsPair(agent, "more") == words.Whole(few.More(SupportCraft.Agent)) && few.More(SupportCraft.Agent) > 0
              && spared.Key == "reallife_sup_plan_role_spare" && TechPointsPair(spared, "spare") == "5" && spared.Tone == ViewTone.Plain && empty.Lines[3].Key == "reallife_sup_plan_role_none"
              && TechPointsLine(asked, "reallife_sup_plan_fixers") != null && TechPointsLine(full, "reallife_sup_plan_fixers_most") != null && TechPointsLine(full, "reallife_sup_plan_fixers") == null
              && TechPointsLine(asked, "reallife_sup_plan_share").Tone == ViewTone.Warn && TechPointsLine(spare, "reallife_sup_plan_share").Tone == ViewTone.Good,
            "support plan pages: the lines say whom the tickets need, who is short and by how many, who is more than the plan needs, and how much of the work yesterday's team answers");
        ViewLine thumb = TechPointsLine(asked, "reallife_sup_plan_thumb"), note = TechPointsLine(asked, "reallife_sup_plan_note");
        bool rule = TechPointsPair(thumb, "basic") == "4" && TechPointsPair(thumb, "standard") == "5" && TechPointsPair(thumb, "premium") == "9" && TechPointsPair(thumb, "agents") == "8"
                    && TechPointsPair(note, "standard") == "1.5" && TechPointsPair(note, "premium") == "2.5";
        for (int level = 0; level < SupportCatalogue.Levels; level++)
        {
            long at = SupportPlanViews.People(100, level), load = SupportRules.Demand(100000, level, 0);
            rule &= SupportRules.Capacity(SupCrew((int)at), 0) >= load && SupportRules.Capacity(SupCrew((int)at - 1), 0) < load;
        }
        Check(rule, "support plan pages: the rule of thumb's agents are the fewest whose own pace answers a hundred tickets at each level, and the levels' weights are the rules'");
        // every line reads whole in the three complete languages: the key is there and the line fills each {name}
        string lacking = string.Empty;
        foreach (string language in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> texts = LocaleFile(language);
            foreach (ViewSection sec in new[] { asked, typed, full, empty, spare })
            {
                string miss = Texts52Missing(sec, texts) ?? (new[] { sec.TitleKey, sec.Choices[0].LabelKey, sec.Choices[0].TypeKey, sec.Choices[0].Options[0] }).FirstOrDefault(k => !texts.ContainsKey(k));
                lacking += miss != null && !lacking.Contains(language + ":" + miss) && lacking.Length < 200 ? language + ":" + miss + " " : string.Empty;
            }
        }
        Check(lacking.Length == 0, "support plan texts: every line of the plan reads whole in en, pt and zh-cn" + (lacking.Length > 0 ? " (" + lacking.TrimEnd() + ")" : string.Empty));
        string app = ModSource(@"Tech\Support\TechApp.Support.cs"), live = ModSource(@"Ui\Tech\TechLive.Support.cs"), page = ModSource(@"Tech\Support\TechDirector.SupportPage.cs");
        string classic = ModSource(@"Tech\Firms\TechApp.Plan.cs"), kit = ModSource(@"Ui\Tech\TechLive.Plan.cs"), plan = ModSource(@"Tech\TechDirector.Plan.cs");
        Check(app.Contains("DrawPlan(box, plan, place);") && live.Contains("right.Add(PlanCard(plan, place));")
              && page.Contains("SupportPlanViews.Section(SupportRules.Plan(f.Crew, SupportPoolAt(place), f.File.Want), fmt)") && classic.Contains("c.TypeKey ??") && kit.Contains("c.TypeKey ??"),
            "support plan sources: both interfaces draw the plan on the support company's page with the drawing of every other plan, from the pool as it stands and the number kept with the firm");
        Check(plan.Contains("|| p != null && SupportOnly(p.Id))") && plan.Contains("q.Stage < 2 && !SupportOnly(q.Id) ? Math.Max(0, q.Share) : 0;"),
            "support plan sources: a product on support only has no plan, and takes no share of the points a plan says reach the firm's other products, as on the firm's day");
    }
}

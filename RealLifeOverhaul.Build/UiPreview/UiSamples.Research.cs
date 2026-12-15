using System;
using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Ui;

// The Tech app's lab page (Tech/Research): a firm's research, drawn from the real views (ResearchViews) over a made-up lab, so a change to what the page says shows here at once. The names are
// placeholders and never ship.
internal static partial class UiSamples
{
    // A method and no field: the order static fields of a partial class start in is not defined.
    private static string[] TechResearchStates() => new[] { "research", "research_empty", "research_game" };

    // The figures as the Tech app writes them, over the screen's text source.
    private sealed class ResearchSampleWords : IStudioFormat
    {
        private readonly UiWords _t;

        public ResearchSampleWords(UiWords t)
        {
            _t = t;
        }

        public string Money(long cents) => "$" + (cents / 100).ToString("N0", CultureInfo.InvariantCulture);

        public string Whole(long n) => n.ToString("N0", CultureInfo.InvariantCulture);

        public string Mille(int thousandths) => (thousandths / 10f).ToString("0", CultureInfo.InvariantCulture) + "%";

        public string Day(int day) => Say("reallife_econ_day", "day", day.ToString(CultureInfo.InvariantCulture));

        public string Text(string key) => _t(key, key);

        public string Say(string key, params string[] pairs)
        {
            string text = _t(key, key);
            for (int i = 0; pairs != null && i + 1 < pairs.Length; i += 2)
            {
                text = text.Replace("{" + pairs[i] + "}", pairs[i + 1]);
            }
            return text;
        }

        public string Line(ViewLine l) => l == null ? string.Empty : Say(l.Key, l.Pairs);
    }

    private static UiRole TechInk(ViewTone t) => t == ViewTone.Good ? UiRole.OkText : t == ViewTone.Warn ? UiRole.WarnText : t == ViewTone.Bad ? UiRole.DangerText : UiRole.None;

    private static void TechResearch(UiWords t, TechModel m, TechRunList runs, bool empty, bool game = false)
    {
        var w = new ResearchSampleWords(t);
        m.Shape = TechShape.Sheet;
        m.Title = game ? "Pixel Barn Games" : "Atlas Edge Software";
        m.Icon = game ? UiIcon.GameController : UiIcon.Code;
        var nav = new List<UiNavEntry>(TechFirmNav(t, false, 6, out string[] keys));
        var navKeys = new List<string>(keys);
        nav.Add(new UiNavEntry { Icon = UiIcon.Lightbulb, Label = TW(t, "sec_research", "Research"), Count = "1" });
        navKeys.Add("sec:7");
        m.Nav = nav.ToArray();
        m.NavKeys = navKeys.ToArray();
        m.NavSelected = nav.Count - 1;
        m.Head = new UiHeadModel { Name = TW(t, "sec_research", "Research"), Icon = UiIcon.Lightbulb, Role = m.Title };

        LabFirm lab = ResearchRules.NewLab("a", 300, empty ? 0 : 40);
        lab.Share = empty ? 0 : 2;
        if (game)
        {
            lab.SetLevel(501, 2);
            lab.SetLevel(502, 1);
            lab.SetLevel(505, 1);
            lab.Publish = ResearchRules.Publish;
            lab.Reviewed = 290;
            lab.Until = 304;
            lab.Projects.Add(new ResearchProject { Id = 503, From = 0, To = 1, Start = 295, Done = 309, Rp = 455, Cents = 682500 });
            lab.Bank = 820;
        }
        else if (!empty)
        {
            lab.SetLevel(101, 2);
            lab.SetLevel(105, 1);
            lab.SetLevel(109, 3);
            lab.Reviewed = 290;
            lab.Until = 304;
            lab.Projects.Add(new ResearchProject { Id = 102, From = 0, To = 1, Start = 295, Done = 309, Rp = 350, Cents = 525000 });
            lab.Bank = 640;
        }
        var facts = new LabFacts
        {
            Firm = m.Title, Kind = game ? (int)FirmKind.Games : (int)FirmKind.Software, People = 18, Day = 300, PriceLevel = 1000, Engineering = 96, CrewMilli = game ? 0 : 1300, Cash = 40000000,
            Trees = game ? 1 << (int)ResearchTree.Game : (1 << (int)ResearchTree.Service) | (1 << (int)ResearchTree.App), NoEngine = game, FirstDay = 60
        };
        int pick = empty ? 0 : game ? 504 : 103;
        ResearchLabView v = ResearchViews.Lab(lab, facts, game ? (int)ResearchTree.Game : (int)ResearchTree.Service, pick, 3, 1, w);
        m.Figures = new[]
        {
            new UiFigureModel { Label = W(t, "reallife_research_figure_bank", "Research points"), Value = w.Whole(v.Bank) },
            new UiFigureModel { Label = W(t, "reallife_research_figure_day", "Points a day"), Value = ResearchViews.Points(v.PerDayMilli) },
            new UiFigureModel { Label = W(t, "reallife_research_figure_benches", "Benches"), Value = w.Say("reallife_research_benches", "free", (v.Benches - v.Busy).ToString(), "total", v.Benches.ToString()) }
        };

        var card = new TechCard(runs.Runs, W(t, "reallife_research_card_lab", "The lab"));
        foreach (ViewLine l in v.Income)
        {
            card.Say(w.Line(l), TechInk(l.Tone));
        }
        card.Say(w.Line(v.Standing), TechInk(v.Standing.Tone));
        card.Say(w.Line(v.Work), TechInk(v.Work.Tone));
        card.Step(W(t, "reallife_research_share", "Research share"), v.Share == 0 ? W(t, "reallife_research_share_none", "No engineers")
            : w.Say("reallife_research_share_value", "pct", w.Mille(v.Share * ResearchCatalogue.ShareStep)), w.Line(v.Slower), v.Share > 0, v.Share < ResearchCatalogue.ShareMost, () => true, () => true);
        for (int i = 0; i < v.Running.Count; i++)
        {
            card.Bar(w.Line(v.Running[i]), v.RunningFill[i], v.RunningFill[i] + "%");
        }
        card.Go(W(t, "reallife_research_show_desk", "Show me the desk"), () => true);

        var tree = new TechCard(runs.Runs, W(t, "reallife_research_card_tree", "The technologies"));
        tree.Step(W(t, "reallife_research_tree", "Technologies for"), W(t, game ? "reallife_research_tree_5" : "reallife_research_tree_1", game ? "Game" : "Service"), null, true, true, () => true, () => true);
        int branch = -1;
        foreach (ResearchRow row in v.Rows)
        {
            if (row.Node.Branch != branch)
            {
                branch = row.Node.Branch;
                tree.Section(w.Text(ResearchViews.BranchKey(branch)));
            }
            tree.Go(w.Say("reallife_research_row", "node", w.Text(row.Node.NameKey), "level", w.Line(ResearchViews.LevelLine(row)), "state", w.Line(ResearchViews.StateLine(row, w))), () => true);
        }

        var rivals = new TechCard(runs.Runs, W(t, "reallife_research_card_rivals", "Rivals' labs"));
        var sector = new SectorFile();
        sector.Rivals.Add(new RivalProduct { Id = 1, Company = 0, Market = (int)SectorMarket.BusinessSoftware, Lab = empty ? -500000 : 61000 });
        sector.Rivals.Add(new RivalProduct { Id = 2, Company = 2, Market = (int)SectorMarket.BusinessSoftware, Lab = empty ? -300000 : 2400000 });
        foreach (ResearchRival r in ResearchViews.Rivals(sector, game ? 0 : 1 << (int)SectorMarket.BusinessSoftware, w))
        {
            rivals.Who(r.Maker, w.Say("reallife_research_rival_line", "market", r.Market, "working", w.Line(r.Working)), w.Line(r.Level));
        }
        if (v.Studios != null)
        {
            rivals.Say(w.Line(v.Studios));
        }
        rivals.Say(W(t, "reallife_research_rival_about", "A rival follows a fixed plan."));
        m.Left = new[] { card.Build(), tree.Build(), rivals.Build() };

        var node = new TechCard(runs.Runs, v.Card != null ? w.Text(v.Card.NameKey) : W(t, "reallife_research_card_node", "Technology")) { Heading = v.Card == null };
        if (v.Card == null)
        {
            node.Say(W(t, "reallife_research_pick", "Pick a technology to see what it gives and what it costs."));
            node.Say(W(t, "reallife_research_about", "A technology changes how well your products sell and what they cost to run."));
        }
        else
        {
            ResearchCard c = v.Card;
            node.Say(w.Text(c.WhatKey));
            node.Section(w.Say("reallife_research_gives", "from", c.From.ToString(), "to", c.To.ToString()));
            foreach (ViewLine l in c.Effects)
            {
                node.Say(w.Line(l), TechInk(l.Tone));
            }
            node.Section(W(t, "reallife_research_needs", "Needs first"));
            foreach (ResearchNeed n in c.Needs)
            {
                node.Tick(w.Say("reallife_research_need", "node", w.Text(ResearchCatalogue.ById(n.Node).NameKey), "level", n.Level.ToString()), n.Met);
            }
            node.Step(W(t, "reallife_research_level", "Level"), w.Say("reallife_research_level_to", "level", c.To.ToString(), "top", c.Top.ToString()), null, c.To > c.From + 1, c.To < c.Top, () => true, () => true);
            node.Step(W(t, "reallife_research_pace", "Pace"), w.Text(ResearchViews.PaceKey(c.Quote.Pace)), w.Line(ResearchViews.PaceTrade(c.Quote.Pace, w)), true, true, () => true, () => true);
            node.Row(W(t, "reallife_research_cost", "Cost"), w.Line(c.Cost));
            if (c.Refusal != null)
            {
                node.Say(w.Line(c.Refusal), TechInk(c.Refusal.Tone));
            }
            node.Button(W(t, "reallife_research_button_accept", "Accept"), UiButtonKind.Primary, UiAction.Alt, () => true, c.Refusal != null);
        }
        m.Right = new[] { node.Build() };
    }
}

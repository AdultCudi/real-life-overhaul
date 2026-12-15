using System;
using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// A tech firm's lab on the kit (Tech/Research, a section of the firm's page): its bank and what it earns, the research share, the review and the way to the desk, the tree of
    /// technologies for each kind of product the firm makes, the picked technology's card with its level, pace, price and Accept, and the rival companies' labs. Every figure and
    /// word is ResearchViews' (the old interface's page reads the same), every button the director's. Written when the page changes, never per frame.
    /// </summary>
    public sealed partial class TechLive
    {
        private static int _resTree, _resTo, _resPace;   // the tree shown, the level the picked technology is taken to (0: the next) and the pace, as the player left them

        private sealed partial class Page
        {
            private const string ResPick = "res:";

            // The lab's page of the open firm.
            private void Research()
            {
                string place = _firm.File.Place;
                Firm m = _firm.File;
                int picked = ResearchPicked();
                ResearchLabView v = _d.ResearchViewFor(place, _resTree, picked, _resTo, _resPace, W);
                _m.Shape = TechShape.Sheet;
                _m.Head = new UiHeadModel { Name = TechText.T("reallife_ui_tech_sec_research"), Icon = UiIcon.Lightbulb, Role = m.Name };
                if (v == null)
                {
                    var none = new TechCard(_runs, TechText.T("reallife_ui_tech_sec_research"));
                    none.Say(TechText.T(_d.ResearchRuns ? "reallife_research_why_nolab" : "reallife_research_why_off"));
                    _m.Left = new[] { none.Build() };
                    _m.Right = new UiFactCardModel[0];
                    return;
                }
                _resTree = v.Tree;
                _m.Figures = new[]
                {
                    new UiFigureModel { Label = TechText.T("reallife_research_figure_bank"), Value = TechText.Whole(v.Bank) },
                    new UiFigureModel { Label = TechText.T("reallife_research_figure_day"), Value = ResearchViews.Points(v.PerDayMilli) },
                    new UiFigureModel
                    {
                        Label = TechText.T("reallife_research_figure_benches"),
                        Value = TechText.Fill("reallife_research_benches", "free", (v.Benches - v.Busy).ToString(Inv), "total", v.Benches.ToString(Inv))
                    }
                };
                var left = new List<UiFactCardModel>(3) { LabCard(v, place), TreeCard(v) };
                RivalLabs(left, place, v);
                _m.Left = left.ToArray();
                _m.Right = new[] { NodeCard(v, place) };
                _m.Back = null;
            }

            // The pick's node number: 0 for none or a pick that is not one of this page's.
            private int ResearchPicked()
            {
                string text = Pick(_v.Pick, ResPick);
                return text != null && int.TryParse(text, NumberStyles.Integer, Inv, out int id) ? id : 0;
            }

            // The lab: what it earns and from where, the share, the review, the benches' projects and the way to the desk.
            private UiFactCardModel LabCard(ResearchLabView v, string place)
            {
                var card = new TechCard(_runs, TechText.T("reallife_research_card_lab"));
                for (int i = 0; i < v.Income.Count; i++)
                {
                    card.Say(Words(v.Income[i]), Ink(v.Income[i].Tone));
                }
                card.Say(Words(v.Standing), Ink(v.Standing.Tone));
                card.Say(Words(v.Work), Ink(v.Work.Tone));   // what the review decided to do with the lab's work
                int share = v.Share, most = ResearchCatalogue.ShareMost;
                string value = share == 0 ? TechText.T("reallife_research_share_none") : TechText.Fill("reallife_research_share_value", "pct", TechText.Mille(share * ResearchCatalogue.ShareStep));
                card.Step(TechText.T("reallife_research_share"), value, Words(v.Slower), share > 0, share < most, Do(() => _d.SetResearchShare(place, share - 1)),
                    Do(() => _d.SetResearchShare(place, share + 1)));
                for (int i = 0; i < v.Running.Count; i++)
                {
                    card.Bar(Words(v.Running[i]), v.RunningFill[i], v.RunningFill[i].ToString(Inv) + "%");
                }
                card.Go(TechText.T("reallife_research_show_desk"), Do(() => _d.ResearchToDesk(place)));
                return card.Build();
            }

            // The tree: the kinds of product the firm makes to choose between, then each branch's four technologies, each a link that picks it.
            private UiFactCardModel TreeCard(ResearchLabView v)
            {
                var card = new TechCard(_runs, TechText.T("reallife_research_card_tree"));
                int at = Math.Max(0, v.Trees.IndexOf(v.Tree)), n = v.Trees.Count;
                if (n > 1)
                {
                    TechRun Tree(int i) => Go(view =>
                    {
                        _resTree = v.Trees[i];
                        _resTo = 0;
                        view.Pick = null;
                    });
                    card.Step(TechText.T("reallife_research_tree"), TechText.T(ResearchCatalogue.TreeKeys[v.Tree - 1]), null, true, true, Tree((at + n - 1) % n), Tree((at + 1) % n));
                }
                else if (n == 1)
                {
                    card.Row(TechText.T("reallife_research_tree"), TechText.T(ResearchCatalogue.TreeKeys[v.Tree - 1]));
                }
                int branch = -1;
                for (int i = 0; i < v.Rows.Count; i++)
                {
                    ResearchRow row = v.Rows[i];
                    if (row.Node.Branch != branch)
                    {
                        branch = row.Node.Branch;
                        card.Section(TechText.T(ResearchViews.BranchKey(branch)));
                    }
                    card.Go(NodeWords(row), Pick(row.Node.Id));
                }
                if (v.Next != null)
                {
                    card.Section(TechText.T("reallife_research_generations"));
                    card.Go(TechText.Fill("reallife_research_generation_row", "tree", TechText.T(ResearchCatalogue.TreeKeys[v.Tree - 1]), "done", v.Next.Level.ToString(Inv),
                        "next", v.NextGeneration.ToString(Inv)), Pick(ResearchCatalogue.GenerationId(v.Tree)));
                }
                return card.Build();
            }

            // A technology's row as one line: its name, the level it is at and where it stands.
            private string NodeWords(ResearchRow row)
            {
                return TechText.Fill("reallife_research_row", "node", TechText.T(row.Node.NameKey), "level", Words(ResearchViews.LevelLine(row)), "state", Words(ResearchViews.StateLine(row, W)));
            }

            private TechRun Pick(int id) => Go(view =>
            {
                view.Pick = ResPick + id.ToString(Inv);
                _resTo = 0;
            });

            // The picked technology: what it is, what the level chosen gives, what it needs, the level and pace, the price and the button.
            private UiFactCardModel NodeCard(ResearchLabView v, string place)
            {
                ResearchCard c = v.Card;
                if (c == null)
                {
                    var none = new TechCard(_runs, TechText.T("reallife_research_card_node"));
                    none.Say(TechText.T("reallife_research_pick"));
                    none.Say(TechText.T("reallife_research_about"));
                    return none.Build();
                }
                var card = new TechCard(_runs, c.NamePairs != null ? TechText.Fill(c.NameKey, c.NamePairs) : TechText.T(c.NameKey));
                card.Heading = false;
                card.Say(TechText.T(c.WhatKey));
                if (c.Effects.Count > 0)
                {
                    card.Section(TechText.Fill("reallife_research_gives", "from", c.From.ToString(Inv), "to", c.To.ToString(Inv)));
                    for (int i = 0; i < c.Effects.Count; i++)
                    {
                        card.Say(Words(c.Effects[i]), Ink(c.Effects[i].Tone));
                    }
                }
                if (c.Needs.Count > 0)
                {
                    card.Section(TechText.T("reallife_research_needs"));
                    for (int i = 0; i < c.Needs.Count; i++)
                    {
                        ResearchNode need = ResearchCatalogue.ById(c.Needs[i].Node);
                        card.Tick(TechText.Fill("reallife_research_need", "node", need != null ? TechText.T(need.NameKey) : "-", "level", c.Needs[i].Level.ToString(Inv)), c.Needs[i].Met);
                    }
                }
                if (c.Node != null && c.From < c.Top)
                {
                    int to = c.To, from = c.From, top = c.Top;
                    card.Step(TechText.T("reallife_research_level"), TechText.Fill("reallife_research_level_to", "level", to.ToString(Inv), "top", top.ToString(Inv)), null, to > from + 1, to < top,
                        Go(view => _resTo = to - 1), Go(view => _resTo = to + 1));
                }
                int pace = c.Quote.Pace;
                string trade = Words(ResearchViews.PaceTrade(pace, W));
                card.Step(TechText.T("reallife_research_pace"), TechText.T(ResearchViews.PaceKey(pace)), trade, true, true,
                    Go(view => _resPace = (pace + ResearchCatalogue.Paces - 1) % ResearchCatalogue.Paces), Go(view => _resPace = (pace + 1) % ResearchCatalogue.Paces));
                card.Row(TechText.T("reallife_research_cost"), Words(c.Cost));
                if (c.Refusal != null)
                {
                    card.Say(Words(c.Refusal), Ink(c.Refusal.Tone));
                }
                bool ok = _d.ResearchConfirm(place, c.Id, c.To, c.Quote.Pace, W, out string title, out string body);
                int id = c.Id, level = c.To, paced = c.Quote.Pace;
                card.Button(TechText.T("reallife_research_button_accept"), UiButtonKind.Primary, UiAction.Alt,
                    ok ? Ask(title ?? string.Empty, body ?? string.Empty, () => _d.ResearchAcceptFrom(place, id, level, paced)) : Do(() => _d.ResearchAcceptFrom(place, id, level, paced)), !ok);
                return card.Build();
            }

            // The rival companies' and startups' labs in the markets the firm sells in: who, how far along its plan and what it is working on.
            private void RivalLabs(List<UiFactCardModel> into, string place, ResearchLabView v)
            {
                var card = new TechCard(_runs, TechText.T("reallife_research_card_rivals"));
                RivalLabRows(card, place, v.Studios);
                into.Add(card.Build());
            }

            // The rows of a rivals' labs card, shared by the lab page and the firm's rivals page.
            private void RivalLabRows(TechCard card, string place, ViewLine studios = null)
            {
                List<ResearchRival> rivals = _d.ResearchRivalsFor(place, W);
                const int most = 8;
                for (int i = 0; i < rivals.Count && i < most; i++)
                {
                    ResearchRival r = rivals[i];
                    card.Who(r.Maker, TechText.Fill("reallife_research_rival_line", "market", r.Market, "working", Words(r.Working)), Words(r.Level));
                }
                if (rivals.Count > most)
                {
                    card.Say(TechText.Fill("reallife_research_rival_more", "count", (rivals.Count - most).ToString(Inv)));
                }
                if (rivals.Count == 0 && studios == null)
                {
                    card.Say(TechText.T("reallife_research_rival_none"));
                }
                if (studios != null)
                {
                    card.Say(Words(studios));   // a game studio's rivals are the rival studios: what their labs add to their releases
                }
                card.Say(TechText.T("reallife_research_rival_about"));
            }
        }
    }
}

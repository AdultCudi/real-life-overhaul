using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// A tech firm's lab in the Tech app's own frame (Tech/Research): a short section on the firm's page and the lab's page, a firm's pick of the Firms tab. The figures and words are
    /// ResearchViews' (the kit's page reads the same), every button the director's, and the selectors are the game's own minus and plus. Drawn on a refresh, nothing per frame.
    /// </summary>
    public sealed partial class TechApp
    {
        private int _labTree, _labNode, _labTo, _labPace;   // the tree shown, the technology picked (0 none), the level it is taken to (0: the next) and the pace, as the player left them

        /// <summary>A short section of the firm's page: what the lab holds and earns, the research share and the way in. Nothing for a firm with no lab.</summary>
        private void WriteLabSection(InfoBox box, FirmPlace firm)
        {
            string place = firm.File.Place;
            ResearchLabView v = _director.ResearchViewFor(place, _labTree, 0, 0, _labPace, _studioWords);
            if (v == null)
            {
                return;
            }
            box.Section("reallife_research_card_lab");
            box.Line(TechText.Fill("reallife_research_summary", "points", TechText.Whole(v.Bank), "day", ResearchViews.Points(v.PerDayMilli)));
            box.Line(Words(v.Standing), Tone(v.Standing.Tone));
            ShareSelector(box, v, place);
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_research_button_open", () => Set(() =>
            {
                _picked = LabRow + place;
                _labNode = 0;
            }));
        }

        // The research share as the game's selector: none, then a tenth of the engineers a step.
        private void ShareSelector(InfoBox box, ResearchLabView v, string place)
        {
            if (!box.HasSelector)
            {
                return;
            }
            box.Selector(ResearchCatalogue.ShareMost + 1, v.Share, i => i == 0 ? TechText.T("reallife_research_share_none")
                : TechText.Fill("reallife_research_share_value", "pct", TechText.Mille(i * ResearchCatalogue.ShareStep)), i => Do(() => _director.SetResearchShare(place, i)));
            box.Note(Words(v.Slower));
        }

        /// <summary>The lab's page: the bank and its income, the review and the desk, the tree and the picked technology with its price and Accept, and the rivals' labs.</summary>
        private void WriteLab(InfoBox box, FirmsFile f, FirmPlace firm, int day)
        {
            Firm m = firm.File;
            string place = m.Place;
            ResearchLabView v = _director.ResearchViewFor(place, _labTree, _labNode, _labTo, _labPace, _studioWords);
            box.Title(TechText.Fill("reallife_research_title", "firm", m.Name));
            box.Subtitle(TechText.FirmName(m.K));
            if (v == null)
            {
                box.Line(TechText.T(_director.ResearchRuns ? "reallife_research_why_nolab" : "reallife_research_why_off"), CellTone.Yellow);
                InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_roles_button_back", () => Set(() => _picked = FirmRow + place));
                return;
            }
            _labTree = v.Tree;
            box.Chip(TechText.Say(v.Standing), Tone(v.Standing.Tone));
            box.Section("reallife_research_card_lab");
            box.Row("reallife_research_figure_bank", TechText.Whole(v.Bank));
            box.Row("reallife_research_figure_day", ResearchViews.Points(v.PerDayMilli));
            box.Row("reallife_research_figure_benches", TechText.Fill("reallife_research_benches", "free", (v.Benches - v.Busy).ToString(), "total", v.Benches.ToString()));
            for (int i = 0; i < v.Income.Count; i++)
            {
                box.Line(Words(v.Income[i]), Tone(v.Income[i].Tone));
            }
            box.Line(Words(v.Work), Tone(v.Work.Tone));   // what the review decided to do with the lab's work
            ShareSelector(box, v, place);
            for (int i = 0; i < v.Running.Count; i++)
            {
                box.MeterWords(Words(v.Running[i]), v.RunningFill[i] / 100f, v.RunningFill[i] + "%", CellTone.Plain);
            }
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_research_show_desk", () => Do(() => _director.ResearchToDesk(place)));

            box.Section("reallife_research_card_tree");
            WriteLabTree(box, v);
            if (v.Card != null)
            {
                WriteLabNode(box, v, v.Card, place);
            }
            else
            {
                box.Note(TechText.T("reallife_research_pick"));
            }

            box.Section("reallife_research_card_rivals");
            List<ResearchRival> rivals = _director.ResearchRivalsFor(place, _studioWords);
            LabRivalLines(box, rivals, v.Studios);
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_roles_button_back", () => Set(() => _picked = FirmRow + place));
            Meta.Guide.Point(box, LabGuide);
        }

        private const string LabGuide = "reallife_meta_title_tech_research";

        // The tree of the kind of product shown: the kinds the firm makes to choose between, and the technologies and the generation as one selector.
        private void WriteLabTree(InfoBox box, ResearchLabView v)
        {
            if (!box.HasSelector)
            {
                return;
            }
            int at = Math.Max(0, v.Trees.IndexOf(v.Tree)), n = v.Trees.Count;
            if (n > 1)
            {
                box.Selector(n, at, i => TechText.T(ResearchCatalogue.TreeKeys[v.Trees[i] - 1]), i => Set(() =>
                {
                    _labTree = v.Trees[i];
                    _labNode = 0;
                    _labTo = 0;
                }));
            }
            int rows = v.Rows.Count + (v.Next != null ? 1 : 0), picked = -1;
            for (int i = 0; i < v.Rows.Count; i++)
            {
                picked = v.Rows[i].Node.Id == _labNode ? i : picked;
            }
            picked = v.Next != null && _labNode == ResearchCatalogue.GenerationId(v.Tree) ? v.Rows.Count : picked;
            string Row(int i) => i < v.Rows.Count ? TechText.Fill("reallife_research_row", "node", TechText.T(v.Rows[i].Node.NameKey), "level", Words(ResearchViews.LevelLine(v.Rows[i])),
                "state", Words(ResearchViews.StateLine(v.Rows[i], _studioWords)))
                : TechText.Fill("reallife_research_generation_row", "tree", TechText.T(ResearchCatalogue.TreeKeys[v.Tree - 1]), "done", v.Next.Level.ToString(), "next", v.NextGeneration.ToString());
            if (picked < 0)
            {
                box.Selector(rows + 1, 0, i => i == 0 ? TechText.T("reallife_research_pick_option") : Row(i - 1), i => Set(() =>
                {
                    _labNode = i == 0 ? 0 : i - 1 < v.Rows.Count ? v.Rows[i - 1].Node.Id : ResearchCatalogue.GenerationId(v.Tree);
                    _labTo = 0;
                }));
            }
            else
            {
                box.Selector(rows, picked, Row, i => Set(() =>
                {
                    _labNode = i < v.Rows.Count ? v.Rows[i].Node.Id : ResearchCatalogue.GenerationId(v.Tree);
                    _labTo = 0;
                }));
            }
        }

        // The picked technology: what it is and gives, what it needs, the level and pace as the game's selectors with their prices, and Accept with the game's question.
        private void WriteLabNode(InfoBox box, ResearchLabView v, ResearchCard c, string place)
        {
            box.Line(TechText.T(c.WhatKey));
            if (c.Effects.Count > 0)
            {
                box.SectionWords(TechText.Fill("reallife_research_gives", "from", c.From.ToString(), "to", c.To.ToString()));
                for (int i = 0; i < c.Effects.Count; i++)
                {
                    box.Line(Words(c.Effects[i]), Tone(c.Effects[i].Tone));
                }
            }
            for (int i = 0; i < c.Needs.Count; i++)
            {
                ResearchNode need = ResearchCatalogue.ById(c.Needs[i].Node);
                box.Check(TechText.Fill("reallife_research_need", "node", need != null ? TechText.T(need.NameKey) : "-", "level", c.Needs[i].Level.ToString()), c.Needs[i].Met);
            }
            int id = c.Id, from = c.From, top = c.Top, pace = c.Quote.Pace;
            if (box.HasSelector && c.Node != null && from < top)
            {
                box.Selector(top - from, c.To - from - 1, i =>
                {
                    ResearchQuote q = _director.ResearchQuoteFor(place, id, from + 1 + i, pace);
                    return TechText.Fill("reallife_research_level_option", "level", (from + 1 + i).ToString(), "money", TechText.Cents(q.Cents * Prices.Level / 1000), "points", TechText.Whole(q.Rp),
                        "days", TechText.Whole(q.Days));
                }, i => Set(() => _labTo = from + 1 + i));
            }
            if (box.HasSelector)
            {
                box.Selector(ResearchCatalogue.Paces, pace,
                    i => TechText.Fill("reallife_research_pace_option", "pace", TechText.T(ResearchViews.PaceKey(i)), "trade", Words(ResearchViews.PaceTrade(i, _studioWords))),
                    i => Set(() => _labPace = i));
            }
            box.Row("reallife_research_cost", Words(c.Cost));
            if (c.Refusal != null)
            {
                box.Line(Words(c.Refusal), Tone(c.Refusal.Tone));
            }
            bool ok = _director.ResearchConfirm(place, id, c.To, pace, _studioWords, out string title, out string body);
            int level = c.To;
            Button accept = InfoBox.Button(box.ButtonRow(), InfoBox.Positive, "reallife_research_button_accept", () =>
                GameConfirm.Show(title ?? string.Empty, body ?? string.Empty, () => Do(() => _director.ResearchAcceptFrom(place, id, level, pace)), null, null, null, true, true));
            if (accept != null)
            {
                accept.interactable = ok;
            }
        }

        // The rival labs of a firm's markets: one line a rival, then what the page is about.
        private void LabRivalLines(InfoBox box, List<ResearchRival> rivals, ViewLine studios = null)
        {
            const int most = 8;
            for (int i = 0; i < rivals.Count && i < most; i++)
            {
                ResearchRival r = rivals[i];
                box.Line(TechText.Fill("reallife_research_rival_row", "maker", r.Maker, "market", r.Market, "level", Words(r.Level), "working", Words(r.Working)));
            }
            if (rivals.Count > most)
            {
                box.Line(TechText.Fill("reallife_research_rival_more", "count", (rivals.Count - most).ToString()));
            }
            if (rivals.Count == 0 && studios == null)
            {
                box.Line(TechText.T("reallife_research_rival_none"));
            }
            if (studios != null)
            {
                box.Line(Words(studios));   // a game studio's rivals are the rival studios: what their labs add to their releases
            }
            box.Note(TechText.T("reallife_research_rival_about"));
        }
    }
}

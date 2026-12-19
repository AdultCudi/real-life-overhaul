using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>A plan (<see cref="PlanResult"/>) as a section of a screen, drawn by the classic Tech app and by the RLO interface alike. Game-free.</summary>
    public static class PlanViews
    {
        private const string P = "reallife_plan_";

        private static ViewLine Line(string key, ViewTone tone, params string[] pairs) => new ViewLine { Key = key, Tone = tone, Pairs = pairs };

        /// <summary>
        /// The section: the mix for every 100 points, each craft against what the team makes now, who could move, the days to the next release, how each focus changes the mix, and the
        /// notes of the kind. <paramref name="kindName"/> and <paramref name="focusName"/> are written by the caller. A game has no focus lines: its parts do not follow a focus.
        /// </summary>
        public static ViewSection Section(PlanResult r, string kindName, string focusName, IStudioFormat fmt, int faults = 0, bool withChoice = false)
        {
            var sec = new ViewSection { TitleKey = P + "sec" };
            bool game = r.Kind == ProductKind.Game;
            if (game)
            {
                sec.Lines.Add(Line(P + "mix_game", ViewTone.Plain, "wanted", fmt.Whole(r.Wanted), "build", fmt.Whole(r.Per100[0]), "design", fmt.Whole(r.Per100[1]),
                    "product", fmt.Whole(r.Per100[2]), "test", fmt.Whole(r.Per100[3])));
                sec.Lines.Add(Line(P + "parts_game", ViewTone.Plain, "design", fmt.Whole(r.Parts[(int)Part.Design]), "tech", fmt.Whole(r.Parts[(int)Part.Tech]),
                    "art", fmt.Whole(r.Parts[(int)Part.Art]), "content", fmt.Whole(r.Parts[(int)Part.Content]), "polish", fmt.Whole(r.Parts[(int)Part.Polish])));
            }
            else
            {
                sec.Lines.Add(Line(P + "mix_service", ViewTone.Plain, "wanted", fmt.Whole(r.Wanted), "kind", kindName, "focus", focusName, "build", fmt.Whole(r.Per100[0]),
                    "design", fmt.Whole(r.Per100[1]), "product", fmt.Whole(r.Per100[2]), "test", fmt.Whole(r.Per100[3])));
            }
            if (withChoice)
            {
                ViewChoice c = new ViewChoice { LabelKey = P + "label_wanted", Act = StudioAct.Want, Picked = PlanRules.StepOf(r.Wanted), Slider = true };
                for (int i = 0; i < PlanRules.Steps.Length; i++)
                {
                    c.Options.Add(fmt.Whole(PlanRules.Steps[i]));
                }
                sec.Choices.Add(c);
            }
            for (int i = 0; i < PlanCraft.Count; i++)
            {
                bool short_ = r.MorePeople[i] > 0;
                string craft = fmt.Text(P + "craft_" + i), who = fmt.Text(P + "who_" + i);
                if (short_)
                {
                    sec.Lines.Add(Line(P + "craft_short", ViewTone.Warn, "craft", craft, "need", fmt.Whole(r.Need[i]), "have", fmt.Whole(r.Have[i]), "people", fmt.Whole(r.HavePeople[i]),
                        "more", fmt.Whole(r.MorePeople[i]), "who", who));
                }
                else
                {
                    sec.Lines.Add(Line(r.SparePeople[i] > 0 ? P + "craft_spare" : P + "craft_met", ViewTone.Plain, "craft", craft, "need", fmt.Whole(r.Need[i]), "have", fmt.Whole(r.Have[i]),
                        "people", fmt.Whole(r.HavePeople[i]), "spare", fmt.Whole(r.SparePeople[i]), "who", who));
                }
            }
            if (r.Move > 0)
            {
                sec.Lines.Add(Line(P + "move", ViewTone.Plain, "move", fmt.Whole(r.Move), "from", fmt.Text(P + "who_" + r.FromCraft), "to", fmt.Text(P + "who_" + r.ToCraft)));
            }
            if (r.DaysNow > 0 || r.DaysWanted > 0)
            {
                sec.Lines.Add(Line(r.DaysNow > 0 ? P + "days" : P + "days_none", ViewTone.Plain, "now", fmt.Whole(r.DaysNow > 0 ? r.DaysNow : 0), "wanted", fmt.Whole(r.Wanted), "after", fmt.Whole(r.DaysWanted),
                    "have", fmt.Whole(r.Have[0] + r.Have[1] + r.Have[2] + r.Have[3])));
            }
            if (!game)
            {
                for (int f = 0; f < (int)Focus.Count; f++)
                {
                    int test = PlanRules.TestersPer100(f, faults, r.Wanted);
                    sec.Lines.Add(Line(P + "focus", f == r.Focus ? ViewTone.Good : ViewTone.Plain, "focus", fmt.Text(P + "focus_" + f), "test", fmt.Whole(test),
                        "fixes", fmt.Mille(FirmsCatalogue.FocusSplit[f][1]), "features", fmt.Mille(FirmsCatalogue.FocusSplit[f][0])));
                }
            }
            sec.Lines.Add(Line(P + "thumb", ViewTone.Plain, "points", fmt.Whole(100), "people", fmt.Whole((100 + FirmsCatalogue.PointsPerDay - 1) / FirmsCatalogue.PointsPerDay),
                "each", fmt.Whole(FirmsCatalogue.PointsPerDay)));
            sec.Lines.Add(Line(game ? P + "note_game" : r.Kind == ProductKind.Model ? P + "note_model" : P + "note_service", ViewTone.Plain));
            return sec;
        }
    }
}

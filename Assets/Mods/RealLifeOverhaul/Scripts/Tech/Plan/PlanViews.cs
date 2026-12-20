using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// A plan (<see cref="PlanResult"/>) as a section of a screen, drawn by the classic Tech app and by the RLO interface alike: the pages give its pace a slider or a stepper and a
    /// typed number (TechApp.Plan, TechLive.Plan), and write its lines as they come. Game-free.
    /// </summary>
    public static class PlanViews
    {
        private const string P = "reallife_plan_";

        /// <summary>The section's title, which is also how a page knows a plan among a screen's sections.</summary>
        public const string TitleKey = P + "sec";

        /// <summary>True for a plan's section: a page draws its choice as the pace's slider with a typed number, before its lines.</summary>
        public static bool Is(ViewSection section) => section != null && section.TitleKey == TitleKey;

        private static ViewLine Line(string key, ViewTone tone, params string[] pairs) => new ViewLine { Key = key, Tone = tone, Pairs = pairs };

        private static string FocusName(int focus, IStudioFormat fmt) => fmt.Text("reallife_tech_focus_" + ((Focus)focus).ToString().ToLowerInvariant());

        /// <summary>
        /// The number a plan is for, as a choice: first as things are (<paramref name="nowKey"/>, <paramref name="wanted"/> 0), then every step. The pages draw it as a slider or a stepper and
        /// let a number be typed, in a box with the words of <paramref name="typeKey"/>. A product's plan and a support company's have it alike.
        /// </summary>
        public static ViewChoice WantChoice(string labelKey, string nowKey, string typeKey, long wanted, IStudioFormat fmt)
        {
            var c = new ViewChoice { LabelKey = labelKey, TypeKey = typeKey, Act = StudioAct.Want, Picked = wanted <= 0 ? 0 : PlanRules.ChoiceOf((int)wanted), Slider = true };
            c.Options.Add(fmt.Text(nowKey));
            for (int i = 0; i < PlanRules.Steps.Length; i++)
            {
                c.Options.Add(fmt.Whole(PlanRules.Steps[i]));
            }
            if (wanted > 0 && PlanRules.WantAt(c.Picked) != wanted)
            {
                c.Options[c.Picked] = fmt.Whole(wanted);   // a typed number between two steps: its choice shows the figure kept, not the step it stands nearest
            }
            return c;
        }

        /// <summary>The most things (lines and choices) a studio's plan holds: a section of a studio screen holds no more, and a plan is one section.</summary>
        public const int StudioMost = 8;

        /// <summary>
        /// The section: the mix for every 100 points, the pace the figures are for, each craft against what the team makes now with the people to take on, which roles count as which
        /// craft, who could move, the days to the next release, what each focus does to the testers and the days, and the notes of the kind. <paramref name="kindName"/> is written by the
        /// caller. A studio's game has no focus lines (a firm's focus does not reach a studio's build), and its plan is held to <see cref="StudioMost"/> things: the two splits in
        /// one line, the pace's choice, the four crafts, the days and the note. What it leaves out the craft lines and the page's own sections say.
        /// </summary>
        public static ViewSection Section(PlanResult r, string kindName, IStudioFormat fmt, bool withChoice)
        {
            var sec = new ViewSection { TitleKey = TitleKey };
            long haveAll = r.Have[0] + r.Have[1] + r.Have[2] + r.Have[3];
            if (r.Studio)
            {
                sec.Lines.Add(Line(P + "mix_game", ViewTone.Plain, "build", fmt.Whole(r.Per100[0]), "design", fmt.Whole(r.Per100[1]), "product", fmt.Whole(r.Per100[2]),
                    "test", fmt.Whole(r.Per100[3]), "part_design", fmt.Whole(r.Parts[(int)Part.Design]), "part_tech", fmt.Whole(r.Parts[(int)Part.Tech]),
                    "part_art", fmt.Whole(r.Parts[(int)Part.Art]), "part_content", fmt.Whole(r.Parts[(int)Part.Content]), "part_polish", fmt.Whole(r.Parts[(int)Part.Polish])));
            }
            else
            {
                sec.Lines.Add(Line(P + "mix_service", ViewTone.Plain, "kind", kindName, "focus", FocusName(r.Focus, fmt), "build", fmt.Whole(r.Per100[0]), "design", fmt.Whole(r.Per100[1]),
                    "product", fmt.Whole(r.Per100[2]), "test", fmt.Whole(r.Per100[3])));
                sec.Lines.Add(Line(!r.AsTeam ? P + "for_wanted" : haveAll > 0 ? P + "for_team" : P + "for_hundred", ViewTone.Plain, "wanted", fmt.Whole(r.Wanted)));
            }
            if (withChoice)
            {
                sec.Choices.Add(WantChoice(P + "label_wanted", P + "want_team", P + "type_placeholder", r.AsTeam ? 0 : r.Wanted, fmt));
            }
            for (int i = 0; i < PlanCraft.Count; i++)
            {
                string key = r.MorePeople[i] > 0 ? P + "craft_short" : r.SparePeople[i] > 0 ? P + "craft_spare" : P + "craft_met";
                sec.Lines.Add(Line(key, r.MorePeople[i] > 0 ? ViewTone.Warn : ViewTone.Plain, "craft", fmt.Text(P + "craft_" + i), "need", fmt.Whole(r.Need[i]),
                    "have", fmt.Whole(r.Have[i]), "people", fmt.Whole(r.HavePeople[i]), "who", fmt.Text(P + "who_" + i), "more", fmt.Whole(r.MorePeople[i]),
                    "spare", fmt.Whole(r.SparePeople[i])));
            }
            if (!r.Studio)
            {
                sec.Lines.Add(Line("reallife_studio_build_groups", ViewTone.Plain));   // which roles count as engineers, designers, product people and testers: the studio's own line
            }
            if (r.Move > 0 && !r.Studio)
            {
                sec.Lines.Add(Line(P + "move", ViewTone.Plain, "move", fmt.Whole(r.Move), "from", fmt.Text(P + "who_" + r.FromCraft), "to", fmt.Text(P + "who_" + r.ToCraft)));
            }
            if (r.DaysNow > 0 || r.DaysWanted > 0)
            {
                string days = (r.Studio ? P + "days_game" : P + "days") + (r.DaysNow > 0 ? string.Empty : "_none");
                sec.Lines.Add(Line(days, ViewTone.Plain, "reach", fmt.Whole(r.Reach), "now", fmt.Whole(r.DaysNow), "wanted", fmt.Whole(r.Wanted), "after", fmt.Whole(r.DaysWanted)));
            }
            for (int f = 0; f < (int)Focus.Count && !r.Studio; f++)
            {
                int[] split = FirmsCatalogue.FocusSplit[f];
                sec.Lines.Add(Line(r.FocusDays[f] > 0 ? P + "focus_days" : P + "focus", f == r.Focus ? ViewTone.Good : ViewTone.Plain, "focus", FocusName(f, fmt),
                    "features", fmt.Mille(split[0]), "fixes", fmt.Mille(split[1]), "debt", fmt.Mille(split[2]), "test", fmt.Whole(r.FocusTest[f]), "days", fmt.Whole(r.FocusDays[f])));
            }
            int each = FirmsCatalogue.PointsPerDay;
            if (!r.Studio)
            {
                sec.Lines.Add(Line(P + "thumb", ViewTone.Plain, "points", fmt.Whole(PlanRules.Hundred), "people", fmt.Whole((PlanRules.Hundred + each - 1) / each), "each", fmt.Whole(each)));
            }
            sec.Lines.Add(Line(r.Studio ? P + "note_game" : r.Kind == ProductKind.Model ? P + "note_model" : P + "note_service", ViewTone.Plain));
            return sec;
        }
    }
}

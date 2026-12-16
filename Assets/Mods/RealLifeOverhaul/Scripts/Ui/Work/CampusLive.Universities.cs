using System;
using System.Collections.Generic;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Universities;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// Campus on the kit, the Universities tab (Scripts/Universities): the player's academies and the city's five other universities, each a row with its students against
    /// its places, its results, its accreditation and its place in the league, and in the detail what a charter asks of an academy that is not yet a university, or a
    /// university's figures, its year and its levers (the fee, the places and the scholarships), each button the director's own step; a league university's detail has
    /// its figures and who runs it and nothing to press. Nothing here is a start: the charter, the term board and graduation day are held at the
    /// academy's desk, and the one button that opens anything sets the way there. Nothing a frame: written when the page is asked for.
    /// </summary>
    public sealed partial class CampusLive
    {
        private const int UniLeagueId = 1000;   // a league university's row id: this and its number (the player's academies are 0 and up)
        private const int UniFeeUp = 113, UniFeeDown = 114, UniPlacesUp = 115, UniPlacesDown = 116, UniScholarUp = 117, UniScholarDown = 118, UniGo = 119;

        private readonly List<UniAcademy> _uniAcademies = new List<UniAcademy>(4);
        private readonly List<UniFile> _uniFiles = new List<UniFile>(4);
        private readonly List<string> _uniPlaces = new List<string>(4);   // the places of the rows the page was built with: a press means the row the player saw

        // The reason the universities do not run, in the player's words with the English beside it.
        private static string UniWhy(UtilitiesWords w, string key)
        {
            switch (key)
            {
                case "reallife_university_why_careers": return w.T(key, "Private universities need Studying and the family, tutoring and academies option. Switch both on.");
                case "reallife_university_why_living": return w.T(key, "Private universities need Living population. Switch it on in the options.");
                case "reallife_university_why_desks": return w.T(key, "Private universities need Desk sessions. Switch them on in the options.");
                case "reallife_university_why_unread": return w.T(key, "This save's universities line cannot be read, so the universities are kept as they are and do nothing.");
                case "reallife_university_why_broken": return w.T(key, "The universities hit a fault and are switched off until the game is started again. Nothing of yours is lost.");
                case "reallife_university_why_starting": return w.T(key, "The universities are starting up. Try again in a moment.");
                default: return w.T("reallife_university_why_off", "Private universities are off. Switch them on in the options.");
            }
        }

        private static UiRole UniTone(int verdict)
        {
            return verdict == (int)UniAccreditation.Full ? UiRole.Ok : verdict == (int)UniAccreditation.Probation ? UiRole.Danger : UiRole.Warn;
        }

        private static string UniVerdict(UtilitiesWords w, int verdict)
        {
            switch ((UniAccreditation)verdict)
            {
                case UniAccreditation.Full: return w.T("reallife_university_accreditation_1", "Fully accredited");
                case UniAccreditation.Provisional: return w.T("reallife_university_accreditation_2", "Provisionally accredited");
                case UniAccreditation.Probation: return w.T("reallife_university_accreditation_3", "On probation");
                default: return w.T("reallife_university_accreditation_0", "Not judged yet");
            }
        }

        private static string UniFocus(UtilitiesWords w, int focus)
        {
            return focus == (int)RealLifeOverhaul.Universities.UniFocus.Research ? w.T("reallife_university_focus_research", "Research")
                : focus == (int)RealLifeOverhaul.Universities.UniFocus.Careers ? w.T("reallife_university_focus_careers", "Careers college") : w.T("reallife_university_focus_teaching", "Teaching");
        }

        private static string UniMarking(UtilitiesWords w, int marking)
        {
            return marking == (int)RealLifeOverhaul.Universities.UniMarking.Strict ? w.T("reallife_university_marking_strict", "Strict")
                : marking == (int)RealLifeOverhaul.Universities.UniMarking.Generous ? w.T("reallife_university_marking_generous", "Generous") : w.T("reallife_university_marking_fair", "Fair");
        }

        // The player's academies as a market (Scripts/Universities): students against places, results, the council's verdict; the detail runs one.
        private WorkTab Universities(CareersDirector d)
        {
            UtilitiesWords w = W;
            var t = new WorkTab { Shape = WorkShape.Table, EmptyTitle = w.T("reallife_university_box_title", "Universities"),
                EmptyBody = w.T("reallife_university_box_none", "You have no academy yet. Start an Academy in BizMan, fit it out with computers and chairs, hire staff and let it open for a while.") };
            t.Columns = new[] { WorkBuilder.Col(w.T("reallife_university_col_university", "University"), UiCellKind.Tile),
                WorkBuilder.Col(w.T("reallife_university_col_district", "District"), UiCellKind.Text, 160),
                WorkBuilder.Col(w.T("reallife_university_col_students", "Students"), UiCellKind.Text, 120), WorkBuilder.Col(w.T("reallife_university_col_results", "Results"), UiCellKind.Meter, 160),
                WorkBuilder.Col(w.T("reallife_university_col_accreditation", "Accreditation"), UiCellKind.Chip, 200),
                WorkBuilder.Col(w.T("reallife_university_col_rank", "Rank"), UiCellKind.Text, 100) };
            string why = UniversityDirector.WhyNot();
            _uniPlaces.Clear();
            if (why != null)
            {
                t.EmptyBody = UniWhy(w, why);
                return t;
            }
            UniversityDirector.Listed(_uniAcademies, _uniFiles);
            for (int i = 0; i < _uniAcademies.Count; i++)
            {
                _uniPlaces.Add(_uniAcademies[i].Place);
            }
            UniState state = UniversityDirector.State;
            if (_uniAcademies.Count == 0)
            {
                // the league's rows are always there, so the empty body never shows: the way to start one is said under the table
                t.NoteLead = w.T("reallife_university_sec_charter", "What a charter asks");
                t.NoteText = t.EmptyBody;
            }
            int students = 0, places = 0, best = -1, bestRank = 0, bestOf = 0;
            for (int i = 0; i < _uniAcademies.Count; i++)
            {
                UniAcademy a = _uniAcademies[i];
                UniFile f = _uniFiles[i];
                string district = UniversityGame.District(a.District);
                var row = new WorkRow { Id = i, Icon = UiIcon.Cap, Name = a.Name, HeadSub = district, Title = a.Name };
                if (f == null)
                {
                    string not = w.T("reallife_university_not_chartered", "Not yet chartered");
                    row.Sub = not;
                    row.Status = not;
                    row.Tone = UiRole.Warn;
                    row.Chip = not;
                    row.ChipTone = UiRole.Warn;
                    row.Cells = new[] { null, district, "-", WorkBuilder.NotYet(w), not, "-" };
                    row.Values = new[] { 0, 0, 0, 0, 0, 99 };
                    UniCharter(w, row, a);
                }
                else
                {
                    string verdict = UniVerdict(w, f.Accreditation);
                    UiRole tone = UniTone(f.Accreditation);
                    int open = UniversityRules.PlacesOpen(f);
                    string seats = f.Students.ToString(Inv) + " / " + open.ToString(Inv);
                    row.Sub = UniFocus(w, f.Focus);
                    row.Status = verdict;
                    row.Tone = tone;
                    row.Chip = verdict;
                    row.ChipTone = tone;
                    int rank = UniversityRules.RankOf(state, f, out int rivals);
                    row.Cells = new[] { null, district, seats, f.Results >= 0 ? f.Results.ToString(Inv) + "%" : WorkBuilder.NotYet(w), verdict, rank > 0 ? UniversityText.Rank(rank, rivals) : "-" };
                    row.Values = new[] { 0, 0, 0, Math.Max(0, f.Results), 0, rank > 0 ? rank : 99 };
                    if (rank > 0 && (bestRank == 0 || rank < bestRank))
                    {
                        bestRank = rank;
                        bestOf = rivals;
                    }
                    UniRunning(w, row, a, f, i);
                    students += f.Students;
                    places += open;
                    best = Math.Max(best, f.Results);
                }
                t.Rows.Add(row);
            }
            t.Stats.Add(new KeyValuePair<string, string>(w.T("reallife_university_stat_students", "Students in all"), students.ToString("N0", Inv)));
            t.Stats.Add(new KeyValuePair<string, string>(w.T("reallife_university_stat_places", "Places open"), places.ToString("N0", Inv)));
            t.Stats.Add(new KeyValuePair<string, string>(w.T("reallife_university_stat_best", "Best results"), best >= 0 ? best.ToString(Inv) + "%" : WorkBuilder.NotYet(w)));
            t.Stats.Add(new KeyValuePair<string, string>(w.T("reallife_university_stat_rank", "Best place in the league"),
                bestRank > 0 ? UniversityText.Rank(bestRank, bestOf) : WorkBuilder.NotYet(w)));
            for (int i = 0; state != null && state.League != null && i < UniversityLeague.Count; i++)
            {
                t.Rows.Add(UniLeagueRow(w, state, i));
            }
            return t;
        }

        // One of the city's own universities as a row: its figures, who runs it and its place; it is not the player's, so there is nothing to press.
        private static WorkRow UniLeagueRow(UtilitiesWords w, UniState state, int id)
        {
            UniFile f = state.League[id];
            string name = UniversityText.LeagueName(id), district = UniversityGame.District(UniversityLeague.Def(id).District), owner = UniversityText.RunBy(f);
            var row = new WorkRow { Id = UniLeagueId + id, Icon = UiIcon.Cap, Name = name, HeadSub = district, Title = name, Sub = owner };
            if (!f.Active)
            {
                string closed = w.T(f.Year > 0 ? "reallife_university_withdrawn" : "reallife_university_not_open", f.Year > 0 ? "Charter withdrawn" : "Not yet open");
                row.Status = closed;
                row.Tone = UiRole.Warn;
                row.Chip = closed;
                row.ChipTone = UiRole.Warn;
                row.Cells = new[] { null, district, "-", WorkBuilder.NotYet(w), closed, "-" };
                row.Values = new[] { 0, 0, 0, 0, 0, 99 };
                row.Sections.Add(new WorkSection { Part = WorkPart.Note, NoteIcon = UiIcon.Warning, Lead = name, Text = f.Year > 0
                    ? w.F("reallife_university_league_withdrawn", "The council withdrew this university's charter. {owner} may charter it again in year {year}.", "owner", owner,
                        "year", (f.Year + UniversityLeague.RefoundYears).ToString(Inv))
                    : w.F("reallife_university_league_later", "{owner} plans to charter a university here once the city's students fill most of the league's places, from year {year} on.",
                        "owner", owner, "year", UniversityLeague.FoundYear(id).ToString(Inv)) });
                return row;
            }
            string verdict = UniVerdict(w, f.Accreditation);
            UiRole tone = UniTone(f.Accreditation);
            int open = UniversityRules.PlacesOpen(f);
            int rank = UniversityRules.RankOf(state, f, out int rivals);
            row.Status = verdict;
            row.Tone = tone;
            row.Chip = verdict;
            row.ChipTone = tone;
            row.Cells = new[] { null, district, f.Students.ToString(Inv) + " / " + open.ToString(Inv), f.Results >= 0 ? f.Results.ToString(Inv) + "%" : WorkBuilder.NotYet(w), verdict,
                rank > 0 ? UniversityText.Rank(rank, rivals) : "-" };
            row.Values = new[] { 0, 0, 0, Math.Max(0, f.Results), 0, rank > 0 ? rank : 99 };
            row.Figures.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_students", "Students"), f.Students.ToString(Inv) + " / " + open.ToString(Inv)));
            row.Figures.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_results", "Good degrees"), f.Results >= 0 ? f.Results.ToString(Inv) + "%" : WorkBuilder.NotYet(w)));
            row.Figures.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_fee", "A student's day"), CareersText.Money(UniversityGame.Today(f.Fee))));
            row.Figures.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_rank", "League place"), rank > 0 ? UniversityText.Rank(rank, rivals) : "-"));
            var facts = new WorkSection { Part = WorkPart.Pairs, Title = w.T("reallife_university_sec_figures", "The university") };
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_runby", "Run by"), owner));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_focus", "Focus"), UniFocus(w, f.Focus)));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_waiting", "Turned away"), f.Waiting.ToString(Inv)));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_scholar", "Scholarships"), f.Scholar.ToString(Inv) + "%"));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_marking", "Marking"), UniMarking(w, f.Marking)));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_staff", "Staff"), f.Staff.ToString(Inv)));
            row.Sections.Add(facts);
            var marks = new WorkSection { Part = WorkPart.Bars, Title = w.T("reallife_university_sec_staff", "Staff and dean") };
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_university_row_teaching", "Teaching"), Value = UniversityRules.Teaching(f) });
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_university_row_skill", "Their skill"), Value = f.Skill });
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_university_row_name", "Name"), Value = Math.Max(0, Math.Min(100, f.Name / 10)) });
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_work_places_filled", "Places filled"), Value = open > 0 ? Math.Min(100, f.Students * 100 / open) : 0 });
            row.Sections.Add(marks);
            if (f.Audit > 0 && f.Audit == f.Year)
            {
                row.Sections.Add(new WorkSection { Part = WorkPart.Note, NoteIcon = UiIcon.Warning, Lead = name,
                    Text = w.T("reallife_university_line_audit_league", "The council's auditors found this year's results inflated.") });
            }
            row.Sentence = w.F("reallife_university_league_about", "One of the city's own universities, run by {owner} by the rules yours follows: it draws students by its name, "
                + "fee and scholarships, is marked and judged on results day, and sets its fee and places each week by its waiting list.", "owner", owner);
            return row;
        }

        // An academy not yet a university: each term of the charter met or not, and the way to its desk, where the charter is given.
        private static void UniCharter(UtilitiesWords w, WorkRow row, UniAcademy a)
        {
            CharterAsk ask = UniversityDirector.AskOf(a);
            var terms = new WorkSection { Part = WorkPart.Checks, Title = w.T("reallife_university_sec_charter", "What a charter asks") };
            terms.Checks.Add(new WorkNeed { Words = w.F("reallife_university_need_open", "Open for {have} days of the {need} it asks.", "have", Math.Max(0, ask.DaysOpen).ToString(Inv),
                "need", UniversityRules.CharterDays.ToString(Inv)), Met = ask.DaysOpen >= UniversityRules.CharterDays });
            terms.Checks.Add(new WorkNeed { Words = w.F("reallife_university_need_staff", "{have} staff of the {need} it asks.", "have", ask.Staff.ToString(Inv),
                "need", UniversityRules.CharterStaff.ToString(Inv)), Met = ask.Staff >= UniversityRules.CharterStaff });
            terms.Checks.Add(new WorkNeed { Words = w.F("reallife_university_need_desks", "{need} computer workstations with chairs, counted at the owner's desk.", "need",
                UniversityRules.CharterDesks.ToString(Inv)), Pending = true });
            terms.Checks.Add(new WorkNeed { Words = w.T("reallife_university_need_degree", "A bachelor's degree or better, held by you."), Met = ask.Degree });
            terms.Checks.Add(new WorkNeed { Words = w.F("reallife_university_need_cash", "The charter fee, {fee}, in hand.", "fee", CareersText.Money(ask.Fee)), Met = ask.Cash >= ask.Fee });
            row.Sections.Add(terms);
            row.Sentence = w.T("reallife_university_line_desk", "The charter, the term board and graduation day are held at the owner's desk in the academy.");
            row.Acts.Add(new WorkAct { Kind = UniGo, Arg = row.Id, Label = w.T("reallife_university_button_go", "Go to the desk"), Style = UiButtonKind.Primary, Icon = UiIcon.Locate, Opens = true });
        }

        // A university: its figures, its staff, its year and the levers.
        private void UniRunning(UtilitiesWords w, WorkRow row, UniAcademy a, UniFile f, int index)
        {
            int open = UniversityRules.PlacesOpen(f);
            UniversityRules.Takings(f, out long fees, out long grants);
            row.Figures.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_students", "Students"), f.Students.ToString(Inv) + " / " + open.ToString(Inv)));
            row.Figures.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_results", "Good degrees"), f.Results >= 0 ? f.Results.ToString(Inv) + "%" : WorkBuilder.NotYet(w)));
            row.Figures.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_fee", "A student's day"), CareersText.Money(UniversityGame.Today(f.Fee))));
            row.Figures.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_day", "Takings a day"), CareersText.Money(UniversityGame.Today(fees + grants))));
            var run = new WorkSection { Part = WorkPart.Rows, Title = w.T("reallife_university_sec_running", "Running it") };
            UniLevers(w, run, f, index);
            row.Sections.Add(run);
            var facts = new WorkSection { Part = WorkPart.Pairs, Title = w.T("reallife_university_sec_figures", "The university") };
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_focus", "Focus"), UniFocus(w, f.Focus)));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_offered", "Places offered"), f.Places.ToString(Inv)));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_waiting", "Turned away"), f.Waiting.ToString(Inv)));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_scholar", "Scholarships"), f.Scholar.ToString(Inv) + "%"));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_marking", "Marking"), UniMarking(w, f.Marking)));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_staff", "Staff"), f.Staff.ToString(Inv)));
            row.Sections.Add(facts);
            var marks = new WorkSection { Part = WorkPart.Bars, Title = w.T("reallife_university_sec_staff", "Staff and dean") };
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_university_row_teaching", "Teaching"), Value = UniversityRules.Teaching(f) });
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_university_row_skill", "Their skill"), Value = f.Skill });
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_university_row_dean", "Dean's teaching"), Value = f.Head });
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_university_row_name", "Name"), Value = Math.Max(0, Math.Min(100, f.Name / 10)) });
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_work_places_filled", "Places filled"), Value = open > 0 ? Math.Min(100, f.Students * 100 / open) : 0 });
            row.Sections.Add(marks);
            int day = UniversityGame.Day, year = UniversityGame.Year;
            var yearly = new WorkSection { Part = WorkPart.Pairs, Title = w.T("reallife_university_sec_year", "This year") };
            if (f.Results >= 0)
            {
                yearly.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_standing", "Last results day moved"), UniversityText.Move(UniversityRules.StandingOf(f))));
            }
            bool due = UniversityRules.BoardDue(f, day, year);
            yearly.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_row_board", "Term board"),
                due ? w.T("reallife_university_board_due", "Due at the desk") : w.T("reallife_university_board_held", "Held this term")));
            if (UniversityRules.GraduationOpen(f, day))
            {
                yearly.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_university_grad_title", "Graduation day"),
                    w.F("reallife_university_graduation_open", "Graduation day can be held at the desk until day {day}.", "day", (f.ResultsOn + UniversityRules.GraduationDays - 1).ToString(Inv))));
            }
            row.Sections.Add(yearly);
            if (f.Audit > 0 && f.Audit == f.Year)
            {
                row.Sections.Add(new WorkSection { Part = WorkPart.Note, NoteIcon = UiIcon.Warning, Lead = w.T("reallife_university_grad_title", "Graduation day"),
                    Text = w.T("reallife_university_line_audit", "This year's results were found out as inflated by the council's auditors.") });
            }
            row.Sentence = w.F("reallife_university_line_places", "You offer {offered} places and your focus makes that {open}. No more than {per} students go to a member of staff: "
                + "{staff} staff teach up to {cap}.", "offered", f.Places.ToString(Inv), "open", open.ToString(Inv), "per", UniversityRules.PlacesPerStaff.ToString(Inv),
                "staff", f.Staff.ToString(Inv), "cap", UniversityRules.StaffCap(f).ToString(Inv));
            row.Hint = w.T("reallife_university_line_desk", "The charter, the term board and graduation day are held at the owner's desk in the academy.");
            row.Acts.Add(new WorkAct { Kind = UniGo, Arg = index, Label = w.T("reallife_university_button_go", "Go to the desk"), Style = UiButtonKind.Primary, Icon = UiIcon.Locate, Opens = true });
        }

        // The three levers, each the figure it stands at between its minus and plus, greyed where a step would change nothing (the end of its range, the staff holding the places).
        private static void UniLevers(UtilitiesWords w, WorkSection run, UniFile f, int index)
        {
            run.Rows.Add(CampusBands.Lever(w.T("reallife_university_row_fee", "A student's day"), CareersText.Money(UniversityGame.Today(f.Fee)),
                UniStep(f, UniLever.Fee, -1, UniFeeDown, index, w.T("reallife_university_button_fee_down", "Lower the fee")),
                UniStep(f, UniLever.Fee, +1, UniFeeUp, index, w.T("reallife_university_button_fee_up", "Raise the fee"))));
            run.Rows.Add(CampusBands.Lever(w.T("reallife_university_row_offered", "Places offered"), f.Places.ToString(Inv),
                UniStep(f, UniLever.Places, -1, UniPlacesDown, index, w.T("reallife_university_button_places_down", "Offer fewer places")),
                UniStep(f, UniLever.Places, +1, UniPlacesUp, index, w.T("reallife_university_button_places_up", "Offer more places"))));
            run.Rows.Add(CampusBands.Lever(w.T("reallife_university_row_scholar", "Scholarships"), f.Scholar.ToString(Inv) + "%",
                UniStep(f, UniLever.Scholar, -1, UniScholarDown, index, w.T("reallife_university_button_scholar_down", "Fewer scholarships")),
                UniStep(f, UniLever.Scholar, +1, UniScholarUp, index, w.T("reallife_university_button_scholar_up", "More scholarships"))));
        }

        private static WorkAct UniStep(UniFile f, UniLever lever, int way, int kind, int index, string label)
        {
            UniStop stop = UniversityRules.StopOf(f, lever, way);
            return new WorkAct { Kind = kind, Arg = index, Label = label, Icon = way > 0 ? UiIcon.Plus : UiIcon.Minus, Why = stop == UniStop.None ? null : UniversityDirector.StopKey(lever, stop) };
        }

        // A press on this tab: the director's own step for the academy at that row, or the way to its desk. Returns false for a kind that is not this tab's.
        private bool UniDo(WorkDo act, out string why)
        {
            why = null;
            string place = act.Arg >= 0 && act.Arg < _uniPlaces.Count ? _uniPlaces[act.Arg] : null;   // the row the page showed, not the list as it is by now
            if (place == null)
            {
                why = "reallife_university_why_no_academy";
                return act.Kind >= UniFeeUp && act.Kind <= UniGo;
            }
            switch (act.Kind)
            {
                case UniFeeUp: why = UniversityDirector.Fee(place, +1); return true;
                case UniFeeDown: why = UniversityDirector.Fee(place, -1); return true;
                case UniPlacesUp: why = UniversityDirector.Places(place, +1); return true;
                case UniPlacesDown: why = UniversityDirector.Places(place, -1); return true;
                case UniScholarUp: why = UniversityDirector.Scholar(place, +1); return true;
                case UniScholarDown: why = UniversityDirector.Scholar(place, -1); return true;
                case UniGo: why = UniversityDirector.Go(place); return true;
                default: return false;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// The Campus app's Universities tab on the old interface (the app is Careers'; it asks this page through CareersBridges.UniversityTab): the player's
    /// academies and the city's five other universities, each a row, and the box with the row picked. An academy not yet chartered shows the terms of a charter,
    /// met or not; a university of the player's shows its figures, its year and the levers (the fee, the places, the scholarships); one of the league's shows
    /// its figures and who runs it. Nothing is started here: the charter, the term board and graduation day are held at
    /// the academy's own desk, and the button only sets the way there. Written only when the app opens or changes, in the game's own frame and box (GameUi).
    /// </summary>
    public static class UniversityPage
    {
        public const string RowPrefix = "uni:";
        public const string LeaguePrefix = "lg:";
        private const string Guide = "reallife_meta_title_universities";
        private static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
        private static readonly List<UniAcademy> Academies = new List<UniAcademy>(4);
        private static readonly List<UniFile> Files = new List<UniFile>(4);

        /// <summary>Universities: 0 university, 1 district, 2 run by, 3 fee, 4 students, 5 results, 6 accreditation, 7 rank.</summary>
        public static readonly TableSpec Columns = new TableSpec("Campus", "Universities")
            .Column(UniversityText.ColUniversity, 330f, TableSort.Text, flexible: true)
            .Column(UniversityText.ColDistrict, 230f, TableSort.Text)
            .Column(UniversityText.ColRunBy, 250f, TableSort.Text)
            .Column(UniversityText.ColFee, 150f, TableSort.Money)
            .Column(UniversityText.ColStudents, 200f, TableSort.Number)
            .Column(UniversityText.ColResults, 150f, TableSort.Number)
            .Column(UniversityText.ColAccreditation, 280f, TableSort.Text)
            .Column(UniversityText.ColRank, 130f, TableSort.Number, right: true)
            .Filter("reallife_tab_all_kinds", new[] { UniversityText.KindYours, UniversityText.KindCity })
            .Empty(UniversityText.Empty);

        private static readonly TableSpec Off = new TableSpec("Campus", "UniversitiesOff").Column(UniversityText.ColUniversity, 600f, TableSort.None, flexible: true);

        /// <summary>
        /// The tab written: its rows through <paramref name="row"/>, its box for the row picked; a press goes through <paramref name="act"/>, which says why not
        /// and writes the app again.
        /// </summary>
        public static TableSpec Write(InfoBox box, Func<string, TableRow> row, string picked, Action<Func<string>> act)
        {
            string why = UniversityDirector.WhyNot();
            UniState s = UniversityDirector.State;
            if (why != null || s == null)
            {
                box.Title(UniversityText.T(UniversityText.BoxTitle));
                box.Line(UniversityText.T(why ?? UniversityText.WhyStarting), CellTone.Yellow);
                Meta.Guide.Point(box, Guide);
                return Off;
            }
            UniversityDirector.Listed(Academies, Files);
            int chosen = -1;
            for (int i = 0; i < Academies.Count; i++)
            {
                UniAcademy a = Academies[i];
                UniFile f = Files[i];
                TableRow t = row(RowPrefix + i.ToString(Plain));
                t.Set(0, a.Name, f != null ? TableRow.Green : TableRow.Plain);
                t.Set(1, UniversityGame.District(a.District));
                if (f != null)
                {
                    int fee = UniversityGame.Today(f.Fee);
                    t.Set(2, UniversityText.T(UniversityText.RunYou));
                    t.Set(3, UniversityText.Money(fee), fee);
                    t.Set(4, f.Students.ToString(Plain) + " / " + UniversityRules.PlacesOpen(f).ToString(Plain), f.Students);
                    t.Set(5, f.Results >= 0 ? f.Results.ToString(Plain) + "%" : "-", f.Results);
                    t.Set(6, UniversityText.Accreditation(f.Accreditation), Tone(f.Accreditation));
                    RankCell(t, s, f);
                }
                else
                {
                    t.Set(2, UniversityText.T(UniversityText.RunYou));
                    t.Set(3, "-", 0);
                    t.Set(4, "-", 0);
                    t.Set(5, "-", -1);
                    t.Set(6, UniversityText.T("reallife_university_not_chartered"), TableRow.Yellow);
                    t.Set(7, "-", 99);
                }
                t.Kind = 0;
                t.Kind2 = -1;
                if (picked == RowPrefix + i.ToString(Plain))
                {
                    chosen = i;
                }
            }
            int league = -1;
            for (int i = 0; s.League != null && i < UniversityLeague.Count; i++)
            {
                UniFile f = s.League[i];
                TableRow t = row(LeaguePrefix + i.ToString(Plain));
                t.Set(0, UniversityText.LeagueName(i));
                t.Set(1, UniversityGame.District(UniversityLeague.Def(i).District));
                t.Set(2, UniversityText.RunBy(f));
                if (f.Active)
                {
                    int fee = UniversityGame.Today(f.Fee);
                    t.Set(3, UniversityText.Money(fee), fee);
                    t.Set(4, f.Students.ToString(Plain) + " / " + UniversityRules.PlacesOpen(f).ToString(Plain), f.Students);
                    t.Set(5, f.Results >= 0 ? f.Results.ToString(Plain) + "%" : "-", f.Results);
                    t.Set(6, UniversityText.Accreditation(f.Accreditation), Tone(f.Accreditation));
                    RankCell(t, s, f);
                }
                else
                {
                    t.Set(3, "-", 0);
                    t.Set(4, "-", 0);
                    t.Set(5, "-", -1);
                    t.Set(6, UniversityText.T(Closed(f)), TableRow.Yellow);
                    t.Set(7, "-", 99);
                }
                t.Kind = 1;
                t.Kind2 = -1;
                if (picked == LeaguePrefix + i.ToString(Plain))
                {
                    league = i;
                }
            }
            if (league >= 0)
            {
                LeagueBox(box, s, league);
            }
            else if (chosen < 0)
            {
                Overview(box);
            }
            else
            {
                University(box, s, Academies[chosen], Files[chosen], act);
            }
            return Columns;
        }

        // The words of a league university with no charter: not yet open (its trust founds it later) or withdrawn by the council.
        private static string Closed(UniFile f) => f.Year > 0 ? UniversityText.Withdrawn : UniversityText.NotOpen;

        // The last cell: its place in the league ("2 of 5"), a dash with no results yet.
        private static void RankCell(TableRow t, UniState s, UniFile f)
        {
            int rank = UniversityRules.RankOf(s, f, out int count);
            if (rank > 0)
            {
                t.Set(7, UniversityText.Rank(rank, count), rank);
            }
            else
            {
                t.Set(7, "-", 99);
            }
        }

        private static CellTone Tone(int verdict)
        {
            switch ((UniAccreditation)verdict)
            {
                case UniAccreditation.Full:
                    return CellTone.Green;
                case UniAccreditation.Provisional:
                    return CellTone.Yellow;
                case UniAccreditation.Probation:
                    return CellTone.Red;
                default:
                    return CellTone.Plain;
            }
        }

        // Nothing picked: what the tab is and how to found a university.
        private static void Overview(InfoBox box)
        {
            box.Title(UniversityText.T(UniversityText.BoxTitle));
            box.Note(UniversityText.T(UniversityText.BoxAbout));
            if (Academies.Count == 0)
            {
                box.Line(UniversityText.T(UniversityText.BoxNone), CellTone.Yellow);
            }
            Meta.Guide.Point(box, Guide);
        }

        // An academy picked: the terms of its charter, or its figures and its running.
        private static void University(InfoBox box, UniState state, UniAcademy a, UniFile f, Action<Func<string>> act)
        {
            box.Title(a.Name);
            box.Subtitle(UniversityGame.District(a.District));
            if (f == null)
            {
                Charter(box, a, act);
                return;
            }
            box.Chip(UniversityText.Accreditation(f.Accreditation), Tone(f.Accreditation));
            box.Section(UniversityText.SecFigures);
            box.Row(UniversityText.RowFocus, UniversityText.Focus(f.Focus));
            box.Row(UniversityText.RowStudents, f.Students.ToString(Plain) + " / " + UniversityRules.PlacesOpen(f).ToString(Plain));
            box.Row(UniversityText.RowOffered, f.Places.ToString(Plain));
            box.Row(UniversityText.RowWaiting, f.Waiting.ToString(Plain), f.Waiting > 0 ? CellTone.Green : CellTone.Plain);
            box.Row(UniversityText.RowFee, UniversityText.Money(UniversityGame.Today(f.Fee)));
            box.Row(UniversityText.RowScholar, f.Scholar.ToString(Plain) + "%");
            box.Row(UniversityText.RowName, (f.Name / 10).ToString(Plain) + " / 100");
            box.Row(UniversityText.RowResults, f.Results >= 0 ? f.Results.ToString(Plain) + "%" : "-");
            int rank = UniversityRules.RankOf(state, f, out int rivals);
            box.Row(UniversityText.RowRank, rank > 0 ? UniversityText.Rank(rank, rivals) : "-");
            box.Row(UniversityText.RowTeaching, UniversityRules.Teaching(f).ToString(Plain) + " / 100");
            box.Row(UniversityText.RowMarking, UniversityText.Marking(f.Marking));
            UniversityRules.Takings(f, out long fees, out long grants);
            box.Row(UniversityText.RowDay, UniversityText.Money(UniversityGame.Today(fees + grants)), CellTone.Green);
            box.Section(UniversityText.SecStaff);
            box.Row(UniversityText.RowStaff, f.Staff.ToString(Plain));
            box.Row(UniversityText.RowSkill, f.Skill.ToString(Plain) + " / 100");
            box.Row(UniversityText.RowDean, f.Head.ToString(Plain) + " / 100");
            Year(box, f);
            box.Section(UniversityText.SecRunning);
            box.Line(UniversityText.T(UniversityText.LineYours), CellTone.Green);
            box.Line(UniversityText.Fill(UniversityText.LinePlaces, "offered", f.Places.ToString(Plain), "open", UniversityRules.PlacesOpen(f).ToString(Plain),
                "per", UniversityRules.PlacesPerStaff.ToString(Plain), "staff", f.Staff.ToString(Plain), "cap", UniversityRules.StaffCap(f).ToString(Plain)), CellTone.Plain);
            string place = a.Place;
            Pair(box, UniversityText.ButtonFeeUp, () => UniversityDirector.Fee(place, +1), UniversityText.ButtonFeeDown, () => UniversityDirector.Fee(place, -1), act);
            Pair(box, UniversityText.ButtonPlacesUp, () => UniversityDirector.Places(place, +1), UniversityText.ButtonPlacesDown, () => UniversityDirector.Places(place, -1), act);
            Pair(box, UniversityText.ButtonScholarUp, () => UniversityDirector.Scholar(place, +1), UniversityText.ButtonScholarDown, () => UniversityDirector.Scholar(place, -1), act);
            box.Line(UniversityText.T(UniversityText.LineDesk), CellTone.Plain);
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, UniversityText.ButtonGo, () => act(() => UniversityDirector.Go(place)));
            Meta.Guide.Point(box, Guide);
        }

        // The year's lines: what the last results day did, the term board and graduation day as they stand.
        private static void Year(InfoBox box, UniFile f)
        {
            box.Section(UniversityText.SecYear);
            if (f.Results >= 0)
            {
                box.Row(UniversityText.RowStanding, UniversityText.Move(UniversityRules.StandingOf(f)));
            }
            if (f.Audit > 0 && f.Audit == f.Year)
            {
                box.Line(UniversityText.T(UniversityText.LineAudit), CellTone.Red);
            }
            int day = UniversityGame.Day, year = UniversityGame.Year;
            box.Row(UniversityText.RowBoard, UniversityText.T(UniversityRules.BoardDue(f, day, year) ? UniversityText.BoardDue : UniversityText.BoardHeld),
                UniversityRules.BoardDue(f, day, year) ? CellTone.Yellow : CellTone.Plain);
            if (UniversityRules.GraduationOpen(f, day))
            {
                box.Line(UniversityText.Fill(UniversityText.GraduationOpen, "day", (f.ResultsOn + UniversityRules.GraduationDays - 1).ToString(Plain)), CellTone.Yellow);
            }
        }

        // An academy that is not yet a university: each term of the charter, met or not, and the way to the desk where it is given.
        private static void Charter(InfoBox box, UniAcademy a, Action<Func<string>> act)
        {
            CharterAsk ask = UniversityDirector.AskOf(a);
            box.Section(UniversityText.SecCharter);
            box.Line(UniversityText.Fill(UniversityText.TermOpen, "have", Math.Max(0, ask.DaysOpen).ToString(Plain), "need", UniversityRules.CharterDays.ToString(Plain)),
                ask.DaysOpen >= UniversityRules.CharterDays ? CellTone.Green : CellTone.Yellow);
            box.Line(UniversityText.Fill(UniversityText.TermStaff, "have", ask.Staff.ToString(Plain), "need", UniversityRules.CharterStaff.ToString(Plain)),
                ask.Staff >= UniversityRules.CharterStaff ? CellTone.Green : CellTone.Yellow);
            box.Line(UniversityText.Fill(UniversityText.TermDesks, "need", UniversityRules.CharterDesks.ToString(Plain)), CellTone.Plain);
            box.Line(UniversityText.T(UniversityText.TermDegree), ask.Degree ? CellTone.Green : CellTone.Yellow);
            box.Line(UniversityText.Fill(UniversityText.TermCash, "fee", UniversityText.Money(ask.Fee)), ask.Cash >= ask.Fee ? CellTone.Green : CellTone.Yellow);
            box.Line(UniversityText.T(UniversityText.LineDesk), CellTone.Plain);
            string place = a.Place;
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, UniversityText.ButtonGo, () => act(() => UniversityDirector.Go(place)));
            Meta.Guide.Point(box, Guide);
        }

        // A league university picked: who runs it, its figures and its place; nothing to press, it is not the player's.
        private static void LeagueBox(InfoBox box, UniState s, int id)
        {
            UniFile f = s.League[id];
            box.Title(UniversityText.LeagueName(id));
            box.Subtitle(UniversityGame.District(UniversityLeague.Def(id).District));
            string owner = UniversityText.RunBy(f);
            if (!f.Active)
            {
                box.Chip(UniversityText.T(Closed(f)), CellTone.Yellow);
                box.Line(f.Year > 0
                    ? UniversityText.Fill(UniversityText.LeagueWithdrawn, "owner", owner, "year", (f.Year + UniversityLeague.RefoundYears).ToString(Plain))
                    : UniversityText.Fill(UniversityText.LeagueLater, "owner", owner, "year", UniversityLeague.FoundYear(id).ToString(Plain)), CellTone.Plain);
                Meta.Guide.Point(box, Guide);
                return;
            }
            box.Chip(UniversityText.Accreditation(f.Accreditation), Tone(f.Accreditation));
            box.Section(UniversityText.SecFigures);
            box.Row(UniversityText.RowRunBy, owner);
            box.Row(UniversityText.RowFocus, UniversityText.Focus(f.Focus));
            box.Row(UniversityText.RowStudents, f.Students.ToString(Plain) + " / " + UniversityRules.PlacesOpen(f).ToString(Plain));
            box.Row(UniversityText.RowWaiting, f.Waiting.ToString(Plain));
            box.Row(UniversityText.RowFee, UniversityText.Money(UniversityGame.Today(f.Fee)));
            box.Row(UniversityText.RowScholar, f.Scholar.ToString(Plain) + "%");
            box.Row(UniversityText.RowName, (f.Name / 10).ToString(Plain) + " / 100");
            box.Row(UniversityText.RowResults, f.Results >= 0 ? f.Results.ToString(Plain) + "%" : "-");
            int rank = UniversityRules.RankOf(s, f, out int rivals);
            box.Row(UniversityText.RowRank, rank > 0 ? UniversityText.Rank(rank, rivals) : "-");
            box.Row(UniversityText.RowTeaching, UniversityRules.Teaching(f).ToString(Plain) + " / 100");
            box.Row(UniversityText.RowMarking, UniversityText.Marking(f.Marking));
            box.Row(UniversityText.RowStaff, f.Staff.ToString(Plain));
            if (f.Audit > 0 && f.Audit == f.Year)
            {
                box.Line(UniversityText.T(UniversityText.LineAuditLeague), CellTone.Red);
            }
            box.Line(UniversityText.Fill(UniversityText.LeagueAbout, "owner", owner), CellTone.Plain);
            Meta.Guide.Point(box, Guide);
        }

        // Two buttons on one row: a lever's step up and down.
        private static void Pair(InfoBox box, string up, Func<string> upAct, string down, Func<string> downAct, Action<Func<string>> act)
        {
            UnityEngine.Transform buttons = box.ButtonRow();
            InfoBox.Button(buttons, InfoBox.Positive, up, () => act(upAct));
            InfoBox.Button(buttons, InfoBox.Additional, down, () => act(downAct));
        }
    }
}

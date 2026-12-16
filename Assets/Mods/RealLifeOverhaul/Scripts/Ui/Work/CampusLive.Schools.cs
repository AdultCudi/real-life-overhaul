using System;
using System.Collections.Generic;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Schools;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// Campus on the kit, its Schools tab: the city's twelve schools as a market (Scripts/Schools) with everything the old interface's page does. A school for sale has
    /// a Buy button (after the game's question box). One the player runs has its levers first, each figure between its minus and plus, then the children (Birchwood
    /// School) and the headteacher's hire, and its name and its sale at the foot. Every button calls the same static method of the schools' director the old page
    /// calls, so the rules stay in one place; one that cannot work is drawn dimmed. Written when the app reads, never a frame.
    /// </summary>
    public sealed partial class CampusLive
    {
        // The schools' actions, from 200 (the app's own run from 100): the argument is the school and what is asked of it, (id + 1) * 16 + the part.
        private const int BuySchool = 200, SellSchool = 201, AcceptOffer = 202, SchoolFee = 203, SchoolClass = 204, SchoolPay = 205, SchoolScholar = 206, SchoolHead = 207,
            RenameSchool = 208, RenameNet = 209, EnrolChild = 210, LeaveChild = 211, SportFundAct = 212, SportScholarAct = 213;
        private const int SchoolPart = 16;
        private const int ForSaleBit = 1, YoursBit = 2;   // the table's filter chips

        private static int SchoolArg(int id, int part) => (id + 1) * SchoolPart + part;

        private static int SchoolOf(int arg) => arg / SchoolPart - 1;

        private static int PartOf(int arg) => arg % SchoolPart;

        private static WorkAct SchoolAct(int kind, int id, int part, string label, UiButtonKind style, UiIcon icon, string why = null)
        {
            return new WorkAct { Kind = kind, Arg = SchoolArg(id, part), Label = label, Style = style, Icon = icon, Why = why };
        }

        // The city's schools as a market (Scripts/Schools): league order, pupils against places, results and the inspection's grade; buying, running and naming.
        private WorkTab Schools(CareersDirector d)
        {
            UtilitiesWords w = W;
            var t = new WorkTab { Shape = WorkShape.Table, EmptyTitle = w.T("reallife_work_schools_empty_title", "No school is open yet"),
                EmptyBody = w.T("reallife_work_no_schools", "The city's schools open as it grows.") };
            t.Columns = new[] { WorkBuilder.Col(w.T("reallife_campus_col_school", "School"), UiCellKind.Tile), WorkBuilder.Col(w.T("reallife_career_col_where", "Where"), UiCellKind.Text, 160),
                WorkBuilder.Col(w.T("reallife_work_col_pupils", "Pupils"), UiCellKind.Text, 120), WorkBuilder.Col(w.T("reallife_work_col_results", "Results"), UiCellKind.Meter, 160),
                WorkBuilder.Col(w.T("reallife_work_col_inspection", "Inspection"), UiCellKind.Chip, 184) };
            SchoolState s = SchoolsDirector.State;
            if (!SchoolsDirector.Running || s == null)
            {
                return t;
            }
            t.Chips = new[] { SchoolsText.T(SchoolsText.ChipForSale), SchoolsText.T(SchoolsText.ChipYours) };
            t.ChipsByMask = true;
            t.AllWord = SchoolsText.T(SchoolsText.AllKinds);
            int[] order = SchoolRules.League(s);
            int pupils = 0, places = 0, best = -1;
            for (int r = 0; r < order.Length; r++)
            {
                SchoolFile f = s.Files[order[r]];
                t.Rows.Add(SchoolRow(w, s, f));
                pupils += f.Pupils;
                places += f.Places;
                best = Math.Max(best, f.Results);
            }
            t.Stats.Add(new KeyValuePair<string, string>(w.T("reallife_work_stat_pupils", "Pupils in all"), pupils.ToString("N0", Inv)));
            t.Stats.Add(new KeyValuePair<string, string>(w.T("reallife_work_stat_places", "Places"), places.ToString("N0", Inv)));
            t.Stats.Add(new KeyValuePair<string, string>(w.T("reallife_work_stat_best_results", "Best results"), best >= 0 ? best.ToString(Inv) + "%" : WorkBuilder.NotYet(w)));
            SchoolRules.NetworkFigures net = SchoolsDirector.Network();
            if (net.Schools > 0)
            {
                t.Stats.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowNetSchools), net.Schools.ToString(Inv)));
                t.Stats.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowNetSaving), net.Saving.ToString(Inv) + "%"));
            }
            CampusBands.SchoolsBands(w, t);
            if (SchoolsDirector.SportOn)
            {
                LeagueBand(t, s, Sport.Soccer, SchoolsText.SecLeagueSoccer);   // the old page's overview shows both league tables: so do the bands under this list
                LeagueBand(t, s, Sport.Hoops, SchoolsText.SecLeagueHoops);
            }
            return t;
        }

        // A sport's league table this season as a band under the list, best first, a row for each school that has played; before a first match, a note saying when it begins.
        private static void LeagueBand(WorkTab t, SchoolState s, Sport sport, string title)
        {
            int si = (int)sport;
            int[] table = SportRules.Table(s, sport);
            var band = new WorkFormBand { Title = SchoolsText.T(title) };
            for (int i = 0; i < table.Length; i++)
            {
                SchoolFile f = s.Files[table[i]];
                if (f.Sport.Played[si] > 0)
                {
                    band.Rows.Add(new WorkFormRow { Field = WorkField.Tile, Icon = UiIcon.Building, Label = (i + 1).ToString(Inv) + ". " + SchoolsGame.Name(f.Id),
                        Hint = SchoolsGame.District(SchoolRules.Def(f.Id).District),
                        Value = SchoolsText.Fill(SchoolsText.ValTable, "points", f.Sport.Points[si].ToString(Inv), "played", f.Sport.Played[si].ToString(Inv)) });
                }
            }
            if (band.Rows.Count == 0)
            {
                band.Rows.Add(new WorkFormRow { Field = WorkField.Text, Value = SchoolsText.T(SchoolsText.LineLeagueNone) });
            }
            t.Below.Add(band);
        }

        // One school: its line in the table, its detail and the buttons that go with its state.
        private WorkRow SchoolRow(UtilitiesWords w, SchoolState s, SchoolFile f)
        {
            SchoolDef def = SchoolRules.Def(f.Id);
            bool council = !SchoolRules.Private(f), mine = f.Owner == SchoolOwner.Player, sale = !mine && SchoolRules.ForSale(f, SchoolOwner.Player);
            string name = SchoolsGame.Name(f.Id), grade = SchoolsText.Grade(f.Grade), where = SchoolsGame.District(def.District);
            UiRole tone = f.Grade <= (int)SchoolGrade.Good ? UiRole.Ok : UiRole.Warn;
            var row = new WorkRow { Id = f.Id, Icon = UiIcon.Building, Name = name, Sub = SchoolsText.Owner(f.Owner),
                Status = grade, Tone = tone, Chip = mine ? SchoolsText.T(SchoolsText.ChipYours) : sale ? SchoolsText.T(SchoolsText.ChipForSale) : grade,
                ChipTone = mine ? UiRole.Ok : sale ? UiRole.Warn : tone, Mask = (sale ? ForSaleBit : 0) | (mine ? YoursBit : 0),
                Cells = new[] { null, where, f.Pupils.ToString(Inv) + " / " + f.Places.ToString(Inv), f.Results >= 0 ? f.Results.ToString(Inv) + "%" : WorkBuilder.NotYet(w), grade },
                Values = new[] { 0, 0, 0, Math.Max(0, f.Results), 0 }, HeadSub = where };
            row.Figures.Add(new KeyValuePair<string, string>(w.T("reallife_work_col_pupils", "Pupils"), f.Pupils.ToString(Inv) + " / " + f.Places.ToString(Inv)));
            row.Figures.Add(new KeyValuePair<string, string>(w.T("reallife_work_col_results", "Results"), f.Results >= 0 ? f.Results.ToString(Inv) + "%" : WorkBuilder.NotYet(w)));
            if (mine)
            {
                Running(w, s, row, f);
            }
            var facts = new WorkSection { Part = WorkPart.Pairs, Title = w.T("reallife_work_the_school", "The school") };
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_work_owner", "Owner"), SchoolsText.Owner(f.Owner)));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_work_teachers", "Teachers"), f.Teachers.ToString(Inv) + " (" + SchoolRules.Need(f).ToString(Inv) + ")"));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_work_waiting", "Families waiting"), f.Waiting.ToString(Inv)));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_work_school_fee", "A pupil's day"), !council ? SchoolsText.Money(SchoolsGame.Today(f.Fee))
                : w.T("reallife_work_school_free", "Free")));
            facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_work_scholarships", "Scholarships"), f.Scholar.ToString(Inv) + "%"));
            if (f.Shared > 0)
            {
                facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowShared), f.Shared.ToString(Inv)));
            }
            if (!council)
            {
                facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowDay), SchoolsText.Money(SchoolsDirector.SignedMoney(SchoolRules.Profit(f)))));
            }
            if (f.Inspected > 0)
            {
                facts.Pairs.Add(new KeyValuePair<string, string>(w.T("reallife_work_last_inspected", "Last inspected"), CareersText.Day(f.Inspected)));
            }
            row.Sections.Add(facts);
            var marks = new WorkSection { Part = WorkPart.Bars, Title = w.T("reallife_work_how_it_does", "How it does") };
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_work_col_results", "Results"), Value = Math.Max(0, Math.Min(100, f.Results)) });
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_work_teachers_skill", "Teachers' skill"), Value = Math.Max(0, Math.Min(100, f.Skill)) });
            marks.Bars.Add(new WorkBar { Label = w.T("reallife_work_places_filled", "Places filled"), Value = f.Places > 0 ? Math.Min(100, f.Pupils * 100 / f.Places) : 0 });
            row.Sections.Add(marks);
            if (SchoolsDirector.SportOn)
            {
                SportSections(s, row, f);
            }
            if (f.Head != 0 && !mine)
            {
                var head = new WorkSection { Part = WorkPart.People, Title = w.T("reallife_work_the_head", "The head") };
                head.People.Add(new WorkPerson { Name = SchoolsGame.Person(f.Head), Role = w.F("reallife_work_head_skill_line", "Head teacher, skill {n}", "n", f.HeadSkill.ToString(Inv)) });
                row.Sections.Add(head);
            }
            if (mine)
            {
                NetworkSection(row);
            }
            if (f.Id == SchoolRules.CampusId)
            {
                row.Locate = new WorkAct { Kind = ShowMain, Arg = f.Id, Label = w.T("reallife_work_show_school", "Show school"), Opens = true };
            }
            if (!council || SchoolRules.TradeShown(f))
            {
                SchoolActs(w, s, row, f, mine, sale);   // the council's free school has nothing to run: its figures and, when it is for sale, its Buy say all
            }
            return row;
        }

        // A school's sport: its figures and strengths as bars, then the two leagues' tables (the player's schools are named in the pairs by their own names, in the order of the table).
        private static void SportSections(SchoolState s, WorkRow row, SchoolFile f)
        {
            SportFile sp = f.Sport;
            int season = SportRules.SeasonOf(Math.Max(1, SchoolsGame.Day), SchoolsGame.Year);
            var facts = new WorkSection { Part = WorkPart.Pairs, Title = SchoolsText.T(SchoolsText.SecSport) };
            facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowSportName), sp.Name.ToString(Inv) + " / 100"));
            if (SchoolRules.Private(f))
            {
                facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowFund), SchoolsText.Fill(SchoolsText.ValFund, "level", sp.Fund.ToString(Inv),
                    "most", SportRules.FundMost.ToString(Inv), "cost", SchoolsText.Money(SchoolsGame.Today(SportRules.FundCost(f))))));
                facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowSportScholar), sp.Scholar.ToString(Inv) + "%"));
            }
            if (f.Owner == SchoolOwner.Player)
            {
                facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowGo), SchoolsText.Go(SchoolsGame.Name(SchoolRules.CampusId))));
            }
            facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowSeasonSoccer), SchoolsPage.Season(s, f, Sport.Soccer)));
            facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowSeasonHoops), SchoolsPage.Season(s, f, Sport.Hoops)));
            facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowTitles), SchoolsText.Fill(SchoolsText.ValTitles, "soccer", sp.Titles[0].ToString(Inv),
                "hoops", sp.Titles[1].ToString(Inv))));
            facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowLastMatch), SchoolsPage.LastMatch(f)));
            facts.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowStyle), SchoolsText.Fill(SchoolsText.ValStyle, "soccer",
                SchoolsText.PlanName(SportRules.Style(f.Id, Sport.Soccer, season)), "hoops", SchoolsText.PlanName(SportRules.Style(f.Id, Sport.Hoops, season)))));
            row.Sections.Add(facts);
            var bars = new WorkSection { Part = WorkPart.Bars, Title = SchoolsText.T(SchoolsText.SecSport) };
            bars.Bars.Add(new WorkBar { Label = SchoolsText.T(SchoolsText.RowSportName), Value = SchoolRules.Clamp(sp.Name, 0, 100) });
            bars.Bars.Add(new WorkBar { Label = SchoolsText.T(SchoolsText.RowStrengthSoccer), Value = SportRules.Strength(f, Sport.Soccer) });
            bars.Bars.Add(new WorkBar { Label = SchoolsText.T(SchoolsText.RowStrengthHoops), Value = SportRules.Strength(f, Sport.Hoops) });
            row.Sections.Add(bars);
            League(row, s, Sport.Soccer, SchoolsText.SecLeagueSoccer);
            League(row, s, Sport.Hoops, SchoolsText.SecLeagueHoops);
        }

        // A sport's league table this season as pairs, best first; before a first match, a note saying when it begins.
        private static void League(WorkRow row, SchoolState s, Sport sport, string title)
        {
            int si = (int)sport;
            int[] table = SportRules.Table(s, sport);
            var league = new WorkSection { Part = WorkPart.Pairs, Title = SchoolsText.T(title) };
            for (int i = 0; i < table.Length; i++)
            {
                SchoolFile t = s.Files[table[i]];
                if (t.Sport.Played[si] > 0)
                {
                    string figures = SchoolsText.Fill(SchoolsText.ValTable, "points", t.Sport.Points[si].ToString(Inv), "played", t.Sport.Played[si].ToString(Inv));
                    league.Pairs.Add(new KeyValuePair<string, string>((i + 1).ToString(Inv) + ". " + SchoolsGame.Name(t.Id), figures));
                }
            }
            if (league.Pairs.Count == 0)
            {
                league.Part = WorkPart.Text;
                league.Text = SchoolsText.T(SchoolsText.LineLeagueNone);
            }
            row.Sections.Add(league);
        }

        // The player's network, in the detail of each school they run.
        private static void NetworkSection(WorkRow row)
        {
            SchoolState s = SchoolsDirector.State;
            SchoolRules.NetworkFigures n = SchoolsDirector.Network();
            var net = new WorkSection { Part = WorkPart.Pairs, Title = SchoolsText.T(SchoolsText.SecNetwork) };
            net.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowNetName), s.NetName.Length > 0 ? s.NetName : SchoolsText.T(SchoolsText.NetUnnamed)));
            net.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowNetSchools), n.Schools.ToString(Inv)));
            net.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowNetPupils), n.Pupils.ToString(Inv) + " / " + n.Places.ToString(Inv)));
            net.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowNetSaving), n.Saving.ToString(Inv) + "%"));
            net.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowNetShared), n.SharedMost.ToString(Inv)));
            net.Pairs.Add(new KeyValuePair<string, string>(SchoolsText.T(SchoolsText.RowNetDay), SchoolsText.Money(SchoolsDirector.SignedMoney(n.Day))));
            row.Sections.Add(net);
            row.Sections.Add(new WorkSection { Part = WorkPart.Text, Text = n.Schools >= 2
                ? SchoolsText.Fill(SchoolsText.LineNetMany, "count", n.Schools.ToString(Inv), "saving", n.Saving.ToString(Inv))
                : SchoolsText.Fill(SchoolsText.LineNetOne, "step", SchoolRules.BackOfficeStep.ToString(Inv), "most", SchoolRules.BackOfficeMost.ToString(Inv)) });
        }

        // The buttons at the foot of a school by its state: for sale, the Buy and what it costs; the player's, its sale, its name and the network's. What runs it stands in the detail
        // itself (Running): as buttons at the foot its levers alone took eleven rows and stood over the school's own figures.
        private static void SchoolActs(UtilitiesWords w, SchoolState s, WorkRow row, SchoolFile f, bool mine, bool sale)
        {
            int id = f.Id;
            bool inSession = SchoolsGame.InSession;
            string session = inSession ? SchoolsText.T(SchoolsText.LineSession) : null;
            if (!mine)
            {
                if (sale)
                {
                    string price = SchoolsText.Money(SchoolsGame.Today(SchoolRules.Asking(f)));
                    row.Sentence = f.Independent == 0 && SchoolRules.Def(id).Kind == SchoolKind.Council
                        ? SchoolsText.Fill(SchoolsText.LineBuyCouncil, "price", price, "fee", SchoolsText.Money(SchoolsGame.Today(SchoolRules.ConvertFee)),
                            "places", Math.Min(SchoolRules.ConvertPlacesMost, SchoolRules.Def(id).Capacity / SchoolRules.ClassSize * SchoolRules.ClassSize).ToString(Inv))
                        : SchoolsText.Fill(SchoolsText.LineBuy, "price", price);
                    row.Acts.Add(SchoolAct(BuySchool, id, 0, SchoolsText.T(SchoolsText.ButtonBuy), UiButtonKind.Primary, UiIcon.Coin, session));
                }
                else
                {
                    int limit = SchoolRules.Def(id).Kind == SchoolKind.Trust ? SchoolRules.SaleNameTrust : SchoolRules.SaleNameCouncil;
                    row.Sentence = SchoolsText.Fill(SchoolsText.LineNotForSale, "name", (f.Reputation / 10).ToString(Inv), "limit", (limit / 10).ToString(Inv));
                }
                return;
            }
            row.Sentence = SchoolsText.T(SchoolsText.LineYours);
            if (id == SchoolRules.CampusId && s.OfferPrice > 0 && SchoolOwner.IsTrust(s.OfferBy))
            {
                row.Sentence = SchoolsText.Fill(SchoolsText.LineOffer, "trust", SchoolsText.Trust(s.OfferBy), "price", SchoolsText.Money(SchoolsGame.Today(s.OfferPrice * 1000L)),
                    "day", s.OfferEnd.ToString(Inv));
                row.Acts.Add(SchoolAct(AcceptOffer, id, 0, SchoolsText.T(SchoolsText.ButtonAccept), UiButtonKind.Primary, UiIcon.Check));
            }
            row.Acts.Add(SchoolAct(SellSchool, id, 0, SchoolsText.T(SchoolsText.ButtonSell), UiButtonKind.Secondary, UiIcon.Coin, session));
            row.Acts.Add(SchoolAct(RenameSchool, id, 0, SchoolsText.T(SchoolsText.ButtonRename), UiButtonKind.Secondary, UiIcon.Pencil));
            row.Acts.Add(SchoolAct(RenameNet, id, 0, SchoolsText.T(SchoolsText.ButtonRenameNet), UiButtonKind.Secondary, UiIcon.Pencil));
        }

        // A school the player runs, first in its detail: its levers, each the figure it stands at between its minus and plus, its children (Birchwood School) and its head.
        private static void Running(UtilitiesWords w, SchoolState s, WorkRow row, SchoolFile f)
        {
            var run = new WorkSection { Part = WorkPart.Rows, Title = SchoolsText.T(SchoolsText.SecRunning) };
            Lever(run, f, SchoolFee, SchoolLever.Fee, SchoolsText.T(SchoolsText.RowFee), SchoolsText.Money(SchoolsGame.Today(f.Fee)), SchoolsText.ButtonFeeUp, SchoolsText.ButtonFeeDown);
            Lever(run, f, SchoolClass, SchoolLever.Class, w.T("reallife_campus_col_classes", "Classes"), (f.Places / SchoolRules.ClassSize).ToString(Inv), SchoolsText.ButtonClassOpen,
                SchoolsText.ButtonClassClose);
            Lever(run, f, SchoolPay, SchoolLever.Pay, SchoolsText.T(SchoolsText.RowPay), (f.PayBp / 100).ToString(Inv) + "%", SchoolsText.ButtonPayUp, SchoolsText.ButtonPayDown);
            Lever(run, f, SchoolScholar, SchoolLever.Scholar, SchoolsText.T(SchoolsText.RowScholar), f.Scholar.ToString(Inv) + "%", SchoolsText.ButtonScholarUp, SchoolsText.ButtonScholarDown);
            if (SchoolsDirector.SportOn)
            {
                Lever(run, f, SportFundAct, SchoolLever.Fund, SchoolsText.T(SchoolsText.RowFund), f.Sport.Fund.ToString(Inv) + " / " + SportRules.FundMost.ToString(Inv), SchoolsText.ButtonFundUp,
                    SchoolsText.ButtonFundDown);
                Lever(run, f, SportScholarAct, SchoolLever.SportScholar, SchoolsText.T(SchoolsText.RowSportScholar), f.Sport.Scholar.ToString(Inv) + "%", SchoolsText.ButtonSportScholarUp,
                    SchoolsText.ButtonSportScholarDown);
            }
            row.Sections.Add(run);
            if (f.Id == SchoolRules.CampusId)
            {
                Children(s, row);
            }
            Heads(w, row, f);
        }

        // A lever: what it is, where it stands and its two steps, each greyed at its bound.
        private static void Lever(WorkSection run, SchoolFile f, int kind, SchoolLever lever, string label, string figure, string upKey, string downKey)
        {
            string limitWhy = SchoolsText.T(SchoolsText.WhyLimit);
            run.Rows.Add(CampusBands.Lever(label, figure,
                SchoolAct(kind, f.Id, 0, SchoolsText.T(downKey), UiButtonKind.Secondary, UiIcon.Minus, SchoolRules.CanStep(f, lever, -1) ? null : limitWhy),
                SchoolAct(kind, f.Id, 1, SchoolsText.T(upKey), UiButtonKind.Secondary, UiIcon.Plus, SchoolRules.CanStep(f, lever, +1) ? null : limitWhy)));
        }

        // The head there is, then the week's three candidates with their skill and what the search costs; a button for each who is better than the head.
        private static void Heads(UtilitiesWords w, WorkRow row, SchoolFile f)
        {
            int week = SchoolsGame.Day / 7;
            var heads = new WorkSection { Part = WorkPart.Rows, Title = w.T("reallife_work_the_head", "The head") };
            if (f.Head != 0)
            {
                heads.Rows.Add(CampusBands.Person(SchoolsGame.Person(f.Head), w.F("reallife_work_head_skill_line", "Head teacher, skill {n}", "n", f.HeadSkill.ToString(Inv)), null, null));
            }
            for (int n = 0; n < 3; n++)
            {
                SchoolRules.Candidate(f.Id, week, n, out int seed, out int skill);
                WorkAct hire = skill > f.HeadSkill ? SchoolAct(SchoolHead, f.Id, n, w.T("reallife_co_acc_hire", "Hire"), UiButtonKind.Secondary, UiIcon.None) : null;
                heads.Rows.Add(CampusBands.Person(SchoolsGame.Person(seed), w.F("reallife_work_head_skill_line", "Head teacher, skill {n}", "n", skill.ToString(Inv)),
                    SchoolsText.Money(SchoolsGame.Today(SchoolRules.HireCost(skill))), hire));
            }
            row.Sections.Add(heads);
        }

        // Birchwood School's children: each of school age with a button that enrols them or takes them out.
        private static void Children(SchoolState s, WorkRow row)
        {
            var own = new WorkSection { Part = WorkPart.Rows, Title = SchoolsText.T(SchoolsText.SecChildren) };
            List<SchoolChild> kids = SchoolsDirector.Children();
            for (int i = 0; i < kids.Count; i++)
            {
                SchoolChild k = kids[i];
                if (k.Grown || k.Age < SchoolRules.SchoolFrom || k.Age >= SchoolRules.SchoolTo)
                {
                    continue;
                }
                bool there = s.Children.Contains(SchoolStore.Clean(k.Name));
                own.Rows.Add(CampusBands.Person(k.Name, UiText.Fill("reallife_ui_pop_age", "age", k.Age.ToString(Inv)), null, new WorkAct { Kind = there ? LeaveChild : EnrolChild, Arg = i + 1,
                    Style = UiButtonKind.Secondary, Icon = UiIcon.None, Label = SchoolsText.T(there ? SchoolsText.ButtonLeave : SchoolsText.ButtonEnrol),
                    Why = !there && !SchoolRules.HasPlace(s.Campus) ? SchoolsText.T(SchoolsText.LineFull) : null }));
            }
            if (own.Rows.Count > 0)
            {
                row.Sections.Add(own);
            }
        }

        // ------------------------------------------------------------------------------------------------- doing

        // A schools' action: the question box first for a purchase and a sale, then the director's own method; the page is written again when it is done.
        private bool SchoolDo(WorkDo act, out string why)
        {
            int id = SchoolOf(act.Arg), part = PartOf(act.Arg);
            why = null;
            switch (act.Kind)
            {
                case BuySchool:
                    why = SchoolsDirector.AskBuy(id, () => Said(SchoolsDirector.Buy(id)));
                    return true;
                case SellSchool:
                    why = SchoolsDirector.AskSell(id, () => Said(SchoolsDirector.Sell(id)));
                    return true;
                case AcceptOffer: why = SchoolsDirector.Accept(); return true;
                case SchoolFee: why = SchoolsDirector.Fee(id, part == 1 ? +1 : -1); return true;
                case SchoolClass: why = SchoolsDirector.Class(id, part == 1 ? +1 : -1); return true;
                case SchoolPay: why = SchoolsDirector.Pay(id, part == 1 ? +1 : -1); return true;
                case SchoolScholar: why = SchoolsDirector.Scholar(id, part == 1 ? +1 : -1); return true;
                case SportFundAct: why = SchoolsDirector.SportFund(id, part == 1 ? +1 : -1); return true;
                case SportScholarAct: why = SchoolsDirector.SportScholar(id, part == 1 ? +1 : -1); return true;
                case SchoolHead: why = SchoolsDirector.Head(id, part); return true;
                case RenameSchool: why = SchoolsDirector.Rename(id); return true;
                case RenameNet: why = SchoolsDirector.RenameNetwork(); return true;
                case EnrolChild: why = SchoolsDirector.Enrol(SchoolChildName(act.Arg - 1)); return true;
                case LeaveChild: why = SchoolsDirector.Leave(SchoolChildName(act.Arg - 1)); return true;
                default: return false;
            }
        }

        // What a confirmed purchase or sale said: a notice of why not, or the page written again.
        private void Said(string why)
        {
            if (why != null)
            {
                CareersDirector.Say(UI.Notification.NotificationType.Error, why);
            }
            _local++;
        }

        private static string SchoolChildName(int i)
        {
            List<SchoolChild> kids = SchoolsDirector.Children();
            return i >= 0 && i < kids.Count ? kids[i].Name : string.Empty;
        }
    }
}

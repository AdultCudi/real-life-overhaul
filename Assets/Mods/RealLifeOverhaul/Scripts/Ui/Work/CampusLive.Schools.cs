using System;
using System.Collections.Generic;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Schools;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// Campus on the kit, its Schools tab: the city's twelve schools as a market (Scripts/Schools) with everything the old interface's page does. A school for sale has
    /// a Buy button (after the game's question box), one the player runs has its levers, a headteacher's hire, its name and its sale, and Birchwood School also the
    /// player's children and the way there. Every button calls the same static method of the schools' director the old page calls, so the rules stay in one place; one
    /// that cannot work is drawn dimmed with its reason. Written when the app reads, never a frame.
    /// </summary>
    public sealed partial class CampusLive
    {
        // The schools' actions, from 200 (the app's own run from 100): the argument is the school and what is asked of it, (id + 1) * 16 + the part.
        private const int BuySchool = 200, SellSchool = 201, AcceptOffer = 202, SchoolFee = 203, SchoolClass = 204, SchoolPay = 205, SchoolScholar = 206, SchoolHead = 207,
            RenameSchool = 208, RenameNet = 209, EnrolChild = 210, LeaveChild = 211;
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
            return t;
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
            if (f.Head != 0)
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
            if (!council)
            {
                SchoolActs(w, s, row, f, mine, sale);   // the council's free school has nothing to buy or run: its figures say all
            }
            return row;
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
            net.Note = n.Schools >= 2 ? SchoolsText.Fill(SchoolsText.LineNetMany, "count", n.Schools.ToString(Inv), "saving", n.Saving.ToString(Inv))
                : SchoolsText.Fill(SchoolsText.LineNetOne, "step", SchoolRules.BackOfficeStep.ToString(Inv), "most", SchoolRules.BackOfficeMost.ToString(Inv));
            row.Sections.Add(net);
        }

        // The buttons of a school by its state: for sale, the Buy and what it costs; the player's, its sale, name, levers and heads; Birchwood School's, its children.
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
            string limitWhy = SchoolsText.T(SchoolsText.WhyLimit);
            Lever(row, f, SchoolFee, SchoolLever.Fee, SchoolsText.ButtonFeeUp, SchoolsText.ButtonFeeDown, limitWhy);
            Lever(row, f, SchoolClass, SchoolLever.Class, SchoolsText.ButtonClassOpen, SchoolsText.ButtonClassClose, limitWhy);
            Lever(row, f, SchoolPay, SchoolLever.Pay, SchoolsText.ButtonPayUp, SchoolsText.ButtonPayDown, limitWhy);
            Lever(row, f, SchoolScholar, SchoolLever.Scholar, SchoolsText.ButtonScholarUp, SchoolsText.ButtonScholarDown, limitWhy);
            Heads(w, row, f);
            if (id == SchoolRules.CampusId)
            {
                Children(w, s, row);
            }
        }

        // A lever's two buttons, each dimmed at its bound with the reason.
        private static void Lever(WorkRow row, SchoolFile f, int kind, SchoolLever lever, string upKey, string downKey, string limitWhy)
        {
            row.Acts.Add(SchoolAct(kind, f.Id, 1, SchoolsText.T(upKey), UiButtonKind.Secondary, UiIcon.Plus, SchoolRules.CanStep(f, lever, +1) ? null : limitWhy));
            row.Acts.Add(SchoolAct(kind, f.Id, 0, SchoolsText.T(downKey), UiButtonKind.Secondary, UiIcon.Minus, SchoolRules.CanStep(f, lever, -1) ? null : limitWhy));
        }

        // The week's three candidates for the headship, told with their skill and what the search costs; a button for each who is better than the head there is.
        private static void Heads(UtilitiesWords w, WorkRow row, SchoolFile f)
        {
            int week = SchoolsGame.Day / 7;
            var heads = new WorkSection { Part = WorkPart.Pairs, Title = w.T("reallife_work_the_head", "The head") };
            for (int n = 0; n < 3; n++)
            {
                SchoolRules.Candidate(f.Id, week, n, out int seed, out int skill);
                string person = SchoolsGame.Person(seed);
                heads.Pairs.Add(new KeyValuePair<string, string>(person + " (" + skill.ToString(Inv) + ")", SchoolsText.Money(SchoolsGame.Today(SchoolRules.HireCost(skill)))));
                if (skill > f.HeadSkill)
                {
                    row.Acts.Add(SchoolAct(SchoolHead, f.Id, n, SchoolsText.Fill(SchoolsText.ButtonHireNamed, "name", person), UiButtonKind.Secondary, UiIcon.Person));
                }
            }
            row.Sections.Add(heads);
        }

        // Birchwood School's children: each of school age with a button that enrols them or takes them out.
        private static void Children(UtilitiesWords w, SchoolState s, WorkRow row)
        {
            List<SchoolChild> kids = SchoolsDirector.Children();
            for (int i = 0; i < kids.Count; i++)
            {
                SchoolChild k = kids[i];
                if (k.Grown || k.Age < SchoolRules.SchoolFrom || k.Age >= SchoolRules.SchoolTo)
                {
                    continue;
                }
                bool there = s.Children.Contains(SchoolStore.Clean(k.Name));
                row.Acts.Add(new WorkAct { Kind = there ? LeaveChild : EnrolChild, Arg = i + 1, Style = UiButtonKind.Secondary, Icon = UiIcon.Baby,
                    Label = SchoolsText.Fill(there ? SchoolsText.ButtonLeaveChild : SchoolsText.ButtonEnrolChild, "child", k.Name),
                    Why = !there && !SchoolRules.HasPlace(s.Campus) ? SchoolsText.T(SchoolsText.LineFull) : null });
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

using System;
using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Schools
{
    /// <summary>
    /// The Campus app's Schools tab (the app is Careers'; it asks this page through CareersBridges.SchoolsTab): the city's
    /// schools in the league table's order, the box with the school picked (or, with none, the player's network), and a school's
    /// page, from which the player buys it when it is for sale, runs it with the levers the trusts pull, names it, sells it, takes
    /// or leaves a trust's offer for Birchwood School, and enrols their children there. Written only when the app opens or
    /// changes, in the game's own frame and box (GameUi).
    /// </summary>
    public static class SchoolsPage
    {
        public const string RowPrefix = "school:";
        public const int KindPrivate = 0, KindCouncil = 1;   // the first filter
        public const int KindForSale = 0, KindYours = 1;     // the second
        private const string Guide = "reallife_meta_title_schools";
        private static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        /// <summary>Schools: 0 school, 1 district, 2 run by, 3 fee, 4 pupils, 5 results, 6 inspection, 7 rank.</summary>
        public static readonly TableSpec Columns = new TableSpec("Campus", "Schools")
            .Column(SchoolsText.ColSchool, 330f, TableSort.Text, flexible: true)
            .Column(SchoolsText.ColDistrict, 230f, TableSort.Text)
            .Column(SchoolsText.ColOwner, 280f, TableSort.Text)
            .Column(SchoolsText.ColFee, 170f, TableSort.Money)
            .Column(SchoolsText.ColPupils, 200f, TableSort.Number)
            .Column(SchoolsText.ColResults, 150f, TableSort.Number)
            .Column(SchoolsText.ColGrade, 250f, TableSort.Text)
            .Column(SchoolsText.ColRank, 130f, TableSort.Number, right: true)
            .Filter(SchoolsText.AllKinds, new[] { SchoolsText.KindPrivate, SchoolsText.KindCouncil })
            .Filter(SchoolsText.AllStatus, new[] { SchoolsText.ChipForSale, SchoolsText.ChipYours })
            .Empty(SchoolsText.Empty);

        private static readonly TableSpec Off = new TableSpec("Campus", "SchoolsOff").Column(SchoolsText.ColSchool, 600f, TableSort.None, flexible: true);

        /// <summary>
        /// The tab written: its rows through <paramref name="row"/>, its box for the row picked; a press goes through
        /// <paramref name="act"/>, which says why not and writes the app again.
        /// </summary>
        public static TableSpec Write(InfoBox box, Func<string, TableRow> row, string picked, Action<Func<string>> act)
        {
            SchoolState s = SchoolsDirector.State;
            if (!SchoolsDirector.Running || s == null)
            {
                box.Title(SchoolsText.T(SchoolsText.BoxTitle));
                box.Line(SchoolsText.T(Settings.Schools ? SchoolsText.BoxNotYet : SchoolsText.BoxOff), CellTone.Yellow);
                Meta.Guide.Point(box, Guide);
                return Off;
            }
            int[] order = SchoolRules.League(s);
            int chosen = -1;
            for (int r = 0; r < order.Length; r++)
            {
                SchoolFile f = s.Files[order[r]];
                SchoolDef d = SchoolRules.Def(f.Id);
                TableRow t = row(RowPrefix + f.Id.ToString(Plain));
                bool council = !SchoolRules.Private(f);
                bool mine = f.Owner == SchoolOwner.Player;
                t.Set(0, SchoolsGame.Name(f.Id), mine ? TableRow.Green : TableRow.Plain);
                t.Set(1, SchoolsGame.District(d.District));
                t.Set(2, SchoolsText.Owner(f.Owner), mine ? TableRow.Green : TableRow.Plain);
                int fee = council ? 0 : SchoolsGame.Today(f.Fee);
                t.Set(3, council ? SchoolsText.T(SchoolsText.KindCouncil) : SchoolsText.Money(fee), fee);
                t.Set(4, f.Pupils.ToString(Plain) + " / " + f.Places.ToString(Plain), f.Pupils);
                t.Set(5, f.Results >= 0 ? f.Results.ToString(Plain) + "%" : "-", f.Results);
                t.Set(6, SchoolsText.Grade(f.Grade), Tone(f.Grade));
                t.Set(7, f.Results >= 0 ? (r + 1).ToString(Plain) : "-", r + 1);
                t.Kind = council ? KindCouncil : KindPrivate;
                t.Kind2 = mine ? KindYours : SchoolRules.ForSale(f, SchoolOwner.Player) ? KindForSale : -1;
                if (picked == RowPrefix + f.Id.ToString(Plain))
                {
                    chosen = f.Id;
                }
            }
            if (chosen < 0)
            {
                Overview(box, s, act);
            }
            else
            {
                School(box, s, chosen, Array.IndexOf(order, chosen) + 1, act);
            }
            return Columns;
        }

        private static CellTone Tone(int grade)
        {
            switch ((SchoolGrade)grade)
            {
                case SchoolGrade.Outstanding:
                case SchoolGrade.Good:
                    return CellTone.Green;
                case SchoolGrade.Improve:
                    return CellTone.Yellow;
                case SchoolGrade.Inadequate:
                    return CellTone.Red;
                default:
                    return CellTone.Plain;
            }
        }

        // Nothing picked: what the tab is, who runs Birchwood School, and the player's network.
        private static void Overview(InfoBox box, SchoolState s, Action<Func<string>> act)
        {
            box.Title(SchoolsText.T(SchoolsText.BoxTitle));
            box.Note(SchoolsText.T(SchoolsText.BoxAbout));
            box.Section(SchoolsText.SecFigures);
            box.Row(SchoolsText.RowOwner, SchoolsText.Owner(s.Campus.Owner), s.Campus.Owner == SchoolOwner.Player ? CellTone.Green : CellTone.Plain);
            box.Row(SchoolsText.RowPupils, s.Campus.Pupils.ToString(Plain) + " / " + s.Campus.Places.ToString(Plain));
            box.Row(SchoolsText.RowFee, SchoolsText.Money(SchoolsGame.Today(s.Campus.Fee)));
            Network(box, s, act);
            if (SchoolsDirector.SportOn)
            {
                League(box, s, Sport.Soccer, SchoolsText.SecLeagueSoccer);
                League(box, s, Sport.Hoops, SchoolsText.SecLeagueHoops);
            }
            Meta.Guide.Point(box, Guide);
        }

        // A sport's league table this season: the twelve schools by points (the player's own in green); before a first match, a line saying when it begins.
        private static void League(InfoBox box, SchoolState s, Sport sport, string title)
        {
            box.Section(title);
            int si = (int)sport;
            int[] table = SportRules.Table(s, sport);
            bool any = false;
            for (int i = 0; i < table.Length; i++)
            {
                any |= s.Files[table[i]].Sport.Played[si] > 0;
            }
            if (!any)
            {
                box.Line(SchoolsText.T(SchoolsText.LineLeagueNone), CellTone.Plain);
                return;
            }
            for (int i = 0; i < table.Length; i++)
            {
                SchoolFile f = s.Files[table[i]];
                box.Row((i + 1).ToString(Plain) + ". " + SchoolsGame.Name(f.Id),
                    SchoolsText.Fill(SchoolsText.ValTable, "points", f.Sport.Points[si].ToString(Plain), "played", f.Sport.Played[si].ToString(Plain)),
                    f.Owner == SchoolOwner.Player ? CellTone.Green : CellTone.Plain);
            }
        }

        // The player's network: how many schools they run, their pupils, what the back office saves and the practice lent, the name they gave it.
        private static void Network(InfoBox box, SchoolState s, Action<Func<string>> act)
        {
            box.Section(SchoolsText.SecNetwork);
            SchoolRules.NetworkFigures n = SchoolsDirector.Network();
            if (n.Schools == 0)
            {
                box.Line(SchoolsText.T(SchoolsText.LineNetNone), CellTone.Plain);
                return;
            }
            box.Row(SchoolsText.RowNetName, s.NetName.Length > 0 ? s.NetName : SchoolsText.T(SchoolsText.NetUnnamed));
            box.Row(SchoolsText.RowNetSchools, n.Schools.ToString(Plain), CellTone.Green);
            box.Row(SchoolsText.RowNetPupils, n.Pupils.ToString(Plain) + " / " + n.Places.ToString(Plain));
            box.Row(SchoolsText.RowNetSaving, n.Saving.ToString(Plain) + "%", n.Saving > 0 ? CellTone.Green : CellTone.Plain);
            box.Row(SchoolsText.RowNetShared, n.SharedMost.ToString(Plain), n.SharedMost > 0 ? CellTone.Green : CellTone.Plain);
            box.Row(SchoolsText.RowNetDay, SchoolsText.Money(Signed(n.Day)), n.Day >= 0 ? CellTone.Green : CellTone.Red);
            box.Line(n.Schools >= 2 ? SchoolsText.Fill(SchoolsText.LineNetMany, "count", n.Schools.ToString(Plain), "saving", n.Saving.ToString(Plain))
                : SchoolsText.Fill(SchoolsText.LineNetOne, "step", SchoolRules.BackOfficeStep.ToString(Plain), "most", SchoolRules.BackOfficeMost.ToString(Plain)), CellTone.Plain);
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, SchoolsText.ButtonRenameNet, () => act(SchoolsDirector.RenameNetwork));
        }

        // A school picked: its figures; one the player runs also its running, its name and its sale; one for sale its price and a Buy button; Birchwood School also the
        // player's children.
        private static void School(InfoBox box, SchoolState s, int id, int rank, Action<Func<string>> act)
        {
            SchoolFile f = s.Files[id];
            SchoolDef d = SchoolRules.Def(id);
            bool council = !SchoolRules.Private(f);
            bool mine = f.Owner == SchoolOwner.Player;
            box.Title(SchoolsGame.Name(id));
            box.Subtitle(SchoolsGame.District(d.District) + ", " + SchoolsText.Owner(f.Owner));
            box.Chip(SchoolsText.Grade(f.Grade), Tone(f.Grade));
            if (mine)
            {
                box.Chip(SchoolsText.T(SchoolsText.ChipYours), CellTone.Green);
            }
            else if (SchoolRules.ForSale(f, SchoolOwner.Player))
            {
                box.Chip(SchoolsText.T(SchoolsText.ChipForSale), CellTone.Yellow);
            }
            box.Section(SchoolsText.SecFigures);
            box.Row(SchoolsText.RowPupils, f.Pupils.ToString(Plain) + " / " + f.Places.ToString(Plain));
            if (!council)
            {
                box.Row(SchoolsText.RowWaiting, f.Waiting.ToString(Plain), f.Waiting > 0 ? CellTone.Green : CellTone.Plain);
                box.Row(SchoolsText.RowFee, SchoolsText.Money(SchoolsGame.Today(f.Fee)));
                box.Row(SchoolsText.RowScholar, f.Scholar.ToString(Plain) + "%");
            }
            box.Row(SchoolsText.RowName, (f.Reputation / 10).ToString(Plain) + " / 100");
            box.Row(SchoolsText.RowResults, f.Results >= 0 ? f.Results.ToString(Plain) + "%" : "-");
            box.Row(SchoolsText.RowRank, f.Results >= 0 ? SchoolsText.Rank(rank, SchoolRules.Count) : "-");
            box.Row(SchoolsText.RowTeaching, SchoolRules.Teaching(f).ToString(Plain) + " / 100");
            if (f.Shared > 0)
            {
                box.Row(SchoolsText.RowShared, f.Shared.ToString(Plain), CellTone.Green);
            }
            if (SchoolsDirector.SportOn)
            {
                Sporting(box, s, f);
            }
            box.Section(SchoolsText.SecStaff);
            box.Row(SchoolsText.RowTeachers, f.Teachers.ToString(Plain) + " (" + SchoolRules.Need(f).ToString(Plain) + ")");
            box.Row(SchoolsText.RowPay, (f.PayBp / 100).ToString(Plain) + "%", f.PayBp >= 10000 ? CellTone.Plain : CellTone.Yellow);
            box.Row(SchoolsText.RowHead, SchoolsGame.Person(f.Head) + " (" + f.HeadSkill.ToString(Plain) + ")");
            if (council)
            {
                if (SchoolRules.TradeShown(f))
                {
                    Trade(box, s, f, act);   // the council's school that is for sale: its price and Buy (it becomes independent), or why it is not for sale
                }
                return;   // the council's free school has nothing to run
            }
            box.Row(SchoolsText.RowDay, SchoolsText.Money(Signed(SchoolRules.Profit(f))), SchoolRules.Profit(f) >= 0 ? CellTone.Green : CellTone.Red);
            if (mine)
            {
                Running(box, f, act);
            }
            Trade(box, s, f, act);
            if (id == SchoolRules.CampusId)
            {
                Children(box, s, act);
            }
        }

        // A school's sport: its name, its strength in each sport, its funding and sports scholarships, its place in each league, its titles, its last match and the plan it likes.
        private static void Sporting(InfoBox box, SchoolState s, SchoolFile f)
        {
            SportFile sp = f.Sport;
            int season = SportRules.SeasonOf(Math.Max(1, SchoolsGame.Day), SchoolsGame.Year);
            box.Section(SchoolsText.SecSport);
            box.Row(SchoolsText.RowSportName, sp.Name.ToString(Plain) + " / 100");
            box.Row(SchoolsText.RowStrengthSoccer, SportRules.Strength(f, Sport.Soccer).ToString(Plain) + " / 100");
            box.Row(SchoolsText.RowStrengthHoops, SportRules.Strength(f, Sport.Hoops).ToString(Plain) + " / 100");
            if (SchoolRules.Private(f))
            {
                box.Row(SchoolsText.RowFund, SchoolsText.Fill(SchoolsText.ValFund, "level", sp.Fund.ToString(Plain), "most", SportRules.FundMost.ToString(Plain),
                    "cost", SchoolsText.Money(SchoolsGame.Today(SportRules.FundCost(f)))));
                box.Row(SchoolsText.RowSportScholar, sp.Scholar.ToString(Plain) + "%");
            }
            if (f.Owner == SchoolOwner.Player)
            {
                box.Row(SchoolsText.RowGo, SchoolsText.Go(SchoolsGame.Name(SchoolRules.CampusId)));
            }
            box.Row(SchoolsText.RowSeasonSoccer, Season(s, f, Sport.Soccer));
            box.Row(SchoolsText.RowSeasonHoops, Season(s, f, Sport.Hoops));
            box.Row(SchoolsText.RowTitles, SchoolsText.Fill(SchoolsText.ValTitles, "soccer", sp.Titles[0].ToString(Plain), "hoops", sp.Titles[1].ToString(Plain)),
                sp.Titles[0] + sp.Titles[1] > 0 ? CellTone.Green : CellTone.Plain);
            box.Row(SchoolsText.RowLastMatch, LastMatch(f));
            box.Row(SchoolsText.RowStyle, SchoolsText.Fill(SchoolsText.ValStyle, "soccer", SchoolsText.PlanName(SportRules.Style(f.Id, Sport.Soccer, season)),
                "hoops", SchoolsText.PlanName(SportRules.Style(f.Id, Sport.Hoops, season))));
        }

        /// <summary>A school's record in a sport this season in words: its points, its games and its place of twelve.</summary>
        public static string Season(SchoolState s, SchoolFile f, Sport sport)
        {
            int si = (int)sport;
            return SchoolsText.Fill(SchoolsText.ValSeason, "points", f.Sport.Points[si].ToString(Plain), "played", f.Sport.Played[si].ToString(Plain),
                "rank", SportRules.Position(s, f.Id, sport).ToString(Plain), "count", SchoolRules.Count.ToString(Plain));
        }

        /// <summary>A school's last match in words, or that it has played none.</summary>
        public static string LastMatch(SchoolFile f)
        {
            if (!SportRules.UnpackLast(f.Sport.Last, out int day, out Sport sport, out int other, out int goalsFor, out int goalsAgainst))
            {
                return SchoolsText.T(SchoolsText.ValNoMatch);
            }
            return SchoolsText.Fill(SchoolsText.ValLast, "sport", SchoolsText.SportName(sport), "school", SchoolsGame.Name(f.Id), "goals", goalsFor.ToString(Plain),
                "other", SchoolsGame.Name(other), "theirs", goalsAgainst.ToString(Plain), "day", day.ToString(Plain));
        }

        private static long Signed(long startPrices) => startPrices >= 0 ? SchoolsGame.Today(startPrices) : -SchoolsGame.Today(-startPrices);

        // A school the player runs: the levers the trusts pull by the rules, each a step within its bounds, and its name.
        private static void Running(InfoBox box, SchoolFile f, Action<Func<string>> act)
        {
            int id = f.Id;
            box.Section(SchoolsText.SecRunning);
            box.Line(SchoolsText.T(SchoolsText.LineYours), CellTone.Green);
            Pair(box, SchoolsText.ButtonFeeUp, () => SchoolsDirector.Fee(id, +1), SchoolsText.ButtonFeeDown, () => SchoolsDirector.Fee(id, -1), act);
            Pair(box, SchoolsText.ButtonClassOpen, () => SchoolsDirector.Class(id, +1), SchoolsText.ButtonClassClose, () => SchoolsDirector.Class(id, -1), act);
            Pair(box, SchoolsText.ButtonPayUp, () => SchoolsDirector.Pay(id, +1), SchoolsText.ButtonPayDown, () => SchoolsDirector.Pay(id, -1), act);
            Pair(box, SchoolsText.ButtonScholarUp, () => SchoolsDirector.Scholar(id, +1), SchoolsText.ButtonScholarDown, () => SchoolsDirector.Scholar(id, -1), act);
            if (SchoolsDirector.SportOn)
            {
                Pair(box, SchoolsText.ButtonFundUp, () => SchoolsDirector.SportFund(id, +1), SchoolsText.ButtonFundDown, () => SchoolsDirector.SportFund(id, -1), act);
                Pair(box, SchoolsText.ButtonSportScholarUp, () => SchoolsDirector.SportScholar(id, +1), SchoolsText.ButtonSportScholarDown, () => SchoolsDirector.SportScholar(id, -1), act);
            }
            int week = SchoolsGame.Day / 7;
            for (int n = 0; n < 3; n++)
            {
                int candidate = n;
                SchoolRules.Candidate(id, week, n, out int seed, out int skill);
                box.Line(SchoolsText.Fill(SchoolsText.LineCandidate, "name", SchoolsGame.Person(seed), "skill", skill.ToString(Plain),
                    "cost", SchoolsText.Money(SchoolsGame.Today(SchoolRules.HireCost(skill)))), skill > f.HeadSkill ? CellTone.Green : CellTone.Plain);
                InfoBox.Button(box.ButtonRow(), InfoBox.Additional, SchoolsText.ButtonHead, () => act(() => SchoolsDirector.Head(id, candidate)));
            }
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, SchoolsText.ButtonRename, () => act(() => SchoolsDirector.Rename(id)));
        }

        // Buying, selling and a trust's offer; never in a Going Public session. A school the player runs is sold, one for sale bought (each after the game's question);
        // another school says why it is not for sale.
        private static void Trade(InfoBox box, SchoolState s, SchoolFile f, Action<Func<string>> act)
        {
            int id = f.Id;
            box.Section(SchoolsText.SecTrade);
            box.Row(SchoolsText.RowWorth, SchoolsText.Money(SchoolsGame.Today(SchoolRules.Valuation(f))));
            if (SchoolsGame.InSession)
            {
                box.Line(SchoolsText.T(SchoolsText.LineSession), CellTone.Yellow);
                return;
            }
            if (f.Owner != SchoolOwner.Player)
            {
                if (!SchoolRules.ForSale(f, SchoolOwner.Player))
                {
                    int limit = SchoolRules.Def(id).Kind == SchoolKind.Trust ? SchoolRules.SaleNameTrust : SchoolRules.SaleNameCouncil;
                    box.Line(SchoolsText.Fill(SchoolsText.LineNotForSale, "name", (f.Reputation / 10).ToString(Plain), "limit", (limit / 10).ToString(Plain)), CellTone.Plain);
                    return;
                }
                string price = SchoolsText.Money(SchoolsGame.Today(SchoolRules.Asking(f)));
                if (f.Independent == 0 && SchoolRules.Def(id).Kind == SchoolKind.Council)
                {
                    box.Line(SchoolsText.Fill(SchoolsText.LineBuyCouncil, "price", price, "fee", SchoolsText.Money(SchoolsGame.Today(SchoolRules.ConvertFee)),
                        "places", Math.Min(SchoolRules.ConvertPlacesMost, SchoolRules.Def(id).Capacity / SchoolRules.ClassSize * SchoolRules.ClassSize).ToString(Plain)), CellTone.Plain);
                }
                else
                {
                    box.Line(SchoolsText.Fill(SchoolsText.LineBuy, "price", price), CellTone.Plain);
                }
                InfoBox.Button(box.ButtonRow(), InfoBox.Positive, SchoolsText.ButtonBuy, () => act(() => SchoolsDirector.AskBuy(id, () => act(() => SchoolsDirector.Buy(id)))));
                return;
            }
            if (id == SchoolRules.CampusId && s.OfferPrice > 0 && SchoolOwner.IsTrust(s.OfferBy))
            {
                box.Line(SchoolsText.Fill(SchoolsText.LineOffer, "trust", SchoolsText.Trust(s.OfferBy), "price", SchoolsText.Money(SchoolsGame.Today(s.OfferPrice * 1000L)),
                    "day", s.OfferEnd.ToString(Plain)), CellTone.Green);
                InfoBox.Button(box.ButtonRow(), InfoBox.Positive, SchoolsText.ButtonAccept, () => act(SchoolsDirector.Accept));
            }
            box.Line(SchoolsText.Fill(SchoolsText.LineSell, "price", SchoolsText.Money(SchoolsGame.Today(SchoolRules.SalePrice(f)))), CellTone.Plain);
            InfoBox.Button(box.ButtonRow(), InfoBox.Negative, SchoolsText.ButtonSell, () => act(() => SchoolsDirector.AskSell(id, () => act(() => SchoolsDirector.Sell(id)))));
        }

        // The player's children: each at Birchwood School or not, with the button that moves them; the way there.
        private static void Children(InfoBox box, SchoolState s, Action<Func<string>> act)
        {
            box.Section(SchoolsText.SecChildren);
            List<SchoolChild> kids = SchoolsDirector.Children();
            int shown = 0;
            for (int i = 0; i < kids.Count; i++)
            {
                SchoolChild k = kids[i];
                if (k.Grown || k.Age < SchoolRules.SchoolFrom || k.Age >= SchoolRules.SchoolTo)
                {
                    continue;
                }
                shown++;
                string name = k.Name;
                bool there = s.Children.Contains(SchoolStore.Clean(name));
                box.Line(SchoolsText.Fill(there ? SchoolsText.LineChildAt : SchoolsText.LineChildAway, "child", name), there ? CellTone.Green : CellTone.Plain);
                InfoBox.Button(box.ButtonRow(), there ? InfoBox.Negative : InfoBox.Positive, there ? SchoolsText.ButtonLeave : SchoolsText.ButtonEnrol,
                    () => act(() => there ? SchoolsDirector.Leave(name) : SchoolsDirector.Enrol(name)));
            }
            if (shown == 0)
            {
                box.Line(SchoolsText.T(SchoolsText.LineNoChildren), CellTone.Plain);
            }
            else if (!SchoolRules.HasPlace(s.Campus))
            {
                box.Line(SchoolsText.T(SchoolsText.LineFull), CellTone.Yellow);
            }
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, SchoolsText.ButtonGo, () => act(SchoolsDirector.Go));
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

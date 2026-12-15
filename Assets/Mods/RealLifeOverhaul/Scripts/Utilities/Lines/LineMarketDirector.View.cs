using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The Lines tab's reading of the market: the rows (tenders open, lines held, the last results) and the box for a row picked, as words and tones, built once for both interfaces so they say the
    /// same. Cost a frame: nothing; a page asks for them when it is written, and they allocate then, as the other tabs' pages do.
    /// </summary>
    public sealed partial class LineMarketDirector
    {
        /// <summary>The tab's headline: how many tenders are open and how many lines are held.</summary>
        public string Headline()
        {
            int open = 0, held = 0, today = LineMarketGame.Today;
            for (int i = 0; _file != null && i < _file.Tenders.Count; i++)
            {
                open += _file.Tenders[i].OpenOn(today) ? 1 : 0;
            }
            for (int i = 0; _file != null && i < _file.Lines.Count; i++)
            {
                held += _file.Lines[i].Ended ? 0 : 1;
            }
            return UtilitiesText.T("reallife_net_lines_headline", "open", LineMarketText.Whole(open), "held", LineMarketText.Whole(held));
        }

        /// <summary>The rows into <paramref name="into"/>: open tenders by closing day, lines held by end, then the last results, newest first.</summary>
        public void Rows(List<LineRowView> into)
        {
            into.Clear();
            if (_file == null)
            {
                return;
            }
            int heldFrom = 0;
            int today = LineMarketGame.Today, level = LineMarketGame.Level;
            for (int i = 0; i < _file.Tenders.Count; i++)
            {
                LineTender t = _file.Tenders[i];
                if (t.Closed)
                {
                    continue;
                }
                var row = new LineRowView { Id = "t|" + t.Id.ToString(Inv), Kind = LineRowKind.Tender };
                Fill(row, t, LineMarketRules.Lowest(t.Quotes), level);
                row.When = LineMarketText.Day(t.CloseDay);
                row.WhenDay = t.CloseDay;
                row.State = t.Bid != null ? UtilitiesText.T("reallife_net_lines_state_bid_in") : CompanyHere(t.District, today) ? UtilitiesText.T("reallife_net_lines_state_open_bid")
                    : UtilitiesText.T("reallife_net_lines_state_open_rivals");
                row.Tone = t.Bid != null ? LineTone.Green : CompanyHere(t.District, today) ? LineTone.Yellow : LineTone.Plain;
                into.Add(row);
            }
            SortByDay(into, 0, into.Count);
            heldFrom = into.Count;
            for (int i = 0; i < _file.Lines.Count; i++)
            {
                LineHeld l = _file.Lines[i];
                var row = new LineRowView
                {
                    Id = "l|" + l.TenderId.ToString(Inv), Kind = LineRowKind.Held, Buyer = LineMarketText.Buyer(l.Hall), District = LineMarketText.District(l.District),
                        Size = LineMarketText.Size(l.Step),
                    Mbps = LeasedLineCatalogue.Mbps[LeasedLineRules.Step(l.Step)], GoingMoney = (int)(LineMarketRules.MonthCents(l.Step, l.Share, level) / 100),
                        When = LineMarketText.Day(l.EndDay), WhenDay = l.EndDay, Ended = l.Ended
                };
                row.Going = LineMarketText.Price(l.Step, l.Share, level);
                row.State = l.Ended ? UtilitiesText.T("reallife_net_lines_state_ended") : today < l.LiveDay ? UtilitiesText.T("reallife_net_lines_state_going_live", "day",
                    LineMarketText.Day(l.LiveDay))
                    : UtilitiesText.T("reallife_net_lines_state_live");
                row.Tone = l.Ended ? LineTone.Plain : today < l.LiveDay ? LineTone.Yellow : LineTone.Green;
                into.Add(row);
            }
            SortHeld(into, heldFrom, into.Count);
            int shown = 0;
            for (int i = _file.Tenders.Count - 1; i >= 0 && shown < LineMarketCatalogue.ResultsShown; i--)
            {
                LineTender t = _file.Tenders[i];
                if (!t.Closed || t.Result.Winner == LineMarketCatalogue.Company && t.Bid != null)
                {
                    continue;   // a line the company won is shown as its line
                }
                var row = new LineRowView { Id = "r|" + t.Id.ToString(Inv), Kind = LineRowKind.Result };
                Fill(row, t, t.Result.Share, level);
                row.When = LineMarketText.Day(t.CloseDay);
                row.WhenDay = t.CloseDay;
                row.State = UtilitiesText.T(t.Bid != null ? "reallife_net_lines_state_lost" : "reallife_net_lines_state_settled", "winner", LineMarketText.Bidder(t.Result.Winner));
                row.Tone = t.Bid != null ? LineTone.Red : LineTone.Plain;
                into.Add(row);
                shown++;
            }
        }

        // A stable insertion sort of a block of rows by their day, the nearest first (a block is a dozen rows at most).
        private static void SortByDay(List<LineRowView> rows, int from, int to)
        {
            for (int i = from + 1; i < to; i++)
            {
                LineRowView r = rows[i];
                int j = i - 1;
                while (j >= from && rows[j].WhenDay > r.WhenDay)
                {
                    rows[j + 1] = rows[j];
                    j--;
                }
                rows[j + 1] = r;
            }
        }

        // The lines held: the live ones first by the day each ends, the nearest first, then the ended ones, the newest first (stable).
        private static void SortHeld(List<LineRowView> rows, int from, int to)
        {
            for (int i = from + 1; i < to; i++)
            {
                LineRowView r = rows[i];
                int j = i - 1;
                while (j >= from && LineMarketRules.HeldAfter(rows[j].Ended, rows[j].WhenDay, r.Ended, r.WhenDay))
                {
                    rows[j + 1] = rows[j];
                    j--;
                }
                rows[j + 1] = r;
            }
        }

        private static void Fill(LineRowView row, LineTender t, int share, int level)
        {
            row.Buyer = LineMarketText.Buyer(t.Hall);
            row.District = LineMarketText.District(t.District);
            row.Size = LineMarketText.Size(t.Step);
            row.Mbps = LeasedLineCatalogue.Mbps[LeasedLineRules.Step(t.Step)];
            row.Going = LineMarketText.Price(t.Step, share, level);
            row.GoingMoney = (int)(LineMarketRules.MonthCents(t.Step, share, level) / 100);
        }

        /// <summary>The box for a row picked (its id), or the tab's own when none: filled into <paramref name="box"/>.</summary>
        public void Box(string id, LineBoxView box)
        {
            box.Clear();
            if (RowBox(id, box))
            {
                if (_file != null && !Settings.UtilitiesLineMarket)
                {
                    box.Notes.Add(UtilitiesText.T("reallife_net_lines_box_off"));   // old rows stand after the option is off: the row says no new tender will come
                }
                return;
            }
            TabBox(box);
        }

        // The box of a tender, a line or a result; false when the id names none of them.
        private bool RowBox(string id, LineBoxView box)
        {
            int number = -1;
            if (_file != null && id != null && id.Length > 2 && id[1] == '|' && int.TryParse(id.Substring(2), System.Globalization.NumberStyles.Integer, Inv, out number))
            {
                if (id[0] == 't' || id[0] == 'r')
                {
                    LineTender t = _file.Find(number);
                    if (t != null)
                    {
                        TenderBox(t, box);
                        return true;
                    }
                }
                else if (id[0] == 'l')
                {
                    for (int i = 0; i < _file.Lines.Count; i++)
                    {
                        if (_file.Lines[i].TenderId == number)
                        {
                            HeldBox(_file.Lines[i], box);
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        private void TabBox(LineBoxView box)
        {
            Network n = Net;
            box.Title = UtilitiesText.T("reallife_net_lines_box_title");
            box.Intro = UtilitiesText.T("reallife_net_lines_box_intro");
            if (_file == null || !Settings.UtilitiesLineMarket)
            {
                box.Notes.Add(UtilitiesText.T("reallife_net_lines_box_off"));
                return;
            }
            if (n == null || !n.Running)
            {
                box.Notes.Add(UtilitiesText.T("reallife_net_lines_box_no_company"));
            }
            box.Notes.Add(UtilitiesText.T("reallife_net_lines_box_pick"));
            box.Notes.Add(UtilitiesText.T(DesksOn ? "reallife_net_lines_box_desk" : "reallife_net_lines_cannot_desks"));
        }

        private void TenderBox(LineTender t, LineBoxView box)
        {
            int today = LineMarketGame.Today, level = LineMarketGame.Level;
            string buyer = LineMarketText.Buyer(t.Hall), speed = LineMarketText.Size(t.Step), district = LineMarketText.District(t.District);
            box.Title = buyer;
            if (t.Closed)
            {
                box.Intro = UtilitiesText.T("reallife_net_lines_result_intro", "buyer", buyer, "speed", speed, "district", district, "winner", LineMarketText.Bidder(t.Result.Winner),
                    "price", LineMarketText.Price(t.Step, t.Result.Share, level), "day", LineMarketText.Day(t.CloseDay));
                box.Chip = UtilitiesText.T(t.Bid != null ? "reallife_net_lines_state_lost" : "reallife_net_lines_state_settled", "winner", LineMarketText.Bidder(t.Result.Winner));
                box.ChipTone = t.Bid != null ? LineTone.Red : LineTone.Plain;
            }
            else
            {
                box.Intro = UtilitiesText.T(t.Holder == LineMarketCatalogue.Company ? "reallife_net_lines_renewal_intro" : "reallife_net_lines_tender_intro", "buyer", buyer, "speed", speed,
                    "district", district, "day", LineMarketText.Day(t.CloseDay));
            }
            for (int i = 0; i < t.Quotes.Count; i++)
            {
                LineQuote q = t.Quotes[i];
                string who = LineMarketText.Bidder(q.Maker);
                box.Add(t.Closed && t.Result.Winner == q.Maker ? UtilitiesText.T("reallife_net_lines_chosen", "provider", who) : who,
                    UtilitiesText.T("reallife_net_lines_quote_value", "price", LineMarketText.Price(t.Step, q.Share, level), "days", LineMarketText.Whole(q.Days),
                        "uptime", LineMarketText.Uptime(q.Uptime)));
            }
            Network n = Net;
            bool could = !t.Closed && t.Bid == null && CompanyHere(t.District, today) && On;
            if (t.Bid != null)
            {
                LineBid b = t.Bid;
                string price = LineMarketText.Price(t.Step, b.Share, level);
                box.Add(UtilitiesText.T("reallife_net_lines_your_bid"), UtilitiesText.T("reallife_net_lines_bid_value", "price", price, "days", LineMarketText.Whole(b.Days),
                    "stance", LineMarketText.StanceName(b.Stance), "crew", LineMarketText.CrewName(b.Crew)), LineTone.Green);
                if (!t.Closed)
                {
                    int odds = LineMarketRules.Odds(t, b.Share, b.Days, b.Uptime, Trust(t.District, t.CloseDay));
                    box.Add(UtilitiesText.T("reallife_net_lines_your_odds"), UtilitiesText.T("reallife_net_lines_odds_value", "odds", LineMarketText.Whole(odds / 10)));
                }
                if (b.Floored)
                {
                    box.Notes.Add(UtilitiesText.T("reallife_net_lines_floor_note"));
                }
            }
            else if (could)
            {
                CostLines(t, box, level);
            }
            if (!t.Closed)
            {
                bool noDesks = could && !DesksOn;   // the bid is held at the desk: with Desk sessions off the rivals decide the tender, and the box says why
                could &= DesksOn;
                box.CanGo = could;
                if (could)
                {
                    box.Notes.Add(UtilitiesText.T("reallife_net_lines_box_desk"));
                }
                else if (noDesks)
                {
                    box.Notes.Add(UtilitiesText.T("reallife_net_lines_cannot_desks"));
                }
                else if (t.Bid == null)
                {
                    box.Notes.Add(UtilitiesText.T(n == null || !n.Running || !On ? "reallife_net_lines_cannot_company" : "reallife_net_lines_cannot_district", "district", district));
                }
                box.Chip = t.Bid != null ? UtilitiesText.T("reallife_net_lines_state_bid_in") : could ? UtilitiesText.T("reallife_net_lines_state_open_bid")
                    : UtilitiesText.T("reallife_net_lines_state_open_rivals");
                box.ChipTone = t.Bid != null ? LineTone.Green : could ? LineTone.Yellow : LineTone.Plain;
            }
        }

        // What the company carries a line for and what each stance would quote, keep and win with the standard crews.
        private void CostLines(LineTender t, LineBoxView box, int level)
        {
            box.Add(UtilitiesText.T("reallife_net_lines_cost"), UtilitiesText.T("reallife_net_lines_cost_value", "price", LineMarketText.Price(t.Step, LineMarketCatalogue.CostShare, level),
                "floor", LineMarketText.Price(t.Step, LineMarketRules.FloorShare, level)));
            int trust = Trust(t.District, t.CloseDay), lowest = LineMarketRules.Lowest(t.Quotes), uptime = LineProviderRules.UptimeAt(InternetCatalogue.OwnLineIndex,
                InternetCatalogue.Own.OutagePerMille);
            int days = LineMarketRules.CompanyDays(t.Step, LineMarketCatalogue.SoundCrew);
            for (int stance = 0; stance < LineMarketCatalogue.StanceShare.Length; stance++)
            {
                int share = LineMarketRules.CompanyShare(lowest, stance, out _);
                long kept = (LineMarketRules.MonthCents(t.Step, share, level) - LineMarketRules.MonthCents(t.Step, LineMarketCatalogue.CostShare, level)) / 100;
                box.Add(LineMarketText.StanceName(stance), UtilitiesText.T("reallife_net_lines_stance_value", "price", LineMarketText.Price(t.Step, share, level), "kept",
                    UtilitiesText.Money((float)kept),
                    "odds", LineMarketText.Whole(LineMarketRules.Odds(t, share, days, uptime, trust) / 10)));
            }
            if (t.Holder == LineMarketCatalogue.Company)
            {
                return;   // a renewal is already installed: no fee and no crews
            }
            for (int crew = 0; crew < 3; crew++)
            {
                box.Add(LineMarketText.CrewName(crew), UtilitiesText.T("reallife_net_lines_crew_value", "days", LineMarketText.Whole(LineMarketRules.CompanyDays(t.Step, crew)),
                    "fee", UtilitiesText.Money(LineMarketRules.FeeMoney(t.Step, level, LineMarketRules.CompanyFeeShare(crew))),
                    "cost", UtilitiesText.Money(LineMarketRules.InstallCostMoney(t.Step, level))));
            }
            int match = LineMarketRules.CompanyShare(lowest, LineMarketCatalogue.SoundStance, out _);   // a crew's wait is weighed by the buyer: the odds at the Match price, as the draw weighs them
            box.Notes.Add(UtilitiesText.T("reallife_net_lines_crew_odds_note", "fast", LineMarketText.Whole(LineMarketRules.Odds(t, match, LineMarketRules.CompanyDays(t.Step, 0), uptime, trust) / 10),
                "standard", LineMarketText.Whole(LineMarketRules.Odds(t, match, LineMarketRules.CompanyDays(t.Step, 1), uptime, trust) / 10),
                "economy", LineMarketText.Whole(LineMarketRules.Odds(t, match, LineMarketRules.CompanyDays(t.Step, 2), uptime, trust) / 10)));
        }

        private void HeldBox(LineHeld l, LineBoxView box)
        {
            int today = LineMarketGame.Today, level = LineMarketGame.Level;
            string buyer = LineMarketText.Buyer(l.Hall);
            box.Title = buyer;
            box.Intro = UtilitiesText.T("reallife_net_lines_held_intro", "buyer", buyer, "speed", LineMarketText.Size(l.Step), "district", LineMarketText.District(l.District),
                "price", LineMarketText.Price(l.Step, l.Share, level));
            box.Chip = l.Ended ? UtilitiesText.T("reallife_net_lines_state_ended") : today < l.LiveDay ? UtilitiesText.T("reallife_net_lines_state_going_live", "day", LineMarketText.Day(l.LiveDay))
                : UtilitiesText.T("reallife_net_lines_state_live");
            box.ChipTone = l.Ended ? LineTone.Plain : today < l.LiveDay ? LineTone.Yellow : LineTone.Green;
            box.Add(UtilitiesText.T("reallife_net_lines_row_live"), LineMarketText.Day(l.LiveDay));
            box.Add(UtilitiesText.T("reallife_net_lines_row_ends"), LineMarketText.Day(l.EndDay));
            box.Add(UtilitiesText.T("reallife_net_lines_row_taken"), UtilitiesText.Money((float)l.Taken));
            long price = LineMarketRules.MonthCents(l.Step, l.Share, level), cost = LineMarketRules.MonthCents(l.Step, LineMarketCatalogue.CostShare, level);
            box.Add(UtilitiesText.T("reallife_net_lines_row_cost"), UtilitiesText.Money(cost / 100f));
            box.Add(UtilitiesText.T("reallife_net_lines_row_kept"), UtilitiesText.Money((price - cost) / 100f), price >= cost ? LineTone.Green : LineTone.Red);
            if (!l.Ended && l.EndDay - today <= LineMarketCatalogue.OpenDays + 30)
            {
                box.Notes.Add(UtilitiesText.T("reallife_net_lines_ending_note", "day", LineMarketText.Day(l.EndDay)));
            }
        }

        /// <summary>Sets the destination at the headquarters (the game's marker, as the Tech app's Go to the desk does); false with the reason's key.</summary>
        public bool GoToDesk(out string why)
        {
            BuildingRegistration hq = LineMarketGame.Headquarters();
            why = hq == null ? "reallife_bb_no_hq" : null;
            if (hq != null && !LineMarketGame.GoToDesk(hq))
            {
                why = "reallife_net_lines_go_fail";
            }
            return why == null;
        }
    }
}

using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The Tech app's Startups and Funding tabs: the city's startups and the player's money in them, and the player's own firms with investors.</summary>
    public sealed partial class TechApp
    {
        private const int PageCap = 0, PageRaise = 1;
        private static readonly long[] FundSteps = { 1000000, 5000000, 25000000, 100000000 };   // cents at the start's prices
        private int _fundStep = 1;
        private readonly List<Person> _chiefs = new List<Person>(16);

        private TableSpec WriteStartups(InfoBox box, int day)
        {
            VentureFile v = _director.Ventures;
            if (v == null)
            {
                box.Title(TechText.T("reallife_roles_off_title"));
                box.Note(TechText.T("reallife_vc_off_body"));
                _picked = null;
                return TechColumns.Off;
            }
            Startup picked = null;
            TermDeal deal = int.TryParse(Picked(_picked, DealRow), out int dealId) && _director.Terms != null ? _director.Terms.Of(dealId) : null;
            string id = Picked(_picked, StartupRow);
            long invested = 0, value = 0;
            int holdings = 0;
            for (int i = 0; i < v.Startups.Count; i++)
            {
                Startup s = v.Startups[i];
                int share;
                long put;
                long mine = VentureRules.PlayerValue(s, out share, out put);
                bool known = s.Diligence || (s.Revealed & 1) != 0;
                long revenue = VentureRules.Shown(s, known);
                TableRow row = Row(StartupRow + s.Id);
                row.Set(0, s.Name);
                row.Set(1, TechText.VentureName((Venture)s.Sector));
                row.Set(2, TechText.RoundName((RoundStage)s.Stage), s.Stage);
                row.Set(3, TechText.Cents(_director.Level(revenue)) + (known ? string.Empty : " *"), _director.Level(revenue) / 100.0);
                Cents(row, 4, _director.Level(s.Post));
                row.Set(5, put > 0 ? TechText.Mille(share) : "-", share);
                Cents(row, 6, _director.Level(mine));
                row.Set(7, s.Ask != null ? TechText.T("reallife_vc_state_asks") : TechText.StartupStateName((StartupState)s.State),
                    s.Ask != null ? TableRow.Green : s.Alive ? TableRow.Plain : TableRow.Yellow);
                row.Kind = !s.Alive ? TechColumns.Closed : put > 0 ? TechColumns.Yours : s.Ask != null ? TechColumns.AsksYou : TechColumns.Others;
                if (put > 0)
                {
                    holdings++;
                    invested += put;
                    value += mine;
                }
                picked = id == s.Id.ToString() ? s : picked;
            }
            WriteDealRows(day);
            if (deal != null)
            {
                box.Title(deal.Firm);
                box.Subtitle(SaleTermText.KindWords(deal));
                WriteDeal(box, deal);
                InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_roles_button_back", () =>
                {
                    _picked = null;
                    Refresh();
                });
            }
            else if (picked != null)
            {
                WriteStartup(box, v, picked, day);
            }
            else
            {
                _picked = null;
                box.Title(TechText.T("reallife_vc_portfolio_title"));
                box.Line(TechText.Fill("reallife_vc_portfolio", "count", holdings.ToString(), "invested", TechText.Cents(_director.Level(invested)), "value", TechText.Cents(_director.Level(value)),
                    "hype", TechText.Mille(_director.HypeNow)));
                Fund fund = v.Fund;
                box.Line(fund.Open
                    ? TechText.Fill("reallife_vc_fund_line", "committed", TechText.Cents(_director.Level(fund.Committed)),
                        "cash", TechText.Cents(_director.Level(fund.Cash)), "invested", TechText.Cents(_director.Level(fund.Invested)),
                        "returned", TechText.Cents(_director.Level(fund.Returned)))
                    : TechText.T("reallife_vc_fund_none"));
                if (box.HasSelector)
                {
                    box.Selector(FundSteps.Length, _fundStep, i => TechText.T("reallife_vc_fund_step", "amount", TechText.Cents(_director.Level(FundSteps[i]))), i => Set(() => _fundStep = i));
                }
                Transform buttons = box.ButtonRow();
                long step = _director.Level(FundSteps[Mathf.Clamp(_fundStep, 0, FundSteps.Length - 1)]);
                InfoBox.Button(buttons, InfoBox.Positive, fund.Open ? "reallife_vc_button_fund_in" : "reallife_vc_button_fund_open", () => Do(() => _director.FundIn(step)));
                if (fund.Open && fund.Cash > 0)
                {
                    InfoBox.Button(buttons, InfoBox.Additional, "reallife_vc_button_fund_out", () => Do(() => _director.FundOut()));
                }
                Meta.Guide.Point(box, StartupsGuide);
            }
            return TechColumns.Startups;
        }

        // The deals of the terms of the player's sales, listed with the startups held: a stake kept, an earn-out waiting, shares locked, a contract run. Open ones only.
        private void WriteDealRows(int day)
        {
            TermFile terms = _director.Terms;
            for (int i = 0; terms != null && i < terms.Deals.Count; i++)
            {
                TermDeal d = terms.Deals[i];
                if (!d.Live || d.Kind == TermKind.Cash)
                {
                    continue;
                }
                TermWorld w = _director.TermWorldOf(d);
                long aim = SaleTermRules.Aim(d);
                long worth = d.Kind == TermKind.Slice ? SaleTermRules.SliceWorth(d) : d.Kind == TermKind.Shares ? d.Deferred : (d.EarnState == 0 ? d.Further : 0L)
                    + (d.Kind == TermKind.Boss ? d.Grant * Mathf.Max(0, d.Years - d.Vested) / Mathf.Max(1, d.Years) : 0L);
                TableRow row = Row(DealRow + d.Id);
                row.Set(0, d.Firm);
                row.Set(1, SaleTermText.KindWords(d));
                row.Set(2, TechText.Fill("reallife_terms_row_day", "day", (d.Kind == TermKind.Shares ? d.LockTo : d.Kind == TermKind.Earn ? d.Due : d.EndDay).ToString()));
                Cents(row, 3, _director.Level(SaleTermRules.Takings(d, w)));
                Cents(row, 4, _director.Level(d.Price));
                row.Set(5, d.Kind == TermKind.Slice ? TechText.Mille(d.Mille) : "-", d.Mille);
                Cents(row, 6, _director.Level(worth));
                row.Set(7, d.Kind == TermKind.Shares ? TechText.Fill("reallife_terms_row_locked", "days", SaleTermRules.LockLeft(d, day).ToString())
                    : d.Kind == TermKind.Slice ? TechText.T("reallife_terms_row_paying")
                    : d.Kind == TermKind.Boss && !d.Open ? TechText.T("reallife_terms_row_handing")
                    : d.Kind == TermKind.Boss && d.EarnState != 0 ? TechText.T("reallife_terms_row_contract")
                    : TechText.Fill("reallife_terms_row_target", "pct", TechText.Mille(aim > 0 ? (int)System.Math.Min(9990L, SaleTermRules.Progress(d, w) * 1000 / aim) : 0)),
                    d.Kind == TermKind.Boss && d.Strikes > 0 ? TableRow.Yellow : TableRow.Green);
                row.Kind = TechColumns.Yours;
            }
        }

        private void WriteStartup(InfoBox box, VentureFile v, Startup s, int day)
        {
            int id = s.Id;
            int share;
            long put;
            long mine = VentureRules.PlayerValue(s, out share, out put);
            bool known = s.Diligence || (s.Revealed & 1) != 0;
            box.Title(s.Name);
            box.Subtitle(TechText.VentureName((Venture)s.Sector));
            if (s.Ask != null)
            {
                box.Line(TechText.Fill("reallife_vc_startup_ask", "amount", TechText.Cents(_director.Level(s.Ask.Amount)),
                    "pre", TechText.Cents(_director.Level(s.Ask.Pre)), "share", TechText.Mille(s.Ask.EquityMille),
                    "day", s.Ask.Lapse.ToString()));
            }
            if (put > 0)
            {
                box.Line(TechText.Fill("reallife_vc_startup_yours", "share", TechText.Mille(share), "value", TechText.Cents(_director.Level(mine)), "invested", TechText.Cents(_director.Level(put))));
            }
            box.Line(TechText.Fill("reallife_vc_startup_line", "founder", s.Founder, "stage", TechText.RoundName((RoundStage)s.Stage), "founded", s.Founded.ToString(),
                "revenue", TechText.Cents(_director.Level(VentureRules.Shown(s, known))), "said", TechText.T(known ? "reallife_vc_startup_true" : "reallife_vc_startup_claimed"),
                "value", TechText.Cents(_director.Level(s.Post))));
            int runway = VentureRules.Runway(s.Cash, s.Burn, VentureRules.Takes(s));   // the cash moves by what the startup takes in, at the profit option
            box.Line(s.Diligence
                ? TechText.Fill("reallife_vc_startup_diligence", "quality",
                    TechText.T(s.Quality >= 700 ? "reallife_vc_quality_strong" : s.Quality >= 400 ? "reallife_vc_quality_fair" : "reallife_vc_quality_weak"),
                    "claim", TechText.Bp(s.ClaimBp), "runway", runway == int.MaxValue ? "-" : runway.ToString())
                : TechText.T("reallife_vc_startup_no_diligence", "fee", TechText.Cents(_director.Level(VentureCatalogue.DiligenceFee))));
            WriteStartupTerms(box, s);
            bool followOn = put > 0 && VentureRules.FollowOnOpen(s, day);   // once a round: gone when taken
            if (followOn)
            {
                box.Line(TechText.T("reallife_vc_startup_follow_on", "amount", TechText.Cents(_director.Level(VentureRules.FollowOnAmount(s)))));
            }
            Transform buttons = box.ButtonRow();
            if (s.Ask != null)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_vc_button_meet", () => Do(() => _director.MeetFounders(id)));
            }
            if (!s.Diligence && s.Alive)
            {
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_vc_button_diligence", () => Do(() => _director.Diligence(id)));
            }
            if (followOn)
            {
                Transform follow = box.ButtonRow();
                InfoBox.Button(follow, InfoBox.Positive, "reallife_vc_button_follow_angel", () => Do(() => _director.FollowOn(id, false)));
                if (_director.FundOpen)
                {
                    InfoBox.Button(follow, InfoBox.Positive, "reallife_vc_button_follow_fund", () => Do(() => _director.FollowOn(id, true)));
                }
            }
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "common_close", ClosePick);
            Meta.Guide.Point(box, StartupsGuide);
        }

        private TableSpec WriteFunding(InfoBox box, int day)
        {
            VentureFile v = _director.Ventures;
            if (v == null)
            {
                box.Title(TechText.T("reallife_roles_off_title"));
                box.Note(TechText.T("reallife_vc_off_body"));
                _picked = null;
                return TechColumns.Off;
            }
            IReadOnlyList<FirmPlace> firms = _director.FirmPlaces;
            FirmPlace picked = null;
            string offerOf = Picked(_picked, TechDirector.ExitRow);   // a notice of an offer (or of the way to the market) lands on the firm's page of exits
            if (offerOf != null)
            {
                _picked = CapRow + offerOf;
                _page = PageExits;
            }
            string id = Picked(_picked, CapRow);
            for (int i = 0; i < firms.Count; i++)
            {
                FirmPlace firm = firms[i];
                Cap c = v.CapOf(firm.File.Place);
                long profit = _director.FirmProfit(firm);
                long runway = profit < 0 ? VentureGame.Cash / -profit : -1;
                TableRow row = Row(CapRow + firm.File.Place);
                row.Set(0, firm.File.Name);
                TermDeal held = _director.ContractOf(firm.File.Place);
                row.Set(1, held != null ? TechText.T("reallife_terms_row_contract") : _director.IsSite(firm.File.Place) ? TechText.T("reallife_board_row_merged")
                    : c != null && c.Stage >= 0 ? TechText.RoundName((RoundStage)c.Stage) : TechText.T("reallife_vc_bootstrapped"),
                    c != null ? c.Stage : -1);
                int share = _director.OwnShare(firm.File.Place);
                row.Set(2, TechText.Mille(share), share);
                Cents(row, 3, c != null ? _director.Level(c.Post) : 0);
                long raised = 0;
                for (int h = 0; c != null && h < c.Holders.Count; h++)
                {
                    raised += c.Holders[h].Kind == (int)HolderKind.Vc ? c.Holders[h].Invested : 0;
                }
                Cents(row, 4, _director.Level(raised));
                row.Set(5, c != null ? c.VcSeats + " / " + c.BoardSeats : "-");
                Cents(row, 6, c != null && c.TargetMrr > 0 ? _director.Level(c.TargetMrr) : 0);
                row.Set(7, runway < 0 ? "-" : runway.ToString(), runway, runway >= 0 && runway < 60 ? TableRow.Red : TableRow.Plain);
                row.Set(8, c == null ? "-" : c.RaiseUntil > 0 ? TechText.T("reallife_vc_raising") : c.Pressure == 1 ? TechText.T("reallife_vc_warned")
                    : c.Pressure == 2 ? TechText.T("reallife_vc_replaced") : TechText.T("reallife_vc_steady"),
                    c != null && c.Pressure > 0 ? TableRow.Yellow : TableRow.Plain);
                picked = firm.File.Place == id ? firm : picked;
            }
            if (picked != null)
            {
                if (_director.IsSite(picked.File.Place))
                {
                    WriteCap(box, picked, day);   // its owners are on another firm's cap table: it has no raise, account or exits of its own
                }
                else if (_page == PageRaise)
                {
                    WriteRaise(box, picked, day);
                }
                else if (_page == PageBooks)
                {
                    WriteBooks(box, picked, day);
                }
                else if (_page == PageExits)
                {
                    WriteExits(box, picked);
                }
                else
                {
                    WriteCap(box, picked, day);
                }
            }
            else
            {
                _picked = null;
                box.Title(TechText.T("reallife_vc_funding_title"));
                box.Note(TechText.Fill("reallife_vc_funding_about", "days", VentureCatalogue.RaiseDays.ToString(),
                    "growth", TechText.Mille(VentureCatalogue.TargetGrowth), "target", VentureCatalogue.TargetDays.ToString()));
                Meta.Guide.Point(box, StartupsGuide);
            }
            return TechColumns.Funding;
        }

        private void WriteCap(InfoBox box, FirmPlace firm, int day)
        {
            string place = firm.File.Place;
            Cap c = _director.CapFor(place, false);
            TermDeal contract = _director.ContractOf(place);
            box.Title(TechText.T("reallife_vc_cap_title", "firm", firm.File.Name));
            long profit = _director.FirmProfit(firm);
            box.Line(profit < 0 ? TechText.Fill("reallife_vc_cap_burn", "burn", TechText.Cents(-profit), "days", (VentureGame.Cash / -profit).ToString())
                : TechText.T("reallife_vc_cap_profit", "profit", TechText.Cents(profit)));
            if (contract != null)
            {
                // from the day of the sale the firm is the buyer's in every figure: the cap table the sale ended shows the buyer, whole, and the player's run of it
                box.Row("reallife_vc_cap_holders", contract.Buyer + " " + TechText.Mille(1000));
                // once the contract is over there is no pay: the firm only waits to pass
                box.Line(contract.Open ? TechText.T("reallife_terms_cap_owner", "firm", firm.File.Name, "buyer", contract.Buyer) : _director.HandWaitWords(contract));
                Transform own = box.ButtonRow();
                InfoBox.Button(own, InfoBox.Additional, "reallife_exit_button_page", () =>
                {
                    _page = PageExits;
                    Refresh();
                });
                InfoBox.Button(own, InfoBox.Additional, "common_close", ClosePick);
                Meta.Guide.Point(box, StartupsGuide);
                return;
            }
            string main = _director.MainOf(place);
            if (main != null)
            {
                // the owners of a firm that merged into another are on that firm's cap table, and what is done with them is done on its page
                box.Row("reallife_vc_col_share", TechText.Mille(_director.OwnShare(place)));
                box.Line(TechText.Fill("reallife_board_why_site", "firm", firm.File.Name, "main", _director.SiteName(main)));
                Transform joint = box.ButtonRow();
                InfoBox.Button(joint, InfoBox.Positive, "reallife_board_btn_main", () =>
                {
                    _page = 0;
                    _picked = CapRow + main;
                    Refresh();
                });
                InfoBox.Button(joint, InfoBox.Additional, "common_close", ClosePick);
                Meta.Guide.Point(box, StartupsGuide);
                return;
            }
            if (c != null)
            {
                long total = System.Math.Max(1, c.Total);
                var words = new System.Text.StringBuilder(128);
                for (int i = 0; i < c.Holders.Count; i++)
                {
                    Holder h = c.Holders[i];
                    if (words.Length > 0)
                    {
                        words.Append(", ");
                    }
                    words.Append(FoundText.HolderName(h, _director.Foundings, place)).Append(' ').Append(TechText.Mille(VentureRules.ShareOf(h, total)));
                }
                box.Row("reallife_vc_cap_holders", words.ToString());
                string joined = _director.SiteNames(place);
                if (joined.Length > 0)
                {
                    box.Line(TechText.T("reallife_board_cap_sites", "firms", joined));
                }
                box.Line(TechText.Fill("reallife_vc_cap_board", "seats", c.BoardSeats.ToString(), "theirs", c.VcSeats.ToString(),
                    "target", TechText.Cents(_director.Level(c.TargetMrr)), "day", c.TargetDay.ToString(),
                    "now", TechText.Cents(_director.FirmMrr(place)), "misses", c.Misses.ToString()));
            }
            else
            {
                box.Line(TechText.T("reallife_vc_cap_all_yours"));
            }
            if (c != null)
            {
                WriteAccount(box, firm, c, day);
                WriteHeld(box, c);
            }
            // the chief executive: the player, or one of the firm's professionals
            _chiefs.Clear();
            IReadOnlyList<Person> people = _director.People;
            for (int i = 0; i < people.Count; i++)
            {
                if (people[i].File.Place == place && people[i].File.Level >= TalentCatalogue.Senior)
                {
                    _chiefs.Add(people[i]);
                }
            }
            string ceo = c != null ? c.Ceo : string.Empty;
            int at = 0;
            for (int i = 0; i < _chiefs.Count; i++)
            {
                at = _chiefs[i].File.Id == ceo ? i + 1 : at;
            }
            if (_chiefs.Count > 0)
            {
                box.Line(TechText.T("reallife_vc_chief_help"));
            }
            if (box.HasSelector && _chiefs.Count > 0)
            {
                box.Selector(_chiefs.Count + 1, at, i => TechText.T("reallife_vc_cap_chief", "name", i == 0 ? TechText.T("reallife_vc_holder_you") : _chiefs[i - 1].Name),
                    i => Do(() => _director.SetChief(place, i == 0 ? string.Empty : _chiefs[i - 1].File.Id)));
            }
            Transform buttons = box.ButtonRow();
            InfoBox.Button(buttons, InfoBox.Positive, "reallife_vc_button_raise_page", () =>
            {
                _page = PageRaise;
                Refresh();
            });
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_vc_button_options", () => Do(() => _director.GrantOptions(place)));
            if (c != null && StartupMoney.Has(c))
            {
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_vc_button_books", () =>
                {
                    _page = PageBooks;
                    Refresh();
                });
            }
            Transform more = box.ButtonRow();
            InfoBox.Button(more, InfoBox.Additional, "reallife_exit_button_page", () =>
            {
                _page = PageExits;
                Refresh();
            });
            if (c != null && c.VcSeats > 0)
            {
                InfoBox.Button(more, InfoBox.Additional, "reallife_exit_button_sell", () => Do(() => _director.OpenExits(place)));
            }
            InfoBox.Button(more, InfoBox.Additional, "reallife_vc_button_listing", () => Do(() => _director.PrepareListing(place)));
            InfoBox.Button(more, InfoBox.Additional, "common_close", ClosePick);
            Meta.Guide.Point(box, StartupsGuide);
        }

        private void WriteRaise(InfoBox box, FirmPlace firm, int day)
        {
            string place = firm.File.Place;
            Cap c = _director.CapFor(place, false);
            box.Title(TechText.T("reallife_vc_raise_title", "firm", firm.File.Name));
            bool raising = c != null && c.RaiseUntil != 0;
            box.Line(raising ? TechText.Fill("reallife_vc_raise_on", "day", c.RaiseUntil.ToString(), "met", c.Meetings.ToString(), "most", VentureCatalogue.VcMeetingsMost.ToString())
                : TechText.Fill("reallife_vc_raise_about", "days", VentureCatalogue.RaiseDays.ToString(), "meetings", VentureCatalogue.VcMeetingsMost.ToString()));
            if (c != null && c.Bridge > 0)
            {
                box.Line(TechText.T("reallife_vc_bridge_owed", "amount", TechText.Cents(_director.Level(c.Bridge))));
            }
            Transform buttons = box.ButtonRow();
            if (!raising)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_vc_button_raise", () => Do(() => _director.StartRaise(place)));
            }
            else if (c.Meetings < VentureCatalogue.VcMeetingsMost)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_vc_button_meet_vc", () => Do(() => _director.MeetVc(place)));
            }
            if (c != null && c.VcSeats > 0 && c.Bridge == 0)
            {
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_vc_button_bridge", () => Do(() => _director.TakeBridge(place)));
            }
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_roles_button_back", () =>
            {
                _page = PageCap;
                Refresh();
            });
            for (int i = 0; c != null && i < c.Sheets.Count; i++)
            {
                TermSheet t = c.Sheets[i];
                int index = i;
                box.Line(TechText.Fill("reallife_vc_sheet_line", "vc", VentureCatalogue.Firms[TalentCatalogue.Clamp(t.Vc, 0, VentureCatalogue.FirmCount - 1)].Name,
                    "amount", TechText.Cents(_director.Level(t.Amount)),
                    "pre", TechText.Cents(_director.Level(t.Pre)), "share", TechText.Mille(t.EquityMille),
                        "board", TechText.T(t.Board ? "reallife_vc_sheet_board" : "reallife_vc_sheet_no_board"), "day", t.Lapse.ToString()));
                WriteOffer(box, firm, c, t);
                InfoBox.Button(box.ButtonRow(), InfoBox.Positive, "reallife_vc_button_take_sheet", () => GameConfirm.Show("reallife_vc_confirm_sheet_title", "reallife_vc_confirm_sheet_body",
                    () => UiClone.Safe(() => Do(() => _director.TakeSheet(place, index))), null, null, null, true, false));
            }
            Meta.Guide.Point(box, StartupsGuide);
        }
    }
}

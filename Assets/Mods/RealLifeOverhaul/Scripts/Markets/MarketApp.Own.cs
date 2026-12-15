using System;
using System.Collections.Generic;
using System.Globalization;
using Localizor;
using RealLifeOverhaul.GameUi;
using UI;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Markets
{
    /// <summary>Part of the Stocks app: the player's own company, on its way to the market and listed, and the founder's ticket.</summary>
    public sealed partial class MarketApp
    {
        public const int OwnPage = -2;   // a company's page is its id, the index's IndexPage
        private const string OwnRow = "own:";
        private const string ListingGuideTitle = "reallife_meta_title_markets_listing";   // the Guide's page the company's pages point to

        private ListingDraft Draft => _director.Draft;   // the prospectus being written: the offer, the least price and the name, one for every place that shows it
        private OwnSide _ownSide;
        private long _ownQty = 1000;
        private int _ownView;           // the table: 0 what it takes or the register, 1 the books or the results

        private enum OwnSide { Buy = 0, Sell = 1 }

        private static readonly string[] OwnSideKeys = { "reallife_lst_side_buy", "reallife_lst_side_sell" };
        private static readonly string[] WalkKeys = { "reallife_lst_walk_low", "reallife_lst_walk_mid", "reallife_lst_walk_any" };
        private static readonly string[] WayViews = { "reallife_lst_view_needs", "reallife_lst_view_books" };
        private static readonly string[] ListedViews = { "reallife_lst_view_register", "reallife_lst_view_results" };

        // The table the page shows, and the choice of it at the head of the box.
        private TableSpec View(InfoBox box, bool listed)
        {
            string[] views = listed ? ListedViews : WayViews;
            box.Selector(views.Length, _ownView, i => MarketText.T(views[i]), i => UiClone.Safe(() =>
            {
                _ownView = i;
                Refresh();
            }));
            return listed ? (_ownView == 0 ? MarketTables.ListingRegister : MarketTables.ListingResults) : (_ownView == 0 ? MarketTables.ListingNeeds : MarketTables.ListingBooks);
        }

        private void OwnButton(InfoBox box)
        {
            Stock own = _director.MyCompany;
            ListingFile f = _director.Listing;
            if (f == null || (own == null && !Settings.MarketsListing && f.Stage == ListingStage.None))
            {
                return;
            }
            Transform row = box.ButtonRow();
            InfoBox.Button(row, InfoBox.Additional, own != null ? "reallife_lst_open_listed" : "reallife_lst_open_way", () => UiClone.Safe(() =>
            {
                OpenPage(OwnPage);
                Refresh();
            }));
        }

        private TableSpec WriteListing(InfoBox box, MarketState s)
        {
            Stock own = _director.MyCompany;
            ListingFile f = s.Listing;
            if (own != null)
            {
                box.Title(own.Name);
                box.Subtitle(own.Ticker);
                TableSpec listed = View(box, true);
                WriteListed(box, s, own, f);
                return listed;
            }
            box.Title(MarketText.T("reallife_lst_title"));
            TableSpec spec = View(box, false);
            if (_director.CompanyAside)
            {
                box.Line(MarketText.T("reallife_lst_aside"), CellTone.Yellow);
            }
            bool all = _director.Requirements(out Requirement[] r);
            if (_ownView == 0)
            {
                WriteRequirements(r, s.YearDays);
            }
            else
            {
                WriteBooks(f, s.Day, s.YearDays);
            }
            box.Chip(ListingText.Stage(f.Stage));
            box.Section("reallife_ibox_sec_listing");
            box.Line(MarketText.Fill("reallife_lst_box_stage", "stage", ListingText.Stage(f.Stage)));
            if (!Settings.MarketsListing && f.Stage == ListingStage.None)
            {
                box.Line(MarketText.T("reallife_lst_box_off"), CellTone.Yellow);
                BackRow(box);
                Meta.Guide.Point(box, ListingGuideTitle);
                return spec;
            }
            if (f.Fees > 0)
            {
                box.Line(MarketText.Fill("reallife_lst_box_fees", "amount", MarketText.Money(f.Fees)));
            }
            switch (f.Stage)
            {
                case ListingStage.None:
                {
                    int met = 0;
                    for (int i = 0; i < r.Length; i++)
                    {
                        met += r[i].Met ? 1 : 0;
                    }
                    box.Line(MarketText.Fill("reallife_lst_box_met", "met", met.ToString(), "count", r.Length.ToString()));
                    bool ready = ListingBook.ReadyForAdvisers(r);
                    long fee = _director.Retainer();
                    box.Line(MarketText.Fill(ready ? "reallife_lst_box_advisers" : "reallife_lst_box_not_ready", "amount", MarketText.Money(fee)));
                    if (ready && PaperDesk.AtDesk)
                    {
                        box.Note(PaperDeskUi.Where());   // the advisers are engaged at the Exchange House's desk
                    }
                    Transform row = box.ButtonRow();
                    if (ready && PaperDesk.AtDesk)
                    {
                        InfoBox.Button(row, InfoBox.Positive, PaperDesk.GoKey, () => UiClone.Safe(() => PaperDeskUi.Go()));
                    }
                    else if (ready)
                    {
                        InfoBox.Button(row, InfoBox.Positive, "reallife_lst_engage", () => UiClone.Safe(() => Step(_director.Engage())));
                    }
                    InfoBox.Button(row, InfoBox.Negative, "reallife_mkt_back", () => UiClone.Safe(ClosePage));
                    break;
                }
                case ListingStage.Advised:
                {
                    box.Line(MarketText.Fill("reallife_lst_box_advised", "day", f.AdvisedDay.ToString()));
                    if (f.AuditDay > 0 && (f.Findings & ListingBook.Qualifying) != 0)
                    {
                        box.Line(MarketText.Fill("reallife_lst_box_qualified", "found", ListingText.Findings(f.Findings)));
                    }
                    box.Line(MarketText.Fill("reallife_lst_box_audit_fee", "amount", MarketText.Money(_director.AuditFee()), "days", ListingCatalogue.AuditDays.ToString()));
                    if (PaperDesk.AtDesk)
                    {
                        box.Note(PaperDeskUi.Where());   // the audit is ordered at the Exchange House's desk
                    }
                    Transform row = box.ButtonRow();
                    if (PaperDesk.AtDesk)
                    {
                        InfoBox.Button(row, InfoBox.Positive, PaperDesk.GoKey, () => UiClone.Safe(() => PaperDeskUi.Go()));
                    }
                    else
                    {
                        InfoBox.Button(row, InfoBox.Positive, "reallife_lst_audit", () => UiClone.Safe(() => Step(_director.OrderAudit())));
                    }
                    InfoBox.Button(row, InfoBox.Additional, "reallife_lst_withdraw", () => UiClone.Safe(Withdraw));
                    InfoBox.Button(row, InfoBox.Negative, "reallife_mkt_back", () => UiClone.Safe(ClosePage));
                    break;
                }
                case ListingStage.Auditing:
                {
                    box.Line(MarketText.Fill("reallife_lst_box_auditing", "day", f.AuditDone.ToString()));
                    Transform row = box.ButtonRow();
                    InfoBox.Button(row, InfoBox.Additional, "reallife_lst_withdraw", () => UiClone.Safe(Withdraw));
                    InfoBox.Button(row, InfoBox.Negative, "reallife_mkt_back", () => UiClone.Safe(ClosePage));
                    break;
                }
                case ListingStage.Audited:
                    WriteOffer(box, s, f, all);
                    break;
                case ListingStage.Building:
                {
                    box.Line(MarketText.Fill("reallife_lst_box_book", "name", f.Name, "share", MarketText.Percent(f.FloatBp), "low", MarketText.Price(f.LowCents), "high",
                        MarketText.Price(f.HighCents), "day", f.BookEnd.ToString()));
                    box.Line(MarketText.Fill("reallife_lst_box_least", "price", MarketText.Price(f.WalkCents)));
                    Transform row = box.ButtonRow();
                    InfoBox.Button(row, InfoBox.Additional, "reallife_lst_withdraw", () => UiClone.Safe(Withdraw));
                    InfoBox.Button(row, InfoBox.Negative, "reallife_mkt_back", () => UiClone.Safe(ClosePage));
                    break;
                }
                case ListingStage.Priced:
                {
                    long raised = MarketTrading.Value(f.NewShares, f.PriceCents, false);
                    box.Line(MarketText.Fill("reallife_lst_box_priced", "price", MarketText.Price(f.PriceCents), "day", f.ListDay.ToString(), "amount",
                        MarketText.Money(raised)));
                    BackRow(box);
                    break;
                }
                default:
                    BackRow(box);
                    break;
            }
            if (f.Stage == ListingStage.None)
            {
                box.Note(MarketText.T("reallife_lst_box_steps"));   // the way in one line, under the buttons
            }
            Meta.Guide.Point(box, ListingGuideTitle);
            return spec;
        }

        private void BackRow(InfoBox box)
        {
            InfoBox.Button(box.ButtonRow(), InfoBox.Negative, "reallife_mkt_back", () => UiClone.Safe(ClosePage));
        }

        // A clean audit in hand: the offer to be made, its name, share and least price, and what it comes to.
        private void WriteOffer(InfoBox box, MarketState s, ListingFile f, bool all)
        {
            ListingDraft draft = Draft;
            string name = draft.NameOr(f.Name);
            box.Line(MarketText.Fill("reallife_lst_box_audited", "day", f.AuditDay.ToString(), "until",
                (f.AuditDay + Math.Max(1, s.YearDays * ListingCatalogue.AuditValidQuarters / 4)).ToString()));
            box.Selector(ListingCatalogue.FloatSteps.Length, draft.FloatAt, i => MarketText.Fill("reallife_lst_float", "share", MarketText.Percent(ListingCatalogue.FloatSteps[i])),
                i => UiClone.Safe(() =>
            {
                draft.SetFloatAt(i);
                Refresh();
            }));
            box.Selector(WalkKeys.Length, draft.Walk, i => MarketText.T(WalkKeys[i]), i => UiClone.Safe(() =>
            {
                draft.SetWalk(i);
                Refresh();
            }));
            // What the prospectus would say; nothing is changed until it is published.
            int floatBp = draft.FloatBp;
            ListingBook.OfferRange(_director.Worth(), floatBp, Prices.Level / 1000.0, out long founder, out long offered, out int low, out int high);
            box.Line(MarketText.Fill("reallife_lst_box_offer", "name", name, "count", Count(offered), "share", MarketText.Percent(floatBp), "low", MarketText.Price(low), "high",
                MarketText.Price(high)));
            long raised = MarketTrading.Value(offered, (low + high) / 2, false);
            box.Line(MarketText.Fill("reallife_lst_box_raise", "amount", MarketText.Money(raised), "fees", MarketText.Money(ListingBook.Underwriting(raised, Prices.Level / 1000.0)
                + ListingBook.ListingFee((founder + offered) * ((low + high) / 200.0), Prices.Level / 1000.0)), "stake", MarketText.Percent(10000 - floatBp)));
            if (floatBp > 5000)
            {
                box.Line(MarketText.Fill("reallife_lst_box_control", "threshold", MarketText.Percent(ListingCatalogue.TakeoverThresholdBp)));
            }
            if (all && PaperDesk.AtDesk)
            {
                box.Note(PaperDeskUi.Where());   // the prospectus is filed at the Exchange House's desk, with the offer chosen here
            }
            Transform row = box.ButtonRow();
            if (all && PaperDesk.AtDesk)
            {
                InfoBox.Button(row, InfoBox.Positive, PaperDesk.DraftKey, () => UiClone.Safe(() => PaperDeskUi.Go()));   // the draft is the director's, kept as it changes
            }
            else if (all)
            {
                string least = draft.Walk == 0 ? MarketText.Price(low)
                    : draft.Walk == 1 ? MarketText.Price(ListingBook.Step((low + high) * 0.5, false)) : MarketText.T("reallife_lst_walk_any");
                InfoBox.Button(row, InfoBox.Positive, "reallife_lst_publish", () => UiClone.Safe(() => Publish(name, draft.WalkValue, least)));
            }
            AskName(row, name);
            InfoBox.Button(row, InfoBox.Negative, "reallife_lst_withdraw", () => UiClone.Safe(Withdraw));
            BackRow(box);
        }

        private void AskName(Transform row, string name)
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            if (uis == null || uis.textInputUi == null)
            {
                return;
            }
            InfoBox.Button(row, InfoBox.Additional, "reallife_lst_name", () => GameUi.TextBox.Ask("reallife_lst_name_placeholder", "common_confirm",
                text => UiClone.Safe(() =>
            {
                string typed = MarketStore.Clean((text ?? string.Empty).Trim());
                if (typed.Length < 2)
                {
                    Notifications.ShowError("reallife_lst_note_name_short", null, false);
                    return;
                }
                Draft.SetName(typed);
                Refresh();
            }), null, name ?? string.Empty, false, 32));
        }

        private void Publish(string name, int walk, string least)
        {
            GameConfirm.Show("reallife_lst_confirm_publish".Localize(new { name }),
                "reallife_lst_confirm_publish_body".Localize(new { name, share = MarketText.Percent(Draft.FloatBp), days = ListingCatalogue.BookDays.ToString(), least }),
                () => UiClone.Safe(() => Step(_director.Publish(name, Draft.FloatBp, walk))), null, "reallife_lst_publish", "common_cancel", false, false);
        }

        private void Withdraw()
        {
            GameConfirm.Show("reallife_lst_confirm_withdraw", "reallife_lst_confirm_withdraw_body", () => UiClone.Safe(() =>
            {
                _director.Withdraw();
                Refresh();
            }), null, "reallife_lst_withdraw", "common_cancel", false, true);
        }

        // The answer to a step: a refusal is a notification with the reason.
        private void Step(OwnWhy why)
        {
            if (why != OwnWhy.None)
            {
                Notifications.Show(NotificationType.Error, "reallife_lst_note_not_done", new Dictionary<string, string> { { "why", ListingText.Why(why) } }, 8f, null, null, true,
                    false);
            }
            Refresh();
        }

        private void WriteRequirements(Requirement[] r, int year)
        {
            for (int i = 0; i < r.Length; i++)
            {
                TableRow row = Row(OwnRow, i);
                row.Pick = false;
                row.Set(0, ListingText.Need(i));
                row.Set(1, Figure(r[i], r[i].Needed, year));
                row.Set(2, Figure(r[i], r[i].Has, year));
                row.Set(3, MarketText.T(r[i].Met ? "reallife_lst_met" : "reallife_lst_not_met"), r[i].Met ? TableRow.Green : TableRow.Red);
            }
        }

        internal static string Figure(in Requirement r, long value, int year)
        {
            switch (r.Which)
            {
                case ListingBook.NeedYears:
                    return MarketText.Fill("reallife_lst_years", "years", (value / (double)Math.Max(8, year)).ToString("0.0", CultureInfo.CurrentCulture));
                case ListingBook.NeedTurnover:
                case ListingBook.NeedProfit:
                    return MarketText.Large(value);
                case ListingBook.NeedAudit:
                    return MarketText.T(value > 0 ? "reallife_lst_yes" : "reallife_lst_no");
                default:
                    return value.ToString(CultureInfo.CurrentCulture);
            }
        }

        // The company's books, newest first.
        private void WriteBooks(ListingFile f, int day, int year)
        {
            for (int i = f.Books.Count - 1; i >= 0; i--)
            {
                BookQuarter q = f.Books[i];
                TableRow row = Row(OwnRow, 100 + i);
                row.Pick = false;
                int y = MarketCatalogue.FloorDiv(q.Quarter, 4);
                row.Set(0, MarketText.Fill("reallife_lst_books_quarter", "quarter", (q.Quarter - y * 4 + 1).ToString(), "year", (y + 1).ToString())
                           + (q.Quarter == MarketCatalogue.QuarterOf(day, year) ? "  <size=80%>" + MarketText.T("reallife_lst_books_running") + "</size>" : string.Empty));
                row.Set(1, MarketText.Large(q.Revenue));
                row.Set(2, MarketText.Large(q.Profit), q.Profit < 0 ? TableRow.Red : TableRow.Plain);
                row.Set(3, MarketText.Fill("reallife_lst_books_days", "days", q.Days.ToString()));
            }
        }

        private void WriteListed(InfoBox box, MarketState s, Stock k, ListingFile f)
        {
            OwnListing o = k.Own;
            int bp = MarketHistory.DayMoveBp(k);
            box.Chip(MarketText.Change(bp), bp > 0 ? CellTone.Green : bp < 0 ? CellTone.Red : CellTone.Plain);
            box.Section("reallife_ibox_sec_now");
            box.Line(MarketText.Fill("reallife_lst_box_price", "price", MarketText.Price(k.Last), "change", MarketText.Change(bp), "worth", MarketText.Large(k.MarketValue)));
            box.Line(MarketText.Fill("reallife_lst_box_stake", "count", Count(o.Founder), "share", MarketText.Percent(o.StakeBp(k)), "worth",
                MarketText.Large(o.Founder * (k.Last / 100.0))));
            box.Line(MarketText.Fill("reallife_lst_box_reserve", "each", MarketText.Price((int)Math.Round(o.Rps * 100.0)), "amount",
                MarketText.Large(Math.Max(0.0, o.Rps) * o.Others(k))));
            box.Line(SectorLine(s, k));
            if (o.Board)
            {
                int at = Array.IndexOf(ListingCatalogue.PaySteps, o.PayBp);
                box.Selector(ListingCatalogue.PaySteps.Length, at < 0 ? 0 : at, i => MarketText.Fill("reallife_lst_pay", "share", MarketText.Percent(ListingCatalogue.PaySteps[i]),
                    "fair", MarketText.Percent(ListingCatalogue.PayRefBp)), i => UiClone.Safe(() => Step(_director.Ask(OwnAction.Pay, ListingCatalogue.PaySteps[i]))));
            }
            else
            {
                box.Line(MarketText.Fill("reallife_lst_box_board_lost", "share", MarketText.Percent(o.PayBp), "payout", MarketText.Percent(ListingCatalogue.BoardPayoutBp)));
            }
            box.Line(Coming(s, k));
            if (o.ActBp > 0)
            {
                box.Line(MarketText.Fill("reallife_lst_box_activist", "stake", MarketText.Percent(o.ActBp), "demand", ListingText.Demand(o.ActDemand), "day", o.ActDay.ToString()));
            }
            if (k.BidCents > 0)
            {
                box.Line(MarketText.Fill(ListingVotes.CanWin(k) ? "reallife_lst_box_bid_can" : "reallife_lst_box_bid_cannot", "price", MarketText.Price(k.BidCents), "day",
                    k.BidEndDay.ToString(), "threshold", MarketText.Percent(ListingCatalogue.TakeoverThresholdBp)));
            }
            else if (o.Votes != 0)
            {
                box.Line(MarketText.Fill("reallife_lst_box_votes", "result", ListingText.Meeting(o.Votes), "against", MarketText.Percent(o.VotesAgainstBp)));
            }
            Transform row = box.ButtonRow();
            InfoBox.Button(row, InfoBox.Positive, "reallife_lst_trade", () => UiClone.Safe(() =>
            {
                OpenPage(k.Id);
                Refresh();
            }));
            if (o.Board)
            {
                AskValue(row, InfoBox.Additional, "reallife_lst_dividend", "reallife_lst_dividend_placeholder", true, false, cents => Step(_director.Ask(OwnAction.Dividend, cents)));
            }
            InfoBox.Button(row, InfoBox.Negative, "reallife_mkt_back", () => UiClone.Safe(ClosePage));
            if (o.Board)
            {
                Transform board = box.ButtonRow();
                AskValue(board, InfoBox.Positive, "reallife_lst_buyback", "reallife_mkt_shares_placeholder", false, false, n => Confirm(k, OwnAction.BuyBack, n));
                AskValue(board, InfoBox.Additional, "reallife_lst_issue", "reallife_mkt_shares_placeholder", false, false, n => Confirm(k, OwnAction.Issue, n));
                InfoBox.Button(board, InfoBox.Negative, "reallife_lst_private", () => UiClone.Safe(() => Confirm(k, OwnAction.Private, 0)));
            }
            Meta.Guide.Point(box, ListingGuideTitle);
            if (_ownView == 0)
            {
                WriteRegister(k);
            }
            else
            {
                WriteResults(k);
            }
        }

        private static readonly int[] TopSectors = new int[3], TopBps = new int[3];   // SectorLine's scratch

        // The sector it is listed in, what it earns in lately and when the sector is next reviewed.
        internal static string SectorLine(MarketState s, Stock k)
        {
            string sector = MarketText.Sector(k.Sector), day = ListingSector.NextReview(s.Day, s.YearDays).ToString();
            int n = ListingSector.Top(k.Own, TopSectors, TopBps);
            string line = n == 0 ? MarketText.Fill("reallife_lst_box_sector_plain", "sector", sector, "day", day)
                : MarketText.Fill("reallife_lst_box_sector", "sector", sector, "mix", Shares(n), "day", day);
            return line + " " + SeenLine(k, sector);
        }

        // What the last review saw (each sector's share of the takings) and what a change of sector needs, so a company that is not moving can see why.
        private static string SeenLine(Stock k, string sector)
        {
            string need = ((int)Math.Round(ListingSector.LeadShare * 100.0)).ToString();
            int seen = ListingSector.SeenTop(k.Own, TopSectors, TopBps);
            if (seen == 0)
            {
                return MarketText.Fill("reallife_lst_box_seen_none", "sector", sector, "need", need);
            }
            string line = MarketText.Fill("reallife_lst_box_seen", "day", k.Own.SeenDay.ToString(), "seen", Shares(seen), "sector", sector, "need", need);
            if (ListingSector.SeenShort(k.Own, (int)k.Sector, out int leader, out int gap))
            {
                line += " " + MarketText.Fill("reallife_lst_box_seen_short", "leader", MarketText.Sector((MarketSector)leader), "gap", (gap / 100).ToString(), "need", need);
            }
            return line;
        }

        private static string Shares(int n)
        {
            var mix = new System.Text.StringBuilder(64);
            for (int i = 0; i < n; i++)
            {
                mix.Append(i > 0 ? ", " : string.Empty).Append(MarketText.Sector((MarketSector)TopSectors[i])).Append(' ').Append(MarketText.Percent(TopBps[i]));
            }
            return mix.ToString();
        }

        // What is coming: the dividend proposed, the results, the closed time, the lock-up, the yearly meeting.
        private static string Coming(MarketState s, Stock k)
        {
            OwnListing o = k.Own;
            string closed = ListingRules.Closed(k, s.Day, s.YearDays)
                ? MarketText.Fill("reallife_lst_closed_until", "day", ListingRules.OpensAgain(k, s.Day, s.YearDays).ToString())
                : MarketText.T("reallife_lst_open_now");
            string proposed = o.ProposedCents > 0 ? MarketText.Price(Math.Min(o.ProposedCents, ListingRules.Most(o))) : MarketText.T("reallife_lst_none");
            string text = MarketText.Fill("reallife_lst_box_coming", "proposed", proposed, "results", k.ResultsDay > 0 ? k.ResultsDay.ToString() : "-", "closed", closed);
            if (s.Day < o.LockDay)
            {
                text += " " + MarketText.Fill("reallife_lst_box_lockup", "day", o.LockDay.ToString());
            }
            if (o.AgmDay > 0)
            {
                text += " " + MarketText.Fill("reallife_lst_box_meeting", "day", o.AgmDay.ToString());
            }
            return text;
        }

        private void WriteRegister(Stock k)
        {
            OwnListing o = k.Own;
            long investor = k.Shares * o.ActBp / 10000L;
            long others = Math.Max(0L, o.Others(k) - investor);
            Holder(0, MarketText.T("reallife_lst_holder_you"), o.Founder, k);
            if (investor > 0)
            {
                Holder(1, MarketText.Fill("reallife_lst_holder_investor", "demand", ListingText.Demand(o.ActDemand)), investor, k);
            }
            Holder(2, MarketText.T("reallife_lst_holder_others"), others, k);
        }

        private void WriteResults(Stock k)
        {
            for (int i = k.Results.Count - 1; i >= 0; i--)
            {
                QuarterResult r = k.Results[i];
                TableRow row = Row(OwnRow, 10 + i);
                row.Pick = false;
                int y = MarketCatalogue.FloorDiv(r.Quarter, 4);
                row.Set(0, MarketText.Fill("reallife_lst_books_quarter", "quarter", (r.Quarter - y * 4 + 1).ToString(), "year", (y + 1).ToString()));
                row.Set(1, MarketText.Large(r.RevenueK * 1000.0));
                row.Set(2, MarketText.Large(r.ProfitK * 1000.0), r.ProfitK < 0 ? TableRow.Red : TableRow.Plain);
                row.Set(3, r.DpsCents > 0 ? MarketText.Fill("reallife_lst_dividend_paid", "amount", MarketText.Price(r.DpsCents)) : "-");
            }
        }

        private void Holder(int index, string who, long shares, Stock k)
        {
            TableRow row = Row(OwnRow, index);
            row.Pick = false;
            row.Set(0, who);
            row.Set(1, Count(shares));
            row.Set(2, MarketText.Percent(k.Shares > 0 ? (int)(shares * 10000L / k.Shares) : 0));
            row.Set(3, MarketText.Large(shares * (k.Last / 100.0)));
        }

        // A buy-back, new shares or taking the company private, put to the player with what it comes to before it is asked.
        private void Confirm(Stock k, OwnAction action, long shares)
        {
            OwnQuote q = _director.Quote(action, shares);
            if (q.Why != OwnWhy.None)
            {
                Step(q.Why);
                return;
            }
            string title = action == OwnAction.BuyBack ? "reallife_lst_confirm_buyback" : action == OwnAction.Issue ? "reallife_lst_confirm_issue" : "reallife_lst_confirm_private";
            GameConfirm.Show(title.Localize(new { name = k.Name }),
                (title + "_body").Localize(new
                {
                    count = Count(q.Shares), price = MarketText.Price(q.Cents), value = MarketText.Money(q.Value), reserve = MarketText.Money(q.Reserve), fee = MarketText.Money(q.Fee),
                    total = MarketText.Money(Math.Abs(q.Total))
                }),
                () => UiClone.Safe(() => Step(_director.Ask(action, shares))), null, "common_confirm", "common_cancel", false, action == OwnAction.Private);
        }

        private void WriteOwnTicket(InfoBox box, MarketState s, Stock k)
        {
            OwnListing o = k.Own;
            box.Title(k.Name);
            box.Subtitle(k.Ticker);
            Quote q = MarketTrading.QuoteOf(s, k, s.Phase);
            int move = MarketHistory.DayMoveBp(k);
            box.Chip(MarketText.Change(move), move > 0 ? CellTone.Green : move < 0 ? CellTone.Red : CellTone.Plain);
            box.Section("reallife_ibox_sec_quote");
            box.RowPair("reallife_ibox_bid", MarketText.Price(q.Bid), "reallife_ibox_ask", MarketText.Price(q.Ask));
            box.Note(MarketText.Fill("reallife_mkt_ticket_quote", "bid", MarketText.Price(q.Bid), "ask", MarketText.Price(q.Ask), "last", MarketText.Price(k.Last), "change",
                MarketText.Change(move)));
            bool closed = ListingRules.Closed(k, s.Day, s.YearDays);
            if (closed || s.Day < o.LockDay)
            {
                box.Line(closed ? MarketText.Fill("reallife_lst_ticket_closed", "day", ListingRules.OpensAgain(k, s.Day, s.YearDays).ToString())
                    : MarketText.Fill("reallife_lst_ticket_lockup", "day", o.LockDay.ToString()), CellTone.Yellow);
            }
            box.Section("reallife_ibox_sec_order");
            box.Line(MarketText.Fill("reallife_lst_ticket_held", "count", Count(o.Founder), "share", MarketText.Percent(o.StakeBp(k))));
            box.Selector(OwnSideKeys.Length, (int)_ownSide, i => MarketText.T(OwnSideKeys[i]), i => UiClone.Safe(() =>
            {
                _ownSide = (OwnSide)i;
                Refresh();
            }));
            Transform typed = box.ButtonRow();
            AskNumber(typed, InfoBox.Additional, MarketText.Fill("reallife_mkt_ticket_shares", "count", Count(_ownQty)), "reallife_mkt_shares_placeholder", false, value =>
            {
                _ownQty = Math.Max(1, value);
            });
            long shares = _ownSide == OwnSide.Buy ? _ownQty : -_ownQty;
            OwnQuote e = _director.Quote(OwnAction.Deal, shares);
            if (e.Why == OwnWhy.None)
            {
                box.Line(MarketText.Fill(shares > 0 ? "reallife_lst_ticket_cost" : "reallife_lst_ticket_brings", "price", MarketText.Price(e.Cents), "value", MarketText.Money(e.Value),
                    "reserve", MarketText.Money(e.Reserve), "fee", MarketText.Money(e.Fee), "total", MarketText.Money(Math.Abs(e.Total))));
            }
            else
            {
                box.Line(ListingText.Why(e.Why), CellTone.Red);
            }
            Transform buttons = box.ButtonRow();
            Stock company = k;
            InfoBox.Button(buttons, InfoBox.Positive, shares > 0 ? "reallife_mkt_buy" : "reallife_mkt_sell", () => UiClone.Safe(() => ConfirmDeal(company, shares)));
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_lst_open_listed", () => UiClone.Safe(() =>
            {
                OpenPage(OwnPage);
                Refresh();
            }));
            InfoBox.Button(buttons, InfoBox.Negative, "reallife_mkt_back", () => UiClone.Safe(ClosePage));
            if (!closed && s.Day >= o.LockDay)
            {
                box.Note(MarketText.Fill("reallife_lst_ticket_rules", "days", Math.Max(1, s.YearDays / ListingCatalogue.ShortSwingYearShare).ToString()));
            }
            Meta.Guide.Point(box, ListingGuideTitle);
        }

        private void ConfirmDeal(Stock k, long shares)
        {
            OwnQuote q = _director.Quote(OwnAction.Deal, shares);
            if (q.Why != OwnWhy.None)
            {
                Step(q.Why);
                return;
            }
            GameConfirm.Show((shares > 0 ? "reallife_lst_confirm_buy" : "reallife_lst_confirm_sell").Localize(new { name = k.Name }),
                "reallife_lst_confirm_deal_body".Localize(new
                {
                    count = Count(q.Shares), price = MarketText.Price(q.Cents), value = MarketText.Money(q.Value), reserve = MarketText.Money(q.Reserve), fee = MarketText.Money(q.Fee),
                    total = MarketText.Money(Math.Abs(q.Total)), days = Math.Max(1, _director.State.YearDays / ListingCatalogue.ShortSwingYearShare).ToString()
                }),
                () => UiClone.Safe(() => Step(_director.Ask(OwnAction.Deal, shares))), null, shares > 0 ? "reallife_mkt_buy" : "reallife_mkt_sell", "common_cancel", false, shares < 0);
        }

        // The founder's shares as the "held" figure of their own company on the Companies tab.
        private long HeldOrFounder(MarketState s, Stock k)
        {
            return k.Own != null && _director.Engine != null && _director.Engine.Mine(k) ? k.Own.Founder : s.Held(k.Id);
        }
    }
}

using System;
using System.Collections.Generic;
using Localizor;
using RealLifeOverhaul.GameUi;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Part of the tech director: the player's tech firms' papers at the Exchange House's desk. A firm ready for the market is a line that opens a
    /// page of the stock market's largest banks, each with its retainer; a press asks the game's question and then does what the firm's Exits page
    /// does (<see cref="ExitBankers"/>). A firm on its way or listed is a note. Greyed lines carry the director's own refusal in its own words.
    /// Nothing per frame: built when the desk opens and after each signature.
    /// </summary>
    public sealed partial class TechDirector
    {
        /// <summary>The firms' lines for the desk (page 0: a line a firm; page n: the banks for firm n - 1); false for a page there is none of.</summary>
        public bool PaperOffers(int page, List<PaperOffer> into)
        {
            if (page < 0 || page > _firms.Count)
            {
                return false;
            }
            if (_exits == null || Save == null)
            {
                return page == 0;
            }
            if (page > 0)
            {
                FirmPlace firm = _firms[page - 1];
                FirmExit now = _exits.Exit(firm.File.Place, false);
                if (now != null && (now.Listed || now.OnTheWay))
                {
                    return false;   // the firm has engaged its bankers or listed: that page is gone, and the first page says where it stands
                }
                IReadOnlyList<string> banks = ExitBanks();
                long worth = ListValueOf(firm), fee = ExitRules.Retainer(worth);   // asked once, for the fee and the last refusal: it walks a year of statements
                string refusal = ExitBankersWhy(firm, now, ListMonthOf(firm))   // the same refusals the Exits page's button and ExitBankers make
                                 ?? (worth <= 0 ? TechText.T("reallife_exit_refuse_not_ready") : null);
                if (refusal == null && VentureGame.Cash < Level(fee))
                {
                    refusal = TechText.Fill("reallife_xh_firm_bank_nomoney", "fee", TechText.Cents(Level(fee)), "cash", TechText.Cents(VentureGame.Cash));
                }
                for (int b = 0; b < banks.Count; b++)
                {
                    into.Add(new PaperOffer
                    {
                        Id = b,
                        Name = TechText.Fill("reallife_xh_firm_bank", "bank", banks[b], "firm", firm.File.Name),
                        Detail = TechText.Fill("reallife_xh_firm_bank_detail", "fee", TechText.Cents(Level(fee)), "firm", firm.File.Name),
                        Figure = TechText.Cents(Level(fee)),
                        Enabled = refusal == null,
                        Why = refusal ?? string.Empty,
                        ButtonKey = "reallife_xh_button_engage"
                    });
                }
                return true;
            }
            for (int i = 0; i < _firms.Count; i++)
            {
                FirmPlace firm = _firms[i];
                FirmExit e = _exits.Exit(firm.File.Place, false);
                if (e != null && e.Listed)
                {
                    into.Add(new PaperOffer { Id = i, Note = true, Name = TechText.Fill("reallife_xh_firm_listed", "firm", firm.File.Name), Detail = TechText.T("reallife_xh_firm_listed_detail") });
                }
                else if (e != null && e.OnTheWay)
                {
                    into.Add(new PaperOffer
                    {
                        Id = i, Note = true, Name = TechText.Fill("reallife_xh_firm_way", "firm", firm.File.Name, "bank", e.BankName),
                        Detail = TechText.Fill(e.Stage == ListStage.Roadshow ? "reallife_xh_firm_way_roadshow" : "reallife_xh_firm_way_bankers", "day", e.PriceDay.ToString())
                    });
                }
                else
                {
                    long mrr = ListMonthOf(firm);
                    string why = ExitBankersWhy(firm, e, mrr);
                    into.Add(new PaperOffer
                    {
                        Id = i, Opens = i + 1,
                        Name = TechText.Fill("reallife_xh_firm_bankers", "firm", firm.File.Name),
                        Detail = TechText.Fill("reallife_xh_firm_bankers_detail", "month", TechText.Cents(Level(mrr)), "least", TechText.Cents(Level(ExitCatalogue.ListMrrLeast))),
                        Figure = TechText.Cents(Level(mrr)),
                        Enabled = why == null,
                        Why = why ?? string.Empty,
                        ButtonKey = "reallife_xh_button_open"
                    });
                }
            }
            return true;
        }

        // Why a firm cannot start the way to the market, in words; null when it can. The tests ExitBankers makes before it takes the retainer, without its notices, but for
        // the firm's worth: that walks the year's statements of every business, so it is asked on the one firm's own page and at its signature, never for every firm in a list.
        private string ExitBankersWhy(FirmPlace firm, FirmExit e, long mrr)
        {
            string place = firm.File.Place;
            if (firm.Reg == null)
            {
                return TechText.T("reallife_exit_refuse_not_ready");
            }
            TermDeal contract = ContractOf(place);
            if (contract != null)
            {
                return TechText.Fill("reallife_terms_why_contract", "firm", firm.File.Name, "buyer", contract.Buyer);
            }
            if (IsSite(place))
            {
                return TechText.Fill("reallife_board_why_site", "firm", firm.File.Name, "main", SiteMain(place));   // it lists with the firm whose cap table it is on
            }
            Cap listing = _venture.CapOf(place);
            int owed = ExitStockRules.ListBlocked(listing);
            if (owed != ExitStockRules.BlockedNone)
            {
                return TechText.Fill(owed == ExitStockRules.BlockedTaken ? "reallife_exit_refuse_taken" : "reallife_exit_refuse_ladder", "firm", firm.File.Name,
                    "amount", TechText.Cents(listing != null ? Level(listing.Acc.Taken) : 0L));
            }
            if (e != null ? !ExitRules.ListReady(mrr, e) : mrr < ExitCatalogue.ListMrrLeast)
            {
                return TechText.Fill("reallife_exit_market_not_ready", "least", TechText.Cents(Level(ExitCatalogue.ListMrrLeast)), "now", TechText.Cents(Level(mrr)), "firm", firm.File.Name);
            }
            return null;
        }

        /// <summary>A line pressed (page n, a bank): the game's question with the firm's retainer, then what the Exits page's button does; <paramref name="again"/> when it is over.</summary>
        public void PaperSign(int page, int id, Action again)
        {
            FirmPlace firm = page > 0 && page <= _firms.Count ? _firms[page - 1] : null;
            IReadOnlyList<string> banks = ExitBanks();
            if (firm == null || _exits == null || id < 0 || id >= banks.Count)
            {
                again?.Invoke();
                return;
            }
            string place = firm.File.Place, bank = banks[id];
            string fee = TechText.Cents(Level(ExitRules.Retainer(ListValueOf(firm))));
            GameConfirm.Show("reallife_xh_confirm_bankers_title".Localize(new { firm = firm.File.Name, bank }),
                "reallife_xh_confirm_bankers_body".Localize(new { firm = firm.File.Name, bank, fee }), () =>
                {
                    try
                    {
                        ExitBankers(place, id);
                    }
                    catch (Exception e)
                    {
                        Logger?.Error(e);
                    }
                    again?.Invoke();
                }, () => again?.Invoke(), "reallife_xh_button_engage", "common_cancel", false, false);
        }
    }
}

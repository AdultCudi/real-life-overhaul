using System;
using System.Collections.Generic;
using Localizor;
using RealLifeOverhaul.GameUi;
using UI.Notification;

namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// Part of the market director: the player's papers at the Exchange House's desk. The prospectus being written (<see cref="Draft"/>) is the
    /// director's, so the old Stocks page, the RLO interface's sheet and the desk all read the one; the desk's lines are the stage of the way
    /// to the market (advisers, audit, prospectus) and the bank's listing, each greyed with the director's own refusal in its own words, and a
    /// press asks the game's question and then does exactly what the page's button does. Nothing per frame: built when the desk opens and after
    /// each signature.
    /// </summary>
    public sealed partial class MarketDirector
    {
        // The desk's numbers; a float step adds its place to the last.
        private const int PaperEngage = 1, PaperAudit = 2, PaperProspectus = 3, PaperBankOpen = 4, PaperWaiting = 5, PaperBankFloat = 100;
        private const int PaperBankPage = 1;                                                                                              // the page of the bank's six offers

        /// <summary>The prospectus being written: the share offered, the least price and the name, kept for the session (never saved).</summary>
        public ListingDraft Draft { get; } = new ListingDraft();

        /// <summary>The company's and the bank's lines for the desk; false for a page there is none of.</summary>
        public bool PaperOffers(int page, List<PaperOffer> into)
        {
            if (page != 0 && page != PaperBankPage)
            {
                return false;
            }
            if (!Running)
            {
                return page == 0;
            }
            if (page == PaperBankPage)
            {
                BankFloats(into);
                return true;
            }
            CompanyLines(into);
            BankLine(into);
            return true;
        }

        // The way to the market by its stage: the next paper is a line with its button, a stage that waits is a note with its day.
        private void CompanyLines(List<PaperOffer> into)
        {
            ListingFile f = Listing;
            Stock own = MyCompany;
            if (f == null)
            {
                return;
            }
            if (own != null)
            {
                into.Add(PaperNote(PaperWaiting, MarketText.Fill("reallife_xh_co_listed", "name", own.Name, "price", MarketText.Price(own.Last)), MarketText.T("reallife_xh_co_listed_detail")));
                return;
            }
            if (CompanyAside)
            {
                into.Add(PaperNote(PaperWaiting, MarketText.T("reallife_xh_co_aside"), MarketText.T("reallife_xh_co_aside_detail")));
                return;
            }
            switch (f.Stage)
            {
                case ListingStage.None:
                    AddEngage(into, f);
                    break;
                case ListingStage.Advised:
                    AddAudit(into);
                    AddProspectus(into, f, OwnWhy.NotReady);
                    break;
                case ListingStage.Auditing:
                    into.Add(PaperNote(PaperWaiting, MarketText.Fill("reallife_xh_co_auditing", "day", f.AuditDone.ToString()), MarketText.T("reallife_xh_co_auditing_detail")));
                    break;
                case ListingStage.Audited:
                    AddProspectus(into, f, PublishWhy());
                    break;
                case ListingStage.Building:
                    into.Add(PaperNote(PaperWaiting, MarketText.Fill("reallife_xh_co_book", "name", f.Name, "day", f.BookEnd.ToString()),
                        MarketText.Fill("reallife_xh_co_book_detail", "share", MarketText.Percent(f.FloatBp), "low", MarketText.Price(f.LowCents), "high", MarketText.Price(f.HighCents))));
                    break;
                case ListingStage.Priced:
                    into.Add(PaperNote(PaperWaiting, MarketText.Fill("reallife_xh_co_priced", "name", f.Name, "price", MarketText.Price(f.PriceCents)),
                        MarketText.Fill("reallife_xh_co_priced_detail", "day", f.ListDay.ToString())));
                    break;
            }
        }

        // One reading of the player's facts (a walk over every registration of the city) answers the requirements, the fee and the refusal.
        private void AddEngage(List<PaperOffer> into, ListingFile f)
        {
            ListingFacts facts = Facts();
            Requirement[] r = _requirements;
            ListingBook.Requirements(f, facts, Save.Day, Year, Level, r);
            int met = 0;
            for (int i = 0; i < r.Length; i++)
            {
                met += r[i].Met ? 1 : 0;
            }
            long fee = ListingBook.Retainer(Worth(f, facts.Debt), Level);
            OwnWhy why = EngageWhy(r);
            if (why == OwnWhy.None && _engine.Wallet.Cash < fee)
            {
                why = OwnWhy.NoMoney;
            }
            into.Add(new PaperOffer
            {
                Id = PaperEngage,
                Name = MarketText.T("reallife_xh_co_advisers"),
                Detail = MarketText.Fill("reallife_xh_co_advisers_detail", "fee", MarketText.Money(fee), "met", met.ToString(), "count", r.Length.ToString()),
                Figure = MarketText.Money(fee),
                Enabled = why == OwnWhy.None,
                Why = why != OwnWhy.None ? ListingText.Why(why) : string.Empty,
                ButtonKey = "reallife_xh_button_engage"
            });
        }

        private void AddAudit(List<PaperOffer> into)
        {
            long fee = AuditFee();
            OwnWhy why = AuditWhy();
            if (why == OwnWhy.None && _engine.Wallet.Cash < fee)
            {
                why = OwnWhy.NoMoney;
            }
            into.Add(new PaperOffer
            {
                Id = PaperAudit,
                Name = MarketText.T("reallife_xh_co_audit"),
                Detail = MarketText.Fill("reallife_xh_co_audit_detail", "fee", MarketText.Money(fee), "days", ListingCatalogue.AuditDays.ToString()),
                Figure = MarketText.Money(fee),
                Enabled = why == OwnWhy.None,
                Why = why != OwnWhy.None ? ListingText.Why(why) : string.Empty,
                ButtonKey = "reallife_xh_button_audit"
            });
        }

        private void AddProspectus(List<PaperOffer> into, ListingFile f, OwnWhy why)
        {
            Named(f);   // the company's name is read into the file first
            ListingDraft draft = Draft;
            string name = draft.NameOr(f.Name);
            into.Add(new PaperOffer
            {
                Id = PaperProspectus,
                Name = MarketText.T("reallife_xh_co_prospectus"),
                Detail = MarketText.Fill("reallife_xh_co_prospectus_detail", "name", name, "share", MarketText.Percent(draft.FloatBp), "least", MarketText.T(WalkWords[draft.Walk]),
                    "days", ListingCatalogue.BookDays.ToString()),
                Figure = MarketText.Percent(draft.FloatBp),
                Enabled = why == OwnWhy.None,
                Why = why == OwnWhy.NotReady && f.Stage != ListingStage.Audited ? MarketText.T("reallife_xh_co_audit_first") : why != OwnWhy.None ? ListingText.Why(why) : string.Empty,
                ButtonKey = "reallife_xh_button_file"
            });
        }

        private static readonly string[] WalkWords = { "reallife_lst_walk_low", "reallife_lst_walk_mid", "reallife_lst_walk_any" };

        // The bank: its listing is opened here, a stage that waits or has come is a note.
        private void BankLine(List<PaperOffer> into)
        {
            if (!BankRuns)
            {
                return;
            }
            BankFloat b = BankFloat;
            BankFacts facts = BankNow();
            if (b == null)
            {
                return;
            }
            if (b.Stage == BankStage.Advised)
            {
                into.Add(PaperNote(PaperWaiting, MarketText.Fill("reallife_xh_bank_book", "bank", facts.Name, "day", b.PriceDay.ToString()),
                    MarketText.Fill("reallife_xh_bank_book_detail", "share", MarketText.Percent(b.FloatBp), "low", MarketText.Price(b.LowCents), "high", MarketText.Price(b.HighCents))));
                return;
            }
            if (b.Stage == BankStage.Listed && BankStock != null)
            {
                into.Add(PaperNote(PaperWaiting, MarketText.Fill("reallife_xh_bank_listed", "bank", facts.Name, "price", MarketText.Price(BankStock.Last)),
                    MarketText.T("reallife_xh_bank_listed_detail")));
                return;
            }
            BankWhy why = BankWhyNow(out double worth);
            long retainer = BankRetainer(worth);
            if (why == BankWhy.None && _engine.Wallet.Cash < retainer)
            {
                why = BankWhy.NoMoney;
            }
            into.Add(new PaperOffer
            {
                Id = PaperBankOpen, Opens = PaperBankPage,
                Name = MarketText.Fill("reallife_xh_bank_list", "bank", facts.Name),
                Detail = MarketText.Fill("reallife_xh_bank_list_detail", "fee", MarketText.Money(retainer), "days", ListingCatalogue.BookDays.ToString()),
                Figure = MarketText.Money(retainer),
                Enabled = why == BankWhy.None,
                Why = why != BankWhy.None ? ExtrasText.Why(why) : string.Empty,
                ButtonKey = "reallife_xh_button_open"
            });
        }

        // The bank's second page: one line a step of the share offered.
        private void BankFloats(List<PaperOffer> into)
        {
            BankFacts facts = BankNow();
            BankWhy why = BankWhyNow(out double worth);
            long retainer = BankRetainer(worth);
            if (why == BankWhy.None && _engine.Wallet.Cash < retainer)
            {
                why = BankWhy.NoMoney;
            }
            for (int i = 0; i < ExtrasCatalogue.BankFloatSteps.Length; i++)
            {
                int bp = ExtrasCatalogue.BankFloatSteps[i];
                into.Add(new PaperOffer
                {
                    Id = PaperBankFloat + i,
                    Name = MarketText.Fill("reallife_xh_bank_float", "share", MarketText.Percent(bp), "bank", facts.Name),
                    Detail = MarketText.Fill("reallife_xh_bank_float_detail", "fee", MarketText.Money(retainer), "days", ListingCatalogue.BookDays.ToString()),
                    Figure = MarketText.Percent(bp),
                    Enabled = why == BankWhy.None,
                    Why = why != BankWhy.None ? ExtrasText.Why(why) : string.Empty,
                    ButtonKey = "reallife_xh_button_engage"
                });
            }
        }

        // ---- the register: the companies that came to the market, as the market's own news keeps them (a week deep, never saved)

        /// <summary>How many pieces of news the market holds (oldest first); 0 while it is not running.</summary>
        public int PaperNewsCount => Running && _engine.State != null ? _engine.State.News.Count : 0;

        /// <summary>How many stocks that are listed now came to the market on <paramref name="day"/>, from the stocks' own saved day; -1 while the market is not running.</summary>
        public int PaperListedOn(int day)
        {
            MarketState s = Running ? _engine.State : null;
            if (s == null)
            {
                return -1;
            }
            int n = 0;
            for (int i = 0; i < s.Stocks.Count; i++)
            {
                n += s.Stocks[i].Listed && s.Stocks[i].ListedDay == day ? 1 : 0;
            }
            return n;
        }

        /// <summary>True when news number <paramref name="index"/> is a company coming to the market whose stock is still listed (an announcement of a later day is not).</summary>
        public bool PaperIsListing(int index)
        {
            MarketState s = _engine != null ? _engine.State : null;
            if (s == null || index < 0 || index >= s.News.Count)
            {
                return false;
            }
            MarketNews n = s.News[index];
            return n.Kind == MarketNewsKind.Listing && n.A > 0 && s.Stock(n.Stock) != null;
        }

        /// <summary>The register's line for news number <paramref name="index"/>: its name, ticker and price, and the day; a bank says it was chartered and listed.</summary>
        public PaperOffer PaperRegisterLine(int index)
        {
            MarketNews n = _engine.State.News[index];
            Stock k = _engine.State.Stock(n.Stock);
            bool bank = k != null && k.Sector == MarketSector.Banks;
            bool today = Save != null && n.Day == Save.Day;
            string name = k != null ? k.Name : string.Empty, ticker = k != null ? k.Ticker : string.Empty;
            return PaperNote(PaperWaiting + index + 1,
                MarketText.Fill(bank ? "reallife_xh_reg_bank" : "reallife_xh_reg_listed", "name", name, "ticker", ticker, "price", MarketText.Price(n.A)),
                MarketText.Fill(!today ? "reallife_xh_reg_detail" : PaperDesk.CrowdNow ? "reallife_xh_reg_detail_today" : "reallife_xh_reg_detail_quiet", "day", n.Day.ToString()));
        }

        private static PaperOffer PaperNote(int id, string name, string detail)
        {
            return new PaperOffer { Id = id, Note = true, Name = name, Detail = detail };
        }

        /// <summary>A line pressed: the game's question with the page's own texts, then what the page's button does; <paramref name="again"/> when it is over.</summary>
        public void PaperSign(int page, int id, Action again)
        {
            Action done = again;
            if (!Running)
            {
                Notifications.Show(NotificationType.Warning, "reallife_lst_why_not_listed", null, 8f, null, null, true, false);
                done?.Invoke();
                return;
            }
            if (page == PaperBankPage && id >= PaperBankFloat && id < PaperBankFloat + ExtrasCatalogue.BankFloatSteps.Length)
            {
                SignBank(ExtrasCatalogue.BankFloatSteps[id - PaperBankFloat], done);
                return;
            }
            switch (id)
            {
                case PaperEngage:
                    Sign("reallife_xh_confirm_engage_title".Localize(new { fee = MarketText.Money(Retainer()) }),
                        "reallife_xh_confirm_engage_body".Localize(new { fee = MarketText.Money(Retainer()) }),
                        "reallife_xh_button_engage", () => Refused(Engage()), done);
                    break;
                case PaperAudit:
                    Sign("reallife_xh_confirm_audit_title".Localize(new { fee = MarketText.Money(AuditFee()) }),
                        "reallife_xh_confirm_audit_body".Localize(new { fee = MarketText.Money(AuditFee()), days = ListingCatalogue.AuditDays.ToString() }), "reallife_xh_button_audit",
                        () => Refused(OrderAudit()), done);
                    break;
                case PaperProspectus:
                    SignProspectus(done);
                    break;
                default:
                    done?.Invoke();
                    break;
            }
        }

        private void SignProspectus(Action done)
        {
            ListingFile f = Listing;
            OwnWhy why = PublishWhy();
            if (f == null || why != OwnWhy.None)
            {
                Refused(why);
                done?.Invoke();
                return;
            }
            Worth();
            ListingDraft draft = Draft;
            string name = MarketStore.Clean(draft.NameOr(f.Name).Trim());
            if (name.Length < 2)
            {
                Notifications.ShowError("reallife_lst_note_name_short", null, false);
                done?.Invoke();
                return;
            }
            int floatBp = draft.FloatBp, walk = draft.WalkValue;
            ListingBook.OfferRange(Worth(), floatBp, Level, out long _, out long _, out int low, out int high);
            string least = draft.Walk == 0 ? MarketText.Price(low) : draft.Walk == 1 ? MarketText.Price(ListingBook.Step((low + high) * 0.5, false)) : MarketText.T("reallife_lst_walk_any");
            Sign("reallife_lst_confirm_publish".Localize(new { name }),
                "reallife_lst_confirm_publish_body".Localize(new { name, share = MarketText.Percent(floatBp), days = ListingCatalogue.BookDays.ToString(), least }),
                "reallife_lst_publish", () => Refused(Publish(name, floatBp, walk)), done);
        }

        private void SignBank(int floatBp, Action done)
        {
            BankFacts facts = BankNow();
            BankWhy why = BankWhyNow(out double worth);
            if (why != BankWhy.None)
            {
                Notifications.Show(NotificationType.Warning, "reallife_xh_note_not_done", new Dictionary<string, string>(1) { { "why", ExtrasText.Why(why) } }, 8f, null, null, true, false);
                done?.Invoke();
                return;
            }
            string fee = MarketText.Money(BankRetainer(worth));
            Sign("reallife_xh_confirm_bank_title".Localize(new { bank = facts.Name }),
                "reallife_xh_confirm_bank_body".Localize(new { bank = facts.Name, fee, share = MarketText.Percent(floatBp), days = ListingCatalogue.BookDays.ToString() }),
                "reallife_xh_button_engage", () =>
                {
                    BankWhy again = BankEngage(floatBp);
                    if (again != BankWhy.None)
                    {
                        Notifications.Show(NotificationType.Warning, "reallife_xh_note_not_done", new Dictionary<string, string>(1) { { "why", ExtrasText.Why(again) } }, 8f, null, null, true, false);
                    }
                }, done);
        }

        // The game's own question; on yes the act runs; then the desk shows the new state, whatever the answer.
        private void Sign(Localizor.LanguageChangeEvent.LanguageChangeEventDataHolder title, Localizor.LanguageChangeEvent.LanguageChangeEventDataHolder body, string confirmKey,
            Action act, Action done)
        {
            GameConfirm.Show(title, body, () =>
            {
                try
                {
                    act();
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
                done?.Invoke();
            }, () => done?.Invoke(), confirmKey, "common_cancel", false, false);
        }

        // A refusal is a notification with the reason, as the page says it.
        private static void Refused(OwnWhy why)
        {
            if (why != OwnWhy.None)
            {
                Notifications.Show(NotificationType.Error, "reallife_lst_note_not_done", new Dictionary<string, string>(1) { { "why", ListingText.Why(why) } }, 8f, null, null, true, false);
            }
        }
    }
}

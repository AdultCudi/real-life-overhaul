using System;
using System.Collections.Generic;
using Localizor;
using Streets;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Selling a business, the director's part. Offers come, lapse and are paid on the day event; a sale completes only on
    /// the game's own question: the payment, investors bought out, secured loans paid off, then the business ended as the
    /// game ends one. A sale that would leave an investor or a lender unpaid is refused before the question.
    /// </summary>
    public sealed partial class ServicesDirector
    {
        private static readonly string[] BlockKeys =
        {
            null, "reallife_svc_refuse_not_business", "reallife_svc_refuse_inside", "reallife_svc_refuse_vehicle", "reallife_svc_refuse_gift", "reallife_svc_refuse_busy",
            "reallife_svc_refuse_stock", "reallife_svc_refuse_lot"
        };

        private readonly List<BuildingRegistration> _regs = new List<BuildingRegistration>(16);
        private readonly List<SaleBidder> _bidders = new List<SaleBidder>(48);
        private readonly List<string> _investors = new List<string>(16);

        /// <summary>What a business is worth now by its own books, line by line. What its sale sells may be more: <see cref="SaleValue"/>.</summary>
        public SaleBreakdown Value(BuildingRegistration reg) => SaleRules.Value(ServicesGame.Inputs(reg));

        /// <summary>
        /// The money of a sale at a price: what the buyer pays on the day and later, and who is paid out of it, a tech firm's other holders among them. The page, the question and the
        /// sale all ask here. <paramref name="now"/>: the sale is being made, so the firm's cap table is brought up to date first.
        /// </summary>
        public SaleMoney Money(BuildingRegistration reg, int price, int parts, in SaleBreakdown b, bool now = false)
        {
            SaleShares shares = reg != null && ServicesBridges.Shares != null ? ServicesBridges.Shares(ServicesGame.Place(reg), price, b.Fixtures, now) : default(SaleShares);
            return SaleRules.Settle(price, parts, b, ServicesGame.Cash, shares);
        }

        private string _holding;   // the shared firm whose sale is under way, by its place; null between sales

        // A shared firm's sale begins, or is called off: the wallet's floor for its investors is lifted or put back. Nothing for no place.
        private void HoldShares(string place, bool on)
        {
            _holding = on ? place : null;
            if (place != null)
            {
                ServicesBridges.SharesHold?.Invoke(place, on);
            }
        }

        private void SaleGuard(string what, Action work)
        {
            try
            {
                work();
            }
            catch (Exception e)
            {
                SaleFault(what, e);
            }
        }

        /// <summary>A business goes on the market at a step of the asking price, or its asking price is changed.</summary>
        public void List(string place, int step)
        {
            if (!Ready(false))
            {
                return;
            }
            SaleGuard("listing a business", () =>
            {
                BuildingRegistration reg = ServicesGame.Find(place);
                if (!ServicesGame.IsSellable(reg))
                {
                    Notifications.ShowError("reallife_svc_refuse_not_business");
                    return;
                }
                string why = HeldWhy(reg);
                if (why != null)
                {
                    Notifications.ShowError(why);   // no offer for it could be taken
                    return;
                }
                SaleListing had = _state.Listing(place);
                bool was = had != null;
                if (was)
                {
                    OtherFirms(had);   // an offer made for other firms does not stand beside the new price
                }
                SaleBreakdown b = SaleValue(reg);
                SaleListing l = SaleRules.List(_state, place, ServicesStore.Clean(ServicesGame.Name(reg)), b.Value, step, Save.Day, SaleLift(place), SaleRules.Firms(SalePlaces(place)));
                if (l == null)
                {
                    Notifications.ShowError("reallife_svc_refuse_listings_full");
                    return;
                }
                Logger?.Info("Selling a business: '" + l.Name + "' " + (was ? "now asks" : "is on the market, asking") + " " + l.Asking + " (" + ServicesCatalogue.AskingPct[l.Step]
                             + "% of a value of " + l.Value + ": goodwill " + b.Goodwill + ", stock and furniture " + b.Fixtures + "; investors " + b.Investors + ", loans " + b.Loans
                             + "). An offer every " + ServicesCatalogue.AskingGapDays[l.Step] + " day(s), " + ServicesCatalogue.AskingOffersMost[l.Step] + " at most.");
                Changed();
            });
        }

        public void Withdraw(string place)
        {
            if (!Ready(false))
            {
                return;
            }
            SaleGuard("withdrawing a business", () =>
            {
                SaleListing l = _state.Listing(place);
                if (l != null)
                {
                    Logger?.Info("Selling a business: '" + l.Name + "' is taken off the market; " + _state.OffersFor(place) + " offer(s) go with it.");
                    _state.Unlist(place);
                    Changed();
                }
            });
        }

        public void Refuse(int offerId)
        {
            if (!Ready(false))
            {
                return;
            }
            SaleGuard("refusing an offer", () =>
            {
                SaleOffer o = _state.SaleOffer(offerId);
                if (o != null)
                {
                    _state.SaleOffers.Remove(o);
                    Changed();
                }
            });
        }

        /// <summary>The one counter an offer allows: a tenth more.</summary>
        public void Counter(int offerId)
        {
            if (!Ready(false))
            {
                return;
            }
            SaleGuard("a counter", () =>
            {
                SaleOffer o = _state.SaleOffer(offerId);
                SaleListing l = o != null ? _state.Listing(o.Place) : null;
                if (o == null || o.Countered || (l != null && OtherFirms(l)))
                {
                    return;
                }
                int was = o.Price;
                string name = l != null ? l.Name : "?";
                CounterResult result = SaleRules.Counter(_state, o, l != null ? l.Asking : o.Price);
                string key = result == CounterResult.Accepted ? "reallife_svc_note_counter_met" : result == CounterResult.HalfWay ? "reallife_svc_note_counter_half"
                    : result == CounterResult.Walked ? "reallife_svc_note_counter_walked" : "reallife_svc_note_counter_refused";
                NotificationType type = result == CounterResult.Walked ? NotificationType.Error : result == CounterResult.Refused ? NotificationType.Warning : NotificationType.Success;
                Tell(type, key, TabSale, result == CounterResult.Walked ? "sell:" + o.Place : "bid:" + o.Id, "buyer", ServicesText.Buyer(o), "business", name, "amount", ServicesText.Money(o.Price));
                Logger?.Info("Selling a business: a counter to offer " + o.Id + " for '" + name + "' (" + was + ", a tenth more asked): " + result
                             + (result == CounterResult.Walked ? ", the offer is gone" : ", the price is " + o.Price) + ".");
                Changed();
            });
        }

        /// <summary>An offer is accepted: the game's own question is asked, and the sale completes on its answer. A rival who can no longer buy withdraws, and so does whoever offered for
        /// other firms than would go with the business now.</summary>
        public void Accept(int offerId)
        {
            SaleOffer o = Ready(false) ? _state.SaleOffer(offerId) : null;
            if (o == null || !ForThese(o))
            {
                return;
            }
            string rival = RivalOf(o);
            if (rival != null && !RivalStill(o, rival))
            {
                return;
            }
            if (SeesThrough(o.Place, o.Buyer, o.Id, o.Lift, o))
            {
                return;
            }
            Ask(o.Place, o.Price, o.Parts, o.KeepsStaff, o.ClauseDays, o.Buyer, ServicesText.Buyer(o), rival, o.Lift);
        }

        // Whether an offer is for the firms that would go now. If not it is withdrawn with a notice, and nothing is sold for it.
        private bool ForThese(SaleOffer o)
        {
            bool these = false;
            SaleGuard("an offer's firms", () =>
            {
                SaleListing l = _state.Listing(o.Place);
                these = l == null || !OtherFirms(l);
            });
            return these;
        }

        // The lift of a business's books right now, from whoever dresses them (ServicesBridges.BooksLift); 0 for plain books.
        private static int BooksLift(string place)
        {
            try
            {
                return ServicesBridges.BooksLift != null ? Math.Max(0, ServicesBridges.BooksLift(place)) : 0;
            }
            catch (Exception)
            {
                return 0;   // a bridge that throws dresses nothing
            }
        }

        // A buyer who looks closely before paying may see through dressed books (ServicesBridges.SeesThrough): they look by the lift stamped when the
        // price was made, whatever the books show now. The offer (if there is one) is withdrawn, and no money has moved.
        private bool SeesThrough(string place, int buyer, int lookId, int lift, SaleOffer offer)
        {
            bool seen = false;
            SaleGuard("a buyer's look at the books", () =>
            {
                seen = lift > 0 && ServicesBridges.SeesThrough != null && ServicesBridges.SeesThrough(place, buyer, lookId, lift);
                if (seen)
                {
                    if (offer != null)
                    {
                        _state.SaleOffers.Remove(offer);
                    }
                    PlainBooks(place, SalePlaces(place));
                    Logger?.Info("Selling a business: " + (offer != null ? offer.WhoName : "the dealer") + " looked at the books of '" + place + "' before paying, saw through them and withdrew"
                                 + (offer != null ? " the offer." : " the quick offer."));
                    Changed();
                }
            });
            return seen;
        }

        // The rival of the game's behind an offer, by its id; null for any other buyer, or an offer made before named buyers.
        private static string RivalOf(SaleOffer o) => o != null && o.Buyer == (int)BuyerKind.Rival && o.Named && o.Who.Length > 0 ? o.Who : null;

        // Whether the rival behind an offer can still buy; if not, the offer is withdrawn with a notice.
        private bool RivalStill(SaleOffer o, string rival)
        {
            bool still = false;
            SaleGuard("a rival's offer", () =>
            {
                BuildingRegistration reg = ServicesGame.Find(o.Place);
                still = reg == null || !ServicesGame.IsSellable(reg) || ServicesGame.RivalStillBuys(reg, rival);   // a business no longer the player's is refused further on
                if (!still)
                {
                    SaleListing l = _state.Listing(o.Place);
                    _state.SaleOffers.Remove(o);
                    Logger?.Info("Selling a business: " + o.WhoName + " (a rival of the game's) can no longer buy '" + (l != null ? l.Name : o.Place)
                                 + "': beaten, or none of the game's businesses for that building is theirs to run. The offer is withdrawn.");
                    Notifications.Show(NotificationType.Warning, "reallife_svc_refuse_rival_gone",
                        new Dictionary<string, string>(2) { { "buyer", ServicesText.Buyer(o) }, { "business", l != null ? l.Name : "?" } }, 10f);
                    Changed();
                }
            });
            return still;
        }

        /// <summary>A quick sale: seven tenths of the value, at once, to a dealer in businesses who keeps nobody and asks for no clause.</summary>
        public void QuickSale(string place)
        {
            if (!Ready(false))
            {
                return;
            }
            BuildingRegistration reg = ServicesGame.Find(place);
            int price = SaleRules.Quick(ServicesGame.IsSellable(reg) ? SaleValue(reg).Value : 0), lift = SaleLift(place);   // priced from the books as they stand now: that is the stamp
            if (SeesThrough(place, (int)BuyerKind.Investor, SaleRules.QuickLookId(price), lift, null))
            {
                return;
            }
            Ask(place, price, 0, false, 0, (int)BuyerKind.Investor, ServicesText.T("reallife_svc_buyer_quick"), null, lift);
        }

        // The game's question before the step that cannot be undone; it names every firm that goes with the business. Everything is checked again on its answer.
        private void Ask(string place, int price, int parts, bool keepsStaff, int clauseDays, int buyer, string buyerName, string rival, int lift)
        {
            SaleGuard("asking before a sale", () =>
            {
                parts = SaleRules.Parts(_state, parts);
                BuildingRegistration reg = ServicesGame.Find(place);
                if (!MaySell(reg, price, parts, out SaleMoney m))
                {
                    return;
                }
                string name = ServicesGame.Name(reg), all = SaleNames(reg);
                List<string> places = SalePlaces(place);
                int staff = 0, firms = SaleRules.Firms(places);
                for (int i = 0; i < places.Count; i++)
                {
                    staff += ServicesGame.StaffAt(ServicesGame.Find(places[i]));
                }
                string terms = all != null ? ServicesText.T("reallife_exit_all_go", "names", all) + " " : string.Empty;   // each term a sentence of its own, with a space after it
                if (m.Investors + m.Loans > 0)
                {
                    terms += ServicesText.T("reallife_svc_confirm_owed", "investors", ServicesText.Money(m.Investors), "loans", ServicesText.Money(m.Loans)) + " ";
                }
                if (m.Shares.Owed > 0)
                {
                    terms += ServicesText.Holders(m) + " ";
                }
                if (staff > 0)
                {
                    terms += ServicesText.T(keepsStaff ? "reallife_svc_confirm_staff_go" : "reallife_svc_confirm_staff_stay", "count", staff.ToString()) + " ";
                }
                if (clauseDays > 0)
                {
                    terms += ServicesText.T("reallife_svc_confirm_clause", "days", clauseDays.ToString(), "share", ServicesCatalogue.ClausePenaltyPct.ToString()) + " ";
                    terms += all != null ? ServicesText.T("reallife_svc_clause_firms") + " " : string.Empty;
                }
                string paid = parts > 1
                    ? ServicesText.Fill("reallife_svc_confirm_paid_parts", "now", ServicesText.Money(m.Now), "part", ServicesText.Money(m.Part), "count", m.PartsLeft.ToString())
                    : ServicesText.T("reallife_svc_confirm_paid_once");
                string body = ServicesText.Fill("reallife_svc_confirm_sell_body", "business", name, "buyer", buyerName, "price", ServicesText.Money(price), "paid", paid, "terms", terms);
                GameConfirm.Show("reallife_svc_confirm_sell_title".Localize(new { business = name }), "reallife_svc_confirm_sell_text".Localize(new { text = body }),
                    () => SaleGuard("completing a sale", () => Sell(place, price, parts, keepsStaff, clauseDays, buyer, buyerName, rival, lift, firms)), null, null, null, false, true);
            });
        }

        // Whether a sale at this price can complete now, every firm that goes with the business asked; says why not in a notice of the game's.
        private bool MaySell(BuildingRegistration reg, int price, int parts, out SaleMoney m)
        {
            m = default(SaleMoney);
            string held = HeldWhy(reg);
            if (held != null)
            {
                Notifications.ShowError(held);
                return false;
            }
            List<string> places = SalePlaces(reg);
            string way = InTheWay(places, out string at);
            if (way != null)
            {
                RefuseSale(places, at, way);
                return false;
            }
            SaleBreakdown b = SaleValue(reg);
            if (price <= 0 && b.Value <= 0)
            {
                Notifications.ShowError("reallife_svc_refuse_worthless");
                return false;
            }
            m = Money(reg, price, parts, b, true);
            if (m.Short > 0)
            {
                Notifications.Show(NotificationType.Error, m.Shares.Owed > 0 ? "reallife_svc_refuse_short_holders" : "reallife_svc_refuse_short",
                    new Dictionary<string, string>(2) { { "amount", ServicesText.Money(m.Short) }, { "owed", ServicesText.Money(m.Investors + m.Loans + m.Shares.Owed) } }, 10f);
                return false;
            }
            return true;
        }

        // The sale itself, once the game's question was answered with yes. Each firm that goes with the business is ended as it is; the price, who is paid out of it and what is noted of it are
        // counted once, for all of them. 'asked' is which firms the question named (SaleRules.Firms).
        private void Sell(string place, int price, int parts, bool keepsStaff, int clauseDays, int buyer, string buyerName, string rival, int lift, int asked)
        {
            if (!Ready(false))
            {
                return;
            }
            parts = SaleRules.Parts(_state, parts);
            BuildingRegistration reg = ServicesGame.Find(place);
            if (!MaySell(reg, price, parts, out SaleMoney m))
            {
                return;
            }
            List<string> places = SalePlaces(place);
            if (SaleRules.Firms(places) != asked)
            {
                Notifications.Show(NotificationType.Warning, "reallife_svc_refuse_rival_gone",
                    new Dictionary<string, string>(2) { { "buyer", buyerName }, { "business", ServicesGame.Name(reg) } }, 10f);
                return;   // the price was for other firms
            }
            int day = Save.Day;
            List<SaleFirm> firms = SaleFirms(places);   // read while they are still the player's
            Address address = reg.Address;
            string name = firms[0].Sold.Name;
            int fixtures = m.Shares.Shared ? SaleValue(reg).Fixtures : 0;

            if (m.Shares.Shared)
            {
                HoldShares(place, true);
            }
            Pay(m.Now, ServicesGame.SaleKey, name, address, null, "the price of " + price + (parts > 1 ? " in " + parts + " parts, the first today" : ", at once") + " from " + buyerName);
            if (m.Investors > 0 && !InvestorsPaid(firms))
            {
                Charge(m.Now, ServicesGame.SaleKey, name, address, null, false, true, "the sale is called off: an investor could not be bought out, so the day's payment goes back");
                HoldShares(_holding, false);
                Notifications.ShowError("reallife_svc_refuse_investors");
                Logger?.Warn("Selling a business: the sale of '" + name + "' is called off. An investor could not be bought out through Ventures; "
                             + "the payment was returned and nothing of the business was changed.");
                return;
            }
            bool loans = m.Loans <= 0 || LoansPaid(firms);

            SaleAfter after = ServicesGame.Complete(reg, keepsStaff, rival, out int deposit, out string log);
            var left = new List<string>();
            deposit += CompleteRest(firms, keepsStaff, rival, left, ref log);
            if (m.Shares.Shared && (ServicesBridges.SharesSettle == null || !ServicesBridges.SharesSettle(place, name, buyerName, price, fixtures, m.Shares)))
            {
                HoldShares(_holding, false);   // its cap table stands, and is wound down as that of any firm that is gone
                Logger?.Warn("Selling a business: the other holders of '" + name + "' could not be paid their " + m.Shares.Owed + " of the price.");
            }
            _holding = null;
            if (left.Count > 0)
            {
                ServicesBridges.SitesLeft?.Invoke(left, name, buyerName, price);   // sold and paid for with the rest: the buyer's, as soon as the game lets them go
            }

            SaleDue due = SaleRules.Due(_state, name, buyer, m, day);
            string promised = Promise(firms, price, clauseDays, day);
            SaleRules.Record(_state, name, price, m.GainHere, day);   // a shared firm's gain is noted with its exits, and once
            try
            {
                ServicesBridges.Sold?.Invoke(place, m.CompanyPart);   // a listed company's business sold: its price, less what a firm's own holders had of it, is all the company's holders'
            }
            catch (Exception e)
            {
                Logger?.Warn("Selling a business: the stock market could not be told that '" + name + "' was sold (" + e.Message + ").");
            }
            try
            {
                ServicesBridges.SoldBooks?.Invoke(place, price, lift);   // the part of the price the books' lift made, for whoever dressed them
                PlainBooks(place, places);
            }
            catch (Exception e)
            {
                Logger?.Warn("Selling a business: the schemes could not be told what '" + name + "' was sold on (" + e.Message + ").");
            }
            Logger?.Info("Selling a business: sold " + log + ". Price " + price + " from " + buyerName + ": " + m.Now + " today"
                         + (due != null ? ", " + due.Left + " part(s) of " + due.Part + " from day " + due.NextDay : string.Empty) + "; investors bought out for " + m.Investors
                         + (m.Shares.Shared ? ", the firm's other holders paid " + m.Shares.Owed : string.Empty)
                         + ", loans paid off " + (loans ? m.Loans.ToString() : "0 (could not be paid)") + "; capital gain noted " + m.Gain
                         + promised + ".");
            for (int i = 0; i < firms.Count; i++)
            {
                if (!left.Contains(firms[i].Place))
                {
                    SoldAway(firms[i]);
                    SoldCheck(firms[i]);
                }
            }
            string told = firms.Count > 1 ? "reallife_svc_note_sold_firms" : after == SaleAfter.Rival ? "reallife_svc_note_sold_rival"
                : after == SaleAfter.Owned ? "reallife_svc_note_sold_owned" : "reallife_svc_note_sold_rent";
            Tell(NotificationType.Success, told, TabSale, null, "business", name, "buyer", buyerName, "amount", ServicesText.Money(m.Now), "deposit", ServicesText.Money(deposit));
            if (m.Shares.Owed > 0)
            {
                Tell(NotificationType.Info, "reallife_svc_note_holders", TabSale, null, "business", name, "amount", ServicesText.Money(m.Shares.Owed));
            }
            if (CleaningOn)
            {
                ReadAll();
                Replan("a business was sold");
            }
            Changed();
        }

        /// <summary>True while a business could be handed to a buyer as a sale ends one: the sales run, nothing of theirs is broken, and the player is no guest.</summary>
        public bool CanHandOver() => _running && !_broken && !_saleBroken && !GoingPublic.InSession;

        /// <summary>
        /// A business handed over for no money as a takeover of the player's listed company completes (Markets/Listing), ended
        /// as in a sale with the staff going along. True once it is not the player's; false while it cannot be done yet. A takeover of the company leaves a contract's firm be (it
        /// is its buyer's already); the contract's own hand-over (<paramref name="byContract"/>) is the one that takes it, and so must not stop at the hold the contract puts on it.
        /// </summary>
        public bool HandOver(string place, string buyerName, bool byContract = false)
        {
            if (!_running || _broken || _saleBroken || GoingPublic.InSession)
            {
                return false;
            }
            BuildingRegistration reg = ServicesGame.Find(place);
            if (reg == null || !ServicesGame.IsSellable(reg) || (!byContract && Held(reg)))
            {
                return true;   // not the player's business any more, or one a contract holds that a takeover leaves be
            }
            if (ServicesGame.Blocked(reg) != SaleBlock.None)
            {
                return false;
            }
            bool done = false;
            SaleGuard("handing a business over in a takeover", () =>
            {
                string name = ServicesStore.Clean(ServicesGame.Name(reg));
                Address address = reg.Address;
                if (ServicesBridges.LoansOwed != null && ServicesBridges.LoansOwed(address) > 0 && (ServicesBridges.SettleLoans == null || !ServicesBridges.SettleLoans(address)))
                {
                    Logger?.Warn("Selling a business: a business loan secured on '" + name + "' could not be paid off in the takeover; it stays owed, and the credit side will find it unsecured.");
                }
                ServicesGame.Complete(reg, true, null, out int deposit, out string log);
                _state.Unlist(place);
                CleaningClient client = _state.Client(place);
                if (client != null && !client.Outside)
                {
                    _state.Clients.Remove(client);
                }
                try
                {
                    ServicesBridges.BusinessGone?.Invoke(place);
                }
                catch (Exception e)
                {
                    Logger?.Warn("Selling a business: 'running a business' could not be told that '" + name + "' is gone (" + e.Message + "); it finds out by itself in the morning.");
                }
                Logger?.Info("Selling a business: handed over to " + buyerName + " in a takeover: " + log + "; the deposit back " + deposit + ".");
                done = true;
            });
            if (done)
            {
                if (CleaningOn)
                {
                    ReadAll();
                    Replan("a business was handed over");
                }
                Changed();
            }
            return done;
        }

        private void SaleDay(int day)
        {
            // Each business's worth is noted once a day for the change on the month and the line under the figure.
            ServicesGame.Sellable(_regs);
            ServicesGame.StaffRun(true);   // every business's staff in one pass over the game's employees, not one pass a business
            try
            {
                for (int i = 0; i < _regs.Count; i++)
                {
                    ContractRules.NoteWorth(_state, ServicesGame.Place(_regs[i]), day, SaleValue(_regs[i]).Value);
                }
            }
            finally
            {
                ServicesGame.StaffRun(false);
            }
            _regs.Clear();
            // A listing no longer the player's, or no longer the player's to sell by itself, or past its days, comes off; the rest may draw an offer.
            for (int i = _state.Listings.Count - 1; i >= 0; i--)
            {
                SaleListing l = _state.Listings[i];
                BuildingRegistration reg = ServicesGame.Find(l.Place);
                if (!ServicesGame.IsSellable(reg))
                {
                    Logger?.Info("Selling a business: '" + l.Name + "' is no longer a business of the player's; it comes off the market with its offers.");
                    _state.Unlist(l.Place);
                    continue;
                }
                if (HeldWhy(reg) != null)
                {
                    Logger?.Info("Selling a business: '" + l.Name + "' is held by a contract of its sale, or shares another firm's cap table since their merger; "
                                 + "it comes off the market with its offers.");
                    _state.Unlist(l.Place);
                    continue;
                }
                OtherFirms(l);
                if (SaleRules.Expired(l, day))
                {
                    _state.Unlist(l.Place);
                    Tell(NotificationType.Info, "reallife_svc_note_listing_over", TabSale, "sell:" + l.Place, "business", l.Name, "days", ServicesCatalogue.ListingDays.ToString());
                }
            }
            int lapsed = SaleRules.ExpireOffers(_state, day);
            RivalSalesDay(day);
            for (int i = 0; i < _state.Listings.Count; i++)
            {
                SaleListing l = _state.Listings[i];
                if (SaleRules.OfferDue(l, day) && AllHere(l.Place))
                {
                    MakeOffer(l, day);
                }
            }

            for (int i = _state.Dues.Count - 1; i >= 0; i--)
            {
                SaleDue d = _state.Dues[i];
                int part = SaleRules.TakeDue(d, day);
                if (part > 0)
                {
                    Pay(part, ServicesGame.PartKey, d.Name, null, null, "a part of the price, " + d.Left + " still to come");
                    Tell(NotificationType.Success, d.Left > 0 ? "reallife_svc_note_part" : "reallife_svc_note_part_last", TabSale, null, "business", d.Name, "amount", ServicesText.Money(part),
                        "count", d.Left.ToString());
                }
                if (d.Left <= 0)
                {
                    _state.Dues.RemoveAt(i);
                }
            }

            // A clause that has run out goes; one that a business of the player's breaks is charged, once.
            SaleRules.ExpireClauses(_state, day);
            if (_state.Clauses.Count > 0)
            {
                ServicesGame.Sellable(_regs);
                for (int i = _state.Clauses.Count - 1; i >= 0; i--)
                {
                    SaleClause c = _state.Clauses[i];
                    for (int r = 0; r < _regs.Count; r++)
                    {
                        ServicesGame.Trade(_regs[r], out string type, out string district);
                        if (!SaleRules.Breaks(c, type, district, ServicesGame.Created(_regs[r])))
                        {
                            continue;
                        }
                        int penalty = SaleRules.ClausePenalty(c.Price);
                        Charge(penalty, ServicesGame.ClauseKey, c.Name, null, null, false, true,
                            "'" + ServicesGame.Name(_regs[r]) + "' is a business of the kind sold, in the same district, taken on day " + ServicesGame.Created(_regs[r])
                            + " inside the clause's days (" + c.FromDay + " to " + c.Until + "): " + ServicesCatalogue.ClausePenaltyPct + "% of the price of " + c.Price);
                        Tell(NotificationType.Error, "reallife_svc_note_clause_broken", TabSale, null, "business", c.Name, "other", ServicesGame.Name(_regs[r]), "amount", ServicesText.Money(penalty));
                        _state.Clauses.RemoveAt(i);
                        break;
                    }
                }
                _regs.Clear();
            }
            if (Verbose && (lapsed > 0 || _state.Listings.Count > 0 || _state.Dues.Count > 0 || _state.Clauses.Count > 0))
            {
                Logger?.Info("Services check (the market, day " + day + "): " + _state.Listings.Count + " business(es) on the market, " + _state.SaleOffers.Count + " offer(s) standing, "
                             + lapsed + " lapsed today, " + _state.Dues.Count + " price(s) still being paid, " + _state.Clauses.Count + " clause(s) running: PASS");
            }
        }

        // The promises a sale makes not to open another business like the ones sold, kept with the save; in words for the log.
        private string Promise(List<SaleFirm> firms, int price, int clauseDays, int day)
        {
            string made = string.Empty;
            var sold = new List<SoldFirm>(firms.Count);
            for (int i = 0; clauseDays > 0 && i < firms.Count; i++)
            {
                sold.Add(firms[i].Sold);
            }
            List<SoldFirm> promises = SaleRules.Promises(price, sold);
            for (int i = 0; i < promises.Count; i++)
            {
                SoldFirm p = promises[i];
                SaleClause clause = SaleRules.Clause(_state, p.Type, p.District, p.Name, p.Worth, clauseDays, day, TakenToday(p.Type, p.District, day));
                made += clause != null ? "; no business of type " + p.Type + " in " + p.District + " until day " + clause.Until : string.Empty;
            }
            return made;
        }

        // Whether a business of the player's of a kind and district was taken on today: a clause cannot tell it from one taken on after the sale.
        private bool TakenToday(string type, string district, int day)
        {
            ServicesGame.Sellable(_regs);
            bool taken = false;
            for (int r = 0; r < _regs.Count && !taken; r++)
            {
                ServicesGame.Trade(_regs[r], out string kind, out string where);
                taken = ServicesGame.Created(_regs[r]) == day && string.Equals(kind, type, StringComparison.Ordinal) && string.Equals(where, district ?? string.Empty, StringComparison.Ordinal);
            }
            _regs.Clear();
            return taken;
        }

        // A listing's turn for an offer, its value taken afresh from today's figures. The offer, or null if this turn brings none.
        private SaleOffer MakeOffer(SaleListing l, int day)
        {
            BuildingRegistration reg = ServicesGame.Find(l.Place);
            Priced(l);
            _investors.Clear();
            ServicesBridges.Investors?.Invoke(_investors);
            ServicesGame.Bidders(reg, _investors, _bidders);
            int rivals = 0;
            for (int i = 0; i < _bidders.Count; i++)
            {
                rivals += _bidders[i].Kind == (int)BuyerKind.Rival ? 1 : 0;
            }
            SaleOffer offer = SaleRules.Offer(_state, l, day, _bidders);
            int seen = _bidders.Count;
            _bidders.Clear();
            _investors.Clear();
            if (Verbose)
            {
                Logger?.Info("Services check (an offer, " + l.Name + ", day " + day + "): value " + l.Value + ", asking " + l.Asking + " (" + ServicesCatalogue.AskingPct[l.Step] + "%), turn "
                             + l.OffersMade + " of " + ServicesCatalogue.AskingOffersMost[l.Step] + ": "
                             + (offer != null
                                 ? ((BuyerKind)offer.Buyer) + " '" + offer.WhoName + "' (of " + seen + " who could buy, " + rivals + " of them rivals of the game's) offers " + offer.Price
                                   + (offer.Parts > 1 ? " in " + offer.Parts + " parts" : " at once") + ", "
                                   + (offer.KeepsStaff ? "keeps" : "does not keep") + " the staff, clause " + offer.ClauseDays + " day(s), until day " + offer.Deadline
                                   + "; never above the asking price: " + (offer.Price <= l.Asking ? "PASS" : "FAIL")
                                 : "nobody comes this time (" + seen + " could buy); the next turn is on day " + l.NextOfferDay + ": PASS"));
            }
            if (offer != null)
            {
                Tell(NotificationType.Info, "reallife_svc_note_sale_offer", TabSale, "bid:" + offer.Id, "business", l.Name, "buyer", ServicesText.Buyer(offer), "amount",
                    ServicesText.Money(offer.Price), "day", offer.Deadline.ToString());
            }
            return offer;
        }
    }
}

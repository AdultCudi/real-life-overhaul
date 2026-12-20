using System;
using System.Collections.Generic;
using Streets;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Selling a business that does not go alone: a tech firm whose cap table holds others since a merger of their boards (Tech/Venture, through <see cref="ServicesBridges.Sites"/>) is sold with
    /// all of them, for one price, and none of them by itself. Here is what the sale asks of those firms: which they are and what they are called, what they are worth together, which of them
    /// cannot go now, and how each is ended once the first has gone. For a business alone every one of these is that business's own. Asked on a click, when a page is written and on the day
    /// event, never per frame.
    /// </summary>
    public sealed partial class ServicesDirector
    {
        // One of the businesses of a sale, read while it is still the player's.
        private struct SaleFirm
        {
            public string Place;
            public BuildingRegistration Reg;
            public Address Address;
            public SoldFirm Sold;
        }

        private readonly List<SaleOffer> _gone = new List<SaleOffer>(4);

        // ---------------------------------------------------------------- which firms go

        // Every business that goes with a sale: itself, then the firms of its cap table. One that throws stops the sale or the page: a firm with others is never taken for one alone.
        private static List<string> SalePlaces(string place)
        {
            var places = new List<string>(2) { place };
            ServicesBridges.Sites?.Invoke(place, places);
            return places;
        }

        private static List<string> SalePlaces(BuildingRegistration reg) => SalePlaces(reg != null ? ServicesGame.Place(reg) : null);

        /// <summary>The names of all the businesses that go with this one's sale, its own first; null for one that goes alone.</summary>
        public static string SaleNames(BuildingRegistration reg)
        {
            List<string> places = SalePlaces(reg);
            string names = null;
            for (int i = 0; places.Count > 1 && i < places.Count; i++)
            {
                names = names == null ? NameAt(places[i]) : names + ", " + NameAt(places[i]);
            }
            return names;
        }

        // A business by its name; by its address when what stands there is no business of the player's.
        private static string NameAt(string place)
        {
            BuildingRegistration reg = ServicesGame.Find(place);
            return ServicesGame.IsSellable(reg) ? ServicesGame.Name(reg) : ServicesGame.Where(place);
        }

        // Whether every firm of a sale is found today: while one is not, its worth cannot be read, and no buyer is let bid for the whole without it.
        private static bool AllHere(string place)
        {
            List<string> places = SalePlaces(place);
            bool here = true;
            for (int i = 1; i < places.Count; i++)
            {
                here &= ServicesGame.IsSellable(ServicesGame.Find(places[i]));
            }
            return here;
        }

        // ---------------------------------------------------------------- what they are worth

        /// <summary>What the sale of a business sells is worth now, line by line: the business, and every firm that goes with it by its own books.</summary>
        public SaleBreakdown SaleValue(BuildingRegistration reg)
        {
            List<string> places = SalePlaces(reg);
            SaleBreakdown own = Value(reg);
            if (places.Count < 2)
            {
                return own;
            }
            var firms = new SaleBreakdown[places.Count];
            firms[0] = own;
            for (int i = 1; i < places.Count; i++)
            {
                firms[i] = Value(ServicesGame.Find(places[i]));
            }
            return SaleRules.Together(firms);
        }

        /// <summary>The profit a day, over the last seven, of everything the sale of a business sells.</summary>
        public static float SaleProfit(BuildingRegistration reg)
        {
            List<string> places = SalePlaces(reg);
            float sum = 0f;
            for (int i = 0; i < places.Count; i++)
            {
                sum += ServicesGame.Inputs(ServicesGame.Find(places[i])).AvgProfit7;
            }
            return sum;
        }

        /// <summary>What becomes of the building of everything a sale sells, a sentence each: the leases end and their deposits come back, all in one, and a building of the player's own stays
        /// theirs, with the firm's name before it when several are sold.</summary>
        public static void Buildings(BuildingRegistration reg, int deposits, List<string> into)
        {
            List<string> places = SalePlaces(reg);
            bool leased = false;
            for (int i = 0; i < places.Count; i++)
            {
                BuildingRegistration at = ServicesGame.Find(places[i]);
                if (at == null || !at.BuildingOwnedByPlayer)
                {
                    leased = true;
                    continue;
                }
                into.Add((places.Count > 1 ? ServicesGame.Name(at) + ": " : string.Empty) + ServicesText.T("reallife_ui_svc_building_stays"));
            }
            if (leased)
            {
                into.Insert(0, ServicesText.T("reallife_ui_svc_lease_ends", "amount", ServicesText.Money(deposits)));
            }
        }

        // The lift of the books a price is made from: the business's own, or the one that stands for those of all the firms sold together.
        private int SaleLift(string place)
        {
            List<string> places = SalePlaces(place);
            if (places.Count < 2)
            {
                return BooksLift(place);
            }
            var worths = new int[places.Count];
            var lifts = new int[places.Count];
            for (int i = 0; i < places.Count; i++)
            {
                worths[i] = Value(ServicesGame.Find(places[i])).Value;
                lifts[i] = BooksLift(places[i]);
            }
            return SaleRules.Lift(worths, lifts);
        }

        // A listing's value and asking price from today's figures, and the lift of the books they were read from, which an offer made from them carries.
        private void Priced(SaleListing l)
        {
            l.Value = SaleValue(ServicesGame.Find(l.Place)).Value;
            l.Lift = SaleLift(l.Place);
            l.Asking = SaleRules.Asking(l.Value, l.Step);
        }

        // The firms that go with a business on the market are others than its price was made for (a merger of boards, a firm that closed or moved): whoever offered for those can no longer buy them,
        // each with a notice, and the listing is priced anew. True when it was so.
        private bool OtherFirms(SaleListing l)
        {
            if (!SaleRules.OtherFirms(_state, l, SaleRules.Firms(SalePlaces(l.Place)), _gone))
            {
                return false;
            }
            for (int i = 0; i < _gone.Count; i++)
            {
                Tell(NotificationType.Warning, "reallife_svc_refuse_rival_gone", TabSale, "sell:" + l.Place, "buyer", ServicesText.Buyer(_gone[i]), "business", l.Name);
            }
            Priced(l);
            Logger?.Info("Selling a business: the firms sold with '" + l.Name + "' are others than its price was made for; " + _gone.Count + " offer(s) go, and it asks " + l.Asking + " now.");
            _gone.Clear();
            Changed();
            return true;
        }

        // ---------------------------------------------------------------- what is in the way

        // The first thing that keeps a sale from completing now, as a text key, and the business of it that it is about; null when nothing does. Every one is asked before anything moves.
        private static string InTheWay(List<string> places, out string at)
        {
            for (int i = 0; i < places.Count; i++)
            {
                SaleBlock block = ServicesGame.Blocked(ServicesGame.Find(places[i]));
                if (block != SaleBlock.None)
                {
                    at = places[i];
                    return BlockKeys[(int)block];
                }
            }
            at = null;
            return null;
        }

        /// <summary>True when the business can be sold now, with every firm that goes with it; otherwise the words of why not, which name the firm they are about when several would go.</summary>
        public static bool SaleRefusal(BuildingRegistration reg, out string why)
        {
            string key = reg != null ? HeldWhy(reg) : null;
            if (key != null)
            {
                why = ServicesText.T(key);
                return false;
            }
            List<string> places = SalePlaces(reg);
            key = InTheWay(places, out string at);
            why = key == null ? null : places.Count > 1 ? ServicesText.T("reallife_exit_refuse_site", "firm", NameAt(at), "why", ServicesText.T(key)) : ServicesText.T(key);
            return key == null;
        }

        // The same as a notice of the game's, for a sale that was pressed.
        private static void RefuseSale(List<string> places, string at, string key)
        {
            if (places.Count < 2)
            {
                Notifications.ShowError(key);
                return;
            }
            Notifications.Show(NotificationType.Error, "reallife_exit_refuse_site", new Dictionary<string, string>(2) { { "firm", NameAt(at) }, { "why", ServicesText.T(key) } }, 10f);
        }

        // ---------------------------------------------------------------- the sale of each

        // The businesses of a sale, the one it was made for first. Every one of them is the player's: nothing was in the way.
        private List<SaleFirm> SaleFirms(List<string> places)
        {
            var firms = new List<SaleFirm>(places.Count);
            for (int i = 0; i < places.Count; i++)
            {
                BuildingRegistration reg = ServicesGame.Find(places[i]);
                ServicesGame.Trade(reg, out string type, out string district);
                firms.Add(new SaleFirm
                {
                    Place = places[i], Reg = reg, Address = reg.Address,
                    Sold = new SoldFirm { Type = type, District = district, Name = ServicesStore.Clean(ServicesGame.Name(reg)), Worth = places.Count > 1 ? Value(reg).Value : 0 }
                });
            }
            return firms;
        }

        // Every investor of every firm bought out through Ventures; false at the first who could not be, before anything of the firms has changed.
        private static bool InvestorsPaid(List<SaleFirm> firms)
        {
            bool paid = true;
            for (int i = 0; i < firms.Count && paid; i++)
            {
                BuildingRegistration reg = firms[i].Reg;
                paid = ServicesBridges.PayInvestors == null || ServicesBridges.PayInvestors(reg);
            }
            return paid;
        }

        // The loans secured on every firm paid off; false if one could not be, which stays owed.
        private static bool LoansPaid(List<SaleFirm> firms)
        {
            bool paid = true;
            for (int i = 0; i < firms.Count; i++)
            {
                if (ServicesBridges.SettleLoans != null && !ServicesBridges.SettleLoans(firms[i].Address))
                {
                    paid = false;
                    Logger?.Warn("Selling a business: a business loan secured on '" + firms[i].Sold.Name + "' could not be paid off; it stays owed, and the credit side will find it unsecured.");
                }
            }
            return paid;
        }

        // The firms that go with the first, which has gone, each ended as it was. One the game would not end is sold all the same: it goes into 'left', for its buyer to have later. The deposits
        // that came back for them.
        private static int CompleteRest(List<SaleFirm> firms, bool keepsStaff, string rival, List<string> left, ref string log)
        {
            int deposits = 0;
            for (int i = 1; i < firms.Count; i++)
            {
                SaleFirm f = firms[i];
                try
                {
                    ServicesGame.Complete(f.Reg, keepsStaff, rival, out int deposit, out string line);
                    deposits += deposit;
                    log += ". With it " + line;
                }
                catch (Exception e)
                {
                    Logger?.Warn("Selling a business: '" + f.Sold.Name + "', sold with '" + firms[0].Sold.Name + "', could not be ended as the first was (" + e.Message + ").");
                }
                if (ServicesGame.IsSellable(f.Reg))
                {
                    left.Add(f.Place);
                }
            }
            return deposits;
        }

        // What the mod kept of a business that was sold: its place on the market, its cleaning, and what "running a business" knows of it.
        private void SoldAway(SaleFirm f)
        {
            _state.Unlist(f.Place);
            CleaningClient client = _state.Client(f.Place);
            if (client != null && !client.Outside)
            {
                _state.Clients.Remove(client);
            }
            try
            {
                ServicesBridges.BusinessGone?.Invoke(f.Place);
            }
            catch (Exception e)
            {
                Logger?.Warn("Selling a business: 'running a business' could not be told that '" + f.Sold.Name + "' is gone (" + e.Message + "); it finds out by itself in the morning.");
            }
        }

        // The sale's own check of one business: nothing of it is the player's any more.
        private void SoldCheck(SaleFirm f)
        {
            bool closed = _state.Listing(f.Place) == null && _state.OffersFor(f.Place) == 0;
            bool clean = !f.Reg.RentedByPlayer && f.Reg.itemInstances.Count == 0 && ServicesGame.StaffAt(f.Reg) == 0 && !ServicesGame.IsSellable(f.Reg) && closed;
            Logger?.Info("Services check (sale, " + f.Sold.Name + "): the building is " + (f.Reg.RentedByPlayer ? "STILL" : "no longer") + " rented by the player, " + f.Reg.itemInstances.Count
                         + " item(s) left in it, " + ServicesGame.StaffAt(f.Reg) + " employee(s) still assigned to it, the mod's listing and offers for it " + (closed ? "closed" : "STILL OPEN")
                         + ": " + (clean ? "PASS" : "FAIL: something of the business is left"));
        }

        // The books of the firms that went, or would have gone, with a business are plain again: whoever paid, or looked and walked, had read them all.
        private static void PlainBooks(string place, List<string> places)
        {
            for (int i = 0; i < places.Count; i++)
            {
                if (!string.Equals(places[i], place, StringComparison.Ordinal))
                {
                    ServicesBridges.SoldBooks?.Invoke(places[i], 0L, 0);
                }
            }
        }
    }
}

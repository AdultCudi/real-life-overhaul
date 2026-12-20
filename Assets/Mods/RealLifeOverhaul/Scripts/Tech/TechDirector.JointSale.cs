using System;
using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The sale of a joint firm (Tech/Venture/JointSaleRules): a firm whose cap table holds the firms a merger of boards folded into it goes with all of them, for one price, by every way a firm
    /// alone goes. Here is what the sales ask of those firms: which they are, what they are called, which of them cannot go now and why, their figures together, and their hand-over. The cap table
    /// ends with the sale, so from then on a contract's deal is what knows the firms it holds (<see cref="TermDeal.Sites"/>). Read when a page is written, a sale is made or a deal has its day,
    /// never per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        // ---------------------------------------------------------------- the firms of a sale

        /// <summary>Every firm that goes with a firm's sale: itself, then the firms of its cap table.</summary>
        internal List<string> SalePlaces(string place)
        {
            var places = new List<string>(2) { place };
            BoardSites(place, places);
            return places;
        }

        /// <summary>The names of all the firms that go with a joint firm's sale, its own first; null for a firm that goes alone.</summary>
        internal string SaleNames(string place)
        {
            List<string> places = SalePlaces(place);
            return places.Count > 1 ? NamesOf(places) : null;
        }

        /// <summary>The names of the firms a contract holds, the one it is kept under first.</summary>
        internal string DealNames(TermDeal d) => NamesOf(DealPlaces(d));

        private string NamesOf(List<string> places)
        {
            string names = string.Empty;
            for (int i = 0; i < places.Count; i++)
            {
                string one = SiteName(places[i]);
                names += one.Length == 0 ? string.Empty : (names.Length > 0 ? ", " : string.Empty) + one;
            }
            return names;
        }

        // A month of takings as a buyer counts it: the firm's, and those of the firms on its cap table. Cents at the start's prices.
        private long JointMonth(string place)
        {
            long month = ArrNet(place) / 12;
            Cap c = _venture != null ? _venture.CapOf(place) : null;
            for (int i = 0; c != null && i < c.Sites.Count; i++)
            {
                month += ArrNet(c.Sites[i]) / 12;
            }
            return month;
        }

        // Whether every firm of a cap table is found today. While one is not, its worth cannot be read, and no buyer is let bid for the whole without it.
        private bool SitesFound(Cap c)
        {
            for (int i = 0; c != null && i < c.Sites.Count; i++)
            {
                if (FirmOf(c.Sites[i]) == null)
                {
                    return false;
                }
            }
            return true;
        }

        // The stock and furniture of all the firms of a sale at the game's resale price, dollars: the cost of what is sold with them.
        private static long SaleFixtures(List<string> places)
        {
            long sum = 0;
            for (int i = 0; i < places.Count; i++)
            {
                sum += ExitBridges.Fixtures != null ? Math.Max(0, ExitBridges.Fixtures(places[i])) : 0;
            }
            return sum;
        }

        // ---------------------------------------------------------------- what is in the way

        /// <summary>
        /// The one thing that keeps a sale from being made now (a text key) and the firm of it that it is about, the first of them in its way; null when nothing does. With <paramref name="stays"/>
        /// the player stays as the boss, so nothing has to be handed over yet. One of several firms whose business is not the player's at this moment goes with nobody: the sale waits until the
        /// day has taken it off the cap table.
        /// </summary>
        private string SaleWhy(List<string> places, bool stays, out string at)
        {
            return JointSaleRules.Blocked(places, p => places.Count > 1 && !StillHere(p) ? ExitBridges.GenericRefusal : stays ? null : ExitBridges.WhyNotHand(p), out at);
        }

        private bool StillHere(string place) => FirmOf(place) != null && (ExitBridges.StillHeld == null || ExitBridges.StillHeld(place));

        /// <summary>What <see cref="SaleWhy"/> found, in words: for a firm alone as the sales of businesses say it, for a joint one with the name of the firm it is about.</summary>
        private string SaleWhyWords(List<string> places, string at, string why)
        {
            return places.Count > 1 ? TechText.Fill("reallife_exit_refuse_site", "firm", SiteName(at), "why", TechText.T(why)) : TechText.T(why);
        }

        private void RefuseSale(List<string> places, string at, string why)
        {
            if (places.Count < 2)
            {
                Notifications.ShowError(why);
                return;
            }
            Notifications.Show(NotificationType.Error, "reallife_exit_refuse_site", Data("firm", SiteName(at), "why", TechText.T(why)), 8f, null, null, true, false);
        }

        // ---------------------------------------------------------------- the hand-over

        // A firm handed to its buyer: true only once the business is no longer the player's. Said done while it still is, it is never taken as handed over.
        private bool Passed(string place, string buyer)
        {
            if (!ExitBridges.HandOver(place, buyer))
            {
                return false;
            }
            if (ExitBridges.StillHeld != null && ExitBridges.StillHeld(place))
            {
                Logger?.Warn("Tech: the hand-over of " + SiteName(place) + " to " + buyer + " said it was done but the business is still the player's.");
                return false;
            }
            return true;
        }

        /// <summary>
        /// The firms of a joint sale the game would not hand over with the first one. They are sold and paid for like the rest, so they are held for the buyer as the firm of a contract that is
        /// over is, and tried again every day (<see cref="TermHand"/>); the player is told which waits.
        /// </summary>
        internal void KeepLeft(List<string> left, string name, string buyer, int buyerId, int buyerKind, long price, int day)
        {
            if (left.Count == 0 || _terms == null)
            {
                return;
            }
            TermDeal d = SaleTermRules.Left(_terms, left, name, buyer, buyerId, buyerKind, price, day);
            Logger?.Warn("Tech: " + left.Count + " firm(s) sold with " + name + " to " + buyer + " on day " + day + " could not be handed over yet; deal " + d.Id + " holds them for the buyer.");
            TellHandWait(d, d.Place, ExitBridges.GenericRefusal, day);
        }

        // ---------------------------------------------------------------- the firms of a contract

        private static List<string> DealPlaces(TermDeal d)
        {
            var places = new List<string>(1 + d.Sites.Count) { d.Place };
            places.AddRange(d.Sites);
            return places;
        }

        // The name of a firm of a deal as it is called now; the one it was sold under where no firm is found.
        private string DealName(TermDeal d, string place)
        {
            string name = SiteName(place);
            return name.Length > 0 ? name : d.Firm;
        }

        // What keeps the firms of a contract that is over from passing to their buyer now, and which of them it is about.
        private string DealWhy(TermDeal d, List<string> places, out string at)
        {
            string why = SaleWhy(places, false, out at);
            if (why == null && (ExitBridges.HandOver == null || !BossReady(d.Place)))
            {
                why = SaleTermRules.WhyBoss;
            }
            at = at ?? d.Place;
            return why;
        }

        /// <summary>Why the firms of a deal wait to pass to their buyer, for its page: what is in the way now, with the firm it is about.</summary>
        internal string HandWaitWords(TermDeal d)
        {
            string why = DealWhy(d, DealPlaces(d), out string at) ?? ExitBridges.GenericRefusal;
            return TechText.Fill("reallife_terms_note_hand_wait", "firm", DealName(d, at), "buyer", d.Buyer, "why", TechText.T(SaleTermRules.WaitKey(why)));
        }

        // The firms of a contract before its day is read: one that is gone leaves the deal. The one the deal is kept under is waited for as a firm alone is, then the next takes its place.
        private void DealFirms(TermDeal d)
        {
            for (int i = d.Sites.Count - 1; i >= 0; i--)
            {
                if (!SiteStands(d.Sites[i]))
                {
                    Logger?.Info("Tech: the firm at " + Where(d.Sites[i]) + " is gone and left the contract of deal " + d.Id + ".");
                    d.Sites.RemoveAt(i);
                    ChangedTech();
                }
            }
            if (d.Sites.Count > 0 && d.Absent >= SaleTermCatalogue.AbsentMost)
            {
                Logger?.Info("Tech: the firm at " + Where(d.Place) + " is gone; the contract of deal " + d.Id + " goes on with the firm at " + Where(d.Sites[0]) + ".");
                d.Leave(d.Place);
                d.Absent = 0;
                ChangedTech();
            }
        }

        // The takings and customers of all the firms a contract holds, which its target and its reviews are about. False when one of them is not found today: its books are not read as nothing.
        private bool DealFigures(TermDeal d, FirmPlace firm, out long takings, out long customers)
        {
            TermFigures(firm, out takings, out customers);
            for (int i = 0; i < d.Sites.Count; i++)
            {
                FirmPlace site = FirmOf(d.Sites[i]);
                if (site == null)
                {
                    return false;
                }
                TermFigures(site, out long more, out long people);
                takings += more;
                customers += people;
            }
            return true;
        }

        // The profit of the other firms a contract holds over the last days, cents at today's prices: their owner's, as the first one's is.
        private long DealProfit(TermDeal d, int days)
        {
            long sum = 0;
            for (int i = 0; i < d.Sites.Count; i++)
            {
                FirmPlace site = FirmOf(d.Sites[i]);
                sum += site != null && site.Reg != null ? FirmProfitSum(site, days) : 0L;
            }
            return sum;
        }

        // ---------------------------------------------------------------- the offers

        // The firms of a joint firm are others than the ones its standing offers were made for, so the buyers take them back, each with its notice.
        private void OffersBack(string place)
        {
            FirmExit e = _exits != null ? _exits.Exit(place, false) : null;
            for (int i = 0; e != null && i < e.Offers.Count; i++)
            {
                TellTech(NotificationType.Warning, "reallife_exit_note_buyer_gone", Data("firm", SiteName(place), "buyer", e.Offers[i].Name), TabFunding, ExitRow + place);
            }
            ClearOffers(place);
        }
    }
}

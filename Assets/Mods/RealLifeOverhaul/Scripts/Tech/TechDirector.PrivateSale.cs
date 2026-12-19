using System;
using RealLifeOverhaul.Economy;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// A firm sold privately in the Services app (Economy/Services/ServicesDirector.Sale): what its other holders get of the price, and the cap table settled as an accepted offer settles
    /// it (<see cref="ExitAccept"/>). Asked on a click and when the app's page is written, never per frame. With the venture part off a firm has no holders to ask about.
    /// </summary>
    public sealed partial class TechDirector
    {
        /// <summary>What a private sale at a price pays the other holders of a firm, and the player's own gain. <paramref name="now"/> (the sale itself, not a page) has the cap table
        /// first agree with the firm's stock, as an accepted offer has.</summary>
        internal SaleShares PrivateShares(string place, int price, int fixtures, bool now)
        {
            Cap c = _ventureOn && _venture != null ? _venture.CapOf(place) : null;
            if (c == null || Save == null)
            {
                return default(SaleShares);
            }
            if (now)
            {
                StockSyncFor(place, c, Save.Day);
            }
            return PrivateSaleRules.Of(_gains, c, place, price, fixtures, Save.Day, Prices.Level, HeldIn(c), HasStock(place));
        }

        /// <summary>The wallet's floor for a firm lifted while it is being sold, since the sale settles it and it is not counted twice, or put back when the sale is called off.</summary>
        internal void PrivateHold(string place, bool on)
        {
            Cap c = _ventureOn && _venture != null ? _venture.CapOf(place) : null;
            if (c != null && c.Acc.Open && ExitRules.Shared(c))
            {
                c.Acc.Wound = on;
            }
        }

        /// <summary>
        /// The business has passed to its buyer and the price is in the wallet: the other holders are paid the sums the player said yes to, the player's gain is noted, the firm's stock
        /// leaves the market and the cap table ends, all as an accepted offer does it. Nothing for a firm that is the player's whole.
        /// </summary>
        internal void PrivateSettle(string place, string name, string buyer, int price, int fixtures, SaleShares s)
        {
            Cap c = _ventureOn && _venture != null ? _venture.CapOf(place) : null;
            if (c == null || Save == null || !s.Shared)
            {
                return;
            }
            int day = Save.Day;
            SaleResult r = PrivateSaleRules.Result(c, price, day, Prices.Level, s.Held);
            VentureGame.Pay(s.Investors * 100L, VentureGame.WindKey, name, null, true);
            VentureGame.Pay(s.Partners * 100L, VentureGame.PartnersKey, name, null, true);
            long gain = ExitGains.ForSale(_gains, c, place, name, r.Player, Math.Max(0, fixtures) * 100L, day, Prices.Level);   // before the cap table goes
            for (int i = 0; i < _people.Count; i++)
            {
                if (OfCap(c, _people[i].File.Place))
                {
                    _people[i].File.Options = 0;   // paid out: staff who stay with the player hold nothing of a firm that is gone
                }
            }
            StockSold(place, c, r.Pot, day);   // its stock leaves the market, each share paid what the waterfall pays the public's
            _venture.Caps.Remove(c);
            FirmExit e = _exits != null ? _exits.Exit(place, false) : null;
            if (e != null)
            {
                e.Offers.Clear();   // the firm is sold: no offer, agreed sale or way to the market of it stands
                e.Agreed = null;
                e.SoldDay = day;
                e.SoldFor = r.Price;
                e.SoldTo = buyer;
                e.Stage = ListStage.None;
            }
            RefreshFloor(day);
            GainNotice(name, gain);
            Logger?.Info("Tech: " + name + " sold privately to " + buyer + " on day " + day + " for " + price + ": the firm's account held " + TechText.Cents(Level(r.Cash))
                         + ", a director's loan " + TechText.Cents(Level(r.Loan)) + ", the bridge " + TechText.Cents(Level(r.Bridge)) + "; the investors were paid " + s.Investors
                         + ", the co-founders and the staff with options " + s.Partners + GainLog(gain) + ".");
            ChangedTech();
        }
    }
}

using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>A startup of the city as the holding company's Deals tab offers it: its figures and what buying it out would cost. Whole money at today's prices.</summary>
    public sealed class StartupOffer
    {
        public int Id;
        public string Name = string.Empty, Founder = string.Empty;
        public int Sector, Market, Stage;
        public bool Raising;
        public long Mrr;                // recurring revenue a month
        public long Cash;               // what it holds: its assets, which the price includes
        public long Price;              // what a buy-out costs: <see cref="VentureRules.BuyPrice"/>
        public int Multiple;            // times a year's recurring revenue, 3 to 9
        public long Back;               // what the player's own lines (as an angel or from the fund) would be paid back of the price
        public int Customers;           // customers of its product in the market, 0 when none is counted
        public bool Held;               // the player holds it already
    }

    /// <summary>
    /// What the holding company does with the city's startups (Wiring/HoldingLinks): lists the ones that can be bought out, prices a buy-out, buys one out and holds it or folds it into one
    /// of the player's firms, pays a held startup's dividend, and says who bought one that was sold. The cap table and the sale are <see cref="VentureRules"/>'s; nothing here runs each frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        /// <summary>Whole money at today's prices from cents at the start's prices.</summary>
        private long Whole(long cents) => Level(cents) / 100;

        /// <summary>The startups that can be bought out, cheapest first, at most <paramref name="most"/>: the ones alive and not held. False while the venture part is off.</summary>
        internal bool HoldingOffers(List<StartupOffer> into, int most)
        {
            into.Clear();
            if (!_ventureOn || _venture == null)
            {
                return false;
            }
            for (int i = 0; i < _venture.Startups.Count; i++)
            {
                Startup s = _venture.Startups[i];
                if (s.Alive && !VentureRules.HeldWhole(s))
                {
                    into.Add(OfferOf(s));
                }
            }
            into.Sort((a, b) => a.Price != b.Price ? a.Price.CompareTo(b.Price) : a.Id.CompareTo(b.Id));
            if (into.Count > most)
            {
                into.RemoveRange(most, into.Count - most);
            }
            return true;
        }

        private StartupOffer OfferOf(Startup s)
        {
            int multiple = VentureRules.HeldMultiple(s.Stage, s.State == (int)StartupState.Raising, s.FailedRaises);
            long price = VentureRules.BuyPrice(s, multiple);
            long[] pay = VentureRules.Waterfall(s.Holders, price);
            long back = 0;
            for (int i = 0; i < s.Holders.Count; i++)
            {
                back += s.Holders[i].Players ? pay[i] : 0;
            }
            RivalProduct r = _sectorOn && _sector != null ? _sector.StartupProduct(s.Id) : null;
            return new StartupOffer
            {
                Id = s.Id, Name = s.Name, Founder = s.Founder, Sector = s.Sector, Stage = s.Stage, Raising = s.State == (int)StartupState.Raising,
                Mrr = Whole(VentureRules.Takes(s)), Cash = Whole(s.Cash),   // what it takes in a month, at the profit option: the dividend a holding is paid follows it
                Price = Whole(price), Multiple = multiple, Back = Whole(back), Market = StartupMarketOf(s), Customers = r != null ? (int)Math.Min(int.MaxValue, Math.Max(0, r.Customers)) : 0
            };
        }

        private static int StartupMarketOf(Startup s)
        {
            return s.Sector >= 0 && s.Sector < SectorCatalogue.StartupMarket.Length ? SectorCatalogue.StartupMarket[s.Sector] : -1;
        }

        /// <summary>The offer for one startup as it stands now; false when it is gone (sold, failed or listed) or held.</summary>
        internal bool HoldingOffer(int id, out StartupOffer offer)
        {
            Startup s = _ventureOn && _venture != null ? _venture.StartupOf(id) : null;
            offer = s != null && s.Alive && !VentureRules.HeldWhole(s) ? OfferOf(s) : null;
            return offer != null;
        }

        /// <summary>The name of the company that bought a startup the city sold, or empty when it is not known.</summary>
        internal string HoldingBuyer(int id)
        {
            RivalProduct r = _sectorOn && _sector != null ? _sector.StartupProduct(id) : null;
            RivalryRec rec = r != null && _rival != null ? _rival.RecOf(r.Id) : null;
            return rec != null && rec.Backer >= 0 && rec.Backer < HiringCatalogue.RivalFirms.Length ? HiringCatalogue.RivalFirms[rec.Backer] : string.Empty;
        }

        /// <summary>The player's firms that sell in a market with a live product, by place and name, for a startup to be folded into.</summary>
        internal void HoldingFirms(int market, List<KeyValuePair<string, string>> into)
        {
            into.Clear();
            if (!_firmsOn || _firmsFile == null || market < 0)
            {
                return;
            }
            for (int i = 0; i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                FirmPlace firm = p.Live && SectorRules.MarketOf(p) == market ? FirmOf(p.Place) : null;
                if (firm == null)
                {
                    continue;
                }
                bool seen = false;
                for (int k = 0; k < into.Count && !seen; k++)
                {
                    seen = into[k].Key == p.Place;
                }
                if (!seen)
                {
                    into.Add(new KeyValuePair<string, string>(p.Place, firm.File.Name));
                }
            }
        }

        /// <summary>
        /// The player buys a startup out at a price (whole money at today's prices): kept as it was and held outright, or folded into the firm at <paramref name="firmPlace"/>, whose product in
        /// the market takes a part of its customers. The money is the caller's; the player's own lines are paid back here. False, and nothing changed, when the startup is gone or the firm
        /// has no live product in its market. <paramref name="moved"/> is how many customers came over; <paramref name="back"/> what the player's own lines were paid, whole money.
        /// </summary>
        internal bool HoldingBuy(int id, long price, string firmPlace, out long back, out long moved, out string product)
        {
            back = moved = 0;
            product = string.Empty;
            Startup s = _ventureOn && _venture != null ? _venture.StartupOf(id) : null;
            if (s == null || !s.Alive || VentureRules.HeldWhole(s) || price < 1 || Save == null)
            {
                return false;
            }
            long cents = price * 100 * 1000 / Math.Max(1, Prices.Level);
            if (string.IsNullOrEmpty(firmPlace))
            {
                var bought = new List<Holder>(s.Holders.Count);
                if (!VentureRules.TakeOver(s, cents, bought, out long own))
                {
                    return false;
                }
                PayOutLines(bought, s.Name);
                back = Whole(own);
                ChangedTech();
                return true;
            }
            Product mine = HoldingProduct(firmPlace, StartupMarketOf(s));
            if (mine == null)
            {
                return false;
            }
            RivalProduct r = _sectorOn && _sector != null ? _sector.StartupProduct(id) : null;
            long[] pay = VentureRules.MergeIn(_venture, s, cents, r != null ? r.Customers : 0, out moved);
            long own2 = 0;
            for (int i = 0; i < s.Holders.Count && i < pay.Length; i++)
            {
                own2 += s.Holders[i].Players ? pay[i] : 0;
            }
            PayOut(s);
            back = Whole(own2);
            if (r != null)
            {
                r.Customers = 0;   // its product goes with the startup (SectorRules.Startups takes it off the market on the next day); the customers that stay are the player's now
            }
            if (moved > 0)
            {
                if (mine.Segment == (int)Segment.Consumer)
                {
                    mine.Free += moved;
                }
                else
                {
                    mine.Users += moved;
                }
            }
            product = mine.Name;
            ChangedTech();
            return true;
        }

        // The player's live product at a firm in a market that has most customers already: the one a bought product's customers move to.
        private Product HoldingProduct(string place, int market)
        {
            Product best = null;
            for (int i = 0; _firmsOn && _firmsFile != null && i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                if (p.Place == place && p.Live && SectorRules.MarketOf(p) == market && (best == null || SectorRules.Have(p) > SectorRules.Have(best)))
                {
                    best = p;
                }
            }
            return best;
        }

        /// <summary>
        /// The answers of <see cref="HeldMonthly"/> for a startup that is gone and for one it cannot read: the holding company's HoldingCatalogue.HeldGone and HeldPaused (a check holds them equal).
        /// </summary>
        internal const long HeldGoneAnswer = -1, HeldPausedAnswer = -2;

        /// <summary>
        /// A held startup's recurring revenue a month, whole money at today's prices; -1 when it is gone or no longer held outright, -2 while the venture part is not running (nothing can be
        /// read, so the startup is neither gone nor paid).
        /// </summary>
        internal long HeldMonthly(int id)
        {
            if (!_ventureOn || _venture == null)
            {
                return HeldPausedAnswer;
            }
            Startup s = _venture.StartupOf(id);
            return s != null && s.Alive && VentureRules.HeldWhole(s) ? Whole(VentureRules.Takes(s)) : HeldGoneAnswer;
        }

        /// <summary>True while the venture part runs: the startups of the city can be read and bought, and a startup held can be told gone.</summary>
        internal bool StartupsRun => _ventureOn && _venture != null;

        /// <summary>A held startup's dividend paid to the player, whole money: taxed as a stock's dividend is, as the dividend of a stake kept in a sale is.</summary>
        internal void HoldingDividend(string name, long money)
        {
            if (money > 0)
            {
                PayDividend(name, money * 100);
            }
        }
    }
}

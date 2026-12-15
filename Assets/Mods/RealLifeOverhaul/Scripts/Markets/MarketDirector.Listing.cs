using System;

namespace RealLifeOverhaul.Markets
{
    /// <summary>Part of the market director: the player's way to the market, from the advisers to the prospectus.</summary>
    public sealed partial class MarketDirector
    {
        public bool Requirements(out Requirement[] requirements)
        {
            requirements = _requirements;
            ListingFile f = Listing;
            if (f == null)
            {
                return false;
            }
            return ListingBook.Requirements(f, Facts(), Save.Day, Year, Level, _requirements);
        }

        /// <summary>What the company looks worth to the advisers now, from its books.</summary>
        public double Worth()
        {
            ListingFile f = Listing;
            if (f == null)
            {
                return 0.0;
            }
            return Worth(f, Facts().Debt);
        }

        private double Worth(ListingFile f, long debt)
        {
            Named(f);
            return ListingBook.Worth(f, _engine.State.Me, Save.Day, Year, _engine.State.Env, debt);
        }

        private readonly long[] _takings = new long[MarketInputs.Trades.Length];   // the player's takings by trade over the last quarter (Takings)
        private int _classifiedDay = -1, _namedDay = -1;

        // The company's name to begin with, until the prospectus gives it its own: the largest business's, read again once a day while the way is
        // not yet at the prospectus, so a business sold does not stay on the page as the company. Its sector follows what it earns in until the
        // prospectus is out, once a day at most.
        private void Named(ListingFile f)
        {
            if (f.Stage < ListingStage.Building && !f.Test && (string.IsNullOrEmpty(f.Name) || Save.Day != _namedDay))
            {
                _namedDay = Save.Day;
                string now = MarketBridges.Name != null ? MarketBridges.Name() ?? string.Empty : string.Empty;
                if (now != f.Name)
                {
                    f.Name = now;
                    f.Ticker = ListingRules.TickerOf(now);
                }
            }
            else if (string.IsNullOrEmpty(f.Name))
            {
                f.Name = MarketBridges.Name != null ? MarketBridges.Name() ?? string.Empty : string.Empty;
                f.Ticker = ListingRules.TickerOf(f.Name);
            }
            if (f.Stage <= ListingStage.Audited && Save.Day != _classifiedDay)
            {
                _classifiedDay = Save.Day;
                Classify(f);
            }
        }

        // The sector and trade the last quarter's takings are most in; as they were when it earned nothing.
        private void Classify(ListingFile f)
        {
            if (!Takings(Save.Day, out int _))
            {
                return;
            }
            int sector = ListingSector.Leading(_takings, out int trade);
            if (sector >= 0)
            {
                f.Sector = sector;
                f.Trade = trade;
            }
        }

        // The player's takings by trade over the last quarter's statement days into _takings; false when there are none.
        private bool Takings(int day, out int days)
        {
            days = Math.Max(7, Year / 4);
            Array.Clear(_takings, 0, _takings.Length);
            MarketBridges.TradeTakings?.Invoke(day - days, day, _takings);
            for (int t = 0; t < _takings.Length; t++)
            {
                if (_takings[t] > 0)
                {
                    return true;
                }
            }
            return false;
        }

        public long Retainer()
        {
            return ListingBook.Retainer(Worth(), Level);
        }

        public long AuditFee()
        {
            ListingFile f = Listing;
            if (f == null)
            {
                return 0;
            }
            ListingBook.Last(f, Save.Day, Year, 4, out long turnover, out long _, out int _);
            return ListingBook.AuditFee(turnover, Level);
        }

        private OwnWhy WayBlocked()
        {
            if (!Running)
            {
                return OwnWhy.NotListed;
            }
            if (_following || GoingPublic.IsGuest)
            {
                return OwnWhy.Suspended;
            }
            if (!Settings.MarketsListing)
            {
                return OwnWhy.Off;
            }
            return OwnWhy.None;
        }

        /// <summary>
        /// Why the advisers cannot be taken on now but for the money (None: they can): the one list <see cref="Engage"/> and the Exchange House's desk read.
        /// <paramref name="asked"/>: the requirements when the caller has just read them, so the facts of every registration are not walked again.
        /// </summary>
        public OwnWhy EngageWhy(Requirement[] asked = null)
        {
            OwnWhy why = WayBlocked();
            if (why != OwnWhy.None)
            {
                return why;
            }
            if (Listing.Stage != ListingStage.None || _engine.MineListed() != null)
            {
                return OwnWhy.TooMuch;
            }
            if (asked == null)
            {
                Requirements(out asked);
            }
            return ListingBook.ReadyForAdvisers(asked) ? OwnWhy.None : OwnWhy.NotReady;
        }

        /// <summary>The advisers taken on: every requirement but the audit met, their retainer paid now.</summary>
        public OwnWhy Engage()
        {
            FinishMoment();
            OwnWhy why = EngageWhy();
            ListingFile f = Listing;
            if (why != OwnWhy.None)
            {
                return why;
            }
            long fee = Retainer();
            Named(f);
            if (!_engine.Wallet.Take(fee, ListingMoney.Advisers, f.Name))
            {
                return OwnWhy.NoMoney;
            }
            f.Stage = ListingStage.Advised;
            f.AdvisedDay = Save.Day;
            f.Fees += fee;
            Logger?.Info("Listing: advisers engaged on day " + Save.Day + " for " + fee + " (the company looks worth " + Worth().ToString("F0") + ").");
            Moved();
            return OwnWhy.None;
        }

        /// <summary>Why the audit cannot be ordered now but for the money (None: it can).</summary>
        public OwnWhy AuditWhy()
        {
            OwnWhy why = WayBlocked();
            if (why != OwnWhy.None)
            {
                return why;
            }
            ListingStage stage = Listing.Stage;
            return stage == ListingStage.Advised || stage == ListingStage.Audited ? OwnWhy.None : OwnWhy.NotReady;
        }

        /// <summary>The audit ordered: its fee now, signed some days on.</summary>
        public OwnWhy OrderAudit()
        {
            FinishMoment();
            OwnWhy why = AuditWhy();
            ListingFile f = Listing;
            if (why != OwnWhy.None)
            {
                return why;
            }
            long fee = AuditFee();
            if (!_engine.Wallet.Take(fee, ListingMoney.Audit, f.Name))
            {
                return OwnWhy.NoMoney;
            }
            f.Stage = ListingStage.Auditing;
            f.AuditFrom = Save.Day;
            f.AuditDone = Save.Day + ListingCatalogue.AuditDays;
            f.Fees += fee;
            Logger?.Info("Listing: the audit ordered on day " + Save.Day + " for " + fee + ", to be signed on day " + f.AuditDone + ".");
            Moved();
            return OwnWhy.None;
        }

        /// <summary>Why the prospectus cannot be published now (None: it can).</summary>
        public OwnWhy PublishWhy()
        {
            OwnWhy why = WayBlocked();
            if (why != OwnWhy.None)
            {
                return why;
            }
            return Listing.Stage == ListingStage.Audited && Requirements(out Requirement[] _) ? OwnWhy.None : OwnWhy.NotReady;
        }

        /// <summary>The prospectus published with every requirement met: the book is open from today and priced after its last day.</summary>
        public OwnWhy Publish(string name, int floatBp, int walkCents)
        {
            FinishMoment();
            OwnWhy why = PublishWhy();
            ListingFile f = Listing;
            if (why != OwnWhy.None)
            {
                return why;
            }
            Named(f);
            if (!string.IsNullOrEmpty(name))
            {
                f.Name = MarketStore.Clean(name.Trim());
                f.Ticker = ListingRules.TickerOf(f.Name);
            }
            ListingFacts facts = Facts();
            MarketEnv env = _engine.State.Env;
            int day = Save.Day;
            double worth = ListingBook.Worth(f, _engine.State.Me, day, Year, env, facts.Debt);
            f.OldShares = ListingBook.FounderShares(worth, Level);
            f.NewShares = ListingBook.NewShares(f.OldShares, ListingBook.FloatStep(floatBp));
            ListingBook.Prospectus(f, floatBp, ListingBook.FairCents(f, _engine.State.Me, day, Year, env, facts.Debt), walkCents);
            f.Stage = ListingStage.Building;
            f.BookFrom = day;
            f.BookEnd = MarketTrading.MarketDays(day, ListingCatalogue.BookDays);
            f.PriceCents = 0;
            f.ListDay = 0;
            Logger?.Info("Listing: the prospectus of " + f.Name + " (" + f.Ticker + ") on day " + day + ": " + f.NewShares + " new shares (" + f.FloatBp + " bp) beside the founder's "
                         + f.OldShares + ", a share worth " + f.FairCents + " cents by the books, the range " + f.LowCents + " to " + f.HighCents + ", the least taken " + f.WalkCents
                         + "; the book is priced at the open of day " + f.BookEnd + ".");
            Draft.Reset();   // written down and filed: the next prospectus starts from the defaults
            Moved();
            return OwnWhy.None;
        }

        /// <summary>The offer withdrawn before it is priced; the audit stands while good, nothing paid comes back.</summary>
        public bool Withdraw()
        {
            FinishMoment();
            ListingFile f = Listing;
            if (f == null || !f.OnTheWay || f.Stage == ListingStage.Priced || _following)
            {
                return false;
            }
            f.Stage = f.Stage == ListingStage.Building ? ListingStage.Audited : ListingStage.None;
            f.BookEnd = 0;
            Logger?.Info("Listing: the offer withdrawn on day " + Save.Day + ".");
            Moved();
            return true;
        }
    }
}

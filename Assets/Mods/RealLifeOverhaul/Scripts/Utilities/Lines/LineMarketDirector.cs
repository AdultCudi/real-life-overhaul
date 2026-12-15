using System;
using System.Collections.Generic;
using System.Globalization;
using BAModAPI;
using UI.Notification;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The line tenders of one save: the cloud firms' calls for a dedicated line, the bids of the player's broadband company made at the headquarters' desk, the buyers' choices on the closing
    /// morning, and the lines the company wins, which it bills from the day they are live to the day they end. Owned by <see cref="UtilitiesDirector"/>, which gives it the morning, the day and
    /// the save; every rule is <see cref="LineMarketRules"/>'s, every touch of the game <see cref="LineMarketGame"/>'s, every text <see cref="LineMarketText"/>'s. With the option off no tender
    /// opens, none is taken, an open one is dropped quietly, and a line already won keeps paying to its end. Parts: .View (the Lines tab's rows and box), .Tests. Cost a frame: nothing. The morning
    /// loops over twelve halls, the day over at most 24 lines; a page asks for a few integer sums.
    /// </summary>
    public sealed partial class LineMarketDirector
    {
        public static IModLogger Logger => UtilitiesDirector.Logger;

        private readonly UtilitiesDirector _owner;
        private LineMarketFile _file;                       // null: the save's entry could not be read and is kept as it was; nothing runs
        private readonly int[] _weights = new int[LineMarketCatalogue.Bidders];
        private readonly List<string> _open = new List<string>(12);
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public LineMarketDirector(UtilitiesDirector owner)
        {
            _owner = owner;
            _file = new LineMarketFile();
        }

        public LineMarketFile File => _file;

        /// <summary>True while the market runs: its entry was read, and Competing line providers is on.</summary>
        public bool On => _file != null && Settings.Utilities && Settings.UtilitiesLineMarket;

        /// <summary>True while desk sessions run (the master option and the sessions' own): a bid is a session at the headquarters' desk, so none can be made without them.</summary>
        internal static bool DesksOn => Settings.LivingPopulation && Settings.LivingDesks;

        private UtilitiesState State => _owner.State;
        private Network Net => _owner.State != null ? _owner.State.Network : null;

        /// <summary>True if the company is running and has a network open in the district on a day: the one place it can bid.</summary>
        public bool CompanyHere(string district, int day)
        {
            Network n = Net;
            if (n == null || !n.Running || string.IsNullOrEmpty(district))
            {
                return false;
            }
            int d = n.IndexOf(district);
            return d >= 0 && n.Open(d, day);
        }

        private int Trust(string district, int day)
        {
            Network n = Net;
            int d = n != null ? n.IndexOf(district) : -1;
            return n != null && d >= 0 ? BroadbandRules.Trust(n, d, day, LineMarketGame.MonthDays) : 0;
        }

        private void OpenDistricts(int day, List<string> into)
        {
            into.Clear();
            Network n = Net;
            for (int d = 0; n != null && n.Running && d < n.Count; d++)
            {
                if (n.Open(d, day))
                {
                    into.Add(n.Id[d]);
                }
            }
        }

        // ------------------------------------------------------------------------------------------------- the save

        /// <summary>Reads the save's entry; a save without one starts the market afresh, one this version cannot read is kept as it was and the market stays still.</summary>
        public void Load(Dictionary<string, string> data)
        {
            _file = LineMarketStore.Load(data);
            Logger?.Info("Line market: " + (_file == null ? "the save's entry could not be read and is kept as it was; no tender is put out this session."
                : _file.Tenders.Count + " tender(s) and " + _file.Lines.Count + " line(s) read from the save."));
        }

        public void Save(Dictionary<string, string> data)
        {
            if (_file != null && (_file.Since != 0 || _file.Tenders.Count > 0 || _file.Lines.Count > 0))
            {
                LineMarketStore.Save(data, _file);
            }
        }

        /// <summary>A save is left: the next one starts from its own entry.</summary>
        public void Reset()
        {
            _file = new LineMarketFile();
        }

        // ------------------------------------------------------------------------------------------------- the morning

        /// <summary>
        /// A morning: each hall's open tender that has closed is decided, and each hall whose next tender is due puts it out. With the option off an open tender is dropped and nothing opens.
        /// One transition a hall a pass, two when a long sleep carried a tender past its closing.
        /// </summary>
        public void Morning(int today)
        {
            if (_file == null || State == null)
            {
                return;
            }
            if (!On)
            {
                DropOpen(today);
                return;
            }
            if (_file.Since == 0)
            {
                _file.Since = today;   // the market begins on the first morning it runs, so a save with the option off from the start keeps no entry
            }
            for (int r = 0; r < _file.Halls.Length; r++)
            {
                LineHall h = _file.Halls[r];
                if (h.NextOpen == 0 && h.OpenId < 0)
                {
                    h.NextOpen = LineMarketRules.FirstOpen(State.Seed, _file.Since, r);
                }
                if (h.OpenId >= 0 && _file.Find(h.OpenId) == null)
                {
                    h.OpenId = -1;   // a tender the books no longer hold: the hall is never left waiting on it
                    h.NextOpen = today;
                }
                for (int pass = 0; pass < 2; pass++)
                {
                    LineTender t = h.OpenId >= 0 ? _file.Find(h.OpenId) : null;
                    if (t != null && today >= t.CloseDay)
                    {
                        Resolve(t, today);
                    }
                    else if (t == null && h.OpenId < 0 && h.NextOpen > 0 && today >= h.NextOpen)
                    {
                        OpenTender(r, h, today, false);
                    }
                    else
                    {
                        break;
                    }
                }
            }
            _file.Trim();
        }

        // The option is off: the tenders open are dropped without a word, and each hall asks again after a spell once it is on.
        private void DropOpen(int today)
        {
            for (int r = 0; r < _file.Halls.Length; r++)
            {
                LineHall h = _file.Halls[r];
                LineTender t = h.OpenId >= 0 ? _file.Find(h.OpenId) : null;
                if (h.OpenId < 0)
                {
                    continue;
                }
                if (t != null)
                {
                    _file.Tenders.Remove(t);
                    h.Seq = Math.Max(0, h.Seq - 1);
                }
                h.OpenId = -1;
                h.NextOpen = today + LineMarketCatalogue.FirstLeast;
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Line market check (option off): the open tender of hall " + r + " was dropped, and the hall asks again from day " + h.NextOpen + ": PASS");
                }
            }
        }

        /// <summary>Puts a hall's next tender out (the rules' own): the rivals' quotes frozen as they stand, the player told when the company could bid. Null when the city has no district.</summary>
        private LineTender OpenTender(int r, LineHall h, int today, bool onOwnNetwork)
        {
            UtilitiesState s = State;
            OpenDistricts(today, _open);
            int openDay = onOwnNetwork || h.NextOpen <= 0 ? today : Math.Min(h.NextOpen, today);
            LineTender t = LineMarketRules.NewTender(s.Seed, s.LineSince, LineProviderRules.Quarter(s.Month), r, h, openDay, _owner.LineCities(), _open, onOwnNetwork);
            if (t == null)
            {
                return null;
            }
            _file.Tenders.Add(t);
            bool could = CompanyHere(t.District, openDay);
            if (could && t.CloseDay > today)   // a tender a long absence carried past its closing is settled this same morning: nobody is told of one they could never bid on
            {
                t.Told = true;
                string key = t.Holder == LineMarketCatalogue.Company ? "reallife_net_toast_tender_renewal" : "reallife_net_toast_tender_open";
                LineMarketGame.Tell(NotificationType.Info, UtilitiesText.T(key, "buyer", LineMarketText.Buyer(r), "speed", LineMarketText.Size(t.Step), "district", LineMarketText.District(t.District),
                    "day", LineMarketText.Day(t.CloseDay)), 14f);
            }
            _owner.Changed();
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Line market check (tender open): hall " + r + " (" + LineMarketText.Buyer(r) + ") asks for step " + t.Step + " in " + t.District + " from day " + openDay + " to "
                    + t.CloseDay
                             + ", " + t.Quotes.Count + " quote(s), the lowest " + LineMarketRules.Lowest(t.Quotes) + " per mille, " + (could ? "the company can bid" : "the company cannot bid") + ": "
                             + (t.Quotes.Count > 0 && t.CloseDay - t.OpenDay == LineMarketCatalogue.OpenDays ? "PASS" : "FAIL (no quote or the wrong window)"));
            }
            return t;
        }

        /// <summary>A tender whose time is up: the rules choose and keep the result, the line is added when the company won it, and the player is told when they bid.</summary>
        private void Resolve(LineTender t, int today)
        {
            LineHall h = _file.Halls[t.Hall];
            LineResult r = LineMarketRules.Close(State.Seed, t, h, Trust(t.District, t.CloseDay), today, out int term);
            bool won = r.Winner == LineMarketCatalogue.Company && t.Bid != null;
            if (won)
            {
                _file.Lines.Add(new LineHeld
                {
                    TenderId = t.Id, Hall = t.Hall, District = t.District, Step = t.Step, Share = t.Bid.Share, FeeShare = t.Holder == LineMarketCatalogue.Company ? 0 : t.Bid.FeeShare,
                    LiveDay = r.Live, EndDay = r.Live + term, Installed = t.Holder == LineMarketCatalogue.Company, Renewal = t.Holder == LineMarketCatalogue.Company
                });
            }
            if (t.Bid != null)
            {
                string buyer = LineMarketText.Buyer(t.Hall), speed = LineMarketText.Size(t.Step), district = LineMarketText.District(t.District);
                int level = LineMarketGame.Level;
                if (won)
                {
                    LineMarketGame.Tell(NotificationType.Success, UtilitiesText.T("reallife_net_toast_tender_won", "buyer", buyer, "speed", speed, "district", district,
                        "price", LineMarketText.Price(t.Step, t.Bid.Share, level), "live", LineMarketText.Day(r.Live), "term", LineMarketText.Whole(term)), 16f);
                }
                else
                {
                    LineMarketGame.Tell(NotificationType.Warning, UtilitiesText.T("reallife_net_toast_tender_lost", "buyer", buyer, "speed", speed, "district", district,
                        "winner", LineMarketText.Bidder(r.Winner), "price", LineMarketText.Price(t.Step, r.Share, level), "bid", LineMarketText.Price(t.Step, t.Bid.Share, level)), 16f);
                }
            }
            _owner.Changed();
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Line market check (tender closed): " + t.Id + " of hall " + t.Hall + " went to bidder " + r.Winner + " at " + r.Share + " per mille, live on day " + r.Live
                    + " for " + term
                             + " days, " + (t.Bid != null ? "the company bid " + t.Bid.Share + " per mille and " + (won ? "won" : "lost") : "the company did not bid")
                                 + ", the hall's next tender opens on day " + h.NextOpen
                             + ": " + (r.Winner >= 0 && h.NextOpen > t.CloseDay ? "PASS" : "FAIL (no winner, or the next tender is not after this one)"));
            }
        }

        // ------------------------------------------------------------------------------------------------- the day

        /// <summary>
        /// An ended day: each line the company carries that is live is billed, takings and its cost to carry booked at the headquarters (a day the company's network failed takes nothing and
        /// still costs),
        /// its installation settled on its first day live, and a line past its end told once. What it took and what it cost go to the company's month (<see cref="BroadbandCompany.AddLines"/>).
        /// </summary>
        public void Day(int day, int level, int billingDays)
        {
            if (_file == null || State == null || !_file.HoldsAny())
            {
                return;
            }
            BuildingRegistration hq = LineMarketGame.Headquarters();
            bool outage = InternetRules.Outage(State.Seed, day, InternetCatalogue.OwnIndex, false, out _, out _);
            long takings = 0, costs = 0;
            for (int i = 0; i < _file.Lines.Count; i++)
            {
                LineHeld l = _file.Lines[i];
                if (l.Ended)
                {
                    continue;
                }
                if (day >= l.EndDay)
                {
                    EndLine(l);
                    continue;
                }
                if (day < l.LiveDay || hq == null)
                {
                    continue;   // not live yet, or no headquarters to bill from: nothing is booked
                }
                if (!l.Installed)
                {
                    Install(l, hq, level, ref takings, ref costs);
                }
                int cost = LineMarketRules.DayMoney(l.Step, LineMarketCatalogue.CostShare, level, billingDays);
                int take = outage ? 0 : LineMarketRules.DayMoney(l.Step, l.Share, level, billingDays);
                LineMarketGame.Book(-cost, BroadbandCatalogue.NetworkKey, hq);
                LineMarketGame.Book(take, LineMarketCatalogue.LinesKey, hq);
                costs += cost;
                takings += take;
                l.Taken += take;
            }
            if (takings > 0 || costs > 0)
            {
                _owner.Company?.AddLines(takings, costs);
                _owner.Changed();
            }
        }

        // A line's first day live: the fee the buyer pays and what the engineers cost, booked together, and the player told.
        private void Install(LineHeld l, BuildingRegistration hq, int level, ref long takings, ref long costs)
        {
            int fee = LineMarketRules.FeeMoney(l.Step, level, l.FeeShare), cost = LineMarketRules.InstallCostMoney(l.Step, level);
            l.Installed = true;
            LineMarketGame.Book(fee, LineMarketCatalogue.InstallKey, hq);
            LineMarketGame.Book(-cost, BroadbandCatalogue.InstallsKey, hq);
            takings += fee;
            costs += cost;
            LineMarketGame.Tell(NotificationType.Success, UtilitiesText.T("reallife_net_toast_tender_live", "buyer", LineMarketText.Buyer(l.Hall), "speed", LineMarketText.Size(l.Step),
                "fee", UtilitiesText.Money(fee), "cost", UtilitiesText.Money(cost)), 14f);
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Line market check (line live): " + LineMarketText.Buyer(l.Hall) + "'s line of step " + l.Step + " is live on its day " + l.LiveDay + ", the fee " + fee
                    + " and the cost " + cost
                             + " booked at the headquarters: " + (fee >= 0 && cost > 0 ? "PASS" : "FAIL"));
            }
        }

        // A renewal the company won goes live on the day the old line ends, so the line goes on without a gap: that ending is not announced as a loss.
        private bool Renewed(LineHeld l)
        {
            for (int i = 0; i < _file.Lines.Count; i++)
            {
                LineHeld m = _file.Lines[i];
                if (m != l && m.Renewal && !m.Ended && m.Hall == l.Hall && m.District == l.District && m.LiveDay <= l.EndDay && m.EndDay > l.EndDay)
                {
                    return true;
                }
            }
            return false;
        }

        private void EndLine(LineHeld l)
        {
            l.Ended = true;
            if (Renewed(l))
            {
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Line market check (line ended): " + LineMarketText.Buyer(l.Hall) + "'s line ended on day " + l.EndDay + " and its renewal carries on, no notice: PASS");
                }
                _owner.Changed();
                return;
            }
            LineMarketGame.Tell(NotificationType.Info, UtilitiesText.T("reallife_net_toast_tender_ended", "buyer", LineMarketText.Buyer(l.Hall), "speed", LineMarketText.Size(l.Step),
                "taken", UtilitiesText.Money((float)l.Taken)), 14f);
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Line market check (line ended): " + LineMarketText.Buyer(l.Hall) + "'s line ended on day " + l.EndDay + " after taking " + l.Taken + ": PASS");
            }
            _owner.Changed();
        }

        /// <summary>The company is sold: its lines end with it (no refund, nothing owed), its bids are void, and a hall it served goes to the carriers.</summary>
        public void Sold()
        {
            if (_file == null)
            {
                return;
            }
            int lines = 0, bids = 0;
            for (int i = 0; i < _file.Lines.Count; i++)
            {
                if (!_file.Lines[i].Ended)
                {
                    _file.Lines[i].Ended = true;
                    lines++;
                }
            }
            for (int i = 0; i < _file.Tenders.Count; i++)
            {
                LineTender t = _file.Tenders[i];
                if (t.Closed)
                {
                    continue;
                }
                bids += t.Bid != null ? 1 : 0;
                t.Bid = null;
                t.Holder = t.Holder == LineMarketCatalogue.Company ? LineMarketCatalogue.Carriers : t.Holder;
            }
            for (int r = 0; r < _file.Halls.Length; r++)
            {
                _file.Halls[r].Holder = _file.Halls[r].Holder == LineMarketCatalogue.Company ? LineMarketCatalogue.Carriers : _file.Halls[r].Holder;
            }
            if (lines + bids > 0)
            {
                LineMarketGame.Tell(NotificationType.Info, UtilitiesText.T("reallife_net_toast_tender_sold"), 14f);
            }
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Line market check (company sold): " + lines + " line(s) ended and " + bids + " bid(s) voided with the company: PASS");
            }
            _owner.Changed();
        }

        // ------------------------------------------------------------------------------------------------- the desk

        /// <summary>The tender the headquarters' desk takes next: open, in a district the company has open, not yet bid on, the one that closes soonest. Null with none.</summary>
        public LineTender NextToBid()
        {
            if (!On || Net == null || !Net.Running)
            {
                return null;
            }
            int today = LineMarketGame.Today;
            LineTender best = null;
            for (int i = 0; i < _file.Tenders.Count; i++)
            {
                LineTender t = _file.Tenders[i];
                if (t.OpenOn(today) && t.Bid == null && CompanyHere(t.District, today) && (best == null || t.CloseDay < best.CloseDay || t.CloseDay == best.CloseDay && t.Id < best.Id))
                {
                    best = t;
                }
            }
            return best;
        }

        /// <summary>Why the desk cannot take a bid now (a key), or null: the company is not running a network, or no tender waits that it can bid on.</summary>
        public string Blocked()
        {
            if (!On || Net == null || !Net.Running || UtilitiesDirector.Failed)
            {
                return "reallife_util_line_why_closed";
            }
            if (NextToBid() != null)
            {
                return null;
            }
            int today = LineMarketGame.Today;
            for (int i = 0; i < _file.Tenders.Count; i++)
            {
                LineTender t = _file.Tenders[i];
                if (t.OpenOn(today) && t.Bid != null && CompanyHere(t.District, today))
                {
                    return "reallife_util_line_why_bid_in";   // a tender is open and the company has bid on it: not "none is open"
                }
            }
            return "reallife_util_line_why_none";
        }

        /// <summary>What the desk's panel names the session after: the next tender's buyer, size, district and going price; empty with none.</summary>
        public string Subject()
        {
            LineTender t = NextToBid();
            return t != null ? LineMarketText.Subject(t, LineMarketGame.Level) : string.Empty;
        }

        /// <summary>
        /// A bid made at the desk on the next tender: the price stance (0 undercut, 1 match, 2 premium) and the crews (0 fast, 1 standard, 2 economy). True with the notice's key and pairs; false with
        /// the reason's key. The quote never goes under the company's cost plus its margin.
        /// </summary>
        public bool Bid(int stance, int crew, out string key, out string[] pairs)
        {
            pairs = null;
            key = Blocked();
            if (key != null)
            {
                return false;
            }
            LineTender t = NextToBid();
            int today = LineMarketGame.Today, level = LineMarketGame.Level;
            stance = Math.Max(0, Math.Min(2, stance));
            crew = Math.Max(0, Math.Min(2, crew));
            int share = LineMarketRules.CompanyShare(LineMarketRules.Lowest(t.Quotes), stance, out bool floored);
            t.Bid = new LineBid
            {
                Stance = stance, Crew = crew, Share = share, Days = LineMarketRules.CompanyDays(t.Step, crew), FeeShare = LineMarketRules.CompanyFeeShare(crew),
                Uptime = LineProviderRules.UptimeAt(InternetCatalogue.OwnLineIndex, InternetCatalogue.Own.OutagePerMille), PlacedDay = today, Floored = floored
            };
            key = floored ? "reallife_net_toast_bid_floor" : "reallife_net_toast_bid_placed";
            pairs = new[]
            {
                "buyer", LineMarketText.Buyer(t.Hall), "speed", LineMarketText.Size(t.Step), "district", LineMarketText.District(t.District), "price", LineMarketText.Price(t.Step, share, level),
                "days", LineMarketText.Whole(t.Bid.Days), "day", LineMarketText.Day(t.CloseDay)
            };
            _owner.Changed();
            if (Meta.Dev.Verbose)
            {
                int odds = LineMarketRules.Odds(t, share, t.Bid.Days, t.Bid.Uptime, Trust(t.District, t.CloseDay));
                Logger?.Info("Line market check (bid): tender " + t.Id + " bid " + share + " per mille (stance " + stance + ", crews " + crew + ") against the lowest "
                    + LineMarketRules.Lowest(t.Quotes) + " and the floor "
                             + LineMarketRules.FloorShare + ", " + t.Bid.Days + " days, " + odds + " per mille to win: " + (share >= LineMarketRules.FloorShare ? "PASS" : "FAIL (under the floor)"));
            }
            return true;
        }
    }
}

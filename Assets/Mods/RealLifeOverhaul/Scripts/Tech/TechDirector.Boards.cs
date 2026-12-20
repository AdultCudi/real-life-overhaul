using System;
using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>A firm as the boards' talks read it. The worth and the debt are cents at the start's prices (the cap tables' unit); the daily profit is cents at today's prices.</summary>
    public sealed class BoardRead
    {
        public string Place = string.Empty, Name = string.Empty;
        public long ValueCents, ProfitDay, DebtCents;
        public int GrowthBp, Staff;
        public bool Listed, Capped;     // Capped: somebody but the player holds shares of it (a venture firm, the public, the staff, a co-founder)
        public bool Held;               // a contract of its sale holds it: it is its buyer's
        public bool OnWay;              // its bankers are at work on a listing priced on the firm as it stands
        public int Markets;             // a bit for each market the firm has a live product in
    }

    /// <summary>What a merger of two cap tables did, for the notice and the log. Whole money at today's prices.</summary>
    public sealed class BoardDone
    {
        public bool Ok;
        public string Why = string.Empty;       // the notice's key when it was refused
        public long Cash;               // paid to the other firm's outside owners
        public long Accounts;           // what the two firm accounts held together, carried over
        public int PlayerAfter;         // thousandths
        public bool ControlLost;
        public int Lines;               // product lines folded
        public long Moved;              // customers that moved to the stronger line
        public string Name = string.Empty;      // the joint firm
    }

    /// <summary>
    /// The boards' talks as the tech sector carries them (stage D of the group, Wiring/HoldingBoardLinks): reads two firms' figures, makes the plan of merging their cap tables, and makes the
    /// merger: the other firm becomes a site of the survivor's cap table, the money and the rights carry over, a listed survivor's stock grows, and two product lines in one market may become
    /// one. Done on a click at the desk, never per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        /// <summary>True while the startups' part runs, so the cap tables are this save's and can be asked about.</summary>
        internal bool CapsKnown => _ventureOn && _venture != null;

        /// <summary>True while the firm at a place is a site of another firm's cap table: a board merger folded it in.</summary>
        internal bool IsSite(string place)
        {
            if (_venture == null || string.IsNullOrEmpty(place))
            {
                return false;
            }
            for (int i = 0; i < _venture.Caps.Count; i++)
            {
                if (_venture.Caps[i].Sites.Contains(place))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True while a firm's cap table carries sites: it is the survivor of a board merger, and whoever buys it buys them all (TechDirector.JointSale).</summary>
        internal bool HasSites(string place)
        {
            Cap c = _venture != null ? _venture.CapOf(place) : null;
            return c != null && c.Sites.Count > 0;
        }

        private Cap SiteCap(string place)
        {
            for (int i = 0; _venture != null && i < _venture.Caps.Count; i++)
            {
                if (_venture.Caps[i].Sites.Contains(place))
                {
                    return _venture.Caps[i];
                }
            }
            return null;
        }

        /// <summary>The cap table a firm's shares are on: its own, or the one a board merger folded it into. Null with neither.</summary>
        internal Cap JointCap(string place)
        {
            return _venture != null ? _venture.CapOf(place) ?? SiteCap(place) : null;
        }

        /// <summary>The place of the firm whose cap table a firm was folded into by a merger of their boards; null for a firm that stands on its own.</summary>
        internal string MainOf(string place)
        {
            Cap c = SiteCap(place);
            return c != null ? c.Place : null;
        }

        /// <summary>The names of the firms folded into a firm's cap table, for its page; empty with none.</summary>
        internal string SiteNames(string place)
        {
            Cap c = _venture != null ? _venture.CapOf(place) : null;
            string names = string.Empty;
            for (int i = 0; c != null && i < c.Sites.Count; i++)
            {
                string one = SiteName(c.Sites[i]);
                names += one.Length == 0 ? string.Empty : (names.Length > 0 ? ", " : string.Empty) + one;
            }
            return names;
        }

        /// <summary>The name of the firm at a place, from its record on a day its business is not found; empty with no firm there.</summary>
        internal string SiteName(string place)
        {
            FirmPlace f = FirmOf(place);
            Firm kept = f != null ? f.File : _firmsFile != null ? _firmsFile.FirmAt(place) : null;
            return kept != null ? kept.Name : string.Empty;
        }

        // ---------------------------------------------------------------- the joint firm's figures

        // A firm folded into a cap table by its own books: its worth (on its steady month for a listing) and how it grows.
        private long SiteValue(FirmPlace site, bool steady, out int growthBp)
        {
            growthBp = FirmsRules.Growth(site.File);
            long arr = ArrNet(site.File.Place);
            return Math.Max(0L, steady ? FirmsRules.Value(site.File, arr, growthBp, FirmsRules.Steady(site.File)) : FirmsRules.Value(site.File, arr, growthBp));
        }

        /// <summary>
        /// The worth of the firms a board merger folded into a firm's cap table, each by its own books, is the joint firm's too: added to the firm's own, and the growth becomes the
        /// mean of them all weighted by worth. Nothing changes for a firm with no such firms.
        /// </summary>
        private void SitesWorth(string place, ref long value, ref int growthBp)
        {
            Cap c = _ventureOn && _venture != null ? _venture.CapOf(place) : null;
            if (c == null || c.Sites.Count == 0)
            {
                return;
            }
            decimal weighted = (decimal)Math.Max(0L, value) * growthBp, total = Math.Max(0L, value);
            for (int i = 0; i < c.Sites.Count; i++)
            {
                FirmPlace site = FirmOf(c.Sites[i]);
                if (site == null)
                {
                    continue;
                }
                long v = SiteValue(site, false, out int g);
                value += v;
                weighted += (decimal)v * g;
                total += v;
            }
            growthBp = total > 0 ? (int)(weighted / total) : growthBp;
        }

        /// <summary>The worth of the firms folded into a firm's cap table alone, each by its own books; on their steady months for a listing. Cents at the start's prices.</summary>
        internal long SitesValue(string place, bool steady)
        {
            Cap c = _ventureOn && _venture != null ? _venture.CapOf(place) : null;
            long sum = 0;
            for (int i = 0; c != null && i < c.Sites.Count; i++)
            {
                FirmPlace site = FirmOf(c.Sites[i]);
                sum += site != null ? SiteValue(site, steady, out _) : 0L;
            }
            return sum;
        }

        /// <summary>The steady month of the firms folded into a firm's cap table, as a listing reads it (ExitRules.ListMonth of each). Cents at the start's prices.</summary>
        internal long SitesMonth(string place)
        {
            Cap c = _ventureOn && _venture != null ? _venture.CapOf(place) : null;
            long sum = 0;
            for (int i = 0; c != null && i < c.Sites.Count; i++)
            {
                FirmPlace site = FirmOf(c.Sites[i]);
                sum += site != null ? ExitRules.ListMonth(ArrNet(site.File.Place), FirmsRules.Steady(site.File)) : 0L;
            }
            return sum;
        }

        /// <summary>
        /// The profit of the firms folded into a firm's cap table, cents at today's prices, from the game's statements: a day's mean over the last days, or with
        /// <paramref name="sum"/> the total over them, each firm counted only for the days it has been in the table.
        /// </summary>
        internal long SitesProfit(string place, int days, bool sum)
        {
            Cap c = _ventureOn && _venture != null ? _venture.CapOf(place) : null;
            if (c == null || c.Sites.Count == 0 || Save == null)
            {
                return 0L;
            }
            long total = 0;
            for (int i = 0; i < c.Sites.Count; i++)
            {
                FirmPlace site = FirmOf(c.Sites[i]);
                int span = sum ? Math.Min(days, Save.Day - (i < c.SiteDays.Count ? c.SiteDays[i] : 0)) : days;
                if (site == null || site.Reg == null || span <= 0)
                {
                    continue;
                }
                try
                {
                    total += (long)(Economy.Books.AverageProfit(site.Reg.Address, span, out _) * (sum ? span : 1) * 100f);
                }
                catch (Exception)
                {
                    // a statement that cannot be read counts nothing, as the firm's own does
                }
            }
            return total;
        }

        // ---------------------------------------------------------------- a firm of a joint table is gone

        // A firm folded into a cap table still stands while its business is found or its record is kept (a move in hand keeps the record).
        private bool SiteStands(string place)
        {
            return FirmOf(place) != null || !_firmsOn || _firmsFile == null || _firmsFile.FirmAt(place) != null;
        }

        /// <summary>
        /// A cap table that holds folded firms, once a game day: a folded firm whose business is gone leaves the table. When the table's own firm is gone and a folded firm still stands,
        /// the table is not wound down: after a day of waiting it moves to that firm with its listing, its stock record and the tax basis, and a listed firm's stock follows on the market
        /// (on the first day it can be asked, when it is off: <see cref="StockFile.Later"/>). <paramref name="firm"/> is the table's firm, found again when it moved. False while it waits:
        /// nothing more is done for it today.
        /// </summary>
        private bool SitesDay(Cap c, ref FirmPlace firm, int day)
        {
            if (firm != null || !_firmsOn || _firmsFile == null || _firmsFile.FirmAt(c.Place) != null)
            {
                int gone = CapMerge.KeepSites(c, true, SiteStands, out _);
                if (gone > 0)
                {
                    OffersBack(c.Place);   // they were made for all the firms, at the worth of all
                    Logger?.Info("Tech: " + gone + " firm(s) folded into the cap table at " + Where(c.Place) + " are gone and left it.");
                    ChangedTech();
                }
                return true;
            }
            if (!GoneFor(c, day))
            {
                return false;   // the first day its business is not found: a day of waiting, as before a wind down
            }
            string from = c.Place, to = CapMerge.NextSite(c, SiteStands);
            if (to == null)
            {
                CapMerge.KeepSites(c, false, SiteStands, out _);
                return true;   // no folded firm stands either: the table is wound down as any other
            }
            if (!ExitsLoaded)
            {
                return false;   // the listing, the stock record and the tax basis are kept under the place: they move with the table or it waits
            }
            FirmExit e = _exits.Exit(from, false);
            bool listed = e != null && e.Stage == ListStage.Listed;
            bool later = listed && HasStock(from) && !StockBridges.OpenNow();   // the market is off: its stock is there under the old place, and cannot be told now
            if (listed && StockBridges.LookNow(from).Live)
            {
                // its stock is kept under the old place: the table moves only on a day the market moves the stock with it
                if (StockBridges.Move == null || !StockBridges.OpenNow() || StockBridges.Move(from, to, day, false) == StockBridges.StockMove.None)
                {
                    return false;
                }
            }
            CapMerge.KeepSites(c, false, SiteStands, out _);
            var n = new MoveCount();
            MoveRules.Exits(_exits, from, c.Place, true, false, ref n);
            MoveRules.Stock(_stock, from, c.Place, true, false, ref n);
            if (later)
            {
                _stock.Later(c.Place, from, day);
            }
            MoveRules.Gains(_gains, from, c.Place, true, false, ref n);
            StaffOptions.Follow(_talent?.People, from, c.Place);
            c.Acc.Gone = 0;
            OffersBack(c.Place);
            firm = FirmOf(c.Place);
            Logger?.Info("Tech: the firm at " + Where(from) + " is gone and a firm folded into its cap table stands: the table, " + (listed ? "its listing and its stock" : "with all it holds,")
                         + " moved to " + (firm != null ? firm.File.Name : Where(c.Place)) + " on day " + day + ".");
            if (firm != null)
            {
                TellTech(NotificationType.Info, "reallife_board_note_moved", Data("firm", firm.File.Name), TabFunding, TechApp.CapRow + c.Place);
            }
            ChangedTech();
            return firm != null;
        }

        private string SiteMain(string place)
        {
            Cap c = SiteCap(place);
            return c != null ? SiteName(c.Place) : string.Empty;
        }

        /// <summary>The places of the firms folded into the cap table of the firm at a place (its sites), appended to the list.</summary>
        internal void BoardSites(string place, List<string> into)
        {
            Cap c = _venture != null ? _venture.CapOf(place) : null;
            for (int i = 0; c != null && i < c.Sites.Count; i++)
            {
                into.Add(c.Sites[i]);
            }
        }

        /// <summary>
        /// Adds to a set of firms' places, as <paramref name="clean"/> writes them, the places of the firms folded into the cap tables of those in it: the market's set of firms whose
        /// takings are a stock's. A firm folded into one whose shares do not trade is not added: its takings are the player's whole company's, as before its merger.
        /// </summary>
        internal void AddSites(ICollection<string> firms, Func<string, string> clean)
        {
            for (int i = 0; _venture != null && i < _venture.Caps.Count; i++)
            {
                Cap c = _venture.Caps[i];
                for (int k = 0; c.Sites.Count > 0 && firms.Contains(clean(c.Place)) && k < c.Sites.Count; k++)
                {
                    firms.Add(clean(c.Sites[k]));
                }
            }
        }

        /// <summary>The firm at a place as the talks read it, or null when it is not one of the player's firms or the venture part is off.</summary>
        internal BoardRead BoardLook(string place)
        {
            FirmPlace firm = _ventureOn && _firmsOn ? FirmOf(place) : null;
            if (firm == null || firm.Reg == null)
            {
                return null;
            }
            FirmValue(firm, out long value, out int growth);   // with the firms folded into its cap table
            Cap c = _venture.CapOf(place);
            bool stock = HasStock(place), listed = stock || CapMerge.Public(c);   // also while the market is off: its shareholders are asked then too
            if (stock)
            {
                value = StockWorth(place, value);
            }
            long debt = value * Math.Max(0, firm.File.Debt) / 1000 + (c != null ? c.Acc.Loan + c.Bridge : 0L);
            int markets = 0, staff = firm.People;
            for (int i = 0; _firmsFile != null && i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                int m = p.Live && (p.Place == place || (c != null && c.Sites.Contains(p.Place))) ? SectorRules.MarketOf(p) : -1;
                markets |= m >= 0 ? 1 << m : 0;
            }
            bool capped = false;
            for (int i = 0; c != null && i < c.Holders.Count; i++)
            {
                capped |= c.Holders[i].Kind != (int)HolderKind.Player && c.Holders[i].Shares > 0;
            }
            for (int i = 0; c != null && i < c.Sites.Count; i++)
            {
                FirmPlace site = FirmOf(c.Sites[i]);
                staff += site != null ? site.People : 0;
            }
            FirmExit e = _exits != null ? _exits.Exit(place, false) : null;
            return new BoardRead
            {
                Place = place, Name = firm.File.Name, ValueCents = Math.Max(0L, value), ProfitDay = FirmProfit(firm), DebtCents = Math.Max(0L, debt), GrowthBp = growth, Staff = staff,
                Listed = listed, Capped = capped, Held = ContractOf(place) != null, OnWay = e != null && e.OnTheWay, Markets = markets
            };
        }

        /// <summary>The firm at a place can be one side of the boards' talks: one of the player's tech firms, and not folded into another's cap table.</summary>
        internal bool BoardFirm(string place) => _ventureOn && _firmsOn && FirmOf(place) != null && FirmOf(place).Reg != null && !IsSite(place);

        /// <summary>The name a body of owners goes by, as its cap table line has it: an investor's, else empty (the pages have words for the staff, the public, co-founders and the player).</summary>
        internal static string BoardOwnerName(int kind, int who)
        {
            return kind == (int)HolderKind.Vc ? FoundText.InvestorName(who) : string.Empty;
        }

        /// <summary>How hard a body of owners is to please, 0 to 1000: a venture firm's diligence, else the middle.</summary>
        internal static int BoardTemper(int kind, int who)
        {
            return kind == (int)HolderKind.Vc ? VentureCatalogue.Firms[TalentCatalogue.Clamp(who, 0, VentureCatalogue.FirmCount - 1)].Diligence : 500;
        }

        /// <summary>
        /// The plan of merging the cap table of the firm at <paramref name="placeO"/> into the one at <paramref name="placeS"/> at terms. Null when either is not a firm of the
        /// player's.
        /// </summary>
        internal MergeFigures BoardFigures(string placeS, string placeO, MergeTerms t, out BoardRead rs, out BoardRead ro)
        {
            rs = BoardLook(placeS);
            ro = BoardLook(placeO);
            if (rs == null || ro == null || placeS == placeO)
            {
                return null;
            }
            Cap s = _venture.CapOf(placeS) ?? CapMerge.Plain(placeS), o = _venture.CapOf(placeO) ?? CapMerge.Plain(placeO);
            return CapMerge.Plan(s, o, rs.ValueCents, ro.ValueCents, t);
        }

        /// <summary>The stock of a listed survivor can take shares now: the market runs and plays alone. While it cannot be asked the shares would be in no stock, and gone when it is back.</summary>
        internal bool BoardStockOk(string placeS)
        {
            return !HasStock(placeS) || (StockBridges.Join != null && StockOf(placeS).Live);
        }

        /// <summary>
        /// Makes the merger: pays the cash to the other firm's outside owners, replaces the two cap tables with the joint one (the other firm a site of it), carries the accounts and the rights,
        /// grows a listed survivor's stock, and folds product lines in one market into the stronger when asked. Refused, with a notice's key, when the plan does not add up or the cash is short;
        /// nothing is changed then.
        /// </summary>
        internal BoardDone BoardMerge(string placeS, string placeO, MergeTerms t, bool fold)
        {
            var done = new BoardDone();
            if (Save == null || !_ventureOn)
            {
                done.Why = "reallife_board_why_off";
                return done;
            }
            FirmPlace fs = FirmOf(placeS), fo = FirmOf(placeO);
            if (fs == null || fo == null || placeS == placeO || IsSite(placeS) || IsSite(placeO))
            {
                done.Why = "reallife_board_why_gone";
                return done;
            }
            if (ContractOf(placeS) != null || ContractOf(placeO) != null)
            {
                done.Why = "reallife_board_why_contract";   // a firm a contract of its sale holds is its buyer's: its shares are not the player's to swap
                return done;
            }
            FirmExit es = _exits != null ? _exits.Exit(placeS, false) : null, eo = _exits != null ? _exits.Exit(placeO, false) : null;
            if ((es != null && es.OnTheWay) || (eo != null && eo.OnTheWay))
            {
                done.Why = "reallife_board_why_way";   // a listing under way is priced on the firm as it stands
                return done;
            }
            int day = Save.Day;
            Cap s = _venture.CapOf(placeS), o = _venture.CapOf(placeO);
            if (!BoardStockOk(placeS))
            {
                done.Why = "reallife_board_why_market";
                return done;
            }
            bool trades = StockOf(placeS).Live;
            if (trades)
            {
                StockSyncFor(placeS, s, day);   // the cap table is what the stock says before two tables are made one
            }
            if (s != null)
            {
                OptionsLook(s);   // what nobody holds of either firm's options is known before their staff are one
            }
            if (o != null)
            {
                OptionsLook(o);
            }
            MergeFigures f = BoardFigures(placeS, placeO, t, out BoardRead rs, out BoardRead ro);
            if (f == null || !f.Ok)
            {
                done.Why = f != null ? NoKey(f.Why) : "reallife_board_why_gone";
                return done;
            }
            Cap ss = s ?? CapMerge.Plain(placeS), oo = o ?? CapMerge.Plain(placeO);
            string broken = CapMerge.Verify(f, ss, oo);
            if (broken != null)
            {
                Logger?.Warn("Tech: the merger of " + fs.File.Name + " and " + fo.File.Name + " was refused, it does not add up: " + broken + ".");
                done.Why = "reallife_board_why_figures";
                return done;
            }
            long cash = Level(f.Cash);
            if (cash > VentureGame.Cash)
            {
                done.Why = "reallife_board_why_cash";
                return done;
            }
            Cap joint = f.Joint;
            if (trades && !StockJoined(placeS, placeO, joint))
            {
                done.Why = "reallife_board_why_market";   // nothing is paid and no table is changed when the stock did not take the shares
                return done;
            }
            // The player's own purchase of the investors' shares, so it is booked at no address: at the firm's it would be the firm's spending, out of its investors' money (OnMoneyEvent).
            VentureGame.Pay(cash, VentureGame.BoardCashKey, fs.File.Name + " + " + fo.File.Name, null, true);
            joint.SiteDays[ss.Sites.Count] = day;
            done.Accounts = Whole(CapMerge.JoinAccounts(joint, ss, oo, day));
            CapMerge.JoinRights(joint, ss, oo, day);
            StaffOptions.Follow(_talent?.People, oo.Place, placeS, f.Ratio);   // the joining firm's options are of the joint firm now, wherever their holders work
            if (s != null)
            {
                _venture.Caps.Remove(s);
            }
            if (o != null)
            {
                _venture.Caps.Remove(o);
            }
            _venture.Caps.Add(joint);
            BoardBasis(placeS, placeO);
            ExitRules.Merged(es, ss.Stage, joint.Stage);
            if (trades)
            {
                StockSyncFor(placeS, joint, day);
            }
            ClearOffers(placeS);
            ClearOffers(placeO);
            long moved = 0;
            int lines = fold ? BoardFold(placeS, placeO, out moved) : 0;
            done.Ok = true;
            done.Cash = Whole(f.Cash);
            done.PlayerAfter = f.PlayerAfter;
            done.ControlLost = f.ControlLost;
            done.Lines = lines;
            done.Moved = moved;
            done.Name = fs.File.Name;
            Story("reallife_board_news_merged", "a", fs.File.Name, "b", fo.File.Name);
            Logger?.Info("Tech: the cap table of " + fo.File.Name + " was merged into that of " + fs.File.Name + " on day " + day + ": " + f.Issued + " new shares for the other firm's holders, cash "
                         + TechText.Cents(Level(f.Cash)) + ", the player holds " + f.PlayerAfter + " thousandths" + (f.ControlLost ? ", control lost" : string.Empty) + ".");
            ChangedTech();
            return done;
        }

        // The tax basis follows the shares: what was noted of the other firm's (shares bought back, basis used by sales) joins the surviving firm's, whose line now holds both.
        private void BoardBasis(string placeS, string placeO)
        {
            BasisLine from = _gains != null ? _gains.BasisOf(placeO, false) : null;
            if (from == null)
            {
                return;
            }
            BasisLine to = _gains.BasisOf(placeS, true);
            to.Sold += from.Sold;
            to.Used += from.Used;
            to.Bought += from.Bought;
            _gains.Basis.Remove(from);
        }

        private static string NoKey(MergeNo why)
        {
            switch (why)
            {
                case MergeNo.Raising:
                    return "reallife_board_why_raising";
                case MergeNo.BothPublic:
                    return "reallife_board_why_both_public";
                case MergeNo.PublicOther:
                    return "reallife_board_why_public_other";
                case MergeNo.TooManyLines:
                    return "reallife_board_why_lines";
                case MergeNo.NoShares:
                case MergeNo.NoValue:
                    return "reallife_board_why_value";
                default:
                    return "reallife_board_why_figures";
            }
        }

        // Offers standing for a firm were priced for the firm as it was: they go, and the next day's round makes new ones.
        private void ClearOffers(string place)
        {
            FirmExit e = _exits != null ? _exits.Exit(place, false) : null;
            if (e != null)
            {
                e.Offers.Clear();
                e.Agreed = null;
            }
        }

        /// <summary>The markets two firms both have a live product in: a bit for each. Product lines can be folded in them.</summary>
        internal int BoardOverlap(string placeS, string placeO)
        {
            BoardRead a = BoardLook(placeS), b = BoardLook(placeO);
            return a != null && b != null ? a.Markets & b.Markets : 0;
        }

        // In each market both firms sell in, the weaker line is withdrawn and the share of its customers the bought-startup rule keeps goes to the stronger. Returns lines folded.
        private int BoardFold(string placeS, string placeO, out long moved)
        {
            moved = 0;
            int folded = 0;
            for (int m = 0; _firmsFile != null && m < (int)SectorMarket.Count; m++)
            {
                Product a = HoldingProduct(placeS, m), b = HoldingProduct(placeO, m);
                if (a == null || b == null)
                {
                    continue;
                }
                Product strong = SectorRules.Have(a) >= SectorRules.Have(b) ? a : b, weak = ReferenceEquals(strong, a) ? b : a;
                long users = weak.Users * VentureCatalogue.BoughtKeep / 1000, free = weak.Free * VentureCatalogue.BoughtKeep / 1000;
                strong.Users += users;
                strong.Free += free;
                moved += users + free;
                weak.Users = 0;
                weak.Free = 0;
                Withdraw(weak.Id);
                folded++;
            }
            return folded;
        }
    }
}

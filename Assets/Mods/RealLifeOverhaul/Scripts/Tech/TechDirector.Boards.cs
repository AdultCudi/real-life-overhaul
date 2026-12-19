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
        public bool Listed, Capped;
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

        /// <summary>True while a firm's cap table carries sites: it is the survivor of a board merger and cannot be sold on its own.</summary>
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

        private string SiteName(string place)
        {
            FirmPlace f = FirmOf(place);
            return f != null ? f.File.Name : string.Empty;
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

        /// <summary>The firm at a place as the talks read it, or null when it is not one of the player's firms or the venture part is off.</summary>
        internal BoardRead BoardLook(string place)
        {
            FirmPlace firm = _ventureOn && _firmsOn ? FirmOf(place) : null;
            if (firm == null || firm.Reg == null)
            {
                return null;
            }
            FirmValue(firm, out long value, out _);
            StockInfo info = StockOf(place);
            bool listed = info.Live;
            if (listed)
            {
                value = StockWorth(place, value);
            }
            int growth = FirmsRules.Growth(firm.File);
            Cap c = _venture.CapOf(place);
            long debt = value * Math.Max(0, firm.File.Debt) / 1000 + (c != null ? c.Acc.Loan + c.Bridge : 0L);
            int markets = 0;
            for (int i = 0; _firmsFile != null && i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                int m = p.Place == place && p.Live ? SectorRules.MarketOf(p) : -1;
                markets |= m >= 0 ? 1 << m : 0;
            }
            return new BoardRead
            {
                Place = place, Name = firm.File.Name, ValueCents = Math.Max(0L, value), ProfitDay = FirmProfit(firm), DebtCents = Math.Max(0L, debt), GrowthBp = growth, Staff = firm.People,
                Listed = listed, Capped = HasInvestors(place), Markets = markets
            };
        }

        /// <summary>The plan of merging the cap table of the firm at <paramref name="placeO"/> into the one at <paramref name="placeS"/> at terms. Null when either is not a firm of the player's.</summary>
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

        /// <summary>The stock of a listed survivor can take shares now: the market runs and plays alone.</summary>
        internal bool BoardStockOk(string placeS)
        {
            StockInfo info = StockOf(placeS);
            return !info.Live || (StockBridges.Join != null && StockBridges.OpenNow());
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
            int day = Save.Day;
            Cap s = _venture.CapOf(placeS), o = _venture.CapOf(placeO);
            StockInfo info = StockOf(placeS);
            if (info.Live)
            {
                if (!BoardStockOk(placeS))
                {
                    done.Why = "reallife_board_why_market";
                    return done;
                }
                StockSyncFor(placeS, s, day);   // the cap table is what the stock says before two tables are made one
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
            if (cash > 0 && !VentureGame.Pay(cash, VentureGame.BoardCashKey, fs.File.Name + " + " + fo.File.Name, fs.Reg))
            {
                done.Why = "reallife_board_why_cash";
                return done;
            }
            Cap joint = f.Joint;
            joint.SiteDays[ss.Sites.Count] = day;
            done.Accounts = Whole(CapMerge.JoinAccounts(joint, ss, oo, day));
            CapMerge.JoinRights(joint, ss);
            if (s != null)
            {
                _venture.Caps.Remove(s);
            }
            if (o != null)
            {
                _venture.Caps.Remove(o);
            }
            _venture.Caps.Add(joint);
            if (info.Live)
            {
                long player = 0;
                for (int i = 0; i < joint.Holders.Count; i++)
                {
                    player += joint.Holders[i].Kind == (int)HolderKind.Player ? joint.Holders[i].Shares : 0;
                }
                if (player > info.Founder && StockBridges.Join != null)
                {
                    StockBridges.Join(info.Id, player - info.Founder);
                }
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
            Logger?.Info("Tech: the cap table of " + fo.File.Name + " was merged into that of " + fs.File.Name + " on day " + day + ": " + f.Issued + " new shares for the other firm's holders, cash " + TechText.Cents(Level(f.Cash))
                         + ", the player holds " + f.PlayerAfter + " thousandths" + (f.ControlLost ? ", control lost" : string.Empty) + ".");
            ChangedTech();
            return done;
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

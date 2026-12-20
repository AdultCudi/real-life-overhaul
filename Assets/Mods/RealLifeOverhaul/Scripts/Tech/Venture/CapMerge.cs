using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>Why two cap tables cannot be merged, or Ok.</summary>
    public enum MergeNo
    {
        Ok = 0, NoValue = 1, NoShares = 2, Raising = 3, BothPublic = 4, PublicOther = 5, TooManyLines = 6
    }

    /// <summary>The terms a merger of two cap tables is made on. Game-free.</summary>
    public struct MergeTerms
    {
        public int PremiumBp;     // what the other firm's holders are given over the fair exchange, basis points (negative: they take less)
        public int CashBp;        // the share of the other firm's outside holders' new shares the player buys from them for cash, basis points
        public bool Seat;         // the other firm's largest venture firm is given a seat, when it has none (CapMerge.SeatFor)
    }

    /// <summary>
    /// One body of owners as the boards meet them: the owners of one kind on either firm's cap table (the player, one venture firm, the angels and funds, the staff), counted once even when
    /// they sit on both. Cents at the start's prices.
    /// </summary>
    public sealed class MergeGroup
    {
        public int Kind, Who;
        public int Sides;                 // 1 it holds in the firm that runs the joint company, 2 in the firm that joins it, 3 in both
        public int Seats;                 // board seats it holds in the two boards
        public long SharesBefore, SharesAfter;
        public long ValueBefore, ValueAfter;   // what its lines are worth in a sale of the whole, by the waterfall, before (in both firms) and after
        public long CashIn;               // what the player pays it for shares bought
        public long PrefBefore, PrefAfter;     // the preference its lines carry
        public int ShareBeforeMille;      // of the shares of the firm it holds in, all its lines there together (of the two firms, the larger share)
        public int ShareSMille, ShareOMille;   // the same for each firm: of the one that runs the joint company, and of the one that joins it
        internal long SideShares;         // its shares in the firm being read (Collect): no figure of the plan
        public int ShareAfterMille;       // of the joint firm's shares
        public int SeatsAfter;
    }

    /// <summary>What a merger of two cap tables does: the joint table, each owner's figures before and after, the cash and who loses control. Game-free.</summary>
    public sealed class MergeFigures
    {
        public MergeNo Why;
        public Cap Joint;                 // the merged table (made new; the two tables are not touched)
        public readonly List<MergeGroup> Groups = new List<MergeGroup>(12);
        public long ValueS, ValueO, TotalS, TotalO;
        public long Issued;               // shares made for the other firm's lines
        public long Made;                 // shares anti-dilution gave the survivor's lines
        public long Cash;                 // paid by the player to outside owners of the other firm
        public long Bought;               // shares the player bought with it
        public long Basis;                // what the player's joint line has cost: what was put into both firms' lines, and the cash paid here (the tax return's basis)
        public decimal Ratio;             // survivor shares for one of the other firm's: the exchange itself
        public int RatioMille;            // ...for 1000 of them, rounded, for the pages
        public int PlayerBeforeS, PlayerBeforeO, PlayerAfter;   // the player's share, thousandths
        public bool ControlLost;          // the player holds under half of the joint firm
        public long PrefS, PrefO, PrefJoint;   // preferences carried
        public int CoverS, CoverO, CoverJoint; // value over preferences, thousandths, at most 5000 (5000 when none)
        public int SeatWho = -1;          // the venture firm a seat can be offered to (CapMerge.SeatFor); -1 for none

        public bool Ok => Why == MergeNo.Ok;
    }

    /// <summary>
    /// The merger of two firms' cap tables, one into the other (the boards' talks, stage D of the group): the other firm's holders swap into the survivor's shares at the exchange the two worths
    /// fix, moved by the premium; outside holders may be bought out for cash by the player; preferences, terms and rounds stay on the lines; anti-dilution protects the survivor's lines if the
    /// exchange prices the new shares lower; the staff pools join; the player's lines become one. Every share and every cent is counted: <see cref="Verify"/> says where they do not add up.
    /// Game-free and made once on a click or a sitting, never per frame. COST: a few waterfalls over at most 24 lines.
    /// </summary>
    public static class CapMerge
    {
        public const int LinesMost = 24;          // lines a cap table keeps (the save's own limit)
        public const int FairBandBp = 500;        // a premium within this of nothing is inside a fairness opinion's band
        public const int CoverMost = 5000;

        private static bool Outside(int kind) => kind == (int)HolderKind.Vc || kind == (int)HolderKind.Angel || kind == (int)HolderKind.Fund;

        /// <summary>True if a cap table has a line of the public: its firm's shares trade.</summary>
        public static bool Public(Cap c)
        {
            for (int i = 0; c != null && i < c.Holders.Count; i++)
            {
                if (c.Holders[i].Kind == (int)HolderKind.Public && c.Holders[i].Shares > 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The player's share of a table's shares, thousandths.</summary>
        public static int PlayerMille(IList<Holder> lines)
        {
            long total = 0, mine = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                total += lines[i].Shares;
                mine += lines[i].Kind == (int)HolderKind.Player ? lines[i].Shares : 0;
            }
            return total > 0 ? (int)(mine * 1000 / total) : 0;
        }

        private static Holder Copy(Holder h)
        {
            return new Holder
            {
                Kind = h.Kind, Who = h.Who, Shares = h.Shares, Invested = h.Invested, Preference = h.Preference, Round = h.Round, ProRata = h.ProRata, Board = h.Board, Paid = 0,
                T = h.T != null ? h.T.Copy() : null
            };
        }

        private static long Total(IList<Holder> lines)
        {
            long t = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                t += lines[i].Shares;
            }
            return t;
        }

        private static long Prefs(IList<Holder> lines)
        {
            long t = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                t += Math.Max(0, lines[i].Preference);
            }
            return t;
        }

        private static int Cover(long value, long prefs) => prefs <= 0 ? CoverMost : (int)Math.Min(CoverMost, Math.Max(0, value) * 1000 / prefs);

        private static bool SameTerms(Holder a, Holder b)
        {
            Terms x = a.T, y = b.T;
            if (x == null || y == null)
            {
                return x == y || (x ?? y).Standard;
            }
            return x.Pref == y.Pref && x.Participating == y.Participating && x.Anti == y.Anti && x.Vest == y.Vest && x.Info == y.Info && x.Provision == y.Provision;
        }

        /// <summary>
        /// The exchange: survivor shares for one share of the other firm, as a decimal, from the two worths and share counts and the premium. Zero where a figure is missing.
        /// </summary>
        public static decimal Ratio(long valueS, long totalS, long valueO, long totalO, int premiumBp)
        {
            if (valueS <= 0 || valueO <= 0 || totalS <= 0 || totalO <= 0)
            {
                return 0m;
            }
            decimal priceS = (decimal)valueS / totalS;
            decimal priceO = (decimal)valueO * (10000 + premiumBp) / 10000m / totalO;
            return priceO / priceS;
        }

        /// <summary>Shares of the other firm's as shares of the survivor's at the exchange, rounded down: a holder's line, a staff member's options, the options nobody has been given yet.</summary>
        public static long Swap(long shares, decimal ratio) => (long)Math.Floor(Math.Max(0L, shares) * ratio);

        /// <summary>The cap table a firm with no investors stands on: the player holds it all.</summary>
        public static Cap Plain(string place) => VentureRules.NewCap(place);

        /// <summary>Works out a merger of <paramref name="o"/> into <paramref name="s"/> at the firms' worths (cents at the start's prices) and the terms. Neither table is changed.</summary>
        public static MergeFigures Plan(Cap s, Cap o, long valueS, long valueO, MergeTerms t)
        {
            var f = new MergeFigures { ValueS = valueS, ValueO = valueO, TotalS = s.Total, TotalO = o.Total };
            if (valueS <= 0 || valueO <= 0)
            {
                f.Why = MergeNo.NoValue;
                return f;
            }
            if (f.TotalS <= 0 || f.TotalO <= 0)
            {
                f.Why = MergeNo.NoShares;
                return f;
            }
            if (s.RaiseUntil > 0 || o.RaiseUntil > 0 || s.Sheets.Count > 0 || o.Sheets.Count > 0)
            {
                f.Why = MergeNo.Raising;
                return f;
            }
            bool pubS = Public(s), pubO = Public(o);
            if (pubS && pubO)
            {
                f.Why = MergeNo.BothPublic;
                return f;
            }
            if (pubO)
            {
                f.Why = MergeNo.PublicOther;
                return f;
            }
            t.PremiumBp = Math.Max(-9000, Math.Min(20000, t.PremiumBp));
            t.CashBp = Math.Max(0, Math.Min(10000, t.CashBp));
            decimal ratio = Ratio(valueS, f.TotalS, valueO, f.TotalO, t.PremiumBp);
            f.Ratio = ratio;
            f.RatioMille = (int)Math.Min(int.MaxValue, Math.Round(ratio * 1000m));
            long valueDeal = (long)((decimal)valueO * (10000 + t.PremiumBp) / 10000m);
            long[] before = VentureRules.Waterfall(s.Holders, valueS), beforeO = VentureRules.Waterfall(o.Holders, valueO), dealO = VentureRules.Waterfall(o.Holders, valueDeal);
            f.PlayerBeforeS = PlayerMille(s.Holders);
            f.PlayerBeforeO = PlayerMille(o.Holders);
            f.PrefS = Prefs(s.Holders);
            f.PrefO = Prefs(o.Holders);
            f.CoverS = Cover(valueS, f.PrefS);
            f.CoverO = Cover(valueO, f.PrefO);

            // the joint table: the survivor's lines, anti-dilution on them, then the other firm's lines swapped
            var lines = new List<Holder>(s.Holders.Count + o.Holders.Count);
            for (int i = 0; i < s.Holders.Count; i++)
            {
                lines.Add(Copy(s.Holders[i]));
            }
            var swapped = new long[o.Holders.Count];
            long issued = 0;
            for (int i = 0; i < o.Holders.Count; i++)
            {
                swapped[i] = Swap(o.Holders[i].Shares, ratio);
                issued += swapped[i];
            }
            if (issued > 0)
            {
                long preEquivalent = (long)((decimal)valueO * f.TotalS / issued);
                f.Made = VentureTerms.AntiDilute(lines, f.TotalS, preEquivalent, valueO);
            }
            f.Issued = issued;
            var cashIn = new long[o.Holders.Count];
            long playerNew = 0, poolNew = 0, playerPaid = 0;
            for (int i = 0; i < o.Holders.Count; i++)
            {
                Holder h = o.Holders[i];
                long take = swapped[i];
                playerPaid += h.Kind == (int)HolderKind.Player ? h.Invested : 0L;   // what the player put into the other firm is still what their shares cost
                if (take <= 0)
                {
                    continue;
                }
                if (h.Kind == (int)HolderKind.Player)
                {
                    playerNew += take;
                    continue;
                }
                if (h.Kind == (int)HolderKind.Pool)
                {
                    poolNew += take;
                    continue;
                }
                long bought = Outside(h.Kind) ? take * t.CashBp / 10000 : 0;
                long keep = take - bought;
                if (bought > 0)
                {
                    cashIn[i] = (long)((decimal)dealO[i] * bought / take);
                    f.Cash += cashIn[i];
                    f.Bought += bought;
                    playerNew += bought;
                }
                if (keep > 0)
                {
                    Holder n = Copy(h);
                    n.Shares = keep;
                    n.Preference = take > 0 ? (long)((decimal)h.Preference * keep / take) : h.Preference;
                    n.Invested = take > 0 ? (long)((decimal)h.Invested * keep / take) : h.Invested;
                    lines.Add(n);
                }
            }
            AddTo(lines, HolderKind.Player, playerNew, playerPaid + f.Cash);   // the cash that buys outside owners out is the price of those shares
            AddTo(lines, HolderKind.Pool, poolNew, 0L);
            MergeLines(lines);
            for (int i = 0; i < lines.Count; i++)
            {
                f.Basis += lines[i].Kind == (int)HolderKind.Player ? lines[i].Invested : 0L;
            }
            if (lines.Count > LinesMost)
            {
                f.Why = MergeNo.TooManyLines;
                return f;
            }
            f.SeatWho = SeatFor(s, o);
            if (t.Seat && f.SeatWho >= 0)
            {
                GiveSeat(lines, f.SeatWho);
            }

            // the joint table's scalars: the survivor's, the other's brought in
            Cap j = new Cap { Place = s.Place, Stage = Math.Max(s.Stage, o.Stage), Post = valueS + valueO, Ceo = s.Ceo, Meetings = s.Meetings + o.Meetings, Bridge = s.Bridge + o.Bridge,
                BridgeDay = s.Bridge > 0 ? s.BridgeDay : o.BridgeDay, LastMrr = s.LastMrr + o.LastMrr, TargetMrr = s.TargetMrr + o.TargetMrr, TargetDay = s.TargetDay > 0 ? s.TargetDay : o.TargetDay,
                Unassigned = s.Unassigned + Swap(o.Unassigned, ratio), OptionsChecked = Looked(s) && Looked(o) ? 1 : 0,
                // what either board holds against the firm's figures stays: the targets missed, and a warning; a chief executive the joining firm's board put in runs the joint firm no more
                Misses = Math.Max(s.Misses, o.Misses), Pressure = s.Pressure == 2 ? 2 : s.Pressure > 0 || o.Pressure > 0 ? 1 : 0 };
            for (int i = 0; i < lines.Count; i++)
            {
                j.Holders.Add(lines[i]);
            }
            for (int i = 0; i < s.Sites.Count; i++)
            {
                j.Sites.Add(s.Sites[i]);
                j.SiteDays.Add(i < s.SiteDays.Count ? s.SiteDays[i] : 0);
            }
            j.Sites.Add(o.Place);
            j.SiteDays.Add(0);   // the day it joined is the day the merger is made: the one who makes it sets it
            for (int i = 0; i < o.Sites.Count; i++)
            {
                j.Sites.Add(o.Sites[i]);
                j.SiteDays.Add(i < o.SiteDays.Count ? o.SiteDays[i] : 0);
            }
            long total = j.Total;
            long pool = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                pool += lines[i].Kind == (int)HolderKind.Pool ? lines[i].Shares : 0;
            }
            j.OptionsGranted = total > 0 ? (int)Math.Min(1000, pool * 1000 / total) : 0;
            f.PlayerAfter = PlayerMille(lines);
            f.ControlLost = f.PlayerAfter < 500;
            int playerSeats = Math.Max(1, Math.Max(s.BoardSeats - s.VcSeats, o.BoardSeats - o.VcSeats));
            Seats(j, lines, playerSeats, f.ControlLost);
            f.Joint = j;
            f.PrefJoint = Prefs(lines);
            f.CoverJoint = Cover(valueS + valueO, f.PrefJoint);
            long[] after = VentureRules.Waterfall(lines, valueS + valueO);

            // the owners, side by side, before and after
            Collect(f, s, 0, before, null);
            Collect(f, o, 1, beforeO, cashIn);
            CollectAfter(f, lines, after);
            return f;
        }

        // A table's options have been looked over for shares nobody holds (TechDirector.OptionsDay), or it has none to look for.
        private static bool Looked(Cap c) => c.OptionsChecked != 0 || c.OptionsGranted == 0;

        // New shares of the player's or the staff's go on their line, with what they cost; a line is made when there is none and there are shares to hold.
        private static void AddTo(List<Holder> lines, HolderKind kind, long shares, long invested)
        {
            if (shares <= 0 && invested == 0)
            {
                return;
            }
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Kind == (int)kind)
                {
                    lines[i].Shares += Math.Max(0L, shares);
                    lines[i].Invested += invested;
                    return;
                }
            }
            if (shares > 0)
            {
                lines.Add(new Holder { Kind = (int)kind, Shares = shares, Invested = invested });
            }
        }

        // The player's, the staff's and the public's lines are one line each; a venture firm's lines stay as they were, each on its own terms.
        private static void MergeLines(List<Holder> lines)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                for (int j = lines.Count - 1; j > i; j--)
                {
                    Holder a = lines[i], b = lines[j];
                    // only lines with no preference are made one: two preferred lines may choose differently whether to take their preference, so a merged line would be worth another sum
                    bool same = a.Kind == b.Kind && a.Who == b.Who && a.Round == b.Round && a.Board == b.Board && a.ProRata == b.ProRata && SameTerms(a, b) && a.Preference == 0 && b.Preference == 0
                                && (a.Kind == (int)HolderKind.Player || a.Kind == (int)HolderKind.Pool || a.Kind == (int)HolderKind.Public);
                    if (!same)
                    {
                        continue;
                    }
                    a.Shares += b.Shares;
                    a.Invested += b.Invested;
                    a.Preference += b.Preference;
                    lines.RemoveAt(j);
                }
            }
        }

        /// <summary>
        /// The venture firm a seat can be offered to: the joining firm's largest by all its lines there together, while no line of it sits on either board. -1 when it sits already, or when the
        /// joining firm has no venture firm: friends and family and the accelerator lead no round and take no seat.
        /// </summary>
        public static int SeatFor(Cap s, Cap o)
        {
            int best = -1;
            long most = 0;
            for (int i = 0; i < o.Holders.Count; i++)
            {
                int who = o.Holders[i].Who;
                if (o.Holders[i].Kind != (int)HolderKind.Vc || !VentureCatalogue.Firms[TalentCatalogue.Clamp(who, 0, VentureCatalogue.FirmCount - 1)].Leads)
                {
                    continue;
                }
                long held = 0;
                for (int k = 0; k < o.Holders.Count; k++)
                {
                    held += o.Holders[k].Kind == (int)HolderKind.Vc && o.Holders[k].Who == who ? o.Holders[k].Shares : 0L;
                }
                if (held > most)
                {
                    best = who;
                    most = held;
                }
            }
            return best >= 0 && !Sits(s.Holders, best) && !Sits(o.Holders, best) ? best : -1;
        }

        private static bool Sits(List<Holder> lines, int vc)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Kind == (int)HolderKind.Vc && lines[i].Who == vc && lines[i].Board)
                {
                    return true;
                }
            }
            return false;
        }

        // The seat goes to the venture firm's largest line of the joint table: a line holds a seat, and a firm is given one.
        private static void GiveSeat(List<Holder> lines, int vc)
        {
            int best = -1;
            for (int i = 0; i < lines.Count; i++)
            {
                best = lines[i].Kind == (int)HolderKind.Vc && lines[i].Who == vc && (best < 0 || lines[i].Shares > lines[best].Shares) ? i : best;
            }
            if (best >= 0)
            {
                lines[best].Board = true;
            }
        }

        // The board's seats follow the lines that hold one. A player who has lost the half gives the venture holders the majority: seats go to their largest lines until they have it.
        private static void Seats(Cap j, List<Holder> lines, int playerSeats, bool lost)
        {
            int vc = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                vc += lines[i].Kind == (int)HolderKind.Vc && lines[i].Board ? 1 : 0;
            }
            while (lost && vc > 0 && vc <= playerSeats)
            {
                int best = -1;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (lines[i].Kind == (int)HolderKind.Vc && !lines[i].Board && (best < 0 || lines[i].Shares > lines[best].Shares))
                    {
                        best = i;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                lines[best].Board = true;
                vc++;
            }
            if (lost && vc > 0 && vc <= playerSeats)
            {
                playerSeats = Math.Max(1, vc - 1);   // no line is left to seat: the chair's seats are cut so that the venture holders have more
            }
            j.VcSeats = vc;
            j.BoardSeats = vc + playerSeats;
        }

        private static int GroupAt(List<MergeGroup> groups, int kind, int who)
        {
            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i].Kind == kind && groups[i].Who == who)
                {
                    return i;
                }
            }
            return -1;
        }

        private static void Collect(MergeFigures f, Cap own, int side, long[] before, long[] cashIn)
        {
            long ownTotal = own.Total;
            for (int k = 0; k < f.Groups.Count; k++)
            {
                f.Groups[k].SideShares = 0;
            }
            for (int i = 0; i < own.Holders.Count; i++)
            {
                Holder h = own.Holders[i];
                int who = h.Kind == (int)HolderKind.Vc ? h.Who : 0;
                int at = GroupAt(f.Groups, h.Kind, who);
                if (at < 0)
                {
                    f.Groups.Add(new MergeGroup { Kind = h.Kind, Who = who });
                    at = f.Groups.Count - 1;
                }
                MergeGroup g = f.Groups[at];
                g.Sides |= side == 0 ? 1 : 2;
                g.SharesBefore += h.Shares;
                g.ValueBefore += before[i];
                g.PrefBefore += h.Preference;
                g.Seats += h.Kind == (int)HolderKind.Vc && h.Board ? 1 : 0;
                g.CashIn += cashIn != null ? cashIn[i] : 0;
                g.SideShares += h.Shares;
            }
            for (int k = 0; k < f.Groups.Count; k++)
            {
                MergeGroup g = f.Groups[k];   // every line of a body in this firm together: two co-founders with 150 each hold 300 of the thousand between them
                if (g.SideShares > 0 && ownTotal > 0)
                {
                    int mille = (int)(g.SideShares * 1000 / ownTotal);
                    g.ShareSMille = side == 0 ? mille : g.ShareSMille;
                    g.ShareOMille = side == 0 ? g.ShareOMille : mille;
                    g.ShareBeforeMille = Math.Max(g.ShareBeforeMille, mille);
                }
            }
        }

        private static void CollectAfter(MergeFigures f, List<Holder> joint, long[] after)
        {
            long jointTotal = Total(joint);
            for (int i = 0; i < joint.Count; i++)
            {
                Holder h = joint[i];
                int who = h.Kind == (int)HolderKind.Vc ? h.Who : 0;
                int at = GroupAt(f.Groups, h.Kind, who);
                if (at < 0)
                {
                    f.Groups.Add(new MergeGroup { Kind = h.Kind, Who = who });
                    at = f.Groups.Count - 1;
                }
                MergeGroup g = f.Groups[at];
                g.SharesAfter += h.Shares;
                g.ValueAfter += after[i];
                g.PrefAfter += h.Preference;
                g.SeatsAfter += h.Kind == (int)HolderKind.Vc && h.Board ? 1 : 0;
            }
            for (int k = 0; k < f.Groups.Count; k++)
            {
                f.Groups[k].ShareAfterMille = jointTotal > 0 ? (int)(f.Groups[k].SharesAfter * 1000 / jointTotal) : 0;
            }
        }

        /// <summary>
        /// Counts every share and every cent of a plan: the groups' shares add up to the joint table, the waterfalls pay out the whole worth before and after, the cash is the sum of what was
        /// paid, the seats follow the lines, and the joint table is within the lines a save keeps. Null when it all adds up; else the first thing that does not.
        /// </summary>
        public static string Verify(MergeFigures f, Cap s, Cap o)
        {
            if (!f.Ok)
            {
                return null;
            }
            long total = f.Joint.Total;
            if (total != f.TotalS + f.Made + f.Issued)
            {
                return "shares: the joint table holds " + total + " but " + f.TotalS + " + " + f.Made + " made by anti-dilution + " + f.Issued + " swapped is " + (f.TotalS + f.Made + f.Issued);
            }
            long[] lineAfter = VentureRules.Waterfall(f.Joint.Holders, f.ValueS + f.ValueO);
            long paid = 0;
            for (int i = 0; i < lineAfter.Length; i++)
            {
                paid += lineAfter[i];
            }
            if (paid != f.ValueS + f.ValueO)
            {
                return "value: the joint waterfall pays " + paid + " of " + (f.ValueS + f.ValueO);
            }
            long[] bs = VentureRules.Waterfall(s.Holders, f.ValueS), bo = VentureRules.Waterfall(o.Holders, f.ValueO);
            long ps = 0, po = 0;
            for (int i = 0; i < bs.Length; i++)
            {
                ps += bs[i];
            }
            for (int i = 0; i < bo.Length; i++)
            {
                po += bo[i];
            }
            if (ps != f.ValueS || po != f.ValueO)
            {
                return "value: the waterfalls before pay " + ps + " of " + f.ValueS + " and " + po + " of " + f.ValueO;
            }
            long before = 0, afterAll = 0, cash = 0, sharesAfter = 0;
            for (int i = 0; i < f.Groups.Count; i++)
            {
                MergeGroup g = f.Groups[i];
                before += g.ValueBefore;
                cash += g.CashIn;
                afterAll += g.ValueAfter;
                sharesAfter += g.SharesAfter;
            }
            if (before != f.ValueS + f.ValueO)
            {
                return "value: the groups before add to " + before + ", not " + (f.ValueS + f.ValueO);
            }
            if (afterAll != f.ValueS + f.ValueO)
            {
                return "value: the groups after add to " + afterAll + ", not " + (f.ValueS + f.ValueO);
            }
            if (sharesAfter != total)
            {
                return "shares: the groups after add to " + sharesAfter + ", not " + total;
            }
            if (cash != f.Cash)
            {
                return "cash: the groups were paid " + cash + ", not " + f.Cash;
            }
            long paidIn = 0, basis = 0;
            bool holds = false;
            for (int i = 0; i < s.Holders.Count; i++)
            {
                paidIn += s.Holders[i].Kind == (int)HolderKind.Player ? s.Holders[i].Invested : 0L;
            }
            for (int i = 0; i < o.Holders.Count; i++)
            {
                paidIn += o.Holders[i].Kind == (int)HolderKind.Player ? o.Holders[i].Invested : 0L;
            }
            for (int i = 0; i < f.Joint.Holders.Count; i++)
            {
                holds |= f.Joint.Holders[i].Kind == (int)HolderKind.Player;
                basis += f.Joint.Holders[i].Kind == (int)HolderKind.Player ? f.Joint.Holders[i].Invested : 0L;
            }
            if (basis != f.Basis || (holds && basis != paidIn + f.Cash))
            {
                return "basis: the player's joint line cost " + basis + ", not the " + paidIn + " put into both firms and the " + f.Cash + " paid here";
            }
            int vc = 0;
            for (int i = 0; i < f.Joint.Holders.Count; i++)
            {
                vc += f.Joint.Holders[i].Kind == (int)HolderKind.Vc && f.Joint.Holders[i].Board ? 1 : 0;
            }
            if (vc != f.Joint.VcSeats || f.Joint.BoardSeats < f.Joint.VcSeats + 1)
            {
                return "seats: " + vc + " venture seats on the lines, " + f.Joint.VcSeats + " of " + f.Joint.BoardSeats + " on the table";
            }
            if (f.Joint.Holders.Count > LinesMost)
            {
                return "lines: " + f.Joint.Holders.Count + " lines";
            }
            if (f.PlayerAfter != PlayerMille(f.Joint.Holders) || f.ControlLost != (f.PlayerAfter < 500))
            {
                return "control: the player's share is " + PlayerMille(f.Joint.Holders) + " and the plan says " + f.PlayerAfter;
            }
            return null;
        }

        // ------------------------------------------------------------------------------------------------- the firms of a joint table

        /// <summary>The first firm folded into a table that still stands, or null.</summary>
        public static string NextSite(Cap c, Func<string, bool> stands)
        {
            for (int i = 0; c != null && i < c.Sites.Count; i++)
            {
                if (stands(c.Sites[i]))
                {
                    return c.Sites[i];
                }
            }
            return null;
        }

        /// <summary>
        /// A joint table after a firm of it is gone. A folded firm that no longer stands leaves the table. When the table's own firm is gone too (<paramref name="ownStands"/> false)
        /// and a folded firm still stands, the table moves to the first that does: its place becomes the table's, and <paramref name="movedFrom"/> is the place it left (else null);
        /// whoever keeps records under the place moves them with it. With no firm left standing the table is left where it is, to be wound down as any other. Not a share, not a
        /// line and not a cent of the table changes. Returns how many folded firms left it.
        /// </summary>
        public static int KeepSites(Cap c, bool ownStands, Func<string, bool> stands, out string movedFrom)
        {
            movedFrom = null;
            int gone = 0;
            for (int i = c.Sites.Count - 1; i >= 0; i--)
            {
                if (stands(c.Sites[i]))
                {
                    continue;
                }
                c.Sites.RemoveAt(i);
                if (i < c.SiteDays.Count)
                {
                    c.SiteDays.RemoveAt(i);
                }
                gone++;
            }
            if (ownStands || c.Sites.Count == 0)
            {
                return gone;
            }
            movedFrom = c.Place;
            c.Place = c.Sites[0];
            c.Sites.RemoveAt(0);
            if (c.SiteDays.Count > 0)
            {
                c.SiteDays.RemoveAt(0);
            }
            return gone;
        }

        // ------------------------------------------------------------------------------------------------- the firm account

        /// <summary>
        /// The firm accounts become one: the survivor's takes what the other's holds (money raised, its own takings less costs, what was lawfully taken out, what was taken and not repaid, a
        /// director's loan, dividends) and its worst step on the board's ladder. A survivor with no account opens one on <paramref name="day"/> with the other's. Returns the
        /// balance of the two before.
        /// </summary>
        public static long JoinAccounts(Cap joint, Cap s, Cap o, int day)
        {
            FirmAccount a = joint.Acc, x = s.Acc, y = o.Acc;
            bool ox = x.Open && !x.Wound, oy = y.Open && !y.Wound;
            long balance = (ox ? StartupMoney.Balance(s) : 0L) + (oy ? StartupMoney.Balance(o) : 0L);
            if (!ox && !oy)
            {
                return 0L;
            }
            FirmAccount basis = ox ? x : y;
            a.Open = true;
            a.Wound = false;
            a.Opened = basis.Opened;
            a.GraceTo = Math.Max(ox ? x.GraceTo : 0, oy ? y.GraceTo : 0);
            a.FounderDay = basis.FounderDay;
            a.Raised = (ox ? x.Raised : 0L) + (oy ? y.Raised : 0L);
            a.Own = (ox ? x.Own : 0L) + (oy ? y.Own : 0L);
            a.Out = (ox ? x.Out : 0L) + (oy ? y.Out : 0L);
            a.Taken = (ox ? x.Taken : 0L) + (oy ? y.Taken : 0L);
            a.Synced = ox ? x.Synced : Math.Max(day, 0);   // a survivor with no account counts its own books from today: what the other firm made is already in Own
            a.Band = Math.Max(ox ? x.Band : 0L, oy ? y.Band : 0L);
            a.SalaryFrom = basis.SalaryFrom;
            a.SalaryDrawn = basis.SalaryDrawn;
            a.Loan = (ox ? x.Loan : 0L) + (oy ? y.Loan : 0L);
            a.LoanDay = LoanDay(ox ? x : null, oy ? y : null);
            a.LoanUsed = (ox && x.LoanUsed) || (oy && y.LoanUsed);
            a.Dividends = (ox ? x.Dividends : 0L) + (oy ? y.Dividends : 0L);
            a.PackDay = basis.PackDay;
            a.PackLast = Math.Max(ox ? x.PackLast : 0, oy ? y.PackLast : 0);
            a.DelayUsed = basis.DelayUsed;
            a.DelayDay = basis.DelayDay;
            a.Step = Math.Max(ox ? x.Step : 0, oy ? y.Step : 0);
            a.StepDay = ox && x.Step >= (oy ? y.Step : 0) ? x.StepDay : y.StepDay;
            a.AskDay = basis.AskDay;
            a.Stonewalled = (ox && x.Stonewalled) || (oy && y.Stonewalled);
            a.Calm = Math.Max(ox ? x.Calm : 0, oy ? y.Calm : 0);
            a.Event = Math.Max(ox ? x.Event : 0, oy ? y.Event : 0);
            a.WarnDay = Math.Max(ox ? x.WarnDay : 0, oy ? y.WarnDay : 0);
            a.Suit = ox && x.Suit != 0 ? x.Suit : (oy ? y.Suit : 0);
            a.Case = ox && x.Case != 0 ? x.Case : (oy ? y.Case : 0);
            a.RelatedDeals = (ox ? x.RelatedDeals : 0) + (oy ? y.RelatedDeals : 0);
            a.RelatedPaid = (ox ? x.RelatedPaid : 0L) + (oy ? y.RelatedPaid : 0L);
            a.RelatedOver = (ox ? x.RelatedOver : 0L) + (oy ? y.RelatedOver : 0L);
            a.Gone = 0;
            a.CapDay = Math.Max(ox ? x.CapDay : 0, oy ? y.CapDay : 0);
            a.Name = ox && !string.IsNullOrEmpty(x.Name) ? x.Name : y.Name;
            a.Misuse.Clear();
            a.Related.Clear();
            for (int i = 0; ox && i < x.Misuse.Count; i++)
            {
                a.Misuse.Add(x.Misuse[i]);
            }
            for (int i = 0; oy && i < y.Misuse.Count && a.Misuse.Count < MoneyCatalogue.MisuseKept; i++)
            {
                a.Misuse.Add(y.Misuse[i]);
            }
            for (int i = 0; ox && i < x.Related.Count; i++)
            {
                a.Related.Add(x.Related[i]);
            }
            for (int i = 0; oy && i < y.Related.Count && a.Related.Count < MoneyCatalogue.RelatedKept; i++)
            {
                a.Related.Add(y.Related[i]);
            }
            return balance;
        }

        // The day the one loan of the joint firm counts from: the two loans' days weighed by their sums, so it has earned the interest both had, and neither is owed for days it was not out.
        private static int LoanDay(FirmAccount x, FirmAccount y)
        {
            long a = x != null ? Math.Max(0L, x.Loan) : 0L, b = y != null ? Math.Max(0L, y.Loan) : 0L;
            return a + b > 0 ? (int)Math.Round(((decimal)a * (x != null ? x.LoanDay : 0) + (decimal)b * (y != null ? y.LoanDay : 0)) / (a + b)) : 0;
        }

        /// <summary>
        /// What the two boards have said and hold on record is one board's from <paramref name="day"/> on: the breaches of either that still weigh count together from the later one, the longer
        /// refusal stands, the larger of two big spends agreed and still in force stays agreed, a salary vote of this round is not asked again, and the later slip in a pack stays. So a merger
        /// wipes nothing a board knows.
        /// </summary>
        public static void JoinRights(Cap joint, Cap s, Cap o, int day)
        {
            CapRights to = joint.Rt, x = s.Rt, y = o.Rt;
            bool bx = x.Breaches > 0 && day - x.BreachDay < TermsCatalogue.BreachDays, by = y.Breaches > 0 && day - y.BreachDay < TermsCatalogue.BreachDays;
            to.Breaches = (bx ? x.Breaches : 0) + (by ? y.Breaches : 0);
            to.BreachDay = Math.Max(bx ? x.BreachDay : 0, by ? y.BreachDay : 0);
            CapRights agreed = y.ApprovedUntil >= day && (x.ApprovedUntil < day || y.Approved > x.Approved) ? y : x;
            to.Approved = agreed.Approved;
            to.ApprovedUntil = agreed.ApprovedUntil;
            to.RefusedUntil = Math.Max(x.RefusedUntil, y.RefusedUntil);
            to.RaiseStage = Math.Max(x.RaiseStage, y.RaiseStage);
            to.SlipDay = Math.Max(x.SlipDay, y.SlipDay);
        }
    }
}

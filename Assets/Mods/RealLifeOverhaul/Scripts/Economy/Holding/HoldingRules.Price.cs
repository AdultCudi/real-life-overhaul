using System;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>Why a purchase cannot be made, or Ok.</summary>
    public enum PurchaseWhy
    {
        Ok = 0, NotSeated = 1, Strained = 2, InSession = 3, Full = 4, HeldFull = 5, Merge = 6
    }

    /// <summary>What a purchase costs, line by line, whole money at today's prices.</summary>
    public struct PurchaseQuote
    {
        public long Base;               // the price of what is bought
        public long Fee;                // the advisers' fee
        public long Merge;              // the merger fee when a business is merged straight into a company; 0 otherwise
        public long Integration;        // that merger's integration in all, booked over IntegrationDays; not part of the total
        public long Daily;              // ...and what it costs a day
        public long Total;              // what the signing takes: the price, the fee and the merger fee
    }

    /// <summary>
    /// What a business or a startup costs the group: the game's own takeover price moved by growth, the advisers' fee, the merger fee of a business merged straight in, and a held
    /// startup's dividend. Whole numbers only. Game-free. COST: a few multiplications.
    /// </summary>
    public static partial class HoldingRules
    {
        /// <summary>
        /// Growth in basis points from the takings of a week and of the week before: 0 with no takings before, never under -100% and never over 1000%. A business with under two weeks of
        /// figures has none to compare, which the caller passes as 0 and 0.
        /// </summary>
        public static int GrowthBp(long recent, long before)
        {
            if (before <= 0 || recent < 0)
            {
                return 0;
            }
            long bp = (recent - before) * 10000 / before;
            return (int)Math.Max(-10000, Math.Min(100000, bp));
        }

        /// <summary>
        /// A business's price against the game's own, per mille: 1,000 at no growth, a falling one cheaper down to <see cref="HoldingCatalogue.GrowthLeast"/>, a growing one dearer up to
        /// <see cref="HoldingCatalogue.GrowthMost"/>.
        /// </summary>
        public static int GrowthMille(int growthBp)
        {
            return HoldingCatalogue.Clamp(1000 + growthBp / HoldingCatalogue.GrowthDivisor, HoldingCatalogue.GrowthLeast, HoldingCatalogue.GrowthMost);
        }

        /// <summary>
        /// What a rival's business costs: the game's own takeover price, which is its revenue (three years of takings) and its assets (its fittings), moved by growth. It never falls under
        /// nine tenths of the game's price nor rises over thirteen tenths, and is the game's price at no growth. Its fittings and a deposit the takeover sets without the player paying it
        /// come back when the lease is ended (<paramref name="refund"/>, 0 where unknown): the price is never under <see cref="HoldingCatalogue.RefundOverBp"/> of that, so a young business
        /// with no takings is not bought to be handed back for more than it cost.
        /// </summary>
        public static long BusinessPrice(long takeover, int growthBp, long refund)
        {
            long price = Math.Max(0, takeover) * GrowthMille(growthBp) / 1000;
            return Math.Max(price, Math.Max(0, refund) * HoldingCatalogue.RefundOverBp / 10000);
        }

        /// <summary>The advisers' fee on a purchase, a deductible cost at the HQ.</summary>
        public static long DealFee(long price) => Math.Max(0, price) * HoldingCatalogue.DealFeeBp / 10000;

        /// <summary>
        /// The lines of a purchase. A business merged straight into a company (<paramref name="straight"/>, a company worth <paramref name="companyValue"/>) pays the merger fee of any merger
        /// on its price, and its integration over <see cref="HoldingCatalogue.IntegrationDays"/>; a startup folded into a firm and anything kept separate pays the price and the fee only.
        /// </summary>
        public static PurchaseQuote Quote(long price, bool straight, long companyValue, int level)
        {
            long p = Math.Max(0, price);
            var q = new PurchaseQuote { Base = p, Fee = DealFee(p) };
            if (straight)
            {
                q.Merge = MergeFee(companyValue, p, level);
                q.Integration = IntegrationTotal(companyValue, p);
                q.Daily = IntegrationDaily(q.Integration);
            }
            q.Total = q.Base + q.Fee + q.Merge;
            return q;
        }

        /// <summary>
        /// Whether the group may take a purchase on: seated, not strained, not in a shared game, and room: a business needs a place among the group's businesses, a startup held one among the
        /// startups held. A business merged straight in is also held to the merger rules (<see cref="HoldingRules.MergeInCheck"/>), whose reason is returned in <paramref name="merge"/>.
        /// </summary>
        public static PurchaseWhy PurchaseCheck(HoldingFile f, DraftKind kind, bool straight, int entity, int day, bool inSession, out MergeWhy merge)
        {
            merge = MergeWhy.Ok;
            if (inSession)
            {
                return PurchaseWhy.InSession;
            }
            if (f == null || !f.Seated)
            {
                return PurchaseWhy.NotSeated;
            }
            if (f.Strained)
            {
                return PurchaseWhy.Strained;
            }
            if (kind == DraftKind.BuyBusiness)
            {
                if (f.Subs.Count >= HoldingCatalogue.SubsMost)
                {
                    return PurchaseWhy.Full;
                }
                if (straight)
                {
                    merge = MergeInCheck(f, entity, day, false);
                    return merge == MergeWhy.Ok ? PurchaseWhy.Ok : PurchaseWhy.Merge;
                }
            }
            else if (kind == DraftKind.BuyStartup && !straight && f.Held.Count >= HoldingCatalogue.HeldMost)
            {
                return PurchaseWhy.HeldFull;
            }
            return PurchaseWhy.Ok;
        }

        /// <summary>The culture distance between a culture and a company: the greatest between it and any business of the company (0 for a company with none).</summary>
        public static int DistanceTo(HoldingFile f, int entity, int culture)
        {
            int most = 0;
            for (int i = 0; f != null && i < f.Subs.Count; i++)
            {
                most = f.Subs[i].Entity == entity ? Math.Max(most, CultureDistance(f.Subs[i].Culture, culture)) : most;
            }
            return most;
        }

        // ------------------------------------------------------------------------------------------------- startups held

        /// <summary>True while the group's record is worth a line in the save: it is signed, or a paper stands. Anything else is taken out of the save, so that it cannot come back.</summary>
        public static bool WorthKeeping(HoldingFile f) => f != null && (f.Signed || f.Draft.Any);

        /// <summary>The startup the group holds with an id; null for none.</summary>
        public static HeldStartup HeldOf(HoldingFile f, int id)
        {
            for (int i = 0; f != null && i < f.Held.Count; i++)
            {
                if (f.Held[i].Id == id)
                {
                    return f.Held[i];
                }
            }
            return null;
        }

        /// <summary>A startup bought out and held outright: its dividend is first due a month on. Null, and nothing changed, if it is held already or the group holds the most.</summary>
        public static HeldStartup Hold(HoldingFile f, int id, string name, long paid, int day)
        {
            if (f == null || id <= 0 || HeldOf(f, id) != null || f.Held.Count >= HoldingCatalogue.HeldMost)
            {
                return null;
            }
            var h = new HeldStartup { Id = id, Paid = Math.Max(0, paid), Day = day, LastDividend = day, Name = name ?? string.Empty };
            f.Held.Add(h);
            return h;
        }

        /// <summary>A held startup let go of (it is gone from the city). True if it was held.</summary>
        public static bool Release(HoldingFile f, int id)
        {
            HeldStartup h = HeldOf(f, id);
            return h != null && f.Held.Remove(h);
        }

        /// <summary>
        /// True when the venture part says a held startup is gone for good (<see cref="HoldingCatalogue.HeldGone"/>): sold to a listed company, failed, listed or no longer held outright. A
        /// startup it cannot read now (<see cref="HoldingCatalogue.HeldPaused"/>, the venture part is off) is not gone: it stays held, with no dividend, until the part is back.
        /// </summary>
        public static bool HeldIsGone(long monthly) => monthly == HoldingCatalogue.HeldGone;

        /// <summary>True when a held startup's figures cannot be read now: no dividend is paid and nothing is let go of.</summary>
        public static bool HeldIsPaused(long monthly) => monthly < 0 && monthly != HoldingCatalogue.HeldGone;

        /// <summary>
        /// The base the town hall at a signing is charged on. A purchase pays it on the price now, which the page shows and the desk takes; a paper of the group's own (the incorporation, a new
        /// seat) on its fee, a merger or demerger on the price quoted.
        /// </summary>
        public static long HallBase(DraftKind kind, long quoted, long now, long registerFee)
        {
            switch (kind)
            {
                case DraftKind.BuyBusiness:
                case DraftKind.BuyStartup:
                    return Math.Max(0, now);
                case DraftKind.Incorporate:
                case DraftKind.Reseat:
                    return Math.Max(quoted, registerFee);
                default:
                    return quoted;
            }
        }

        /// <summary>A held startup's dividend for a month: its share of the monthly revenue, whole money.</summary>
        public static long HeldDividend(long monthlyRevenue) => Math.Max(0, monthlyRevenue) * HoldingCatalogue.HeldMarginMille / 1000;

        /// <summary>True on the day a held startup's dividend is due: a month since the last.</summary>
        public static bool DividendDue(HeldStartup h, int day) => h != null && day - h.LastDividend >= HoldingCatalogue.HeldDividendDays;

        /// <summary>Days before a held startup's next dividend; 0 on the day it is due.</summary>
        public static int DividendIn(HeldStartup h, int day) => h == null ? 0 : Math.Max(0, h.LastDividend + HoldingCatalogue.HeldDividendDays - day);
    }
}

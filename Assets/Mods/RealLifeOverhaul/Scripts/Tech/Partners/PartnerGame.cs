using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What partnerships do to the game beyond the firms' own bookings (FirmsGame): the five money lines of a deal, booked through the mod's own path at the firm's address (the share paid and
    /// the fee as costs, the costs the partner carries as money in, the advance as capital in and its return as capital out), and the way to the firm's desk. The only file of
    /// partnerships that names a game type. COST: a booking when a deal's day is worked, a click or a desk is held; nothing per frame.
    /// </summary>
    internal static class PartnerGame
    {
        public const string ShareKey = "reallife_transaction_tech_partner_share";       // the partner's share of the takings, paid out
        public const string FeeKey = "reallife_transaction_tech_partner_fee";           // the signing fee
        public const string AdvanceKey = "reallife_transaction_tech_partner_advance";   // the partner's advance: money in, earned back from its share
        public const string CostsKey = "reallife_transaction_tech_partner_costs";       // the part of the product's costs the partner carries: money in
        public const string ReturnKey = "reallife_transaction_tech_partner_return";     // the advance not earned back, given back when a deal is ended or lost

        private static GameInstance Save => SaveGameManager.Current;

        /// <summary>The partner's share of a day's takings, cents: a deductible cost of the firm, dated.</summary>
        public static void Share(long cents, BuildingRegistration at, string partner, int? day) => FirmsGame.Cost(cents, ShareKey, at, partner, day);

        /// <summary>The signing fee, cents: paid now, refused when the cash does not cover it.</summary>
        public static bool Fee(long cents, BuildingRegistration at, string partner) => FirmsGame.Pay(cents, FeeKey, at, partner);

        /// <summary>The advance, cents at today's prices: money in at the firm, kept out of its takings (it is earned back from the partner's share).</summary>
        public static void Advance(long cents, BuildingRegistration at, string partner)
        {
            if (cents > 0 && Save != null && at != null)
            {
                RealLifeOverhaul.Economy.BizBooks.Book(cents / 100f, Info(AdvanceKey, partner), null, at.Address, true);
            }
        }

        /// <summary>The part of a day's hosting and marketing the partner carries, cents: money in at the firm, dated, so a statement shows both sides.</summary>
        public static void Costs(long cents, BuildingRegistration at, string partner, int? day)
        {
            if (cents > 0 && Save != null && at != null)
            {
                RealLifeOverhaul.Economy.BizBooks.Book(cents / 100f, Info(CostsKey, partner), day, at.Address, true);
            }
        }

        /// <summary>
        /// What the advance had not earned back, cents at today's prices, given back: capital out, forced, and at no address when the firm is gone, so closing a firm never keeps a partner's money.
        /// </summary>
        public static void Return(long cents, BuildingRegistration at, string partner)
        {
            if (cents > 0 && Save != null)
            {
                RealLifeOverhaul.Economy.BizBooks.Book(-cents / 100f, Info(ReturnKey, partner), null, at != null ? at.Address : null, true);
            }
        }

        /// <summary>The game's destination marker on a firm, for its desk; false where it has none.</summary>
        public static bool Route(string place) => StudioGame.Route(place);

        private static TransactionInfo Info(string key, string partner) => new TransactionInfo(key, new Dictionary<string, string>(1) { { "name", partner ?? string.Empty } });
    }
}

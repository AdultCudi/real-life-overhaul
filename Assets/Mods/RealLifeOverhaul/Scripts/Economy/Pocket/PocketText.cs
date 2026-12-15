using System.Globalization;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The words of cash on you, in the player's language. COST: a look-up.</summary>
    public static class PocketText
    {
        private static readonly string[] MoveKeys =
        {
            "reallife_pocket_move_withdrawn", "reallife_pocket_move_putin", "reallife_pocket_move_fee", "reallife_pocket_move_thief", "reallife_pocket_move_card"
        };

        /// <summary>The line of a movement on the Accounts page: "Day 12: Taken by a thief".</summary>
        public static string MoveLine(PocketMove m)
        {
            int kind = (int)m.Kind;
            string what = FinanceText.T(MoveKeys[kind < 0 || kind >= MoveKeys.Length ? 0 : kind]);
            return FinanceText.T("reallife_pocket_move_day", "day", m.Day.ToString(CultureInfo.InvariantCulture), "what", what);
        }

        /// <summary>The key of a movement's text, for the kit's own fallback.</summary>
        public static string MoveKey(PocketMoveKind kind)
        {
            int i = (int)kind;
            return MoveKeys[i < 0 || i >= MoveKeys.Length ? 0 : i];
        }
    }
}

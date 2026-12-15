using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the labs read from or do to the game: the wallet, and a technology's money as a dated, deductible cost at the firm. The one file of Tech/Research that touches the game;
    /// the rest is the director's and the rules'. COST: a field read and one booking a project begun.
    /// </summary>
    internal static class ResearchGame
    {
        /// <summary>The booking of a lab's money at its firm: a running cost of the business, in the firm's own statement (Economy/BizLines).</summary>
        public const string Key = "reallife_transaction_tech_research";

        private static GameInstance Save => SaveGameManager.Current;

        /// <summary>The player's wallet, cents; 0 with no save.</summary>
        public static long Cash => Save != null ? (long)Mathf.Max(0f, Save.Money) * 100 : 0;

        /// <summary>The game's destination marker on a firm's office, for its desk; false where it has none.</summary>
        public static bool Route(string place) => StudioGame.Route(place);

        /// <summary>A project's money paid at the firm, cents at today's prices; false (nothing booked) when the wallet cannot cover it.</summary>
        public static bool Pay(long cents, BuildingRegistration at, string name) => FirmsGame.Pay(cents, Key, at, name);
    }
}

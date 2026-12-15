using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>One cash movement the Accounts page lists: the day, what kind it was and the whole money of it.</summary>
    public struct PocketMove
    {
        public int Day;
        public PocketMoveKind Kind;
        public long Amount;
    }

    /// <summary>
    /// What cash on you keeps in a save: the pocket as it was last settled, the day and sum of what the machines gave, whether the first
    /// pocket was seeded and told, and the last cash movements. Nothing else is saved: the machines are the city's banks, found at each load.
    /// Game-free. COST: a few fields and a short list.
    /// </summary>
    public sealed class PocketState
    {
        public long Pocket;       // whole money, as last settled (the pocket the player really has is PocketRules.Effective of this)
        public int Day;           // the game day Taken is of
        public long Taken;        // taken at the machines on Day
        public bool Seeded;       // the first pocket was filled
        public bool Told;         // the first-run notice was shown
        public readonly List<PocketMove> Moves = new List<PocketMove>(PocketCatalogue.MovesKept);

        /// <summary>Adds a movement, the oldest dropped past <see cref="PocketCatalogue.MovesKept"/>; nothing for no money.</summary>
        public void Add(int day, PocketMoveKind kind, long amount)
        {
            if (amount <= 0L)
            {
                return;
            }
            if (Moves.Count >= PocketCatalogue.MovesKept)
            {
                Moves.RemoveAt(0);
            }
            Moves.Add(new PocketMove { Day = day, Kind = kind, Amount = amount });
        }
    }
}

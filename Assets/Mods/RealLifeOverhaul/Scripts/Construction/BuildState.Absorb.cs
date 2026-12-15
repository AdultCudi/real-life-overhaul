using System;

namespace RealLifeOverhaul.Construction
{
    /// <summary>
    /// Who owns the city's eight builders (docs/features/construction.md, "Buying a rival builder"): the owner each builder's record carries
    /// (<see cref="RivalFile.Owner"/>, AbsorbRules' numbers) and the questions the rules ask of all eight at once. Saved in the line's "^n:" part
    /// (BuildStore.Absorb); a line without it has every builder independent. COST: nothing per frame; a loop over eight records.
    /// </summary>
    public sealed partial class BuildState
    {
        /// <summary>True when a builder is independent: it quotes, bids on tenders and trades land as the city's own.</summary>
        public bool Free(int rival) => rival >= 0 && rival < Rivals.Length && Rivals[rival].Owner == AbsorbRules.Free;

        /// <summary>How many of the city's builders are independent.</summary>
        public int FreeCount()
        {
            int free = 0;
            for (int i = 0; i < Rivals.Length; i++)
            {
                free += Rivals[i].Owner == AbsorbRules.Free ? 1 : 0;
            }
            return free;
        }

        /// <summary>How many builders the player owns.</summary>
        public int FirmCount()
        {
            int firms = 0;
            for (int i = 0; i < Rivals.Length; i++)
            {
                firms += Rivals[i].Owner == AbsorbRules.Player ? 1 : 0;
            }
            return firms;
        }

        /// <summary>The builders owned by <paramref name="owner"/> (an AbsorbRules owner number), a bit for each builder.</summary>
        public int OwnedMask(int owner)
        {
            int mask = 0;
            for (int i = 0; i < Rivals.Length; i++)
            {
                mask |= Rivals[i].Owner == owner ? 1 << i : 0;
            }
            return mask;
        }

        /// <summary>
        /// Puts a read line's owners right: an owner number out of range is none, a builder owned by a builder that is itself owned (or by itself)
        /// is free, and a builder not owned has no day and no price. Called when the save has been read.
        /// </summary>
        public void MendOwners()
        {
            for (int i = 0; i < Rivals.Length; i++)
            {
                RivalFile r = Rivals[i];
                r.Owner = AbsorbRules.Clamp(r.Owner, Rivals.Length);
                int buyer = AbsorbRules.BuilderOf(r.Owner);
                if (buyer == i || (buyer >= 0 && Rivals[buyer].Owner != AbsorbRules.Free))
                {
                    r.Owner = AbsorbRules.Free;
                }
            }
            for (int i = 0; i < Rivals.Length; i++)
            {
                RivalFile r = Rivals[i];
                r.Paid = Math.Max(0L, r.Paid);
                r.OwnerDay = Math.Max(0, r.OwnerDay);
                if (r.Owner == AbsorbRules.Free)
                {
                    r.OwnerDay = 0;
                    r.Paid = 0L;
                }
            }
        }
    }
}

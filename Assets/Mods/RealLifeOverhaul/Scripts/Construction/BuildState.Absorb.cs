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
        /// <summary>The day of the next look at whether two builders strike a deal; 0 before the first. Saved (BuildStore.Absorb).</summary>
        public int NextAbsorbDay;

        /// <summary>The deals builders have struck with each other in this save (the most is AbsorbRules.NpcMost).</summary>
        public int AbsorbDeals;

        /// <summary>The builder in talks to buy another, -1 for none; the builder it would buy; the day the deal closes.</summary>
        public int TalkBuyer = -1, TalkTarget = -1, TalkCloses;

        /// <summary>True while two builders are in talks.</summary>
        public bool Talking => TalkBuyer >= 0 && TalkTarget >= 0;

        /// <summary>The talks forgotten.</summary>
        public void EndTalk()
        {
            TalkBuyer = -1;
            TalkTarget = -1;
            TalkCloses = 0;
        }

        /// <summary>How many builders a builder owns (the ones whose owner is its group).</summary>
        public int OwnedBy(int buyer)
        {
            int n = 0;
            int owner = AbsorbRules.OwnerOfBuilder(buyer);
            for (int i = 0; i < Rivals.Length; i++)
            {
                n += Rivals[i].Owner == owner ? 1 : 0;
            }
            return n;
        }

        /// <summary>The second speciality a builder has from a builder it bought: the first it owns that is known for another work; None when it owns none.</summary>
        public Speciality AlsoOf(int buyer)
        {
            int owner = AbsorbRules.OwnerOfBuilder(buyer);
            for (int i = 0; i < Rivals.Length && i < BuildCatalogue.RivalCount; i++)
            {
                if (Rivals[i].Owner == owner && BuildCatalogue.RivalSpeciality[i] != BuildCatalogue.RivalSpeciality[buyer])
                {
                    return BuildCatalogue.RivalSpeciality[i];
                }
            }
            return Speciality.None;
        }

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
            NextAbsorbDay = Math.Max(0, NextAbsorbDay);
            AbsorbDeals = Math.Max(0, Math.Min(AbsorbRules.NpcMost, AbsorbDeals));
            bool sound = TalkBuyer >= 0 && TalkBuyer < Rivals.Length && TalkTarget >= 0 && TalkTarget < Rivals.Length && TalkBuyer != TalkTarget && TalkCloses > 0
                         && Rivals[TalkBuyer].Owner == AbsorbRules.Free && Rivals[TalkTarget].Owner == AbsorbRules.Free;
            if (!sound)
            {
                EndTalk();   // talks that name nobody, the same builder twice or a builder that is owned are none
            }
        }
    }
}

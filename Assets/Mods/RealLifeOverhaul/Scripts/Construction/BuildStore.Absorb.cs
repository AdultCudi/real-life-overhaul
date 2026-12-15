using System;
using System.Text;

namespace RealLifeOverhaul.Construction
{
    /// <summary>
    /// The owners of the city's builders in the save's line (docs/features/construction.md, "Buying a rival builder"): one record of the "^n:" part
    /// for each builder that has an owner, "a", the builder's index, its owner (AbsorbRules' numbers), the day it was bought and what the player
    /// paid. Fields are appended at the end of a record; a line without a record has every builder independent; a record of a newer version is
    /// read as far as this one knows it, and an owner out of range or an owner that is owned itself reads as none (BuildState.MendOwners).
    /// </summary>
    public static partial class BuildStore
    {
        private static bool RivalOwned(RivalFile r) => r.Owner != AbsorbRules.Free;

        private static void WriteOwners(StringBuilder t, BuildState s, ref bool first)
        {
            for (int i = 0; i < s.Rivals.Length; i++)
            {
                RivalFile r = s.Rivals[i];
                if (!RivalOwned(r))
                {
                    continue;
                }
                t.Append(first ? string.Empty : ";").Append("a|");
                first = false;
                Join(t, i, r.Owner, r.OwnerDay);
                t.Append('|').Append(r.Paid.ToString(Inv));
            }
        }

        private static bool TalksHaveNew(BuildState s) => s.NextAbsorbDay > 0 || s.AbsorbDeals > 0 || s.Talking;

        // "g": the next day a deal is looked at, the deals struck, and the talks under way (the builder that would buy, the builder it would buy, the day the deal closes; -1 for none).
        private static void WriteTalks(StringBuilder t, BuildState s, ref bool first)
        {
            if (!TalksHaveNew(s))
            {
                return;
            }
            t.Append(first ? string.Empty : ";").Append("g|");
            first = false;
            Join(t, s.NextAbsorbDay, s.AbsorbDeals, s.Talking ? s.TalkBuyer : -1, s.Talking ? s.TalkTarget : -1, s.Talking ? s.TalkCloses : 0);
        }

        private static void ReadTalks(Fields r, BuildState s)
        {
            int next = r.I(0), deals = r.I(0), buyer = r.I(-1), target = r.I(-1), closes = r.I(0);
            s.NextAbsorbDay = Math.Max(0, next);
            s.AbsorbDeals = Math.Max(0, Math.Min(AbsorbRules.NpcMost, deals));
            s.TalkBuyer = buyer;
            s.TalkTarget = target;
            s.TalkCloses = closes;   // BuildState.MendOwners drops talks that name nobody, a builder twice or a builder that is owned
        }

        private static void ReadOwner(Fields r, BuildState s)
        {
            int at = r.I(-1), owner = r.I(0), day = r.I(0);
            long paid = r.L(0L);
            if (at >= 0 && at < s.Rivals.Length)
            {
                RivalFile f = s.Rivals[at];
                f.Owner = AbsorbRules.Clamp(owner, s.Rivals.Length);
                f.OwnerDay = Math.Max(0, day);
                f.Paid = Math.Max(0L, paid);
            }
        }
    }
}

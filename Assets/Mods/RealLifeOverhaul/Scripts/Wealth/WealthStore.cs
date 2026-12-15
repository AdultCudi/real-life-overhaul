using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// Wealth in the save: one line of modData under <see cref="Key"/>, game-free.
    ///
    ///     v=1^h:seed|lastDay|lastAsk|lastTalk^p:record;record...^k:record;record...^r:record;record...
    ///
    /// Parts are divided by '^' and begin with a letter and a colon; records inside a part by ';', fields by '|'. h is the header, p one record for each person money has
    /// touched, k one for each person who knows of a night the player had while taken, r one for each rival tycoon. A later version adds fields at the end of a record or a part with a new
    /// letter: this reader takes what it knows, keeps a part it does not know as it was and
    /// writes it back, and puts every figure inside its bounds. A save from before the feature has no line at all and starts empty. Every number is written and read in the
    /// invariant culture, so a player whose language writes a decimal comma saves and loads the same line.
    /// </summary>
    public static class WealthStore
    {
        public const string Key = "reallife:wealth";
        public const int Version = 1;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static WealthState Load(Dictionary<string, string> data, out int version)
        {
            version = 0;
            if (data == null || !data.TryGetValue(Key, out string text) || string.IsNullOrEmpty(text))
            {
                return null;
            }
            return SaveLines.Checked(data, Key, Read(text, out version), version, Version);   // (a line that cannot be read is kept as it is: Core/SaveLines)
        }

        /// <summary>Lets go of what money did with the person in a cast slot: their gifts and plans, and the night they knew of. True when anything was there.</summary>
        public static bool Drop(WealthState s, int person)
        {
            bool any = false;
            for (int i = s.People.Count - 1; i >= 0; i--)
            {
                if (s.People[i].Person == person)
                {
                    s.People.RemoveAt(i);
                    any = true;
                }
            }
            for (int i = s.Knowers.Count - 1; i >= 0; i--)
            {
                if (s.Knowers[i].Person == person)
                {
                    s.Knowers.RemoveAt(i);
                    any = true;
                }
            }
            return any;
        }

        public static string Write(WealthState s)
        {
            var t = new StringBuilder(96 + s.People.Count * 40);
            t.Append("v=").Append(Version).Append("^h:");
            Join(t, s.Seed, s.LastDay, s.LastAsk, s.LastTalk);
            if (s.People.Count > 0)
            {
                t.Append("^p:");
                for (int i = 0; i < s.People.Count; i++)
                {
                    PersonWealth p = s.People[i];
                    t.Append(i > 0 ? ";" : string.Empty);
                    Join(t, p.Person, p.Start, p.AffDone, p.TrustDone, p.Gifts, p.LastGift, p.LastTier, p.Hints, p.HintDue, p.HintTier, p.Nos, p.PaidYes, p.PaidDay, p.ExpectsUntil);
                }
            }
            if (s.Knowers.Count > 0)
            {
                t.Append("^k:");
                for (int i = 0; i < s.Knowers.Count; i++)
                {
                    WealthKnower k = s.Knowers[i];
                    t.Append(i > 0 ? ";" : string.Empty);
                    Join(t, k.Person, k.Since, (int)k.State, k.Paid, k.LastPaid, k.LastPrice, k.NextDemand, k.AskedDay, k.HushUntil, k.Demand, k.DemandDay);
                }
            }
            if (s.Rivals.Count > 0)
            {
                t.Append("^r:");
                for (int i = 0; i < s.Rivals.Count; i++)
                {
                    WealthRival r = s.Rivals[i];
                    t.Append(i > 0 ? ";" : string.Empty);
                    Join(t, r.Tycoon, r.NextLook, r.TalkDay, r.Paid);
                }
            }
            for (int i = 0; i < s.Kept.Count; i++)
            {
                t.Append('^').Append(s.Kept[i]);
            }
            return t.ToString();
        }

        /// <summary>Reads a line. Null for one that is not this feature's at all.</summary>
        public static WealthState Read(string text, out int version)
        {
            version = 0;
            if (string.IsNullOrEmpty(text) || !text.StartsWith("v=", StringComparison.Ordinal))
            {
                return null;
            }
            string[] parts = text.Split('^');
            if (!int.TryParse(parts[0].Substring(2), NumberStyles.Integer, Inv, out version))
            {
                return null;
            }
            var s = new WealthState();
            for (int i = 1; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length < 2 || part[1] != ':')
                {
                    continue;
                }
                string body = part.Substring(2);
                switch (part[0])
                {
                    case 'h': Header(s, body); break;
                    case 'p': People(s, body); break;
                    case 'k': Knowers(s, body); break;
                    case 'r': Rivals(s, body); break;
                    default: s.Kept.Add(part); break;
                }
            }
            return s;
        }

        private static void Header(WealthState s, string body)
        {
            string[] f = body.Split('|');
            s.Seed = I(f, 0);
            s.LastDay = Math.Max(0, I(f, 1));
            s.LastAsk = Math.Max(0, I(f, 2));
            s.LastTalk = Math.Max(0, I(f, 3));
        }

        private static void People(WealthState s, string body)
        {
            string[] records = body.Split(';');
            for (int i = 0; i < records.Length && s.People.Count < WealthCatalogue.PeopleMost; i++)
            {
                string[] f = records[i].Split('|');
                int person = I(f, 0, -1);
                if (f.Length < 2 || person < 0 || person >= SocialRules.MaxCast || s.PersonOf(person, false) != null)
                {
                    continue;
                }
                s.People.Add(new PersonWealth
                {
                    Person = person, Start = Math.Max(0, I(f, 1)),
                    AffDone = WealthCatalogue.Clamp(I(f, 2), 0, WealthCatalogue.GiftAffectionMost * 10), TrustDone = WealthCatalogue.Clamp(I(f, 3), 0, WealthCatalogue.GiftTrustMost * 10),
                    Gifts = WealthCatalogue.Clamp(I(f, 4), 0, 100000), LastGift = Math.Max(0, I(f, 5)),
                    LastTier = WealthCatalogue.Clamp(I(f, 6), 0, WealthCatalogue.Tiers - 1), Hints = WealthCatalogue.Clamp(I(f, 7), 0, WealthCatalogue.HintsMost),
                    HintDue = Math.Max(0, I(f, 8)), HintTier = WealthCatalogue.Clamp(I(f, 9), 0, WealthCatalogue.Tiers - 1), Nos = WealthCatalogue.Clamp(I(f, 10), 0, 100000),
                    PaidYes = WealthCatalogue.Clamp(I(f, 11), 0, 100000), PaidDay = Math.Max(0, I(f, 12)), ExpectsUntil = Math.Max(0, I(f, 13))
                });
            }
        }

        private static void Knowers(WealthState s, string body)
        {
            string[] records = body.Split(';');
            for (int i = 0; i < records.Length && s.Knowers.Count < WealthCatalogue.KnowersMost; i++)
            {
                string[] f = records[i].Split('|');
                int person = I(f, 0, -1);
                if (f.Length < 3 || person < 0 || person >= SocialRules.MaxCast || s.KnowerOf(person) != null)
                {
                    continue;
                }
                s.Knowers.Add(new WealthKnower
                {
                    Person = person, Since = Math.Max(0, I(f, 1)), State = (KnowerState)WealthCatalogue.Clamp(I(f, 2), 0, (int)KnowerState.Done),
                    Paid = WealthCatalogue.Clamp(I(f, 3), 0, WealthCatalogue.DemandPaysMost), LastPaid = Math.Max(0, I(f, 4)), LastPrice = WealthCatalogue.Clamp(I(f, 5), 0, int.MaxValue / 2),
                    NextDemand = Math.Max(0, I(f, 6)), AskedDay = Math.Max(0, I(f, 7)), HushUntil = Math.Max(0, I(f, 8)), Demand = WealthCatalogue.Clamp(I(f, 9), 0, int.MaxValue / 2),
                    DemandDay = Math.Max(0, I(f, 10))
                });
            }
        }

        private static void Rivals(WealthState s, string body)
        {
            string[] records = body.Split(';');
            for (int i = 0; i < records.Length && s.Rivals.Count < WealthCatalogue.TycoonsMost; i++)
            {
                string[] f = records[i].Split('|');
                int tycoon = I(f, 0, -1);
                if (f.Length < 2 || tycoon < 0 || tycoon >= WealthCatalogue.TycoonsMost || s.RivalOf(tycoon, false) != null)
                {
                    continue;
                }
                s.Rivals.Add(new WealthRival
                {
                    Tycoon = tycoon, NextLook = Math.Max(0, I(f, 1)), TalkDay = Math.Max(0, I(f, 2)), Paid = WealthCatalogue.Clamp(I(f, 3), 0, int.MaxValue / 2)
                });
            }
        }

        private static void Join(StringBuilder t, params int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                t.Append(i > 0 ? "|" : string.Empty).Append(values[i].ToString(Inv));
            }
        }

        private static int I(string[] f, int at, int fallback = 0) => at < f.Length && int.TryParse(f[at], NumberStyles.Integer, Inv, out int v) ? v : fallback;
    }
}

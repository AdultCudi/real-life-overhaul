using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using RealLifeOverhaul.Economy;

namespace RealLifeOverhaul.Rivals
{
    /// <summary>
    /// The rival tycoons in a save: one entry of the save's data, short lines. Game-free.
    ///
    ///   reallife:rivals
    ///     RV|version|seed|start|settled|next move|next id|tier|player worth|player a week ago|week day|top day
    ///     T|index|worth|a week ago|came forward|taken over|quiet until|slow until|barred until|last move|stake day|bid day|
    ///        listed|outbid day,poach day,press day,lobby day,takeover day,board day|break-up money|break-up day|board since|board seat day|board rest until
    ///                                                      (the last three are newer: an older line loads with no seat, an older reader skips them and the sixth counter day)
    ///     M|id|tycoon|kind|state|announced|comes|ends|amount|second|rented|test|place|name|district|type|who   a move
    ///     C|id|tycoon|kind|day|cost|move                                                                       a counter
    ///     O|move|tycoon|district|type|next hire|hires|let go|raises|renewals|holds|rent paid|wages paid|lease|crew|seat|let go ids
    ///                                                      an outlet a tycoon runs (RivalFirms): its lease (fields joined by ','), its crew (people split by '/'),
    ///                                                      the game's rival business it stands on (its address; empty for a seeded stand-in) and the ids of the
    ///                                                      game's people the firm let go (split by '/'). The last two are newer than the rest: an older line loads without them.
    ///
    /// Numbers in the invariant culture. A newer version adds fields at the end or lines with a new letter: the reader
    /// takes the fields it knows, skips unknown lines and drops a move or counter of an unknown kind. A line it cannot read
    /// is kept as it was (Core/SaveLines). <see cref="TestKey"/> holds the line from before the first test button.
    /// </summary>
    public static class RivalStore
    {
        public const string Key = "reallife:rivals";
        public const string TestKey = "reallife:rivals_before_tests";
        public const string Keys = "reallife:rivals*";
        public const int Version = 1;

        private const string Head = "RV";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>The save's rivals; null if it has none or none this version can read (they start afresh then).</summary>
        public static RivalFile Load(Dictionary<string, string> data)
        {
            if (data == null || !data.TryGetValue(Key, out string text) || string.IsNullOrEmpty(text))
            {
                return null;
            }
            return SaveLines.Checked(data, Key, Read(text, out int version), version, Version);
        }

        public static void Save(Dictionary<string, string> data, RivalFile f)
        {
            if (data != null && f != null)
            {
                data[Key] = Write(f);
            }
        }

        public static string Write(RivalFile f)
        {
            var b = new StringBuilder(256 + f.Moves.Count * 96 + f.Counters.Count * 32);
            b.Append(Head).Append('|').Append(Version.ToString(Inv));
            Join(b, f.Seed, f.StartDay, f.SettledDay, f.NextMoveDay, f.NextId, f.Tier);
            Join(b, f.PlayerWorth, f.PlayerWeekAgo);
            Join(b, f.WeekDay, f.TopDay);
            for (int i = 0; i < f.Tycoons.Length; i++)
            {
                Tycoon t = f.Tycoons[i];
                b.Append("\nT|").Append(t.Index.ToString(Inv));
                Join(b, t.Worth, t.WeekAgo);
                Join(b, t.ActiveDay, t.DefeatedDay, t.QuietUntil, t.SlowUntil, t.BarredUntil, t.LastMoveDay, t.StakeDay, t.BidDay, t.Listed ? 1 : 0);
                b.Append('|');
                for (int k = 0; k < t.CounterDay.Length; k++)
                {
                    b.Append(k > 0 ? "," : string.Empty).Append(t.CounterDay[k].ToString(Inv));
                }
                Join(b, t.BreakUp);
                Join(b, t.BreakUpDay);
                Join(b, t.BoardSince, t.BoardDay, t.BoardRestUntil);
            }
            for (int i = 0; i < f.Moves.Count; i++)
            {
                RivalMove m = f.Moves[i];
                b.Append("\nM|").Append(m.Id.ToString(Inv));
                Join(b, m.Tycoon, (int)m.Kind, (int)m.State, m.Announced, m.Land, m.End);
                Join(b, m.Amount, m.Second);
                Join(b, m.Rented ? 1 : 0, m.Test ? 1 : 0);
                b.Append('|').Append(Clean(m.Place)).Append('|').Append(Clean(m.Name)).Append('|').Append(Clean(m.District)).Append('|').Append(Clean(m.Type)).Append('|').Append(Clean(m.Who));
            }
            for (int i = 0; i < f.Counters.Count; i++)
            {
                RivalCounterNote c = f.Counters[i];
                b.Append("\nC|").Append(c.Id.ToString(Inv));
                Join(b, c.Tycoon, (int)c.Kind, c.Day);
                Join(b, c.Cost);
                Join(b, c.Move);
            }
            for (int i = 0; i < f.Outlets.Count; i++)
            {
                WriteOutlet(b, f.Outlets[i]);
            }
            return b.ToString();
        }

        // O|move|tycoon|district|type|next hire|hires|let go|raises|renewals|holds|rent paid|wages paid|the lease (its fields joined by ',')|
        //   the crew (people split by '/', their fields by ',')|seat|let go ids
        private static void WriteOutlet(StringBuilder b, RivalOutlet o)
        {
            b.Append("\nO|").Append(o.Move.ToString(Inv));
            Join(b, o.Tycoon);
            b.Append('|').Append(Clean(o.District)).Append('|').Append(Clean(o.Type));
            Join(b, o.NextHire, o.Hires, o.LetGo, o.Raises, o.Renewals, o.Holds);
            Join(b, o.Rent, o.Wages);
            var lease = new StringBuilder(96);
            LeaseStore.Record(lease, o.Lease);
            b.Append('|').Append(lease.ToString().Replace('|', ','));
            b.Append('|');
            for (int i = 0; i < o.Crew.Count && i < RivalFirms.CrewMost; i++)
            {
                StaffFile s = o.Crew[i];
                b.Append(i > 0 ? "/" : string.Empty).Append(Clean(s.Id).Replace(',', ' ').Replace('/',
                    ' ')).Append(',').Append(s.Skill.ToString(Inv)).Append(',').Append(s.Base.ToString(Inv)).Append(',')
                    .Append(s.Raise.ToString(Inv)).Append(',').Append(s.Standing.ToString(Inv)).Append(',').Append(s.UnderDays.ToString(Inv)).Append(',').Append(s.AskDay.ToString(Inv)).Append(',')
                    .Append(s.AskTo.ToString(Inv)).Append(',').Append(s.AskRest.ToString(Inv)).Append(',').Append(s.LateDays.ToString(Inv));
            }
            b.Append('|').Append(Clean(o.Seat)).Append('|');
            for (int i = 0; i < o.Out.Count && i < RivalFirms.OutMost; i++)
            {
                b.Append(i > 0 ? "/" : string.Empty).Append(Clean(o.Out[i]).Replace('/', ' '));
            }
        }

        private static void Outlet(RivalFile f, string[] c)
        {
            if (c.Length < 15 || f.Outlets.Count >= RivalFirms.OutletsMost * f.Tycoons.Length)
            {
                return;
            }
            int tycoon = I(c, 2);
            LeaseFile lease = LeaseStore.Parse(c[13].Split(','));
            if (tycoon < 0 || tycoon >= f.Tycoons.Length || lease == null)
            {
                return;
            }
            var o = new RivalOutlet
            {
                Move = I(c, 1), Tycoon = tycoon, District = c[3], Type = c[4], Lease = lease, NextHire = Math.Max(1, I(c, 5)), Hires = I(c, 6), LetGo = I(c, 7), Raises = I(c, 8), Renewals = I(c, 9),
                Holds = I(c, 10), Rent = L(c, 11), Wages = L(c, 12), Seat = c.Length > 15 ? c[15] : string.Empty
            };
            if (c.Length > 16 && c[16].Length > 0)
            {
                foreach (string gone in c[16].Split('/'))
                {
                    if (gone.Length > 0 && o.Out.Count < RivalFirms.OutMost)
                    {
                        o.Out.Add(gone);
                    }
                }
            }
            lease.District = o.District;
            lease.Name = RivalFirms.Key(o);
            foreach (string person in c[14].Length == 0 ? new string[0] : c[14].Split('/'))
            {
                string[] p = person.Split(',');
                if (p.Length < 10 || o.Crew.Count >= RivalFirms.CrewMost)
                {
                    continue;
                }
                StaffFile s = StaffRules.Hire(p[0], 0);
                s.Place = RivalFirms.Key(o);
                s.Name = p[0];
                s.Skill = I(p, 1);
                s.Base = s.Wage = I(p, 2);
                s.Raise = I(p, 3);
                s.Standing = I(p, 4);
                s.UnderDays = I(p, 5);
                s.AskDay = I(p, 6);
                s.AskTo = I(p, 7);
                s.AskRest = I(p, 8);
                s.LateDays = I(p, 9);
                s.DayHours = RivalFirms.HoursADay * 100;   // (a seat's people have their own hours again on the next day's read)
                o.Crew.Add(s);
            }
            f.Outlets.Add(o);
        }

        /// <summary>A line into a file; null if it is not the rivals' or cannot be read. <paramref name="version"/> is the line's own.</summary>
        public static RivalFile Read(string text, out int version)
        {
            version = 0;
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            try
            {
                string[] lines = text.Split('\n');
                string[] h = lines[0].TrimEnd('\r').Split('|');
                if (h.Length < 12 || h[0] != Head || !int.TryParse(h[1], NumberStyles.Integer, Inv, out version) || version < 1)
                {
                    return null;
                }
                var f = new RivalFile
                {
                    Seed = I(h, 2), StartDay = I(h, 3), SettledDay = I(h, 4), NextMoveDay = I(h, 5), NextId = Math.Max(1, I(h, 6)),
                    Tier = RivalCatalogue.Clamp(I(h, 7), 0, RivalCatalogue.Tiers - 1),
                    PlayerWorth = L(h, 8), PlayerWeekAgo = L(h, 9), WeekDay = I(h, 10), TopDay = I(h, 11)
                };
                for (int i = 1; i < lines.Length; i++)
                {
                    string[] c = lines[i].TrimEnd('\r').Split('|');
                    switch (c[0])
                    {
                        case "T": Tycoon(f, c); break;
                        case "M": Move(f, c); break;
                        case "C": Counter(f, c); break;
                        case "O": Outlet(f, c); break;
                        // (a line of a later version's: left out)
                    }
                }
                return f;
            }
            catch (Exception e) when (e is FormatException || e is OverflowException || e is IndexOutOfRangeException)
            {
                return null;
            }
        }

        private static void Tycoon(RivalFile f, string[] c)
        {
            if (c.Length < 14)
            {
                return;
            }
            int index = I(c, 1);
            if (index < 0 || index >= f.Tycoons.Length)
            {
                return;   // (a tycoon of a later version's)
            }
            Tycoon t = f.Tycoons[index];
            t.Worth = Math.Max(0L, L(c, 2));
            t.WeekAgo = Math.Max(0L, L(c, 3));
            t.ActiveDay = I(c, 4);
            t.DefeatedDay = I(c, 5);
            t.QuietUntil = I(c, 6);
            t.SlowUntil = I(c, 7);
            t.BarredUntil = I(c, 8);
            t.LastMoveDay = I(c, 9);
            t.StakeDay = I(c, 10);
            t.BidDay = I(c, 11);
            t.Listed = I(c, 12) != 0;
            string[] days = c[13].Split(',');
            for (int k = 0; k < t.CounterDay.Length && k < days.Length; k++)
            {
                t.CounterDay[k] = int.Parse(days[k], NumberStyles.Integer, Inv);
            }
            if (c.Length > 15)
            {
                t.BreakUp = Math.Max(0L, L(c, 14));
                t.BreakUpDay = I(c, 15);
            }
            if (c.Length > 18)
            {
                t.BoardSince = I(c, 16);
                t.BoardDay = I(c, 17);
                t.BoardRestUntil = I(c, 18);
            }
        }

        private static void Move(RivalFile f, string[] c)
        {
            if (c.Length < 16)
            {
                return;
            }
            int kind = I(c, 3), state = I(c, 4), tycoon = I(c, 2);
            if (kind < 0 || kind >= (int)RivalMoveKind.Count || state < 0 || state >= (int)RivalMoveState.Count || tycoon < 0 || tycoon >= f.Tycoons.Length)
            {
                return;   // (a kind, a state or a tycoon this version does not know: dropped, never read as another)
            }
            if (f.Moves.Count >= RivalCatalogue.MovesKept * 2)
            {
                return;
            }
            f.Moves.Add(new RivalMove
            {
                Id = I(c, 1), Tycoon = tycoon, Kind = (RivalMoveKind)kind, State = (RivalMoveState)state,
                Announced = I(c, 5), Land = I(c, 6), End = I(c, 7), Amount = L(c, 8), Second = L(c, 9),
                Rented = I(c, 10) != 0, Test = I(c, 11) != 0, Place = c[12], Name = c[13], District = c[14], Type = c[15], Who = c.Length > 16 ? c[16] : string.Empty
            });
        }

        private static void Counter(RivalFile f, string[] c)
        {
            if (c.Length < 7)
            {
                return;
            }
            int kind = I(c, 3), tycoon = I(c, 2);
            if (kind < 0 || kind >= (int)RivalCounter.Count || tycoon < 0 || tycoon >= f.Tycoons.Length || f.Counters.Count >= RivalCatalogue.CountersKept)
            {
                return;
            }
            f.Counters.Add(new RivalCounterNote { Id = I(c, 1), Tycoon = tycoon, Kind = (RivalCounter)kind, Day = I(c, 4), Cost = L(c, 5), Move = I(c, 6) });
        }

        private static void Join(StringBuilder b, params int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                b.Append('|').Append(values[i].ToString(Inv));
            }
        }

        private static void Join(StringBuilder b, params long[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                b.Append('|').Append(values[i].ToString(Inv));
            }
        }

        private static int I(string[] c, int i) => int.Parse(c[i], NumberStyles.Integer, Inv);

        private static long L(string[] c, int i) => long.Parse(c[i], NumberStyles.Integer, Inv);

        /// <summary>A name or a place as a field: no divider and no line break in it.</summary>
        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }
            return s.IndexOf('|') < 0 && s.IndexOf('\n') < 0 && s.IndexOf('\r') < 0 ? s : s.Replace('|', '/').Replace('\n', ' ').Replace('\r', ' ');
        }
    }
}

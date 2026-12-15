using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// What cash on you keeps in a save: v=1^c=pocket|day|taken|seeded|told^m=day|kind|amount (up to twelve m records, newest last). New
    /// fields go at the end of c, and a field a line lacks reads as nothing, so a line of an earlier build loads. A line that cannot be
    /// read is kept as it was (Core/SaveLines). Whole money in invariant digits. Game-free. COST: nothing unless a save is loaded or written.
    /// </summary>
    public static class PocketStore
    {
        public const string Key = "reallife:pocket";
        public const int Version = 1;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Write(PocketState s)
        {
            var t = new StringBuilder(48 + s.Moves.Count * 24);
            t.Append("v=").Append(Version).Append("^c=").Append(s.Pocket.ToString(Inv)).Append('|').Append(s.Day.ToString(Inv)).Append('|').Append(s.Taken.ToString(Inv))
                .Append('|').Append(s.Seeded ? '1' : '0').Append('|').Append(s.Told ? '1' : '0');
            for (int i = 0; i < s.Moves.Count; i++)
            {
                PocketMove m = s.Moves[i];
                t.Append("^m=").Append(m.Day.ToString(Inv)).Append('|').Append(((int)m.Kind).ToString(Inv)).Append('|').Append(m.Amount.ToString(Inv));
            }
            return t.ToString();
        }

        /// <summary>Reads a line. Null if it is of another version or cannot be read; an empty line gives a new state (nothing seeded).</summary>
        public static PocketState Read(string text)
        {
            var s = new PocketState();
            if (string.IsNullOrEmpty(text))
            {
                return s;
            }
            string[] records = text.Split('^');
            if (records[0] != "v=" + Version)
            {
                return null;
            }
            for (int i = 1; i < records.Length; i++)
            {
                string r = records[i];
                if (r.Length < 2 || r[1] != '=')
                {
                    return null;
                }
                string[] p = r.Substring(2).Split('|');
                switch (r[0])
                {
                    case 'c':
                        if (!Long(p, 0, out s.Pocket, true) || !Int(p, 1, out s.Day) || !Long(p, 2, out s.Taken, false))
                        {
                            return null;
                        }
                        s.Seeded = Flag(p, 3);
                        s.Told = Flag(p, 4);
                        break;
                    case 'm':
                        if (p.Length < 3 || !int.TryParse(p[0], NumberStyles.Integer, Inv, out int day) || !int.TryParse(p[1], NumberStyles.Integer, Inv, out int kind)
                            || kind < 0 || kind > (int)PocketMoveKind.Card || !long.TryParse(p[2], NumberStyles.Integer, Inv, out long amount) || amount <= 0L)
                        {
                            return null;
                        }
                        s.Add(day, (PocketMoveKind)kind, amount);
                        break;
                    default:
                        break;   // a later version's kind of record
                }
            }
            return s;
        }

        // A field the line lacks reads as nothing; one that is there must be a number, and money is never below nothing.
        private static bool Long(string[] p, int at, out long value, bool required)
        {
            value = 0L;
            if (at >= p.Length)
            {
                return !required;
            }
            if (!long.TryParse(p[at], NumberStyles.Integer, Inv, out value) || value < 0L)
            {
                value = 0L;
                return false;
            }
            return true;
        }

        private static bool Int(string[] p, int at, out int value)
        {
            value = 0;
            return at >= p.Length || int.TryParse(p[at], NumberStyles.Integer, Inv, out value);
        }

        private static bool Flag(string[] p, int at) => at < p.Length && p[at] == "1";
    }
}

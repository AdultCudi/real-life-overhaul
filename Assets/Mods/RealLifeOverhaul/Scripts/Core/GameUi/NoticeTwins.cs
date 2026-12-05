using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// Which notices the game dropped for their duplicate id are worth a place in the notification list. The id also keeps a repeated refusal or reminder
    /// from popping up again while its toast is up, so a dropped notice is written only when its words (key and data) differ from every one already shown
    /// or kept under that id in the same game day, and at most <see cref="MostPerDay"/> a day for an id, so a repeat never floods the list or grows the save.
    /// Game-free. Cost: a hash over the words and a scan of at most 41 numbers, only for a notice with a duplicate id; nothing allocated once an id is known.
    /// </summary>
    public sealed class NoticeTwins
    {
        public const int MostPerDay = 40;      // dropped notices kept for one id in one game day
        public const int MostIds = 256;        // ids remembered at once; past it the table starts again

        private sealed class Day
        {
            public int Number = -1;
            public int Kept;                   // dropped notices written this day
            public readonly List<long> Seen = new List<long>(8);
        }

        private readonly Dictionary<string, Day> _ids = new Dictionary<string, Day>(16, StringComparer.Ordinal);

        /// <summary>The notices remembered stand down: a city loads or unloads.</summary>
        public void Clear() => _ids.Clear();

        /// <summary>The words of a notice as one number: the key and every pair of its data, whatever the order of the pairs. No allocation.</summary>
        public static long Hash(string key, Dictionary<string, string> data)
        {
            long h = Mix(1469598103934665603L, key);
            if (data != null)
            {
                long sum = 0;
                foreach (KeyValuePair<string, string> pair in data)
                {
                    sum += Mix(Mix(1099511628211L, pair.Key), pair.Value);
                }
                h = (h ^ sum) * 1099511628211L;
            }
            return h;
        }

        private static long Mix(long h, string text)
        {
            if (text != null)
            {
                for (int i = 0; i < text.Length; i++)
                {
                    h = (h ^ text[i]) * 1099511628211L;
                }
            }
            return (h ^ 0x9E37L) * 1099511628211L;
        }

        /// <summary>A notice the game kept (its toast is up, its words go in the list): remembered under its id for the day.</summary>
        public void Shown(string id, int day, long words)
        {
            Day d = Of(id, day);
            if (d.Seen.Count <= MostPerDay && !d.Seen.Contains(words))
            {
                d.Seen.Add(words);
            }
        }

        /// <summary>A notice the game dropped: true when its words are new for the id today and the day's few are not used up, which also remembers it.</summary>
        public bool Keep(string id, int day, long words)
        {
            Day d = Of(id, day);
            if (d.Kept >= MostPerDay || d.Seen.Contains(words))
            {
                return false;
            }
            d.Seen.Add(words);
            d.Kept++;
            return true;
        }

        /// <summary>A notice the game never writes (its sender kept it out of the list) and that has no duplicate id: true while the day's few for its key are not used up.</summary>
        public bool Allow(string id, int day)
        {
            Day d = Of(id, day);
            if (d.Kept >= MostPerDay)
            {
                return false;
            }
            d.Kept++;
            return true;
        }

        private Day Of(string id, int day)
        {
            if (!_ids.TryGetValue(id, out Day d))
            {
                if (_ids.Count >= MostIds)
                {
                    _ids.Clear();
                }
                d = new Day();
                _ids[id] = d;
            }
            if (d.Number != day)
            {
                d.Number = day;
                d.Kept = 0;
                d.Seen.Clear();
            }
            return d;
        }
    }
}

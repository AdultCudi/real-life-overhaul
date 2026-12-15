using System;

namespace RealLifeOverhaul.Family
{
    /// <summary>
    /// The rules of a day out with a child, pure: which kinds a child of an age may be offered, how much closer a day out brings them (a full gain once the
    /// gap since the last one is three days, a third before), the hours an armed outing may be done in, when a round of golf counts, and which landmark is
    /// the next to offer. Game-free (EconomyCheck, FamilyOutingChecks.cs). COST: a little arithmetic, when a menu or a notice is built and once a second
    /// while an outing is armed; nothing per frame.
    /// </summary>
    public static class OutingRules
    {
        public const string Golf = "out_golf";
        public const string Fish = "out_fish";
        public const string Sights = "out_sights";
        public const string Film = "out_film";
        public const string Treat = "out_treat";

        /// <summary>Every kind, in the order the offer shows them.</summary>
        public static readonly string[] Kinds = { Golf, Fish, Sights, Film, Treat };

        public const int AgeLeast = 3;                  // years: a child under three has the pushchair walk and nothing here
        public const int AgeMost = 17;                  // a child of eighteen is grown
        public const int GapDays = 3;                   // days since the last day out for the whole gain
        public const float GapShare = 3f;               // inside the gap the gain is a third of it, but never less than MinGain
        public const float MinGain = 1f;
        public const float GolfSeconds = 30f;           // a golf minigame seen under way this long (real seconds) counts
        public const float GolfMinutes = 30f;           // a pass the time seen under way this long (game minutes) counts
        public const float FilmMinutes = 45f;           // the least of a show the film's verdict is given for (Leisure's own number)
        public const float LandmarkNear = 120f;         // metres: a landmark nearer than this is not a day out
        public const int TreatPerHead = 14;             // at the start's prices; the child and the player
        public const int TreatHeads = 2;
        public const int TreatHours = 1;
        public const int LateNear = 19;                 // armed from this hour, a near kind waits for tomorrow
        public const int LateGolf = 16;                 // the same for golf
        public const int NearTo = 22;
        public const int GolfTo = 20;
        public const int MorningFrom = 9;

        private static readonly int[] Least = { 8, 6, 3, 4, 3 };
        private static readonly float[] Gain = { 7f, 6f, 4f, 5f, 4f };

        /// <summary>The kind's place in <see cref="Kinds"/>, or -1.</summary>
        public static int Index(string kind)
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                if (Kinds[i] == kind)
                {
                    return i;
                }
            }
            return -1;
        }

        public static bool Known(string kind) => Index(kind) >= 0;

        /// <summary>The youngest a child may be for the kind; 0 for a kind that is not one.</summary>
        public static int AgeFor(string kind)
        {
            int i = Index(kind);
            return i < 0 ? 0 : Least[i];
        }

        /// <summary>Whether a child of this age (years) may be offered the kind: from its age and under eighteen; never under three.</summary>
        public static bool Eligible(string kind, float age)
        {
            int i = Index(kind);
            return i >= 0 && age >= Least[i] && age < AgeMost + 1 && age >= AgeLeast;
        }

        /// <summary>Whether any kind may be offered a child of this age.</summary>
        public static bool AnyEligible(float age)
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                if (Eligible(Kinds[i], age))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The kind's whole gain of closeness, points of a hundred; a film that was great (2 stars) earns one more. Never above the party's 8, never under 4.</summary>
        public static float FullGain(string kind, int stars = 0)
        {
            int i = Index(kind);
            if (i < 0)
            {
                return 0f;
            }
            return kind == Film && stars >= 2 ? Gain[i] + 1f : Gain[i];
        }

        /// <summary>
        /// What a day out is worth today: the kind's whole gain with the Joy mood if the last day out with the child was <see cref="GapDays"/> or more days ago
        /// (or never: lastDay 0), else a third of it, at least <see cref="MinGain"/>, and no mood. This is what stops a cheap outing every day being farmed.
        /// </summary>
        public static float Worth(float full, int lastDay, int today, out bool mood)
        {
            int since = Since(lastDay, today);
            mood = since < 0 || since >= GapDays;   // never (or a day an edited save put in the future) is the whole gain
            return mood ? full : Math.Max(MinGain, full / GapShare);
        }

        /// <summary>Days since the last day out, or -1 for never (or a day in the future, which an edited save could hold).</summary>
        public static int Since(int lastDay, int today)
        {
            return lastDay <= 0 || lastDay > today ? -1 : today - lastDay;
        }

        /// <summary>
        /// The day and hours an outing armed at this hour may be done in. A near kind runs from now to 22:00 if armed before 19:00, else tomorrow 09:00 to 22:00;
        /// golf from now to 20:00 if armed before 16:00, else tomorrow 09:00 to 20:00. Always from &lt; to.
        /// </summary>
        public static void Window(string kind, int hour, out int dayOffset, out int from, out int to)
        {
            bool golf = kind == Golf;
            int late = golf ? LateGolf : LateNear;
            to = golf ? GolfTo : NearTo;
            hour = Math.Max(0, Math.Min(23, hour));
            if (hour < late)
            {
                dayOffset = 0;
                from = hour;
            }
            else
            {
                dayOffset = 1;
                from = MorningFrom;
            }
        }

        /// <summary>
        /// Whether a round of golf counts as played: a minigame is judged in real seconds under way, a pass the time in game minutes (the game runs it on its
        /// own clock), so a player who steps up, sees the aiming and leaves has not played.
        /// </summary>
        public static bool GolfCounts(float realSeconds, float gameMinutes, bool passTime)
        {
            return passTime ? gameMinutes >= GolfMinutes : realSeconds >= GolfSeconds;
        }

        /// <summary>The kind's bit in a child's record of the kinds done.</summary>
        public static int Bit(string kind)
        {
            int i = Index(kind);
            return i < 0 ? 0 : 1 << i;
        }

        /// <summary>True the first time a child does the kind (its bit not yet in the mask).</summary>
        public static bool First(int done, string kind)
        {
            int bit = Bit(kind);
            return bit != 0 && (done & bit) == 0;
        }

        /// <summary>The treat's bill at the start's price level, the child and the player: <paramref name="unit"/> is the price of one head.</summary>
        public static int TreatBill(int unit)
        {
            return Math.Max(0, unit) * TreatHeads;
        }

        /// <summary>
        /// The next landmark to offer: of those at least <see cref="LandmarkNear"/> metres away and not excluded, the nearest first, ties by id, and
        /// <paramref name="skip"/> cycles through them (so "Something else" shows the next nearest and then comes round). Returns an index into the arrays, or -1
        /// for none. The same arrays and skip always give the same landmark.
        /// </summary>
        public static int PickLandmark(string[] ids, float[] distances, string[] excluded, int skip)
        {
            if (ids == null || distances == null)
            {
                return -1;
            }
            int n = Math.Min(ids.Length, distances.Length);
            int count = 0;
            for (int i = 0; i < n; i++)
            {
                if (Candidate(ids, distances, excluded, i))
                {
                    count++;
                }
            }
            if (count == 0)
            {
                return -1;
            }
            int want = ((skip % count) + count) % count;   // the rank wanted among the candidates, nearest first
            for (int i = 0; i < n; i++)
            {
                if (!Candidate(ids, distances, excluded, i))
                {
                    continue;
                }
                int rank = 0;
                for (int k = 0; k < n; k++)
                {
                    if (k != i && Candidate(ids, distances, excluded, k) && Before(ids, distances, k, i))
                    {
                        rank++;
                    }
                }
                if (rank == want)
                {
                    return i;
                }
            }
            return -1;
        }

        private static bool Candidate(string[] ids, float[] distances, string[] excluded, int i)
        {
            if (string.IsNullOrEmpty(ids[i]) || float.IsNaN(distances[i]) || distances[i] < LandmarkNear)
            {
                return false;
            }
            for (int k = 0; excluded != null && k < excluded.Length; k++)
            {
                if (excluded[k] == ids[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static bool Before(string[] ids, float[] distances, int a, int b)
        {
            return distances[a] < distances[b] || (distances[a] == distances[b] && (string.CompareOrdinal(ids[a], ids[b]) < 0 || (ids[a] == ids[b] && a < b)));
        }
    }
}

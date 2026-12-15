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

        // The office day (a desk session of the owner's, Wiring.FamilyVisitLinks): who comes, what the three ways to spend it are worth and how long they take.
        public const string OfficeId = "family_visit";   // the session kind's id, saved in every record of it: never renamed
        public const int OfficeAgeLeast = 5;            // years: a child this old and under eighteen comes to the office
        public const int OfficeBase = 15;               // game minutes of arriving and leaving, before the way chosen
        public const int OfficeRound = 0, OfficeLunch = 1, OfficeDesk = 2;   // the choices of the one step, in the panel's order
        public const int LunchPerHead = 14;             // at the start's prices; each child and the player
        public const int NudgeCloseness = 55;           // a child closer than this to the player may be the one who asks
        public const int NudgeAfter = 8;                // days since their last day out before they ask
        public const int NudgeEvery = 7;                // days between two asks, whichever child
        public const int OfficeBit = 1 << 5;            // the office day's bit in a child's record of the kinds done (the five kinds of Kinds have bits 0 to 4)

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

        /// <summary>Whether a day out's window is open now: its day, from its first hour up to (not including) its last. A day out planned in the evening for tomorrow is not done tonight.</summary>
        public static bool InWindow(int day, int fromHour, int toHour, int today, int hour)
        {
            return day == today && hour >= fromHour && hour < toHour;
        }

        /// <summary>
        /// Whether the children are with the other parent on a day: after a divorce with custody agreed (1 alternate weekends, 2 every weekend), on a weekend day, and on the
        /// alternate weekends of the one they have. Days count from 1 and a week is seven.
        /// </summary>
        public static bool WithOtherParent(bool divorced, int custody, bool weekend, int day)
        {
            return divorced && custody > 0 && weekend && (custody >= 2 || ((day - 1) / 7) % 2 == 0);
        }

        /// <summary>
        /// Whether a day out armed today cannot be done because of the other parent: today is theirs, or the window opens tomorrow (<paramref name="dayOffset"/> 1, see
        /// <see cref="Window"/>) and tomorrow is. <paramref name="away"/> says for a day whether the children are away.
        /// </summary>
        public static bool WindowAway(Func<int, bool> away, int today, int dayOffset)
        {
            return away(today) || (dayOffset > 0 && away(today + dayOffset));
        }

        /// <summary>
        /// Whether a round of golf counts as played: a minigame is judged in real seconds under way, a pass the time in game minutes (the game runs it on its
        /// own clock), so a player who steps up, sees the aiming and leaves has not played.
        /// </summary>
        public static bool GolfCounts(float realSeconds, float gameMinutes, bool passTime)
        {
            return passTime ? gameMinutes >= GolfMinutes : realSeconds >= GolfSeconds;
        }

        private static readonly float[] OfficeGains = { 6f, 8f, 4f };
        private static readonly int[] OfficeExtra = { 30, 60, 15 };

        /// <summary>Whether a child of this age (years) comes to the office: five and over, and under eighteen.</summary>
        public static bool OfficeEligible(float age)
        {
            return age >= OfficeAgeLeast && age < AgeMost + 1;
        }

        /// <summary>The whole gain of closeness of a way to spend the office day (0 show them round, 1 lunch, 2 their own seat); a choice out of range reads as the first.</summary>
        public static float OfficeGain(int choice)
        {
            return OfficeGains[OfficeChoice(choice)];
        }

        /// <summary>The game minutes the way adds to <see cref="OfficeBase"/>: the session's choice.</summary>
        public static int OfficeExtraMinutes(int choice)
        {
            return OfficeExtra[OfficeChoice(choice)];
        }

        /// <summary>The game minutes the whole office day takes with this way.</summary>
        public static int OfficeMinutes(int choice)
        {
            return OfficeBase + OfficeExtraMinutes(choice);
        }

        private static int OfficeChoice(int choice)
        {
            return choice >= 0 && choice < OfficeGains.Length ? choice : 0;
        }

        /// <summary>The lunch's bill: <paramref name="unit"/> the price of one head at today's prices, for every child who comes and the player.</summary>
        public static int LunchBill(int unit, int children)
        {
            return Math.Max(0, unit) * (Math.Max(0, children) + 1);
        }

        /// <summary>
        /// Whether a child asks for a day out today: three or over and under eighteen, not as close as <see cref="NudgeCloseness"/>, no day out with them for
        /// <see cref="NudgeAfter"/> days (or ever), and nobody asked for <see cref="NudgeEvery"/> days (or ever). Days since: -1 for never.
        /// </summary>
        public static bool Nudge(float closeness, int sinceOuting, int sinceNudge, float age)
        {
            return age >= AgeLeast && age < AgeMost + 1 && closeness < NudgeCloseness && (sinceOuting < 0 || sinceOuting >= NudgeAfter)
                && (sinceNudge < 0 || sinceNudge >= NudgeEvery);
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

using System;

namespace RealLifeOverhaul
{
    /// <summary>How long it is since the player last saw somebody, in the steps a greeting can tell apart (SocialDateRules.GreetSpanOf).</summary>
    public enum GreetSpan { Same, Days, Week, Long }

    /// <summary>
    /// The rules of keeping a date that need no game: which greetings fit the time since the two last met, who is late when
    /// the other is not there, the pace a walking companion keeps and which places a walk starts at. No allocation; all of
    /// it runs once per event or every 0.4 s of a walk.
    /// </summary>
    public static class SocialDateRules
    {
        public const int GreetDays = 1;          // days since they last met from which a line may speak of "today" or of missing them
        public const int GreetWeekDays = 5;      // ...from which "I've so much to tell you"
        public const int GreetLongDays = 10;     // ...from which "it's been too long"
        public const float KeptWaitingMinutes = 8f;   // game minutes the player stood at the place before the other was there: they say so
        public const float CatchUpGap = 3f;      // metres behind the player from which a companion hurries a little
        public const float FarGap = 7f;          // ...and from which they go at the fastest pace the game has
        public const float CatchUpFactor = 1.25f;   // of the player's pace, while hurrying a little
        public const float SightSlack = 40f;     // metres beyond a sight's own radius at which a place still counts as at it

        /// <summary>The span a greeting is chosen for, from the game day of the last outing and of first meeting (0 when none is known: nothing is then claimed).</summary>
        public static GreetSpan GreetSpanOf(int today, int lastOutingDay, int metDay)
        {
            return SpanOfApart(ApartDays(today, 0, lastOutingDay, metDay));
        }

        /// <summary>
        /// Whole game days since the player last had any contact with somebody: the latest of the last word of any kind (a call, a text answered,
        /// an outing, a drop by, help given: SocialLife.Contacted keeps it), the last outing and the day they met. 0 when none of them is known, or
        /// the last was today: then nothing about time apart is claimed. It has to be read BEFORE this contact is noted, or it is always 0.
        /// </summary>
        public static int ApartDays(int today, int lastContactDay, int lastOutingDay, int metDay)
        {
            int last = Math.Max(lastContactDay, Math.Max(lastOutingDay, metDay));
            return last > 0 ? Math.Max(0, today - last) : 0;
        }

        /// <summary>The span for a count of days apart.</summary>
        public static GreetSpan SpanOfApart(int apart)
        {
            return apart >= GreetLongDays ? GreetSpan.Long : apart >= GreetWeekDays ? GreetSpan.Week : apart >= GreetDays ? GreetSpan.Days : GreetSpan.Same;
        }

        /// <summary>
        /// Whether a line written by the model speaks of a long time since the two last met ("it's been too long", "don't be a stranger", "haven't
        /// heard from you in ages"). Such a line is kept for a gap of a week or more (<see cref="GreetWeekDays"/>): the model is never told the days.
        /// </summary>
        public static bool SpeaksOfTimeApart(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            for (int i = 0; i < TimeApart.Length; i++)
            {
                if (text.IndexOf(TimeApart[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Whether words written by the model fit a gap of this many days: ones of a long time apart do not for a gap of under a week
        /// (<see cref="GreetWeekDays"/>), the model never being told the days. Used on a call's reply to what the player typed.
        /// </summary>
        public static bool WordsFit(int apartDays, string text) => apartDays >= GreetWeekDays || !SpeaksOfTimeApart(text);

        private static readonly string[] TimeApart =
        {
            "too long", "so long", "been a while", "been ages", "in ages", "for ages", "in forever", "for forever", "long time", "been so long", "a while since",
            "stranger", "haven't seen you", "haven't heard from you", "haven't talked", "haven't spoken", "lost touch"
        };

        /// <summary>The fewest days apart a span stands for.</summary>
        public static int SpanDays(GreetSpan span)
        {
            return span == GreetSpan.Long ? GreetLongDays : span == GreetSpan.Week ? GreetWeekDays : span == GreetSpan.Days ? GreetDays : 0;
        }

        /// <summary>
        /// Game minutes the player is late by: from the agreed time to the minute they were at the place (<paramref name="playerAt"/>, negative
        /// when never noted), never to the minute the other turned up or the hello was said. Negative is early.
        /// </summary>
        public static float LateBy(float now, float agreed, float playerAt)
        {
            return (playerAt >= 0f ? playerAt : now) - agreed;
        }

        /// <summary>
        /// Whether the player is to be counted as having stood the other up when the window for it has passed: unless they were at the
        /// place within it and the other never turned up (<paramref name="partnerAt"/> negative), when it was the other who did not come.
        /// </summary>
        public static bool StoodUpByPlayer(float agreed, float playerAt, float partnerAt)
        {
            bool came = playerAt >= 0f && playerAt <= agreed + SocialRules.StoodUpMinutes;
            return !(came && partnerAt < 0f);
        }

        /// <summary>Whether the other came well after the player was at the place (both game minutes, negative when not noted).</summary>
        public static bool KeptWaiting(float playerAt, float partnerAt)
        {
            return playerAt >= 0f && partnerAt >= 0f && partnerAt - playerAt > KeptWaitingMinutes;
        }

        /// <summary>
        /// The speed a walking companion is sent at, m/s: the player's own, kept between the game's walk and run (its
        /// GlobalReferences figures), a little more while behind and the fastest when far behind. <paramref name="usual"/> is
        /// the game's jog, what the player walks at unless they run, taken when the player's speed is not known.
        /// </summary>
        public static float PartnerPace(float player, float gap, float slowest, float usual, float fastest)
        {
            float pace = player > 0.01f ? Math.Min(fastest, Math.Max(slowest, player)) : Math.Min(fastest, Math.Max(slowest, usual));
            if (gap >= FarGap)
            {
                return fastest;
            }
            return gap > CatchUpGap ? Math.Min(fastest, pace * CatchUpFactor) : pace;
        }

        /// <summary>A sight a walk may be set at: any but the hospital.</summary>
        public static bool PleasantSight(string id)
        {
            return !string.IsNullOrEmpty(id) && id != "hospital";
        }

        /// <summary>Whether a point is at a sight: on the flat within its radius and <see cref="SightSlack"/>.</summary>
        public static bool NearSight(float dx, float dz, float radius)
        {
            float reach = radius + SightSlack;
            return dx * dx + dz * dz <= reach * reach;
        }
    }
}

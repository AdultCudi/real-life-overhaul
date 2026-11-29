using System;
using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The two ways a feature's list of records follows a business to another building, named by the feature's own typed <c>Moved</c> method for each
    /// list it keeps. A record that is the business's own
    /// (one a place, or one a place and a kind) is given the new place unless a record of the same kind already stands there: that is the record of a business of the player's that was replaced at the
    /// new building (or of one long gone), it stays as it stands, nothing is removed, and the feature's own rule for a business that is gone deals
    /// with the moved business's record left behind. A record of
    /// history (a log, a past event) is given the new place and nothing is removed. Both are idempotent: a second call for the same move finds nothing at the old place. Game-free.
    /// </summary>
    public static class MoveRecords
    {
        /// <summary>
        /// The records at <paramref name="from"/> go to <paramref name="to"/>, one a place (and kind, by <paramref name="kind"/>, null for one a place); one whose place and kind already stand at
        /// <paramref name="to"/> is left where it is. Returns the records given the new place.
        /// </summary>
        public static int Own<T>(IList<T> list, Func<T, string> place, Func<T, string, T> with, string from, string to, Func<T, string> kind = null)
        {
            if (list == null || string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to)
            {
                return 0;
            }
            int n = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (place(list[i]) != from)
                {
                    continue;
                }
                string k = kind != null ? kind(list[i]) : null;
                bool there = false;
                for (int j = 0; j < list.Count && !there; j++)
                {
                    there = j != i && place(list[j]) == to && (kind == null || kind(list[j]) == k);
                }
                if (!there)
                {
                    list[i] = with(list[i], to);
                    n++;
                }
            }
            return n;
        }

        /// <summary>Records of history at <paramref name="from"/> are given <paramref name="to"/>; none is removed. Returns how many.</summary>
        public static int History<T>(IList<T> list, Func<T, string> place, Func<T, string, T> with, string from, string to)
        {
            if (list == null || string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to)
            {
                return 0;
            }
            int n = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (place(list[i]) == from)
                {
                    list[i] = with(list[i], to);
                    n++;
                }
            }
            return n;
        }
    }
}

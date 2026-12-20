using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>Share options one of the player's firms gave a professional: the place its cap table stands under, and how many shares.</summary>
    public sealed class OptionLine
    {
        public string Place = string.Empty;
        public int Shares;
    }

    /// <summary>
    /// The staff's share options, each with the cap table they are of. Somebody who moves to another of the player's firms keeps what the first gave them: its sale pays them wherever they work by
    /// then, and a sale of the second pays them nothing for it. <see cref="Profile.Options"/> is the sum of a professional's lines, the number an older version reads. Game-free; walked on a
    /// grant, a sale, a merger and a move of a firm, never per frame.
    /// </summary>
    public static class StaffOptions
    {
        /// <summary>The shares a professional holds of the cap table at a place.</summary>
        public static int Of(Profile p, string place)
        {
            OptionLine line = Line(p, place);
            return line != null ? line.Shares : 0;
        }

        /// <summary>Shares of the cap table at a place given to a professional.</summary>
        public static void Give(Profile p, string place, long shares)
        {
            if (p == null || shares <= 0L)
            {
                return;
            }
            OptionLine line = Line(p, place);
            if (line == null)
            {
                line = new OptionLine { Place = place ?? string.Empty };
                (p.Held ?? (p.Held = new List<OptionLine>(1))).Add(line);
            }
            line.Shares = (int)Math.Min(int.MaxValue, line.Shares + shares);
            Sum(p);
        }

        /// <summary>The cap table at a place is gone, sold, wound down or replaced: what the staff held of it was paid with it or is worth nothing, wherever they work now.</summary>
        public static void End(List<Profile> people, string place)
        {
            for (int i = 0; people != null && i < people.Count; i++)
            {
                OptionLine line = Line(people[i], place);
                if (line != null)
                {
                    people[i].Held.Remove(line);
                    Sum(people[i]);
                }
            }
        }

        /// <summary>
        /// The cap table at a place goes on under another: its business moved, or it was merged into the one there, at the exchange every share of it was given (<paramref name="ratio"/>). What was
        /// something stays something, so it keeps them at the firm as before.
        /// </summary>
        public static void Follow(List<Profile> people, string from, string to, decimal ratio = 1m)
        {
            for (int i = 0; people != null && from != to && i < people.Count; i++)
            {
                OptionLine line = Line(people[i], from);
                if (line != null)
                {
                    people[i].Held.Remove(line);
                    Give(people[i], to, Math.Max(1L, CapMerge.Swap(line.Shares, ratio)));
                }
            }
        }

        /// <summary>
        /// A file from before the options were kept by their firm: what the professional holds is of the cap table given, the one of the firm they work at, as it was counted until then. With no
        /// place (that firm never gave any) the shares are of a firm nobody can name any more: they keep the person, and no sale pays them.
        /// </summary>
        public static void Note(Profile p, string place)
        {
            if (p != null && p.Options > 0 && p.Held == null)
            {
                p.Held = new List<OptionLine>(1) { new OptionLine { Place = place ?? string.Empty, Shares = p.Options } };
            }
        }

        private static OptionLine Line(Profile p, string place)
        {
            for (int i = 0; p != null && p.Held != null && i < p.Held.Count; i++)
            {
                if (p.Held[i].Place == (place ?? string.Empty))
                {
                    return p.Held[i];
                }
            }
            return null;
        }

        /// <summary>The number an older version reads: what the professional holds in all.</summary>
        public static void Sum(Profile p)
        {
            long sum = 0L;
            for (int i = 0; p.Held != null && i < p.Held.Count; i++)
            {
                sum += p.Held[i].Shares;
            }
            p.Options = (int)Math.Min(int.MaxValue, sum);
        }
    }
}

using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Who a rota places where by skill, and which stations a plan fills, game-free (EconomyCheck compiles it). The game's own auto fill places each person by
    /// their main skill only (SchedulePartitioner: WorkStationInfo.skillsRequired.Contains(EmployeeInstance.GetPrimarySkill())), while its schedule lets the
    /// player put anybody at a station of any skill they have, and a shop assistant is hired with cleaning as a second skill (SkillData.secondarySkill). So the
    /// planner counts a second skill (<see cref="RotaProblem.Side"/>) only for hours nobody can cover by a main one (RotaSolver's side stage), and a plan may
    /// forbid it (<see cref="RotaPlanFile.MainSkill"/>). A plan may also fill only some kinds of station (<see cref="RotaPlanFile.Fills"/>, the rota's groups by
    /// their key): the shifts at the rest stay as they are, and whoever works there is busy then (<see cref="RotaProblem.Keep"/>, <see cref="RotaProblem.Held"/>).
    /// Cost: a pass over stations and people, once a rota is read; nothing per frame.
    /// </summary>
    public static class RotaPickRules
    {
        public const int KindsMost = 16;    // kinds of station a plan names; a business has fewer groups than that
        public const int KeyMost = 64;      // characters of a kind's key (the game's item names and the planner's own keys are far shorter)

        /// <summary>
        /// A plan's kinds put right: no empty key, none too long or holding a separator of the save line, none twice, at most <see cref="KindsMost"/>,
        /// in ordinal order so that the same choice always writes the same line.
        /// </summary>
        public static void Tidy(List<string> kinds)
        {
            for (int i = kinds.Count - 1; i >= 0; i--)
            {
                string k = kinds[i];
                if (string.IsNullOrEmpty(k) || k.Length > KeyMost || k.IndexOfAny(Separators) >= 0 || kinds.IndexOf(k) != i)
                {
                    kinds.RemoveAt(i);
                }
            }
            kinds.Sort(string.CompareOrdinal);
            if (kinds.Count > KindsMost)
            {
                kinds.RemoveRange(KindsMost, kinds.Count - KindsMost);
            }
        }

        private static readonly char[] Separators = { '^', '|', ';', ',', '/' };

        /// <summary>
        /// Whether a plan fills a kind of station at a business whose kinds are <paramref name="present"/>: every kind where the plan names none, or names
        /// none that is there (a kind sold since is no reason to fill nothing).
        /// </summary>
        public static bool Fills(RotaPlanFile plan, string kind, List<string> present)
        {
            return !Picks(plan, present) || plan.Fills.IndexOf(kind) >= 0;
        }

        /// <summary>Whether a plan names kinds of station of which at least one is there: then it fills only those.</summary>
        public static bool Picks(RotaPlanFile plan, List<string> present)
        {
            if (plan == null || plan.Fills.Count == 0)
            {
                return false;
            }
            for (int i = 0; i < present.Count; i++)
            {
                if (plan.Fills.IndexOf(present[i]) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// A kind switched on or off for a plan at a business whose kinds are <paramref name="present"/>. False, and nothing changed, where that would leave
        /// no kind there to fill. Once every kind there is filled again the plan names none, so a kind added later is filled too.
        /// </summary>
        public static bool Switch(RotaPlanFile plan, List<string> present, string kind, bool on)
        {
            if (plan == null || present.IndexOf(kind) < 0)
            {
                return false;
            }
            int filled = 0;
            bool all = true;
            for (int i = 0; i < present.Count; i++)
            {
                bool fills = present[i] == kind ? on : Fills(plan, present[i], present);
                filled += fills ? 1 : 0;
                all &= fills;
            }
            if (filled == 0)
            {
                return false;
            }
            if (all)
            {
                plan.Fills.Clear();
                return true;
            }
            var chosen = new List<string>(filled);
            for (int i = 0; i < present.Count; i++)
            {
                if (present[i] == kind ? on : Fills(plan, present[i], present))
                {
                    chosen.Add(present[i]);
                }
            }
            plan.Fills.Clear();
            plan.Fills.AddRange(chosen);
            Tidy(plan.Fills);
            return true;
        }

        /// <summary>
        /// The stations a plan keeps as they are, into <paramref name="keep"/>: those of a kind it does not fill. A station's kind is its group's key,
        /// <paramref name="present"/>[<paramref name="groupOf"/>[station]]; with no plan every station is filled.
        /// </summary>
        public static void Keep(RotaPlanFile plan, List<string> present, List<int> groupOf, int stations, bool[] keep)
        {
            bool picks = Picks(plan, present);
            for (int s = 0; s < stations; s++)
            {
                int g = s < groupOf.Count ? groupOf[s] : -1;
                keep[s] = picks && g >= 0 && g < present.Count && plan.Fills.IndexOf(present[g]) < 0;
            }
        }

        /// <summary>
        /// A plan's choices put on a problem read (after the skills, before anybody is placed): nobody stands at a kept station, and with
        /// <see cref="RotaPlanFile.MainSkill"/> nobody stands anywhere by a second skill only.
        /// </summary>
        public static void Put(RotaProblem problem, RotaPlanFile plan)
        {
            int stations = problem.Stations;
            bool main = plan != null && plan.MainSkill;
            for (int w = 0; w < problem.Workers; w++)
            {
                for (int s = 0; s < stations; s++)
                {
                    int i = w * stations + s;
                    if (problem.Keep[s] || (main && problem.Side[i] != 0))
                    {
                        problem.Can[i] = 0;
                        problem.Side[i] = 0;
                    }
                }
            }
        }

        /// <summary>Whether a station is somebody's by a second skill only: they have a skill it takes, and their main skill is not one of those.</summary>
        public static bool Side(string main, string[] suitable)
        {
            return suitable == null || main == null || Array.IndexOf(suitable, main) < 0;
        }

        /// <summary>The station somebody is counted at for the advice: the first they can stand at by their main skill, else by any; -1 for none.</summary>
        public static int Home(RotaProblem problem, int worker)
        {
            int any = -1;
            for (int s = 0; s < problem.Stations; s++)
            {
                if (problem.Main(worker, s))
                {
                    return s;
                }
                if (any < 0 && problem.Can[worker * problem.Stations + s] != 0)
                {
                    any = s;
                }
            }
            return any;
        }
    }
}

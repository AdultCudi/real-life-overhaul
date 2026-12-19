using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Careers
{
    /// <summary>How an office matter was settled. Saved as a number: new ones go at the end.</summary>
    public enum MatterAnswer
    {
        First = 0,    // the first answer, given by the player
        Second = 1,   // the second answer, given by the player
        Lapsed = 2    // no answer in time: it went the second way
    }

    /// <summary>One office matter settled, as the job's list of the last few keeps it. Game-free.</summary>
    public sealed class MatterOutcome
    {
        public int Matter;      // its place in <see cref="LifeRules.Matters"/>
        public int Answer;      // <see cref="MatterAnswer"/>
        public int Day;         // the day it was settled
        public int Favour;      // what it really did to standing with colleagues (after the limits)
        public int Burnout;     // what it really did to burnout, thousandths

        public bool First => Answer == (int)MatterAnswer.First;
    }

    /// <summary>What an answer does to the player, in the numbers the review reads.</summary>
    public struct MatterEffect
    {
        public int Favour;      // standing with colleagues, which the next review counts point for point
        public int Burnout;     // thousandths of burnout
        public bool BossSways;  // the boss's manner changes the favour (the first answer of a matter that counts it)
    }

    /// <summary>
    /// The telling of an office matter, the same for every profession: what happened in full, what each answer may bring and cost in plain words (made from the very numbers the
    /// answer applies, so the words cannot part from the rules), what came of it, and the list of the last few the job keeps. Game-free; the words are asked of a function, so
    /// the game answers from its texts and the offline check from the English file, every career and every matter through the same code. Cost: a few strings, on a page open or an answer.
    /// </summary>
    public static class MatterRules
    {
        public const int RecentMost = 5;        // matters kept in the job's list
        public const int NoticeMost = 240;      // characters a notice may have

        /// <summary>A function that fills a text: its key and its {word}, value pairs.</summary>
        public delegate string Say(string key, params string[] pairs);

        /// <summary>What the first or second answer of a matter does for a boss of this manner.</summary>
        public static MatterEffect EffectOf(Matter m, bool first, BossKind boss)
        {
            return new MatterEffect
            {
                Favour = LifeRules.FavourOf(m, first, boss),
                Burnout = first ? m.BurnoutA : 0,
                BossSways = first && m.BossMatters
            };
        }

        /// <summary>What the answer really did once the limits on favour and burnout are applied: the change from <paramref name="favour"/> and <paramref name="burnout"/>.</summary>
        public static MatterOutcome Settle(int matter, MatterAnswer answer, int day, Matter m, BossKind boss, int favour, int burnout, out int newFavour, out int newBurnout)
        {
            MatterEffect e = EffectOf(m, answer == MatterAnswer.First, boss);
            newFavour = TalentCatalogue.Clamp(favour + e.Favour, -LifeRules.FavourMost, LifeRules.FavourMost);
            newBurnout = Math.Min(1000, burnout + e.Burnout);
            return new MatterOutcome { Matter = matter, Answer = (int)answer, Day = day, Favour = newFavour - favour, Burnout = newBurnout - burnout };
        }

        /// <summary>Adds an outcome as the newest, the oldest going when the list is over <see cref="RecentMost"/>.</summary>
        public static void Keep(List<MatterOutcome> list, MatterOutcome o)
        {
            list.Add(o);
            while (list.Count > RecentMost)
            {
                list.RemoveAt(0);
            }
        }

        // ---------------------------------------------------------------- the save

        /// <summary>The list as one field of the job's record: "matter:answer:day:favour:burnout" for each, a comma between. Never holds a bar, a semicolon or a tilde.</summary>
        public static string Encode(List<MatterOutcome> list)
        {
            var t = new StringBuilder(list.Count * 16);
            for (int i = 0; i < list.Count; i++)
            {
                MatterOutcome o = list[i];
                t.Append(i > 0 ? "," : string.Empty).Append(o.Matter.ToString(CultureInfo.InvariantCulture)).Append(':').Append(o.Answer.ToString(CultureInfo.InvariantCulture)).Append(':')
                    .Append(o.Day.ToString(CultureInfo.InvariantCulture)).Append(':').Append(o.Favour.ToString(CultureInfo.InvariantCulture)).Append(':')
                    .Append(o.Burnout.ToString(CultureInfo.InvariantCulture));
            }
            return t.ToString();
        }

        /// <summary>Reads a field written by <see cref="Encode"/>;
        /// a field that is empty, absent or damaged gives the entries that could be read, a matter the catalogue no longer has left out.</summary>
        public static void Decode(string text, List<MatterOutcome> into)
        {
            into.Clear();
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            string[] entries = text.Split(',');
            for (int i = 0; i < entries.Length && into.Count < RecentMost; i++)
            {
                string[] f = entries[i].Split(':');
                int matter, answer, day, favour, burnout;
                if (f.Length < 5 || !int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out matter)
                    || !int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out answer)
                    || !int.TryParse(f[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out day)
                    || !int.TryParse(f[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out favour)
                    || !int.TryParse(f[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out burnout)
                    || matter < 0 || matter >= LifeRules.Matters.Length || answer < 0 || answer > (int)MatterAnswer.Lapsed)
                {
                    continue;
                }
                into.Add(new MatterOutcome { Matter = matter, Answer = answer, Day = day, Favour = favour, Burnout = burnout });
            }
        }

        // ---------------------------------------------------------------- the words

        /// <summary>The key of a matter's full telling.</summary>
        public static string StoryKey(Matter m) => "reallife_life_matter_" + m.Key + "_story";

        /// <summary>The key of what came of an answer (the second for a lapse).</summary>
        public static string ResultKey(Matter m, bool first) => "reallife_life_matter_" + m.Key + (first ? "_a_result" : "_b_result");

        /// <summary>The key of the answer's own label.</summary>
        public static string LabelKey(Matter m, bool first) => "reallife_life_matter_" + m.Key + (first ? "_a" : "_b");

        /// <summary>
        /// What an answer may bring and cost, in plain words, one sentence for each thing it does: standing with colleagues (which the next review counts), burnout, and the boss's manner
        /// where it counts. These are the answer's real numbers for the player's boss.
        /// </summary>
        public static void Lines(Matter m, bool first, BossKind boss, Say say, List<string> into)
        {
            MatterEffect e = EffectOf(m, first, boss);
            into.Add(e.Favour > 0 ? say("reallife_life_effect_up", "n", e.Favour.ToString(CultureInfo.InvariantCulture))
                : e.Favour < 0 ? say("reallife_life_effect_down", "n", (-e.Favour).ToString(CultureInfo.InvariantCulture)) : say("reallife_life_effect_none"));
            if (e.Burnout > 0)
            {
                into.Add(say("reallife_life_effect_burnout", "n", Percent(e.Burnout)));
            }
            if (e.BossSways)
            {
                into.Add(say("reallife_life_effect_boss", "boss", say("reallife_life_boss_" + boss.ToString().ToLowerInvariant())));
            }
        }

        /// <summary>An answer's consequences as one text.</summary>
        public static string Brings(Matter m, bool first, BossKind boss, Say say)
        {
            var lines = new List<string>(3);
            Lines(m, first, boss, say, lines);
            return string.Join(" ", lines.ToArray());
        }

        /// <summary>What really came of a settled matter, as the notice and the list tell it: a lapse says so first, then the result of the way it went, then what it did to the numbers.</summary>
        public static string Told(MatterOutcome o, Say say)
        {
            Matter m = LifeRules.Matters[o.Matter];
            bool first = o.First;
            string text = say(ResultKey(m, first));
            if (o.Answer == (int)MatterAnswer.Lapsed)
            {
                text = say("reallife_life_matter_lapsed") + " " + text;
            }
            return text;
        }

        /// <summary>The key of a matter's short title, over its telling.</summary>
        public static string TitleKey(Matter m) => "reallife_life_matter_" + m.Key + "_title";

        /// <summary>The way a settled matter went, for the list: the answer's own label, or that there was no answer in time and what that came to.</summary>
        public static string ChoiceOf(MatterOutcome o, Say say)
        {
            Matter m = LifeRules.Matters[o.Matter];
            string label = say(LabelKey(m, o.First));
            return o.Answer == (int)MatterAnswer.Lapsed ? say("reallife_life_matter_lapsed_choice", "choice", label) : label;
        }

        /// <summary>What came of a settled matter for the list: the result, then the changes it made.</summary>
        public static string Result(MatterOutcome o, Say say) => Told(o, say) + " " + Changes(o, say);

        /// <summary>The notice after a matter is settled: what came of it, then the real changes.</summary>
        public static string Notice(MatterOutcome o, BossKind boss, string employer, Say say)
        {
            string effect = Changes(o, say);
            return say("reallife_life_matter_done", "employer", employer, "result", Told(o, say), "effect", effect);
        }

        /// <summary>The changes an outcome really made, in one sentence or two.</summary>
        public static string Changes(MatterOutcome o, Say say)
        {
            string favour = o.Favour > 0 ? say("reallife_life_change_up", "n", o.Favour.ToString(CultureInfo.InvariantCulture))
                : o.Favour < 0 ? say("reallife_life_change_down", "n", (-o.Favour).ToString(CultureInfo.InvariantCulture)) : say("reallife_life_change_none");
            return o.Burnout > 0 ? favour + " " + say("reallife_life_change_burnout", "n", Percent(o.Burnout)) : favour;
        }

        /// <summary>The notice when a matter comes up: what happened, and that it waits in My job for so many days.</summary>
        public static string Raised(Matter m, string employer, Say say)
        {
            return say("reallife_life_matter_notice", "what", say("reallife_life_matter_" + m.Key, "employer", employer), "days", LifeRules.MatterDays.ToString(CultureInfo.InvariantCulture));
        }

        // thousandths as the page says them ("12%")
        private static string Percent(int thousandths) => (thousandths / 10f).ToString("0", CultureInfo.InvariantCulture) + "%";
    }
}

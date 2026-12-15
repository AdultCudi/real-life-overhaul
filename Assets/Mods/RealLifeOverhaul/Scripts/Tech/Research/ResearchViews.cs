using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the labs tell the player, as lines of data (a text's key with its names and values written, <see cref="ViewLine"/>) that both interfaces and the notices write the same
    /// way: the figures a technology moves, level by level. The words are the mod's texts, asked through <see cref="IStudioFormat"/> so this stays game-free and the checks can read it.
    /// COST: a few lines made when a notice is told or a page is written, never per frame.
    /// </summary>
    public static partial class ResearchViews
    {
        public const string EffectKey = "reallife_research_effect";   // "{name} {amount}": one figure and what it moves by

        /// <summary>A change in thousandths as a signed per cent with one decimal, "+3.0%" or "-2.5%": the same on every machine.</summary>
        public static string Signed(int thousandths)
        {
            int tenths = Math.Abs(thousandths);
            return (thousandths > 0 ? "+" : thousandths < 0 ? "-" : string.Empty) + (tenths / 10).ToString(System.Globalization.CultureInfo.InvariantCulture) + "."
                   + (tenths % 10).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>True for a channel counted in points of craft (a studio's three crafts), not in thousandths.</summary>
        public static bool InPoints(ResearchChannel channel) =>
            channel == ResearchChannel.CraftEng || channel == ResearchChannel.CraftDesign || channel == ResearchChannel.CraftProduct;

        /// <summary>A change in points of craft, given in thousandths, with its sign and one decimal: "+0.4" or "-1.0".</summary>
        public static string SignedPoints(int thousandths)
        {
            int tenths = Math.Abs(thousandths) / 100;
            return (thousandths > 0 ? "+" : thousandths < 0 ? "-" : string.Empty) + (tenths / 10).ToString(System.Globalization.CultureInfo.InvariantCulture) + "."
                   + (tenths % 10).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The figures a technology moves going from one level to another (0 for a first look at what a level gives): one line each in the node's order, a gain written good and a cost
        /// warned, as a lower hosting bill is a gain and more support questions a cost. A change of nothing is no line.
        /// </summary>
        public static List<ViewLine> Effects(ResearchNode node, int from, int to, IStudioFormat fmt)
        {
            var lines = new List<ViewLine>(4);
            for (int k = 0; node != null && k < node.Effects.Length; k++)
            {
                NodeEffect x = node.Effects[k];
                int change = x.At(to) - x.At(from);
                if (change != 0)
                {
                    lines.Add(Line(x.Channel, change, fmt));
                }
            }
            return lines;
        }

        /// <summary>What a tree's generation gives, in lines: more feature points and more appeal.</summary>
        public static List<ViewLine> Generation(IStudioFormat fmt)
        {
            var lines = new List<ViewLine>(2);
            lines.Add(Line(ResearchChannel.Pace, ResearchCatalogue.GenerationPace, fmt));
            lines.Add(Line(ResearchChannel.Appeal, ResearchCatalogue.GenerationAppeal, fmt));
            return lines;
        }

        /// <summary>One figure's line: its plain name and the change. Good when the change is a gain for the player, warned when it is a cost.</summary>
        public static ViewLine Line(ResearchChannel channel, int change, IStudioFormat fmt)
        {
            bool gain = (long)change * ResearchCatalogue.ChannelValue[(int)channel] > 0;
            return new ViewLine
            {
                Key = EffectKey, Tone = gain ? ViewTone.Good : ViewTone.Warn,
                Pairs = new[] { "name", fmt.Text(ResearchCatalogue.ChannelKeys[(int)channel]), "amount", InPoints(channel) ? SignedPoints(change) : Signed(change) }
            };
        }
    }
}

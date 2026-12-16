using System;
using System.Collections.Generic;
using System.Globalization;
using Helpers;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Uptown
{
    /// <summary>
    /// "Uptown: building heights" (Options, Test tools; a player, 23 Nov 2026: "a high-rise might stand right next to several low-rise buildings"): every building
    /// and filler on the street's front, read as the load laid them, counted by the tier of its block (HeightCensus): how many, the tallest against the tier's
    /// height, how many are above it, and how many stand beside one more than 2.5 times as tall or short. One "Uptown check (heights)" line. A building finished
    /// before the zones keeps the look it was finished with, so the test is lenient about a few. COST: nothing per frame; one pass over the pieces when pressed.
    /// </summary>
    public sealed partial class LifeDirector
    {
        private const int MostBeyondPercent = 5;   // % of the pieces that may stand taller than twice their block's cap: where no design is lower, and the looks finished before the zones

        /// <summary>The heights test: the line, a notice of how it stands, PASS when the pieces keep to their blocks' zones.</summary>
        public static void TestHeights()
        {
            try
            {
                if (Refused(true))
                {
                    return;
                }
                var c = CultureInfo.InvariantCulture;
                if (!Settings.UptownHeights)
                {
                    Logger?.Info("Uptown check (heights): the option \"Uptown building heights\" is off, so no block keeps to a height: PASS.");
                    Notifications.Show(NotificationType.Info, LifeText.HeightsOff, new Dictionary<string, string>(), 16f);
                    return;
                }
                var pieces = new List<LookPiece>(Standing.Count + 400);
                var roots = new List<Transform>(Standing.Count + 400);
                LifeGame.BuildingsInto(Standing, pieces, roots);
                LifeGame.FillersInto(pieces, roots);
                var counted = new List<HeightPiece>(pieces.Count);
                for (int i = 0; i < pieces.Count; i++)
                {
                    if (pieces[i].Design != null && !pieces[i].Back)
                    {
                        counted.Add(HeightCensus.Of(pieces[i].Ground, HeightRules.Of(pieces[i].Design)));
                    }
                }
                HeightReport r = HeightCensus.Count(counted, HeightCensus.JumpFactor);
                int total = 0, over = 0, beyond = 0;
                for (int t = 0; t < HeightRules.Tiers; t++)
                {
                    total += r.Count[t];
                    over += r.Over[t];
                    beyond += r.Beyond[t];
                }
                Vector3 at = PlayerHelper.PlayerController != null ? PlayerHelper.GetCityPosition() : Vector3.zero;
                string why = total == 0 ? "no building stands" : beyond * 100 > total * MostBeyondPercent
                    ? beyond + " of " + total + " stand taller than twice their block's height" : null;
                string line = "Uptown check (heights): " + r.Describe() + "; " + beyond + " taller than twice their cap; the player at (" + at.x.ToString("F0", c) + ", " + at.z.ToString("F0", c)
                              + ") is in block " + HeightRules.BlockAt(at.x, at.z).ToString(c) + ": " + (why == null ? "PASS" : "FAIL (" + why + ")");
                if (why == null)
                {
                    Logger?.Info(line);
                }
                else
                {
                    Logger?.Warn(line);
                }
                Notifications.Show(why == null ? NotificationType.Info : NotificationType.Warning, why == null ? LifeText.HeightsDone : LifeText.HeightsWrong, new Dictionary<string, string>
                {
                    { "buildings", total.ToString(c) }, { "over", over.ToString(c) }, { "beyond", beyond.ToString(c) }, { "jumps", r.Jumps.ToString(c) }
                }, 16f);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }
    }
}

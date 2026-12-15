using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Helpers;
using RealLifeOverhaul.Uptown;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Amenities
{
    /// <summary>
    /// "Uptown: frame cost of its parks and courts" (Options > Tests): the frame measured for four seconds with the pieces standing and four seconds with
    /// them put out of the picture all together, near a plot so that some are in view, against +0.5 ms (<see cref="AmenityRules.MostAddedMs"/>). One
    /// "Uptown check (amenities frame cost)" line. The pieces are shown again however the test ends. COST: nothing per frame; the sampler's window while it runs.
    /// </summary>
    public sealed partial class AmenityDirector
    {
        private const string CostName = "Uptown: frame cost of its parks and courts";
        private const float Settle = 1f;   // s after the pieces are shown or put out before the frame is measured

        private PerfSampler _sampler;
        private bool _costing;

        /// <summary>The cost test: refused away from the plots and while it runs; else measured and said in one line and one notice.</summary>
        public static void TestCost()
        {
            try
            {
                if (Instance == null || !ModState.Loaded || PlayerHelper.PlayerController == null)
                {
                    TestRefusals.Tell(Logger, CostName, TestRefusal.NotLoaded);
                    return;
                }
                if (!Settings.UptownAmenities)
                {
                    TestRefusals.Tell(Logger, CostName, TestRefusal.FeatureOff);
                    return;
                }
                Vector3 at = PlayerHelper.GetCityPosition();
                float near = AmenityRules.NearestPlot(at.x, at.z);
                if (AmenityGame.Standing <= 0 || near > AmenityRules.CostNear)
                {
                    string why = AmenityGame.Standing <= 0 ? "no piece stands" : "the nearest plot is " + near.ToString("F0", CultureInfo.InvariantCulture) + " m away";
                    TestRefusals.Tell(Logger, CostName, TestRefusal.NothingFits, 0, why);
                    return;
                }
                if (Instance._costing)
                {
                    TestRefusals.Tell(Logger, CostName, TestRefusal.ScreenBusy);
                    return;
                }
                Instance.StartCoroutine(Guard.Routine(Instance.Cost(near)));
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private IEnumerator Cost(float near)
        {
            _costing = true;
            try
            {
                _sampler = _sampler != null ? _sampler : gameObject.AddComponent<PerfSampler>();
                AmenityGame.Show(true);
                yield return Wait(Settle);
                _sampler.Open();
                yield return Wait(AmenityRules.CostWindow);
                PerfWindow with = _sampler.Close();
                AmenityGame.Show(false);
                yield return Wait(Settle);
                _sampler.Open();
                yield return Wait(AmenityRules.CostWindow);
                PerfWindow without = _sampler.Close();
                AmenityGame.Show(true);
                var c = CultureInfo.InvariantCulture;
                float added = with.AverageMs - without.AverageMs;
                bool pass = AmenityRules.CostPasses(with.AverageMs, without.AverageMs);
                string line = "Uptown check (amenities frame cost): " + AmenityGame.Standing + " pieces standing, the nearest plot " + near.ToString("F0", c) + " m away: the frame took "
                              + with.AverageMs.ToString("F2", c) + " ms with them against " + without.AverageMs.ToString("F2", c) + " ms without (" + with.Frames + " and " + without.Frames
                              + " frames), " + added.ToString("+0.00;-0.00", c) + " ms (wanted under +" + AmenityRules.MostAddedMs.ToString("F1", c) + " ms): " + (pass ? "PASS" : "FAIL");
                if (pass)
                {
                    Logger?.Info(line);
                }
                else
                {
                    Logger?.Warn(line);
                }
                Notifications.Show(pass ? NotificationType.Info : NotificationType.Warning, AmenityText.CostDone, new Dictionary<string, string>(1) { { "ms", added.ToString("0.00", c) } }, 16f);
            }
            finally
            {
                AmenityGame.Show(true);
                if (_sampler != null && _sampler.IsOpen)
                {
                    _sampler.Close();
                }
                _costing = false;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until)
            {
                yield return null;
            }
        }
    }
}

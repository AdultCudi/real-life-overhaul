using System;
using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul.Uptown;
using UI.Notification;

namespace RealLifeOverhaul.Amenities
{
    /// <summary>
    /// "Uptown: parks and courts" under Options > Tests: reads what stands against the plan and against the claims, changes nothing, and writes one
    /// "Uptown check (amenities)" line with Developer diagnostics on. It passes when every piece planned was laid with the game's own, none was left
    /// out for want of a piece the game lacks, and no piece stands over land somebody has. On a press, never a frame.
    /// </summary>
    public sealed partial class AmenityDirector
    {
        private const string TestName = "Uptown: parks and courts";

        /// <summary>The test: one line, one notice of how it stands.</summary>
        public static void TestAmenities()
        {
            try
            {
                if (Instance == null || !ModState.Loaded)
                {
                    TestRefusals.Tell(Logger, TestName, TestRefusal.NotLoaded);
                    return;
                }
                if (!Settings.UptownAmenities)
                {
                    TestRefusals.Tell(Logger, TestName, TestRefusal.FeatureOff);
                    return;
                }
                if (!UptownLots.Ready)
                {
                    TestRefusals.TellKey(Logger, TestName, GroundText.NotLaid, UptownLots.Why);
                    return;
                }
                Instance.Read();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private void Read()
        {
            var c = CultureInfo.InvariantCulture;
            ReadClaims();
            int walled = AmenityGame.WallingIn(_claimed), planned = AmenityRules.PieceCount();
            bool whole = AmenityGame.Missing == null && AmenityGame.PlotsLeft == 0 && AmenityGame.Laid == AmenityGame.Planned && AmenityGame.Planned == planned;
            bool pass = whole && walled == 0 && AmenityGame.Laid > 0;
            if (Verbose)
            {
                string line = "Uptown check (amenities): " + AmenityGame.PlotsLaid + " of " + AmenityRules.Plots.Count + " plots laid (" + AmenityRules.CountOf(AmenityKind.Square) + " squares, "
                              + AmenityRules.CountOf(AmenityKind.Pocket) + " pocket greens, " + AmenityRules.CountOf(AmenityKind.Court) + " courts, " + AmenityRules.CountOf(AmenityKind.Playground)
                              + " playgrounds), " + AmenityGame.Laid + " of " + planned + " pieces laid and " + AmenityGame.Standing + " standing (" + AmenityGame.Removed + " gave way), "
                              + AmenityGame.Paved.ToString("F0", c) + " square metres of paving; trees " + AmenityGame.Count(AmenityPieceKind.Tree)
                              + ", benches " + AmenityGame.Count(AmenityPieceKind.Bench)
                              + ", hoops " + AmenityGame.Count(AmenityPieceKind.Hoop) + ", fence modules " + AmenityGame.Count(AmenityPieceKind.Fence) + ", climbing frames "
                              + AmenityGame.Count(AmenityPieceKind.Climb) + "; the game's pieces " + (AmenityGame.FoundWords ?? "none") + "; " + walled + " standing over land somebody has: "
                              + (pass ? "PASS" : "FAIL") + ".";
                if (pass)
                {
                    Logger?.Info(line);
                }
                else
                {
                    Logger?.Warn(line);
                }
            }
            Notifications.Show(pass ? NotificationType.Info : NotificationType.Warning, pass ? AmenityText.TestDone : AmenityText.TestWrong, new Dictionary<string, string>(8)
            {
                { "standing", AmenityGame.Standing.ToString(c) }, { "laid", AmenityGame.Laid.ToString(c) }, { "plots", AmenityGame.PlotsLaid.ToString(c) },
                { "gone", AmenityGame.Removed.ToString(c) }, { "walled", walled.ToString(c) }, { "missing", Math.Max(0, planned - AmenityGame.Laid).ToString(c) }
            }, 16f);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Helpers;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Signals
{
    // Options > Tests: the nearest junction's lights changed at once, and what the signals near the player show against the
    // lamps they go by. Each tells the player in one notice and the log in full. On a press only.
    public static partial class PedSignals
    {
        private const string TestName = "Pedestrian signals";
        private const float TestWithin = 60f;   // metres
        private const int MostRoadsSaid = 16;

        /// <summary>
        /// The lights of the nearest junction with a lit figure move on: the road whose turn is next has the green now. The
        /// junction goes on by itself from there; one of three roads or more has to, before it can be moved on again. Refused in
        /// a Going Public session, whose lights are the other players' too.
        /// </summary>
        public static void TestChange()
        {
            try
            {
                if (GoingPublic.InSession)
                {
                    TestRefusals.TellKey(Logger, TestName, "reallife_signals_notice_session");
                    return;
                }
                if (Refused(TestRefusals.Street()))
                {
                    return;
                }
                SignalRoad near = Nearest();
                if (near == null)
                {
                    TestRefusals.TellKey(Logger, TestName, "reallife_signals_notice_none", "no figure within " + TestWithin + " m at a junction whose lights can be moved on");
                    return;
                }
                if (!PedSignalRules.MayMoveAgain(near.Roads, near.Told, near.MoveFrom))
                {
                    TestRefusals.TellKey(Logger, TestName, "reallife_signals_notice_again",
                        near.Junction + " has " + near.Roads + " roads and has not gone on by itself since the last press: another now would leave two of them green");
                    return;
                }
                int now = PedSignalRules.NoRoad;
                for (int i = 0; i < Roads.Count && now == PedSignalRules.NoRoad; i++)
                {
                    if (Roads[i].Place == near.Place && Roads[i].Red != null && !Roads[i].Red.activeSelf)
                    {
                        now = Roads[i].Number;   // green or amber: its cars' red is out
                    }
                }
                int next = PedSignalRules.NextRoad(now, near.Roads);
                PedSignalGame.Favour(near, next);

                int men = 0, hands = 0, agree = 0;
                for (int i = 0; i < Roads.Count; i++)
                {
                    SignalRoad road = Roads[i];
                    if (road.Place != near.Place)
                    {
                        continue;
                    }
                    road.MoveFrom = road.Told + PedSignalRules.OwnChanges;   // the move itself has been told by now
                    for (int f = 0; f < road.Renderers.Count; f++)
                    {
                        men += road.Walk ? 1 : 0;
                        hands += road.Walk ? 0 : 1;
                        agree += PedSignalGame.Agrees(road, f) ? 1 : 0;
                    }
                }
                Logger?.Info("Signals check (the test's change at " + near.Junction + ": the green from road " + (now + 1) + " to road " + (next + 1) + " of " + near.Roads + "): "
                             + men + " figures show the green man, " + hands + " the red hand, " + agree + " of " + (men + hands) + " as their lamp is: "
                             + (agree == men + hands ? "PASS." : "FAIL (a figure that shows another light than its lamp)."));
                var data = new Dictionary<string, string>(2)
                {
                    { "walk", men.ToString(CultureInfo.InvariantCulture) },
                    { "wait", hands.ToString(CultureInfo.InvariantCulture) }
                };
                Notifications.Show(NotificationType.Info, "reallife_signals_notice_change", data, 8f);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>What every figure near the player shows against the lamp it goes by, and how many of the city's are drawn at this moment.</summary>
        public static void TestNear()
        {
            try
            {
                TestRefusal why = TestRefusals.Street();
                if (Refused(why == TestRefusal.TrafficOff ? TestRefusal.None : why))   // a look only: a guest's lights are the host's, and its figures follow them
                {
                    return;
                }
                Vector3 player = PlayerHelper.GetPosition();
                int near = 0, agree = 0, all = 0, drawn = 0, said = 0;
                var lines = new StringBuilder(512);
                for (int i = 0; i < Roads.Count; i++)
                {
                    SignalRoad road = Roads[i];
                    int here = 0;
                    float nearest = float.MaxValue;
                    for (int f = 0; f < road.Renderers.Count; f++)
                    {
                        if (road.Renderers[f] == null)
                        {
                            continue;
                        }
                        all++;
                        drawn += road.Renderers[f].isVisible ? 1 : 0;
                        float metres = Vector3.Distance(player, road.Renderers[f].transform.position);
                        if (metres <= TestWithin)
                        {
                            here++;
                            nearest = Mathf.Min(nearest, metres);
                            agree += PedSignalGame.Agrees(road, f) ? 1 : 0;
                        }
                    }
                    near += here;
                    if (here > 0 && said++ < MostRoadsSaid)
                    {
                        lines.Append("\n  ").Append(road.Junction).Append(", road ").Append(road.Number + 1).Append(" of ").Append(road.Roads).Append(": its cars' red is ")
                             .Append(road.Red != null && road.Red.activeSelf ? "lit" : "out").Append(", ").Append(here).Append(" figure(s) with the ")
                             .Append(road.Walk ? "green man" : "red hand").Append(", the nearest ").Append(nearest.ToString("F0", CultureInfo.InvariantCulture)).Append(" m away");
                    }
                }
                if (near == 0)
                {
                    TestRefusals.TellKey(Logger, TestName, "reallife_signals_notice_none", "none of the city's " + all + " figures within " + TestWithin + " m");
                    return;
                }
                Logger?.Info("Signals check (near the player: " + near + " figures within " + TestWithin + " m; " + drawn + " of the city's " + all + " are drawn at this moment): "
                             + agree + " show the light of their lamp: " + (agree == near ? "PASS." : "FAIL (a figure that shows another light than its lamp).") + lines);
                var data = new Dictionary<string, string>(2)
                {
                    { "count", near.ToString(CultureInfo.InvariantCulture) },
                    { "agree", agree.ToString(CultureInfo.InvariantCulture) }
                };
                Notifications.Show(NotificationType.Info, "reallife_signals_notice_near", data, 8f);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        // Says why a test cannot start, if it cannot: the street's own reasons, then the signals'.
        private static bool Refused(TestRefusal why)
        {
            if (why == TestRefusal.None && (!Settings.CrossingSignals || SignalGuard.Off || GameContract.CrossingSignals.Off))
            {
                why = TestRefusal.FeatureOff;
            }
            if (why != TestRefusal.None)
            {
                TestRefusals.Tell(Logger, TestName, why);
                return true;
            }
            if (!_standing)
            {
                TestRefusals.TellKey(Logger, TestName, "reallife_signals_notice_none", "no figure is up in this city: " + _work + (_waits ? ", waiting for the next door" : string.Empty));
                return true;
            }
            return false;
        }

        // The road of the nearest figure within reach, at a junction whose lights the test may change: every one with a figure, in the game's own city.
        private static SignalRoad Nearest()
        {
            Vector3 player = PlayerHelper.GetPosition();
            SignalRoad best = null;
            float nearest = TestWithin;
            for (int i = 0; i < Roads.Count; i++)
            {
                SignalRoad road = Roads[i];
                if (!PedSignalRules.MayChange(road.Roads, NameShared(road)))
                {
                    continue;
                }
                for (int f = 0; f < road.Renderers.Count; f++)
                {
                    float metres = road.Renderers[f] != null ? Vector3.Distance(player, road.Renderers[f].transform.position) : float.MaxValue;
                    if (metres < nearest)
                    {
                        nearest = metres;
                        best = road;
                    }
                }
            }
            return best;
        }

        // True if another junction has the same name.
        private static bool NameShared(SignalRoad road)
        {
            for (int i = 0; i < Roads.Count; i++)
            {
                if (Roads[i].Place != road.Place && string.Equals(Roads[i].Junction, road.Junction, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
    }
}

using System;
using BAModAPI;
using Helpers;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Officers on the beat: now and then a pair walks a stretch of pavement near the player, appearing and leaving out of
    /// view. They follow Police, "Police on the streets" and "How often officers patrol" alone (0 is no foot patrols near the
    /// player, and a patrol under way is sent off the moment either slider is set to 0); the people option, which is for the characters at
    /// scenes, is never asked (People/PatrolOptionRules). Cost: one time comparison a frame while idle; a patrol is moved twice a second.
    /// </summary>
    public class BeatPatrol : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("people", "BeatPatrol", typeof(BeatPatrol));

        private const float CheckInterval = 8f;      // seconds
        private const float TickInterval = 0.5f;     // seconds
        private const float MinDistance = 35f;       // metres from the player a beat starts, at least...
        private const float MaxDistance = 70f;       // ...and at most
        private const float LostDistance = 150f;     // metres: the player has left them far behind
        private const float PartnerChance = 0.85f;
        private const int MaxStops = 4;

        private enum Step { None, Walking, Pausing, Leaving }

        public static IModLogger Logger;
        public static BeatPatrol Instance { get; private set; }

        private readonly ActorRole _lead = new ActorRole();
        private readonly ActorRole _partner = new ActorRole();
        private readonly Vector3[] _beat = new Vector3[MaxStops];

        private Step _step = Step.None;
        private int _stops;
        private int _next;
        private float _stepEnd;
        private float _until;
        private float _nextCheck;
        private float _nextTick;

        private void Awake()
        {
            Instance = this;
            _nextCheck = Time.time + CheckInterval;
        }

        /// <summary>True while an officer of the beat is within <paramref name="metres"/> of a place, and so hears what is said there.</summary>
        public bool OfficerWithin(Vector3 place, float metres)
        {
            float most = metres * metres;
            return (_lead.Present && (_lead.Position - place).sqrMagnitude < most) || (_partner.Present && (_partner.Position - place).sqrMagnitude < most);
        }

        private void OnDestroy()
        {
            End();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // The first start's self-check line for the patrol switch an older version had (Settings.MovePatrol): once, on the first look.
        private static void ReportOlderSwitch()
        {
            string note = Settings.PatrolMoveNote;
            if (note != null)
            {
                Settings.PatrolMoveNote = null;
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Patrol option check (the older switch taken): " + note);
                }
            }
        }

        private static readonly int HotUpdate = HotSpots.Slot("People: BeatPatrol.Update");
        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;   // its feature was switched off after its faults
                return;
            }
            try
            {
                OnUpdate();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnUpdate()
        {
            float now = Time.time;
            if (_step == Step.None)
            {
                if (now < _nextCheck)
                {
                    return;
                }
                _nextCheck = now + CheckInterval;
                try
                {
                    ReportOlderSwitch();
                    // At the default settings a new patrol starts about half a minute after the last one ended.
                    if (PatrolOptionRules.FootPatrolsWanted(Settings.Police, Settings.PatrolFrequency, Settings.PolicePresence) && ModState.Loaded
                        && TrafficTools.Ready && LifeEvents.IsSafeForEvent()
                        && Random.value < PatrolOptionRules.StartChance(Settings.PatrolFrequency, Settings.PolicePresence))
                    {
                        TryStart(now);
                    }
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                    End();
                    if (Guard.StandsDown(e, "officers walking a beat"))
                    {
                        enabled = false;   // a game that lacks what a patrol names would fail at every look
                    }
                }
                return;
            }

            if (now < _nextTick)
            {
                return;
            }
            _nextTick = now + TickInterval;
            try
            {
                Tick(now);
            }
            catch (Exception e)
            {
                // End leaves no patrol behind, so a fault cannot repeat.
                Logger?.Error(e);
                End();
                if (Guard.StandsDown(e, "officers walking a beat"))
                {
                    enabled = false;
                }
            }
        }

        private void TryStart(float now)
        {
            ActorPool pool = ActorPool.Instance;
            PlayerController player = PlayerHelper.PlayerController;
            if (pool == null || player == null)
            {
                return;
            }
            Vector3 origin = player.transform.position;
            if (!StreetSpots.PavementAround(origin, MinDistance, MaxDistance, true, out Vector3 start))
            {
                return;
            }

            _stops = 0;
            Vector3 from = start;
            for (int i = 0; i < MaxStops; i++)
            {
                if (!StreetSpots.PavementAround(from, 14f, 28f, false, out Vector3 stop))
                {
                    break;
                }
                _beat[_stops++] = stop;
                from = stop;
            }
            if (_stops < 2 || !_lead.EnterPresence(start, ActorLook.Officer, 3f, onRoad: false))
            {
                End();
                _nextCheck = now + CheckInterval;
                return;
            }
            if (Random.value < PartnerChance)
            {
                _partner.EnterPresence(start + Vector3.right * 1.2f, ActorLook.Officer, 2f, onRoad: false);
            }

            _next = 0;
            _until = now + Random.Range(120f, 240f);
            _nextTick = now + TickInterval;
            WalkOn(now);
            Logger?.Info($"Patrol: {(_partner.Present ? "two officers" : "one officer")} on the beat, {Vector3.Distance(origin, start):F0} m away, {_stops} stops.");
        }

        private void Tick(float now)
        {
            _lead.Tick(now);
            _partner.Tick(now);

            PlayerController player = PlayerHelper.PlayerController;
            if (!TrafficTools.Ready || player == null || (!_lead.Present && !_partner.Present))
            {
                End();   // the street was unloaded, or they have gone
                return;
            }
            Vector3 origin = player.transform.position;
            if (_step != Step.Leaving)
            {
                if ((_lead.Position - origin).sqrMagnitude > LostDistance * LostDistance)
                {
                    End();
                    return;
                }
                if (now >= _until || !PatrolOptionRules.FootPatrolStays(Settings.Police, Settings.PatrolFrequency, Settings.PolicePresence))
                {
                    Dismiss(now, origin, 25f);
                    return;
                }
            }

            switch (_step)
            {
                case Step.Walking:
                    if (_lead.Settled || !_lead.Present || now >= _stepEnd)
                    {
                        _step = Step.Pausing;
                        _stepEnd = now + Random.Range(2f, 6f);
                    }
                    break;

                case Step.Pausing:
                    if (now >= _stepEnd)
                    {
                        WalkOn(now);
                    }
                    break;

                case Step.Leaving:
                    if (now >= _stepEnd)
                    {
                        End();
                    }
                    break;
            }
        }

        private void WalkOn(float now)
        {
            Vector3 stop = _beat[_next];
            Vector3 after = _beat[(_next + 1) % _stops];
            _next = (_next + 1) % _stops;
            _lead.Go(stop, Pace.Walk, after, 45f);
            _partner.Go(stop + Vector3.right * 1.1f, Pace.Walk, after, 45f);
            _step = Step.Walking;
            _stepEnd = now + 46f;
        }

        // They walk off away from the player and are gone on arrival, out of view, or when time is up.
        private void Dismiss(float now, Vector3 player, float within)
        {
            _lead.WalkAwayFrom(player, Pace.Walk, 30f, within);
            _partner.WalkAwayFrom(player, Pace.Walk, 30f, within);
            _step = Step.Leaving;
            _stepEnd = now + within + 1f;
        }

        // The patrol is marked over first, so no failure here can make it run again.
        private void End()
        {
            _step = Step.None;
            _nextCheck = Time.time + CheckInterval;
            try
            {
                _lead.Exit();
                _partner.Exit();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }
    }
}

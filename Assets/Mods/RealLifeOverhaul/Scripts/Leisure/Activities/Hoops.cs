using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul.Leisure
{
    /// <summary>
    /// Shoot hoops at a court's hoop: ten free throws from wherever the player stands in front of it (HoopsRules for the rules). Stop the marker on
    /// the meter, the player throws with the mod's throw_ball clip, the basketball is in the right hand until the release and then flies to the rim
    /// and falls, in or out. The player picks the range by where they stand: farther is harder and worth more. The best score is kept; a game
    /// gives a mood and costs a little energy. Without the clip, the ball prop or a standing hoop nothing starts. COST: per frame, only while it is
    /// played, a few vector operations and no allocation; the step times are compared in Frame and the slow steps in the director's tick.
    /// </summary>
    public sealed class Hoops : LeisureActivity
    {
        private enum Step { Ready, Wind, Flight, Fall, Pause, Over }

        private const string BallProp = "basketball";
        private const string ThrowClip = "throw_ball";
        private const float BallRadius = 0.12f;          // m: a size 7 ball
        private const float SetSeconds = 0.5f;           // s of the clip in which the ball goes from the hip to the palm at the chest
        private const float CarryIn = 0.10f;             // m: the ball carried at the hip lies this far inside the right wrist (towards the body)
        private const float CarryForward = 0.05f;        // m: ... and this far in front of it
        private const float CarryUp = -0.02f;            // m: ... and this high
        private const float PalmUp = 0.13f;              // m: held for the throw, the ball sits this far above the hand
        private const float PalmForward = 0.04f;         // m: ... and this far in front of it
        private const float Gravity = 9.8f;
        private const float PauseSeconds = 1.5f;         // s between a throw's end and the next marker
        private const float RimSide = 0.22f;             // m: a missed throw hits the rim's edge this far to a side
        private const float ShortOfRim = 0.9f;           // m: an air ball falls this far in front of the rim, towards the player

        // Whole keys, never built by joining: the lines of a throw's outcome and the result card's bands.
        private static readonly string[] Swish =
        {
            "reallife_leisure_hoops_swish_1", "reallife_leisure_hoops_swish_2", "reallife_leisure_hoops_swish_3", "reallife_leisure_hoops_swish_4"
        };

        private static readonly string[] Rattle =
        {
            "reallife_leisure_hoops_rattle_1", "reallife_leisure_hoops_rattle_2", "reallife_leisure_hoops_rattle_3", "reallife_leisure_hoops_rattle_4"
        };

        private static readonly string[] OffRim =
        {
            "reallife_leisure_hoops_rim_1", "reallife_leisure_hoops_rim_2", "reallife_leisure_hoops_rim_3", "reallife_leisure_hoops_rim_4"
        };

        private static readonly string[] Air =
        {
            "reallife_leisure_hoops_air_1", "reallife_leisure_hoops_air_2", "reallife_leisure_hoops_air_3", "reallife_leisure_hoops_air_4"
        };

        private static readonly string[][] Bands =
        {
            new[] { "reallife_leisure_hoops_result_0_a", "reallife_leisure_hoops_result_0_b" },
            new[] { "reallife_leisure_hoops_result_1_a", "reallife_leisure_hoops_result_1_b" },
            new[] { "reallife_leisure_hoops_result_2_a", "reallife_leisure_hoops_result_2_b" },
            new[] { "reallife_leisure_hoops_result_3_a", "reallife_leisure_hoops_result_3_b" },
            new[] { "reallife_leisure_hoops_result_4_a", "reallife_leisure_hoops_result_4_b" }
        };

        private readonly List<CourtHoop> _near = new List<CourtHoop>(4);
        private CourtHoop _hoop;
        private float _metres;          // flat metres from the player to the rim
        private int _points;            // what a made throw from here is worth
        private float _groundY;         // the floor under the player's feet
        private int _game;              // the games played before this one: the seed of the lines
        private Step _step;
        private float _stepEnds;
        private Sweep _sweep;
        private Transform _ball;
        private Transform _hand;
        private float _windStart, _releaseAt;
        private float _flightStart, _flightSeconds, _arch;
        private Vector3 _from, _to, _velocity;
        private bool _bounced;
        private int _thrown, _made, _score, _streak, _longest;
        private int _quality;
        private bool _goesIn;
        private int _sign = 1;

        public override LeisureKind Kind => LeisureKind.Hoops;
        public override string TitleKey => "reallife_leisure_hoops_title";

        /// <summary>
        /// The nearest of the hoops within reach the player may shoot at now, or why none: the key of the refusal. The one choice the offer and the
        /// start share, so what is offered always starts.
        /// </summary>
        internal static bool Nearest(Vector3 at, List<CourtHoop> scratch, out CourtHoop hoop, out string refusalKey)
        {
            hoop = default;
            refusalKey = "reallife_leisure_hoops_no_court";
            LeisureBridges.Hoops(at, HoopsRules.OfferedWithin + 1f, scratch);
            float bestSquare = float.MaxValue;
            HoopStand worst = HoopStand.TooFar;
            bool found = false;
            float nearestAny = float.MaxValue;
            for (int i = 0; i < scratch.Count; i++)
            {
                CourtHoop h = scratch[i];
                float dx = at.x - h.Rim.x, dz = at.z - h.Rim.z;
                float square = dx * dx + dz * dz;
                HoopStand stand = HoopsRules.Stand(dx, dz, h.Facing.x, h.Facing.z);
                if (stand == HoopStand.Ok)
                {
                    if (square < bestSquare)
                    {
                        bestSquare = square;
                        hoop = h;
                        found = true;
                    }
                }
                else if (square < nearestAny)
                {
                    nearestAny = square;
                    worst = stand;
                }
            }
            if (found)
            {
                refusalKey = null;
                return true;
            }
            if (nearestAny < float.MaxValue)
            {
                refusalKey = worst == HoopStand.TooClose ? "reallife_leisure_hoops_too_close"
                    : worst == HoopStand.Behind ? "reallife_leisure_hoops_behind" : "reallife_leisure_hoops_too_far";
            }
            return false;
        }

        // True while the hoop the game began at is still among the standing ones (asked on the 0.2 s tick, a short list).
        private bool HoopStands()
        {
            return LeisureBridges.Hoops(_hoop.Rim, 0.5f, _near) > 0;
        }

        public override bool Begin(float now, out string refusalKey)
        {
            refusalKey = null;
            if (!Nearest(Ctx.Position, _near, out _hoop, out refusalKey))
            {
                return false;
            }
            if (LeisureBridges.Busy(_hoop.Rim))
            {
                refusalKey = "reallife_leisure_hoops_busy";
                return false;
            }
            if (!Ctx.Body.Usable || !ClipLibrary.Has(ThrowClip) || !LeisureProps.Has(BallProp))
            {
                refusalKey = "reallife_leisure_no_clips";
                return false;
            }
            _ball = Ctx.Props.Take(BallProp);
            Animator animator = Ctx.Body.Character != null ? Ctx.Body.Character.animator : null;
            _hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (_ball == null)
            {
                refusalKey = "reallife_leisure_no_clips";
                return false;   // the director releases the body
            }
            Ctx.Body.Hold();
            Ctx.Body.Face(_hoop.Rim);
            Vector3 here = Ctx.Position;
            _metres = HoopsRules.Flat(here.x - _hoop.Rim.x, here.z - _hoop.Rim.z);
            _points = HoopsRules.Points(_metres);
            _groundY = here.y;
            _game = LeisureState.PlaysOf("hoops");
            Anchor = here;
            Leash = LeisureReach.StandingLeash;
            Choices = new[] { null, null, T("reallife_leisure_hoops_stop") };
            ToReady(now);
            return true;
        }

        private void ToReady(float now)
        {
            _step = Step.Ready;
            float width = HoopsRules.ZoneWidth(_metres, _streak);
            _sweep.Begin(now, 1.15f, Random.Range(0.3f, 0.7f), width, HoopsRules.SweetWidth(width));
            Meter = true;
            ZoneCentre = _sweep.Centre;
            ZoneWidth = _sweep.Width;
            SweetWidth = _sweep.Sweet;
            MeterLabel = T("reallife_leisure_hoops_meter");
            Prompt = T("reallife_leisure_hoops_prompt");
            Status = JobText.T("reallife_leisure_hoops_status", "throw", (_thrown + 1).ToString(), "throws", HoopsRules.Throws.ToString(),
                "made", _made.ToString(), "points", _score.ToString());
            if (_thrown == 0)
            {
                Objective = T("reallife_leisure_hoops_ready", "metres", _metres.ToString("0", System.Globalization.CultureInfo.InvariantCulture),
                    "points", _points.ToString());
            }
            _ball.gameObject.SetActive(true);
            Carry(0f);
        }

        public override void Interact(float now)
        {
            if (_step != Step.Ready)
            {
                return;
            }
            _quality = _sweep.Judge(now);
            _goesIn = HoopsRules.Makes(_quality, _metres, Random.value);
            Meter = false;
            Prompt = null;
            _sign = Random.value < 0.5f ? -1 : 1;
            Ctx.Body.PlayBare(ThrowClip, 0.2f, ClipEnd.Return);   // if it cannot play, the ball is still thrown from the set pose
            float release = ClipLibrary.TryGet(ThrowClip, out CityClip clip) ? Mathf.Max(0.3f, clip.Mark("release", 0.8f)) : 0.8f;
            _windStart = now;
            _releaseAt = now + release;
            _step = Step.Wind;
            LeisureSound.Cue(LeisureCue.Tick);
        }

        public override void Choose(int choice, float now)
        {
            if (choice != 2 || _step == Step.Over)
            {
                return;
            }
            if (_thrown == 0)
            {
                Finish(false);   // nothing thrown: nothing was played
                return;
            }
            Conclude(now);
        }

        public override void Tick(float now)
        {
            if ((_step == Step.Ready || _step == Step.Pause) && !HoopStands())
            {
                // The land under the hoop was bought or built on in the game: the hoop is gone, so the game ends with what was thrown, or none.
                if (_thrown == 0)
                {
                    Finish(false);
                }
                else
                {
                    Conclude(now);
                }
                return;
            }
            switch (_step)
            {
                case Step.Pause:
                    if (now >= _stepEnds)
                    {
                        if (_thrown >= HoopsRules.Throws)
                        {
                            Conclude(now);
                        }
                        else
                        {
                            ToReady(now);
                        }
                    }
                    break;

                case Step.Over:
                    if (now >= _stepEnds)
                    {
                        Finish(true);
                    }
                    break;
            }
        }

        public override void Frame(float now, float delta)
        {
            if (_ball == null)
            {
                return;
            }
            switch (_step)
            {
                case Step.Ready:
                    MeterCursor = _sweep.At(now);
                    Carry(0f);
                    break;
                case Step.Wind:
                    Carry(now - _windStart);
                    if (now >= _releaseAt)
                    {
                        Release(now);
                    }
                    break;
                case Step.Flight:
                    Fly(now);
                    break;
                case Step.Fall:
                    Drop(now, delta);
                    break;
            }
        }

        // The ball in the right hand: at the hip while the player is set, up on the palm at the chest as the throw rises.
        private void Carry(float seconds)
        {
            Transform body = Ctx.Player.transform;
            Vector3 hand = _hand != null ? _hand.position : body.position + Vector3.up * 1.0f + body.right * 0.25f;
            float k = Mathf.Clamp01(seconds / SetSeconds);
            k = k * k * (3f - 2f * k);
            Vector3 hip = -body.right * CarryIn + body.forward * CarryForward + Vector3.up * CarryUp;
            Vector3 palm = Vector3.up * PalmUp + body.forward * PalmForward;
            _ball.position = hand + Vector3.Lerp(hip, palm, k);
        }

        private void Release(float now)
        {
            _thrown++;
            LeisureMoney.Tire(HoopsRules.EnergyPerThrow);
            _from = _ball.position;
            Vector3 face = _hoop.Facing;
            Vector3 side = new Vector3(face.z, 0f, -face.x) * _sign;
            if (_goesIn)
            {
                _to = _hoop.Rim;
            }
            else if (_quality == 0)
            {
                _to = _hoop.Rim + face * ShortOfRim + Vector3.down * 0.35f;   // an air ball falls short
            }
            else
            {
                _to = _hoop.Rim + side * RimSide;                              // it hits the rim
            }
            _flightStart = now;
            _flightSeconds = HoopsRules.Flight(_metres);
            _arch = HoopsRules.Arch(_metres);
            _step = Step.Flight;
        }

        private void Fly(float now)
        {
            float u = Mathf.Clamp01((now - _flightStart) / _flightSeconds);
            _ball.position = Vector3.Lerp(_from, _to, u) + Vector3.up * (_arch * 4f * u * (1f - u));
            if (u >= 1f)
            {
                Arrive(now);
            }
        }

        // The ball is at the rim: in, off the rim, or short. The result is known here, and said.
        private void Arrive(float now)
        {
            _ball.position = _to;
            Vector3 face = _hoop.Facing;
            Vector3 side = new Vector3(face.z, 0f, -face.x) * _sign;
            _bounced = false;
            string[] lines;
            if (_goesIn)
            {
                _made++;
                _streak++;
                _longest = Mathf.Max(_longest, _streak);
                _score += _points;
                _velocity = new Vector3(0f, -2.6f, 0f);
                lines = _quality == 2 ? Swish : Rattle;
                LeisureSound.Cue(LeisureCue.Good);
            }
            else
            {
                _streak = 0;
                if (_quality == 0)
                {
                    _velocity = face * 0.4f + Vector3.down * 1.5f;
                    lines = Air;
                    LeisureSound.Cue(LeisureCue.Bad);
                }
                else
                {
                    _velocity = face * 1.6f + side * 0.6f + Vector3.up * 1.8f;
                    lines = OffRim;
                    LeisureSound.Cue(LeisureCue.Tick);
                }
            }
            Objective = T(lines[HoopsRules.Pick(lines.Length, _thrown, _game, _goesIn ? 1 : 2)]);
            Status = JobText.T("reallife_leisure_hoops_status", "throw", System.Math.Min(_thrown + 1, HoopsRules.Throws).ToString(), "throws", HoopsRules.Throws.ToString(),
                "made", _made.ToString(), "points", _score.ToString());
            _step = Step.Fall;
        }

        // The ball falls under gravity to the floor, bounces once and lies there.
        private void Drop(float now, float delta)
        {
            _velocity.y -= Gravity * delta;
            Vector3 at = _ball.position + _velocity * delta;
            float floor = _groundY + BallRadius;
            if (at.y <= floor)
            {
                at.y = floor;
                if (!_bounced && _velocity.y < -1f)
                {
                    _bounced = true;
                    _velocity = new Vector3(_velocity.x * 0.6f, -_velocity.y * 0.5f, _velocity.z * 0.6f);
                }
                else
                {
                    _ball.position = at;
                    _step = Step.Pause;
                    _stepEnds = now + PauseSeconds;
                    return;
                }
            }
            _ball.position = at;
        }

        private void Conclude(float now)
        {
            _step = Step.Over;
            _stepEnds = now + 0.5f;
            Meter = false;
            Prompt = null;
            Choices = null;
            Ctx.Body.Rest(0.3f);
            _ball.gameObject.SetActive(false);
            Score = _score;
            string[] band = Bands[HoopsRules.Band(_made)];
            CardTitle = T("reallife_leisure_hoops_title");
            CardBody = JobText.T("reallife_leisure_hoops_result", "made", _made.ToString(), "throws", _thrown.ToString(), "points", _score.ToString())
                       + "\n" + T(band[HoopsRules.Pick(band.Length, _made, _game, 3)])
                       + (_longest >= 2 ? "\n" + T("reallife_leisure_hoops_result_run", "run", _longest.ToString()) : string.Empty);
            int before = LeisureState.BestOf("hoops");
            if (before > 0)
            {
                CardBody += "\n" + T("reallife_leisure_hoops_result_before", "best", before.ToString());
            }
            int mood = HoopsRules.Mood(_made);
            Mood = mood == 2 ? ModState.MoodUpBig : mood == 1 ? ModState.MoodUp : null;
        }

        public override void End()
        {
            if (_ball != null)
            {
                _ball.gameObject.SetActive(true);   // Return skips a switched-off prop as returned already
                Ctx.Props.Return(_ball);
                _ball = null;
            }
        }
    }
}

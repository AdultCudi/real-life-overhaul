using BigAmbitions.DayNightCycle;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul.Leisure
{
    /// <summary>
    /// The chess player on the pavement: the mod's table, an opponent and maybe an onlooker from the living city's
    /// pool, put out of view by day in the dry, and never while the living city has its own chess table out. The table
    /// goes out in one frame, and each person in two after it (<see cref="Step"/>): taken from the pool, then set to their
    /// clip. All three in one frame were 3.2 ms (the own-spikes scan of 28 Oct 2026); a person taken and seated in one
    /// frame was 4.84 ms the first time (the owner's log of 2 Nov 2026, with the set-up's first compile, now done behind
    /// the loading screen, Core/MomentWarm). Cost: one flag a frame while nothing is pending, a look once a second outdoors.
    /// </summary>
    public sealed class ChessCorner
    {
        internal const int FromHour = 9, ToHour = 20;

        private const string WatchClip = "watch_nod";
        private const string CheerClip = "cheer_once";
        private const float WatcherOut = 1.3f;     // metres to the side of the table, off its long axis

        // What goes out in the next frame, a frame each after the table's.
        private enum SetUp
        {
            None,
            OpponentTaken,    // the opponent from the pool, on the far stool facing the board
            OpponentSeated,   // their clip, and the set-up's lines
            OnlookerTaken,    // an onlooker from the pool at one side, if the pool can spare a third
            OnlookerWatching  // their clip
        }

        // The parts of the set-up by SetUp, for its self-check line.
        private static readonly string[] Parts =
        {
            "nothing", "the opponent taken from the pool", "the opponent seated at the board", "an onlooker taken from the pool", "the onlooker set watching"
        };

        private CityPerson _opponent;
        private CityPerson _watcher;
        private CityPerson _coming;                // taken from the pool in the frame before, not yet at their clip
        private Transform _table;
        private float _nextTry;
        private float _groundAt;                   // when the ground under the table is looked at next (SiteGroundRules.RecheckSeconds)
        private float _cheerEnds;                  // while the onlooker cheers, when it ends; 0 otherwise
        private bool _turnLogged;                  // the opponent found turned off the board has been written to the log, once a table
        private SetUp _pending;                    // what goes out in the next frame
        private Vector3 _theirs, _along;           // the opponent's stool and the table's long axis, for the frames after the table
        private Vector3 _setFrom;                  // where the player stood when the table was found, for the log line
        private readonly SpreadWatch _spread = new SpreadWatch();   // the set-up's frames in play, for its self-check line
        private int _unseen;                       // frames of the set-up behind a pause or a screen, where a long frame is not seen

        /// <summary>True while the opponent or the onlooker is still to go out, in the frames after the table.</summary>
        public bool Pending => _pending != SetUp.None;

        public bool Out => _table != null;
        public Vector3 Table { get; private set; }
        public Vector3 Stool { get; private set; }      // the player's
        public bool OpponentThere => _opponent != null && !_opponent.Lost;
        public bool WatcherThere => _watcher != null && !_watcher.Lost;

        /// <summary>The onlooker, if there is one, punches the air once and goes back to watching.</summary>
        public void Cheer()
        {
            if (!WatcherThere || _cheerEnds > 0f || !ClipLibrary.TryGet(CheerClip, out CityClip cheer))
            {
                return;
            }
            if (_watcher.Work(CheerClip, CityLifeDirector.Instance.Props, 0.25f))
            {
                _cheerEnds = Time.time + cheer.Length;
            }
        }

        /// <summary>Once a second out of doors; <paramref name="busy"/> while a game is on.</summary>
        public void Tick(Vector3 player, float now, bool busy)
        {
            CityLifeDirector city = CityLifeDirector.Instance;
            if (city == null)
            {
                TakeIn();
                return;
            }
            bool wanted = Settings.Leisure && Settings.LeisureChess && Settings.CityLife && !RainHelper.isRaining
                          && TimeHelper.CurrentHour >= FromHour && TimeHelper.CurrentHour < ToHour;
            if (Out)
            {
                if (Pending)
                {
                    return;   // the opponent and onlooker are on their way, a frame each
                }
                KeepFacing();
                if (_cheerEnds > 0f && Time.time >= _cheerEnds)
                {
                    _cheerEnds = 0f;
                    if (WatcherThere)
                    {
                        _watcher.Work(WatchClip, city.Props, 0.3f);
                    }
                }
                if (busy)
                {
                    return;
                }
                bool gone = LeisureReach.Beyond(CitySpots.Flat(Table - player), LeisureReach.ChessKept);
                if (!OpponentThere || gone || (!wanted && !CitySpots.InView(Table)))
                {
                    TakeIn();
                    _nextTry = now + 45f;
                    return;
                }
                if (now >= _groundAt)
                {
                    // The street can change under a table that is out (a bus zone made, ground laid): looked at again, and taken in.
                    _groundAt = now + SiteGroundRules.RecheckSeconds;
                    StreetGround under = CitySpots.Site(Table, SiteGroundRules.LeisureChess);
                    if (under != StreetGround.Pavement)
                    {
                        LeisureDirector.Logger?.Info("Leisure: the chess table at " + Table.ToString("F0") + " is taken in: its place is " + SiteGroundRules.Words(under) + " now, not pavement.");
                        TakeIn();
                        _nextTry = now + 45f;
                    }
                }
                return;
            }
            if (!wanted || now < _nextTry)
            {
                return;
            }
            _nextTry = now + 25f;
            if (city.IsOut("chess") || city.People.Free < 3 || !ClipLibrary.Has("chess_sit"))
            {
                return;   // the living city keeps the larger share of its own pool
            }
            if (CitySpots.PavementRing(player, LeisureReach.ChessFrom, LeisureReach.ChessTo, true, out Vector3 anchor))
            {
                PutOut(anchor, player, out _);
            }
        }

        /// <summary>Stands the table and seats the opponent; false with the reason, nothing left out, if not.</summary>
        public bool PutOut(Vector3 anchor, Vector3 player, out TestRefusal why)
        {
            using CitySpots.SiteScope places = CitySpots.ForSite(SiteGroundRules.LeisureChess);   // the table, the stools and the approaches on pavement by SiteGroundRules
            why = TestRefusal.NothingFits;
            CityLifeDirector city = CityLifeDirector.Instance;
            if (city == null || Out)
            {
                why = city == null ? TestRefusal.FeatureOff : TestRefusal.SceneActive;
                return false;
            }
            if (!CitySpots.Stand(anchor, 1.25f, out Vector3 table))
            {
                return false;
            }
            if (!CitySpots.Along(table, out Vector3 along))
            {
                along = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
            }
            // The stools are on the table's +Z and -Z; the player's is the nearer one.
            if (Vector3.Dot(player - table, along) < 0f)
            {
                along = -along;
            }
            Vector3 mine = table + along * LeisureReach.StoolOut;
            Vector3 theirs = table - along * LeisureReach.StoolOut;
            if (!CitySpots.OnPavement(mine, out _) || !CitySpots.OnPavement(theirs, out _)
                || !CitySpots.OnPavement(table + along * 1.2f, out Vector3 approach) || !CitySpots.OnPavement(table - along * 1.2f, out _)
                || !CitySpots.ClearQuietly(approach, 0.3f)
                || !CitySpots.ChessClear(table, along))
            {
                return false;
            }
            Transform prop = city.Props.Stand("chess_table", table, Quaternion.LookRotation(along).eulerAngles.y);
            if (prop == null)
            {
                why = TestRefusal.NotLoaded;   // the prop bundle is not in yet
                return false;
            }
            if (!prop.TryGetComponent(out NavMeshObstacle solid))
            {
                // As the living city's chess scene does: people walk round it.
                solid = prop.gameObject.AddComponent<NavMeshObstacle>();
                solid.shape = NavMeshObstacleShape.Box;
                solid.center = new Vector3(0f, 0.5f, 0f);
                solid.size = new Vector3(0.8f, 1f, 0.8f);
                solid.carving = false;
            }
            _table = prop;
            _opponent = null;
            _watcher = null;
            _coming = null;
            _turnLogged = false;
            Table = table;
            Stool = mine;
            _theirs = theirs;
            _along = along;
            _setFrom = player;
            _spread.Begin();
            _unseen = 0;
            _pending = SetUp.OpponentTaken;   // the opponent in the next two frames, the onlooker in the two after (Step)
            return true;
        }

        /// <summary>
        /// Each frame while <see cref="Pending"/>, one part a frame after the table: the opponent taken from the pool, then
        /// seated; an onlooker taken, then set watching; as PutOut did all at once. An opponent who cannot be had takes the
        /// table in, as PutOut refused before. Taking a person wakes their agent and animator; their clip builds its graph.
        /// </summary>
        public void Step()
        {
            CityLifeDirector city = CityLifeDirector.Instance;
            if (city == null || _table == null)
            {
                TakeIn();
                return;
            }
            long began = System.Diagnostics.Stopwatch.GetTimestamp();
            bool unseen = Looks.Hidden;   // a pause, the loading screen, the black screen: a long frame is not seen as one
            SetUp part = _pending;
            Vector3 table = Table;
            CityPerson person;
            switch (part)
            {
                case SetUp.OpponentTaken:
                    person = city.People.Take(CityLook.Civilian, _theirs, table);
                    if (person == null)
                    {
                        NoOpponent(table, part, began, unseen);
                        return;
                    }
                    // Facing the board's centre from their stool and kept so (CityPerson.AtTable) from now, before their
                    // clip: the table's obstacle never pushes a person whose own avoidance is off.
                    person.AtTable(table);
                    _coming = person;
                    _pending = SetUp.OpponentSeated;
                    break;
                case SetUp.OpponentSeated:
                    person = _coming;
                    _coming = null;
                    if (person == null || person.Lost || !person.Work("chess_sit", city.Props, 0f))
                    {
                        if (person != null)
                        {
                            city.People.Release(person);
                        }
                        NoOpponent(table, part, began, unseen);
                        return;
                    }
                    _opponent = person;
                    _pending = SetUp.OnlookerTaken;
                    LeisureDirector.Logger?.Info("Leisure: a chess player set up at " + table.ToString("F0") + ", " + Mathf.RoundToInt(Mathf.Sqrt(CitySpots.Flat(table - _setFrom)))
                                                 + " m away.");
                    float off = person.KeepAtTable(false);
                    LeisureDirector.Logger?.Info("Chess check (facing): the opponent on the far stool faces the board's centre " + off.ToString("F0") + " degrees off (wanted "
                                                 + TableSeat.FacedWithin.ToString("F0") + " or less): " + (TableSeat.Faces(off) ? "PASS" : "FAIL") + ".");
                    break;
                case SetUp.OnlookerTaken:
                    _coming = Watch(city, table, _along);
                    _pending = _coming != null ? SetUp.OnlookerWatching : SetUp.None;
                    break;
                case SetUp.OnlookerWatching:
                    person = _coming;
                    _coming = null;
                    if (person != null && (person.Lost || !person.Work(WatchClip, city.Props, 0f, ClipEnd.Return, true, Random.value * 2f)))
                    {
                        city.People.Release(person);
                        person = null;
                    }
                    _watcher = person;
                    _pending = SetUp.None;
                    break;
                default:
                    _pending = SetUp.None;
                    return;
            }
            Count(part, began, unseen);
            if (_pending == SetUp.None)
            {
                Say(null);
            }
        }

        // No opponent to be had: the table taken in, as PutOut refused before, the set-up's line said first.
        private void NoOpponent(Vector3 table, SetUp part, long began, bool unseen)
        {
            LeisureDirector.Logger?.Info("Leisure: the chess table at " + table.ToString("F0") + " is taken in: the living city could not spare an opponent.");
            Count(part, began, unseen);
            Say("the table taken in, no opponent to be had");
            TakeIn();
        }

        // A frame of the set-up: one part, counted against SpreadWatch's 2 ms unless the frame is not seen.
        private void Count(SetUp part, long began, bool unseen)
        {
            if (unseen)
            {
                _unseen++;
                return;
            }
            _spread.Item((int)part, began);
            _spread.Frame(began);
        }

        // With Developer diagnostics on, once the set-up is over: its frames in play and the slowest against 2 ms (each frame
        // one part: a part over 2 ms alone in its frame fails, as every part here is one already cut).
        private void Say(string ended)
        {
            if (!Meta.Dev.Verbose)
            {
                return;
            }
            LeisureDirector.Logger?.Info("Chess check (set up a frame a piece): the opponent taken from the pool and seated, an onlooker taken and set watching, a frame each"
                                         + (ended != null ? " (" + ended + ")" : string.Empty) + ": " + _spread.Said(Parts) + "; " + _unseen
                                         + " frame(s) behind a pause or a screen, not seen and not counted: " + _spread.Verdict(false) + ".");
        }

        // Once a second while the table is out, a game on or not: the opponent faces the board's centre, turned back to it if
        // anything turned them; the first time that was needed goes in the log.
        private void KeepFacing()
        {
            if (!OpponentThere)
            {
                return;
            }
            bool seen = CitySpots.InView(_opponent.Position);
            float off = _opponent.KeepAtTable(seen);
            if (!TableSeat.Faces(off) && !_turnLogged)
            {
                _turnLogged = true;
                LeisureDirector.Logger?.Info("Chess check (facing): the opponent was found " + off.ToString("F0") + " degrees off the board's centre (wanted "
                                             + TableSeat.FacedWithin.ToString("F0") + " or less), " + (seen ? "in view" : "out of view")
                                             + ": turned back to it (said once a table): FAIL.");
            }
        }

        // An onlooker taken at one side of the table, facing it, if the pool can spare a third and the pavement there is
        // clear; their clip goes on in the next frame (Step). Null if none.
        private CityPerson Watch(CityLifeDirector city, Vector3 table, Vector3 along)
        {
            _watcher = null;
            _cheerEnds = 0f;
            if (city.People.Free < 3 || !ClipLibrary.Has(WatchClip) || !ClipLibrary.Has(CheerClip))
            {
                return null;
            }
            Vector3 across = Vector3.Cross(Vector3.up, along);
            using CitySpots.SiteScope places = CitySpots.ForSite(SiteGroundRules.LeisureChess);   // the onlooker stands on pavement by SiteGroundRules, as the table does
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 wanted = table + across * (side * WatcherOut);
                if (!CitySpots.OnPavement(wanted, out Vector3 spot) || !CitySpots.ClearQuietly(spot, 0.3f))
                {
                    continue;
                }
                return city.People.Take(CityLook.Civilian, spot, table);
            }
            return null;
        }

        public void TakeIn()
        {
            CityLifeDirector city = CityLifeDirector.Instance;
            try
            {
                if (city != null)
                {
                    if (_opponent != null)
                    {
                        city.People.Release(_opponent);
                    }
                    if (_watcher != null)
                    {
                        city.People.Release(_watcher);
                    }
                    if (_coming != null)
                    {
                        city.People.Release(_coming);   // taken in the frame before, not yet at their clip
                    }
                    if (_table != null)
                    {
                        city.Props.Return(_table);
                    }
                }
            }
            catch (System.Exception e)
            {
                LeisureDirector.Logger?.Error(e);
            }
            _opponent = null;
            _watcher = null;
            _coming = null;
            _cheerEnds = 0f;
            _table = null;
            _pending = SetUp.None;
        }
    }

    /// <summary>
    /// Street chess: five positions from a game, each with three moves on a draining clock (the move, a sound one and a
    /// blunder), answered by the opponent in a line. Seven points of ten win double the stake back, five return it.
    /// </summary>
    public sealed class ChessGame : LeisureActivity
    {
        public static int Stake => Prices.At(10);
        internal const int Moves = 5;
        internal const float ThinkSeconds = 22f;
        internal const int WinPoints = 7, StakeBackPoints = 5;   // of Moves x 2: double the stake back, the stake back
        private const float ReplySeconds = 3.6f;

        private sealed class Position
        {
            public readonly string Situation;
            public readonly string[] MoveKeys;
            public readonly string[] ReplyKeys;
            public readonly int[] Worth;   // 2 the move, 1 sound, 0 a blunder

            public Position(string situation, string m1, string m2, string m3, string r1, string r2, string r3, int w1, int w2, int w3)
            {
                Situation = situation;
                MoveKeys = new[] { m1, m2, m3 };
                ReplyKeys = new[] { r1, r2, r3 };
                Worth = new[] { w1, w2, w3 };
            }
        }

        private static readonly Position[] Positions =
        {
            new Position("reallife_leisure_chess_p1",
                "reallife_leisure_chess_p1_m1", "reallife_leisure_chess_p1_m2", "reallife_leisure_chess_p1_m3",
                "reallife_leisure_chess_p1_r1", "reallife_leisure_chess_p1_r2", "reallife_leisure_chess_p1_r3", 2, 1, 0),
            new Position("reallife_leisure_chess_p2",
                "reallife_leisure_chess_p2_m1", "reallife_leisure_chess_p2_m2", "reallife_leisure_chess_p2_m3",
                "reallife_leisure_chess_p2_r1", "reallife_leisure_chess_p2_r2", "reallife_leisure_chess_p2_r3", 0, 2, 1),
            new Position("reallife_leisure_chess_p3",
                "reallife_leisure_chess_p3_m1", "reallife_leisure_chess_p3_m2", "reallife_leisure_chess_p3_m3",
                "reallife_leisure_chess_p3_r1", "reallife_leisure_chess_p3_r2", "reallife_leisure_chess_p3_r3", 1, 0, 2),
            new Position("reallife_leisure_chess_p4",
                "reallife_leisure_chess_p4_m1", "reallife_leisure_chess_p4_m2", "reallife_leisure_chess_p4_m3",
                "reallife_leisure_chess_p4_r1", "reallife_leisure_chess_p4_r2", "reallife_leisure_chess_p4_r3", 2, 0, 1),
            new Position("reallife_leisure_chess_p5",
                "reallife_leisure_chess_p5_m1", "reallife_leisure_chess_p5_m2", "reallife_leisure_chess_p5_m3",
                "reallife_leisure_chess_p5_r1", "reallife_leisure_chess_p5_r2", "reallife_leisure_chess_p5_r3", 1, 2, 0),
            new Position("reallife_leisure_chess_p6",
                "reallife_leisure_chess_p6_m1", "reallife_leisure_chess_p6_m2", "reallife_leisure_chess_p6_m3",
                "reallife_leisure_chess_p6_r1", "reallife_leisure_chess_p6_r2", "reallife_leisure_chess_p6_r3", 0, 1, 2),
            new Position("reallife_leisure_chess_p7",
                "reallife_leisure_chess_p7_m1", "reallife_leisure_chess_p7_m2", "reallife_leisure_chess_p7_m3",
                "reallife_leisure_chess_p7_r1", "reallife_leisure_chess_p7_r2", "reallife_leisure_chess_p7_r3", 2, 1, 0),
            new Position("reallife_leisure_chess_p8",
                "reallife_leisure_chess_p8_m1", "reallife_leisure_chess_p8_m2", "reallife_leisure_chess_p8_m3",
                "reallife_leisure_chess_p8_r1", "reallife_leisure_chess_p8_r2", "reallife_leisure_chess_p8_r3", 1, 2, 0)
        };

        private enum Step { Walk, Sit, Think, Reply, Over }

        private readonly ChessCorner _corner;
        private readonly int[] _order = new int[Positions.Length];

        private Step _step;
        private float _stepEnds;
        private bool _moved;            // chess_move_player is on, held at its end
        private float _thinkFrom;
        private int _move;
        private int _points;
        private bool _paid;

        public ChessGame(ChessCorner corner)
        {
            _corner = corner;
        }

        public override LeisureKind Kind => LeisureKind.Chess;
        public override string TitleKey => "reallife_leisure_chess_title";

        public override bool Begin(float now, out string refusalKey)
        {
            refusalKey = null;
            if (!_corner.Out || !_corner.OpponentThere)
            {
                refusalKey = "reallife_leisure_chess_no_table";
                return false;
            }
            if (LeisureReach.Beyond(CitySpots.Flat(_corner.Stool - Ctx.Position), LeisureReach.ChessStarts))
            {
                refusalKey = "reallife_leisure_chess_too_far";
                return false;
            }
            if (!ClipLibrary.Has("chess_sit") || !Ctx.Body.Usable)
            {
                refusalKey = "reallife_leisure_no_clips";
                return false;
            }
            if (!LeisureMoney.CanPay(Stake, "reallife_transaction_chess_stake") || !LeisureMoney.Charge(Stake, "reallife_transaction_chess_stake"))
            {
                refusalKey = RealLifeOverhaul.Economy.Pocket.Active && LeisureMoney.CanPay(Stake) ? "reallife_pocket_no_cash_on_you" : "reallife_leisure_no_money";
                return false;
            }
            _paid = true;
            Anchor = _corner.Table;
            Leash = LeisureReach.ChessLeash;
            for (int i = 0; i < _order.Length; i++)
            {
                _order[i] = i;
            }
            for (int i = _order.Length - 1; i > 0; i--)
            {
                int k = Random.Range(0, i + 1);
                int swap = _order[i];
                _order[i] = _order[k];
                _order[k] = swap;
            }
            _step = Step.Walk;
            _stepEnds = now + 20f;
            Ctx.Player.SetGoal(_corner.Stool, null);   // the game walks them there unless they steer
            Marked = true;
            MarkAt = _corner.Stool;
            MarkLabel = T("reallife_leisure_chess_stool");
            Show(T("reallife_leisure_chess_sit_down"));
            return true;
        }

        public override void Tick(float now)
        {
            if (!_corner.OpponentThere)
            {
                Refund();
                Finish(false);   // knocked off the stool, or taken for something else
                return;
            }
            switch (_step)
            {
                case Step.Walk:
                    if (LeisureReach.Within(CitySpots.Flat(_corner.Stool - Ctx.Position), LeisureReach.ChessSeated))
                    {
                        Ctx.Body.Hold();
                        if (!Ctx.Body.Settle(_corner.Stool))
                        {
                            Refund();
                            Finish(false);
                            return;
                        }
                        Ctx.Body.Face(_corner.Table);
                        Marked = false;
                        _step = Step.Sit;
                        _stepEnds = now + 0.6f;
                    }
                    else if (now >= _stepEnds)
                    {
                        Refund();
                        Finish(false);   // something stood in the way of the stool
                    }
                    break;

                case Step.Sit:
                    if (now >= _stepEnds)
                    {
                        if (!Ctx.Body.Play("chess_sit", null, 0.35f))
                        {
                            Refund();
                            Finish(false);
                            return;
                        }
                        _move = 0;
                        _points = 0;
                        Deal(now + 1.2f);
                    }
                    break;

                case Step.Think:
                    if (now - _thinkFrom >= ThinkSeconds)
                    {
                        Answer(-1, now);
                    }
                    break;

                case Step.Reply:
                    if (now >= _stepEnds)
                    {
                        _move++;
                        if (_moved)
                        {
                            _moved = false;
                            Ctx.Body.Play("chess_sit", null, 0.25f);   // the move ends in the sitting loop's first pose
                        }
                        if (_move >= Moves)
                        {
                            Conclude(now);
                        }
                        else
                        {
                            Deal(now);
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
            if (_step == Step.Think)
            {
                MeterCursor = 1f - Mathf.Clamp01((now - _thinkFrom) / ThinkSeconds);
            }
        }

        public override void Choose(int choice, float now)
        {
            if (_step == Step.Think && now >= _thinkFrom)
            {
                Answer(choice, now);
            }
        }

        private void Deal(float from)
        {
            Position position = Positions[_order[_move]];
            var labels = new string[3];   // a new array each move: the panel compares the row by reference
            for (int i = 0; i < 3; i++)
            {
                labels[i] = T(position.MoveKeys[i]);
            }
            Choices = labels;
            Show(T(position.Situation), T("reallife_leisure_chess_status", "move", (_move + 1).ToString(), "points", _points.ToString()));
            Meter = true;
            ZoneCentre = 0f;
            ZoneWidth = 0f;
            SweetWidth = 0f;
            MeterLabel = T("reallife_leisure_chess_clock");
            MeterCursor = 1f;
            _thinkFrom = from;
            _step = Step.Think;
        }

        private void Answer(int choice, float now)
        {
            Position position = Positions[_order[_move]];
            Choices = null;
            Meter = false;
            if (choice < 0 || choice > 2)
            {
                Show(T("reallife_leisure_chess_flag"), T("reallife_leisure_chess_status", "move", (_move + 1).ToString(), "points", _points.ToString()));
                LeisureSound.Cue(LeisureCue.Bad);
            }
            else
            {
                _points += position.Worth[choice];
                // The hand makes the move from and back to chess_sit's first pose, held there until the reply is read.
                _moved = ClipLibrary.Has("chess_move_player") && Ctx.Body.Play("chess_move_player", null, 0.2f, ClipEnd.Hold);
                Show(T(position.ReplyKeys[choice]), T("reallife_leisure_chess_status", "move", (_move + 1).ToString(), "points", _points.ToString()));
                LeisureSound.Cue(position.Worth[choice] == 2 ? LeisureCue.Good : position.Worth[choice] == 1 ? LeisureCue.Tick : LeisureCue.Bad);
            }
            _step = Step.Reply;
            _stepEnds = now + ReplySeconds;
        }

        private void Conclude(float now)
        {
            _step = Step.Over;
            _stepEnds = now + 0.7f;
            Ctx.Body.Rest(0.5f);   // up off the stool before the hold is let go
            Score = _points;
            string outcome;
            if (_points >= WinPoints)
            {
                LeisureMoney.Give(Stake * 2, "reallife_transaction_chess_win");
                outcome = T("reallife_leisure_chess_won", "amount", JobText.Money(Stake));
                Mood = ModState.MoodUp;
                _corner.Cheer();
            }
            else if (_points >= StakeBackPoints)
            {
                LeisureMoney.Give(Stake, "reallife_transaction_chess_win");
                outcome = T("reallife_leisure_chess_drawn");
                Mood = ModState.Social;
            }
            else
            {
                outcome = T("reallife_leisure_chess_lost", "amount", JobText.Money(Stake));
            }
            _paid = false;
            CardTitle = T("reallife_leisure_chess_title");
            CardBody = T("reallife_leisure_chess_result", "points", _points.ToString()) + "\n" + outcome;
            LeisureMoney.Tire(1.5f);
        }

        // A game that never got going costs nothing.
        private void Refund()
        {
            if (_paid)
            {
                _paid = false;
                LeisureMoney.Give(Stake, "reallife_transaction_chess_win");
            }
        }

        public override void End()
        {
            if (!Played && _paid && _step <= Step.Sit)
            {
                Refund();   // walked off before the first move; later, the stake is forfeit
            }
        }
    }
}

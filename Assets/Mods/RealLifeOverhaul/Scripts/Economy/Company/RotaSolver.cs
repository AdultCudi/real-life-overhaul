using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Fills a week's rota, game-free; the same problem always gives the same plan (the improving pass counts its moves).
    /// Never broken: skill, one place at a time, the shift and day caps, the headquarters rule. Somebody stands at a station
    /// by a second skill only for hours nobody could cover by their main one (the side stage). Wanted, in order: value
    /// covered, demands met (upper ends are limits, lower ends goals), low wages, few long shifts. <see cref="Start"/>
    /// and <see cref="Step"/> spread <see cref="Solve"/> over frames. Nothing is allocated once grown.
    /// </summary>
    public sealed partial class RotaSolver
    {
        private const int Cells = RotaCatalogue.Cells, Hours = RotaCatalogue.Hours, Days = RotaCatalogue.Days;
        private const uint AllHours = 0xFFFFFFu;

        private RotaProblem _p;
        private RotaPlan _plan;
        private int _s, _w, _steps;
        private short[] _at;

        private short[] _pos = new short[0];        // [worker * Cells + cell] the station they stand at, or -1
        private uint[] _busy = new uint[0];         // [worker * 7 + day] the hours they work, a bit each
        private int[] _dayH = new int[0];           // [worker * 7 + day]
        private int[] _weekH = new int[0], _daysOn = new int[0];
        private int[] _kindH = new int[0];          // [worker * 2 + kind]
        private int[] _hoursAt = new int[0];        // [worker * Stations + station]
        private uint[] _need = new uint[0];         // [day * Stations + station] hours wanted and not covered

        // The limits, twice: [worker] with every demand, [Workers + worker] with those of high priority only.
        private int[] _maxHours = new int[0], _maxDays = new int[0], _dayOk = new int[0];
        private uint[] _hourOk = new uint[0];
        private ulong[] _stationOk = new ulong[0];

        private int[] _minHours = new int[0], _minWeight = new int[0], _wantDays = new int[0], _daysWeight = new int[0], _onWeight = new int[0];
        private ulong[] _onMask = new ulong[0], _canMask = new ulong[0];
        private bool _optional;                     // some demand that is a limit is not of high priority

        // The plan's shift lengths (RotaShiftRule); with none set the longest is the game's cap and nothing else changes.
        private bool _ruled;
        private int _shiftMost = RotaCatalogue.ShiftCap;
        private readonly int[] _tiles = new int[RotaShiftRules.PiecesMost];      // the shifts a run of hours is cut into

        // Who may stand at each station, as lists: by their main skill only until the side stage, which lets a second skill cover what is left (RotaPickRules).
        private int[] _canStart = new int[0], _canList = new int[0];
        private bool _sides;                        // somebody can stand somewhere by a second skill only
        private bool _sideOn;                       // the side stage has begun: a second skill counts as much as a main one
        private int[] _lanes = new int[0], _laneValue = new int[0];
        private int[] _order = new int[0];          // the workers with a goal, the heaviest demand first
        private readonly int[] _could = new int[Hours];
        private readonly RotaPlan _other = new RotaPlan();     // the second start's rota

        // Where the making of a rota stands, so that it can stop after any step and go on from there.
        private const int PhaseWhole = 0, PhaseGoals = 1, PhaseShifts = 2, PhaseInOrder = 3, PhaseCover = 4, PhaseHand = 5, PhaseRelax = 6, PhaseCoverRelaxed = 7, PhaseRate = 8, PhaseDone = 9,
            PhaseTable = 10, PhaseTableRelax = 11, PhaseSide = 12;
        private int _phase = PhaseDone, _i, _pass, _goals;
        private bool _second, _any, _ever, _placed;
        private RotaPlan _first;
        private readonly int[] _pre = new int[Hours + 1];       // the value of a day at a station summed hour by hour
        private readonly int[] _rare = new int[Hours + 1];      // the same of how few could take each hour

        /// <summary>The rota for a problem, written into <paramref name="plan"/> (made if null) and rated, in one go.</summary>
        public RotaPlan Solve(RotaProblem problem, RotaPlan plan = null)
        {
            Start(problem, plan);
            while (!Step(int.MaxValue))
            {
            }
            return _first;
        }

        /// <summary>Begins the rota <see cref="Solve"/> would make, for <see cref="Step"/> to make. The problem must not change until it is done.</summary>
        public RotaPlan Start(RotaProblem problem, RotaPlan plan = null)
        {
            _first = Begin(problem, plan);
            _second = false;
            _phase = PhaseWhole;
            return _first;
        }

        /// <summary>Does so many steps more, each a small piece such as one day at one station; true when the rota is finished.</summary>
        public bool Step(int steps)
        {
            while (steps-- > 0 && _phase != PhaseDone)
            {
                One();
            }
            return _phase == PhaseDone;
        }

        // Two starts, shifts by value and hour by hour in week order, each improved, relaxed if hours are left, and rated.
        private void One()
        {
            int lanes = Days * _s;
            switch (_phase)
            {
                case PhaseWhole:
                    Whole();
                    if (_ruled)
                    {
                        // Shift lengths asked for: the week cut into whole shifts once, then given out day by day in the order of the week.
                        if (!_second)
                        {
                            Pools();
                        }
                        Pieces();
                        _i = _pass = 0;
                        _placed = false;
                        _phase = PhaseTable;
                        break;
                    }
                    _goals = _second ? 0 : GoalsOrder();
                    _i = 0;
                    _phase = _second ? PhaseInOrder : PhaseGoals;
                    break;
                case PhaseGoals:
                    if (_i < _goals)
                    {
                        GoalsFor(_order[_i++]);
                    }
                    else
                    {
                        _i = 0;
                        _phase = PhaseShifts;
                    }
                    break;
                case PhaseShifts:
                    if (_i < lanes)
                    {
                        ShiftsLane(0, false, _i++);
                    }
                    else
                    {
                        ToCover(PhaseCover);
                    }
                    break;
                case PhaseInOrder:
                    if (_i < Days)
                    {
                        InOrderDay(_i++);
                    }
                    else
                    {
                        ToCover(PhaseCover);
                    }
                    break;
                case PhaseCover:
                case PhaseCoverRelaxed:
                    if (_i < lanes && _steps > 0)
                    {
                        _any |= CoverLane(_phase == PhaseCover ? 0 : 1, _i++);
                    }
                    else if (_any && _pass == 0)
                    {
                        // Something was covered: every lane once more, for what that made possible.
                        _ever = true;
                        _pass = 1;
                        _i = 0;
                        _any = false;
                    }
                    else if (_phase == PhaseCover)
                    {
                        _steps = RotaCatalogue.ImproveSteps;
                        _i = 0;
                        _phase = PhaseHand;
                    }
                    else
                    {
                        _plan.Level = _placed || _ever || _any ? 1 : 0;
                        ToRate();
                    }
                    break;
                case PhaseHand:
                    if (_i < lanes && _steps > 0)
                    {
                        HandLane(0, _i++);
                    }
                    else if (_optional && AnyNeed())
                    {
                        // The game's own second step: only demands of high priority are still limits.
                        _placed = false;
                        _i = 0;
                        _phase = PhaseRelax;
                    }
                    else
                    {
                        ToRate();
                    }
                    break;
                case PhaseRelax:
                    if (_i < lanes)
                    {
                        _placed |= ShiftsLane(1, true, _i++);
                    }
                    else
                    {
                        ToCover(PhaseCoverRelaxed);
                    }
                    break;
                case PhaseTable:
                case PhaseTableRelax:
                    // Each pass gives the shifts of the week in order, then (on the second start) the ones left to the end; the relaxed pass lets
                    // demands below high priority give way, as the game's own second step does.
                    if (_i < lanes)
                    {
                        _placed |= TableLane(_phase == PhaseTable ? 0 : 1, _i++, _pass == 1);
                    }
                    else if (_pass == 0 && _second)
                    {
                        _pass = 1;
                        _i = 0;
                    }
                    else if (_phase == PhaseTable && _optional && AnyNeed())
                    {
                        _placed = false;
                        _i = _pass = 0;
                        _phase = PhaseTableRelax;
                    }
                    else
                    {
                        _plan.Level = _phase == PhaseTableRelax && _placed ? 1 : 0;
                        ToRate();
                    }
                    break;
                case PhaseSide:
                    // What nobody could cover by their main skill, given to those who can by a second one: first by every demand, then, as the game's
                    // second step, with only those of high priority as limits.
                    if (_i < lanes)
                    {
                        bool placed = _ruled ? TableLane(_pass, _i, false) | TableLane(_pass, _i, true) : ShiftsLane(_pass, _pass == 1, _i);
                        _i++;
                        if (placed && _pass == 1)
                        {
                            _plan.Level = 1;
                        }
                    }
                    else if (_pass == 0 && _optional && AnyNeed())
                    {
                        _pass = 1;
                        _i = 0;
                    }
                    else
                    {
                        _phase = PhaseRate;
                    }
                    break;
                case PhaseRate:
                    Rate();
                    if (!_second && (_ruled ? !TableShort() : _first.Full && _first.UnmetCount == 0))
                    {
                        _phase = PhaseDone;   // a second start could only do better on wages, which the first already weighs; a table with every shift given needs none
                    }
                    else if (!_second)
                    {
                        _second = true;
                        Begin(_p, _other);
                        _phase = PhaseWhole;
                    }
                    else
                    {
                        if (_ruled ? TableBetter(_other, _first) : Better(_other, _first))
                        {
                            Copy(_other, _first);
                        }
                        _phase = PhaseDone;
                    }
                    break;
            }
        }

        // A start is done but for its rating; where hours are left and somebody could cover them by a second skill, the side stage comes first.
        private void ToRate()
        {
            if (_sides && !_sideOn && AnyNeed())
            {
                SidesOn();
                _i = _pass = 0;
                _phase = PhaseSide;
                return;
            }
            _phase = PhaseRate;
        }

        private void ToCover(int phase)
        {
            _steps = RotaCatalogue.ImproveSteps;
            _pass = 0;
            _i = 0;
            _any = _ever = false;
            _phase = phase;
        }

        // One day of the second start: each hour goes to whoever stood there the hour before, else to the first who may take it.
        private void InOrderDay(int d)
        {
            for (int h = 0; h < Hours; h++)
            {
                int cell = d * Hours + h;
                for (int s = 0; s < _s; s++)
                {
                    if (((_need[d * _s + s] >> h) & 1u) == 0 || _p.Whole[s])
                    {
                        continue;
                    }
                    int last = h > 0 ? _at[(cell - 1) * _s + s] : -1;
                    if (last >= 0 && Free(0, last, d, h, s))
                    {
                        Assign(last, cell, s);
                        continue;
                    }
                    for (int i = _canStart[s]; i < _canStart[s + 1]; i++)
                    {
                        if (Free(0, _canList[i], d, h, s))
                        {
                            Assign(_canList[i], cell, s);
                            break;
                        }
                    }
                }
            }
        }

        private static bool Better(RotaPlan a, RotaPlan b)
        {
            if (a.CoveredValue != b.CoveredValue)
            {
                return a.CoveredValue > b.CoveredValue;
            }
            if (a.UnmetWeight != b.UnmetWeight)
            {
                return a.UnmetWeight < b.UnmetWeight;
            }
            return a.Wage != b.Wage ? a.Wage < b.Wage : a.Shifts < b.Shifts;
        }

        private static void Copy(RotaPlan from, RotaPlan to)
        {
            Array.Copy(from.At, to.At, RotaCatalogue.Cells * from.Stations);
            to.Level = from.Level;
            to.WantedValue = from.WantedValue;
            to.CoveredValue = from.CoveredValue;
            to.WantedHours = from.WantedHours;
            to.CoveredHours = from.CoveredHours;
            to.UnmetCount = from.UnmetCount;
            to.UnmetWeight = from.UnmetWeight;
            to.Wage = from.Wage;
            to.Shifts = from.Shifts;
            to.Shortest = from.Shortest;
            to.Unmet.Clear();
            to.Unmet.AddRange(from.Unmet);
            to.Gaps.Clear();
            to.Gaps.AddRange(from.Gaps);
        }

        /// <summary>Rates a rota made elsewhere: <paramref name="plan"/>.At is read (a worker out of range cleared) and its figures written.</summary>
        public void Rate(RotaProblem problem, RotaPlan plan)
        {
            short[] given = plan.At;
            int level = plan.Level;
            _p = problem;
            _s = problem.Stations;
            _w = problem.Workers;
            Room();
            _plan = plan;
            _at = given;
            Limits();
            SidesOn();   // a rota made elsewhere is rated as it stands: whoever can stand at a station by any skill counts there
            Hold();
            for (int cell = 0; cell < Cells; cell++)
            {
                for (int s = 0; s < _s; s++)
                {
                    int w = given[cell * _s + s];
                    if (w >= 0 && w < _w)
                    {
                        Count(w, cell, s, 1);
                    }
                    else
                    {
                        given[cell * _s + s] = -1;
                        if (problem.Value[cell * _s + s] > 0)
                        {
                            _need[(cell / Hours) * _s + s] |= 1u << (cell % Hours);
                        }
                    }
                }
            }
            plan.Unmet.Clear();
            plan.Gaps.Clear();
            Rate();
            plan.Level = level;
        }

        private RotaPlan Begin(RotaProblem problem, RotaPlan plan)
        {
            _p = problem;
            _s = problem.Stations;
            _w = problem.Workers;
            if (_s > RotaCatalogue.StationsMost || _w > short.MaxValue)
            {
                throw new ArgumentException("a rota of " + _s + " stations and " + _w + " workers is more than the planner keeps");
            }
            plan = plan ?? new RotaPlan();
            plan.Size(_s);
            _plan = plan;
            _at = plan.At;
            Room();
            Limits();
            Hold();
            for (int d = 0; d < Days; d++)
            {
                for (int s = 0; s < _s; s++)
                {
                    uint mask = 0;
                    int sum = 0;
                    for (int h = 0; h < Hours; h++)
                    {
                        int v = problem.Value[(d * Hours + h) * _s + s];
                        if (v > 0)
                        {
                            mask |= 1u << h;
                            sum += v;
                        }
                    }
                    _need[d * _s + s] = mask;
                    _laneValue[d * _s + s] = sum;
                    _lanes[d * _s + s] = d * _s + s;
                }
            }
            SortLanes();
            return plan;
        }

        private void Room()
        {
            _pos = Fit(_pos, _w * Cells);
            for (int i = 0; i < _w * Cells; i++)
            {
                _pos[i] = -1;
            }
            _busy = RotaProblem.Room(_busy, _w * Days);
            _dayH = RotaProblem.Room(_dayH, _w * Days);
            _weekH = RotaProblem.Room(_weekH, _w);
            _daysOn = RotaProblem.Room(_daysOn, _w);
            _kindH = RotaProblem.Room(_kindH, _w * 2);
            _hoursAt = RotaProblem.Room(_hoursAt, _w * _s);
            _need = RotaProblem.Room(_need, Days * _s);
            _maxHours = RotaProblem.Room(_maxHours, _w * 2);
            _maxDays = RotaProblem.Room(_maxDays, _w * 2);
            _dayOk = RotaProblem.Room(_dayOk, _w * 2);
            _hourOk = RotaProblem.Room(_hourOk, _w * 2);
            _stationOk = RotaProblem.Room(_stationOk, _w * 2);
            _minHours = RotaProblem.Room(_minHours, _w);
            _minWeight = RotaProblem.Room(_minWeight, _w);
            _wantDays = RotaProblem.Room(_wantDays, _w);
            _daysWeight = RotaProblem.Room(_daysWeight, _w);
            _onWeight = RotaProblem.Room(_onWeight, _w);
            _onMask = RotaProblem.Room(_onMask, _w);
            _canMask = RotaProblem.Room(_canMask, _w);
            _canStart = RotaProblem.Room(_canStart, _s + 1);
            _canList = RotaProblem.Room(_canList, _w * _s);
            _lanes = RotaProblem.Room(_lanes, Days * _s);
            _order = RotaProblem.Room(_order, _w);
            _laneValue = RotaProblem.Room(_laneValue, Days * _s);
        }

        private static short[] Fit(short[] have, int count)
        {
            return have.Length < count ? new short[count] : have;
        }

        // Each employee's limits and goals from their demands, and who can stand at each station.
        private void Limits()
        {
            ulong every = _s >= 64 ? ulong.MaxValue : (1UL << _s) - 1UL;
            _optional = false;
            _ruled = _p.Shift.Active;
            _shiftMost = _p.Shift.Longest;
            for (int w = 0; w < _w; w++)
            {
                ulong can = 0;
                for (int s = 0; s < _s; s++)
                {
                    if (_p.Can[w * _s + s] != 0)
                    {
                        can |= 1UL << s;
                    }
                }
                _canMask[w] = can;
                _onMask[w] = 0;
                for (int level = 0; level < 2; level++)
                {
                    int at = level * _w + w;
                    _maxHours[at] = Days * RotaCatalogue.DayCap;
                    _maxDays[at] = Days;
                    _dayOk[at] = (1 << Days) - 1;
                    _hourOk[at] = AllHours;
                    _stationOk[at] = every;
                }
                RotaDemand[] demands = _p.Worker[w].Demands;
                int count = Math.Min(demands.Length, RotaCatalogue.DemandsMost);
                for (int i = 0; i < count; i++)
                {
                    RotaDemand q = demands[i];
                    int weight = RotaCatalogue.Weight(q.Priority);
                    bool high = q.Priority >= RotaCatalogue.PriorityHigh;
                    bool limit = true;
                    for (int level = high ? 1 : 0; level >= 0; level--)   // a demand of high priority limits at both levels, any other at the first
                    {
                        int at = level * _w + w;
                        switch (q.Kind)
                        {
                            case RotaDemandKind.Hours:
                                if (q.B > 0)
                                {
                                    _maxHours[at] = Math.Min(_maxHours[at], q.B);
                                }
                                else
                                {
                                    limit = false;
                                }
                                break;
                            case RotaDemandKind.Days:
                                if (q.A > 0)
                                {
                                    _maxDays[at] = Math.Min(_maxDays[at], q.A);
                                }
                                else
                                {
                                    limit = false;
                                }
                                break;
                            case RotaDemandKind.FreeDays:
                                _dayOk[at] &= ~(int)q.Mask;
                                break;
                            case RotaDemandKind.NoHours:
                                _hourOk[at] &= ~(uint)q.Mask;
                                break;
                            case RotaDemandKind.NoShiftKind:
                                for (int s = 0; s < _s; s++)
                                {
                                    if (((q.Mask >> _p.Kind[s]) & 1UL) != 0)
                                    {
                                        _stationOk[at] &= ~(1UL << s);
                                    }
                                }
                                break;
                            case RotaDemandKind.OnStation:
                                // Only the stations asked for, as the game first sorts people; if they can stand at none, no limit.
                                if ((q.Mask & can) != 0)
                                {
                                    _stationOk[at] &= q.Mask;
                                }
                                else
                                {
                                    limit = false;
                                }
                                break;
                        }
                    }
                    _optional |= limit && !high;
                    switch (q.Kind)
                    {
                        case RotaDemandKind.Hours:
                            if (q.A > _minHours[w])
                            {
                                _minHours[w] = q.A;
                                _minWeight[w] = weight;
                            }
                            break;
                        case RotaDemandKind.Days:
                            if (q.A > 0)
                            {
                                _wantDays[w] = q.A;
                                _daysWeight[w] = weight;
                            }
                            break;
                        case RotaDemandKind.OnStation:
                            _onMask[w] |= q.Mask;
                            _onWeight[w] = Math.Max(_onWeight[w], weight);
                            break;
                    }
                }
            }
            _sideOn = false;
            _sides = false;
            for (int i = 0; i < _w * _s && !_sides; i++)
            {
                _sides = _p.Can[i] != 0 && _p.Side[i] != 0;
            }
            CanLists();
        }

        // Who may stand at each station now: by a main skill, or by any once the side stage has begun.
        private void CanLists()
        {
            int n = 0;
            for (int s = 0; s < _s; s++)
            {
                _canStart[s] = n;
                for (int w = 0; w < _w; w++)
                {
                    if (Able(w, s))
                    {
                        _canList[n++] = w;
                    }
                }
            }
            _canStart[_s] = n;
        }

        // The side stage begins: whoever can stand at a station by a second skill may now be placed there too.
        private void SidesOn()
        {
            if (_sideOn)
            {
                return;
            }
            _sideOn = true;
            if (_sides)
            {
                CanLists();
            }
        }

        // Whether somebody may be placed at a station at this stage: a skill it takes, and before the side stage their main one (the game's own auto
        // fill places people by their main skill only, SchedulePartitioner and EmployeeInstance.GetPrimarySkill).
        private bool Able(int w, int s)
        {
            int i = w * _s + s;
            return _p.Can[i] != 0 && (_sideOn || _p.Side[i] == 0);
        }

        // The hours each person works at a kept station (RotaProblem.Held): busy then, and counted in their day, their days and their week.
        private void Hold()
        {
            for (int w = 0; w < _w; w++)
            {
                for (int d = 0; d < Days; d++)
                {
                    int wd = w * Days + d;
                    uint held = _p.Held[wd] & AllHours;
                    if (held == 0)
                    {
                        continue;
                    }
                    int n = Bits(held);
                    _busy[wd] |= held;
                    if (_dayH[wd] == 0)
                    {
                        _daysOn[w]++;
                    }
                    _dayH[wd] += n;
                    _weekH[w] += n;
                }
            }
        }

        // The most valuable day at a station first, ties in the order of the week. An insertion sort: a few hundred lanes at most.
        private void SortLanes()
        {
            int n = Days * _s;
            for (int i = 1; i < n; i++)
            {
                int lane = _lanes[i], value = _laneValue[lane], j = i - 1;
                while (j >= 0 && (_laneValue[_lanes[j]] < value || (_laneValue[_lanes[j]] == value && _lanes[j] > lane)))
                {
                    _lanes[j + 1] = _lanes[j];
                    j--;
                }
                _lanes[j + 1] = lane;
            }
        }

        private void Count(int w, int cell, int s, int by)
        {
            int d = cell / Hours, h = cell % Hours, wd = w * Days + d;
            if (by > 0)
            {
                _pos[w * Cells + cell] = (short)s;
                _busy[wd] |= 1u << h;
                if (_dayH[wd]++ == 0)
                {
                    _daysOn[w]++;
                }
            }
            else
            {
                _pos[w * Cells + cell] = -1;
                _busy[wd] &= ~(1u << h);
                if (--_dayH[wd] == 0)
                {
                    _daysOn[w]--;
                }
            }
            _weekH[w] += by;
            _kindH[w * 2 + (_p.Kind[s] == RotaKind.Cleaning ? 1 : 0)] += by;
            _hoursAt[w * _s + s] += by;
        }

        private void Assign(int w, int cell, int s)
        {
            _at[cell * _s + s] = (short)w;
            _need[(cell / Hours) * _s + s] &= ~(1u << (cell % Hours));
            Count(w, cell, s, 1);
        }

        private void Unassign(int cell, int s)
        {
            int w = _at[cell * _s + s];
            _at[cell * _s + s] = -1;
            if (_p.Value[cell * _s + s] > 0)
            {
                _need[(cell / Hours) * _s + s] |= 1u << (cell % Hours);
            }
            Count(w, cell, s, -1);
        }

        // The hours they stand at this station straight before an hour, and straight from one on.
        private int RunBack(int w, int d, int s, int h)
        {
            int at = w * Cells + d * Hours, n = 0;
            for (int k = h - 1; k >= 0 && _pos[at + k] == s; k--)
            {
                n++;
            }
            return n;
        }

        private int RunOn(int w, int d, int s, int h)
        {
            int at = w * Cells + d * Hours, n = 0;
            for (int k = h; k < Hours && _pos[at + k] == s; k++)
            {
                n++;
            }
            return n;
        }

        // Whether somebody may take one more hour at a station, by every limit of the level.
        private bool Free(int level, int w, int d, int h, int s)
        {
            int at = level * _w + w, wd = w * Days + d;
            return Able(w, s) && _at[(d * Hours + h) * _s + s] < 0
                   && ((_stationOk[at] >> s) & 1UL) != 0 && ((_dayOk[at] >> d) & 1) != 0 && ((_hourOk[at] >> h) & 1u) != 0 && ((_busy[wd] >> h) & 1u) == 0
                   && _dayH[wd] < RotaCatalogue.DayCap && _weekH[w] < _maxHours[at] && (_dayH[wd] > 0 || _daysOn[w] < _maxDays[at])
                   && RunBack(w, d, s, h) + RunOn(w, d, s, h + 1) < _shiftMost;
        }

        private bool CanTake(int level, int w, int d, int s, int x, int y)
        {
            int at = level * _w + w, wd = w * Days + d, len = y - x;
            uint window = ((1u << len) - 1u) << x;
            return Able(w, s) && ((_stationOk[at] >> s) & 1UL) != 0 && ((_dayOk[at] >> d) & 1) != 0
                   && (_hourOk[at] & window) == window && (_busy[wd] & window) == 0
                   && _dayH[wd] + len <= RotaCatalogue.DayCap && _weekH[w] + len <= _maxHours[at] && (_dayH[wd] > 0 || _daysOn[w] < _maxDays[at])
                   && RunBack(w, d, s, x) + RunOn(w, d, s, y) + len <= _shiftMost;
        }

        private bool Met(int w, ref RotaDemand q)
        {
            switch (q.Kind)
            {
                case RotaDemandKind.Hours:
                    return _weekH[w] >= q.A && (q.B <= 0 || _weekH[w] <= q.B);
                case RotaDemandKind.Days:
                    return q.A <= 0 || _daysOn[w] == q.A;
                case RotaDemandKind.FreeDays:
                    for (int d = 0; d < Days; d++)
                    {
                        if (((q.Mask >> d) & 1UL) != 0 && _dayH[w * Days + d] > 0)
                        {
                            return false;
                        }
                    }
                    return true;
                case RotaDemandKind.NoHours:
                    for (int d = 0; d < Days; d++)
                    {
                        if ((_busy[w * Days + d] & (uint)q.Mask) != 0)
                        {
                            return false;
                        }
                    }
                    return true;
                case RotaDemandKind.NoShiftKind:
                    return !(((q.Mask & 1UL) != 0 && _kindH[w * 2] > 0) || ((q.Mask & 2UL) != 0 && _kindH[w * 2 + 1] > 0));
                default:
                    for (int s = 0; s < _s; s++)
                    {
                        if (((q.Mask >> s) & 1UL) != 0 && _hoursAt[w * _s + s] > 0)
                        {
                            return true;
                        }
                    }
                    return false;
            }
        }

        // What somebody's unmet demands weigh, as the game weighs them against satisfaction.
        private int Unmet(int w)
        {
            RotaDemand[] demands = _p.Worker[w].Demands;
            int sum = 0, count = Math.Min(demands.Length, RotaCatalogue.DemandsMost);
            for (int i = 0; i < count; i++)
            {
                if (!Met(w, ref demands[i]))
                {
                    sum += RotaCatalogue.Weight(demands[i].Priority);
                }
            }
            return sum;
        }

        // How much a shift helps somebody's goals: hours towards their least, a day towards their number, a station asked for.
        private int Gain(int w, int d, int s, int len)
        {
            int gain = 0, lacking = _minHours[w] - _weekH[w];
            if (lacking > 0)
            {
                gain += _minWeight[w] * Math.Min(len, lacking) * 4;
            }
            if (_wantDays[w] > 0 && _dayH[w * Days + d] == 0)
            {
                gain += _daysOn[w] < _wantDays[w] ? _daysWeight[w] * 8 : -_daysWeight[w] * 8;
            }
            if (_onWeight[w] > 0 && ((_onMask[w] >> s) & 1UL) != 0)
            {
                bool has = false;
                for (int k = 0; k < _s && !has; k++)
                {
                    has = ((_onMask[w] >> k) & 1UL) != 0 && _hoursAt[w * _s + k] > 0;
                }
                gain += has ? 0 : _onWeight[w] * 8;
            }
            return gain;
        }
    }
}

using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The solver's way with a plan that asks for shift lengths (RotaShiftRule). Each day at each station is cut once into shifts (RotaShiftRules.Cover and
    /// Split): with "no gaps" every hour the station may be worked, back to back from the first; otherwise the wanted hours, widened where a shift would be
    /// shorter than the least. Each shift goes whole to one person who can take all of it, day by day, the least worked first, so the week reads as a table.
    /// Where the staff cannot take every shift, a second start leaves out the shifts worth least at each kind of station instead of whatever the week's end
    /// is left with, and it is kept unless it covers less; the hours left are gaps for the page to name. The cut is made once a start, so a later pass never
    /// moves a boundary. Cost: a station's day a step; grown arrays only.
    /// </summary>
    public sealed partial class RotaSolver
    {
        private int _pieces;
        private int[] _pieceFrom = new int[0], _pieceTo = new int[0], _pieceDay = new int[0], _pieceStation = new int[0], _pieceValue = new int[0];
        private int[] _laneFirst = new int[0];      // [lane + 1] the first shift of each day at each station, in the order of the week
        private bool[] _pieceLate = new bool[0];    // left to the end of each pass: one of the shifts worth least where the first start ran short
        private int[] _pool = new int[0];           // [station] the first station the same people can stand at
        private int[] _poolShort = new int[0];      // [station as pool] shifts the first start could not give anybody there
        private long[] _sortKey = new long[0];
        private int[] _sortPiece = new int[0];

        // The week cut into shifts, once a start: a day at a station at a time, in the order of the week.
        private void Pieces()
        {
            int lanes = Days * _s, most = lanes * Hours;
            if (_pieceFrom.Length < most)
            {
                _pieceFrom = new int[most];
                _pieceTo = new int[most];
                _pieceDay = new int[most];
                _pieceStation = new int[most];
                _pieceValue = new int[most];
                _pieceLate = new bool[most];
                _sortKey = new long[most];
                _sortPiece = new int[most];
            }
            _laneFirst = RotaProblem.Room(_laneFirst, lanes + 1);
            _pieces = 0;
            for (int lane = 0; lane < lanes; lane++)
            {
                int d = lane / _s, s = lane % _s;
                _laneFirst[lane] = _pieces;
                if (_p.Whole[s] || _need[lane] == 0)
                {
                    continue;
                }
                uint room = _p.Open.Length > lane ? _p.Open[lane] : 0u;
                uint cut = RotaShiftRules.Cover(_need[lane], room, _p.Shift);
                for (int h = 0; h < Hours;)
                {
                    if (((cut >> h) & 1u) == 0)
                    {
                        h++;
                        continue;
                    }
                    int a = h;
                    while (h < Hours && ((cut >> h) & 1u) != 0)
                    {
                        h++;
                    }
                    int n = RotaShiftRules.Split(h - a, _p.Shift, _tiles), at = a;
                    for (int k = 0; k < n; k++)
                    {
                        int value = 0;
                        for (int x = at; x < at + _tiles[k]; x++)
                        {
                            value += Math.Max(0, _p.Value[(d * Hours + x) * _s + s]);
                        }
                        _pieceFrom[_pieces] = at;
                        _pieceTo[_pieces] = at + _tiles[k];
                        _pieceDay[_pieces] = d;
                        _pieceStation[_pieces] = s;
                        _pieceValue[_pieces] = value;
                        _pieceLate[_pieces] = false;
                        _pieces++;
                        at += _tiles[k];
                    }
                }
            }
            _laneFirst[lanes] = _pieces;
            if (_second)
            {
                Late();
            }
        }

        // The second start: at each kind of station as many shifts as the first start could not give anybody, those worth least (where they are worth
        // the same, the last station's, the same hours on every day first), go to the end of each pass, so that what the staff cannot cover falls where
        // it costs least and the table stays regular.
        private void Late()
        {
            int n = 0;
            for (int i = 0; i < _pieces; i++)
            {
                int s = _pieceStation[i];
                if (_poolShort[_pool[s]] <= 0)
                {
                    continue;
                }
                _sortKey[n] = ((long)_pieceValue[i] << 32) | ((long)(RotaCatalogue.StationsMost - 1 - s) << 16) | ((long)_pieceFrom[i] << 8) | (long)_pieceDay[i];
                _sortPiece[n++] = i;
            }
            Array.Sort(_sortKey, _sortPiece, 0, n);
            for (int k = 0; k < n; k++)
            {
                int i = _sortPiece[k], pool = _pool[_pieceStation[i]];
                if (_poolShort[pool] > 0)
                {
                    _pieceLate[i] = true;
                    _poolShort[pool]--;
                }
            }
        }

        // Which stations the same people can stand at: one pool of them each, named by its first station.
        private void Pools()
        {
            _pool = RotaProblem.Room(_pool, _s);
            _poolShort = RotaProblem.Room(_poolShort, _s);
            for (int s = 0; s < _s; s++)
            {
                _pool[s] = s;
                for (int t = 0; t < s && _pool[s] == s; t++)
                {
                    int a = _canStart[s], b = _canStart[t], n = _canStart[s + 1] - a;
                    bool same = _pool[t] == t && n == _canStart[t + 1] - b;
                    for (int k = 0; same && k < n; k++)
                    {
                        same = _canList[a + k] == _canList[b + k];
                    }
                    _pool[s] = same ? t : s;
                }
            }
        }

        // One day at one station of a pass: its shifts still to give, those of the pass's early part or its late one; true if anything was placed.
        private bool TableLane(int level, int lane, bool late)
        {
            bool any = false;
            for (int i = _laneFirst[lane]; i < _laneFirst[lane + 1]; i++)
            {
                if (_pieceLate[i] == late && Unstaffed(i))
                {
                    any |= Tile(level, _pieceDay[i], _pieceStation[i], _pieceFrom[i], _pieceTo[i]);
                }
            }
            return any;
        }

        // Whether nobody stands at a shift's station in any of its hours yet.
        private bool Unstaffed(int piece)
        {
            int d = _pieceDay[piece], s = _pieceStation[piece];
            for (int h = _pieceFrom[piece]; h < _pieceTo[piece]; h++)
            {
                if (_at[(d * Hours + h) * _s + s] >= 0)
                {
                    return false;
                }
            }
            return true;
        }

        // After the first start: how many shifts each pool of stations was left with; true if any.
        private bool TableShort()
        {
            bool any = false;
            Array.Clear(_poolShort, 0, _s);
            for (int i = 0; i < _pieces; i++)
            {
                if (Unstaffed(i))
                {
                    _poolShort[_pool[_pieceStation[i]]]++;
                    any = true;
                }
            }
            return any;
        }

        // The second start is kept unless it covers less: its point is where the hours left fall, not how many.
        private static bool TableBetter(RotaPlan second, RotaPlan first)
        {
            return second.CoveredValue > first.CoveredValue
                   || (second.CoveredValue == first.CoveredValue && second.CoveredHours >= first.CoveredHours && second.UnmetWeight <= first.UnmetWeight);
        }

        // One shift of the table, hours x to y, to the person it suits best; false if nobody can take all of it.
        private bool Tile(int level, int d, int s, int x, int y)
        {
            int best = -1, bestGain = 0, bestFresh = 0, bestHours = 0, bestSame = 0, len = y - x;
            for (int i = _canStart[s]; i < _canStart[s + 1]; i++)
            {
                int w = _canList[i];
                if (!CanTake(level, w, d, s, x, y))
                {
                    continue;
                }
                // What their goals gain, then somebody not at work that day, then the least worked this week (the load shares out), then whoever stood here the day before.
                int gain = Gain(w, d, s, len), fresh = _dayH[w * Days + d] == 0 ? 1 : 0, hours = _weekH[w], same = d > 0 && _pos[w * Cells + (d - 1) * Hours + x] == s ? 1 : 0;
                bool better = best < 0 || gain > bestGain
                    || (gain == bestGain && (fresh > bestFresh || (fresh == bestFresh && (hours < bestHours || (hours == bestHours && (same > bestSame
                        || (same == bestSame && Cheaper(w, best, s))))))));
                if (better)
                {
                    best = w;
                    bestGain = gain;
                    bestFresh = fresh;
                    bestHours = hours;
                    bestSame = same;
                }
            }
            if (best < 0)
            {
                return false;
            }
            for (int h = x; h < y; h++)
            {
                Assign(best, d * Hours + h, s);
            }
            return true;
        }
    }
}

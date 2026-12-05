
namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The solver's way with a plan that asks for shift lengths (RotaShiftRule): with "no gaps" a day's uncovered hours are cut into back to back shifts from the first of
    /// them (RotaShiftRules.Split) and each shift goes to one person who can take all of it, the least worked first, so the week reads as a table; whoever cannot take a
    /// whole shift leaves its hours uncovered, for the page to say. Without "no gaps" the usual placing runs with the shortest and the longest shift as limits.
    /// </summary>
    public sealed partial class RotaSolver
    {
        // One day at one station; true if anything was placed.
        private bool TableLane(int level, int d, int s)
        {
            int lane = d * _s + s;
            if (_p.Whole[s] || _need[lane] == 0)
            {
                return false;
            }
            if (!_noGaps)
            {
                return Lane(level, d, s, level > 0);
            }
            bool any = false;
            uint need = _need[lane];
            for (int h = 0; h < Hours;)
            {
                if (((need >> h) & 1u) == 0)
                {
                    h++;
                    continue;
                }
                int a = h;
                while (h < Hours && ((need >> h) & 1u) != 0)
                {
                    h++;
                }
                int n = RotaShiftRules.Split(h - a, _p.Shift, _tiles), at = a;
                for (int k = 0; k < n; k++)
                {
                    any |= Tile(level, d, s, at, at + _tiles[k]);
                    at += _tiles[k];
                }
            }
            return any;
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

        // Whether the hours uncovered around a stretch could all be cut into shifts as long as the least asked for.
        private bool Fits(uint need, int a, int b)
        {
            int from = a, to = b;
            while (from > 0 && ((need >> (from - 1)) & 1u) != 0)
            {
                from--;
            }
            while (to < Hours && ((need >> to) & 1u) != 0)
            {
                to++;
            }
            return RotaShiftRules.Fits(to - from, _p.Shift);
        }
    }
}

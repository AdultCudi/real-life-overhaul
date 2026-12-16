using System;

namespace RealLifeOverhaul.Uptown
{
    /// <summary>
    /// Uptown's and Cedar Heights' height zones (a player, 23 Nov 2026: "a high-rise might stand right next to several low-rise
    /// buildings, creating a disjointed visual experience ... could you implement specific height restrictions for some areas, while
    /// allowing for super-tall skyscrapers in others?"). Every block of the band has a tier, Low, Mid, High or Tower, by its
    /// distance from Summit Tower's block, the way a real city's skyline falls away from its middle; Cedar Heights, the working and
    /// middle class district, never rises above Mid, the ring round the band is Low, and no block stands more than one tier
    /// above its neighbour. A tier has two figures: the height in metres its buildings' looks keep to (the look pick,
    /// FrontageRules and SouthRules, taking the game's own designs under it) and the storeys the construction game allows on
    /// its lots (PlansRules.HeightLimit, the elected government's code or this, whichever is lower). A block this does not
    /// know, or the option off, has no zone: 0, the pick and the code as they were. Fixed data, the same on every machine and
    /// in every version, so nothing is saved: a building's recorded look is never changed by it. Game-free (EconomyCheck's
    /// HeightChecks). A district a later update adds gives this a row of its own: the table is by block.
    /// COST: nothing per frame; the table is worked out once, on the first answer, and every answer is a lookup.
    /// </summary>
    public static class HeightRules
    {
        public const int Low = 0;       // the ring and the blocks far from the tower
        public const int Mid = 1;
        public const int High = 2;
        public const int Tower = 3;     // round Summit Tower
        public const int Tiers = 4;

        public const int TowerRow = 1;          // the tower point: Summit Tower's own block, row 1, column 11 (block 111), whichever block its works take
        public const int TowerColumn = 11;
        public const float TowerWithin = 100f;  // m from the tower point to a block's middle: Tower
        public const float HighWithin = 200f;   // ... High
        public const float MidWithin = 340f;    // ... Mid; beyond it, Low
        public const int CedarMost = Mid;       // Cedar Heights is never taller than this
        public const float StoreyHeight = 3.6f; // m a storey of a design's height (Construction's BuildCatalogue.StoreyHeight; EconomyCheck holds the two together)
        public const int CodeMost = 12;         // storeys: the building code's own most in the band (BuildCatalogue.UptownHeightLimit; the check holds the two together)

        /// <summary>
        /// The height in metres a tier's looks keep to, from the census of the game's 536 designs (Census/design-fronts-3682.json): Low keeps
        /// the small shops' skyline (the median of sizes A, B and F, and nearly all of H and I, and five storeys of the construction game's
        /// count), Mid most of B, C and F and half the offices of L and N, High the landmark tower's own design (48.5 m) and most of K and
        /// L, Tower 20 of 26 M and 17 of 22 K.
        /// </summary>
        private static readonly float[] CapOfTier = { 19.5f, 34f, 52f, 90f };

        private static readonly string[] NameKeys =
        {
            "reallife_bld_zone_low", "reallife_bld_zone_mid", "reallife_bld_zone_high", "reallife_bld_zone_tower"
        };

        private const int GridRows = LayoutRules.Rows + 2;         // rows 0 to 4: row 0 is 1st Avenue's south side, row 4 the ring north of Crest Avenue
        private const int GridColumns = LayoutRules.Columns + 2;   // columns 0 to 19: the ring's two columns among them
        private static int[,] _tiers;

        /// <summary>The metres a tier's looks keep to.</summary>
        public static float Cap(int tier)
        {
            return CapOfTier[Math.Max(Low, Math.Min(Tower, tier))];
        }

        /// <summary>The storeys the construction game allows on a tier's lots: its metres in storeys, never above the building code's own most.</summary>
        public static int Storeys(int tier)
        {
            return Math.Min(CodeMost, (int)Math.Floor(Cap(tier) / StoreyHeight));
        }

        /// <summary>The text key of a tier's name ("Low rise block", "Mid rise block", "High rise block", "Tower district").</summary>
        public static string NameKey(int tier)
        {
            return NameKeys[Math.Max(Low, Math.Min(Tower, tier))];
        }

        /// <summary>True for a block of the band or its ring, the blocks this has a tier for.</summary>
        public static bool Knows(int row, int column)
        {
            return (row >= 1 && row <= LayoutRules.Rows && column >= 1 && column <= LayoutRules.Columns) || LayoutRules.IsRing(row, column);
        }

        /// <summary>The tier of a block by its row and column; Low for a block this does not know.</summary>
        public static int Tier(int row, int column)
        {
            if (!Knows(row, column))
            {
                return Low;
            }
            Table();
            return _tiers[row, column];
        }

        /// <summary>The tier of a block given as Row * 100 + Column (a lot's Block).</summary>
        public static int TierOfBlock(int block)
        {
            return Tier(block / 100, block % 100);
        }

        /// <summary>The metres the looks of a block's buildings keep to; 0 for a block this does not know (no zone).</summary>
        public static float CapOfBlock(int block)
        {
            return Knows(block / 100, block % 100) ? Cap(TierOfBlock(block)) : 0f;
        }

        /// <summary>The storeys the construction game allows on a block's lots; 0 for a block this does not know (no zone).</summary>
        public static int StoreysOfBlock(int block)
        {
            return Knows(block / 100, block % 100) ? Storeys(TierOfBlock(block)) : 0;
        }

        /// <summary>
        /// The block a point on the ground (m) is in, as Row * 100 + Column: the band's, its ring's, and for ground south of 1st Avenue's
        /// north pavement the row-1 block above it (the avenue's south row stands against it); 0 for a point beyond the ring.
        /// </summary>
        public static int BlockAt(float x, float z)
        {
            int column = (int)Math.Floor((x - LayoutRules.StreetFirstX) / LayoutRules.StreetPitch) + LayoutRules.FirstColumn;
            int row = z < LayoutRules.FirstAvenueZ ? 1 : (int)Math.Floor((z - LayoutRules.FirstAvenueZ) / LayoutRules.AvenuePitch) + 1;
            return Knows(row, column) ? row * 100 + column : 0;
        }

        // ---- the soft cap: a lot is never left unbuilt for want of a design under its cap

        /// <summary>The passes a pick makes: one with no cap, five with one (the cap, then 1.25, 1.5 and twice it, then none).</summary>
        public static int Passes(float cap)
        {
            return cap > 0f ? 5 : 1;
        }

        /// <summary>The cap of a pick's pass (0 to <see cref="Passes"/> less one): 0 means no cap.</summary>
        public static float Relax(float cap, int pass)
        {
            if (cap <= 0f)
            {
                return 0f;
            }
            switch (pass)
            {
                case 0:
                    return cap;
                case 1:
                    return cap * 1.25f;
                case 2:
                    return cap * 1.5f;
                case 3:
                    return cap * 2f;
                default:
                    return 0f;
            }
        }

        // What a pick weighs where no low design is whole (FrontageRules.Plan takes the design with the least of it): a cap a quarter over the block's own is 1. A blank
        // wall on a road weighs more than any cap, an end nothing can dress beside an open lot and a hole in a street's front each a little more than that quarter.
        public const float BlankRoad = 9f;
        public const float BlankEnd = 1.5f;
        public const float Hole = 1.5f;

        /// <summary>What the cap of a pick's pass weighs against a blank wall or a hole: nothing for the block's own, more the softer it is.</summary>
        public static float Softness(int pass)
        {
            return pass <= 0 ? 0f : pass == 1 ? 1f : pass == 2 ? 2f : pass == 3 ? 4f : 8f;
        }

        /// <summary>
        /// The height a design has in a zone: the building's own, without what stands on its roof (a water tank, a mast, a sign), as a city's height rules
        /// measure one; the game's census of the designs and the game itself agree on this figure, where the whole height takes in the roof in the game alone.
        /// </summary>
        public static float Of(NewBuildings.DesignEntry d)
        {
            return d == null ? 0f : d.BoxTop > 0f ? d.BoxTop : d.Height;
        }

        // ---- the table

        private static void Table()
        {
            if (_tiers != null)
            {
                return;
            }
            var t = new int[GridRows, GridColumns];
            for (int row = 1; row < GridRows; row++)
            {
                for (int column = 0; column < GridColumns; column++)
                {
                    if (!Knows(row, column) || LayoutRules.IsRing(row, column))
                    {
                        continue;
                    }
                    double dx = (column - TowerColumn) * (double)LayoutRules.StreetPitch, dz = (row - TowerRow) * (double)LayoutRules.AvenuePitch;
                    double away = Math.Sqrt(dx * dx + dz * dz);
                    int tier = away <= TowerWithin ? Tower : away <= HighWithin ? High : away <= MidWithin ? Mid : Low;
                    t[row, column] = DistrictSplit.OfColumn(column) == DistrictSplit.CedarHeights ? Math.Min(tier, CedarMost) : tier;
                }
            }
            // No block stands more than one tier above one it touches: a block is lowered to its lowest neighbour's tier plus one, until none changes
            // (Cedar Heights' cap at Mid lowers the Uptown blocks along 5th Street that would otherwise stand two tiers above it).
            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int row = 1; row < GridRows; row++)
                {
                    for (int column = 0; column < GridColumns; column++)
                    {
                        if (!Knows(row, column))
                        {
                            continue;
                        }
                        int lowest = Tower;
                        lowest = Math.Min(lowest, Neighbour(t, row - 1, column));
                        lowest = Math.Min(lowest, Neighbour(t, row + 1, column));
                        lowest = Math.Min(lowest, Neighbour(t, row, column - 1));
                        lowest = Math.Min(lowest, Neighbour(t, row, column + 1));
                        if (t[row, column] > lowest + 1)
                        {
                            t[row, column] = lowest + 1;
                            changed = true;
                        }
                    }
                }
            }
            _tiers = t;
        }

        // A neighbouring block's tier; Tower (no limit) for ground that is no block, and for the avenue's first row (row 0, 1st Avenue's south).
        private static int Neighbour(int[,] t, int row, int column)
        {
            return row >= 1 && row < GridRows && column >= 0 && column < GridColumns && Knows(row, column) ? t[row, column] : Tower;
        }
    }
}

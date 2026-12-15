using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Amenities
{
    /// <summary>A square of ground the game's own pedestrians stand and talk in at a park, a court or a plaza, and what must still stand for it.</summary>
    public sealed class CrowdSquare
    {
        public string Name;
        public int Plot;                 // the index of the plot in AmenityRules.Plots
        public float X, Z;               // m: its middle on the ground
        public float Width, Depth;       // m: along x and along z (a yaw of 0)
        public AmenityPiece[] Anchors;   // the pieces that make it a court, a seat or a plaza: it is empty ground once one has given way
    }

    /// <summary>
    /// The people at the amenities (design 5.1 item 4), game-free: which squares of the parks, courts and plazas have people in them, and when. The game's
    /// own pedestrians stand in a square (the game's StationaryAiSpawner, as Birchwood's campus and the landmarks do), in the evening on a school day
    /// and from the morning at the weekend, near the player only, the nearest few. A court's people are those the player would see playing, a pocket
    /// green's two benches have someone on them, a landmark square's plaza is a place to meet. A square stands only while every piece that makes it
    /// stands: land somebody has takes the square with it. No Unity or game types: checked offline (EconomyCheck's HoopsChecks.cs). COST: made once;
    /// a choice is a loop over twelve squares, made once a second by the director.
    /// </summary>
    public static class AmenityCrowds
    {
        public const int ZonesMost = 4;           // squares with people at once: the game's pedestrians are wanted elsewhere too
        public const float Near = 220f;           // m from the player within which a square has people: farther off, none are put there
        public const int WeekdayFrom = 16;        // the hour from which people come on a school day
        public const int WeekendFrom = 9;         // ... and at the weekend
        public const int Until = 21;              // the hour they have all gone home
        public const float CourtWidth = 8f;       // m: the people's square at a court, between the hoops and clear of the fence
        public const float CourtClear = 3f;       // m of the court's length kept clear at each hoop
        public const float SeatWidth = 3f;        // m: the people's square between a pocket green's two benches
        public const float SeatDepth = 3.4f;
        public const float PlazaClear = 1.5f;     // m inside a plaza's edge the people's square begins
        public const float GroundMargin = 0.5f;   // m the pedestrians' walking ground reaches past a square: the game's zone finds its mesh within 2 m of a point of the square

        private static List<CrowdSquare> _squares;

        /// <summary>Every square, in a fixed order (the plots' order); the plots without a place for people have none.</summary>
        public static IReadOnlyList<CrowdSquare> Squares
        {
            get
            {
                if (_squares == null)
                {
                    _squares = Make();
                }
                return _squares;
            }
        }

        /// <summary>True in the hours people are out: 16:00 to 21:00 on a school day (days run from a Monday as day 1), 9:00 to 21:00 on a Saturday or Sunday.</summary>
        public static bool Open(int day, int hour)
        {
            int d = ((day % 7) + 7) % 7;   // 6 a Saturday, 0 a Sunday
            bool weekend = d == 6 || d == 0;
            return hour >= (weekend ? WeekendFrom : WeekdayFrom) && hour < Until;
        }

        /// <summary>
        /// The squares that have people now, as a bit for each (a mask over <see cref="Squares"/>): the open hours only, only the squares whose pieces
        /// all stand (<paramref name="stands"/>), only within <see cref="Near"/> of the player, the nearest <see cref="ZonesMost"/>.
        /// </summary>
        public static int Choose(bool open, float playerX, float playerZ, Func<AmenityPiece, bool> stands)
        {
            if (!open)
            {
                return 0;
            }
            IReadOnlyList<CrowdSquare> all = Squares;
            int mask = 0;
            for (int taken = 0; taken < ZonesMost; taken++)
            {
                int best = -1;
                float bestSquare = Near * Near;
                for (int i = 0; i < all.Count; i++)
                {
                    if ((mask & (1 << i)) != 0 || !Stands(all[i], stands))
                    {
                        continue;
                    }
                    float dx = all[i].X - playerX, dz = all[i].Z - playerZ, square = dx * dx + dz * dz;
                    if (square < bestSquare)
                    {
                        bestSquare = square;
                        best = i;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                mask |= 1 << best;
            }
            return mask;
        }

        /// <summary>
        /// The rectangle of pedestrians' walking ground a square needs, along the world's axes: the square and <see cref="GroundMargin"/>. The game's zone puts a person only
        /// where its pedestrian mesh lies within 2 m of a random point of the zone (decompiled AiSpawnerZone.GetPosition), so a square off that mesh stays empty.
        /// </summary>
        public static void Ground(CrowdSquare square, out float x0, out float z0, out float x1, out float z1)
        {
            x0 = square.X - square.Width * 0.5f - GroundMargin;
            x1 = square.X + square.Width * 0.5f + GroundMargin;
            z0 = square.Z - square.Depth * 0.5f - GroundMargin;
            z1 = square.Z + square.Depth * 0.5f + GroundMargin;
        }

        /// <summary>True while every piece that makes the square stands.</summary>
        public static bool Stands(CrowdSquare square, Func<AmenityPiece, bool> stands)
        {
            for (int i = 0; i < square.Anchors.Length; i++)
            {
                if (!stands(square.Anchors[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private static List<CrowdSquare> Make()
        {
            var made = new List<CrowdSquare>(12);
            IReadOnlyList<AmenityPlot> plots = AmenityRules.Plots;
            for (int p = 0; p < plots.Count; p++)
            {
                AmenityPlot plot = plots[p];
                switch (plot.Kind)
                {
                    case AmenityKind.Court:
                        AddCourt(made, plot, p);
                        break;
                    case AmenityKind.Pocket:
                        AddSeat(made, plot, p);
                        break;
                    case AmenityKind.Square:
                        AddPlaza(made, plot, p);
                        break;
                }
            }
            return made;
        }

        // Between the two hoops, clear of each, as wide as the court less its edges: the people playing.
        private static void AddCourt(List<CrowdSquare> into, AmenityPlot plot, int index)
        {
            var hoops = new List<AmenityPiece>(2);
            var courts = new List<AmenityPiece>(2);
            foreach (AmenityPiece piece in plot.Pieces)
            {
                if (piece.Kind == AmenityPieceKind.Hoop)
                {
                    hoops.Add(piece);
                }
                else if (piece.Kind == AmenityPieceKind.Court)
                {
                    courts.Add(piece);
                }
            }
            if (hoops.Count != 2 || courts.Count != 2)
            {
                return;
            }
            float depth = Math.Abs(hoops[0].Z - hoops[1].Z) - 2f * CourtClear;
            var anchors = new List<AmenityPiece>(4);
            anchors.AddRange(hoops);
            anchors.AddRange(courts);
            into.Add(new CrowdSquare
            {
                Name = plot.Id + " court", Plot = index, X = (hoops[0].X + hoops[1].X) * 0.5f, Z = (hoops[0].Z + hoops[1].Z) * 0.5f,
                Width = CourtWidth, Depth = Math.Max(2f, depth), Anchors = anchors.ToArray()
            });
        }

        // Between a pocket green's two benches, which face each other: the people sitting and talking.
        private static void AddSeat(List<CrowdSquare> into, AmenityPlot plot, int index)
        {
            var benches = new List<AmenityPiece>(2);
            foreach (AmenityPiece piece in plot.Pieces)
            {
                if (piece.Kind == AmenityPieceKind.Bench)
                {
                    benches.Add(piece);
                }
            }
            if (benches.Count != 2)
            {
                return;
            }
            into.Add(new CrowdSquare
            {
                Name = plot.Id + " seat", Plot = index, X = (benches[0].X + benches[1].X) * 0.5f, Z = (benches[0].Z + benches[1].Z) * 0.5f,
                Width = SeatWidth, Depth = SeatDepth, Anchors = benches.ToArray()
            });
        }

        // A landmark square's plaza, round the statue, the fountain or the maple the paths meet at.
        private static void AddPlaza(List<CrowdSquare> into, AmenityPlot plot, int index)
        {
            AmenityPiece middle = null;
            foreach (AmenityPiece piece in plot.Pieces)
            {
                bool centre = piece.Kind == AmenityPieceKind.Statue || piece.Kind == AmenityPieceKind.Fountain
                              || (piece.Kind == AmenityPieceKind.Tree && piece.Variant == 4);
                if (centre)
                {
                    middle = piece;
                    break;
                }
            }
            if (middle == null)
            {
                return;
            }
            float half = middle.Kind == AmenityPieceKind.Fountain ? AmenityRules.FountainPlaza : middle.Kind == AmenityPieceKind.Statue ? AmenityRules.StatuePlaza
                : AmenityRules.LawnHub + 0.9f;
            float side = 2f * (half - PlazaClear);
            into.Add(new CrowdSquare
            {
                Name = plot.Id + " plaza", Plot = index, X = middle.X, Z = middle.Z, Width = side, Depth = side, Anchors = new[] { middle }
            });
        }
    }
}

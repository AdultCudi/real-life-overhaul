using System;

namespace RealLifeOverhaul.Universities
{
    /// <summary>The parts of Standing a university's results touch, as the university names them (Wiring/Wiring.UniversityLinks maps each to the game's Standing).</summary>
    public enum UniPart
    {
        Neighbourhood = 0,
        Customers = 1,
        Workers = 2,
        Integrity = 3
    }

    /// <summary>
    /// What the universities ask of the rest of the mod, each with a default so the folder works alone; Wiring/Wiring.UniversityLinks fills them: the
    /// city's students (the living population), the player's Teaching and degrees (Careers), Standing (Fame), the desk sessions' registry. Each is
    /// asked on a day's pass, a page or a click, never per frame, and a fault in one answers its default.
    /// </summary>
    public static class UniversityBridges
    {
        /// <summary>The city's living students (the population's); the pool is never fewer than <see cref="UniversityRules.PoolLeast"/>. Default: none.</summary>
        public static Func<int> Students;

        /// <summary>The player's Teaching points, 0 to 100 (the Teaching degree, the PGCE and tutoring raise them). Default: none.</summary>
        public static Func<int> TeachingPoints;

        /// <summary>The player lectured so many minutes: Teaching is learned from it. Default: nothing.</summary>
        public static Action<int> Taught;

        /// <summary>True when the player holds a bachelor's degree or better. Default: no.</summary>
        public static Func<bool> Degree;

        /// <summary>The pupils of the schools the player owns (the schools'): they lift the intake of the player's universities. Default: none.</summary>
        public static Func<int> Feeder;

        /// <summary>The council's money for universities (Civic's grants lever, as the schools read it): +1 more, -1 less, 0 as the city came. Default: 0.</summary>
        public static Func<int> Council;

        /// <summary>
        /// A part of Standing moved by points in a district (the district's own id; null for the city), the district named for the neighbourhood. Answers the points
        /// Standing really took (none while Standing is off, less at the day's most or at either end of the scale). Default: nothing moves.
        /// </summary>
        public static Func<UniPart, int, string, int> Standing;

        /// <summary>What the papers made of it, in tenths of a point of recognition. Answers the tenths really added (none at the press's cap). Default: nothing.</summary>
        public static Func<int, int> Press;

        /// <summary>The desk sessions' kinds put into their registry (true) while the universities run and taken out (false) when they stop. Default: nothing.</summary>
        public static Action<bool> Kinds;

        public static int StudentsNow() => Ask(Students);

        public static int TeachingNow() => Math.Max(0, Math.Min(100, Ask(TeachingPoints)));

        public static int FeederNow() => Math.Max(0, Ask(Feeder));

        public static int CouncilNow() => Math.Max(-1, Math.Min(1, Ask(Council)));

        public static bool DegreeNow()
        {
            try
            {
                return Degree != null && Degree();
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static int Ask(Func<int> bridge)
        {
            try
            {
                return bridge != null ? bridge() : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static void Reset()
        {
            Students = null;
            TeachingPoints = null;
            Taught = null;
            Degree = null;
            Feeder = null;
            Council = null;
            Standing = null;
            Press = null;
            Kinds = null;
        }
    }
}

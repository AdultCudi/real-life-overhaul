using System.Collections.Generic;

namespace RealLifeOverhaul.Universities
{
    /// <summary>What a university puts weight on: the charter's choice, changed each term at the term board.</summary>
    public enum UniFocus
    {
        Teaching = 0,
        Research = 1,
        Careers = 2
    }

    /// <summary>How the examiners mark: strict, fair or generous (generous lifts results and risks an audit of grade inflation).</summary>
    public enum UniMarking
    {
        Strict = 0,
        Fair = 1,
        Generous = 2
    }

    /// <summary>The council's accreditation of a university after a results day.</summary>
    public enum UniAccreditation
    {
        None = 0,
        Full = 1,
        Provisional = 2,
        Probation = 3
    }

    /// <summary>
    /// One university as the save keeps it. Money is whole money at the start's prices (Core/Prices turns it into today's when it is shown or
    /// charged); the name in tenths of a point (0 to 1000), so a day's drift is never lost to rounding. The player's own are made from an academy
    /// at its charter and are named by the academy's place key (street and number), never the building object.
    /// </summary>
    public sealed class UniFile
    {
        public string Place = string.Empty;   // the academy's place key (PlaceRules.Key); the league's own files are "#" and their number (UniversityLeague.PlaceOf)
        public int Chartered;                 // the day it was chartered; 0 when it is not (a file kept after a withdrawal reads 0)
        public int Focus;                     // UniFocus
        public int Places;                    // places the owner offers (the staff's own cap is applied on top)
        public int Students;                  // students this term
        public int Waiting;                   // applicants turned away this term
        public int Fee;                       // a student's day, whole money at the start's prices
        public int Staff;                     // the academy's staff, read from the game once a day
        public int Skill;                     // their skill, 0 to 100, read from the game
        public int Head;                      // the dean's teaching, 0 to 100: the player's Teaching points and this term's lectures
        public int Scholar;                   // per cent of places given as scholarships
        public int Marking = (int)UniMarking.Fair;
        public int Name = UniversityRules.StartName;   // tenths of a point, 0 to 1000
        public int Results = -1;              // the last results day's: per cent of good degrees, -1 before the first
        public int Earned = -1;               // what its teaching and intake earned that day, without marking and luck
        public int Accreditation;             // UniAccreditation of the last results day
        public int Probation;                 // results days in a row on probation
        public int Lecture;                   // minutes the dean lectured this term
        public int BoardTerm = -1;            // the term the term board was last held for
        public int Term = -1;                 // the term the students were last admitted for
        public int Year;                      // the year of the last results day
        public int ResultsOn;                 // the day of it
        public int GraduatedYear;             // the year whose graduation day was held
        public int Audit;                     // the year an audit of grade inflation found it out; 0 none
        public int Gone;                      // days in a row its academy was not found
        public int StandNeighbourhood, StandCustomers, StandPress, StandIntegrity;   // what the last results day moved in Standing (the figures applied)
        public long Cash;                     // a league university's account at the start's prices (the player's is the game's own books)
        public int Rank, Rivals;              // its place in the league on the last results day, and how many were ranked then; 0 before the first
        public int Feed;                      // pupils of the player's own schools this day (read from the game, never saved): they lift the intake

        /// <summary>True while it holds a charter.</summary>
        public bool Active => Chartered > 0;

        /// <summary>True for one of the city's own universities (the league's), never the player's.</summary>
        public bool InLeague => Place.Length > 0 && Place[0] == '#';
    }

    /// <summary>One of the player's academies as the game shows it today, read once a day or on a click (never kept in a save).</summary>
    public sealed class UniAcademy
    {
        public string Place = string.Empty, Name = string.Empty, Street = string.Empty, District = string.Empty;
        public int Number;
        public int Staff, Skill;        // employees assigned to it, and their main skill's mean, 0 to 100
        public int OpenDays;            // days since it started; 0 when not known
    }

    /// <summary>One thing the City Ledger may print about the universities, kept a few days: what happened, where, and the figures that fill its piece.</summary>
    public struct UniNews
    {
        public int Day;       // the morning's paper it is printed in
        public int Kind;      // UniversityLeague.News...
        public string Place;  // the university's place key ("#n" for the league's)
        public int Value, Other, Count;
    }

    /// <summary>
    /// The universities as one save keeps them: a file for each academy of the player's that was ever chartered, the city's five other universities (the
    /// league, made from the catalogue at the first day's pass and kept after), the news for the City Ledger and the passes' days.
    /// </summary>
    public sealed class UniState
    {
        public readonly List<UniFile> Files = new List<UniFile>(4);
        public UniFile[] League;       // the city's universities by catalogue number; null until the first day's pass
        public readonly List<UniNews> News = new List<UniNews>(8);
        public readonly int[] LeagueFlags = new int[UniversityLeague.Count];   // what the last day's pass did to each league university (never saved)
        public int Opened;             // the first day any university was chartered in this save; 0 before
        public int LastDay;            // the day of the last day's pass
        public readonly Dictionary<string, int> OfferToldDay = new Dictionary<string, int>(4, System.StringComparer.Ordinal);   // an academy's place: the day it was last told it may charter

        /// <summary>The player's file of an academy, chartered or not; null when none. A league place ("#n") finds the league's own.</summary>
        public UniFile Find(string place)
        {
            int id = UniversityLeague.IdOf(place);
            if (id >= 0)
            {
                return League != null ? League[id] : null;
            }
            for (int i = 0; i < Files.Count; i++)
            {
                if (string.Equals(Files[i].Place, place, System.StringComparison.Ordinal))
                {
                    return Files[i];
                }
            }
            return null;
        }

        /// <summary>
        /// A new place's file added. The line keeps <see cref="UniversityStore.FilesMost"/> files, so past it the oldest file that holds no charter gives its room:
        /// no charter is lost at a save for being the one after the last.
        /// </summary>
        public void AddFile(UniFile made)
        {
            for (int i = 0; Files.Count >= UniversityStore.FilesMost && i < Files.Count; i++)
            {
                if (!Files[i].Active)
                {
                    Files.RemoveAt(i);
                    break;
                }
            }
            Files.Add(made);
        }

        /// <summary>The chartered file of an academy; null when it holds no charter.</summary>
        public UniFile Charter(string place)
        {
            UniFile f = Find(place);
            return f != null && f.Active ? f : null;
        }
    }
}

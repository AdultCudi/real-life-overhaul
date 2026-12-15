using System;
using BigAmbitions.DayNightCycle;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>What a city policy sets now, for any other feature to read: free to read, and neutral while civic life is off or the lever stands where the city came.</summary>
    public static class CivicPolicy
    {
        private static readonly int[] None = new int[CivicCatalogue.Levers];
        private static int[] _levers = None;

        /// <summary>Raised (on the main thread, from an hourly tick or a button) when any lever has moved.</summary>
        public static event Action Changed;

        /// <summary>Where a lever stands now: -1, 0 or 1.</summary>
        public static int Position(Lever lever)
        {
            return _levers[(int)lever];
        }

        public static float PoliceScale => CivicCatalogue.PoliceScale(Position(Lever.Policing));

        /// <summary>What city policy adds to (or takes off) each parking ticket now, at today's prices; 0 with civic life off.</summary>
        public static int TicketExtra => CivicCatalogue.TicketExtraNow(Position(Lever.Parking));
        public static float CrimeScale => CivicCatalogue.CrimeScale(Position(Lever.Policing), Position(Lever.NightLife));
        public static float FineScale => CivicCatalogue.FineScale(Position(Lever.Traffic));
        /// <summary>How much more (or less) likely a traffic offence is to be noticed.</summary>
        public static float EnforcementScale => Position(Lever.Traffic) > 0 ? 1.3f : Position(Lever.Traffic) < 0 ? 0.75f : 1f;
        public static float AccidentScale => CivicCatalogue.AccidentScale(Position(Lever.Traffic));
        public static float ServiceScale => CivicCatalogue.ServiceScale(Position(Lever.Transit));
        public static float EventScale => CivicCatalogue.EventScale(Position(Lever.Events));
        public static int ClosingHour => CivicCatalogue.ClosingHour(Position(Lever.NightLife));
        public static float SiteSpeed => CivicCatalogue.SiteSpeed(Position(Lever.Permits));

        /// <summary>Civic life's own: the levers as the effects now apply them (the state's array), or null for none.</summary>
        internal static void Publish(int[] levers)
        {
            _levers = levers ?? None;
            try
            {
                Changed?.Invoke();
            }
            catch (Exception e)
            {
                CivicDirector.Logger?.Error(e);
            }
        }
    }

    /// <summary>What civic life asks of features outside this folder: delegates with defaults that work without them, set by Wiring/CivicLinks.</summary>
    public static class CivicBridges
    {
        /// <summary>The building trades' "Work here" at a site's notice (BuildTrades/SiteWork), by the site's id; default: none, and no button.</summary>
        public static Func<int, Entities.DialogEntry> SiteWork;

        public static Func<bool> CriminalRecord;   // default: nobody has one
        public static Func<int> Reputation;        // the player's standing, -100 to 100; default: 0

        /// <summary>What the player's following on social media adds to their endorsement, before the cap. Default: nothing.</summary>
        public static Func<float> Following;

        /// <summary>Social media's mood about the city's running, points of the mayor's approval a day (one at most either way). Default: none.</summary>
        public static Func<float> Mood;

        /// <summary>True while something large is on in the street near the player. Default: an accident scene or a crime scene of this mod.</summary>
        public static Func<bool> LargeScene;

        public static Func<bool> WeatherStopsWork;   // default: the game's rain

        /// <summary>Prints a story (two locale keys: headline, body). Default: the headline as a notification.</summary>
        public static Action<string, string> News;

        /// <summary>Starts a labouring shift at a site. Default: none, and the offer is not made.</summary>
        public static Func<Vector3, bool> Labouring;

        public static Func<int> CityPeopleOut;   // city life's people out; default: 0

        /// <summary>Set by a feature that multiplies its own fines by CivicPolicy.FineScale: civic life then leaves fines alone.</summary>
        public static bool FinesScaledAtSource;

        /// <summary>Set by a feature that applies the subway fare change itself: civic life then leaves subway fares alone.</summary>
        public static bool FaresScaledAtSource;

        /// <summary>The raise agreed for an employee (by the game's id) on top of the game's wage, money an hour. Default: none (Economy/Company sets it).</summary>
        public static Func<string, float> Raise;

        /// <summary>The bank entry a day pass gives the game's subway fare back under: such a ride is not a fare paid, so the policy's change is not charged on it.</summary>
        public const string FareGivenBack = "reallife_transaction_subway_pass";

        // What running for office asks; Standing's figures are 0 to 100.
        public static Func<int> Economy;        // 0 a boom, 1 steady, 2 a slowdown, 3 a recession; default: steady
        public static Func<int> Influence;      // the player's weight with the council; default: 0
        public static Func<int> Recognition;    // how well the city knows the player; default: 0
        public static Func<int> Integrity;      // what the city makes of the player's integrity; default: 50
        public static Func<bool> Convicted;     // a conviction that still counts
        public static Func<bool> CaseOpen;      // a case before the court
        public static Func<bool> Landlord;      // the player lets property: a vote on rent is a conflict of interest

        /// <summary>Something the player did in politics moves Standing: integrity points, and tenths of a point of recognition from the press. Default: nothing.</summary>
        public static Action<int, int> StandingMoved;

        /// <summary>Opens a case in court on a summons: 0 campaign finance, 1 misconduct in public office; the amount involved. Its number, or 0 with no court.</summary>
        public static Func<int, int, int> FileCase;

        /// <summary>A moment of the campaign or the office the player may post about on social media: what (CivicOffice.Post*) and a name. Default: none.</summary>
        public static Action<int, string> CampaignPost;

        /// <summary>A district's adult residents, by its id (the living population): its electorate; -1 for none, and the floor space's guess stands. Default: none.</summary>
        public static Func<string, int> Adults;

        /// <summary>
        /// The council's taxes from the city's people against the anchor day's, thousandths (the living population); 0 for none, and the revenue is the
        /// electorate's as before. Default: none.
        /// </summary>
        public static Func<int> Taxes;

        /// <summary>Points of the mayor's approval from the residents' satisfaction against the anchor day's (the living population). Default: none.</summary>
        public static Func<float> Residents;

        /// <summary>Tells Standing what the player did in politics (<see cref="StandingMoved"/>); a fault there is logged.</summary>
        internal static void Moved(int integrity, int press)
        {
            try
            {
                StandingMoved?.Invoke(integrity, press);
            }
            catch (Exception e)
            {
                CivicDirector.Logger?.Error(e);
            }
        }

        /// <summary>Opens a case in court on a summons (<see cref="FileCase"/>): its number, or 0 with no court or after a fault there.</summary>
        internal static int Summon(int kind, int amount)
        {
            try
            {
                return FileCase != null ? FileCase(kind, amount) : 0;
            }
            catch (Exception e)
            {
                CivicDirector.Logger?.Error(e);
                return 0;
            }
        }

        /// <summary>A raise agreed on top of an employee's wage, an hour (<see cref="Raise"/>): 0 with none, or after a fault there.</summary>
        internal static float RaiseOf(string employee)
        {
            try
            {
                return Raise != null ? Raise(employee) : 0f;
            }
            catch (Exception e)
            {
                CivicDirector.Logger?.Error(e);
                return 0f;
            }
        }

        internal static int Cycle()
        {
            return Ask(Economy, 1, 0, 3);
        }

        internal static int Ask(Func<int> question, int fallback, int min, int max)
        {
            try
            {
                if (question != null)
                {
                    int answer = question();
                    return answer < min ? min : answer > max ? max : answer;
                }
            }
            catch (Exception e)
            {
                CivicDirector.Logger?.Error(e);
            }
            return fallback;
        }

        internal static bool Ask(Func<bool> question)
        {
            try
            {
                return question != null && question();
            }
            catch (Exception e)
            {
                CivicDirector.Logger?.Error(e);
                return false;
            }
        }

        /// <summary>Crimes and accidents other features have told civic life about since it last looked: only counted while civic
        /// life and its elections run on a loaded save (the government's day is what folds them into the heat), zeroed while elections are off,
        /// and where a city starts and ends, so none carries into another save or lands as a lump when elections come on.</summary>
        internal static int Crimes, Accidents;

        public static void NoteCrime()
        {
            CivicDirector director = CivicDirector.Instance;
            if (director != null && director.Counting)
            {
                Crimes++;
            }
        }

        public static void NoteAccident()
        {
            CivicDirector director = CivicDirector.Instance;
            if (director != null && director.Counting)
            {
                Accidents++;
            }
        }

        internal static bool HasRecord()
        {
            try
            {
                return CriminalRecord != null && CriminalRecord();
            }
            catch (Exception)
            {
                return false;
            }
        }

        internal static int Standing()
        {
            try
            {
                return Reputation != null ? Mathf.Clamp(Reputation(), -100, 100) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        internal static bool SceneOn()
        {
            try
            {
                if (LargeScene != null && LargeScene())
                {
                    return true;
                }
            }
            catch (Exception)
            {
                // a bridge that faults is as good as none
            }
            return TrafficAccidents.IsActive || CrimeDirector.IsActive;
        }

        internal static bool WorkStopped()
        {
            try
            {
                if (WeatherStopsWork != null)
                {
                    return WeatherStopsWork();
                }
            }
            catch (Exception)
            {
                // fall through to the game's rain
            }
            return RainHelper.isRaining;
        }

        internal static int PeopleOut()
        {
            try
            {
                return CityPeopleOut != null ? CityPeopleOut() : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>Set by the director while the host of a Going Public session runs the city's hours: the city's stories are heard as well, for the guests' papers.</summary>
        internal static Action<string, string> Reported;

        /// <summary>A story for the paper if there is one, else the headline as a notification.</summary>
        internal static void Report(string headlineKey, string bodyKey)
        {
            Reported?.Invoke(headlineKey, bodyKey);
            try
            {
                if (News != null)
                {
                    News(headlineKey, bodyKey);
                    return;
                }
            }
            catch (Exception e)
            {
                CivicDirector.Logger?.Error(e);
            }
            CivicText.Toast(UI.Notification.NotificationType.Info, headlineKey, 10f);
        }
    }
}

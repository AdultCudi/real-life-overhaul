namespace RealLifeOverhaul
{
    /// <summary>Where the saved patrol option is kept, by id: the game's PlayerPrefs in the game, a table in the checks. A value is a whole number.</summary>
    internal interface IPatrolStore
    {
        bool Has(string id);

        int Get(string id);

        void Set(string id, int value);

        void Clear(string id);
    }

    /// <summary>
    /// What the police options say about the street police, as plain rules with no Unity or game types, checked offline
    /// (EconomyCheck, PatrolOptionChecks). The street police (a parked patrol car with its crew, an officer at a junction, a pair
    /// walking a beat) follow "Police", "Police on the streets" and "How often officers patrol" alone: the "People at accidents and
    /// scenes" option never switches them off. And what becomes of the patrol switch an older version had beside the slider: its off
    /// is the slider's 0. Cost: a few comparisons when a patrol or a site is asked for, and once when the options are read; nothing
    /// runs per frame.
    /// </summary>
    internal static class PatrolOptionRules
    {
        public const string OlderSwitch = "patrol_officers";   // the switch an older version had for the foot patrols: now the slider's 0
        public const string Frequency = "patrol_frequency";
        public const float ChancePerCheck = 0.016f;            // one check in 62 starts a patrol at frequency 1 and presence 1

        /// <summary>
        /// Once, when the options are read: the older switch is gone, and a player who had it off keeps no foot patrols as the
        /// slider's 0. Written, because the options page shows an option with no saved value as its shipped default and sets it so.
        /// A switch that was on, or never saved, changes nothing (the slider keeps what it was, or its default). The key is
        /// deleted, so a second start does nothing, and a new player has none to take. Returns true when the slider was set to 0.
        /// </summary>
        public static bool TakeOlderSwitch(IPatrolStore store)
        {
            if (!store.Has(OlderSwitch))
            {
                return false;
            }
            bool off = store.Get(OlderSwitch) == 0;
            if (off)
            {
                store.Set(Frequency, 0);
            }
            store.Clear(OlderSwitch);
            return off;
        }

        /// <summary>
        /// A settings file an older version wrote has a line for the switch: the value read says whether it was on. Off means the
        /// slider is to end at 0, whatever line for the slider the file has, since the two were one choice.
        /// </summary>
        public static bool FileSwitchedOff(int value)
        {
            return value == 0;
        }

        /// <summary>True when the parked patrol cars and the officers at junctions may be put out: the police are on and the presence is above 0. People is not asked.</summary>
        public static bool StreetPoliceWanted(bool police, int presence)
        {
            return police && presence > 0;
        }

        /// <summary>True when foot patrols may start: the police are on, the slider is above 0, and so is the presence. People is not asked.</summary>
        public static bool FootPatrolsWanted(bool police, int frequency, int presence)
        {
            return police && frequency > 0 && presence > 0;
        }

        /// <summary>True while a foot patrol under way stays: the police are still on and neither the slider nor Police on the streets has been set to 0.</summary>
        public static bool FootPatrolStays(bool police, int frequency, int presence)
        {
            return police && frequency > 0 && presence > 0;
        }

        /// <summary>The chance that one check starts a foot patrol: 0 at a frequency or presence of 0, the larger the more often.</summary>
        public static float StartChance(int frequency, int presence)
        {
            return frequency <= 0 || presence <= 0 ? 0f : frequency * ChancePerCheck * presence;
        }

        /// <summary>True when the pool makes the officers ahead, behind the loading screen: the people option wants it, or the street police do.</summary>
        public static bool OfficersMadeAhead(bool people, bool police, int presence)
        {
            return people || StreetPoliceWanted(police, presence);
        }

        /// <summary>
        /// True when officers the ready pool lacks are to be made after the load, unseen and a look at a time (a street police option was
        /// raised in play, or the people option turned on): the pool was warmed, the officers are wanted, and fewer than the ready number are made.
        /// </summary>
        public static bool OfficersDueAfterLoad(bool warmed, bool people, bool police, int presence, int haveOfficers, int readyOfficers)
        {
            return warmed && OfficersMadeAhead(people, police, presence) && haveOfficers < readyOfficers;
        }

        /// <summary>True when the pool makes the civilians and the paramedics ahead: only the people option wants them.</summary>
        public static bool CrowdMadeAhead(bool people)
        {
            return people;
        }
    }
}

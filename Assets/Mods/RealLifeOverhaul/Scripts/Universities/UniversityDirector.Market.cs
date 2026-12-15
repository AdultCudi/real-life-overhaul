using System;
using RealLifeOverhaul.Schools;
using UI.Notification;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// The director's part for the player's own: what an academy still lacks of its charter, the charter itself, and every lever the player has (each
    /// answers a locale key of why not, for the Campus app's notice, or null): the fee, the places and the scholarships, the same steps a trust's policy
    /// would take. On a press or a sitting at the desk, never a frame.
    /// </summary>
    public sealed partial class UniversityDirector
    {
        /// <summary>
        /// Why the universities cannot be touched now, as a locale key, or null when they can: <see cref="Needs"/> (their option and what they need), and otherwise
        /// the real reason they are not running (this save's line cannot be read, a fault switched them off for the session, or they have not started yet),
        /// never "switch them on" for an option that is on.
        /// </summary>
        public static string WhyNot()
        {
            string why = Needs();
            return why ?? (Running ? null : Stopped());
        }

        private static string Stopped()
        {
            return _broken ? UniversityText.WhyBroken : _unread && _loaded ? UniversityText.WhyUnread : UniversityText.WhyStarting;
        }

        private static string NotNow() => WhyNot();

        /// <summary>What an academy is judged on for a charter, from the game and the bridges now. The desks are not known here (the desk's own panel counts the furniture).</summary>
        public static CharterAsk AskOf(UniAcademy a)
        {
            UniFile f = a != null && _loaded ? _state.Charter(a.Place) : null;
            return new CharterAsk
            {
                Chartered = f != null, DaysOpen = a != null ? a.OpenDays : 0, Staff = a != null ? a.Staff : 0, Desks = UniversityRules.NoDesks, Degree = UniversityBridges.DegreeNow(),
                Cash = UniversityGame.Cash, Fee = UniversityGame.Today(UniversityRules.CharterFee)
            };
        }

        /// <summary>The first term of a charter an academy lacks (<see cref="CharterNeed.None"/> when it lacks none).</summary>
        public static CharterNeed Need(UniAcademy a) => UniversityRules.CharterMet(AskOf(a));

        /// <summary>The locale key that says why a charter cannot be given, or null when none of its terms is missing.</summary>
        public static string NeedKey(CharterNeed need)
        {
            switch (need)
            {
                case CharterNeed.Chartered: return UniversityText.WhyChartered;
                case CharterNeed.Open: return UniversityText.WhyOpen;
                case CharterNeed.Staff: return UniversityText.WhyStaff;
                case CharterNeed.Desks: return UniversityText.WhyWorkstations;
                case CharterNeed.Degree: return UniversityText.WhyDegree;
                case CharterNeed.Cash: return UniversityText.WhyCash;
                default: return null;
            }
        }

        /// <summary>
        /// A university made of an academy: its file started (a withdrawn one's replaced), the dean and staff read, the first students admitted, the line written.
        /// Money and the terms are the caller's. Returns the file.
        /// </summary>
        internal static UniFile Found(UniAcademy a, int focus)
        {
            int day = UniversityGame.Day, year = UniversityGame.Year;
            UniFile made = UniversityRules.Start(a.Place, focus, day, year);
            UniFile old = _state.Find(a.Place);
            if (old != null)
            {
                _state.Files[_state.Files.IndexOf(old)] = made;
            }
            else
            {
                _state.Files.Add(made);
            }
            ReadAcademy(made, a, UniversityBridges.TeachingNow(), UniversityBridges.FeederNow());
            Admission(made);
            UniversityRules.AddNews(_state, day + 1, UniversityLeague.NewsChartered, a.Place, UniversityRules.PlacesOpen(made), 0, 0);
            if (_state.Opened == 0)
            {
                _state.Opened = day;
            }
            Written();
            Logger?.Info("Universities: " + a.Name + " chartered on day " + day + " as a " + UniversityText.Focus(made.Focus) + " university: " + made.Staff + " staff, "
                         + UniversityRules.PlacesOpen(made) + " places, " + made.Students + " students admitted, " + made.Waiting + " turned away.");
            return made;
        }

        // ---------------------------------------------------------------- the player's levers (each returns why not, or null)

        /// <summary>The fee a step up (+1) or down (-1).</summary>
        public static string Fee(string place, int way) => Lever(place, UniLever.Fee, way, f => UniversityRules.StepFee(f, way), "fee " + way);

        /// <summary>The places offered a step up (+1) or down (-1); the staff's cap holds them whatever is offered.</summary>
        public static string Places(string place, int way) => Lever(place, UniLever.Places, way, f => UniversityRules.StepPlaces(f, way), "places " + way);

        /// <summary>Scholarships a step up (+1) or down (-1).</summary>
        public static string Scholar(string place, int way) => Lever(place, UniLever.Scholar, way, f => UniversityRules.StepScholar(f, way), "scholarships " + way);

        /// <summary>The locale key that says why a lever cannot step (the end of its range, or the staff already holding the places).</summary>
        public static string StopKey(UniLever lever, UniStop stop)
        {
            switch (stop)
            {
                case UniStop.Least:
                    return lever == UniLever.Fee ? UniversityText.WhyFeeLeast : lever == UniLever.Places ? UniversityText.WhyPlacesLeast : UniversityText.WhyScholarLeast;
                case UniStop.Most:
                    return lever == UniLever.Fee ? UniversityText.WhyFeeMost : lever == UniLever.Places ? UniversityText.WhyPlacesMost : UniversityText.WhyScholarMost;
                case UniStop.Staff:
                    return UniversityText.WhyPlacesStaff;
                default:
                    return null;
            }
        }

        private static string Lever(string place, UniLever lever, int way, Func<UniFile, bool> step, string what)
        {
            string why = NotNow();
            if (why != null)
            {
                return why;
            }
            UniFile f = _state.Charter(place);
            if (f == null)
            {
                return UniversityText.WhyNone;
            }
            string stop = StopKey(lever, UniversityRules.StopOf(f, lever, way));
            if (stop != null)
            {
                return stop;   // a step that would change nothing the player could see says why instead of passing in silence
            }
            if (step(f))
            {
                Written();
                Logger?.Info("Universities: the player set " + place + "'s " + what + ": fee " + f.Fee + ", places " + f.Places + ", scholarships " + f.Scholar + ".");
            }
            return null;
        }

        /// <summary>The game's way to the academy set: its destination marker on the map and in the street.</summary>
        public static string Go(string place)
        {
            UniAcademy a = AcademyOf(place, true);
            return a == null ? UniversityText.WhyNoAcademy : UniversityGame.Route(a) ? null : UniversityText.WhyNoRoute;
        }

        /// <summary>The player's academies, each with its file when it has one (into the lists, cleared), in the order the page shows them: by name, then place.</summary>
        public static void Listed(System.Collections.Generic.List<UniAcademy> academies, System.Collections.Generic.List<UniFile> files)
        {
            academies.Clear();
            files.Clear();
            System.Collections.Generic.List<UniAcademy> all = Read();
            for (int i = 0; i < all.Count; i++)
            {
                academies.Add(all[i]);
            }
            academies.Sort((x, y) =>
            {
                int c = string.Compare(x.Name, y.Name, StringComparison.Ordinal);
                return c != 0 ? c : string.CompareOrdinal(x.Place, y.Place);
            });
            for (int i = 0; i < academies.Count; i++)
            {
                files.Add(_loaded ? _state.Charter(academies[i].Place) : null);
            }
        }

        /// <summary>A notice of the university as the player sees it at an academy: used by the tests and by anything that says a result.</summary>
        internal static void Say(NotificationType type, string key, params string[] pairs) => UniversityGame.Tell(type, key, pairs);

        /// <summary>The term in which the day falls (the schools' calendar), for the page's "term board" line.</summary>
        public static int TermNow() => SchoolRules.TermOf(UniversityGame.Day, UniversityGame.Year);
    }
}

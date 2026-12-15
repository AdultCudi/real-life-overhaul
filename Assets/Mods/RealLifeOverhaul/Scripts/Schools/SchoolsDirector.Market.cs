using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Schools
{
    /// <summary>
    /// The director's part for the market: a day's pass of the rules and what the player hears of it, the week of all the player's
    /// schools in the game's books, and every lever the player has on any school they run (each answers a locale key of why not, for
    /// the Campus app's notice, or null): the fee, a class, the teachers' pay, scholarships, a headteacher, a trust's offer taken,
    /// and their own children enrolled at Birchwood School. Buying, selling and names are in the network's part
    /// (SchoolsDirector.Network.cs). Each lever is the one the trusts pull by the rules (SchoolRules.Policy): the same steps and
    /// bounds. On a day's pass or a press, never a frame.
    /// </summary>
    public sealed partial class SchoolsDirector
    {
        private static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
        private static readonly List<SchoolChild> Kids = new List<SchoolChild>(4);

        // One day: the rules' pass, the week booked, the notices that touch the player, the district's traffic when the name moves it.
        private void DayWork(int day)
        {
            int council = SchoolsBridges.Council != null ? SchoolsBridges.Council() : 0;
            SchoolDayFlags flags = SchoolRules.Day(_state, day, SchoolsGame.Year, SchoolsGame.InSession, council);
            SchoolFile campus = _state.Campus;
            bool mine = campus.Owner == SchoolOwner.Player;
            if ((flags & SchoolDayFlags.WeekBooked) != 0)
            {
                BookWeek();
            }
            if ((flags & SchoolDayFlags.Offer) != 0 && mine)
            {
                SchoolsGame.Tell(NotificationType.Info, SchoolsText.NoticeOfferSchool, "school", SchoolsGame.Name(SchoolRules.CampusId), "trust", SchoolsText.Trust(_state.OfferBy),
                    "price", SchoolsText.Money(SchoolsGame.Today(_state.OfferPrice * 1000L)), "day", _state.OfferEnd.ToString(Plain));
            }
            if ((flags & SchoolDayFlags.OfferLapsed) != 0 && mine)
            {
                SchoolsGame.Tell(NotificationType.Info, SchoolsText.NoticeOfferGoneSchool, "school", SchoolsGame.Name(SchoolRules.CampusId));
            }
            if ((flags & SchoolDayFlags.Results) != 0)
            {
                TellResults();
            }
            if ((flags & SchoolDayFlags.Inspected) != 0)
            {
                TellInspections(day);
            }
            if ((flags & SchoolDayFlags.Poached) != 0)
            {
                TellPoaching(day);
            }
            Traffic(false);
            SchoolRules.TrimNews(_state, day);
            if (Verbose)
            {
                Logger?.Info("Schools check (day " + day + "): " + Describe() + (flags != SchoolDayFlags.None ? "; " + flags : string.Empty) + ": PASS.");
            }
        }

        private static long Signed(long startPrices) => startPrices >= 0 ? SchoolsGame.Today(startPrices) : -SchoolsGame.Today(-startPrices);

        // The week of every school the player runs, booked to the game as one transaction and said in one notice (the school's name for one, the count for more).
        private static void BookWeek()
        {
            long week = 0;
            int count = 0, only = -1;
            for (int i = 0; i < SchoolRules.Count; i++)
            {
                SchoolFile f = _state.Files[i];
                if (f.Owner == SchoolOwner.Player)
                {
                    week += f.Week;
                    f.Week = 0;
                    count++;
                    only = i;
                }
            }
            if (count == 0)
            {
                return;
            }
            SchoolsGame.Book(week, SchoolsText.Transaction);
            NotificationType type = NotificationType.Info;
            if (count == 1)
            {
                SchoolsGame.Tell(type, SchoolsText.NoticeWeekSchool, "school", SchoolsGame.Name(only), "money", SchoolsText.Money(Signed(week)));
            }
            else
            {
                SchoolsGame.Tell(type, SchoolsText.NoticeWeekNet, "count", count.ToString(Plain), "money", SchoolsText.Money(Signed(week)));
            }
        }

        // Results day for each school the player runs, and for Birchwood School when their children go there.
        private static void TellResults()
        {
            int[] order = SchoolRules.League(_state);
            bool family = _state.Children.Count > 0;
            int told = 0, best = int.MaxValue, worst = 0;
            for (int i = 0; i < SchoolRules.Count; i++)
            {
                SchoolFile f = _state.Files[i];
                if (f.Owner == SchoolOwner.Player || (i == SchoolRules.CampusId && family))
                {
                    int place = Array.IndexOf(order, i) + 1;
                    told++;
                    best = Math.Min(best, place);
                    worst = Math.Max(worst, place);
                }
            }
            if (told > SchoolRules.ResultsNamed)
            {
                // As the matches are: up to two schools named, then one line for all, so the day with most news is not the day with most toasts.
                SchoolsGame.Tell(NotificationType.Info, SchoolsText.NoticeResultsMany, "count", told.ToString(Plain), "best", best.ToString(Plain), "worst", worst.ToString(Plain),
                    "league", order.Length.ToString(Plain));
                return;
            }
            for (int i = 0; i < SchoolRules.Count; i++)
            {
                SchoolFile f = _state.Files[i];
                if (f.Owner == SchoolOwner.Player || (i == SchoolRules.CampusId && family))
                {
                    SchoolsGame.Tell(NotificationType.Info, SchoolsText.NoticeResultsSchool, "school", SchoolsGame.Name(i), "rank", (Array.IndexOf(order, i) + 1).ToString(Plain),
                        "count", order.Length.ToString(Plain), "score", f.Results.ToString(Plain));
                }
            }
        }

        // The day's inspections of the schools the player runs, and of Birchwood School when their children go there.
        private static void TellInspections(int day)
        {
            bool family = _state.Children.Count > 0;
            for (int i = 0; i < SchoolRules.Count; i++)
            {
                SchoolFile f = _state.Files[i];
                if (f.Inspected == day && (f.Owner == SchoolOwner.Player || (i == SchoolRules.CampusId && family)))
                {
                    SchoolsGame.Tell(NotificationType.Info, SchoolsText.NoticeInspectedSchool, "school", SchoolsGame.Name(i), "grade", SchoolsText.Grade(f.Grade));
                }
            }
        }

        // The pay war's moves that touched a school of the player's this term, one notice each way.
        private static void TellPoaching(int day)
        {
            for (int i = 0; i < _state.News.Count; i++)
            {
                SchoolNews n = _state.News[i];
                if (n.Day != day || n.Kind != SchoolRules.NewsPoached)
                {
                    continue;
                }
                bool took = _state.Files[n.School].Owner == SchoolOwner.Player;
                if (!took && _state.Files[n.Other].Owner != SchoolOwner.Player)
                {
                    continue;
                }
                SchoolsGame.Tell(NotificationType.Info, took ? SchoolsText.NoticePoachedBySchool : SchoolsText.NoticePoachedFromSchool,
                    "school", SchoolsGame.Name(took ? n.School : n.Other), "other", SchoolsGame.Name(took ? n.Other : n.School), "count", n.Value.ToString(Plain));
            }
        }

        // ---------------------------------------------------------------- the player's levers (each returns why not, or null)

        // Why a school cannot be touched now; null when it can. owned: it must be one the player runs.
        private static string NotNow(int id, bool owned)
        {
            if (!Running)
            {
                return SchoolsText.BoxOff;
            }
            if (id < 0 || id >= SchoolRules.Count || (owned && _state.Files[id].Owner != SchoolOwner.Player))
            {
                return SchoolsText.LineNotYours;
            }
            return null;
        }

        /// <summary>A trust's offer for Birchwood School taken.</summary>
        public static string Accept()
        {
            string why = NotNow(SchoolRules.CampusId, true);
            if (why != null)
            {
                return why;
            }
            if (_state.OfferPrice <= 0 || !SchoolOwner.IsTrust(_state.OfferBy))
            {
                return SchoolsText.NoticeOfferGone;
            }
            return SellTo(SchoolRules.CampusId, _state.OfferBy, _state.OfferPrice * 1000L);
        }

        /// <summary>A school's fee a step up (+1) or down (-1).</summary>
        public static string Fee(int id, int way) => Lever(id, f => SchoolRules.StepFee(f, way), "fee " + way);

        /// <summary>A class opened (+1) or closed (-1) at a school.</summary>
        public static string Class(int id, int way) => Lever(id, f => SchoolRules.StepClass(f, way), "class " + way);

        /// <summary>A school's teachers' pay a step up (+1) or down (-1) against the going rate.</summary>
        public static string Pay(int id, int way) => Lever(id, f => SchoolRules.StepPay(f, way), "pay " + way);

        /// <summary>A school's scholarships a step up (+1) or down (-1).</summary>
        public static string Scholar(int id, int way) => Lever(id, f => SchoolRules.StepScholar(f, way), "scholarships " + way);

        private static string Lever(int id, Func<SchoolFile, bool> step, string what)
        {
            string why = NotNow(id, true);
            if (why != null)
            {
                return why;
            }
            if (step(_state.Files[id]))
            {
                Written();
                Logger?.Info("Schools: the player set " + SchoolsGame.Name(id) + "'s " + what + ": " + Describe() + ".");
            }
            return null;
        }

        /// <summary>One of the week's three candidates (0 to 2) hired as a school's headteacher, paying for the search.</summary>
        public static string Head(int id, int candidate)
        {
            string why = NotNow(id, true);
            if (why != null)
            {
                return why;
            }
            SchoolRules.Candidate(id, SchoolsGame.Day / 7, candidate, out int seed, out int skill);
            SchoolFile f = _state.Files[id];
            if (seed == f.Head)
            {
                return null;
            }
            if (!SchoolsGame.Pay(SchoolRules.HireCost(skill), SchoolsText.TransactionHead))
            {
                return null;   // the game's own notice said the player cannot pay
            }
            f.Head = seed;
            f.HeadSkill = skill;
            Written();
            SchoolsGame.Tell(NotificationType.Success, SchoolsText.NoticeHeadSchool, "name", SchoolsGame.Person(seed), "school", SchoolsGame.Name(id));
            return null;
        }

        /// <summary>The game's way to the main school set: its guider on the map and in the street.</summary>
        public static string Go() => SchoolsGame.Guide() ? null : SchoolsText.NoticeNoCampus;

        /// <summary>The player's children as family life has them (into the scratch list), or none.</summary>
        public static List<SchoolChild> Children()
        {
            Kids.Clear();
            SchoolsBridges.Children?.Invoke(Kids);
            return Kids;
        }

        /// <summary>A child of school age moved to Birchwood School, a place taken; family life charges its fee from then.</summary>
        public static string Enrol(string name)
        {
            string why = NotNow(SchoolRules.CampusId, false);
            if (why != null)
            {
                return why;
            }
            SchoolChild child = Find(name, out bool found);
            if (!found)
            {
                return SchoolsText.LineNoChildren;
            }
            if (child.Grown || child.Age < SchoolRules.SchoolFrom || child.Age >= SchoolRules.SchoolTo)
            {
                SchoolsGame.Tell(NotificationType.Warning, SchoolsText.NoticeAge, "child", child.Name);
                return null;
            }
            if (_state.Children.Contains(SchoolStore.Clean(name)))
            {
                return null;
            }
            if (!SchoolRules.HasPlace(_state.Campus))
            {
                SchoolsGame.Tell(NotificationType.Warning, SchoolsText.NoticeFullSchool, "school", SchoolsGame.Name(SchoolRules.CampusId));
                return null;
            }
            if (SchoolsBridges.SetSchool == null || !SchoolsBridges.SetSchool(name, true))
            {
                return SchoolsText.LineNoChildren;
            }
            _state.Children.Add(SchoolStore.Clean(name));
            Written();
            SchoolsGame.Tell(NotificationType.Success, SchoolsText.NoticeEnrolledSchool, "child", child.Name, "school", SchoolsGame.Name(SchoolRules.CampusId), "fee", SchoolsText.Money(FeeToday()));
            return null;
        }

        /// <summary>A child taken out of Birchwood School, back to the public school.</summary>
        public static string Leave(string name)
        {
            string clean = SchoolStore.Clean(name);
            if (!_state.Children.Remove(clean))
            {
                return null;
            }
            SchoolsBridges.SetSchool?.Invoke(name, false);
            Written();
            SchoolsGame.Tell(NotificationType.Info, SchoolsText.NoticeLeftSchool, "child", name, "school", SchoolsGame.Name(SchoolRules.CampusId));
            return null;
        }

        private static SchoolChild Find(string name, out bool found)
        {
            List<SchoolChild> kids = Children();
            for (int i = 0; i < kids.Count; i++)
            {
                if (kids[i].Name == name)
                {
                    found = true;
                    return kids[i];
                }
            }
            found = false;
            return default(SchoolChild);
        }

        // ---------------------------------------------------------------- what family life asks (FamilyBridges.School)

        /// <summary>A pupil's day at Birchwood School in today's money: none at the player's own school.</summary>
        public static int FeeToday() => _state.Campus.Owner == SchoolOwner.Player ? 0 : SchoolsGame.Today(_state.Campus.Fee);

        /// <summary>A child's day of fees at Birchwood School, today's money; -1 when the child is not there (or the schools rest).</summary>
        public static int FeeFor(string child) => At(child) ? FeeToday() : -1;

        /// <summary>A child's reports at Birchwood School, points over a public school's; NaN when not there.</summary>
        public static float StandingOf(string child) => At(child) ? SchoolRules.Standing(_state.Campus) : float.NaN;

        /// <summary>Birchwood School's address for a child there: their school run and parents' evenings; false when not there.</summary>
        public static bool AddressFor(string child, out string street, out int number)
        {
            bool at = At(child) && CampusStands;
            street = at ? SchoolGrounds.Street : null;
            number = at ? SchoolGrounds.MainNumber : 0;
            return at;
        }

        private static bool At(string child) => Running && !string.IsNullOrEmpty(child) && _state.Children.Contains(SchoolStore.Clean(child));
    }
}

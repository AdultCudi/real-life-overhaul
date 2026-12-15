using System;
using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul.Schools;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// The director's part for the days: the academies read from the game, a day's pass of the rules (admissions at a term's start, results day, the name's drift),
    /// each academy's fees booked to its books and what a results day does to Standing and the player hears. On a day's pass or a press, never a frame.
    /// </summary>
    public sealed partial class UniversityDirector
    {
        private static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
        private static readonly List<UniAcademy> Academies = new List<UniAcademy>(4);
        private static readonly List<UniAcademy> Spare = new List<UniAcademy>(4);
        private static float _readAt = -100f;

        /// <summary>The player's academies as the game shows them now, read at most every two real seconds (a page, a panel and a day's pass share the read).</summary>
        public static List<UniAcademy> Read(bool fresh = false)
        {
            if (fresh || Time.unscaledTime - _readAt > ReadEvery)
            {
                UniversityGame.Academies(Academies, Spare);
                _readAt = Time.unscaledTime;
            }
            return Academies;
        }

        /// <summary>The academy of a place as the game shows it now; null when the player has none there.</summary>
        public static UniAcademy AcademyOf(string place, bool fresh = false)
        {
            List<UniAcademy> all = Read(fresh);
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].Place, place, StringComparison.Ordinal))
                {
                    return all[i];
                }
            }
            return null;
        }

        /// <summary>True while an academy of the player's holds a charter and the universities run: its fees are then the university's, not the academy's own.</summary>
        public static bool Chartered(string place) => Running && _state.Charter(place) != null;

        // ---------------------------------------------------------------- the clock

        // Every game day gone by is gone through, three at most after a long sleep or a time skip; a day's pass runs once a day.
        private void Clock()
        {
            int day = UniversityGame.Day;
            if (day <= 0)
            {
                return;
            }
            int from = Math.Max(_state.LastDay > 0 ? _state.LastDay : day - 1, day - CatchUpDays);
            for (int d = from + 1; d <= day; d++)
            {
                DayPass(d);
            }
        }

        private void DayPass(int day)
        {
            try
            {
                if (day <= _state.LastDay)
                {
                    return;   // a day's pass runs once a day, whatever the loads
                }
                DayWork(day);
                Written();
            }
            catch (Exception e)
            {
                Fault("the day's pass", e);
            }
        }

        // One day: each chartered academy read, the rules' pass over the league and the player's universities, the fees booked, what the player hears.
        private void DayWork(int day)
        {
            _state.LastDay = day;
            UniversityLeague.Ensure(_state);
            int year = UniversityGame.Year;
            List<UniAcademy> academies = Read(true);
            int teaching = UniversityBridges.TeachingNow(), feed = UniversityBridges.FeederNow();
            for (int i = 0; i < _state.Files.Count; i++)
            {
                UniFile f = _state.Files[i];
                if (!f.Active)
                {
                    continue;
                }
                UniAcademy a = Find(academies, f.Place);
                if (a == null)
                {
                    f.Gone++;
                    if (f.Gone >= UniversityRules.GoneDays)
                    {
                        f.Chartered = 0;
                        UniversityGame.Tell(NotificationType.Warning, UniversityText.NoticeLapsed, "university", NameOfPlace(f.Place));
                        Logger?.Info("Universities: the charter of " + f.Place + " lapsed, its academy missing for " + f.Gone + " days.");
                    }
                    continue;
                }
                f.Gone = 0;
                ReadAcademy(f, a, teaching, feed);
            }
            var flags = new int[_state.Files.Count];
            UniversityRules.Day(_state, day, year, UniversityRules.Pool(UniversityBridges.StudentsNow()), UniversityGame.InSession, UniversityBridges.CouncilNow(), flags);
            // Results day at more than two academies: one line for all of them (the audits and withdrawals, which the player must act on, are told each).
            int plain = 0;
            for (int i = 0; i < _state.Files.Count; i++)
            {
                UniDayFlags bits = (UniDayFlags)flags[i];
                plain += (bits & UniDayFlags.Results) != 0 && (bits & UniDayFlags.Audited) == 0 && _state.Files[i].Gone == 0 && Find(academies, _state.Files[i].Place) != null ? 1 : 0;
            }
            _foldTold = plain > SchoolRules.ResultsNamed;
            _foldCount = 0;
            _foldBest = int.MaxValue;
            _foldWorst = 0;
            _foldLeague = 0;
            for (int i = 0; i < _state.Files.Count; i++)
            {
                UniFile f = _state.Files[i];
                UniAcademy a = f.Gone == 0 ? Find(academies, f.Place) : null;
                if (a == null || (!f.Active && flags[i] == 0))
                {
                    continue;
                }
                if (f.Active)
                {
                    Takings(f, a, day);
                }
                Told(f, a, (UniDayFlags)flags[i]);
            }
            if (_foldCount > 0)
            {
                UniversityGame.Tell(NotificationType.Info, UniversityText.NoticeResultsMany, "count", _foldCount.ToString(Plain), "best", _foldBest.ToString(Plain),
                    "worst", _foldWorst.ToString(Plain), "league", _foldLeague.ToString(Plain));
            }
            _foldTold = false;
            OfferTold(academies, day);
            if (_state.Opened == 0)
            {
                for (int i = 0; i < _state.Files.Count && _state.Opened == 0; i++)
                {
                    _state.Opened = _state.Files[i].Active ? day : 0;
                }
            }
            if (Verbose)
            {
                Logger?.Info("Universities check (day " + day + "): " + Describe() + ": PASS.");
            }
        }

        // The charter is an offer, not a duty: the desk sessions never remind the player of it. An academy that first meets every term of it (the furniture apart, which
        // only the desk can count) is told so at most once in seven days (the day kept in the save, so a load does not tell it again), with where to go; the Universities tab always lists the terms.
        private static void OfferTold(List<UniAcademy> academies, int day)
        {
            for (int i = 0; i < academies.Count; i++)
            {
                UniAcademy a = academies[i];
                if (_state.Charter(a.Place) != null || UniversityRules.CharterMet(AskOf(a)) != CharterNeed.None)
                {
                    continue;
                }
                _state.OfferToldDay.TryGetValue(a.Place, out int told);
                if (!UniversityRules.OfferDue(told, day) || (told == 0 && _state.OfferToldDay.Count >= UniversityStore.OfferedMost))
                {
                    continue;
                }
                _state.OfferToldDay[a.Place] = day;
                UniversityGame.Tell(NotificationType.Info, UniversityText.NoticeOffer, "university", a.Name);
                Logger?.Info("Universities: " + a.Name + " meets the charter's terms: the player was told it may found a university at its desk.");
            }
        }

        /// <summary>
        /// An academy's staff, skill and the dean's teaching copied into its file (the dean from the player's Teaching and this term's lectures), and the pupils of
        /// the player's own schools that feed its intake.
        /// </summary>
        private static void ReadAcademy(UniFile f, UniAcademy a, int teaching, int feed)
        {
            f.Staff = a.Staff;
            f.Skill = a.Skill;
            f.Head = UniversityRules.DeanSkill(teaching, UniversityRules.TermLectures(f));
            f.Feed = feed;
        }

        private static UniAcademy Find(List<UniAcademy> all, string place)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].Place, place, StringComparison.Ordinal))
                {
                    return all[i];
                }
            }
            return null;
        }

        private static string NameOfPlace(string place)
        {
            UniAcademy a = AcademyOf(place);
            return a != null ? a.Name : Tech.PlaceRules.Street(place, out string street) ? street : place;
        }

        // The day's fees (and research grants) booked to the academy's books on that day.
        private static void Takings(UniFile f, UniAcademy a, int day)
        {
            UniversityRules.Takings(f, out long fees, out long grants);
            int booked = fees > 0 ? UniversityGame.Book(fees, UniversityText.TransactionFees, a.Place, a.Name, day) : 0;
            int granted = grants > 0 ? UniversityGame.Book(grants, UniversityText.TransactionGrants, a.Place, a.Name, day) : 0;
            if (Verbose && (booked > 0 || granted > 0))
            {
                Logger?.Info("Universities check (takings, " + a.Name + ", day " + day + "): " + f.Students + " students, " + booked + " in fees and " + granted + " in grants booked: PASS.");
            }
        }

        // A results day at more than two academies is told in one line: what the day's pass counted so far.
        private static bool _foldTold;
        private static int _foldCount, _foldBest, _foldWorst, _foldLeague;

        // What a day's pass did to a university, said to the player; results day's Standing applied.
        private static void Told(UniFile f, UniAcademy a, UniDayFlags flags)
        {
            if ((flags & UniDayFlags.TermStarted) != 0)
            {
                string term = UniversityText.TermNotice(SchoolRules.TermOf(UniversityGame.Day, UniversityGame.Year), f.Place);
                UniversityGame.Tell(NotificationType.Info, term, "university", a.Name, "students", f.Students.ToString(Plain), "waiting", f.Waiting.ToString(Plain),
                    "places", UniversityRules.PlacesOpen(f).ToString(Plain));
            }
            if ((flags & UniDayFlags.Results) != 0)
            {
                ResultsTold(f, a, flags);
            }
        }

        /// <summary>
        /// A results day's effects at one academy: Standing moved, the player told. The marks themselves are the rules'. The file then keeps, and the player is told,
        /// what Standing took of the table's move, not what the table asked for.
        /// </summary>
        private static void ResultsTold(UniFile f, UniAcademy a, UniDayFlags flags)
        {
            StandMove move = ApplyStanding(UniversityRules.StandingOf(f), a.District);
            UniversityRules.Applied(f, move);
            if ((flags & UniDayFlags.Audited) != 0)
            {
                UniversityGame.Tell(NotificationType.Error, UniversityText.NoticeAudit, "university", a.Name, "score", f.Results.ToString(Plain), "earned", f.Earned.ToString(Plain));
            }
            else if (_foldTold)
            {
                _foldCount++;
                _foldBest = Math.Min(_foldBest, f.Rank);
                _foldWorst = Math.Max(_foldWorst, f.Rank);
                _foldLeague = Math.Max(_foldLeague, f.Rivals);
            }
            else
            {
                UniversityGame.Tell(f.Results >= 50 ? NotificationType.Success : NotificationType.Info, UniversityText.ResultsNotice(f.Year, f.Place), "university", a.Name,
                    "score", f.Results.ToString(Plain), "verdict", UniversityText.Accreditation(f.Accreditation), "move", UniversityText.Move(move),
                    "rank", f.Rank.ToString(Plain), "count", f.Rivals.ToString(Plain));
            }
            if ((flags & UniDayFlags.Withdrawn) != 0)
            {
                UniversityGame.Tell(NotificationType.Error, UniversityText.NoticeWithdrawn, "university", a.Name);
            }
            Logger?.Info("Universities: results day at " + a.Name + ": " + f.Results + "% (earned " + f.Earned + "), " + f.Rank + " of " + f.Rivals + " in the league, "
                         + UniversityText.Accreditation(f.Accreditation)
                         + (f.Probation > 0 ? " (probation " + f.Probation + ")" : string.Empty) + ", Standing " + UniversityText.Move(move) + ".");
        }

        /// <summary>
        /// A move in Standing, each part through its bridge (the game's Standing holds the day's most itself). Returns the move Standing really made: nothing of it
        /// while Standing is off, less where the day's most or the end of a scale held it back.
        /// </summary>
        internal static StandMove ApplyStanding(StandMove m, string district)
        {
            var applied = new StandMove();
            Func<UniPart, int, string, int> standing = UniversityBridges.Standing;
            if (standing != null)
            {
                applied.Neighbourhood = Push(standing, UniPart.Neighbourhood, m.Neighbourhood, district);
                applied.Customers = Push(standing, UniPart.Customers, m.Customers, null);
                applied.Workers = Push(standing, UniPart.Workers, m.Workers, null);
                applied.Integrity = Push(standing, UniPart.Integrity, m.Integrity, null);
            }
            Func<int, int> press = UniversityBridges.Press;
            if (m.PressTenths != 0 && press != null)
            {
                applied.PressTenths = press(m.PressTenths);
            }
            return applied;
        }

        private static int Push(Func<UniPart, int, string, int> standing, UniPart part, int points, string district)
        {
            return points != 0 ? standing(part, points, district) : 0;
        }

        // A first admission for a university just chartered: its share of the city's students beside the league's and every other chartered one of the player's.
        private static void Admission(UniFile file)
        {
            int applicants = UniversityLeague.ApplicantsOf(_state, file, UniversityRules.Pool(UniversityBridges.StudentsNow()), UniversityGame.InSession);
            UniversityRules.Admit(file, applicants, SchoolRules.TermOf(UniversityGame.Day, UniversityGame.Year));
        }
    }
}

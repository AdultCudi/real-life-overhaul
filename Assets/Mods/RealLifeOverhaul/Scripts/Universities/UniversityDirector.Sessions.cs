using System;
using RealLifeOverhaul.Schools;
using RealLifeOverhaul.Sessions;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// The director's part for the three desk sessions (UniversityKinds): each kind's reason it cannot be held (a locale key, said in the panel), its
    /// sound choice for a manager or a Going Public session, and what holding it does. A sitting is whole when the callback runs: nothing changes
    /// before it, and a refusal there leaves the session due.
    /// </summary>
    public sealed partial class UniversityDirector
    {
        // ---------------------------------------------------------------- founding the university

        /// <summary>Why the university cannot be founded at this academy now: the option and what it needs, then the first term of the charter it lacks; null when none.</summary>
        public static string CharterBlocked(SessionAsk ask)
        {
            try
            {
                string why = NotNow();
                if (why != null)
                {
                    return why;
                }
                UniAcademy a = AcademyOf(ask.Place);
                return a == null ? UniversityText.WhyNoAcademy : NeedKey(Need(a));
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return UniversityText.WhyOff;
            }
        }

        /// <summary>The sound choice at the charter's one step: a teaching university.</summary>
        public static int CharterPick(SessionAsk ask, int step) => (int)UniFocus.Teaching;

        /// <summary>The charter given: the fee paid, the university made, the first students admitted.</summary>
        public static SessionOutcome CharterApply(SessionAsk ask, int[] choices)
        {
            string why = NotNow();
            UniAcademy a = why == null ? AcademyOf(ask.Place, true) : null;
            if (why == null)
            {
                why = a == null ? UniversityText.WhyNoAcademy : NeedKey(Need(a));
            }
            if (why != null)
            {
                return new SessionOutcome { Done = false, Key = why };
            }
            int focus = UniversityRules.FocusOf(choices != null && choices.Length > 0 ? choices[0] : 0);
            if (!UniversityGame.Pay(UniversityRules.CharterFee, UniversityText.TransactionCharter, a.Place, a.Name))
            {
                return new SessionOutcome { Done = false, Key = UniversityText.WhyCash };
            }
            UniFile f = Found(a, focus);
            Check("charter", a.Name + ": chartered as a " + UniversityText.Focus(focus) + " university, " + f.Students + " students of " + UniversityRules.PlacesOpen(f) + " places, fee "
                  + UniversityGame.Today(UniversityRules.CharterFee), f.Active);
            return new SessionOutcome
            {
                Done = true, Key = UniversityText.NoticeChartered,
                Pairs = new[]
                {
                    "university", a.Name, "focus", UniversityText.Focus(focus), "students", f.Students.ToString(Plain), "places", UniversityRules.PlacesOpen(f).ToString(Plain),
                    "fee", UniversityText.Money(UniversityGame.Today(UniversityRules.CharterFee))
                }
            };
        }

        // ---------------------------------------------------------------- the term board

        /// <summary>Why the term board cannot sit now: not a university, or this term's board already sat.</summary>
        public static string TermBlocked(SessionAsk ask)
        {
            try
            {
                string why = NotNow();
                if (why != null)
                {
                    return why;
                }
                UniFile f = _state.Charter(ask.Place);
                if (f == null)
                {
                    return UniversityText.WhyNone;
                }
                return UniversityRules.BoardDue(f, ask.Day, UniversityGame.Year) ? null : UniversityText.WhyHeld;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return UniversityText.WhyOff;
            }
        }

        /// <summary>
        /// The sound choices a manager makes: the university's own focus and marking as the owner set them (a research or careers college stays one, a marking the
        /// owner chose stays), and no lectures. A university with no file here (a session that cannot see it) is a teaching one marked fairly.
        /// </summary>
        public static int TermPick(SessionAsk ask, int step)
        {
            UniFile f = _loaded ? _state.Charter(ask.Place) : null;
            if (step == 0)
            {
                return f != null ? UniversityRules.FocusOf(f.Focus) : (int)UniFocus.Teaching;
            }
            return step == 1 ? (f != null ? SchoolRules.Clamp(f.Marking, 0, 2) : (int)UniMarking.Fair) : 0;
        }

        /// <summary>The term board held: the focus and the marking set, the dean's lectures counted and taught to the player.</summary>
        public static SessionOutcome TermApply(SessionAsk ask, int[] choices)
        {
            string why = TermBlocked(ask);
            UniFile f = why == null ? _state.Charter(ask.Place) : null;
            if (f == null)
            {
                return new SessionOutcome { Done = false, Key = why ?? UniversityText.WhyNone };
            }
            UniAcademy a = AcademyOf(ask.Place, true);
            int focus = UniversityRules.FocusOf(choices != null && choices.Length > 0 ? choices[0] : 0);
            int marking = SchoolRules.Clamp(choices != null && choices.Length > 1 ? choices[1] : (int)UniMarking.Fair, 0, 2);
            int lecture = ask.ByManager ? 0 : UniversityRules.LectureMinutes[SchoolRules.Clamp(choices != null && choices.Length > 2 ? choices[2] : 0, 0, 2)];
            f.Focus = focus;
            f.Marking = marking;
            f.Lecture = Math.Min(UniversityRules.LectureYearMost, f.Lecture + lecture);   // the year's lectures: results day counts them over its terms
            f.BoardTerm = SchoolRules.TermOf(ask.Day, UniversityGame.Year);
            f.Head = UniversityRules.DeanSkill(UniversityBridges.TeachingNow(), UniversityRules.TermLectures(f));
            if (lecture > 0)
            {
                UniversityBridges.Taught?.Invoke(lecture);
            }
            Written();
            string name = a != null ? a.Name : NameOfPlace(ask.Place);
            Check("term board", name + ": focus " + UniversityText.Focus(focus) + ", marking " + UniversityText.Marking(marking) + ", lectures " + lecture + " min, dean " + f.Head
                  + (ask.ByManager ? " (by a manager)" : string.Empty), f.BoardTerm >= 0);
            return new SessionOutcome
            {
                Done = true, Key = UniversityText.NoticeBoard,
                Pairs = new[]
                {
                    "university", name, "focus", UniversityText.Focus(focus), "marking", UniversityText.Marking(marking), "dean", f.Head.ToString(Plain),
                    "lecture", lecture.ToString(Plain)
                }
            };
        }

        // ---------------------------------------------------------------- graduation day

        /// <summary>Why graduation day cannot be held now: not a university, or no graduation is due (it is open five days after results day).</summary>
        public static string GraduationBlocked(SessionAsk ask)
        {
            try
            {
                string why = NotNow();
                if (why != null)
                {
                    return why;
                }
                UniFile f = _state.Charter(ask.Place);
                if (f == null)
                {
                    return UniversityText.WhyNone;
                }
                return UniversityRules.GraduationOpen(f, ask.Day) ? null : UniversityText.WhyGraduation;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return UniversityText.WhyOff;
            }
        }

        /// <summary>The sound choice a Going Public session takes unseen: celebrate the graduates.</summary>
        public static int GraduationPick(SessionAsk ask, int step) => 0;

        /// <summary>Graduation day held: the address moves Standing on top of results day's own.</summary>
        public static SessionOutcome GraduationApply(SessionAsk ask, int[] choices)
        {
            string why = GraduationBlocked(ask);
            UniFile f = why == null ? _state.Charter(ask.Place) : null;
            if (f == null)
            {
                return new SessionOutcome { Done = false, Key = why ?? UniversityText.WhyNone };
            }
            UniAcademy a = AcademyOf(ask.Place, true);
            int address = SchoolRules.Clamp(choices != null && choices.Length > 0 ? choices[0] : 0, 0, 2);
            StandMove add = ApplyStanding(UniversityRules.GraduationAdd(address, UniversityRules.StandingOf(f)), a != null ? a.District : null);   // what Standing took
            f.GraduatedYear = f.Year;
            Written();
            string name = a != null ? a.Name : NameOfPlace(ask.Place);
            Check("graduation", name + ": the address " + address + " moved Standing " + UniversityText.Move(add), f.GraduatedYear == f.Year);
            return new SessionOutcome
            {
                Done = true, Key = UniversityText.GraduationNotice(f.Year, f.Place),
                Pairs = new[] { "university", name, "move", UniversityText.Move(add), "score", f.Results.ToString(Plain) }
            };
        }

        // One "Universities check (...)" line for an event of the desk, with Developer diagnostics on.
        private static void Check(string what, string line, bool pass)
        {
            if (Verbose)
            {
                string text = "Universities check (" + what + "): " + line + ": " + (pass ? "PASS" : "FAIL");
                if (pass)
                {
                    Logger?.Info(text);
                }
                else
                {
                    Logger?.Warn(text);
                }
            }
        }
    }
}

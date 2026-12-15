using System;
using RealLifeOverhaul.Sessions;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// The three kinds of desk session a university's owner holds at the academy's own desk (<see cref="SessionDef"/>): founding it, the term board and graduation
    /// day. Game-free, so the checks can hold each whole; the director's callbacks are given when the wiring makes them. Each is held where the academy business
    /// stands (<see cref="UniversityRules.AcademyType"/>), at the owner's own computer workstation among at least six. COST: static data, read on a click, an
    /// hour's turn and a page; nothing per frame.
    /// </summary>
    public static class UniversityKinds
    {
        private static readonly string[] Types = { UniversityRules.AcademyType };

        private static SessionChoice C(string key, int minutes) => new SessionChoice { NameKey = key, TradeKey = key + "_trade", Minutes = minutes };

        /// <summary>
        /// Founding the university: one step, the kind of university, which is its first focus. Held once; the charter fee is paid when the sitting is whole. An offer
        /// (<see cref="SessionDef.Offer"/>): an academy that meets its terms is not reminded of it every morning, and the owner who does not want one is left alone.
        /// </summary>
        public static SessionDef Charter(Func<SessionAsk, string> blocked, Func<SessionAsk, int[], SessionOutcome> apply, Func<SessionAsk, int, int> pick)
        {
            return new SessionDef
            {
                Id = UniversityRules.SessionCharter, TitleKey = "reallife_university_charter_title", AboutKey = "reallife_university_charter_about", Types = Types, EveryDays = 1,
                Hour = 10, BaseMinutes = 30, Delegable = false, OwnDesk = true, DesksLeast = UniversityRules.CharterDesks, Offer = true,
                Steps = new[]
                {
                    new SessionStep
                    {
                        TitleKey = "reallife_university_charter_step_kind",
                        Choices = new[] { C("reallife_university_charter_teaching", 0), C("reallife_university_charter_research", 0), C("reallife_university_charter_careers", 0) }
                    }
                },
                Blocked = blocked, Apply = apply, Pick = pick
            };
        }

        /// <summary>The term board: once a term, the focus, the marking policy and how long the dean lectures. A manager takes it with the sound choices and no lectures.</summary>
        public static SessionDef Term(Func<SessionAsk, string> blocked, Func<SessionAsk, int[], SessionOutcome> apply, Func<SessionAsk, int, int> pick)
        {
            return new SessionDef
            {
                Id = UniversityRules.SessionTerm, TitleKey = "reallife_university_term_title", AboutKey = "reallife_university_term_about", Types = Types, EveryDays = 1,
                Hour = 10, BaseMinutes = 20, Delegable = true, OwnDesk = true, DesksLeast = 1,
                Steps = new[]
                {
                    new SessionStep
                    {
                        TitleKey = "reallife_university_term_step_focus",
                        Choices = new[] { C("reallife_university_term_teaching", 0), C("reallife_university_term_research", 0), C("reallife_university_term_careers", 0) }
                    },
                    new SessionStep
                    {
                        TitleKey = "reallife_university_term_step_marking",
                        Choices = new[] { C("reallife_university_term_strict", 0), C("reallife_university_term_fair", 0), C("reallife_university_term_generous", 0) }
                    },
                    new SessionStep
                    {
                        TitleKey = "reallife_university_term_step_lectures",
                        Choices = new[]
                        {
                            C("reallife_university_term_lecture_none", UniversityRules.LectureMinutes[0]), C("reallife_university_term_lecture_hour", UniversityRules.LectureMinutes[1]),
                            C("reallife_university_term_lecture_two", UniversityRules.LectureMinutes[2])
                        }
                    }
                },
                Blocked = blocked, Apply = apply, Pick = pick
            };
        }

        /// <summary>Graduation day: for five days after results day, the address to the graduates. Not delegable: the owner stands up.</summary>
        public static SessionDef Graduation(Func<SessionAsk, string> blocked, Func<SessionAsk, int[], SessionOutcome> apply, Func<SessionAsk, int, int> pick)
        {
            return new SessionDef
            {
                Id = UniversityRules.SessionGraduation, TitleKey = "reallife_university_grad_title", AboutKey = "reallife_university_grad_about", Types = Types, EveryDays = 1,
                Hour = 11, BaseMinutes = 20, Delegable = false, OwnDesk = true, DesksLeast = 1,
                Steps = new[]
                {
                    new SessionStep
                    {
                        TitleKey = "reallife_university_grad_step_address",
                        Choices = new[] { C("reallife_university_grad_celebrate", 0), C("reallife_university_grad_faculty", 0), C("reallife_university_grad_city", 0) }
                    }
                },
                Blocked = blocked, Apply = apply, Pick = pick
            };
        }
    }
}

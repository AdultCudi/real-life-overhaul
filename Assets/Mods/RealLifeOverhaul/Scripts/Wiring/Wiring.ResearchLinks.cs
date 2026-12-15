using System;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The research review (Tech/Research): one desk session, put into the sessions' registry while the research part runs and taken out when it stops. It is held at the owner's own desk in
        /// the office of a firm that has a lab, every fortnight, or by a manager the player has hired at the strength their skill gives. Three questions: which branch of the tree the lab
        /// pushes, how hard, and what it does with its work (publish it, patent it or keep it in house). The rules and the notice are the director's (TechDirector.ResearchDesk). Nothing per
        /// frame: a click, or a manager's hour.
        /// </summary>
        public static class ResearchLinks
        {
            public const string Id = "tech_research";
            private const string Mod = "reallife", D = Mod + "_research_desk_";   // the keys' start, written so the source holds no key prefix as a literal

            internal static void Connect()
            {
                TechBridges.ResearchSessions = Hold;
            }

            internal static void Disconnect()
            {
                Hold(false);
                TechBridges.ResearchSessions = null;
            }

            private static void Hold(bool on)
            {
                try
                {
                    if (on)
                    {
                        SessionRegistry.Add(Kind());
                    }
                    else
                    {
                        SessionRegistry.Remove(Id);
                    }
                }
                catch (Exception e)
                {
                    Fault("ResearchLinks.Hold", e);
                }
            }

            private static SessionChoice C(string choice, int minutes) => new SessionChoice { NameKey = D + choice, TradeKey = D + choice + "_trade", Minutes = minutes };

            // The types that make products of a tree: a game studio joins once the Game tree stands.
            private static string[] Types() => ResearchCatalogue.Stands((int)ResearchTree.Game)
                ? new[] { TechTypes.SoftwareStudio, TechTypes.GameStudio, TechTypes.Consultancy, TechTypes.Security, TechTypes.AiLab, FirmsGame.WebAgency }
                : new[] { TechTypes.SoftwareStudio, TechTypes.Consultancy, TechTypes.Security, TechTypes.AiLab, FirmsGame.WebAgency };

            internal static SessionDef Kind()
            {
                var def = new SessionDef
                {
                    Id = Id, TitleKey = D + "title", AboutKey = D + "about", Types = Types(), EveryDays = ResearchCatalogue.ReviewDays, Hour = 11, BaseMinutes = 30, Delegable = true, OwnDesk = true,
                    DesksLeast = 1, Reminds = false,   // the lab tells a review due in its own words, with the way to its page (ResearchNotes): the 09:00 reminder would say it twice the same morning
                    Steps = new[]
                    {
                        new SessionStep { TitleKey = D + "step_push", Choices = new[] { C("push_build", 15), C("push_run", 15), C("push_grow", 15) } },
                        new SessionStep { TitleKey = D + "step_hard", Choices = new[] { C("hard_steady", 0), C("hard_crash", 10), C("hard_careful", 10) } },
                        new SessionStep { TitleKey = D + "step_results", Choices = new[] { C("results_publish", 10), C("results_patent", 15), C("results_keep", 0) } }
                    }
                };
                def.Blocked = ask => Blocked(ask);
                def.Pick = (ask, step) => Pick(ask, step);
                def.Apply = (ask, choices) => Apply(ask, choices);
                def.Subject = ask => Subject(ask);
                return def;
            }

            private static string Blocked(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.ResearchBlocked(ask.Place) : D + "why_off";
                }
                catch (Exception e)
                {
                    Fault("ResearchLinks.Blocked", e);
                    return D + "why_off";
                }
            }

            private static int Pick(SessionAsk ask, int step)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.ResearchPick(ask.Place, step) : 0;
                }
                catch (Exception e)
                {
                    Fault("ResearchLinks.Pick", e);
                    return 0;
                }
            }

            private static string Subject(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.ResearchSubject(ask.Place) : string.Empty;
                }
                catch (Exception e)
                {
                    Fault("ResearchLinks.Subject", e);
                    return string.Empty;
                }
            }

            private static SessionOutcome Apply(SessionAsk ask, int[] choices)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null)
                    {
                        return new SessionOutcome { Done = false, Key = D + "why_off" };
                    }
                    int strength = SessionRules.Strength(ask.ByManager, ask.Skill);
                    bool done = tech.ResearchReview(ask.Place, ask.Name, strength, choices, out string key, out string[] pairs);
                    return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
                }
                catch (Exception e)
                {
                    Fault("ResearchLinks.Apply", e);
                    return new SessionOutcome { Done = false, Key = D + "why_off" };
                }
            }
        }
    }
}

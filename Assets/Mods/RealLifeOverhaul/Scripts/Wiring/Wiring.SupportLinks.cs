using System;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The support companies (Tech/Support/SupportRules) with the desk sessions: the queue review and the contract talks, put into the sessions' registry while the part runs and taken out when
        /// it stops. Both are held at the owner's desk of a support company. The review is due once a week and a manager can take it (keeping the owner's order of answering); a contract is
        /// signed by the owner alone, whenever an offer waits. Nothing per frame: a callback runs on a click.
        /// </summary>
        public static class SupportLinks
        {
            public const string QueueId = SupportCatalogue.QueueSession;
            public const string TalksId = SupportCatalogue.TalksSession;

            private static readonly string[] Types = { TechTypes.SupportCompany };

            internal static void Connect()
            {
                SupportBridges.Sessions = Hold;
            }

            internal static void Disconnect()
            {
                Hold(false);
                SupportBridges.Reset();
            }

            private static void Hold(bool on)
            {
                try
                {
                    if (on)
                    {
                        SessionRegistry.Add(Queue());
                        SessionRegistry.Add(Talks());
                    }
                    else
                    {
                        SessionRegistry.Remove(QueueId);
                        SessionRegistry.Remove(TalksId);
                    }
                }
                catch (Exception e)
                {
                    Fault("SupportLinks.Hold", e);
                }
            }

            private static SessionChoice C(string name, string trade, int minutes) => new SessionChoice { NameKey = name, TradeKey = trade, Minutes = minutes };

            // Two steps of three: who the pool answers first, and what the team is put on for a week.
            internal static SessionDef Queue()
            {
                var def = new SessionDef
                {
                    Id = QueueId, TitleKey = "reallife_sup_queue_title", AboutKey = "reallife_sup_queue_about", Types = Types, EveryDays = SupportCatalogue.BoostDays, Hour = 10,
                    BaseMinutes = 20, Delegable = true, OwnDesk = true, DesksLeast = 1,
                    Steps = new[]
                    {
                        new SessionStep
                        {
                            TitleKey = "reallife_sup_queue_policy_step", Choices = new[]
                            {
                                C("reallife_sup_policy_0", "reallife_sup_policy_0_trade", 10), C("reallife_sup_policy_1", "reallife_sup_policy_1_trade", 10),
                                C("reallife_sup_policy_2", "reallife_sup_policy_2_trade", 10)
                            }
                        },
                        new SessionStep
                        {
                            TitleKey = "reallife_sup_queue_mode_step", Choices = new[]
                            {
                                C("reallife_sup_mode_0", "reallife_sup_mode_0_trade", 0), C("reallife_sup_mode_1", "reallife_sup_mode_1_trade", 30),
                                C("reallife_sup_mode_2", "reallife_sup_mode_2_trade", 30)
                            }
                        }
                    }
                };
                def.Pick = QueuePick;
                def.Blocked = QueueBlocked;
                def.Apply = QueueApply;
                return def;
            }

            // Three steps of three: the term, the level against what was asked, and whether to sign at all.
            internal static SessionDef Talks()
            {
                var def = new SessionDef
                {
                    Id = TalksId, TitleKey = "reallife_sup_talks_title", AboutKey = "reallife_sup_talks_about", Types = Types, EveryDays = 1, Hour = 11, BaseMinutes = 30, Delegable = false,
                    OwnDesk = true, DesksLeast = 1,
                    Steps = new[]
                    {
                        new SessionStep
                        {
                            TitleKey = "reallife_sup_talks_term_step", Choices = new[]
                            {
                                C("reallife_sup_talks_term_0", "reallife_sup_talks_term_0_trade", 10), C("reallife_sup_talks_term_1", "reallife_sup_talks_term_1_trade", 10),
                                C("reallife_sup_talks_term_2", "reallife_sup_talks_term_2_trade", 20)
                            }
                        },
                        new SessionStep
                        {
                            TitleKey = "reallife_sup_talks_level_step", Choices = new[]
                            {
                                C("reallife_sup_talks_level_0", "reallife_sup_talks_level_0_trade", 0), C("reallife_sup_talks_level_1", "reallife_sup_talks_level_1_trade", 20),
                                C("reallife_sup_talks_level_2", "reallife_sup_talks_level_2_trade", 10)
                            }
                        },
                        new SessionStep
                        {
                            TitleKey = "reallife_sup_talks_sign_step", Choices = new[]
                            {
                                C("reallife_sup_talks_sign_0", "reallife_sup_talks_sign_0_trade", 0), C("reallife_sup_talks_sign_1", "reallife_sup_talks_sign_1_trade", 0),
                                C("reallife_sup_talks_sign_2", "reallife_sup_talks_sign_2_trade", 0)
                            }
                        }
                    }
                };
                def.Pick = TalksPick;
                def.Blocked = TalksBlocked;
                def.Refuses = TalksRefuses;
                def.Apply = TalksApply;
                def.Subject = TalksSubject;
                return def;
            }

            // What a manager who holds the review chooses: the owner's order of answering kept, and the team put where its tickets say.
            private static int QueuePick(SessionAsk ask, int step)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.SupportQueuePick(ask.Place, step) : 0;
                }
                catch (Exception e)
                {
                    Fault("SupportLinks.QueuePick", e);
                    return 0;
                }
            }

            private static string QueueBlocked(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.SupportQueueBlocked(ask.Place) : "reallife_sup_desk_why_none";
                }
                catch (Exception e)
                {
                    Fault("SupportLinks.QueueBlocked", e);
                    return "reallife_sup_desk_why_none";
                }
            }

            private static string TalksBlocked(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.SupportTalksBlocked(ask.Place) : "reallife_sup_desk_why_none";
                }
                catch (Exception e)
                {
                    Fault("SupportLinks.TalksBlocked", e);
                    return "reallife_sup_desk_why_none";
                }
            }

            // A signature the firm cannot give is refused before the time is sat. After a fault nothing is refused here: the signing asks again.
            private static string TalksRefuses(SessionAsk ask, int[] choices)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.SupportTalksRefuses(ask.Place, choices) : null;
                }
                catch (Exception e)
                {
                    Fault("SupportLinks.TalksRefuses", e);
                    return null;
                }
            }

            // What is chosen unseen where the panel is hidden: after a fault the offer is left waiting (the last step's third choice).
            private static int TalksPick(SessionAsk ask, int step)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.SupportTalksPick(ask.Place, step) : step == 2 ? 2 : 0;
                }
                catch (Exception e)
                {
                    Fault("SupportLinks.TalksPick", e);
                    return step == 2 ? 2 : 0;
                }
            }

            private static string TalksSubject(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.SupportTalksSubject(ask.Place) : null;
                }
                catch (Exception e)
                {
                    Fault("SupportLinks.TalksSubject", e);
                    return null;
                }
            }

            private static SessionOutcome QueueApply(SessionAsk ask, int[] choices)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null)
                    {
                        return new SessionOutcome { Done = false, Key = "reallife_sup_desk_why_none" };
                    }
                    bool done = tech.SupportQueueSession(ask.Place, choices, out string key, out string[] pairs);
                    return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
                }
                catch (Exception e)
                {
                    Fault("SupportLinks.QueueApply", e);
                    return new SessionOutcome { Done = false, Key = "reallife_sup_desk_why_none" };
                }
            }

            private static SessionOutcome TalksApply(SessionAsk ask, int[] choices)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null)
                    {
                        return new SessionOutcome { Done = false, Key = "reallife_sup_desk_why_none" };
                    }
                    bool done = tech.SupportTalksSession(ask.Place, choices, out string key, out string[] pairs);
                    return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
                }
                catch (Exception e)
                {
                    Fault("SupportLinks.TalksApply", e);
                    return new SessionOutcome { Done = false, Key = "reallife_sup_desk_why_none" };
                }
            }
        }
    }
}

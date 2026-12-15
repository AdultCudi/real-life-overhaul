using System;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// Products at work for clients (Tech/Deploy/DeployRules) with the desk sessions: the client meeting and the incident call, put into the sessions' registry while
        /// the part runs and taken out when it stops. Each
        /// is held at the owner's desk of a software studio, an IT consultancy, a cybersecurity firm or an AI lab, never by a manager. The customers a product brings an own business join business
        /// pressure's chain of ambient figures (wrapping what is there, taken off first on disconnect) and the figure is written again when a deal changes it. Nothing per frame: a callback runs on
        /// a click, and the chain's link is a dictionary look-up when business pressure writes a figure.
        /// </summary>
        public static class DeployLinks
        {
            public const string MeetId = "tech_deploy_meet";
            public const string CallId = "tech_deploy_call";

            private static readonly string[] Types = { TechTypes.SoftwareStudio, TechTypes.Consultancy, TechTypes.Security, TechTypes.AiLab };

            private static Func<BuildingRegistration, int> _ambientBefore;

            internal static void Connect()
            {
                DeployBridges.Sessions = Hold;
                DeployBridges.Footfall = Footfall;
                DeployBridges.FootfallOn = () => Settings.Business && BusinessDirector.Instance != null;
                _ambientBefore = BusinessGame.Ambient;
                BusinessGame.Ambient = Ambient;
            }

            internal static void Disconnect()
            {
                Hold(false);
                BusinessGame.Ambient = _ambientBefore;   // the rival tycoons', the loyalty cards' and the others' links after ours have taken theirs off already
                _ambientBefore = null;
                DeployBridges.Reset();
            }

            // An own client's promotion figure written again as it should stand now, through business pressure's own call.
            private static bool Footfall(string place)
            {
                try
                {
                    BuildingRegistration reg = BusinessGame.Find(place);
                    return reg != null && BusinessDirector.Footfall(reg, true, false, out int _, out int _);
                }
                catch (Exception e)
                {
                    Fault("DeployLinks.Footfall", e);
                    return false;
                }
            }

            private static int Ambient(BuildingRegistration reg)
            {
                int before = 0;
                try
                {
                    before = _ambientBefore != null ? _ambientBefore(reg) : 0;
                }
                catch (Exception e)
                {
                    Fault("DeployLinks.Ambient (the pairings before)", e);
                }
                try
                {
                    return before + TechDirector.DeployFootfallOf(reg);
                }
                catch (Exception e)
                {
                    Fault("DeployLinks.Ambient", e);
                    return before;
                }
            }

            private static void Hold(bool on)
            {
                try
                {
                    if (on)
                    {
                        SessionRegistry.Add(Meet());
                        SessionRegistry.Add(Call());
                    }
                    else
                    {
                        SessionRegistry.Remove(MeetId);
                        SessionRegistry.Remove(CallId);
                    }
                }
                catch (Exception e)
                {
                    Fault("DeployLinks.Hold", e);
                }
            }

            private static SessionChoice C(string name, string trade, int minutes) => new SessionChoice { NameKey = name, TradeKey = trade, Minutes = minutes };

            // Three steps of three, as the game's panel has three keys (SessionRules.StepChoicesMost): how the meeting opens, how the client pays, and the kind of deal.
            internal static SessionDef Meet()
            {
                var def = new SessionDef
                {
                    Id = MeetId, TitleKey = "reallife_dep_desk_meet_title", AboutKey = "reallife_dep_desk_meet_about", Types = Types, EveryDays = 1, Hour = 11, BaseMinutes = 30,
                    Delegable = false, OwnDesk = true, DesksLeast = 1,
                    Steps = new[]
                    {
                        new SessionStep
                        {
                            TitleKey = "reallife_dep_desk_open_step", Choices = new[]
                            {
                                C("reallife_dep_desk_open_take", "reallife_dep_desk_open_take_trade", 20), C("reallife_dep_desk_open_push", "reallife_dep_desk_open_push_trade", 40),
                                C("reallife_dep_desk_open_pass", "reallife_dep_desk_open_pass_trade", 0)
                            }
                        },
                        new SessionStep
                        {
                            TitleKey = "reallife_dep_desk_form_step", Choices = new[]
                            {
                                C("reallife_dep_desk_form_flat", "reallife_dep_desk_form_flat_trade", 0), C("reallife_dep_desk_form_royalty", "reallife_dep_desk_form_royalty_trade", 0),
                                C("reallife_dep_desk_form_share", "reallife_dep_desk_form_share_trade", 0)
                            }
                        },
                        new SessionStep
                        {
                            TitleKey = "reallife_dep_desk_deal_step", Choices = new[]
                            {
                                C("reallife_dep_desk_deal_plain", "reallife_dep_desk_deal_plain_trade", 0), C("reallife_dep_desk_deal_exclusive", "reallife_dep_desk_deal_exclusive_trade", 30),
                                C("reallife_dep_desk_deal_pilot", "reallife_dep_desk_deal_pilot_trade", 10)
                            }
                        }
                    }
                };
                def.Pick = (ask, step) => 0;
                def.Blocked = Blocked;
                def.Apply = Apply;
                def.Subject = Subject;
                return def;
            }

            // One step of three: how the firm answers a client that was hacked through its product. The answer only changes what the client may do next (the claim chance).
            internal static SessionDef Call()
            {
                var def = new SessionDef
                {
                    Id = CallId, TitleKey = "reallife_dep_call_title", AboutKey = "reallife_dep_call_about", Types = Types, EveryDays = 1, Hour = 11, BaseMinutes = 15, Delegable = false,
                    OwnDesk = true, DesksLeast = 1,
                    Steps = new[]
                    {
                        new SessionStep
                        {
                            TitleKey = "reallife_dep_call_step", Choices = new[]
                            {
                                C("reallife_dep_call_site", "reallife_dep_call_site_trade", 30), C("reallife_dep_call_team", "reallife_dep_call_team_trade", 15),
                                C("reallife_dep_call_wait", "reallife_dep_call_wait_trade", 0)
                            }
                        }
                    }
                };
                def.Pick = (ask, step) => 0;
                def.Blocked = CallBlocked;
                def.Apply = CallApply;
                def.Subject = CallSubject;
                return def;
            }

            private static string CallBlocked(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.DeployCallBlocked(ask.Place) : "reallife_dep_call_why_none";
                }
                catch (Exception e)
                {
                    Fault("DeployLinks.CallBlocked", e);
                    return "reallife_dep_call_why_none";
                }
            }

            private static string CallSubject(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.DeployCallSubject(ask.Place) : null;
                }
                catch (Exception e)
                {
                    Fault("DeployLinks.CallSubject", e);
                    return null;
                }
            }

            private static SessionOutcome CallApply(SessionAsk ask, int[] choices)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null)
                    {
                        return new SessionOutcome { Done = false, Key = "reallife_dep_call_why_none" };
                    }
                    bool done = tech.DeployCallSession(ask.Place, choices, out string key, out string[] pairs);
                    return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
                }
                catch (Exception e)
                {
                    Fault("DeployLinks.CallApply", e);
                    return new SessionOutcome { Done = false, Key = "reallife_dep_call_why_none" };
                }
            }

            private static string Blocked(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.DeployBlocked(ask.Place) : "reallife_dep_desk_why_none";
                }
                catch (Exception e)
                {
                    Fault("DeployLinks.Blocked", e);
                    return "reallife_dep_desk_why_none";
                }
            }

            private static string Subject(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.DeploySubject(ask.Place) : null;
                }
                catch (Exception e)
                {
                    Fault("DeployLinks.Subject", e);
                    return null;
                }
            }

            private static SessionOutcome Apply(SessionAsk ask, int[] choices)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null)
                    {
                        return new SessionOutcome { Done = false, Key = "reallife_dep_desk_why_none" };
                    }
                    bool done = tech.DeploySession(ask.Place, choices, out string key, out string[] pairs);
                    return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
                }
                catch (Exception e)
                {
                    Fault("DeployLinks.Apply", e);
                    return new SessionOutcome { Done = false, Key = "reallife_dep_desk_why_none" };
                }
            }
        }
    }
}

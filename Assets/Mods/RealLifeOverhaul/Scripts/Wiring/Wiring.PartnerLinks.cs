using System;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The partnership talks (Tech/Partners): one desk session, put into the sessions' registry while the partnerships part runs and taken out when it stops. It is held at the owner's own
        /// desk in a tech firm's office, only once a partner has been asked to the table from the product's page, and no manager takes it: the help asked, what the partner brings, who carries
        /// the costs and the term. The partner's answer, the fee and the deal are the director's (TechDirector.PartnerDesk). Nothing per frame: a click, or a page drawn.
        /// </summary>
        public static class PartnerLinks
        {
            public const string Id = "tech_partner";

            private static readonly string[] Types =
            {
                TechTypes.SoftwareStudio, TechTypes.GameStudio, TechTypes.Consultancy, TechTypes.Security, TechTypes.AiLab, FirmsGame.WebAgency, FirmsGame.GraphicDesigner
            };

            internal static void Connect()
            {
                TechBridges.PartnerSessions = Hold;
                TechBridges.ResearchPartnered = Partnered;   // a rival that is a firm's partner does not learn from that firm's lab
            }

            internal static void Disconnect()
            {
                Hold(false);
                TechBridges.PartnerSessions = null;
                TechBridges.ResearchPartnered = null;
            }

            private static bool Partnered(RivalProduct rival, string place)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null && tech.ResearchPartneredWith(rival, place);
                }
                catch (Exception e)
                {
                    Fault("PartnerLinks.Partnered", e);
                    return false;
                }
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
                    Fault("PartnerLinks.Hold", e);
                }
            }

            internal static SessionDef Kind()
            {
                var def = new SessionDef
                {
                    Id = Id, TitleKey = "reallife_tech_desk_partner_title", AboutKey = "reallife_tech_desk_partner_about", Types = Types, EveryDays = 1, Hour = 11,
                    BaseMinutes = PartnerCatalogue.BaseMinutes, Delegable = false, OwnDesk = true, DesksLeast = 1, Steps = PartnerText.Steps()
                };
                def.Blocked = ask => Blocked(ask);
                def.Subject = ask => Subject(ask);
                def.Pick = (ask, step) => Pick(ask, step);
                def.Apply = (ask, choices) => Apply(ask, choices);
                return def;
            }

            private static string Blocked(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.PartnerBlocked(ask.Place) : "reallife_tech_desk_partner_why_off";
                }
                catch (Exception e)
                {
                    Fault("PartnerLinks.Blocked", e);
                    return "reallife_tech_desk_partner_why_off";
                }
            }

            private static string Subject(SessionAsk ask)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.PartnerSubject(ask.Place) : string.Empty;
                }
                catch (Exception e)
                {
                    Fault("PartnerLinks.Subject", e);
                    return string.Empty;
                }
            }

            private static int Pick(SessionAsk ask, int step)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.PartnerPick(ask.Place, step) : 0;
                }
                catch (Exception e)
                {
                    Fault("PartnerLinks.Pick", e);
                    return 0;
                }
            }

            private static SessionOutcome Apply(SessionAsk ask, int[] choices)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null)
                    {
                        return new SessionOutcome { Done = false, Key = "reallife_tech_desk_partner_why_off" };
                    }
                    bool done = tech.PartnerSession(ask.Place, ask.Name, choices, out string key, out string[] pairs);
                    return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
                }
                catch (Exception e)
                {
                    Fault("PartnerLinks.Apply", e);
                    return new SessionOutcome { Done = false, Key = "reallife_tech_desk_partner_why_off" };
                }
            }
        }
    }
}

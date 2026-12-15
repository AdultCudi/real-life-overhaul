using System;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Utilities;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The player's broadband company at the headquarters' desk (Utilities/Lines): the one desk session, "Line tender", put into the sessions' registry while Competing line providers is
        /// on and the
        /// company runs a network (the utilities ask through <see cref="UtilitiesBridges.LineSessions"/>), and the bridges the tenders read from Tech: the destination at the headquarters (the Tech
        /// app's own Go to the desk) and the cast of rival firms that put the tenders out. The session is held at the owner's own desk of the headquarters only while a tender waits, in the
        /// game's activity panel, by the player or by a manager. Nothing per frame: a click, or a page drawn.
        /// </summary>
        public static class LineMarketLinks
        {
            private static readonly SessionStep[] Steps =
            {
                new SessionStep
                {
                    TitleKey = "reallife_util_line_step_price",
                    Choices = new[]
                    {
                        new SessionChoice { NameKey = "reallife_util_line_stance_undercut", TradeKey = "reallife_util_line_stance_undercut_trade", Minutes = LineMarketCatalogue.StanceMinutes[0] },
                        new SessionChoice { NameKey = "reallife_util_line_stance_match", TradeKey = "reallife_util_line_stance_match_trade", Minutes = LineMarketCatalogue.StanceMinutes[1] },
                        new SessionChoice { NameKey = "reallife_util_line_stance_premium", TradeKey = "reallife_util_line_stance_premium_trade", Minutes = LineMarketCatalogue.StanceMinutes[2] }
                    }
                },
                new SessionStep
                {
                    TitleKey = "reallife_util_line_step_crew",
                    Choices = new[]
                    {
                        new SessionChoice { NameKey = "reallife_util_line_crew_fast", TradeKey = "reallife_util_line_crew_fast_trade", Minutes = LineMarketCatalogue.CrewMinutes[0] },
                        new SessionChoice { NameKey = "reallife_util_line_crew_standard", TradeKey = "reallife_util_line_crew_standard_trade", Minutes = LineMarketCatalogue.CrewMinutes[1] },
                        new SessionChoice { NameKey = "reallife_util_line_crew_economy", TradeKey = "reallife_util_line_crew_economy_trade", Minutes = LineMarketCatalogue.CrewMinutes[2] }
                    }
                }
            };

            private static SessionDef _kind;

            internal static void Connect()
            {
                UtilitiesBridges.LineSessions = Hold;
                UtilitiesBridges.Destination = FirmsGame.Destination;
                UtilitiesBridges.RivalNames = () => HiringCatalogue.RivalFirms;
            }

            internal static void Disconnect()
            {
                Hold(false);
                _kind = null;
                UtilitiesBridges.LineSessions = null;
                UtilitiesBridges.Destination = null;
                UtilitiesBridges.RivalNames = null;
            }

            private static void Hold(bool on)
            {
                try
                {
                    if (on)
                    {
                        if (SessionRegistry.Find(LineMarketCatalogue.SessionId) == null)
                        {
                            SessionRegistry.Add(_kind ?? (_kind = Kind()));   // one kind, kept: a sitting at the desk holds this very object, and the hour's look never puts a new one in its place
                        }
                    }
                    else
                    {
                        SessionRegistry.Remove(LineMarketCatalogue.SessionId);
                    }
                }
                catch (Exception e)
                {
                    Fault("LineMarketLinks.Hold", e);
                }
            }

            internal static SessionDef Kind()
            {
                var def = new SessionDef
                {
                    Id = LineMarketCatalogue.SessionId, TitleKey = "reallife_util_line_title", AboutKey = "reallife_util_line_about", Types = new[] { UtilitiesGame.HeadquartersType },
                    EveryDays = 1, Hour = 10, BaseMinutes = LineMarketCatalogue.BaseMinutes, Delegable = true, OwnDesk = true, DesksLeast = 1, Reminds = false, Steps = Steps
                };
                def.Blocked = ask => Blocked();
                def.Pick = (ask, step) => step == 0 ? LineMarketCatalogue.SoundStance : LineMarketCatalogue.SoundCrew;
                def.Subject = ask => Subject();
                def.Apply = (ask, choices) => Apply(choices);
                return def;
            }

            private static string Blocked()
            {
                try
                {
                    LineMarketDirector lines = UtilitiesDirector.Instance != null ? UtilitiesDirector.Instance.Lines : null;
                    return lines != null ? lines.Blocked() : "reallife_util_line_why_closed";
                }
                catch (Exception e)
                {
                    Fault("LineMarketLinks.Blocked", e);
                    return "reallife_util_line_why_closed";
                }
            }

            private static string Subject()
            {
                try
                {
                    LineMarketDirector lines = UtilitiesDirector.Instance != null ? UtilitiesDirector.Instance.Lines : null;
                    return lines != null ? lines.Subject() : string.Empty;
                }
                catch (Exception e)
                {
                    Fault("LineMarketLinks.Subject", e);
                    return string.Empty;
                }
            }

            private static SessionOutcome Apply(int[] choices)
            {
                LineMarketDirector lines = UtilitiesDirector.Instance != null ? UtilitiesDirector.Instance.Lines : null;
                if (lines == null)
                {
                    return new SessionOutcome { Done = false, Key = "reallife_util_line_why_closed" };
                }
                int stance = choices != null && choices.Length > 0 ? choices[0] : LineMarketCatalogue.SoundStance;
                int crew = choices != null && choices.Length > 1 ? choices[1] : LineMarketCatalogue.SoundCrew;
                bool done = lines.Bid(stance, crew, out string key, out string[] pairs);
                return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Entities;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Planner;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Suppliers;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The holding company (HoldingBridges) with the company (a covered business's loss row is quiet and its manager's top-up is a step higher; a linked business's campaign
        /// lifts its neighbours; a merged company's premiums and licences), the tech sector (a covered firm's account leans on the pool; a linked firm's hosting is cheaper; a firm with
        /// investors is not merged), the suppliers (a linked business's orders count toward the volume tiers), business pressure (the staff's mood), the desk sessions (the paper
        /// signed and the board held at the HQ's desk) and the Planner. Connected
        /// after the company and the tech sector and disconnected before them. Nothing per frame; nothing allocated.
        /// </summary>
        public static partial class HoldingLinks
        {
            private const string HeadquartersType = "ba:businesstype_headquarters";
            public const string SignId = "holding_sign", BoardId = "holding_board";

            /// <summary>The group's rows in the Planner, made by the director; this only hands them over.</summary>
            private sealed class HoldingSource : IPlannerSource
            {
                public string Id => "holding";

                public bool Available => Settings.Economy && Settings.EconomyHolding && HoldingDirector.Instance != null && HoldingDirector.Instance.Running;

                public void Collect(int fromDay, int toDay, PlannerList into)
                {
                    IReadOnlyList<HoldingAlert> alerts = HoldingDirector.Instance.Alerts;
                    for (int i = 0; i < alerts.Count; i++)
                    {
                        HoldingAlert alert = alerts[i];
                        PlannerEntry e = into.Add(Id, alert.A, alert.B, PlannerCategory.Business, alert.Day);
                        if (e != null && into.WantText)
                        {
                            e.Title = alert.Title;
                            e.What = alert.What;
                            e.Money = alert.Money;
                            e.IfMissed = alert.IfMissed;
                        }
                    }
                }
            }

            private static readonly HoldingSource Source = new HoldingSource();
            private static readonly string[] Types = { HeadquartersType };

            internal static void Connect()
            {
                HoldingBridges.Mood = Mood;
                HoldingBridges.Question = Question;
                HoldingBridges.TaxLate = TaxLate;
                HoldingBridges.Sessions = Hold;
                HoldingBridges.Investors = Investors;
                HoldingBridges.IsTech = IsTech;
                HoldingBridges.CloudUp = CloudUp;
                CompanyBridges.Covered = HoldingDirector.CoveredAt;
                CompanyBridges.LinkedPlaces = HoldingDirector.LinkedPlaces;
                CompanyBridges.CoverCut = HoldingDirector.CoverCut;
                CompanyBridges.LicenceLead = HoldingDirector.LicenceLead;
                CompanyBridges.GroupSaved = HoldingDirector.Saved;
                TechBridges.GroupCover = HoldingDirector.CoverCents;
                TechBridges.GroupHosting = HoldingDirector.HostingOff;
                TechBridges.GroupSaved = (place, cents) => HoldingDirector.Saved(0, cents / 100);
                SupplierBridges.GroupShare = HoldingDirector.LinkShare;
                SupplierBridges.GroupSaved = (place, cents) => HoldingDirector.Saved(1, cents / 100);
                PlannerDirector.Instance?.AddSource(Source);
                ConnectDeals();
                ConnectLab();
                ConnectBoards();
            }

            internal static void Disconnect()
            {
                Hold(false);
                HoldingBridges.Reset();
                CompanyBridges.Covered = null;
                CompanyBridges.LinkedPlaces = null;
                CompanyBridges.CoverCut = null;
                CompanyBridges.LicenceLead = null;
                CompanyBridges.GroupSaved = null;
                TechBridges.GroupCover = null;
                TechBridges.GroupHosting = null;
                TechBridges.GroupSaved = null;
                TechBridges.MergerAgreed = null;
                SupplierBridges.GroupShare = null;
                SupplierBridges.GroupSaved = null;
                DisconnectLab();
                RivalryBridges.Held = null;
            }

            // The staff of a business feel their mood move by points, the game's own way (business pressure's).
            private static int Mood(string place, int points)
            {
                try
                {
                    BuildingRegistration reg = HoldingGame.RegAt(place);
                    if (reg == null || points == 0)
                    {
                        return 0;
                    }
                    List<EmployeeInstance> staff = BusinessGame.Staff(reg);
                    for (int i = 0; i < staff.Count; i++)
                    {
                        BusinessGame.Mood(staff[i], points);
                    }
                    return staff.Count;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.Mood", e);
                    return 0;
                }
            }

            // A firm with outside investors is not merged: its cap table is a board matter.
            private static bool Investors(string place)
            {
                try
                {
                    return TechDirector.Instance != null && TechDirector.Instance.HasInvestors(place);
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.Investors", e);
                    return true;
                }
            }

            private static bool IsTech(string place)
            {
                try
                {
                    return TechDirector.Instance != null && TechDirector.Instance.IsFirm(place);
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.IsTech", e);
                    return false;
                }
            }

            private static bool CloudUp()
            {
                try
                {
                    return TechDirector.Instance != null && TechDirector.Instance.CloudUp();
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.CloudUp", e);
                    return false;
                }
            }

            private static bool Question()
            {
                try
                {
                    return TechDirector.Instance != null && TechDirector.Instance.AnyBoardQuestion();
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.Question", e);
                    return false;
                }
            }

            private static bool TaxLate()
            {
                try
                {
                    return CompanyDirector.Instance != null && CompanyDirector.Instance.TaxLate();
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.TaxLate", e);
                    return false;
                }
            }

            // The three kinds put into the sessions' registry while the group runs and taken out when it stops.
            private static void Hold(bool on)
            {
                try
                {
                    if (on)
                    {
                        SessionRegistry.Add(SignKind());
                        SessionRegistry.Add(BoardKind());
                        SessionRegistry.Add(TalksKind());
                    }
                    else
                    {
                        SessionRegistry.Remove(SignId);
                        SessionRegistry.Remove(BoardId);
                        SessionRegistry.Remove(TalksId);
                    }
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.Hold", e);
                }
            }

            private static SessionChoice C(string name, string trade, int minutes) => new SessionChoice { NameKey = name, TradeKey = trade, Minutes = minutes };

            /// <summary>The paper in the tray, signed at the owner's desk at an HQ: due while a draft stands. Taken by no manager.</summary>
            internal static SessionDef SignKind()
            {
                var def = new SessionDef
                {
                    Id = SignId, TitleKey = "reallife_hold_desk_sign_title", AboutKey = "reallife_hold_desk_sign_about", Types = Types, EveryDays = 1, Hour = 10, BaseMinutes = 0,
                    Delegable = false, OwnDesk = true, DesksLeast = HoldingCatalogue.UnlockWorkstations,
                    Steps = new[]
                    {
                        new SessionStep
                        {
                            TitleKey = "reallife_hold_desk_sign_step1",
                            Choices = new[]
                            {
                                C("reallife_hold_desk_sign_sign", "reallife_hold_desk_sign_sign_trade", 30),
                                C("reallife_hold_desk_sign_hall", "reallife_hold_desk_sign_hall_trade", 90),
                                C("reallife_hold_desk_sign_later", "reallife_hold_desk_sign_later_trade", 0)
                            }
                        }
                    }
                };
                // No reason (null) is the answer that lets the paper be signed, so a default for a missing director must never stand in for it.
                def.Blocked = ask => Safe(() => HoldingDirector.Instance != null ? HoldingDirector.Instance.SignBlocked(ask.Place) : "reallife_hold_desk_sign_why_none",
                    "reallife_hold_desk_sign_why_none", "HoldingLinks.SignBlocked");
                def.Pick = (ask, step) => 0;
                def.Refuses = (ask, choices) => Safe(() => HoldingDirector.Instance?.SignEarly(choices != null && choices.Length > 0 ? choices[0] : 0), null, "HoldingLinks.SignEarly");
                def.Apply = (ask, choices) =>
                {
                    HoldingDirector d = HoldingDirector.Instance;
                    if (d == null)
                    {
                        return new SessionOutcome { Done = false, Key = "reallife_hold_desk_sign_why_none" };
                    }
                    bool done = d.SignSession(ask.Place, ask.Name, choices != null && choices.Length > 0 ? choices[0] : 2, out string key, out string[] pairs);
                    return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
                };
                return def;
            }

            /// <summary>The board's monthly meeting at the owner's desk at the group's HQ: the month's course, and what is said to the staff. Taken by no manager.</summary>
            internal static SessionDef BoardKind()
            {
                var def = new SessionDef
                {
                    Id = BoardId, TitleKey = "reallife_hold_desk_board_title", AboutKey = "reallife_hold_desk_board_about", Types = Types, EveryDays = HoldingCatalogue.BoardEveryDays,
                    Hour = HoldingCatalogue.BoardHour, BaseMinutes = 0, Delegable = false, OwnDesk = true, DesksLeast = HoldingCatalogue.UnlockWorkstations,
                    Steps = new[]
                    {
                        new SessionStep
                        {
                            TitleKey = "reallife_hold_desk_board_step1",
                            Choices = new[]
                            {
                                C("reallife_hold_desk_board_integrate", "reallife_hold_desk_board_integrate_trade", 60),
                                C("reallife_hold_desk_board_steady", "reallife_hold_desk_board_steady_trade", 30),
                                C("reallife_hold_desk_board_trim", "reallife_hold_desk_board_trim_trade", 30)
                            }
                        },
                        new SessionStep
                        {
                            TitleKey = "reallife_hold_desk_board_step2",
                            Choices = new[]
                            {
                                C("reallife_hold_desk_board_hall", "reallife_hold_desk_board_hall_trade", 60),
                                C("reallife_hold_desk_board_note", "reallife_hold_desk_board_note_trade", 15),
                                C("reallife_hold_desk_board_nothing", "reallife_hold_desk_board_nothing_trade", 0)
                            }
                        }
                    }
                };
                def.Blocked = ask => Safe(() => HoldingDirector.Instance != null ? HoldingDirector.Instance.BoardBlocked(ask.Place) : "reallife_hold_desk_board_why_none",
                    "reallife_hold_desk_board_why_none", "HoldingLinks.BoardBlocked");
                def.Pick = (ask, step) => step == 0 ? 1 : 1;
                def.Refuses = (ask, choices) => Safe(() => HoldingDirector.Instance?.BoardEarly(choices != null && choices.Length > 0 ? choices[0] : 1), null, "HoldingLinks.BoardEarly");
                def.Apply = (ask, choices) =>
                {
                    HoldingDirector d = HoldingDirector.Instance;
                    if (d == null)
                    {
                        return new SessionOutcome { Done = false, Key = "reallife_hold_desk_board_why_none" };
                    }
                    int course = choices != null && choices.Length > 0 ? choices[0] : 1, care = choices != null && choices.Length > 1 ? choices[1] : 2;
                    bool done = d.BoardSession(ask.Place, ask.Name, course, care, out string key, out string[] pairs);
                    return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
                };
                return def;
            }

            private static string Safe(Func<string> work, string fallback, string where)
            {
                try
                {
                    return work();
                }
                catch (Exception e)
                {
                    Fault(where, e);
                    return fallback;
                }
            }
        }
    }
}

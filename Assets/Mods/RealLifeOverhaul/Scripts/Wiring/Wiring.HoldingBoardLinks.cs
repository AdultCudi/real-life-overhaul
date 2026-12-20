using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The boards' talks (stage D of the group) with the tech sector, the desk sessions and the stock market: the group reads a company's firms and the plan of merging two cap
        /// tables from the tech sector (whole money at today's prices; the cap tables keep cents at the start's), has it make the merger, and stands the boards' sitting at the owner's
        /// desk at the group's HQ; the market's test of a listed merger is handed over. Nothing per frame: a page, a click, a sitting.
        /// </summary>
        public static partial class HoldingLinks
        {
            public const string TalksId = "holding_talks";

            private static void ConnectBoards()
            {
                HoldingBridges.BoardPick = BoardPick;
                HoldingBridges.BoardPlanner = BoardPlanner;
                HoldingBridges.BoardMerge = BoardMerge;
                HoldingBridges.Joined = Joined;
                HoldingBridges.RivalMergerNow = RivalMergerNow;
                TechBridges.MergerAgreed = HoldingDirector.AgreedAt;
            }

            // The tech firms among a company's businesses: how many, how many with outside owners, and the one its board speaks for (the one with outside owners, else the most
            // valuable). A firm folded into another's cap table is its survivor's and is not counted.
            private static BoardFirmPick BoardPick(List<string> places)
            {
                var pick = new BoardFirmPick();
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    long best = -1;
                    bool capped = false;
                    for (int i = 0; tech != null && places != null && i < places.Count; i++)
                    {
                        BoardRead r = tech.BoardFirm(places[i]) ? tech.BoardLook(places[i]) : null;
                        if (r == null)
                        {
                            continue;
                        }
                        pick.Firms++;
                        pick.Capped += r.Capped ? 1 : 0;
                        if ((r.Capped && !capped) || (r.Capped == capped && r.ValueCents > best))
                        {
                            pick.Place = r.Place;
                            best = r.ValueCents;
                            capped = r.Capped;
                        }
                    }
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.BoardPick", e);
                    return new BoardFirmPick();
                }
                return pick;
            }

            private static BoardWhy WhyOf(MergeNo why)
            {
                switch (why)
                {
                    case MergeNo.Ok:
                        return BoardWhy.Ok;
                    case MergeNo.Raising:
                        return BoardWhy.Raising;
                    case MergeNo.BothPublic:
                        return BoardWhy.BothPublic;
                    case MergeNo.PublicOther:
                        return BoardWhy.PublicOther;
                    case MergeNo.TooManyLines:
                        return BoardWhy.TooManyLines;
                    case MergeNo.NoValue:
                    case MergeNo.NoShares:
                        return BoardWhy.NoValue;
                    default:
                        return BoardWhy.NoPlan;
                }
            }

            private static BoardSide Side(TechDirector tech, BoardRead r)
            {
                return new BoardSide
                {
                    Place = r.Place, Name = r.Name, Value = tech.Level(r.ValueCents) / 100, ProfitDay = r.ProfitDay / 100, Debt = tech.Level(r.DebtCents) / 100, GrowthBp = r.GrowthBp,
                    Listed = r.Listed, Staff = r.Staff, Capped = r.Capped
                };
            }

            // The plan of merging the joining firm's cap table into the running firm's at the talks' terms, in whole money at today's prices. Null when either firm cannot be read.
            private static BoardPlan BoardPlanner(BoardTalks t)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null || t == null)
                    {
                        return null;
                    }
                    MergeFigures f = tech.BoardFigures(t.PlaceS, t.PlaceO, new MergeTerms { PremiumBp = t.PremiumBp, CashBp = t.CashBp, Seat = t.Seat }, out BoardRead rs, out BoardRead ro);
                    if (f == null || rs == null || ro == null)
                    {
                        return null;
                    }
                    var p = new BoardPlan
                    {
                        Why = WhyOf(f.Why), S = Side(tech, rs), O = Side(tech, ro), Cash = tech.Level(f.Cash) / 100, RatioMille = f.RatioMille, PlayerBeforeS = f.PlayerBeforeS,
                        PlayerBeforeO = f.PlayerBeforeO, PlayerAfter = f.PlayerAfter, ControlLost = f.ControlLost, CoverS = f.CoverS, CoverO = f.CoverO, CoverJoint = f.CoverJoint,
                        PublicS = rs.Listed, Overlap = (rs.Markets & ro.Markets) != 0, SeatFree = f.SeatWho >= 0
                    };
                    if (rs.Held || ro.Held)
                    {
                        p.Why = BoardWhy.Contract;   // a firm under a contract of sale is its buyer's
                    }
                    else if (rs.OnWay || ro.OnWay)
                    {
                        p.Why = BoardWhy.OnWay;      // a listing under way is priced on the firm as it stands
                    }
                    for (int i = 0; i < f.Groups.Count; i++)
                    {
                        MergeGroup g = f.Groups[i];
                        p.Groups.Add(new BoardGroup
                        {
                            Kind = g.Kind, Who = g.Who, Sides = g.Sides, Pull = g.Sides != 3 ? g.Sides : g.ShareOMille > g.ShareSMille ? 2 : 1, Seats = g.Seats, SeatsAfter = g.SeatsAfter,
                            Temper = TechDirector.BoardTemper(g.Kind, g.Who),
                            ValueBefore = tech.Level(g.ValueBefore) / 100, ValueAfter = tech.Level(g.ValueAfter) / 100, CashIn = tech.Level(g.CashIn) / 100,
                            PrefBefore = tech.Level(g.PrefBefore) / 100, PrefAfter = tech.Level(g.PrefAfter) / 100, ShareBeforeMille = g.ShareBeforeMille,
                            ShareAfterMille = g.ShareAfterMille, Name = TechDirector.BoardOwnerName(g.Kind, g.Who)
                        });
                    }
                    return p;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.BoardPlanner", e);
                    return null;
                }
            }

            // The merger itself, made by the tech sector at the talks' terms. Refused with its own reason's key; a fault refuses it.
            private static BoardMade BoardMerge(BoardTalks t)
            {
                var made = new BoardMade();
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null || t == null)
                    {
                        made.Why = "reallife_board_why_off";
                        return made;
                    }
                    BoardDone done = tech.BoardMerge(t.PlaceS, t.PlaceO, new MergeTerms { PremiumBp = t.PremiumBp, CashBp = t.CashBp, Seat = t.Seat }, t.Lines == 1);
                    made.Ok = done != null && done.Ok;
                    if (done == null)
                    {
                        made.Why = "reallife_board_why_gone";
                        return made;
                    }
                    made.Why = done.Why ?? string.Empty;
                    made.Cash = done.Cash;
                    made.Accounts = done.Accounts;
                    made.Moved = done.Moved;
                    made.PlayerAfter = done.PlayerAfter;
                    made.Lines = done.Lines;
                    made.ControlLost = done.ControlLost;
                    made.Name = done.Name ?? string.Empty;
                    return made;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.BoardMerge", e);
                    made.Ok = false;
                    made.Why = "reallife_board_why_figures";
                    return made;
                }
            }

            // A business whose firm shares a cap table with another's since a merger of their boards: its company is not split. Null while the startups' part is off and has no tables to look at.
            private static bool? Joined(string place)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null && tech.CapsKnown ? tech.IsSite(place) || tech.HasSites(place) : (bool?)null;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.Joined", e);
                    return true;
                }
            }

            // The Options' test of a listed merger: the market's own, with the sentence its news tells.
            private static string RivalMergerNow()
            {
                try
                {
                    MarketDirector market = MarketDirector.Instance;
                    return market != null ? market.TestRivalMerger() : null;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.RivalMergerNow", e);
                    return null;
                }
            }

            /// <summary>
            /// The boards' sitting at the owner's desk at the group's HQ, while talks stand: the player holds the terms, sweetens the exchange or adds cash, and makes a case; each
            /// body of owners whose say is needed answers by its chance, shown before each choice. Taken by no manager.
            /// </summary>
            internal static SessionDef TalksKind()
            {
                var def = new SessionDef
                {
                    Id = TalksId, TitleKey = "reallife_board_desk_title", AboutKey = "reallife_board_desk_about", Types = Types, EveryDays = 1, Hour = 10, BaseMinutes = 0,
                    Delegable = false, OwnDesk = true, DesksLeast = HoldingCatalogue.UnlockWorkstations,
                    Steps = new[]
                    {
                        new SessionStep
                        {
                            TitleKey = "reallife_board_desk_step1",
                            Choices = new[]
                            {
                                C("reallife_board_desk_hold", "reallife_board_desk_hold_trade", 60),
                                C("reallife_board_desk_sweeten", "reallife_board_desk_sweeten_trade", 60),
                                C("reallife_board_desk_cash", "reallife_board_desk_cash_trade", 60)
                            }
                        },
                        new SessionStep
                        {
                            TitleKey = "reallife_board_desk_step2",
                            Choices = new[]
                            {
                                C("reallife_board_desk_money", "reallife_board_desk_money_trade", 30),
                                C("reallife_board_desk_future", "reallife_board_desk_future_trade", 30),
                                C("reallife_board_desk_rights", "reallife_board_desk_rights_trade", 30)
                            }
                        }
                    }
                };
                // No reason (null) is the answer that lets the boards sit, so a default for a missing director must never stand in for it.
                def.Blocked = ask => Safe(() => HoldingDirector.Instance != null ? HoldingDirector.Instance.TalksBlocked(ask.Place) : "reallife_board_desk_why_none",
                    "reallife_board_desk_why_none", "HoldingLinks.TalksBlocked");
                def.Pick = (ask, step) => 0;
                def.Refuses = (ask, choices) => Safe(() => HoldingDirector.Instance?.TalksEarly(choices != null && choices.Length > 0 ? choices[0] : 0), null, "HoldingLinks.TalksEarly");
                def.Lines = (ask, step, choices) =>
                {
                    try
                    {
                        return HoldingDirector.Instance?.TalksLines(step, choices);
                    }
                    catch (Exception e)
                    {
                        Fault("HoldingLinks.TalksLines", e);
                        return null;
                    }
                };
                def.Apply = (ask, choices) =>
                {
                    HoldingDirector d = HoldingDirector.Instance;
                    if (d == null)
                    {
                        return new SessionOutcome { Done = false, Key = "reallife_board_desk_why_none" };
                    }
                    int answer = choices != null && choices.Length > 0 ? choices[0] : HoldingDirector.AnswerHold;
                    int emphasis = choices != null && choices.Length > 1 ? choices[1] + 1 : BoardRules.EmphasisNone;
                    bool done = d.TalksSit(ask.Place, answer, emphasis, out string key, out string[] pairs, out bool bad);
                    return new SessionOutcome { Done = done, Key = key, Pairs = pairs, Bad = bad };
                };
                return def;
            }
        }
    }
}

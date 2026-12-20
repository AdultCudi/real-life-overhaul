using System;
using System.Collections.Generic;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Population;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// Exits (Tech/Venture/ExitRules) with the rest of the mod (ExitBridges): the city's banks and listed companies from the stock market, a firm handed to its
        /// buyer as the game's sale of a business ends one, a founder's record from the living population, a skill learnt through the careers' own learning, and two
        /// desk sessions (an offer for the firm; the roadshow before a listing) put into the sessions' registry while the venture part runs. Nothing per frame:
        /// each is asked on a day, a click or a session.
        /// </summary>
        public static class ExitLinks
        {
            public const string OfferId = "tech_exit_offer", RoadId = "tech_exit_road", ReviewId = "tech_exit_review";
            private const string Mod = "reallife", D = Mod + "_tech_desk_exit_";   // the keys' start, written so the source holds no key prefix as a literal
            private const int BanksMost = 3;
            private static readonly string[] Listers = { "Software", "Hardware", "Telecoms", "Media" };

            private static readonly string[] Types =
            {
                TechTypes.SoftwareStudio, TechTypes.GameStudio, TechTypes.Consultancy, TechTypes.Security, TechTypes.AiLab, FirmsGame.WebAgency, FirmsGame.GraphicDesigner,
                TechTypes.SupportCompany   // ...and can be sold or listed as they can
            };

            internal static void Connect()
            {
                ExitBridges.Banks = Banks;
                ExitBridges.Listed = Listed;
                ExitBridges.HandOver = HandOver;
                ExitBridges.HandOverRefusal = HandOverRefusal;
                ExitBridges.Resident = Resident;
                ExitBridges.People = () => Settings.LivingPopulation && CityPopulation.Running;
                ExitBridges.Practised = (skill, hours) => CareersDirector.Instance?.PractisedSkill(skill, hours);
                ExitBridges.Sessions = Hold;
                ExitBridges.Fixtures = Fixtures;
                ExitBridges.ShareQuote = ShareQuote;
                ExitBridges.ShareGrant = ShareGrant;
                ExitBridges.HandOverReady = HandOverReady;
                ExitBridges.StillHeld = StillHeld;
                ServicesBridges.Contracted = place => TechDirector.Instance != null && TechDirector.Instance.ContractHolds(place);
                ServicesBridges.Merged = place => TechDirector.Instance != null && TechDirector.Instance.IsSite(place);
                ServicesBridges.Sites = (place, into) => TechDirector.Instance?.BoardSites(place, into);   // a joint firm is sold with all its firms
                ServicesBridges.SitesLeft = SitesLeft;
                ServicesBridges.Shares = Shares;   // a firm sold in the Services app: its other holders are paid as an exit pays them
                ServicesBridges.SharesHold = SharesHold;
                ServicesBridges.SharesSettle = SharesSettle;
                CompanyBridges.StartupGains = (from, to) => TechDirector.Instance != null ? TechDirector.Instance.GainsBetween(from, to) : 0;   // a startup stake's gain joins the quarter's return
                // a contract firm's profit is its owner's, not the player's
                CompanyBridges.HeldProfit = (from, to) => TechDirector.Instance != null ? TechDirector.Instance.HeldBetween(from, to) : 0;
                ExitBridges.DividendTax = DividendTax;
                ExitJobLinks.Connect();
            }

            internal static void Disconnect()
            {
                Hold(false);
                ExitBridges.Reset();
                ServicesBridges.Contracted = null;
                ServicesBridges.Merged = null;
                ServicesBridges.Sites = null;
                ServicesBridges.SitesLeft = null;
                ServicesBridges.Shares = null;
                ServicesBridges.SharesHold = null;
                ServicesBridges.SharesSettle = null;
                CompanyBridges.StartupGains = null;
                CompanyBridges.HeldProfit = null;
            }

            // The founders of the city's startups as residents of the field their startup works in; none while the venture part is off.
            internal static void Founders(List<LinkAsk> into)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    ExitFile exits = tech != null ? tech.Exits : null;
                    VentureFile venture = tech != null ? tech.Ventures : null;
                    for (int i = 0; exits != null && venture != null && i < exits.Founders.Count; i++)
                    {
                        FounderRec r = exits.Founders[i];
                        Startup s = venture.StartupOf(r.Startup);
                        if (s != null && s.Alive)
                        {
                            into.Add(new LinkAsk { Kind = LinkKind.Founder, Key = ExitBridges.KeyOf(r.Startup), Age = r.Age, Female = r.Female, Prefer = ExitPlaces.FieldOf(s.Sector) });
                        }
                    }
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.Founders", e);
                }
            }

            private static bool Resident(string key, out ResidentInfo info)
            {
                info = default(ResidentInfo);
                try
                {
                    PopulationState live = CityPopulation.Live;
                    if (live == null || SaveGameManager.Current == null
                        || !Population.PopulationLinks.Record(live, LinkKind.Founder, key, SaveGameManager.Current.Day, out int age, out bool female, out int field, out int skill))
                    {
                        return false;
                    }
                    info = new ResidentInfo { Age = age, Female = female, Field = field, Skill = skill };
                    return true;
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.Resident", e);
                    return false;
                }
            }

            // The city's three largest banks, the largest first, as the stock market names them for its bonds.
            private static void Banks(List<string> names)
            {
                names.Clear();
                try
                {
                    IReadOnlyList<Lender> banks = BankTerms.Banks;
                    for (int i = 0; banks != null && i < banks.Count && i < BanksMost; i++)
                    {
                        if (banks[i] != null && !string.IsNullOrEmpty(banks[i].Name))
                        {
                            names.Add(banks[i].Name);
                        }
                    }
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.Banks", e);
                    names.Clear();
                }
            }

            // The listed companies of the market that work in software, hardware, telecoms or media: those that would buy a tech firm.
            private static void Listed(List<KeyValuePair<int, string>> into)
            {
                into.Clear();
                try
                {
                    MarketEngine engine = MarketDirector.Instance != null ? MarketDirector.Instance.Engine : null;
                    List<Stock> stocks = engine != null && engine.State != null ? engine.State.Stocks : null;
                    for (int i = 0; stocks != null && i < stocks.Count && into.Count < 8; i++)
                    {
                        Stock s = stocks[i];
                        // A firm of the player's is no buyer of their others.
                        if (s != null && s.Listed && s.RivalId == null && (s.Own == null || !s.Own.Firm) && Array.IndexOf(Listers, s.Sector.ToString()) >= 0)
                        {
                            into.Add(new KeyValuePair<int, string>(s.Id, s.Name));
                        }
                    }
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.Listed", e);
                    into.Clear();
                }
            }

            private static bool HandOver(string place, string buyer)
            {
                try
                {
                    ServicesDirector services = ServicesDirector.Instance;
                    return services != null && services.HandOver(place, buyer, true);   // a sale or a contract's end: the hold a contract puts on a business is not in their way
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.HandOver", e);
                    return false;
                }
            }

            // The market's price of a listed company's share and a place for shares paid in a sale: the stock market's own, for the player who owns this save.
            private static int ShareQuote(int stock)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    return m != null ? m.GrantPrice(stock) : 0;
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.ShareQuote", e);
                    return 0;
                }
            }

            private static bool ShareGrant(int stock, long shares, int cents, int lockDay)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    return m != null && m.Grant(stock, shares, cents, lockDay);
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.ShareGrant", e);
                    return false;
                }
            }

            // The tax withheld from a stake's dividend, whole money: the stock market's own rate for dividends, moved by the council's business tax.
            private static long DividendTax(long money)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    return m != null ? m.StakeDividendTax(money) : 0L;
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.DividendTax", e);
                    return 0L;
                }
            }

            // A contract keeps the business until it ends and then hands it over as a sale does, which only the sales of businesses can do, and never in a Going Public session.
            private static bool HandOverReady(string place)
            {
                try
                {
                    ServicesDirector services = ServicesDirector.Instance;
                    return services != null && services.CanHandOver();
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.HandOverReady", e);
                    return false;
                }
            }

            // Whether the business is still the player's own: a hand-over that said it was done is believed only when this says no.
            private static bool StillHeld(string place)
            {
                try
                {
                    return ServicesGame.IsSellable(ServicesGame.Find(place));
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.StillHeld", e);
                    return false;
                }
            }

            private static SaleShares Shares(string place, int price, int fixtures, bool now)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.PrivateShares(place, price, fixtures, now) : default(SaleShares);
                }
                catch (Exception e) when (!now)
                {
                    Fault("ExitLinks.Shares", e);   // a page shows the price without them; a sale never goes through on a sum that could not be made
                    return default(SaleShares);
                }
            }

            private static void SharesHold(string place, bool on)
            {
                try
                {
                    TechDirector.Instance?.PrivateHold(place, on);
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.SharesHold", e);
                }
            }

            private static bool SharesSettle(string place, string name, string buyer, int price, int fixtures, SaleShares shares)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null)
                    {
                        return false;
                    }
                    tech.PrivateSettle(place, name, buyer, price, fixtures, shares);
                    return true;
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.SharesSettle", e);
                    return false;
                }
            }

            private static void SitesLeft(List<string> left, string name, string buyer, int price)
            {
                try
                {
                    TechDirector.Instance?.PrivateLeft(left, name, buyer, price);
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.SitesLeft", e);
                }
            }

            private static int Fixtures(string place)
            {
                try
                {
                    return ServicesGame.Fixtures(ServicesGame.Find(place));
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.Fixtures", e);
                    return 0;
                }
            }

            // The text of why the business cannot change hands now: the sale of a business's own words for each thing in the way, so a refusal names the one that applies.
            private static string HandOverRefusal(string place)
            {
                try
                {
                    BuildingRegistration reg = ServicesGame.Find(place);
                    if (reg == null || !ServicesGame.IsSellable(reg))
                    {
                        return null;
                    }
                    return RefusalKey(ServicesGame.Blocked(reg));
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.HandOverRefusal", e);
                    return ExitBridges.GenericRefusal;
                }
            }

            /// <summary>The key of the words for what stands in the way of a sale; null for nothing. Game-free, so the checks can hold every case to a text.</summary>
            internal static string RefusalKey(SaleBlock block)
            {
                switch (block)
                {
                    case SaleBlock.None: return null;
                    case SaleBlock.Inside: return "reallife_svc_refuse_inside";
                    case SaleBlock.Vehicle: return "reallife_svc_refuse_vehicle";
                    case SaleBlock.Gift: return "reallife_svc_refuse_gift";
                    case SaleBlock.Busy: return "reallife_svc_refuse_busy";
                    case SaleBlock.Stock: return "reallife_svc_refuse_stock";
                    case SaleBlock.Lot: return "reallife_svc_refuse_lot";
                    default: return "reallife_svc_refuse_not_business";
                }
            }

            // ------------------------------------------------------------------------------------------------- the desk sessions

            private static void Hold(bool on)
            {
                try
                {
                    if (on)
                    {
                        SessionRegistry.Add(Offer());
                        SessionRegistry.Add(Road());
                        SessionRegistry.Add(Review());
                    }
                    else
                    {
                        SessionRegistry.Remove(OfferId);
                        SessionRegistry.Remove(RoadId);
                        SessionRegistry.Remove(ReviewId);
                    }
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.Hold", e);
                }
            }

            private static SessionChoice C(string name, int minutes) => new SessionChoice { NameKey = D + name, TradeKey = D + name + "_trade", Minutes = minutes };

            private static SessionStep Step(string title, params SessionChoice[] choices) => new SessionStep { TitleKey = D + title, Choices = choices };

            private static SessionDef Make(string id, string stem, SessionStep[] steps, int baseMinutes)
            {
                var def = new SessionDef
                {
                    Id = id, TitleKey = D + stem + "_title", AboutKey = D + stem + "_about", Types = Types, EveryDays = 1, Hour = 11, BaseMinutes = baseMinutes, Delegable = false, OwnDesk = true,
                    DesksLeast = 1, Steps = steps
                };
                def.Pick = (ask, step) => 0;
                return def;
            }

            internal static SessionDef Offer()
            {
                // Three steps of three at most, as the game's panel has three keys (SessionRules.StepChoicesMost; a step of more is refused by the registry): what is said to
                // the buyer, how an accepted price is paid, and whether the deal is another kind. The terms are those of the Exits page at their middle sizes (TechDirector.SessionTerms).
                SessionDef def = Make(OfferId, "offer", new[]
                {
                    Step("offer_step", C("offer_accept", 20), C("offer_counter", 40), C("offer_decline", 0)),
                    Step("offer_pay_step", C("offer_cash", 0), C("offer_shares", 0), C("offer_slice", 0)),
                    Step("offer_deal_step", C("offer_plain", 0), C("offer_earn", 0), C("offer_boss", 10))
                }, 30);
                def.Blocked = ask => Blocked(ask, 0);
                def.Apply = (ask, choices) => Apply(ask, ExitRules.DeskChoice(choices), 0);
                return def;
            }

            internal static SessionDef Road()
            {
                SessionDef def = Make(RoadId, "road", new[] { Step("road_step", C("road_wide", 60), C("road_deep", 90), C("road_quick", 30)) }, 30);
                def.Blocked = ask => Blocked(ask, 1);
                def.Apply = (ask, choices) => Apply(ask, choices != null && choices.Length > 0 ? choices[0] : 0, 1);
                return def;
            }

            /// <summary>The lawyer's reading of the offer standing for the firm: one step of three matters, twenty minutes each, no money (TechDirector.ExitReview).</summary>
            internal static SessionDef Review()
            {
                SessionDef def = Make(ReviewId, "review", new[]
                {
                    Step("review_step", C("read_title", SaleReviewRules.Minutes), C("read_sign", SaleReviewRules.Minutes), C("read_leave", SaleReviewRules.Minutes))
                }, SaleReviewRules.Minutes);
                def.Blocked = ask => Blocked(ask, 2);
                def.Apply = (ask, choices) => Read(ask, choices != null && choices.Length > 0 ? choices[0] : 0);
                return def;
            }

            private static string Blocked(SessionAsk ask, int which)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? tech.ExitBlocked(ask.Place, which) : D + "why_none";
                }
                catch (Exception e)
                {
                    Fault("ExitLinks.Blocked", e);
                    return D + "why_none";
                }
            }

            private static SessionOutcome Read(SessionAsk ask, int topic)
            {
                TechDirector tech = TechDirector.Instance;
                if (tech == null)
                {
                    return new SessionOutcome { Done = false, Key = D + "why_none" };
                }
                bool done = tech.ExitReview(ask.Place, ask.Name, topic, out string key, out string[] pairs);
                return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
            }

            private static SessionOutcome Apply(SessionAsk ask, int choice, int which)
            {
                TechDirector tech = TechDirector.Instance;
                if (tech == null)
                {
                    return new SessionOutcome { Done = false, Key = D + "why_none" };
                }
                bool done = tech.ExitSession(ask.Place, ask.Name, which, choice, out string key, out string[] pairs);
                return new SessionOutcome { Done = done, Key = key, Pairs = pairs };
            }
        }
    }
}

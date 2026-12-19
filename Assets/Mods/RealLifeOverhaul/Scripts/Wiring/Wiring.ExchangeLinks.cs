using System;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Exchange;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The Exchange House (Scripts/Exchange) with the features whose papers it takes: the player's bank (its charter and each level), the player's
        /// company and bank on the market, and the tech firms' bankers, each through its director's own rules. The house's building is held for it from
        /// the start (so no feature chooses it), and it chooses another only after the utilities office, the courthouse and the police stations have chosen
        /// theirs. The apps read <see cref="PaperDesk"/> alone, so none names the Exchange folder. Nothing per frame: each answer is asked when the desk
        /// opens or a button is drawn.
        /// </summary>
        public static class ExchangeLinks
        {
            internal static void Connect()
            {
                SpecialBuildings.Reserve(ExchangeCatalogue.HomeId, ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber, () => Settings.ExchangeHouse, SpecialKind.Civic);
                ExchangeBridges.OthersPicked = OfficeLinks.CityOfficesPicked;
                ExchangeBridges.HeadOffice = (street, number) => RivalsSeen.SeenDirector.Instance != null && RivalsSeen.SeenDirector.Instance.IsHead(street, number);
                PaperDesk.Open = Open;
                PaperDesk.Go = Go;
                PaperDesk.Where = Where;
                PaperDesk.Listed = ExchangeDirector.Listed;
                PaperDesk.ListedOn = ListedOn;
                PaperDesk.Crowd = Crowd;
                PaperDesk.Providers.Clear();
                PaperDesk.Providers.Add(new PaperProvider
                {
                    Kind = "bank", HeadingKey = "reallife_xh_head_bank", NothingKey = "reallife_xh_none_bank", Fill = BankFill, Sign = BankSign
                });
                PaperDesk.Providers.Add(new PaperProvider
                {
                    Kind = "market", HeadingKey = "reallife_xh_head_market", NothingKey = "reallife_xh_none_market", Fill = MarketFill, Sign = MarketSign
                });
                PaperDesk.Providers.Add(new PaperProvider
                {
                    Kind = "firms", HeadingKey = "reallife_xh_head_firms", NothingKey = "reallife_xh_none_firms", Fill = FirmsFill, Sign = FirmsSign
                });
                PaperDesk.Providers.Add(new PaperProvider
                {
                    // the shareholders' meeting of a listed firm whose boards agreed a merger (Economy/Holding, the boards' talks): its heading stands only while one is called
                    Kind = "boards", HeadingKey = "reallife_xh_head_boards", NothingKey = "reallife_xh_none_boards", Fill = BoardsFill, Sign = BoardsSign
                });
                PaperDesk.Providers.Add(new PaperProvider
                {
                    Kind = "register", ReadOnly = true, HeadingKey = "reallife_xh_head_register", NothingKey = "reallife_xh_none_register", Fill = RegisterFill, Sign = RegisterSign
                });
            }

            internal static void Disconnect()
            {
                PaperDesk.Reset();
                ExchangeBridges.Reset();
                SpecialBuildings.Unreserve(ExchangeCatalogue.HomeId);
            }

            private static bool Open()
            {
                try
                {
                    ExchangeDirector d = ExchangeDirector.Instance;
                    return d != null && d.AtDesk;
                }
                catch (Exception e)
                {
                    Fault("ExchangeLinks.Open", e);
                    return false;
                }
            }

            private static bool Go()
            {
                try
                {
                    ExchangeDirector d = ExchangeDirector.Instance;
                    return d != null && d.GoThere();
                }
                catch (Exception e)
                {
                    Fault("ExchangeLinks.Go", e);
                    return false;
                }
            }

            private static int ListedOn(int day)
            {
                try
                {
                    MarketDirector d = MarketDirector.Instance;
                    return d != null && Settings.Markets ? d.PaperListedOn(day) : -1;
                }
                catch (Exception e)
                {
                    Fault("ExchangeLinks.ListedOn", e);
                    return -1;
                }
            }

            private static bool Crowd()
            {
                try
                {
                    ExchangeDirector d = ExchangeDirector.Instance;
                    return d != null && d.CrowdSquares > 0;
                }
                catch (Exception e)
                {
                    Fault("ExchangeLinks.Crowd", e);
                    return false;
                }
            }

            private static string Where()
            {
                try
                {
                    ExchangeDirector d = ExchangeDirector.Instance;
                    return d != null ? d.HouseName() : string.Empty;
                }
                catch (Exception e)
                {
                    Fault("ExchangeLinks.Where", e);
                    return string.Empty;
                }
            }

            private static bool BankFill(int page, System.Collections.Generic.List<PaperOffer> into)
            {
                OwnBankDirector d = OwnBankDirector.Instance;
                return d != null && Settings.EconomyBank && d.PaperOffers(page, into);
            }

            private static void BankSign(int page, int id, Action again)
            {
                OwnBankDirector d = OwnBankDirector.Instance;
                if (d != null)
                {
                    d.PaperSign(page, id, again);
                }
                else
                {
                    again?.Invoke();
                }
            }

            private static bool MarketFill(int page, System.Collections.Generic.List<PaperOffer> into)
            {
                MarketDirector d = MarketDirector.Instance;
                return d != null && Settings.Markets && d.PaperOffers(page, into);
            }

            private static void MarketSign(int page, int id, Action again)
            {
                MarketDirector d = MarketDirector.Instance;
                if (d != null)
                {
                    d.PaperSign(page, id, again);
                }
                else
                {
                    again?.Invoke();
                }
            }

            // The register is read only: the market's own news of the companies that came to the market, newest first, picked by the house's rule.
            private static readonly System.Collections.Generic.List<int> RegisterPicks = new System.Collections.Generic.List<int>(ExchangeCatalogue.RegisterMost);

            private static bool RegisterFill(int page, System.Collections.Generic.List<PaperOffer> into)
            {
                MarketDirector d = MarketDirector.Instance;
                if (page != 0)
                {
                    return false;
                }
                if (d == null || !Settings.Markets)
                {
                    return true;
                }
                ExchangeRules.Register(d.PaperNewsCount, d.PaperIsListing, ExchangeCatalogue.RegisterMost, RegisterPicks);
                for (int i = 0; i < RegisterPicks.Count; i++)
                {
                    into.Add(d.PaperRegisterLine(RegisterPicks[i]));
                }
                return true;
            }

            private static void RegisterSign(int page, int id, Action again)
            {
                again?.Invoke();   // a line of the register has no button
            }

            private static bool BoardsFill(int page, System.Collections.Generic.List<PaperOffer> into)
            {
                Economy.Holding.HoldingDirector d = Economy.Holding.HoldingDirector.Instance;
                return d != null && Settings.Economy && Settings.EconomyHolding && d.VotePaper(page, into);
            }

            private static void BoardsSign(int page, int id, Action again)
            {
                Economy.Holding.HoldingDirector d = Economy.Holding.HoldingDirector.Instance;
                if (d != null)
                {
                    d.VoteSign(again);
                }
                else
                {
                    again?.Invoke();
                }
            }

            private static bool FirmsFill(int page, System.Collections.Generic.List<PaperOffer> into)
            {
                TechDirector d = TechDirector.Instance;
                return d != null && d.PaperOffers(page, into);
            }

            private static void FirmsSign(int page, int id, Action again)
            {
                TechDirector d = TechDirector.Instance;
                if (d != null)
                {
                    d.PaperSign(page, id, again);
                }
                else
                {
                    again?.Invoke();
                }
            }
        }
    }
}

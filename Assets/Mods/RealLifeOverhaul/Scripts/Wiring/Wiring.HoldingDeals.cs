using System;
using System.Collections.Generic;
using BigAmbitions.Rivals;
using Entities;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Economy.Ventures;
using RealLifeOverhaul.Tech;
using UnityEngine;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The holding company's acquisitions (HoldingBridges): the rivals' businesses through the game's own takeover (the services' list, price and purchase) and the startups of the city
        /// through the venture part (its list, its buy-out, the dividend of a startup held, and the skip that keeps the city from selling it). Each call is made on a press or on the day.
        /// </summary>
        public static partial class HoldingLinks
        {
            private static readonly List<RivalHolding> Holdings = new List<RivalHolding>(64);
            private static readonly List<StartupOffer> Offers = new List<StartupOffer>(HoldingCatalogue.TargetsMost);
            private static readonly List<KeyValuePair<string, string>> Firms = new List<KeyValuePair<string, string>>(4);

            private static void ConnectDeals()
            {
                HoldingBridges.RivalList = RivalList;
                HoldingBridges.RivalNow = RivalNow;
                HoldingBridges.RivalBuy = RivalBuy;
                HoldingBridges.StartupList = StartupList;
                HoldingBridges.StartupNow = StartupNow;
                HoldingBridges.StartupBuyer = StartupBuyer;
                HoldingBridges.StartupFirms = StartupFirms;
                HoldingBridges.StartupBuy = StartupBuy;
                HoldingBridges.HeldMonthly = HeldMonthly;
                HoldingBridges.StartupsRun = StartupsRun;
                HoldingBridges.Dividend = Dividend;
                RivalryBridges.Held = HoldingDirector.IsHeld;
            }

            // ------------------------------------------------------------------------------------------------- a rival's business

            /// <summary>The week's takings of a business against the week before, basis points; 0 with under two weeks of figures.</summary>
            private static int Growth(BuildingRegistration reg)
            {
                List<float> daily = reg.dailyIncomes;
                int n = daily != null ? daily.Count : 0;
                if (n < 2 * HoldingCatalogue.GrowthDays)
                {
                    return 0;
                }
                float recent = 0f, before = 0f;
                for (int i = 0; i < HoldingCatalogue.GrowthDays; i++)
                {
                    recent += daily[n - 1 - i];
                    before += daily[n - 1 - HoldingCatalogue.GrowthDays - i];
                }
                return HoldingRules.GrowthBp((long)Mathf.Round(recent), (long)Mathf.Round(before));
            }

            private static HoldingRival RivalOf(BuildingRegistration reg, string place, string rival, string rivalName, long daily)
            {
                float takeover = ServicesGame.Takeover(reg, rival);
                if (takeover <= 0f)
                {
                    return null;
                }
                return new HoldingRival
                {
                    Place = place, Business = ServicesStore.Clean(reg.BusinessName), Rival = rival, RivalName = rivalName, Daily = daily, GrowthBp = Growth(reg),
                    Takeover = (long)Math.Round(takeover), Refund = ServicesGame.LeaseBack(reg), Culture = (int)VenturesCatalogue.SectorOf(reg.businessTypeName),
                    Refused = ServicesGame.TakeoverRefused(reg)
                };
            }

            // The rivals' unbranded businesses, the nearest to the HQ first, at most the most the page lists.
            private static void RivalList(string hq, List<HoldingRival> into)
            {
                try
                {
                    ServicesGame.RivalHoldings(Holdings);
                    Vector3 from = Vector3.zero;
                    bool known = ServicesGame.Split(hq, out string street, out int number) && Where(street, number, out from);
                    var ranked = new List<KeyValuePair<float, HoldingRival>>(Holdings.Count);
                    for (int i = 0; i < Holdings.Count; i++)
                    {
                        RivalHolding h = Holdings[i];
                        BuildingRegistration reg = ServicesGame.Find(h.Place);
                        HoldingRival r = reg != null ? RivalOf(reg, h.Place, h.Rival, h.RivalName, h.Daily) : null;
                        if (r == null)
                        {
                            continue;
                        }
                        float far = float.MaxValue;
                        if (known && ServicesGame.Split(h.Place, out string s2, out int n2) && Where(s2, n2, out Vector3 at))
                        {
                            far = (at - from).sqrMagnitude;
                        }
                        ranked.Add(new KeyValuePair<float, HoldingRival>(far, r));
                    }
                    Holdings.Clear();
                    ranked.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : string.CompareOrdinal(a.Value.Place, b.Value.Place));
                    for (int i = 0; i < ranked.Count && i < HoldingCatalogue.TargetsMost; i++)
                    {
                        into.Add(ranked[i].Value);
                    }
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.RivalList", e);
                    into.Clear();
                }
            }

            private static bool Where(string street, int number, out Vector3 at)
            {
                CityBuildingController c = CivicCity.Find(street, number);
                at = c != null ? c.transform.position : Vector3.zero;
                return c != null;
            }

            private static HoldingRival RivalNow(string place, string rival, string business)
            {
                try
                {
                    BuildingRegistration reg = ServicesGame.Find(place);
                    if (reg == null || reg.RentedByPlayer || !ServicesGame.RivalsOn || !string.Equals(reg.businessOwnerRivalId, rival, StringComparison.Ordinal)
                        || !string.Equals(ServicesStore.Clean(reg.BusinessName), business, StringComparison.Ordinal) || reg.dailyIncomes == null || reg.dailyIncomes.Count == 0)
                    {
                        return null;
                    }
                    RivalData data = RivalsHelper.GetRivalData(rival);
                    return RivalOf(reg, place, rival, data != null ? data.rivalName ?? string.Empty : string.Empty, 0);
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.RivalNow", e);
                    return null;
                }
            }

            // The game's own takeover: its checks and its own notice when it refuses, then the payment and BizMan's takeover.
            private static bool RivalBuy(string place, long price)
            {
                BuildingRegistration reg = null;
                try
                {
                    reg = ServicesGame.Find(place);
                    if (reg == null || price < 1 || price > int.MaxValue / 2 || !ServicesGame.MayBuy(reg, (int)price))
                    {
                        return false;
                    }
                    return ServicesGame.Buy(reg, (int)price);
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.RivalBuy", e);
                    return reg != null && reg.RentedByPlayer && string.IsNullOrEmpty(reg.businessOwnerRivalId);   // the building is the player's: the takeover went far enough to count
                }
            }

            // ------------------------------------------------------------------------------------------------- a startup of the city

            private static HoldingStartup StartupOf(StartupOffer o)
            {
                return new HoldingStartup
                {
                    Id = o.Id, Name = o.Name, Founder = o.Founder, Market = o.Market, Multiple = o.Multiple, Customers = o.Customers, Mrr = o.Mrr, Cash = o.Cash, Price = o.Price, Back = o.Back,
                    Stage = TechText.RoundName((RoundStage)Math.Max(0, Math.Min((int)RoundStage.Count - 1, o.Stage))),
                    Field = TechText.VentureName((RealLifeOverhaul.Tech.Venture)Math.Max(0, o.Sector))
                };
            }

            private static void StartupList(List<HoldingStartup> into)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null || !tech.HoldingOffers(Offers, HoldingCatalogue.TargetsMost))
                    {
                        return;
                    }
                    for (int i = 0; i < Offers.Count; i++)
                    {
                        into.Add(StartupOf(Offers[i]));
                    }
                    Offers.Clear();
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.StartupList", e);
                    into.Clear();
                }
            }

            private static HoldingStartup StartupNow(int id)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null && tech.HoldingOffer(id, out StartupOffer o) ? StartupOf(o) : null;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.StartupNow", e);
                    return null;
                }
            }

            private static string StartupBuyer(int id)
            {
                try
                {
                    return TechDirector.Instance != null ? TechDirector.Instance.HoldingBuyer(id) : string.Empty;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.StartupBuyer", e);
                    return string.Empty;
                }
            }

            private static void StartupFirms(int market, List<HoldingFirm> into)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    if (tech == null)
                    {
                        return;
                    }
                    tech.HoldingFirms(market, Firms);
                    for (int i = 0; i < Firms.Count; i++)
                    {
                        into.Add(new HoldingFirm { Place = Firms[i].Key, Name = Firms[i].Value });
                    }
                    Firms.Clear();
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.StartupFirms", e);
                    into.Clear();
                }
            }

            private static HoldingBought StartupBuy(int id, long price, string firmPlace)
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null && tech.HoldingBuy(id, price, firmPlace, out long back, out long moved, out string product)
                        ? new HoldingBought { Back = back, Moved = moved, Product = product ?? string.Empty }
                        : null;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.StartupBuy", e);
                    return null;
                }
            }

            private static long HeldMonthly(int id)
            {
                try
                {
                    return TechDirector.Instance != null ? TechDirector.Instance.HeldMonthly(id) : HoldingCatalogue.HeldPaused;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.HeldMonthly", e);
                    return HoldingCatalogue.HeldPaused;
                }
            }

            private static bool StartupsRun()
            {
                try
                {
                    return TechDirector.Instance != null && TechDirector.Instance.StartupsRun;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.StartupsRun", e);
                    return false;
                }
            }

            private static void Dividend(string name, long money)
            {
                try
                {
                    TechDirector.Instance?.HoldingDividend(name, money);
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.Dividend", e);
                }
            }
        }
    }
}

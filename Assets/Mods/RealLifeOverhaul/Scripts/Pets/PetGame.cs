using System;
using System.Collections.Generic;
using BAModAPI;
using Buildings;
using Entities;
using Helpers;
using RealLifeOverhaul.Family;
using UnityEngine;

namespace RealLifeOverhaul.Pets
{
    /// <summary>The home a pet lives in, as the game has it.</summary>
    public struct PetHome
    {
        public BuildingRegistration Reg;
        public string Place;         // "street~number", as the save keeps it
        public string Street;
        public int Number, Sqm;
        public bool Owned;
        public float RentPerDay;

        public bool Valid => Reg != null && !string.IsNullOrEmpty(Street);
    }

    /// <summary>
    /// The one file of the pets that reads or changes the game: the clock, the player's home, their shops and their money. Nothing here runs a frame; each call is made on an
    /// event or from the director's second.
    /// </summary>
    internal static class PetGame
    {
        public const string AdoptKey = "reallife_transaction_pet_adoption";
        public const string BuyKey = "reallife_transaction_pet_bought";
        public const string KitKey = "reallife_transaction_pet_kit";
        public const string FoodKey = "reallife_transaction_pet_food";
        public const string ToyKey = "reallife_transaction_pet_toy";
        public const string VetKey = "reallife_transaction_pet_vet";
        public const string ClaimKey = "reallife_transaction_pet_claim";
        public const string PremiumKey = "reallife_transaction_pet_premium";
        public const string DepositKey = "reallife_transaction_pet_deposit";
        public const string DepositBackKey = "reallife_transaction_pet_deposit_back";
        public const string LandlordKey = "reallife_transaction_pet_landlord_fee";
        public const string ShowFeeKey = "reallife_transaction_pet_show_fee";
        public const string ShowPrizeKey = "reallife_transaction_pet_show_prize";
        public const string CounterFitKey = "reallife_transaction_pet_counter_fitout";
        public const string CounterTakingsKey = "reallife_transaction_pet_counter_takings";
        public const string CounterGroomKey = "reallife_transaction_pet_counter_grooming";
        public const string CounterStockKey = "reallife_transaction_pet_counter_stock";

        public static IModLogger Logger;

        public static int Day => TimeHelper.CurrentDay;
        public static int Hour => TimeHelper.CurrentHour;
        public static int Stamp => TimeHelper.CurrentDay * 24 + TimeHelper.CurrentHour;
        public static int DaysPerYear => GameCalendar.DaysPerYear;
        public static int MonthDays => Math.Max(1, GameCalendar.MonthDays);

        private static readonly List<BuildingRegistration> HomeRegs = new List<BuildingRegistration>(4);
        private static readonly List<string> HomePlaces = new List<string>(4);

        /// <summary>
        /// The home the pets live in (PetRules.HomeOf), Valid false for a player with no home at all. <paramref name="own"/>, the home kept as theirs, is moved on by where the
        /// player is now (PetRules.HomeKept). False, with both left as they were, when the game could not be read. One pass over the save's registrations: asked each hour, when
        /// the player comes into another building, for a page and at a desk.
        /// </summary>
        public static bool Home(ref string own, ref PetHome home, bool animals, bool dog)
        {
            try
            {
                FamilyPlaces.Homes(HomeRegs);
                HomePlaces.Clear();
                for (int i = 0; i < HomeRegs.Count; i++)
                {
                    HomePlaces.Add(PlaceOf(HomeRegs[i]));
                }
                FamilySave s = FamilyState.S;
                string family = string.IsNullOrEmpty(s.HomeStreet) ? string.Empty : BusinessState.PlaceKey(s.HomeStreet, s.HomeNumber);
                int here = HomeRegs.IndexOf(Inside());
                string kept = PetRules.HomeKept(HomePlaces, family, own, here >= 0 ? HomePlaces[here] : string.Empty, animals, dog);
                int at = PetRules.HomeOf(HomePlaces, family, kept);
                home = at >= 0 ? HomeAt(HomeRegs[at]) : default;
                own = kept;
                return true;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return false;
            }
            finally
            {
                HomeRegs.Clear();
            }
        }

        private static string PlaceOf(BuildingRegistration reg)
        {
            Building b = BuildingHelper.GetBuilding(reg.Address);
            return BusinessState.PlaceKey(b.StreetName, b.StreetNumber);
        }

        private static PetHome HomeAt(BuildingRegistration reg)
        {
            Building b = BuildingHelper.GetBuilding(reg.Address);
            return new PetHome
            {
                Reg = reg, Place = PlaceOf(reg), Street = b.StreetName, Number = b.StreetNumber, Sqm = FamilyPlaces.Sqm(reg), Owned = reg.BuildingOwnedByPlayer,
                RentPerDay = reg.RentPerDay
            };
        }

        /// <summary>The building the player is in now, or null in the street.</summary>
        public static BuildingRegistration Inside()
        {
            BuildingManager manager = BuildingManager.IsInsideBuilding ? InstanceBehavior<BuildingManager>.Instance : null;
            return manager != null ? manager.buildingRegistration : null;
        }

        /// <summary>Whether the player is in the pets' home, while it is still theirs.</summary>
        public static bool InHome(PetHome home) => home.Valid && GoingPublic.Mine(home.Reg) && ReferenceEquals(Inside(), home.Reg);

        public static bool Guest => GoingPublic.IsGuest;

        public static long Cash => SaveGameManager.Current != null ? (long)SaveGameManager.Current.Money : 0L;

        /// <summary>Pays an amount at today's prices out of the player's own money (booked as a personal transaction). False, and nothing taken, when they cannot.</summary>
        public static bool Pay(int atStart, string transaction)
        {
            int amount = Prices.At(atStart);
            if (amount <= 0)
            {
                return true;
            }
            bool paid = Economy.BizBooks.Book(-amount, new TransactionInfo(transaction), null, null, force: false);
            Logger?.Info("Pets: " + (paid ? "paid " : "could not pay ") + amount + " (" + transaction + ").");
            return paid;
        }

        /// <summary>Money into the player's pocket at today's prices (an insurance claim, a prize, a deposit back).</summary>
        public static void Receive(int atStart, string transaction)
        {
            int amount = Prices.At(atStart);
            if (amount > 0)
            {
                Economy.BizBooks.Book(amount, new TransactionInfo(transaction), null, null, force: true);
                Logger?.Info("Pets: received " + amount + " (" + transaction + ").");
            }
        }

        /// <summary>Money booked at one of the player's businesses: takings (positive) or a cost (negative), at today's prices. False for a cost that cannot be paid.</summary>
        public static bool Book(BuildingRegistration shop, int atStart, string transaction)
        {
            int amount = atStart >= 0 ? Prices.At(atStart) : -Prices.At(-atStart);
            if (amount == 0 || shop == null)
            {
                return true;
            }
            return Economy.BizBooks.Book(amount, new TransactionInfo(transaction), null, shop.Address, force: amount > 0);
        }

        /// <summary>An amount of today's money at the start's prices (a shop's day, read from the game, for a rule that reckons at the start's).</summary>
        public static int AtStart(float today)
        {
            int level = Math.Max(PriceRules.Least, Prices.Level);
            return (int)Math.Max(0L, Math.Min(int.MaxValue / 4, (long)(today * PriceRules.Start / level)));
        }

        public static Transform PlayerBody => PlayerHelper.PlayerController != null && PlayerHelper.PlayerController.Character != null ? PlayerHelper.PlayerController.Character.transform : null;

        /// <summary>The hand a lead is held in; the body itself when the game's character has no such bone.</summary>
        public static Transform PlayerHand()
        {
            PlayerController player = PlayerHelper.PlayerController;
            if (player == null || player.Character == null)
            {
                return null;
            }
            Animator animator = player.Character.animator;
            Transform hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            return hand != null ? hand : player.Character.transform;
        }

        // ---- the player's shops that can hold a pet counter

        private static readonly List<BuildingRegistration> Scratch = new List<BuildingRegistration>(16);

        /// <summary>The player's businesses of the kinds a pet counter fits in, into the list (cleared first). Read when a page is made or a button pressed, never a frame.</summary>
        public static void Shops(List<BuildingRegistration> into)
        {
            into.Clear();
            try
            {
                BusinessGame.Businesses(Scratch);
                for (int i = 0; i < Scratch.Count; i++)
                {
                    if (Scratch[i] != null && PetRules.CounterShop(Scratch[i].businessTypeName))
                    {
                        into.Add(Scratch[i]);
                    }
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                into.Clear();
            }
            Scratch.Clear();
        }

        public static string ShopPlace(BuildingRegistration reg) => BusinessGame.Place(reg);

        public static string ShopName(BuildingRegistration reg) => BusinessGame.Name(reg);

        /// <summary>The player's shop at a remembered place, or null once it is no longer theirs or no longer a shop of a fitting kind.</summary>
        public static BuildingRegistration Shop(string place)
        {
            if (string.IsNullOrEmpty(place))
            {
                return null;
            }
            try
            {
                BuildingRegistration reg = BusinessGame.Find(place);
                return reg != null && PetRules.CounterShop(reg.businessTypeName) ? reg : null;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return null;
            }
        }

        public static bool InsideShop(BuildingRegistration reg) => reg != null && BusinessGame.PlayerInside(reg);

        /// <summary>What the shop took a day lately, at the start's prices.</summary>
        public static int ShopDay(BuildingRegistration reg) => reg != null ? AtStart(BusinessGame.DailyRevenue(reg)) : 0;

        /// <summary>Whether the shop took anything on a day that is over, by its own line in the game's order history (one is written each midnight, for a shut day too).</summary>
        public static bool Traded(BuildingRegistration reg, int day)
        {
            List<OrderHistoryEntry> history = reg != null ? reg.orderHistory : null;
            for (int i = history != null ? history.Count - 1 : -1; i >= 0; i--)
            {
                if (history[i] != null && history[i].dayNumber == day)
                {
                    return history[i].totalRevenue > 0f;
                }
            }
            return false;
        }

        /// <summary>The district a shop stands in, as the game names it (a key), or empty.</summary>
        public static string District(BuildingRegistration reg) => (reg != null ? GameRegistrations.District(reg) : null) ?? string.Empty;
    }
}

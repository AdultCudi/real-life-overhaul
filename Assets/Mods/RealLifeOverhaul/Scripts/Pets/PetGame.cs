using System;
using BAModAPI;
using Buildings;
using Helpers;
using RealLifeOverhaul.Family;
using UnityEngine;

namespace RealLifeOverhaul.Pets
{
    /// <summary>The home a pet lives in, as the game has it.</summary>
    public struct PetHome
    {
        public BuildingRegistration Reg;
        public string Street;
        public int Number, Sqm;
        public bool Owned;
        public float RentPerDay;

        public bool Valid => Reg != null && !string.IsNullOrEmpty(Street);
    }

    /// <summary>The one file of the pets that reads or changes the game: the clock, the player's home and money. Nothing here runs a frame; each call is made on an event or from the director's second.</summary>
    internal static class PetGame
    {
        public static IModLogger Logger;

        public static int Day => TimeHelper.CurrentDay;
        public static int Hour => TimeHelper.CurrentHour;
        public static int Stamp => TimeHelper.CurrentDay * 24 + TimeHelper.CurrentHour;
        public static int DaysPerYear => GameCalendar.DaysPerYear;

        /// <summary>The player's home (the family's, else the first they rent or own); Valid false for none.</summary>
        public static PetHome Home()
        {
            var home = new PetHome();
            try
            {
                BuildingRegistration reg = FamilyPlaces.Home();
                if (reg == null)
                {
                    return home;
                }
                Building b = BuildingHelper.GetBuilding(reg.Address);
                if (b == null)
                {
                    return home;
                }
                home.Reg = reg;
                home.Street = b.StreetName;
                home.Number = b.StreetNumber;
                home.Sqm = FamilyPlaces.Sqm(reg);
                home.Owned = reg.BuildingOwnedByPlayer;
                home.RentPerDay = reg.RentPerDay;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                home = default;
            }
            return home;
        }

        public static bool AtHome() => FamilyPlaces.AtHome();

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

        public static Vector3 PlayerPos => PlayerHelper.GetPosition();

        public static bool OnFootOutside => !BuildingManager.IsInsideBuilding && !PlayerHelper.IsUsingVehicle && PlayerHelper.PlayerController != null && PlayerHelper.PlayerController.Character != null;

        public static Transform PlayerBody => PlayerHelper.PlayerController != null && PlayerHelper.PlayerController.Character != null ? PlayerHelper.PlayerController.Character.transform : null;
    }
}

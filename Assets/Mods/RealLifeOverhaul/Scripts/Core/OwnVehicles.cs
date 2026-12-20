using System;
using System.Collections.Generic;
using Helpers;
using Player.HUD.SmartphoneUI;
using UI;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The player's vehicles by their id, wherever the save keeps them: in the city (GameInstance.VehicleInstances) or in the
    /// private driver's garage (privateDriverVehicleInstances). The game moves a car from one list to the other and back under
    /// the same id, so whoever forgets a record, strikes a car off or calls one new asks here and never the first list alone.
    /// The rule: <see cref="OwnVehicleRules"/>. Only this machine's save is read, so in a Going Public session another player's
    /// car is never found and nothing is sent. Hired, lent and stock cars are on the lists too: the caller knows its own.
    /// COST: a walk over the player's few vehicles when asked, nothing allocated; not for a frame.
    /// </summary>
    public static class OwnVehicles
    {
        private static readonly Func<VehicleInstance, string> IdOf = vehicle => vehicle.id;   // made once, so that no question allocates

        /// <summary>The player's vehicle of this id, in the city or with the driver; null for one that was sold or is gone.</summary>
        public static VehicleInstance Find(string id)
        {
            GameInstance save = SaveGameManager.Current;
            return save != null ? OwnVehicleRules.Find(save.VehicleInstances, save.privateDriverVehicleInstances, IdOf, id) : null;
        }

        /// <summary>True while the player has the vehicle of this id, in the city or with the driver.</summary>
        public static bool Has(string id) => Find(id) != null;

        /// <summary>The same question of the two lists of a save in hand (VehicleInstances, then privateDriverVehicleInstances).</summary>
        public static bool Has(List<VehicleInstance> inCity, List<VehicleInstance> withDriver, string id) => OwnVehicleRules.Find(inCity, withDriver, IdOf, id) != null;

        /// <summary>True while the vehicle of this id is the driver's to bring: in the firm's garage, or out with the driver.</summary>
        public static bool WithDriver(string id)
        {
            GameInstance save = SaveGameManager.Current;
            return save != null && OwnVehicleRules.Among(save.privateDriverVehicleInstances, IdOf, id) != null;
        }

        /// <summary>How many vehicles the player has in both places together: a drop-off and a hand-back leave it as it was.</summary>
        public static int Count
        {
            get
            {
                GameInstance save = SaveGameManager.Current;
                return save != null ? OwnVehicleRules.Count(save.VehicleInstances, save.privateDriverVehicleInstances) : 0;
            }
        }

        /// <summary>One of the <see cref="Count"/> vehicles, those in the city first; null past either end.</summary>
        public static VehicleInstance At(int i)
        {
            GameInstance save = SaveGameManager.Current;
            return save != null ? OwnVehicleRules.At(save.VehicleInstances, save.privateDriverVehicleInstances, i) : null;
        }

        /// <summary>
        /// Takes a car out of the driver's garage for good: off the save's list, and the phone's list of cars made again, as the
        /// game does at a hand-back (PrivateDriverServiceDialog). False, with nothing changed, for a car that is not there, and
        /// while the driver is out with it: the game sends a called car home by itself after an hour, so ask again later.
        /// </summary>
        public static bool TakeFromDriver(string id)
        {
            GameInstance save = SaveGameManager.Current;
            VehicleInstance car = save != null ? OwnVehicleRules.Among(save.privateDriverVehicleInstances, IdOf, id) : null;
            if (car == null)
            {
                return false;
            }
            UIs uis = InstanceBehavior<UIs>.Instance;
            bool phone = uis != null && uis.smartphoneUI != null;
            PrivateDriverVehicle called = phone ? SmartphonePrivateDriverUI.CurrentVehicle : null;
            if (called != null && called.vehicleInstance == car)
            {
                return false;
            }
            save.privateDriverVehicleInstances.Remove(car);
            if (phone)
            {
                uis.smartphoneUI.RebuildPrivateDriverUI();
            }
            return true;
        }
    }
}

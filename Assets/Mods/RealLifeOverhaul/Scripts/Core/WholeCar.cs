using System;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A player's car made the game's own way (<c>VehicleHelper.CreateAndSpawnVehicle</c>) whole or not at all, for the cars the mod takes from the street (a carjacking, a parked car taken for an
    /// order, the heists' swap car). The game makes the object, registers it among the player's vehicles, adds the car to the save and only then clears the cars it stands among, and that last
    /// step throws on a collider of the parked layer that is no car of the game's pools (a static prop such as the hospital's ambulance): what the game half made stays standing, out of the
    /// save, and every parking lane it later processes throws on it (the first game run of the career saw 1,738 throws). A car that did not come whole is taken out again here by the game's own
    /// delete, found by its vehicle, with its card put away and its entry out of the save. Cost: a call is the game's own make; the clean-up only runs on a failure.
    /// </summary>
    public static class WholeCar
    {
        /// <summary>
        /// Makes the car of an instance where a spot is, or nothing: null when the game threw or made no car, with nothing of it left standing or in the save. <paramref name="onFault"/> hears
        /// the exception (it may be null).
        /// </summary>
        public static VehicleController Spawn(VehicleInstance instance, Vector3 at, Quaternion facing, Action<Exception> onFault)
        {
            if (instance == null)
            {
                return null;
            }
            VehicleController made = null;
            try
            {
                made = VehicleHelper.CreateAndSpawnVehicle(instance, at, facing);   // it adds the car to the save
            }
            catch (Exception e)
            {
                onFault?.Invoke(e);
            }
            if (made == null)
            {
                Unmake(instance, onFault);
            }
            return made;
        }

        private static readonly Collider[] ClearHits = new Collider[24];

        /// <summary>
        /// Whether a car of the player's may be made at this point: false when anything on the parked layer within 4 m is no car of the game's parking pools (named "ba:vehicletype_..."). The game's
        /// own clearing of the spot hands every collider of that layer back to its pool by the name of its object and throws on a name no pool holds (a static prop such as the hospital's
        /// ambulance), with the new car already made. One overlap query, for the one car in reach.
        /// </summary>
        public static bool SpotClear(Vector3 at)
        {
            int n = Physics.OverlapSphereNonAlloc(at, 4.0f, ClearHits, 1 << LayerHelper.ParkedVehiclesLayerIndex, QueryTriggerInteraction.Ignore);
            bool clear = true;
            for (int i = 0; i < n && clear; i++)
            {
                Collider c = ClearHits[i];
                string name = c == null ? null : c.gameObject.name;
                clear = c == null || (!string.IsNullOrEmpty(name) && name.StartsWith("ba:vehicletype_", StringComparison.Ordinal) && name.Length > 15);
            }
            Array.Clear(ClearHits, 0, n);
            return clear;
        }

        /// <summary>
        /// Makes again the car of an instance the player already owns (a car brought back into the city, a car stood at a repair bay): the entry leaves the save for the make, as the game adds it
        /// again, and a make that fails takes only the half made object out, never the entry (the game's delete would also unassign the car from a warehouse): the car stays the player's, in the
        /// save, and the game's exception is thrown again for the caller that answers it.
        /// </summary>
        public static VehicleController Remake(VehicleInstance existing, Vector3 at, Quaternion facing)
        {
            GameInstance save = SaveGameManager.Current;
            if (save != null)
            {
                save.VehicleInstances.Remove(existing);
            }
            Exception fault = null;
            VehicleController made = null;
            try
            {
                made = VehicleHelper.CreateAndSpawnVehicle(existing, at, facing);
            }
            catch (Exception e)
            {
                fault = e;
            }
            if (made == null)
            {
                TakeBodyOut(existing, null);
                if (save != null && !save.VehicleInstances.Contains(existing))
                {
                    save.VehicleInstances.Add(existing);   // whatever happened, the car stays the player's
                }
                throw fault ?? new InvalidOperationException("the game made no car");
            }
            return made;
        }

        // The object of a car out of the lanes and gone, with its entry left where it is. Never throws.
        private static void TakeBodyOut(VehicleInstance instance, Action<Exception> onFault)
        {
            try
            {
                VehicleController body = BodyOf(instance.id);
                if (body != null)
                {
                    OverlayGuard.Release(body);
                    body.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(body.gameObject);
                }
            }
            catch (Exception e)
            {
                onFault?.Invoke(e);
            }
        }

        /// <summary>
        /// Takes a car out again, whole: its object (found by the instance's id among the player's vehicles) switched off, so that no lane sees it, and deleted the game's own way, and its entry
        /// out of the save. Safe when nothing stands, and never throws.
        /// </summary>
        public static void Unmake(VehicleInstance instance, Action<Exception> onFault)
        {
            if (instance == null)
            {
                return;
            }
            try
            {
                VehicleController body = BodyOf(instance.id);
                if (body != null)
                {
                    OverlayGuard.Release(body);
                    body.gameObject.SetActive(false);   // unregisters it from the player's vehicles at once; the delete destroys it at the frame's end
                    instance.Delete(body);
                }
            }
            catch (Exception e)
            {
                onFault?.Invoke(e);
                try
                {
                    VehicleController left = BodyOf(instance.id);
                    if (left != null)
                    {
                        UnityEngine.Object.Destroy(left.gameObject);
                    }
                }
                catch (Exception again)
                {
                    onFault?.Invoke(again);
                }
            }
            GameInstance save = SaveGameManager.Current;
            if (save != null)
            {
                save.VehicleInstances.Remove(instance);
            }
        }

        /// <summary>The object of the player's car with this id, or null: among the vehicles the game has registered, switched on or not.</summary>
        public static VehicleController BodyOf(string id)
        {
            System.Collections.Generic.List<VehicleController> all = VehicleHelper.AllPlayerVehicles;
            for (int i = 0; id != null && i < all.Count; i++)
            {
                VehicleController car = all[i];
                if (car != null && car.vehicleInstance != null && car.vehicleInstance.id == id)
                {
                    return car;
                }
            }
            return null;
        }
    }
}

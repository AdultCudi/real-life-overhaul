using System.Collections.Generic;
using Helpers;
using UnityEngine;
using UnityEngine.Pool;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A car of the mod's on the game's layer of parked vehicles has a pool of its name there, as the game's own parked cars have. Wherever the game puts a car of the player's (one
    /// bought or fetched by a driver, and each of them again in every midnight: VehicleHelper.DestroyBlockingVehicles) it gives what stands in its way on that layer back to the pool
    /// of its name, and a name without one is an error there. At midnight the wages are paid by then, and that day's shops, taxes, rivals and summary never come: one player's car
    /// left bumper to bumper with a parked patrol car is enough. The pool here only puts the car away, switched off, as the game's do; who stood it in the street sees that at their
    /// next look and takes back the rest. Costs a look in a dictionary as a car is stood, nothing a frame.
    /// </summary>
    public static class ParkedCarPools
    {
        private static Dictionary<string, ObjectPool<GameObject>> _pools;   // the game's own, the same object for as long as the game runs; emptied with each city
        private static readonly List<Collider> Shapes = new List<Collider>(4);

        /// <summary>
        /// A car can be stood now. Not while the game has no pools yet: it makes them as it parks its first car of a city, and only into an empty book. Ask before a search for a
        /// place that counts its tries.
        /// </summary>
        public static bool Open => !Parked() || _pools.Count > 0;

        // The pools were found where this build of the game keeps them, and so was the layer.
        private static bool Parked()
        {
            if (_pools == null)
            {
                _pools = GameContract.ParkedPools.Field?.GetValue(null) as Dictionary<string, ObjectPool<GameObject>>;
            }
            return _pools != null && LayerHelper.ParkedVehiclesLayerIndex >= 0;
        }

        /// <summary>
        /// Puts a car on that layer, before it is switched on in its place. False while the game has no pools yet (<see cref="Open"/>): the car waits for its next try. Where a game
        /// update has moved the pools it stands as street furniture does, solid and never cleared.
        /// </summary>
        public static bool Stand(GameObject car)
        {
            if (!Open)
            {
                return false;
            }
            bool parked = Parked();
            int layer = parked ? LayerHelper.ParkedVehiclesLayerIndex : Mathf.Max(0, LayerMask.NameToLayer("StreetProps"));
            car.layer = layer;
            car.GetComponentsInChildren(true, Shapes);
            for (int i = 0; i < Shapes.Count; i++)
            {
                GameObject part = Shapes[i].gameObject;   // the game gives back the object of the shape it touched, the car itself or a part of it
                part.layer = layer;
                if (parked && !_pools.ContainsKey(part.name))
                {
                    _pools.Add(part.name, new ObjectPool<GameObject>(Nothing, null, Guard.Wrap<GameObject>(Away), null, false, 1, 1));
                }
            }
            Shapes.Clear();
            return true;
        }

        // The game asks the pools for the names of its own car types alone, so nothing is ever taken from one of these.
        private static GameObject Nothing()
        {
            return null;
        }

        // The whole car, whichever of its shapes was in the way: the topmost object of it on that layer.
        private static void Away(GameObject part)
        {
            if (part == null)
            {
                return;
            }
            Transform car = part.transform;
            while (car.parent != null && car.parent.gameObject.layer == part.layer)
            {
                car = car.parent;
            }
            car.gameObject.SetActive(false);
        }
    }
}

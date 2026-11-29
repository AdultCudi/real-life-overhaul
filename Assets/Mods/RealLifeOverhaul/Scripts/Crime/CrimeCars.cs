using System;
using System.Collections.Generic;
using GleyTrafficSystem;
using Helpers;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul
{
    /// <summary>Cars for scenes, asked once at the start: a parked car to stand beside (never touched), or ordinary traffic to take.</summary>
    internal static class CrimeCars
    {
        private static readonly Collider[] Hits = new Collider[24];

        /// <summary>A parked car near a point: its middle, heading and half its width. False if there is none.</summary>
        public static bool FindParked(Vector3 near, float radius, out Vector3 centre, out Vector3 forward, out float halfWidth)
        {
            centre = default;
            forward = Vector3.forward;
            halfWidth = 0.95f;
            int count = Physics.OverlapSphereNonAlloc(near, radius, Hits, 1 << LayerHelper.ParkedVehiclesLayerIndex, QueryTriggerInteraction.Ignore);
            if (count == 0)
            {
                return false;
            }
            // A random one that does not stand in a bus stop's kerb (no game car stays there; one in the middle of being taken in is not a scene's).
            int first = Random.Range(0, count);
            Collider picked = null;
            for (int i = 0; i < count && picked == null; i++)
            {
                Collider one = Hits[(first + i) % count];
                Vector3 reach = one != null ? one.bounds.extents : Vector3.zero;
                if (one != null && !BusZones.Holds(one.bounds.center, one.transform.forward, Mathf.Max(reach.x, reach.z), Mathf.Min(reach.x, reach.z)))
                {
                    picked = one;
                }
            }
            Array.Clear(Hits, 0, count);
            if (picked == null)
            {
                return false;
            }
            // The game puts the collider on the parked car's own root object.
            Transform body = picked.transform;
            centre = picked.bounds.center;
            forward = body.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude < 0.01f ? Vector3.forward : forward.normalized;
            Vector3 size = picked.bounds.size;
            halfWidth = Mathf.Clamp(Mathf.Min(size.x, size.z) * 0.5f, 0.8f, 1.3f);
            return true;
        }

        private const int ReachTries = 6;   // cars whose place is tried against the walking mesh for one scene (one path query each)

        /// <summary>
        /// An ordinary car in traffic between two distances from the player, moving (or, with <paramref name="stopped"/>,
        /// standing at a light), or null. The search starts at a random car.
        /// </summary>
        public static VehicleComponent FindTrafficCar(Vector3 player, float minDistance, float maxDistance, bool stopped)
        {
            if (!TrafficTools.Ready)
            {
                return null;
            }
            List<VehicleComponent> pool = Manager.GetVehicleList();
            int start = Random.Range(0, pool.Count);
            int asked = 0;
            using var strict = StreetReach.ForPlayer();   // a scene behind an invisible wall cannot be walked to
            for (int i = 0; i < pool.Count; i++)
            {
                VehicleComponent car = pool[(start + i) % pool.Count];
                if (!IsOrdinary(car))
                {
                    continue;
                }
                float speed = car.GetCurrentSpeed();   // km/h
                if (stopped ? speed > 2f || car.GetCurrentAction() != SpecialDriveActionTypes.StopInPoint : speed < 12f)
                {
                    continue;
                }
                float sqr = (car.transform.position - player).sqrMagnitude;
                if (sqr > minDistance * minDistance && sqr < maxDistance * maxDistance)
                {
                    // A scene on a road beyond a closed road or the city's edge cannot be walked to: a few cars are tried against the walking mesh, then none.
                    if (asked >= ReachTries)
                    {
                        return null;
                    }
                    asked++;
                    if (StreetReach.Walkable(player, car.transform.position))
                    {
                        return car;
                    }
                }
            }
            return null;
        }

        /// <summary>Plain traffic: a car nobody holds, drives or works (StreetRules.IsOrdinaryCarName). The reckless drivers pick by it too.</summary>
        internal static bool IsOrdinary(VehicleComponent car)
        {
            if (car == null || !car.gameObject.activeInHierarchy || car.presetPath != null || car.prefab == null
                || car.vehicleType != VehicleTypes.Car || TrafficManager.Instance.IsVehicleIgnored(car.GetIndex())
                || TrafficTools.SpokenFor(car))
            {
                return false;
            }
            return StreetRules.IsOrdinaryCarName(car.prefab.name);
        }

        /// <summary>The road ahead of a traffic car, for it to be driven along. False if it has too little road in front of it.</summary>
        public static bool RoadAhead(VehicleComponent car, float length, float minimum, List<Waypoint> scratch, List<Vector3> path)
        {
            path.Clear();
            Waypoint anchor = TrafficManager.Instance.GetTargetWaypoint(car.GetIndex());
            if (anchor == null || TrafficTools.WalkForward(anchor, length, 500, scratch) < minimum)
            {
                scratch.Clear();
                return false;
            }
            for (int i = 0; i < scratch.Count; i++)
            {
                path.Add(scratch[i].position);
            }
            scratch.Clear();
            return true;
        }
    }
}

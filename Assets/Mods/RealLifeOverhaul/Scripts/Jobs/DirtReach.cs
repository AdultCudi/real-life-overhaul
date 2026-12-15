using System;
using System.Collections.Generic;
using Blueprints;
using Entities;
using Helpers;
using UnityEngine;
using UnityEngine.AI;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The game's own test whether a click on a floor cell of the building the player is in acts, for the cleaner's dirt to lie only where
    /// the mop can go. The click goes to <c>EntityController.WalkOverAndInteract</c>: a cell the player stands at starts at once, any other
    /// needs a walking-mesh target of its own, not walled off from it, that the player has a whole route to. Asked of a cell at a time, from
    /// where the player stands now, at the laying of the dirt only (<see cref="DirtRules.MostTests"/> at most), never per frame.
    /// </summary>
    internal sealed class DirtReach
    {
        private const float Near = 0.16f;   // square metres: within 0.4 m of its target the game starts without walking (PlayerHelper.IsWithinPlayerDistance)

        private readonly DirtSpotObject[] _cells;
        private readonly Vector3 _from;
        private int _faults;

        private DirtReach(DirtSpotObject[] cells, Vector3 from)
        {
            _cells = cells;
            _from = from;
        }

        /// <summary>How many cells could not be asked (the game threw): taken as workable, since nothing says they are not.</summary>
        public int Faults => _faults;

        /// <summary>The test for the floor <paramref name="spots"/> lists, or null with the reason in <paramref name="why"/> when the floor's objects cannot be matched to it.</summary>
        public static DirtReach For(BuildingManager manager, List<DirtSpot> spots, out string why)
        {
            why = null;
            if (!OnMesh())
            {
                why = "the player is not on the walking mesh";
                return null;
            }
            var found = new List<DirtSpotObject>(spots.Count);
            Gather(manager, found);
            if (found.Count != spots.Count)
            {
                why = found.Count + " floor objects for " + spots.Count + " cells";
                return null;
            }
            for (int i = 0; i < spots.Count; i++)
            {
                Vector3 at = found[i].transform.position;
                if (spots[i].x != (int)at.x || spots[i].z != (int)at.z)
                {
                    why = "floor object " + i + " is not where its cell is";
                    return null;
                }
            }
            return new DirtReach(found.ToArray(), PlayerHelper.GetPosition());
        }

        private static bool OnMesh()
        {
            NavMeshAgent agent = PlayerHelper.PlayerController.Character.navmeshAgent;
            return agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
        }

        // The floor objects in the order the game lists them for the cells (BuildingManager.FillBuildingDirtSpotObjects).
        private static void Gather(BuildingManager manager, List<DirtSpotObject> into)
        {
            if (manager.multipleHeightsBuildingController != null)
            {
                GameObject[] parents = manager.multipleHeightsBuildingController.GetFloorsParents();
                for (int i = 0; parents != null && i < parents.Length; i++)
                {
                    into.AddRange(parents[i].GetComponentsInChildren<DirtSpotObject>());
                }
                return;
            }
            Transform building = manager.GetBuildingTransform(new BuildingSizeInfo(manager.building));
            Transform floors = building != null ? building.Find("Floors") : null;
            if (floors != null)
            {
                into.AddRange(floors.GetComponentsInChildren<DirtSpotObject>());
            }
        }

        /// <summary>Whether a click on this cell would be acted on.</summary>
        public bool CanMop(int index)
        {
            DirtSpotObject cell = _cells[index];
            if (cell == null || !cell.isActiveAndEnabled)
            {
                return false;   // the game does not take a click on it
            }
            try
            {
                return Acts(cell);
            }
            catch (Exception)
            {
                _faults++;
                return true;
            }
        }

        private bool Acts(DirtSpotObject cell)
        {
            Vector3 target = cell.GetClosestNavMeshTargetPosition(_from);   // none walled off or without a path: zero
            if (target == Vector3.zero)
            {
                return false;
            }
            return Vector3.SqrMagnitude(target - _from) < Near || PlayerHelper.PlayerController.ExistsRoute(target);
        }
    }
}

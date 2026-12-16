using System;
using Helpers;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul
{
    /// <summary>A free spot in one of the game's parking rows: where a car stands in it, the way it points, and the pavement beside it.</summary>
    public struct RowSpot
    {
        public Vector3 At;
        public Quaternion Facing;
        public Vector3 Kerb;
        public ParkingLaneGenerator Row;
    }

    /// <summary>
    /// The game's own parking rows, asked for a free spot for a car the mod leaves at a kerb (the parked patrol cars of People/PolicePresence and Law/PrecinctFrontage). Most
    /// streets have room at the kerb nowhere else, and a row stands closer to the pavement than the tests for a place beside a lane allow: looked for there alone, the street's
    /// patrol car found a place once in an evening, and nine stations in ten had none of their three cars (the in-game test of 1.0.50, 16 Dec 2026). The rows in reach by one
    /// physics query, then the game's own test of a row's spots; on the event that stands a car only. A row is told of the car in it, so the game's parking help goes round it.
    /// </summary>
    public static class ParkingRows
    {
        private const string MarkName = "RealLifeOverhaul car in this row";
        private const int Asked = 8;             // rows asked in one search, from one picked at random
        private const float RowWidth = 3.6f;     // metres: a wider box parks its cars side by side, in a lot and not along a kerb
        private const float SpotRoom = 0.05f;    // metres kept clear round the car: the spot itself is free by the game's own test
        private const float Deck = 0.6f;         // metres off the street's height a spot may be: more is a deck or a garage
        private const float KerbAside = 1.3f;    // metres from the car's side the pavement is looked for, ...
        private const float KerbReach = 1.6f;    // ...and how far round that point

        private static readonly Collider[] Near = new Collider[128];
        private static Mesh _mark;

        /// <summary>
        /// A free spot from <paramref name="from"/> to <paramref name="to"/> metres of a place for a car that size, clear of bus stops and crossings, with a pavement beside it.
        /// </summary>
        public static bool FreeSpot(Vector3 around, float from, float to, float halfWidth, float halfLength, out RowSpot spot)
        {
            spot = default;
            int count = Physics.OverlapSphereNonAlloc(around, to, Near, LayerHelper.parkingAreaLayerMask, QueryTriggerInteraction.Collide);
            int first = count > 0 ? Random.Range(0, count) : 0, asked = 0;
            bool found = false;
            for (int i = 0; i < count && asked < Asked && !found; i++)
            {
                ParkingLaneGenerator row = AlongKerb(Near[(first + i) % count]);
                if (row == null)
                {
                    continue;
                }
                asked++;
                if (row.TryGetRandomFreeSpotForPlayerVehicle(out Vector3 at, out Quaternion facing, LayerHelper.vehicleSpawnPointMask))
                {
                    spot = new RowSpot { At = at, Facing = facing, Row = row };
                    found = Suits(ref spot, around, from, to, halfWidth, halfLength);
                }
            }
            Array.Clear(Near, 0, count);   // nothing of the scene is held past the search
            return found;
        }

        // A straight row along a street: no lot's bays side by side, no curve (its boxes are its children's), no spot kept for a delivery van or a badge holder.
        private static ParkingLaneGenerator AlongKerb(Collider found)
        {
            if (!(found is BoxCollider box) || !box.TryGetComponent(out ParkingLaneGenerator row) || row.designatedDeliveryVanSpot || row.isHandicapParking || row.preventUseByPrivateDriver)
            {
                return null;
            }
            return box.size.x * Mathf.Abs(row.transform.lossyScale.x) <= RowWidth ? row : null;
        }

        private static bool Suits(ref RowSpot spot, Vector3 around, float from, float to, float halfWidth, float halfLength)
        {
            float dx = spot.At.x - around.x, dz = spot.At.z - around.z, sqr = dx * dx + dz * dz;
            if (sqr < from * from || sqr > to * to || !StreetSpots.Ground(spot.At, out float ground) || Mathf.Abs(ground - spot.At.y) > Deck)
            {
                return false;
            }
            spot.At.y = ground;
            Vector3 aside = spot.Facing * Vector3.right * (halfWidth + KerbAside);
            return SceneParking.Stands(spot.At, spot.Facing, halfWidth, halfLength, SpotRoom)
                   && (StreetSpots.OnPavement(spot.At + aside, KerbReach, out spot.Kerb) || StreetSpots.OnPavement(spot.At - aside, KerbReach, out spot.Kerb));
        }

        /// <summary>
        /// Tells a row of the car that stands in it now: the game lays its parking help round the mesh colliders in a row, so one the car's size goes in, switched off (it touches
        /// nothing). Keep what comes back for <see cref="Leave"/>.
        /// </summary>
        public static GameObject Tell(in RowSpot spot, float halfWidth, float halfLength)
        {
            var mark = new GameObject(MarkName);
            mark.transform.SetParent(spot.Row.transform, false);
            mark.transform.SetPositionAndRotation(spot.At, spot.Facing);
            MeshCollider shape = mark.AddComponent<MeshCollider>();
            shape.enabled = false;
            shape.sharedMesh = Mark(halfWidth, halfLength);
            ParkingLaneGenerator.RegenerateAutoParkSpotsNear(spot.At);
            return mark;
        }

        /// <summary>That object is such a mark: a row copied while a car of the mod's stood in it has one along, and no car (the copy drops it, as it drops the game's own cars).</summary>
        public static bool IsMark(GameObject inRow) => inRow.name == MarkName;

        /// <summary>The car has left its row: the game's parking help is laid there again. Safe on null.</summary>
        public static void Leave(ref GameObject mark)
        {
            GameObject gone = mark;
            mark = null;
            if (gone == null)
            {
                return;
            }
            Vector3 at = gone.transform.position;
            gone.SetActive(false);   // out of the row's count at once: it is destroyed at the end of the frame
            Object.Destroy(gone);
            ParkingLaneGenerator.RegenerateAutoParkSpotsNear(at);
        }

        /// <summary>True if the game has since parked one of its cars in the same place: it fills its rows again far from the player and does not look at what stands there.</summary>
        public static bool Crowded(GameObject car, float halfWidth, float halfLength)
        {
            Transform own = car.transform;
            int count = Physics.OverlapBoxNonAlloc(own.position + Vector3.up * 0.9f, new Vector3(halfWidth, 0.5f, halfLength), Near, own.rotation,
                1 << LayerHelper.ParkedVehiclesLayerIndex, QueryTriggerInteraction.Ignore);
            bool other = false;
            for (int i = 0; i < count; i++)
            {
                other |= Near[i] != null && !Near[i].transform.IsChildOf(own);
                Near[i] = null;
            }
            return other;
        }

        // A box the car's size: the row reads its bounds only. One for all, as every parked patrol car is the same one.
        private static Mesh Mark(float halfWidth, float halfLength)
        {
            if (_mark == null)
            {
                _mark = new Mesh { name = MarkName };
            }
            if (!Mathf.Approximately(_mark.bounds.extents.z, halfLength))
            {
                var corners = new Vector3[8];
                for (int i = 0; i < corners.Length; i++)
                {
                    corners[i] = new Vector3((i & 1) == 0 ? -halfWidth : halfWidth, (i & 2) == 0 ? 0f : 1.4f, (i & 4) == 0 ? -halfLength : halfLength);
                }
                _mark.vertices = corners;
                _mark.triangles = new[] { 0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5, 2, 6, 7, 2, 7, 3, 0, 1, 5, 0, 5, 4 };
                _mark.RecalculateBounds();
            }
            return _mark;
        }
    }
}

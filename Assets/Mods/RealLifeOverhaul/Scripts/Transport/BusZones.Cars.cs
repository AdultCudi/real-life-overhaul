using System;
using System.Collections.Generic;
using Helpers;
using Localizor;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The bus zones' part for the parking: the game's boxes shortened, its parked cars taken in, the player's moved. The
    /// game lays a shortened lane's spots out again (ParkingLaneGenerator.RegenerateAutoParkSpotsNear: a sync of every
    /// moved transform with physics, and its spots destroyed and made again) one lane a tick, not all of a zone's in the
    /// frame it is made: those were the spike the first time the player was back on the street.
    /// </summary>
    public static partial class BusZones
    {
        private const float Moving = 0.5f;        // m/s above which a car of the player's is being driven, and is left alone
        private static readonly List<Transform> Cars = new List<Transform>(16);
        private static readonly List<ParkingLaneGenerator> Relay = new List<ParkingLaneGenerator>(16);   // lanes whose spots are to be laid out again
        private static readonly List<Vector3> RelayAt = new List<Vector3>(16);                           // and where, the middle of each box
        private const float TellEvery = 20f;   // seconds of real time between two notices that a vehicle of the player's was moved from a bay
        private static float _toldAt = -TellEvery;   // when the player was last told

        // The cars in a zone and its margin, at once, in view or not (the car in the owner's screenshot of 10 Nov 2026 stood in the bay of 26 1st Street
        // the whole session because it was in view); a lane come back whole is cut again first. True when none of the player's is left in it.
        private static bool Sweep(TransitStop stop, Vector3 right, out int sent)
        {
            BusZone zone = stop.Zone;
            sent = 0;
            if (zone.Standing)
            {
                sent = TakeIn(stop);   // the lane is left whole: the gate keeps the cars it makes out, this the ones that stood there
                return true;
            }
            int left = 0;
            float from = zone.From - Margin;
            float to = zone.To + Margin;
            int runs = Beside(stop, right, from, to, out string why);
            for (int i = 0; i < runs; i++)
            {
                Run run = Runs[i];
                float keepStart = run.Start, keepEnd = run.End;
                if (why == null && Mathf.Min(run.End, to) - Mathf.Max(run.Start, from) > 0.1f && BusBay.Keep(run.Start, run.End, from, to, out keepStart, out keepEnd, out _))
                {
                    zone.Spots += Shorten(run, keepStart, keepEnd);
                }
                sent += SendAway(run, stop, keepStart, keepEnd);
            }
            sent += TakeIn(stop);   // what no plain lane of the box brought: a lane of any other kind, whatever stands there
            zone.PlayerCars += MovePlayerCars(stop, right, ref left);
            return left == 0;
        }

        // Shortens a lane's box, and its fixed count of spots, to keepStart..keepEnd; the box as the game had it is kept once.
        private static int Shorten(Run run, float keepStart, float keepEnd)
        {
            BoxCollider box = run.Box;
            ParkingLaneGenerator lane = run.Lane;
            if (!Originals.ContainsKey(lane))
            {
                Originals[lane] = new Original { Box = box, Centre = box.center, Size = box.size, Override = (int)OverrideField.GetValue(lane) };
            }
            float per = Mathf.Abs(run.PerLocal) > 0.0001f ? run.PerLocal : 1f;
            float near = box.center.z + (keepStart - run.Middle) / per;
            float far = box.center.z + (keepEnd - run.Middle) / per;
            Vector3 centre = box.center;
            Vector3 size = box.size;
            float was = size.z;
            centre.z = (near + far) * 0.5f;
            size.z = Mathf.Max(BoxLeast, Mathf.Abs(far - near));
            box.center = centre;
            box.size = size;
            float spot = Mathf.Max(0.1f, (float)SpotField.GetValue(lane));
            int spots = (int)OverrideField.GetValue(lane);
            int lost;
            if (spots > 0)
            {
                // A fixed count of spots is laid from the box's middle: no more than the box now holds.
                int now = Mathf.Min(spots, Mathf.FloorToInt(size.z / spot));
                OverrideField.SetValue(lane, now);
                lost = spots - now;
            }
            else
            {
                lost = BusBay.SpotsLost(was, size.z, spot);
            }
            Vector3 middle = lane.transform.TransformPoint(centre);
            int queued = Relay.IndexOf(lane);
            if (queued >= 0)
            {
                RelayAt[queued] = middle;   // cut again before its turn: laid out once, as it is now
            }
            else
            {
                Relay.Add(lane);
                RelayAt.Add(middle);
            }
            return lost;
        }

        // One lane's spots laid out again by the game, the oldest first: once a tick of the director's.
        private static void RelayOne()
        {
            if (Relay.Count == 0)
            {
                return;
            }
            ParkingLaneGenerator lane = Relay[0];
            Vector3 middle = RelayAt[0];
            Relay.RemoveAt(0);
            RelayAt.RemoveAt(0);
            if (lane != null)
            {
                using var piece = SessionWatch.Piece("transit: a parking lane beside a bus zone laid out again");
                ParkingLaneGenerator.RegenerateAutoParkSpotsNear(middle);
            }
        }

        // The game's parked cars in a zone, its margin or beyond the lane's end, handed back to the game's store at once.
        private static int SendAway(Run run, TransitStop stop, float keepStart, float keepEnd)
        {
            ParkingLaneGenerator lane = run.Lane;
            Transform frame = lane.transform;
            BusZone zone = stop.Zone;
            Cars.Clear();
            for (int i = 0; i < frame.childCount; i++)
            {
                Transform child = frame.GetChild(i);
                if (child.gameObject.layer == LayerHelper.ParkedVehiclesLayerIndex && child.gameObject.activeSelf)
                {
                    Cars.Add(child);
                }
            }
            int sent = 0;
            for (int i = 0; i < Cars.Count; i++)
            {
                Transform car = Cars[i];
                MeshCollider body = car.GetComponent<MeshCollider>();
                float half = body != null && body.sharedMesh != null ? body.sharedMesh.bounds.extents.z : 2.5f;
                float at = Vector3.Dot(Flat(car.position - stop.Lane), stop.Along);
                bool inZone = BusBay.CarInZone(at - half, at + half, zone.From, zone.To);
                bool beyond = at - half < keepStart - 0.3f || at + half > keepEnd + 0.3f;
                if (!inZone && !beyond)
                {
                    continue;
                }
                Release(car.gameObject, lane);
                sent++;
            }
            Cars.Clear();
            return sent;
        }

        // One of the game's parked cars back into its store, as ParkingLaneGenerator.CleanupParkedVehicles does it. A car the store does not know
        // (a name it has no pool for) is switched off instead, and stays a child of its lane for the game to deal with.
        private static void Release(GameObject car, ParkingLaneGenerator lane)
        {
            try
            {
                lane?.onReleaseVehicle?.Invoke(car);
                ParkingSimulator.ReleaseParkedVehicle(car);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                car.SetActive(false);
            }
        }

        // The player's own cars in the zone, nobody in them, standing still and out of view: each moved to the nearest free space
        // the game's auto-park would offer outside every zone, the player told once. One with nowhere to go stays, parked illegally.
        private static int MovePlayerCars(TransitStop stop, Vector3 right, ref int left)
        {
            List<VehicleController> all = VehicleHelper.AllPlayerVehicles;
            BusZone zone = stop.Zone;
            int moved = 0;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                VehicleController vehicle = all[i];
                if (vehicle == null || vehicle.controlledByPlayer || !vehicle.gameObject.activeInHierarchy || vehicle.vehicleInstance == null || !GoingPublic.MineVehicle(vehicle))
                {
                    continue;   // in a Going Public session another player's car is on the game's list too, and never moved here
                }
                Vector3 offset = Flat(vehicle.transform.position - stop.Lane);
                float aside = Vector3.Dot(offset, right);
                if (aside < BusBay.LaneHalf - 0.6f || aside > stop.KerbAside + 0.3f)
                {
                    continue;   // in the lane (it is driving) or up on the pavement: not in the bay
                }
                float along = Vector3.Dot(offset, stop.Along);
                float half = Half(vehicle);
                if (!BusBay.CarInZone(along - half, along + half, zone.From, zone.To))
                {
                    continue;
                }
                Rigidbody body = vehicle.TryGetComponent(out NWH.VehiclePhysics2.VehicleController physics) ? physics.vehicleRigidbody : null;
                if ((body != null && body.velocity.sqrMagnitude > Moving * Moving) || CitySpots.InView(vehicle.transform.position))
                {
                    left++;
                    continue;
                }
                if (!VehicleTow.ParkNearby(vehicle, vehicle.transform.position, Refused))
                {
                    Logger?.Info("Transit: a car of the player's stands in the bay at " + stop.Name + " and no free space was found near it: it is left where it is (parked illegally).");
                    continue;
                }
                moved++;
                Logger?.Info("Transit: a car of the player's stood in the bay at " + stop.Name + ": moved to a free space nearby, out of view.");
                // Said every time, with the vehicle's name: a vehicle moved out of view while its owner is indoors is otherwise found gone, and a
                // notice given once a session had long been forgotten. One notice for several moved together.
                if (Time.unscaledTime - _toldAt >= TellEvery)
                {
                    _toldAt = Time.unscaledTime;
                    var data = new Dictionary<string, string>(1) { { "vehicle", vehicle.vehicleInstance.vehicleTypeName.GetLocalization() } };
                    Notifications.Show(NotificationType.Info, "reallife_bus_car_moved", data, 10f, trackOnSaveGame: false);
                }
            }
            return moved;
        }

        // A space no car may be moved to: in view, or in any bus zone or its margin.
        private static bool Refused(Vector3 place)
        {
            return CitySpots.InView(place) || InAnyZone(place, 2.5f);
        }

        private static bool InAnyZone(Vector3 place, float half)
        {
            return Holds(place, Vector3.forward, half, half);   // every place's zone, bay or not
        }

        /// <summary>True if a space is in any bus stop's zone or its margin: what a car of the player's is never moved to (VehicleTow.ParkNearby).</summary>
        public static bool Refuses(Vector3 place)
        {
            return InAnyZone(place, 2.5f);
        }

        private static float Half(VehicleController vehicle)
        {
            try
            {
                float length = VehicleHelper.GetVehicleColliderCenterAndSize(RoofCargoRules.Base(vehicle.vehicleInstance.vehicleTypeName)).Item2.z;
                return length > 0.5f ? length * 0.5f : 2.5f;
            }
            catch (Exception)
            {
                return 2.5f;
            }
        }

        // One made zone after another, every few seconds: a lane come back whole is cut again and its cars go.
        private static void Watch()
        {
            int count = TransitMap.Stops.Count;
            for (int tried = 0; tried < count; tried++)
            {
                _watch = (_watch + 1) % count;
                TransitStop stop = TransitMap.Stops[_watch];
                if (stop.Zone == null || !stop.Zone.Made)
                {
                    continue;
                }
                try
                {
                    bool clear = Sweep(stop, Vector3.Cross(Vector3.up, stop.Along), out int sent);
                    if (sent > 0)
                    {
                        stop.Zone.CarsSent += sent;
                        Logger?.Info("Transit: " + sent + " of the game's parked car(s) had come back into the " + (stop.Zone.Standing ? "kerb" : "bay") + " at " + stop.Name + " and were taken in.");
                    }
                    if (!clear)
                    {
                        stop.Zone.Made = false;
                        stop.Zone.Waiting = "a car of the player's in it is in view";
                        stop.ZoneLook = 0f;
                        Pending.Add(stop);
                    }
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
                return;
            }
        }
    }
}

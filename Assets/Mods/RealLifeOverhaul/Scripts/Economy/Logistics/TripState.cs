using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>A route's departures as the player set them on its page: the first run's hour, the runs a day and the hours between.</summary>
    public sealed class RouteTimes
    {
        public int First = TripRules.GameRunHour;
        public int Runs = 1;
        public int Gap = 12;
        public int Last = int.MinValue;   // the absolute game minute up to which its departures have begun (TripRules.Due); MinValue before the first look
        public bool Set;                  // the player chose these; otherwise the defaults are used and may change with the goods
        public int Days = DeliveryDayRules.Every;   // the days of the week the route departs, a mask (Monday the lowest bit); every day until the player chooses
    }

    /// <summary>What a trip carries to one stop: pieces of each product.</summary>
    public sealed class TripStop
    {
        public string Place;     // the stop's address key (CompanyGame's form: street~number)
        public int Arrive;       // the absolute game minute it arrives
        public bool Done;        // reached: what the stop took is in Pieces
        public int Loaded;       // pieces taken onto the vehicle for it (Pieces is what it took, once Done); not saved
        public TripWhy Why;      // why some of what it was meant to get did not arrive; not saved
        public readonly List<string> Items = new List<string>(4);
        public readonly List<int> Pieces = new List<int>(4);

        public int Total()
        {
            int n = 0;
            for (int i = 0; i < Pieces.Count; i++)
            {
                n += Pieces[i];
            }
            return n;
        }
    }

    /// <summary>A stop still to come, copied for the Planner. The trip itself stays in the logistics book.</summary>
    public struct TripDue
    {
        public int Arrive;
        public string Place;
        public string Item;
    }

    /// <summary>A trip waiting to leave or on the road: one vehicle and its driver, from a route's warehouse, round its stops and back.</summary>
    public sealed class Trip
    {
        public string Plan;
        public string From;           // the warehouse's address key
        public int Slot;              // the warehouse's vehicle slot
        public string Vehicle;        // the vehicle's id, and its driver's, as they were when it left
        public string Driver;
        public int Depart;            // absolute game minutes
        public int Back;              // 0 while it waits to leave
        public bool Out;              // it has left (its load and timeline are set)
        public int Metres;
        public int Boxes, Room;       // boxes loaded, the vehicle's room
        public int FuelCents, WageCents;
        public TripVehicle Kind;
        public int Left;              // pieces the stops wanted that were not loaded; not saved
        public TripWhy Why;           // why, and why loaded goods came back; not saved
        public readonly List<TripStop> Stops = new List<TripStop>(4);

        public int Pieces()
        {
            int n = 0;
            for (int i = 0; i < Stops.Count; i++)
            {
                n += Stops[i].Total();
            }
            return n;
        }

        /// <summary>Pieces on the vehicle for stops not yet reached.</summary>
        public int Carried()
        {
            int n = 0;
            for (int i = 0; Out && i < Stops.Count; i++)
            {
                n += Stops[i].Done ? 0 : Stops[i].Total();
            }
            return n;
        }

        /// <summary>Pieces taken onto the vehicle when it left (what the stops took, for a stop reached, is counted by what was loaded for it).</summary>
        public int LoadedPieces()
        {
            int n = 0;
            for (int i = 0; i < Stops.Count; i++)
            {
                n += Stops[i].Loaded > 0 ? Stops[i].Loaded : Stops[i].Total();
            }
            return n;
        }
    }

    /// <summary>One run of the log: what it moved, how far and for how long, and its fuel and wages.</summary>
    public struct TripLog
    {
        public int Day, Minute;      // when it left: the game's day and the minute of that day
        public string Plan;
        public int Slot, Stops, Pieces, Boxes, Room, Metres, Minutes, FuelCents, WageCents;
        public int Loaded;           // pieces taken onto the vehicle (Pieces is what the stops took); 0 in a log written before it was kept
        public int Left;             // pieces the stops wanted that were not loaded
        public int Why;              // TripWhy of the run
    }

    /// <summary>
    /// The delivery trips' state in a save: each route's departures, the trips waiting or on the road, the log of the last seven days'
    /// runs and the day the rival shops' books were last charged. Game-free; written by <see cref="TripStore"/>.
    /// </summary>
    public sealed class TripState
    {
        public readonly Dictionary<string, RouteTimes> Routes = new Dictionary<string, RouteTimes>(StringComparer.Ordinal);
        public readonly List<Trip> Trips = new List<Trip>(8);
        public readonly List<TripLog> Log = new List<TripLog>(64);
        public int RivalDay = -1;

        public RouteTimes Route(string plan)
        {
            if (!Routes.TryGetValue(plan, out RouteTimes r))
            {
                r = new RouteTimes();
                Routes[plan] = r;
            }
            return r;
        }

        /// <summary>
        /// Pieces of a product on the road to a place, from every warehouse, not delivered yet. Two routes that list the same place so bring it together what it lacks, as the
        /// game's own runs do, the second of which finds the first one's goods there.
        /// </summary>
        public int Coming(string place, string item)
        {
            int n = 0;
            for (int i = 0; i < Trips.Count; i++)
            {
                for (int k = 0; Trips[i].Out && k < Trips[i].Stops.Count; k++)
                {
                    TripStop stop = Trips[i].Stops[k];
                    int g = stop.Done || stop.Place != place ? -1 : stop.Items.IndexOf(item);
                    n += g >= 0 ? stop.Pieces[g] : 0;
                }
            }
            return n;
        }

        /// <summary>
        /// The trip of a warehouse's vehicle slot on the road, else the one waiting (every route from it shares its vehicles); null when free. A slot can hold one
        /// trip out and one waiting behind it, and the vehicle is where the one out is, so that one is found first whatever the order of the list.
        /// </summary>
        public Trip Busy(string from, int slot)
        {
            Trip waiting = null;
            for (int i = 0; i < Trips.Count; i++)
            {
                if (Trips[i].From == from && Trips[i].Slot == slot)
                {
                    if (Trips[i].Out)
                    {
                        return Trips[i];
                    }
                    waiting = waiting ?? Trips[i];
                }
            }
            return waiting;
        }

        /// <summary>The trip of a warehouse's vehicle slot that waits to leave; null when none does. A departure leaves it as it is instead of queueing a second one.</summary>
        public Trip Waiting(string from, int slot)
        {
            for (int i = 0; i < Trips.Count; i++)
            {
                if (Trips[i].From == from && Trips[i].Slot == slot && !Trips[i].Out)
                {
                    return Trips[i];
                }
            }
            return null;
        }

        /// <summary>The trip of a warehouse's vehicle slot that is on the road; null when the vehicle is home. A trip waiting behind it leaves when it is back.</summary>
        public Trip OutTrip(string from, int slot)
        {
            for (int i = 0; i < Trips.Count; i++)
            {
                if (Trips[i].From == from && Trips[i].Slot == slot && Trips[i].Out)
                {
                    return Trips[i];
                }
            }
            return null;
        }
    }
}

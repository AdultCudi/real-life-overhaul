using System;
using System.Globalization;
using BAModAPI;
using Buildings;
using UnityEngine;
using UnityEngine.AI;

namespace RealLifeOverhaul
{
    /// <summary>One place a trip leaves from, as it stands in this city: its gate, its name, and the point a taxi puts the player down at.</summary>
    public sealed class Terminal
    {
        public TripGate Gate;
        public string NameKey;      // the game's own text for it ("airport", "harbor") is not used: the mod's names, which a light edit can word as the trip does
        public Vector3 Door;        // where the player stands to check in: the game's own arrival point for a taxi
        public Vector3 Centre;      // the building's own position
        public bool FromGame;       // the arrival point is the game's (true) or was found on the navigation mesh in front of the building
        public string Name;         // its words, made once by the director: the same string each time, for the marker's comparison
    }

    /// <summary>
    /// The game's airport and harbour, found for the flights. The game has both as scenery in the Hamptons (the terminal hall and the
    /// yacht club) with a taxi destination on each (<c>Buildings.TaxiDestinationData</c>, a key for the name and a district), and
    /// its taxi puts the rider down at <c>GetNavMeshTargetPosition()</c> of the entity on the same object (the airport's
    /// <c>TaxiDestinationController</c>, the yacht club's <c>ViewBlockingEntity</c>): that point is where the player checks in. Found once a city
    /// load behind the loading screen (<see cref="ScenePrewarm"/>), by the key of the name and the district, the lowest by position
    /// when a game update adds a second, so every machine takes the same one (RLO-DLC-004: found again at every load). With no
    /// destination found the flights stand down and every trip sets off as before. This is the one file that reads the game's
    /// destination data. COST: nothing a frame; <see cref="Tick"/> once a second, two distance comparisons per terminal, only on foot.
    /// </summary>
    public static class Terminals
    {
        public const string AirportKey = "airport";   // the game's key for the terminal's name (TaxiDestinationData.nameKey)
        public const string HarbourKey = "harbor";    // the yacht club's
        public const float Reach = 9f;                // metres from the arrival point within which the panel stands (the one number to tune)
        public const float ReachUp = 3f;              // metres of height
        private const int MostTries = 3;              // searches, one behind each black screen the piece waits for
        private const float FrontLocal = 60f;         // local metres in front of the building (its -Z, the road side) a fallback point is looked for from
        private const float FrontRange = 30f;         // metres a fallback point is looked for round that
        private const float Plausible = 150f;         // metres from the building at most for the game's own point to be taken for it

        public static IModLogger Logger;

        private static bool _resolved;
        private static int _tries;

        public static Terminal Airport { get; private set; }

        public static Terminal Harbour { get; private set; }

        /// <summary>The terminal the player stands at, null away from every one.</summary>
        public static Terminal InReach { get; private set; }

        public static bool Found => Airport != null || Harbour != null;

        public static Terminal Of(TripGate gate) => gate == TripGate.Airport ? Airport : gate == TripGate.Harbour ? Harbour : null;

        public static string NameKeyOf(TripGate gate) => gate == TripGate.Harbour ? "reallife_travel_gate_harbour" : "reallife_travel_gate_airport";

        /// <summary>Forgets what a city had: a new city is found again.</summary>
        public static void Reset()
        {
            _resolved = false;
            _tries = 0;
            Airport = Harbour = InReach = null;
        }

        /// <summary>The prewarm piece: true when found, or given up after <see cref="MostTries"/> searches; false waits for the next black screen.</summary>
        public static bool Resolve()
        {
            if (_resolved)
            {
                return true;
            }
            if (GameContract.AirportGate.Off)
            {
                return Done("the game's destination data is not in this build");
            }
            _tries++;
            try
            {
                Find();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            if (Found)
            {
                return Done(null);
            }
            return _tries >= MostTries ? Done("no destination named '" + AirportKey + "' or '" + HarbourKey + "' stands in the Hamptons after " + _tries + " searches") : false;
        }

        private static bool Done(string why)
        {
            _resolved = true;
            if (why != null && Meta.Dev.Verbose)
            {
                Logger?.Info("Travel check (terminal): " + why + ", so no flight is sold and every trip sets off as before: FAIL.");
            }
            return true;
        }

        // In a method of its own: a build without the destination data fails here alone.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void Find()
        {
            TaxiDestinationData[] all = SceneFinds.All<TaxiDestinationData>("travel: the game's airport and harbour destinations", FindObjectsInactive.Include);
            TaxiDestinationData airport = null, harbour = null;
            for (int i = 0; i < all.Length; i++)
            {
                TaxiDestinationData data = all[i];
                if (data == null || data.neighbourhood != TravelCatalogue.Hamptons)
                {
                    continue;
                }
                if (data.nameKey == AirportKey)
                {
                    airport = Lower(airport, data);
                }
                else if (data.nameKey == HarbourKey)
                {
                    harbour = Lower(harbour, data);
                }
            }
            Airport = Make(TripGate.Airport, airport);
            Harbour = Make(TripGate.Harbour, harbour);
            if (airport == null && Meta.Dev.Verbose)
            {
                Logger?.Info("Travel check (terminal): no destination named '" + AirportKey + "' in the Hamptons among " + all.Length + " found: the airport's flights stand down.");
            }
        }

        // The lowest by x, then z: the same on every machine when a game update adds a second.
        private static TaxiDestinationData Lower(TaxiDestinationData held, TaxiDestinationData other)
        {
            if (held == null)
            {
                return other;
            }
            Vector3 a = held.transform.position, b = other.transform.position;
            bool lower = b.x < a.x || (b.x == a.x && b.z < a.z);
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Travel check (terminal): a second destination named '" + held.nameKey + "' stands in the Hamptons; the lower by (x, z) is taken: PASS.");
            }
            return lower ? other : held;
        }

        private static Terminal Make(TripGate gate, TaxiDestinationData data)
        {
            if (data == null)
            {
                return null;
            }
            if (!Arrival(data, out Vector3 at, out bool fromGame))
            {
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Travel check (terminal): the " + gate + " has no arrival point from the game and none on the navigation mesh in front of it: FAIL, its flights stand down.");
                }
                return null;
            }
            Vector3 centre = data.transform.position;
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Travel check (terminal): the " + gate + " found at (" + Whole(centre.x) + ", " + Whole(centre.z) + "), arrival point at (" + Whole(at.x) + ", " + Whole(at.z)
                             + (fromGame ? ") from the game's own destination data: PASS." : ") from the navigation mesh in front of the building, the game's destination having none: PASS."));
            }
            return new Terminal { Gate = gate, NameKey = NameKeyOf(gate), Door = at, Centre = centre, FromGame = fromGame };
        }

        private static string Whole(float value) => Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);

        private static bool Arrival(TaxiDestinationData data, out Vector3 at, out bool fromGame)
        {
            fromGame = false;
            Vector3 centre = data.transform.position;
            // The airport's destination carries a TaxiDestinationController, the yacht club's a ViewBlockingEntity: both are the game's EntityController,
            // whose first navigation target is where its taxi puts the rider down (the yacht club's is its own NavMeshTarget, 22 m from the building).
            EntityController controller = data.GetComponent<EntityController>();
            if (controller != null && Target(controller, out at) && (at - centre).sqrMagnitude < Plausible * Plausible)
            {
                fromGame = true;
                return true;
            }
            Vector3 front = data.transform.TransformPoint(0f, 0f, -FrontLocal);
            if (NavMesh.SamplePosition(front, out NavMeshHit hit, FrontRange, NavMesh.AllAreas))
            {
                at = hit.position;
                return true;
            }
            at = centre;
            return false;
        }

        // The game's own virtual: an empty list of navigation targets throws, which is only a reason to use the fallback.
        private static bool Target(EntityController controller, out Vector3 at)
        {
            try
            {
                at = controller.GetNavMeshTargetPosition(0);
                return true;
            }
            catch (Exception)
            {
                at = default(Vector3);
                return false;
            }
        }

        /// <summary>Once a second while the player is on foot in the street: which terminal, if any, is within reach.</summary>
        public static void Tick(Vector3 player)
        {
            Terminal reach = null;
            if (Airport != null && Within(Airport, player))
            {
                reach = Airport;
            }
            else if (Harbour != null && Within(Harbour, player))
            {
                reach = Harbour;
            }
            InReach = reach;
        }

        public static void Away()
        {
            InReach = null;
        }

        private static bool Within(Terminal terminal, Vector3 player)
        {
            Vector3 offset = terminal.Door - player;
            return Mathf.Abs(offset.y) < ReachUp && CitySpots.Flat(offset) < Reach * Reach;
        }

        /// <summary>Metres to a terminal as the crow flies, flat.</summary>
        public static int Metres(Terminal terminal, Vector3 from) => Mathf.RoundToInt(Mathf.Sqrt(CitySpots.Flat(terminal.Door - from)));
    }
}

using RealLifeOverhaul.FitOut;
using RealLifeOverhaul.Floors;
using UnityEngine;
using UnityEngine.AI;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// The animal shelter and the pet shop: each a place on a floor of a building the mod holds (the floors core), never a building of its own, furnished as an office with the game's shop designs first.
    /// Its desk is a few steps into the room from where the player comes in, on the walkable floor once the furniture stands; the director's panel is over it (the animals on offer, the goods) and the
    /// animals stand about the desk (<see cref="PetDirector"/>). Nothing is saved: the floors are asked again at each load. No Update: the core's hooks only.
    /// </summary>
    public sealed class PetPlace : FloorPlace
    {
        public const string ShelterId = "pets_shelter", ShopId = "pets_shop";
        public const string FeatureId = "pets";
        private const float DeskOut = 3.2f;    // metres into the room from where the player comes in
        private const float DeskFind = 2.5f;   // metres round that the walkable floor is looked for
        private const int DeskLooks = 6;       // seconds the desk's place is looked at again while the fit-out settles

        public static readonly PetPlace Shelter = new PetPlace(false);
        public static readonly PetPlace Shop = new PetPlace(true);

        private static bool _asked;
        private static PetPlace _on;           // the place the player is on now, or null

        public readonly bool IsShop;
        private Vector3 _desk, _face;
        private bool _hasDesk;
        private int _looks;

        private PetPlace(bool shop) : base(shop ? ShopId : ShelterId, FeatureId, shop ? "reallife_pet_shop_name" : "reallife_pet_shelter_name")
        {
            IsShop = shop;
            Fit = FitKind.ServiceDesk;
            Designs.Add("GiftShop");
            Designs.Add("Supermarket");
            LogName = shop ? "the pet shop" : "the animal shelter";
            Check = "Pets check (way in)";
            LayCheck = "Pets check (floor)";
        }

        /// <summary>The place the player is on and its desk, or false.</summary>
        public static bool Desk(out PetPlace place, out Vector3 at, out Vector3 face)
        {
            place = _on;
            at = default;
            face = Vector3.forward;
            if (_on == null || !_on._hasDesk || FloorsDirector.Visit == null || !ReferenceEquals(FloorsDirector.Visit.Place, _on))
            {
                return false;
            }
            at = _on._desk;
            face = _on._face;
            return true;
        }

        public static bool Here => _on != null;

        /// <summary>Asks the floors core for both floors (once); with no building to hold them it waits, as every place does.</summary>
        public static void Up(PetDirector director)
        {
            if (_asked)
            {
                return;
            }
            _asked = true;
            FloorsDirector.Ask(Shelter);
            FloorsDirector.Ask(Shop);
            PetDirector.Logger?.Info("Pets: the animal shelter and the pet shop ask for floors of buildings the mod holds.");
        }

        public static void Down()
        {
            if (!_asked)
            {
                return;
            }
            _asked = false;
            FloorsDirector.Release(Shelter, "pets stood down or their option is off");
            FloorsDirector.Release(Shop, "pets stood down or their option is off");
        }

        /// <summary>Where a place stands now (for the map and the Guide); false while it has no floor.</summary>
        public static bool Where(bool shop, out FloorWhere where) => FloorsDirector.Where(shop ? Shop : Shelter, out where);

        public override void Arrive(FloorVisit visit)
        {
            _on = this;
            _looks = DeskLooks;
            Place(visit);
            PetDirector.Instance?.PlaceArrived(this);
        }

        public override void Shown(FloorVisit visit)
        {
            _looks = DeskLooks;
            Place(visit);
        }

        public override void Tick(FloorVisit visit)
        {
            if (_looks > 0)
            {
                _looks--;
                Place(visit);   // the fit-out cuts its furniture out of the walkable floor over the first seconds
            }
        }

        public override void Leave(FloorVisit visit)
        {
            if (ReferenceEquals(_on, this))
            {
                _on = null;
            }
            _hasDesk = false;
            PetDirector.Instance?.PlaceLeft(this);
        }

        // A few steps in from the lift, on the walkable floor: one sample of the navigation mesh, once a second for a few seconds.
        private void Place(FloorVisit visit)
        {
            Vector3 face = visit.Turn * Vector3.forward;
            face.y = 0f;
            _face = face.sqrMagnitude > 0.01f ? face.normalized : Vector3.forward;
            Vector3 wanted = visit.Spawn + _face * DeskOut;
            if (NavMesh.SamplePosition(wanted, out NavMeshHit hit, DeskFind, NavMesh.AllAreas))
            {
                bool moved = !_hasDesk || (hit.position - _desk).sqrMagnitude > 0.04f;
                _desk = hit.position;
                _hasDesk = true;
                if (moved && Meta.Dev.Verbose)
                {
                    PetDirector.Logger?.Info("Pets check (desk): the " + (IsShop ? "pet shop" : "shelter") + "'s desk is on floor " + visit.Floor + " of " + visit.Address + ", "
                                             + (hit.position - visit.Spawn).magnitude.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m from the lift on the walkable floor: PASS.");
                }
            }
            else if (!_hasDesk)
            {
                _desk = visit.Spawn;
                _hasDesk = true;
                PetDirector.Logger?.Info("Pets check (desk): no walkable floor within " + DeskFind + " m of " + DeskOut + " m in from the lift; the desk is where the player came in: FAIL.");
            }
        }
    }
}

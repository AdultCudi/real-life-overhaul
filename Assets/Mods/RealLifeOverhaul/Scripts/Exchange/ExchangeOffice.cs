using System;
using BAModAPI;
using UnityEngine;

namespace RealLifeOverhaul.Exchange
{
    /// <summary>
    /// The Exchange House's building and its desk at the door: the city's office tower at 13 10th Street, Lower Manhattan, claimed (never
    /// stood) and reserved from the start; meanwhile the largest free office of Lower Manhattan, else of any district, while a business or the
    /// player has the tower; back home when it frees. Looked for once a city load, then a few reads every five seconds, and one walk over the
    /// city every half minute while no building can hold it. COST: a counter a second; a few reads a fifth second; no search per frame.
    /// </summary>
    public sealed class ExchangeOffice
    {
        private readonly IModLogger _logger;
        private bool _failed;
        private bool _usable;
        private bool _held;     // a test holds the house away, as if no building could hold it
        private bool _none;     // the last search found no building: told once, looked for again, and quiet about the move when found
        private bool _homeSaid;
        private int _look;
        private int _waited;
        private int _homeIndex = -1;
        private CityBuildingController[] _homeOf;
        private CityBuildingController _home;

        public ExchangeOffice(IModLogger logger)
        {
            _logger = logger;
        }

        public bool Searched { get; private set; }

        /// <summary>True while the desk can be visited.</summary>
        public bool Usable => _usable && !_held;

        /// <summary>True when the house failed and stands down for the session.</summary>
        public bool Failed => _failed;

        /// <summary>True while a test holds the house away.</summary>
        public bool Held => _held;

        /// <summary>Why the desk is, or is not, the place papers are signed at (<see cref="ExchangeRules.Way"/>).</summary>
        public ExchangeWay Way => ExchangeRules.Way(Settings.ExchangeHouse, _failed, Building != null, _usable, _held);

        /// <summary>Test: the house held away (true), as if every building that could hold it were a player's, or given back.</summary>
        public void Hold(bool away)
        {
            _held = away;
        }

        /// <summary>Where the player stands to speak to the desk: in front of the door.</summary>
        public Vector3 Front { get; private set; }

        /// <summary>The house's building; null until found (it lights up on the city map: MapLinks).</summary>
        public CityBuildingController Building { get; private set; }

        public string Street { get; private set; } = string.Empty;
        public int Number { get; private set; }

        /// <summary>The address as the game writes it; empty until found.</summary>
        public string Name { get; private set; } = string.Empty;

        /// <summary>True while the house stands in its permanent building.</summary>
        public bool AtHome => Building != null && ExchangeRules.IsHome(Street, Number);

        /// <summary>Changes each time the house is chosen (for the map).</summary>
        public int Moves { get; private set; }

        public bool InReach(Vector3 player)
        {
            if (!Usable)
            {
                return false;
            }
            Vector3 offset = Front - player;
            return offset.y > -2f && offset.y < 2f && offset.x * offset.x + offset.z * offset.z < ExchangeCatalogue.ReachAtDoor * ExchangeCatalogue.ReachAtDoor;
        }

        /// <summary>Once a second: finds the building; then every five seconds moves off one a player took or a business opened in, or back home.</summary>
        public void Tick()
        {
            if (_failed)
            {
                return;
            }
            if (Searched && Building == null)
            {
                if (++_look < ExchangeCatalogue.LookAgainSeconds)
                {
                    return;
                }
                _look = 0;   // and looked for again below: a building may have been let go
                Searched = false;
            }
            else if (Searched)
            {
                if (++_look >= ExchangeCatalogue.LookEverySeconds)
                {
                    _look = 0;
                    Watch();
                }
                return;
            }
            try
            {
                Search();
            }
            catch (Exception e)
            {
                _failed = true;
                Searched = true;
                _usable = false;
                _logger?.Error(e);
                _logger?.Warn("Exchange: the house could not be set up after the error above; papers are signed in the apps.");
            }
        }

        // The house in its building: does it still serve, or has its permanent building freed?
        private void Watch()
        {
            string why = ExchangeGame.WhyNot(Building);
            bool back = !AtHome && _home != null && ExchangeGame.Serves(_home);
            if (why != null || back)
            {
                _logger?.Info("Exchange: the house's building, " + Name + ", " + (why != null ? "may no longer serve: " + why + "; the house moves to another."
                                  : "was meanwhile: " + ExchangeRules.HomeAddress(null) + " is free again; the house moves back for good."));
                Dispose();
                Building = null;
                Name = string.Empty;
                Searched = false;
            }
        }

        private void Search()
        {
            CityBuildingController[] buildings = ExchangeGame.City();
            if (buildings == null || buildings.Length == 0)
            {
                return;
            }
            FindHome(buildings);
            bool homeServes = _home != null && ExchangeGame.Serves(_home);
            Func<bool> others = ExchangeBridges.OthersPicked;
            if (!homeServes && others != null && !others() && ++_waited < ExchangeCatalogue.WaitForOthers)
            {
                return;   // the utilities office, the courthouse and the police stations choose first: the house is never one of them
            }
            int at = ExchangeRules.Pick(buildings.Length, _homeIndex, i => ExchangeGame.Serves(buildings[i]), i => ExchangeGame.InPreferred(buildings[i]),
                i => ExchangeGame.Sqm(buildings[i]), i => ExchangeGame.Street(buildings[i]), i => ExchangeGame.Number(buildings[i]), SpecialBuildings.Holds, out bool permanent);
            Searched = true;
            _waited = 0;
            if (at < 0)
            {
                if (!_none)
                {
                    _none = true;
                    _logger?.Warn("Exchange: no building could hold the Exchange House; papers are signed in the apps, and the house is looked for again every "
                                  + ExchangeCatalogue.LookAgainSeconds + " s.");
                }
                return;
            }
            // back after a spell with no house: the director tells the player the desk is open again, so the move is not told twice
            bool back = _none;
            _none = false;
            _look = 0;
            CityBuildingController picked = buildings[at];
            Building = picked;
            Moves++;
            Street = ExchangeGame.Street(picked);
            Number = ExchangeGame.Number(picked);
            Name = ExchangeGame.Address(picked);
            if (ExchangeGame.Front(picked, out Vector3 door))
            {
                Front = door;
                _usable = true;
            }
            Register(picked, back);
            Meta.Dev.Always(_logger, "Exchange: the house is inside " + Name + " (" + (permanent ? "its permanent building" : "meanwhile: " + ExchangeRules.HomeAddress(null)
                                     + " cannot serve") + "; " + ExchangeGame.Sqm(picked) + " sqm); "
                                     + (Usable ? "the desk is at the door." : "no pavement at its door: papers are signed in the apps."));
        }

        // The permanent building, looked for once a city list.
        private void FindHome(CityBuildingController[] buildings)
        {
            if (ReferenceEquals(buildings, _homeOf))
            {
                return;
            }
            _homeOf = buildings;
            _home = null;
            _homeIndex = -1;
            for (int i = 0; i < buildings.Length; i++)
            {
                if (ExchangeRules.IsHome(ExchangeGame.Street(buildings[i]), ExchangeGame.Number(buildings[i])))
                {
                    _home = buildings[i];
                    _homeIndex = i;
                    break;
                }
            }
            if (!_homeSaid)
            {
                _homeSaid = true;
                string line = "Exchange check (home): " + ExchangeRules.HomeAddress(null) + (_home == null ? " is not in this city" : " is in this city and "
                              + (ExchangeGame.Serves(_home) ? "may serve" : "cannot serve now: " + (ExchangeGame.WhyNot(_home) ?? "held by another claim"))) + ".";
                _logger?.Info(line);
            }
        }

        // The building on the game's card as the Exchange House, on BizMan's page, in the map's search and held from letting; then its check line.
        private void Register(CityBuildingController picked, bool back)
        {
            string[] tenants = { ExchangeText.T("reallife_xh_tenant_listings"), ExchangeText.T("reallife_xh_tenant_charters"), ExchangeText.T("reallife_xh_tenant_register") };
            bool filed = SpecialBuildings.Set(ExchangeCatalogue.HomeId, picked, SpecialKind.Civic, "reallife_xh_name", "reallife_xh_card_type", () => Settings.ExchangeHouse, tenants);
            SpecialBuildings.Facts(ExchangeCatalogue.HomeId, ExchangeText.SayCard);
            PlaceMoves.Chosen(ExchangeCatalogue.PlaceKey, null, null, Street, Number, Name, "reallife_xh_note_moved", "Exchange: the house", _logger, !back);
            Check(picked, filed, tenants.Length);
        }

        private void Check(CityBuildingController picked, bool filed, int tenants)
        {
            string name = SpecialBuildings.NameFor(picked);
            string type = SpecialBuildings.TypeKeyFor(picked);
            bool taken = SpecialBuildings.TakenBy(picked.buildingRegistration) != null;
            SpecialFacts page = SpecialBuildings.PageOf(picked.buildingRegistration, out string typeWords);
            string owner = page != null ? TakenPageRules.Owner(page, null) : null;
            string why = ExchangeRules.Registered(filed, name, type, taken, owner, SpecialBuildings.TenantsOf(picked) != null ? tenants : 0, tenants);
            string line = "Exchange check (house): " + Name + " is '" + (name ?? "?") + "' on the game's card ('" + (typeWords ?? "?") + "'), owned by '" + (owner ?? "?") + "', off the letting, with "
                          + tenants + " occupant(s) in the map's search: " + (why == null ? "PASS" : "FAIL (" + why + ")") + ".";
            if (why == null)
            {
                _logger?.Info(line);
            }
            else
            {
                _logger?.Warn(line);
            }
        }

        public void Dispose()
        {
            if (Building != null)
            {
                SpecialBuildings.Remove(ExchangeCatalogue.HomeId);
            }
            _usable = false;
        }
    }
}

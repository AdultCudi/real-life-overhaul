using System;
using System.Collections.Generic;
using Buildings.BuildingTypes.Shared.Dirtiness;
using Entities;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The game's own dirt on a client's floor: a list of the floor's cells, dirtied with the game's <c>SetDirtiness</c> and hung
    /// on the client's registration while the player is inside, so the game draws, mops and counts it. Never a rented business;
    /// the registration's own list is put back on leaving, at the end and during a save, so no job dirt is saved. Dirt lies only on
    /// cells the game's own click test says the mop can go to (<see cref="DirtReach"/>), chosen by <see cref="DirtRules"/>.
    /// </summary>
    public sealed class JobDirt
    {
        private const int CellsPerUnit = 6;         // dirty cells at most, for each unit of the job
        private const float CoverLeast = 0.25f;     // share of the floor that is dirty, at least...
        private const float CoverMost = 0.55f;      // ...and at most, before the cap on cells
        private const float StrengthBase = 55f;     // dirtiness of a cell in an eight-unit job, before its own spread
        private const float StrengthPerUnit = 4f;   // ...more for each unit above eight
        private const float Spread = 0.25f;         // each cell this much dirtier or cleaner than that, at random
        private const float Visible = BuildingCleanliness.DirtinessNeededToShowVisualDirt;

        private BuildingRegistration _registration;
        private List<DirtSpot> _original;           // what the registration held before the job's list went on it
        private List<DirtSpot> _spots;              // the job's list
        private int[] _order;                       // the dirty cells, middle of a patch first
        private bool _wanted;                       // the job wants its list on the registration
        private bool _inPlace;                      // ...and it is there now

        public bool InPlace => _inPlace;

        /// <summary>Cells the floor has, and how many of them were dirtied.</summary>
        public int Cells => _spots != null ? _spots.Count : 0;
        public int Dirtied => _order != null ? _order.Length : 0;

        /// <summary>The mean dirtiness of the cells that were dirtied, as laid.</summary>
        public float Mean { get; private set; }

        /// <summary>What the laying found of the floor's reach, for the job's log line: how many cells were asked and how many the mop cannot go to.</summary>
        public string ReachNote { get; private set; } = "";

        /// <summary>How many of the dirtied cells still show dirt (as the game draws it, 5 or more).</summary>
        public int Left
        {
            get
            {
                int left = 0;
                for (int k = 0; _order != null && k < _order.Length; k++)
                {
                    if (_spots[_order[k]].dirtiness >= Visible)
                    {
                        left++;
                    }
                }
                return left;
            }
        }

        /// <summary>The game's own cleanliness of the floor now, 0 to 100. Only while the list is in place.</summary>
        public float Cleanliness => _inPlace ? _registration.Cleanliness.GetCleanliness() : 100f;

        // True if the premises are somebody else's and the player is inside them.
        private bool Here()
        {
            return _registration != null && !_registration.RentedByPlayer && BuildingManager.IsInsideBuilding
                   && ReferenceEquals(InstanceBehavior<BuildingManager>.Instance.buildingRegistration, _registration);
        }

        /// <summary>Dirties the client's floor, <paramref name="units"/> sizing the job; false with the reason, nothing changed, if the game's dirt cannot be had.</summary>
        public bool Lay(BuildingRegistration registration, int units, System.Random dice, out string why)
        {
            why = null;
            if (registration == null || registration.RentedByPlayer)
            {
                why = registration == null ? "no registration" : "the premises are the player's own";
                return false;
            }
            BuildingManager manager = InstanceBehavior<BuildingManager>.Instance;
            if (manager == null || !BuildingManager.IsInsideBuilding || !ReferenceEquals(manager.buildingRegistration, registration))
            {
                why = "the player is not inside the client's premises";
                return false;
            }
            List<DirtSpot> cells = registration.dirtSpots != null && registration.dirtSpots.Count > 0
                ? registration.dirtSpots
                : BuildingCleanlinessHelper.GetDirtSpotsForBuilding(manager.building);
            if (cells == null || cells.Count < DirtRules.FewestCells)
            {
                why = "the floor has " + (cells == null ? 0 : cells.Count) + " cells";
                return false;
            }
            if (!HasFloorObject())
            {
                why = "no dirt spot object under the player";
                return false;
            }
            _registration = registration;
            _spots = new List<DirtSpot>(cells.Count);
            for (int i = 0; i < cells.Count; i++)
            {
                _spots.Add(new DirtSpot { x = cells[i].x, z = cells[i].z, dirtiness = 0f });
            }
            if (!Plan(Mathf.Max(1, units), dice, Reach(manager, cells), out why))
            {
                Discard();
                return false;
            }
            Adopt();
            if (!_inPlace)
            {
                why = "the list could not be put on the registration";
                Discard();
                return false;
            }
            Spoil(Mathf.Max(1, units), dice);
            Refresh();
            return true;
        }

        // The game's click test for the floor's cells, or null (said in the note) where it cannot be made: then every cell is taken as workable.
        private DirtReach Reach(BuildingManager manager, List<DirtSpot> cells)
        {
            DirtReach reach = null;
            string why = null;
            try
            {
                reach = DirtReach.For(manager, cells, out why);
            }
            catch (Exception e)
            {
                why = e.GetType().Name;
            }
            ReachNote = reach == null ? "the mop's reach was not tested (" + why + ")" : "";
            return reach;
        }

        // The floor objects the player stands on: the game's own cleaning finds a cell by the same ray.
        private static bool HasFloorObject()
        {
            Vector3 at = PlayerHelper.GetPosition();
            for (int i = 0; i < 5; i++)
            {
                Vector3 offset = i == 0 ? Vector3.zero : new Vector3(i < 3 ? 1.5f : -1.5f, 0f, i % 2 == 0 ? 1.5f : -1.5f);
                if (Physics.Raycast(new Ray(at + offset + Vector3.up, Vector3.down), out RaycastHit hit, 600f, LayerHelper.groundLayerMask)
                    && hit.collider.TryGetComponent<DirtSpotObject>(out _))
                {
                    return true;
                }
            }
            return false;
        }

        // Patches rather than cells, as spills are, so one click of the mop (it takes the cells round the one clicked) cleans several.
        // Only cells the player's click can act on are chosen; false with the reason if too few are. Nothing of the game is touched.
        private bool Plan(int units, System.Random dice, DirtReach reach, out string why)
        {
            why = null;
            int count = _spots.Count;
            int cap = Mathf.Max(DirtRules.FewestCells, units * CellsPerUnit);
            float cover = CoverLeast + (float)dice.NextDouble() * (CoverMost - CoverLeast);
            int cells = Mathf.Clamp(Mathf.RoundToInt(count * cover), DirtRules.FewestCells, Mathf.Min(cap, count));
            var x = new int[count];
            var z = new int[count];
            for (int i = 0; i < count; i++)
            {
                x[i] = _spots[i].x;
                z[i] = _spots[i].z;
            }
            var chosen = new int[cells];
            int picked = DirtRules.Pick(x, z, cells, Mathf.Max(2, cells / 5), dice, reach != null ? (Func<int, bool>)reach.CanMop : null, chosen,
                out int asked, out int refused);
            if (reach != null)
            {
                ReachNote = "the mop's reach was asked of " + asked + " cells and " + refused + " are out of it" + (reach.Faults > 0 ? " (" + reach.Faults + " could not be asked)" : "");
            }
            if (picked < DirtRules.FewestCells)
            {
                why = "only " + picked + " of the floor's " + count + " cells can be mopped (" + ReachNote + ")";
                return false;
            }
            _order = new int[picked];
            Array.Copy(chosen, _order, picked);
            return true;
        }

        // The chosen cells get their dirt, the game's own, from the middle of a patch out.
        private void Spoil(int units, System.Random dice)
        {
            float strength = StrengthBase + StrengthPerUnit * (units - 8);
            float total = 0f;
            BuildingCleanliness game = _registration.Cleanliness;
            for (int k = 0; k < _order.Length; k++)
            {
                float dirt = Mathf.Clamp(strength * (1f - Spread + 2f * Spread * (float)dice.NextDouble()), Visible + 5f, BuildingCleanliness.MaxDirtiness);
                game.SetDirtiness(_order[k], dirt);
                total += dirt;
            }
            Mean = total / _order.Length;
        }

        /// <summary>Puts the job's list on the client's registration (the player is inside) and has the floor redrawn.</summary>
        public void Adopt()
        {
            _wanted = _spots != null;
            Put();
        }

        private void Put()
        {
            if (_wanted && !_inPlace && Here())
            {
                _original = _registration.dirtSpots;   // whatever the game holds now: it may have made a new list on entering
                _registration.dirtSpots = _spots;
                _inPlace = true;
                Refresh();
            }
        }

        private void Pull()
        {
            if (_inPlace)
            {
                _inPlace = false;
                _registration.dirtSpots = _original;
                _original = null;
            }
        }

        /// <summary>The player has left or the job is over: the registration is as the game had it, and the floor is drawn from that.</summary>
        public void Release()
        {
            _wanted = false;
            bool was = _inPlace;
            Pull();
            if (was)
            {
                Refresh();
            }
        }

        /// <summary>The game is writing a save: the registration is as the game had it until <see cref="Resume"/>.</summary>
        public void Suspend()
        {
            Pull();
        }

        /// <summary>On the job's tick: puts the list back after a save; a flag test otherwise.</summary>
        public void Resume()
        {
            if (_wanted && !_inPlace)
            {
                Put();
            }
        }

        /// <summary>Everything let go: nothing of the job is left on the registration.</summary>
        public void Discard()
        {
            Release();
            _spots = null;
            _order = null;
            _registration = null;
        }

        /// <summary>The clock cleans a share of the dirt left: that many dirty cells go to nothing, the patches' middles first.</summary>
        public void Clean(float share)
        {
            if (_order == null)
            {
                return;
            }
            int dirty = 0;
            for (int k = 0; k < _order.Length; k++)
            {
                if (_spots[_order[k]].dirtiness > 0f)
                {
                    dirty++;
                }
            }
            int clean = share >= 1f ? dirty : Mathf.CeilToInt(Mathf.Clamp01(share) * dirty);
            BuildingCleanliness game = _inPlace ? _registration.Cleanliness : null;
            for (int k = 0; k < _order.Length && clean > 0; k++)
            {
                int cell = _order[k];
                if (_spots[cell].dirtiness <= 0f)
                {
                    continue;
                }
                if (game != null)
                {
                    game.SetDirtiness(cell, 0f);
                }
                else
                {
                    _spots[cell].dirtiness = 0f;
                }
                clean--;
            }
            Refresh();
        }

        /// <summary>Puts dirt back on the last <paramref name="share"/> of the dirtied cells at <paramref name="strength"/> of their mean; returns how many.</summary>
        public int Redo(float share, float strength)
        {
            if (_order == null || !_inPlace)
            {
                return 0;
            }
            int from = Mathf.Clamp(Mathf.FloorToInt(_order.Length * (1f - share)), 0, _order.Length - 1);
            float dirt = Mathf.Clamp(Mean * strength, Visible + 5f, BuildingCleanliness.MaxDirtiness);
            BuildingCleanliness game = _registration.Cleanliness;
            for (int k = from; k < _order.Length; k++)
            {
                game.SetDirtiness(_order[k], dirt);
            }
            Refresh();
            return _order.Length - from;
        }

        // The game's own redraw of the floor of the building the player is in.
        private void Refresh()
        {
            if (Here())
            {
                InstanceBehavior<BuildingManager>.Instance.UpdateDirtinessInCurrentBuilding();
            }
        }
    }
}

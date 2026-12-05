namespace RealLifeOverhaul
{
    /// <summary>
    /// The game's side of the breaks at a workplace's coffee machine and water cooler (<see cref="WorkBreakRules"/>): whether the
    /// player is at a workplace, and when the last cup and the last glass were had. Nothing is kept in the save: the game's own
    /// daily limit for energy from food and drink (in <see cref="CoffeeActivity"/> and <see cref="WaterActivity"/>) is the stop that
    /// a reload cannot undo. Cost: a few reads when asked, once a second by the director and when a break is started.
    /// </summary>
    public static class WorkBreaks
    {
        /// <summary>The building of the job the player holds, when they are inside it (Careers, through Wiring/CareersLinks); null: never.</summary>
        public static System.Func<bool> InJobBuilding;

        private const string Residential = "ba:buildingtype_residential";

        private static float _lastCoffee = -1f;   // game minutes at the last cup at work; negative for none
        private static float _lastWater = -1f;

        public static void Reset()
        {
            _lastCoffee = -1f;
            _lastWater = -1f;
        }

        /// <summary>True while the player is inside a business of their own, or the building of their job.</summary>
        public static bool AtWork()
        {
            if (!BuildingManager.IsInsideBuilding)
            {
                return false;
            }
            var manager = InstanceBehavior<BuildingManager>.Instance;
            if (manager == null || manager.building == null)
            {
                return false;
            }
            bool mine = GoingPublic.Mine(manager.buildingRegistration);
            System.Func<bool> job = InJobBuilding;
            return WorkBreakRules.Workplace(mine, manager.building.BuildingType == Residential, !mine && job != null && job());
        }

        /// <summary>Game minutes still to wait for the next one of this kind.</summary>
        public static int Left(BreakKind kind)
        {
            return WorkBreakRules.Left(kind, TimeHelper.NowInMinutes(), kind == BreakKind.Coffee ? _lastCoffee : _lastWater);
        }

        /// <summary>One was had just now.</summary>
        public static void Took(BreakKind kind)
        {
            if (kind == BreakKind.Coffee)
            {
                _lastCoffee = TimeHelper.NowInMinutes();
            }
            else
            {
                _lastWater = TimeHelper.NowInMinutes();
            }
        }
    }
}

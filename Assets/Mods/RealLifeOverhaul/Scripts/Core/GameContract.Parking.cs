namespace RealLifeOverhaul
{
    /// <summary>
    /// The game contract's line for the parked cars (Traffic/ParkedCarPools): the pools the game gives its parked cars back to, by the name of the car, so that a patrol car the mod
    /// parks can be put away like one of the game's where the game wants its place. The part and its member in this file alone.
    /// </summary>
    public static partial class GameContract
    {
        public static readonly GamePart ParkedCars = ContractBook.Part("parked_cars", "law", "the patrol cars parked in the streets and at the stations");

        // Filled by the game with its first parked car and emptied as a city opens (ParkingSimulator.ResetPool).
        public static readonly GameMember ParkedPools = Optional(StaticField(ParkedCars, Game, "Helpers.ParkingSimulator", "ParkedVehiclePools",
            "Dictionary<String,ObjectPool<GameObject>>"));
    }
}

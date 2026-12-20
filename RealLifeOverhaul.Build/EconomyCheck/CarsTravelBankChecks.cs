using System;
using System.Collections.Generic;
using RealLifeOverhaul;

// Faults of the player's cars, of travel and of the bank found in the review of December 2026. This file runs them all and
// holds those of the two lists a save keeps cars in: GameInstance.VehicleInstances for the city and privateDriverVehicleInstances
// for the private driver's garage. A drop-off moves a car from the first to the second under the same id and a hand-back moves
// it back, so a car missing from the first list alone is neither sold nor, when it comes back, new (Transport/VehicleCostRules.cs:
// OwnVehicleRules, asked of the save by Core/OwnVehicles.cs).
internal static partial class Program
{
    private static void CarsTravelBank()
    {
        int before = _run, failedBefore = _failed;
        OwnVehicleLookup();
        GarageKeepsWork();
        Console.WriteLine("  cars, travel and bank: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed");
    }

    // A vehicle as the rule sees one: told apart by its id.
    private sealed class ListedCar
    {
        public string Id;
    }

    // The shared question itself: found in either list, the same count through a drop-off and a hand-back, nothing for a car that is gone.
    private static void OwnVehicleLookup()
    {
        Func<ListedCar, string> id = car => car.Id;
        ListedCar van = new ListedCar { Id = "van" }, sedan = new ListedCar { Id = "sedan" }, coupe = new ListedCar { Id = "coupe" };
        var city = new List<ListedCar> { van, null, sedan };
        var driver = new List<ListedCar>();
        int had = OwnVehicleRules.Count(city, driver);
        Check(had == 3 && ReferenceEquals(OwnVehicleRules.Find(city, driver, id, "sedan"), sedan) && OwnVehicleRules.Among(driver, id, "sedan") == null,
            "own vehicles: a car in the city is found by its id past a missing entry, and is not the driver's");
        city.Remove(sedan);   // the drop-off, as the game does it: off one list and on the other
        driver.Add(sedan);
        Check(OwnVehicleRules.Count(city, driver) == had && OwnVehicleRules.Among(city, id, "sedan") == null && ReferenceEquals(OwnVehicleRules.Find(city, driver, id, "sedan"), sedan)
              && ReferenceEquals(OwnVehicleRules.Among(driver, id, "sedan"), sedan),
            "own vehicles: a car left with the private driver is still the player's, and the count of both lists is as it was");
        city.Add(sedan);      // and the hand-back
        driver.Remove(sedan);
        Check(OwnVehicleRules.Count(city, driver) == had && ReferenceEquals(OwnVehicleRules.Find(city, driver, id, "sedan"), sedan),
            "own vehicles: handed back, it is the same car and nothing was added");
        driver.Add(coupe);
        var seen = new List<ListedCar>();
        for (int i = 0; i < OwnVehicleRules.Count(city, driver); i++)
        {
            seen.Add(OwnVehicleRules.At(city, driver, i));
        }
        Check(seen.Count == 4 && ReferenceEquals(seen[0], van) && seen[1] == null && ReferenceEquals(seen[2], sedan) && ReferenceEquals(seen[3], coupe)
              && OwnVehicleRules.At(city, driver, -1) == null && OwnVehicleRules.At(city, driver, 4) == null,
            "own vehicles: a walk over both lists meets every vehicle once, the city's first, and nothing past either end");
        city.Remove(sedan);   // sold: in neither list
        Check(OwnVehicleRules.Find(city, driver, id, "sedan") == null && OwnVehicleRules.Count(city, driver) == 3, "own vehicles: a car that was sold is in neither list, and the count says so");
        Check(OwnVehicleRules.Find(null, driver, id, "coupe") != null && OwnVehicleRules.Find(city, null, id, "van") != null && OwnVehicleRules.Find<ListedCar>(null, null, id, "van") == null
              && OwnVehicleRules.Find(city, driver, id, null) == null && OwnVehicleRules.Find(city, driver, id, string.Empty) == null
              && OwnVehicleRules.Count<ListedCar>(null, null) == 0 && OwnVehicleRules.Count(null, driver) == 1 && ReferenceEquals(OwnVehicleRules.At(null, driver, 0), coupe),
            "own vehicles: a save with one of the lists missing, and an empty id, are answered and never thrown on");
        string own = ModSource(@"Core\OwnVehicles.cs");
        Check(Occurs(own, "(save.VehicleInstances, save.privateDriverVehicleInstances") == 3 && Occurs(own, "Among(save.privateDriverVehicleInstances, IdOf, id)") == 2
              && own.Contains("save.privateDriverVehicleInstances.Remove(car);"),
            "own vehicles: the mod's one lookup reads both of the save's lists, the city's first, and a car is taken from the driver off the driver's own");
    }

    // The custom shop's work on a car left with the driver: each save forgot every build whose car was not in the city, so the
    // work, its worth at a sale and its look were gone for good. A build goes only with a car that is in neither list.
    private static void GarageKeepsWork()
    {
        string save = Block(ModSource(@"Garage\GarageState.cs"), "public static void Save(");
        Check(Occurs(save, "!OwnVehicles.Has(vehicles, withDriver, pair.Key)") == 2 && Occurs(save, "Gone.Add(pair.Key);") == 2,
            "garage save: a car's build, and a hire, are forgotten only when the vehicle is in neither of the save's two lists");
        Check(ModSource(@"Garage\GarageDirector.cs").Contains("GarageState.Save(save.modData, save.VehicleInstances, save.privateDriverVehicleInstances);"),
            "garage save: the Garage writes its part of a save with the cars left with the private driver in hand");
        Check(Block(ModSource(@"Transport\CarGarage.cs"), "public static int Prune(").Contains("if (!OwnVehicles.Has(owned, lent, id))"),
            "garage save: the record of a car's service, wear and insurance asks the same question");
    }
}

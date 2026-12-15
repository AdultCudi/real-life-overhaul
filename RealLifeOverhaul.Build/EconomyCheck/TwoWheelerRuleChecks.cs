using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul;

// A player said scooters are off the traffic rules (10 Dec 2026): the police never see a rider run a red light or ride against the traffic, and a crash
// into a car at full speed costs nothing. The cause was a type test (a bicycle, the game's scooter and a motorbike are one vehicle with no fuel, which
// the game does not call a motor vehicle) and a cast (CrashConsequences hooked a CarController only). Now, with "Police stop you for riding as for
// driving" and "Two-wheeler crashes cost money and can injure you" on, a rider is policed and crashes as a driver does, by the rules of
// Traffic/TwoWheelerRules.cs: which offences a machine can commit, a bicycle's fine as a share of a car's, the pace a patrol car chases a motorbike
// at, the lighter machine's damages and the rider's lower injury speed. First the rules, then the places that use them. Offline: --two-wheelers.
internal static partial class Program
{
    private static readonly Wheels[] RiderKinds = { Wheels.None, Wheels.Scooter, Wheels.Bicycle, Wheels.Motorbike };

    private static void TwoWheelerRuleChecks()
    {
        TwoWheelerLooks();
        TwoWheelerMoney();
        TwoWheelerPace();
        TwoWheelerCrash();
        TwoWheelerSources();
        TwoWheelerOptions();
        TwoWheelerWords();
    }

    // ---------------------------------------------------------------- what a machine can be seen doing

    private static void TwoWheelerLooks()
    {
        Check(TwoWheelerRules.Of(false, 2) == Wheels.None && TwoWheelerRules.Of(false, 0) == Wheels.None && TwoWheelerRules.Of(true, 0) == Wheels.Scooter
              && TwoWheelerRules.Of(true, 1) == Wheels.Bicycle && TwoWheelerRules.Of(true, 2) == Wheels.Motorbike,
            "two-wheelers: a car is nothing with two wheels; the game's scooter is a scooter, the Garage's kind 1 a bicycle and 2 a motorbike");
        Check(TwoWheelerRules.Of(true, 7) == Wheels.Scooter && TwoWheelerRules.Of(true, -1) == Wheels.Scooter && TwoWheelerRules.Of(true, int.MaxValue) == Wheels.Scooter,
            "two-wheelers: a kind the Garage does not know is read as the game's plain scooter, the lightest reading");

        Offence[] driving = { Offence.RedLight, Offence.Speeding, Offence.Reckless, Offence.WrongSide, Offence.DrunkDriving };
        bool motorbike = true, car = true;
        foreach (Offence kind in OffenceKinds)
        {
            motorbike &= TwoWheelerRules.Looks(Wheels.Motorbike, kind);
            car &= TwoWheelerRules.Looks(Wheels.None, kind);
        }
        Check(motorbike && car, "two-wheelers: a motorbike is looked at for all five kinds at the wheel as a car is, and for the two on foot, which nobody on wheels is ever charged with");
        bool light = true;
        foreach (Wheels wheels in new[] { Wheels.Scooter, Wheels.Bicycle })
        {
            foreach (Offence kind in driving)
            {
                bool expected = kind != Offence.Speeding && kind != Offence.Reckless;
                light &= TwoWheelerRules.Looks(wheels, kind) == expected;
            }
        }
        Check(light, "two-wheelers: a bicycle and the game's scooter are looked at for a red light, riding against the traffic and drink, never for speeding or the pavement");

        // The switches: never one turned on that was off, and speeding and the pavement cleared for the two light machines only.
        bool never = true, exact = true, car2 = true;
        for (int mask = 0; mask < 128; mask++)
        {
            OffenceSwitches set = OffencesWith(mask);
            foreach (Wheels wheels in RiderKinds)
            {
                OffenceSwitches ridden = set.For(wheels);
                foreach (Offence kind in OffenceKinds)
                {
                    never &= !ridden.Allows(kind) || set.Allows(kind);
                    exact &= ridden.Allows(kind) == (set.Allows(kind) && TwoWheelerRules.Looks(wheels, kind));
                }
                car2 &= wheels != Wheels.None || (ridden.Driving == set.Driving && ridden.OnFoot == set.OnFoot && ridden.Any == set.Any);
            }
        }
        Check(never, "two-wheelers: the switches for a rider never turn on one the player switched off, in any of the 128 combinations and four kinds of vehicle");
        Check(exact, "two-wheelers: every switch for a rider is the player's switch and what the machine can be seen doing, no other");
        Check(car2, "two-wheelers: for a car the switches come back as they were");
        OffenceSwitches all = OffencesWith(127), none = OffencesWith(0);
        Check(all.For(Wheels.Bicycle).Driving && !all.For(Wheels.Bicycle).Speeding && !all.For(Wheels.Bicycle).Pavement && all.For(Wheels.Bicycle).RedLight && all.For(Wheels.Bicycle).WrongWay
              && !none.For(Wheels.Motorbike).Any && !none.For(Wheels.Bicycle).Driving,
            "two-wheelers: with every switch on a bicycle keeps the red light and the wrong way; with every switch off nothing is looked for on any vehicle");
        Check(OffencesWith(2 | 4).For(Wheels.Scooter).Driving == false && OffencesWith(2 | 4).For(Wheels.Motorbike).Driving,
            "two-wheelers: with only speeding and the pavement on, a scooter is looked at for nothing and the road map is not built for it, a motorbike is looked at for both");
        Check(TwoWheelerRules.WrongReach(Wheels.None) == 1.8f && TwoWheelerRules.WrongReach(Wheels.Scooter) == 2.4f && TwoWheelerRules.WrongReach(Wheels.Bicycle) == 2.4f
              && TwoWheelerRules.WrongReach(Wheels.Motorbike) == 2.4f, "two-wheelers: a car is in a lane within 1.8 m of its line, a rider within 2.4 m");
    }

    // ---------------------------------------------------------------- the fine

    private static void TwoWheelerMoney()
    {
        Check(TwoWheelerRules.Fine(Wheels.Bicycle, 250) == 100 && TwoWheelerRules.Fine(Wheels.Scooter, 320) == 130 && TwoWheelerRules.Fine(Wheels.Bicycle, 900) == 360
              && TwoWheelerRules.Fine(Wheels.Scooter, 180) == 70, "two-wheelers: a bicycle or a scooter pays 40 per cent of a car's fine, to the nearest ten (250 becomes 100, 320 becomes 130, 900 becomes 360)");
        Check(TwoWheelerRules.Fine(Wheels.None, 250) == 250 && TwoWheelerRules.Fine(Wheels.Motorbike, 900) == 900 && TwoWheelerRules.Fine(Wheels.Motorbike, 320) == 320,
            "two-wheelers: a car and a motorbike pay the whole fine");
        Check(TwoWheelerRules.Fine(Wheels.Bicycle, 5) == 10 && TwoWheelerRules.Fine(Wheels.Scooter, 1) == 10 && TwoWheelerRules.Fine(Wheels.Bicycle, 0) == 0
              && TwoWheelerRules.Fine(Wheels.Bicycle, -40) == -40, "two-wheelers: a fine is never under ten for a rider who owes one, and nothing owed stays nothing");
        Check(TwoWheelerRules.Fine(Wheels.Bicycle, 1000000) == 400000 && TwoWheelerRules.Fine(Wheels.Scooter, 640) == 260 && TwoWheelerRules.Fine(Wheels.Scooter, 645) == 260,
            "two-wheelers: a fine at today's prices is a share of that, whatever the price level has made it");
        bool whole = true;
        for (int fine = 10; fine <= 5000; fine += 10)
        {
            int cycle = TwoWheelerRules.Fine(Wheels.Bicycle, fine);
            whole &= cycle % 10 == 0 && cycle >= 10 && cycle <= fine && TwoWheelerRules.Fine(Wheels.Bicycle, fine) == cycle;
        }
        Check(whole, "two-wheelers: every share is a whole ten, at least ten, never more than the car's fine, and the same each time");
        Check(TwoWheelerRules.CycleShare == 0.4f, "two-wheelers: the share a bicycle pays is 40 per cent");
    }

    // ---------------------------------------------------------------- the patrol car's pace

    private static void TwoWheelerPace()
    {
        Check(Math.Abs(TwoWheelerRules.PaceKmh(Wheels.Motorbike, 150f) - 142.5f) < 0.01f && Math.Abs(TwoWheelerRules.PaceKmh(Wheels.Motorbike, 190f) - 180.5f) < 0.01f,
            "two-wheelers: after the two motorbikes the Garage sells a patrol car goes at 142 and 180 km/h, a twentieth under their top speed");
        Check(TwoWheelerRules.PaceKmh(Wheels.Motorbike, 100f) == 130f && TwoWheelerRules.PaceKmh(Wheels.Motorbike, 300f) == 200f && TwoWheelerRules.PaceKmh(Wheels.Motorbike, 1e9f) == 200f,
            "two-wheelers: a patrol car's pace is never under 130 or over 200 km/h, as after a tuned car");
        bool stock = true;
        foreach (Wheels wheels in new[] { Wheels.None, Wheels.Scooter, Wheels.Bicycle })
        {
            stock &= TwoWheelerRules.PaceKmh(wheels, 190f) == 83f && TwoWheelerRules.PaceMetres(wheels, 190f) == TwoWheelerRules.Stock;
        }
        Check(stock, "two-wheelers: after a bicycle or the game's scooter, and after a car, a patrol car goes at the stock 83 km/h whatever top speed was asked");
        Check(TwoWheelerRules.PaceKmh(Wheels.Motorbike, 0f) == 83f && TwoWheelerRules.PaceKmh(Wheels.Motorbike, -5f) == 83f && TwoWheelerRules.PaceKmh(Wheels.Motorbike, float.NaN) == 83f
              && TwoWheelerRules.PaceKmh(Wheels.Motorbike, float.PositiveInfinity) == 83f && TwoWheelerRules.PaceMetres(Wheels.Motorbike, float.NaN) == TwoWheelerRules.Stock,
            "two-wheelers: a motorbike whose top speed is not known, or no number, is chased at the stock pace");
        Check(Math.Abs(TwoWheelerRules.PaceMetres(Wheels.Motorbike, 150f) - 142.5f / 3.6f) < 0.001f, "two-wheelers: the pace in metres a second is the same figure");
    }

    // ---------------------------------------------------------------- a crash

    private static void TwoWheelerCrash()
    {
        Check(TwoWheelerRules.LiabilityRate(Wheels.None) == 2.5f && TwoWheelerRules.LiabilityRate(Wheels.Scooter) == 0.6f && TwoWheelerRules.LiabilityRate(Wheels.Bicycle) == 0.6f
              && TwoWheelerRules.LiabilityRate(Wheels.Motorbike) == 0.6f, "two-wheelers: a car's damages are its speed squared times 2.5, a rider's times 0.6");
        Check(TwoWheelerRules.InjuryFrom(Wheels.None) == 10f && TwoWheelerRules.InjuryFrom(Wheels.Scooter) == 7f && TwoWheelerRules.InjuryFrom(Wheels.Bicycle) == 7f
              && TwoWheelerRules.InjuryFrom(Wheels.Motorbike) == 7f, "two-wheelers: a driver is hurt from 10 m/s, a rider from 7 m/s");
        float car7 = VehicleCostRules.Liability(7f, TwoWheelerRules.LiabilityRate(Wheels.None), 150f, 3000f, 1000);
        float car14 = VehicleCostRules.Liability(14f, TwoWheelerRules.LiabilityRate(Wheels.None), 150f, 3000f, 1000);
        float car30 = VehicleCostRules.Liability(30f, TwoWheelerRules.LiabilityRate(Wheels.None), 150f, 3000f, 1000);
        Check(car7 == VehicleCostRules.Liability(7f, 2.5f, 150f, 3000f, 1000) && car14 == VehicleCostRules.Liability(14f, 2.5f, 150f, 3000f, 1000)
              && car30 == VehicleCostRules.Liability(30f, 2.5f, 150f, 3000f, 1000) && car7 == 150f && car14 == 490f && car30 == 2250f,
            "two-wheelers: a car's bill is what it was at 7, 14 and 30 m/s (150, 490 and 2250)");
        float rider = TwoWheelerRules.LiabilityRate(Wheels.Motorbike);
        float at7 = VehicleCostRules.Liability(7f, rider, 150f, 3000f, 1000), at45 = VehicleCostRules.Liability(12.5f, rider, 150f, 3000f, 1000);
        float at100 = VehicleCostRules.Liability(100f / 3.6f, rider, 150f, 3000f, 1000), at190 = VehicleCostRules.Liability(190f / 3.6f, rider, 150f, 3000f, 1000);
        Check(at7 == 150f && at45 == 150f && at100 > 440f && at100 < 480f && at190 > 1600f && at190 < 1750f && at190 < 3000f,
            "two-wheelers: a rider at the scooter's 45 km/h pays the least, a motorbike at 100 km/h about 460 and at 190 km/h about 1,670, under the most");
        bool rising = true;
        float last = 0f;
        for (float speed = 0f; speed <= 80f; speed += 0.5f)
        {
            float bill = VehicleCostRules.Liability(speed, rider, 150f, 3000f, 1000);
            rising &= bill >= last && bill >= 150f && bill <= 3000f && bill <= VehicleCostRules.Liability(speed, 2.5f, 150f, 3000f, 1000);
            last = bill;
        }
        Check(rising && VehicleCostRules.Liability(float.NaN, rider, 150f, 3000f, 1000) == 150f && VehicleCostRules.Liability(float.PositiveInfinity, rider, 150f, 3000f, 1000) == 3000f,
            "two-wheelers: a rider's bill grows with the speed, is never under the least or over the most, never more than a car's for the same speed, and no number is the least");
        string crash = ModSource(@"Traffic\CrashConsequences.cs");
        Check(crash.Contains("private const float SeriousSpeed = 14f;") && crash.Contains("private const float HospitalSpeed = 17f;") && crash.Contains("internal const float LiabilitySpeed = 7f;"),
            "two-wheelers: the speed a crash counts from, the serious one and the one that always means hospital are the same for a car and a rider");
        Check(TwoWheelerRules.Settling(0f) && TwoWheelerRules.Settling(1.49f) && !TwoWheelerRules.Settling(1.5f) && !TwoWheelerRules.Settling(60f) && TwoWheelerRules.MountGrace > 0f && TwoWheelerRules.MountGrace <= 3f
              && crash.Contains("if (TwoWheelerRules.Settling(Time.unscaledTime - _hookedAt))") && crash.Contains("_hookedAt = car is CarController ? -100f : Time.unscaledTime;")
              && InOrder(Block(crash, "private void OnCollision(Collision collision)"), "TwoWheelerRules.Settling(", "CarContacts.Judge(collision, _hookedCar.transform)"),
            "two-wheelers: the first 1.5 seconds after a bike is taken are the bike settling (a mount's jolt, a push out of a rack), so no contact then counts as a crash, and a car's are heard at once");
        Check(TwoWheelerRules.InjuryFrom(Wheels.Scooter) <= 12.5f && TwoWheelerRules.InjuryFrom(Wheels.Scooter) < 14f,
            "two-wheelers: the game's scooter at its limiter (12.5 m/s) hurts its rider and never reaches the serious speed");
        Check(!TwoWheelerRules.Rides(false, false) && TwoWheelerRules.Rides(true, false) && TwoWheelerRules.Rides(false, true) && TwoWheelerRules.Rides(true, true),
            "two-wheelers: the tow and the patrol car's pace for a rider belong to the rider's options and are as they were with both off");
        bool ends = true;
        foreach (Wheels wheels in RiderKinds)
        {
            ends &= TwoWheelerRules.StopEnds(wheels, true) == false && TwoWheelerRules.StopEnds(wheels, false) == (wheels != Wheels.None);
        }
        Check(ends, "two-wheelers: switching the rider's option off ends a stop that began on a rider, never one that began in a car, and never while it is on");
    }

    // ---------------------------------------------------------------- where the rules are used

    private static void TwoWheelerSources()
    {
        string attention = ModSource(@"Crime\PoliceAttention.cs"), stop = ModSource(@"Crime\PoliceAttention.Stop.cs"), rules = ModSource(@"Traffic\TwoWheelerRules.cs");
        string offences = ModSource(@"Crime\PlayerOffences.cs"), watch = ModSource(@"Crime\CityWatch.cs"), links = ModSource(@"Wiring\Wiring.PoliceLinks.cs");
        string licences = ModSource(@"Licences\Driving\DrivingEnforcement.cs"), tow = ModSource(@"Driving\VehicleTow.cs"), strikes = ModSource(@"Ragdoll\CarStrikes.cs");
        string crash = ModSource(@"Traffic\CrashConsequences.cs"), pace = ModSource(@"Traffic\PursuitPace.cs"), reckless = ModSource(@"Traffic\Reckless\RecklessDrivers.Hits.cs");
        Check(rules.Length > 0 && attention.Length > 0 && stop.Length > 0 && crash.Length > 0 && licences.Length > 0, "two-wheelers: the files are found");
        Check(!Regex.IsMatch(rules, @"\busing UnityEngine|\bVector3\b|\bMathf\b|\bGameObject\b|\bRigidbody\b") && !Regex.IsMatch(rules, @"\b(Update|LateUpdate|FixedUpdate)\s*\("),
            "two-wheelers: the rules are game-free and nothing of them runs in a frame");

        // The look: a rider is a driver only with the option on, by the vehicle's class; a car is as it was.
        string lookup = Between(attention, "private void Lookup()", "private OffenceSwitches Switches()");
        Check(lookup.Contains("bool riding = vehicle is ScooterController && Settings.TwoWheelerOffences;")
              && lookup.Contains("(vehicle.vehicleType.IsMotorVehicle || riding)") && lookup.Contains("_wheels = riding ? CityWatch.WheelsOf(vehicle) : Wheels.None;")
              && lookup.Contains("_wheels = Wheels.None;"), "two-wheelers: a rider is taken for a driver only while the option is on, what they ride is read once for each vehicle, and not riding clears it");
        Check(lookup.Contains("RereadWheels(vehicle);") && lookup.Contains("if (_wheels != Wheels.Scooter || vehicle == null || _body == null || _body.gameObject != vehicle.gameObject)")
              && lookup.Contains("_offences.Reach = TwoWheelerRules.WrongReach(now);") && Between(stop, "private void Summon(", "_stopWheels = _wheels;").Contains("RereadWheels();"),
            "two-wheelers: a motorbike read as the plain scooter before the Garage had loaded is asked again at the next lookup and when a stop begins");
        Check(Between(attention, "private void Tick(float now)", "private bool DropGoneBody()").Contains("Pursuing && TwoWheelerRules.StopEnds(_stopWheels, Settings.TwoWheelerOffences)")
              && Between(attention, "private void Tick(float now)", "private bool DropGoneBody()").Contains("Clear();"),
            "two-wheelers: switching the rider's option off during a stop calls the patrol car off, it is no arrest");
        Check(Regex.Matches(attention, @"ScooterController").Count == 1, "two-wheelers: the police look names the game's scooter class once, in the one test above");
        string detect = Between(attention, "private void Detect(float now)", "private bool Seen(");
        Check(detect.Contains("OffenceSwitches on = Switches();") && detect.Contains("_offences.Driving(_body, now, on)") && detect.Contains("Careers.PoliceRules.CallExcuses(CityWatch.OnCallNow, offence == Offence.Speeding, offence == Offence.RedLight)")
              && Regex.IsMatch(detect, @"if \(DropGoneBody\(\)\)\s*\{\s*return;"), "two-wheelers: the first sighting reads the switches for what is ridden and keeps the literal lines other checks hold");
        Check(attention.Contains("return _driving ? Settings.Offences.For(_wheels) : Settings.Offences;") && stop.Contains("_offences.Driving(_body, now, Switches())"),
            "two-wheelers: the extra offences booked during a stop read the same switches");
        Check(stop.Contains("_stopWheels = _wheels;") && stop.Contains("_fine += TwoWheelerRules.Fine(_stopWheels, FineFor(offence));") && Regex.IsMatch(stop, @"int fleeing = TwoWheelerRules\.Fine\(_stopWheels,\s*Mathf\.Min\(CrimeLaw\.FleeingMost"),
            "two-wheelers: the fine, and the fine for running, are the machine's share, fixed when the stop began");
        Check(stop.Contains("PullOverKey(_first, _stopWheels)") && stop.Contains("TicketKey(_first, _stopWheels)") && stop.Contains("\"reallife_crime_pullover_drunk_bike\"") && stop.Contains("\"reallife_crime_ticket_drunk_bike\"")
              && stop.Contains("\"reallife_crime_stop_escaped_bike\"") && stop.Contains("\"reallife_crime_stop_dodged_bike\""), "two-wheelers: the texts that say car have a rider's own, chosen by what was ridden when the stop began");
        Check(offences.Contains("public float Reach = TwoWheelerRules.CarWrongReach;") && offences.Contains("speed > 10f && distance < Reach && Vector3.Dot") && attention.Contains("_offences.Reach = TwoWheelerRules.WrongReach(_wheels);"),
            "two-wheelers: the wrong-way look reaches as far as the machine's rule says, set when the vehicle changes");
        Check(stop.Contains("why = !_driving && RidingWithOptionOff() ? TestRefusal.FeatureOff") && stop.Contains("\"reallife_test_refused_not_driving_or_riding\"")
              && stop.Contains("!Settings.TwoWheelerOffences && gm != null && gm.selectedVehicle is ScooterController"),
            "two-wheelers: the test stop says the option is why on a ride with it off, and asks for a car or a ride, not a car alone, when nobody is driving");
        Check(stop.Contains("wheels == Wheels.None ? \"reallife_crime_pullover_wrongside\" : \"reallife_crime_pullover_wrongside_bike\"") && stop.Contains("\"reallife_crime_pullover_reckless_bike\"")
              && stop.Contains("\"reallife_crime_ticket_wrongside_bike\"") && stop.Contains("\"reallife_crime_ticket_reckless_bike\"") && stop.Contains("\"reallife_crime_ticket_crash_bike\""),
            "two-wheelers: the wrong-way, pavement and crash-bill lines say riding for a rider");

        // The bridges, and nothing from Crime to the Garage but through them.
        Check(watch.Contains("public static System.Func<VehicleController, int> TwoWheelerOf;") && watch.Contains("public static System.Func<VehicleController, float> TwoWheelerTopKmh;")
              && watch.Contains("TwoWheelerRules.Of(true, TwoWheelerOf != null ? TwoWheelerOf(vehicle) : 0)") && !watch.Contains("GarageBridges") && !watch.Contains("BikeCatalogue"),
            "two-wheelers: Crime asks which two-wheeler and how fast through two bridges of its own and names nothing of the Garage");
        Check(links.Contains("CityWatch.TwoWheelerOf = GarageBridges.TwoWheelerKind;") && links.Contains("CityWatch.TwoWheelerTopKmh = GarageBridges.TopKmhOf;")
              && links.Contains("CityWatch.TwoWheelerOf = null;") && links.Contains("CityWatch.TwoWheelerTopKmh = null;")
              && ModSource(@"Garage\GarageState.cs").Contains("public static float TopKmhOf(VehicleController vehicle)"), "two-wheelers: both bridges are set when the city loads, taken down when it unloads, and the Garage answers them");
        Check(ModSource(@"..\..\..\..\docs\reference\wiring.md").Contains("CityWatch.TwoWheelerOf"), "two-wheelers: the wiring page lists the bridges");

        // The licence: points only for a vehicle that needs one.
        Check(licences.Contains("Settings.LicencePoints && !PoliceAttention.StopWasLightRider") && licences.Contains("Settings.LicencePoints && !PolicePursuit.LightRider")
              && !licences.Contains("RidingWithoutLicence") && licences.Contains("Licences.Law.Record(\"hit_and_run\", arrested: true);"),
            "two-wheelers: a stop on a bicycle or the game's scooter books no points, after an offence or a hit-and-run, and the hit-and-run still goes on the record; a car and a motorbike are as before");

        // The pursuit's pace.
        Check(pace.Contains("TwoWheelerRules.PaceMetres(CityWatch.WheelsOf(scooter), CityWatch.TopKmhOf(scooter))") && pace.Contains("public const float Stock = TwoWheelerRules.Stock;")
              && pace.Contains("public const float Share = TwoWheelerRules.PaceShare;") && pace.Contains("quarry.GetComponent<ScooterController>()"),
            "two-wheelers: the patrol car's pace after a rider comes from the rules, with one component read for each car sent, and the car's own constants are the rules'");
        Check(pace.Contains("TwoWheelerRules.Rides(Settings.TwoWheelerOffences, Settings.TwoWheelerCrashes) ? quarry.GetComponent<ScooterController>() : null"),
            "two-wheelers: with both rider options off the patrol car's pace after a motorbike is the stock one, as it was");

        // Left behind.
        string left = Between(tow, "public static VehicleInstance LeftBehind(", "public static void BringNear(VehicleInstance instance, Vector3 near, bool insured = true)");
        Check(left.Contains("if (driven is ScooterController && TwoWheelerRules.Rides(Settings.TwoWheelerOffences, Settings.TwoWheelerCrashes))")
              && left.IndexOf("driven is ScooterController", StringComparison.Ordinal) < left.IndexOf("WhoseCar.BringLater(", StringComparison.Ordinal)
              && Regex.IsMatch(left, @"driven is ScooterController && [^\n]*\)\s*\{[^}]*return null;"), "two-wheelers: a scooter, bicycle or motorbike is never sent to a car's parking space after a hospital stay or custody");

        // The crash.
        Check(crash.Contains("Settings.TwoWheelerCrashes && selected is ScooterController") && Regex.Matches(crash, @"ScooterController").Count == 1,
            "two-wheelers: a crash hooks the game's scooter class only with its option on, and the class is named once");
        Check(Regex.Matches(crash, @"Guard\.Listener<Collision>\(OnCollision\)").Count == 1 && crash.Contains("physics.onCollision.AddListener(_onCollision);")
              && crash.Contains("CarContacts.Judge(collision, _hookedCar.transform)") && crash.Contains("_hookedNwh.onCollision.RemoveListener(_onCollision);"),
            "two-wheelers: the vehicle's collisions are listened to through one guarded listener made once, judged by CarContacts.Judge, and taken off again");
        Check(crash.Contains("TwoWheelerRules.LiabilityRate(_wheels)") && crash.Contains("speed >= TwoWheelerRules.InjuryFrom(_wheels)") && crash.Contains("private void Apply(float speed, VehicleComponent struck, bool hitTraffic, string hit)")
              && Regex.Matches(crash, @"private void Update\(").Count == 1 && Regex.Matches(crash, @"Apply\(").Count >= 3,
            "two-wheelers: the damages and the injury speed are the machine's, one Apply decides a crash for a real hit and for the test button, and no new frame method");
        string hook = Between(crash, "private void Hook(VehicleController car)", "private void OnDestroy()");
        Check(hook.IndexOf("_hookedCar = car;", StringComparison.Ordinal) >= 0 && hook.IndexOf("_hookedCar = car;", StringComparison.Ordinal) < hook.IndexOf("if (physics == null)", StringComparison.Ordinal)
              && Between(crash, "private void OnUpdate()", "private void Hook(VehicleController car)").Contains("if (car == _hookedCar)"),
            "two-wheelers: a vehicle with no physics component to listen to is taken as hooked all the same, so the frame does not look again for as long as it is ridden");
        Check(crash.Contains("_wheels = CityWatch.WheelsOf(_hookedCar);   // asked again here") && crash.Contains("_wheels = _hookedCar != null ? CityWatch.WheelsOf(_hookedCar) : Wheels.None;"),
            "two-wheelers: what the player rides is asked again when a crash comes, not only when they got on");
        Check(crash.Contains("LastCrash = _wheels;") && Between(crash, "private static int Covered(int liability)", "\n    }").Contains("cover == null || LastCrash != Wheels.None"),
            "two-wheelers: a rider's crash is never on a car's insurance record, and no policy is asked about it");
        Check(strikes.Contains("(!_twoWheeler || Settings.TwoWheelerCrashes)") && strikes.Contains("public bool PlayerIsTwoWheeler => _driving && _body != null && _twoWheeler;")
              && reckless.Contains("CarStrikes.Instance.PlayerIsTwoWheeler ? \"reallife_streets_crash_player_bike\" : \"reallife_streets_crash_player\""),
            "two-wheelers: a reckless car meets a rider only with the crash option on, and says it ran into the rider");
    }

    // ---------------------------------------------------------------- options, tests, Guide

    private static void TwoWheelerOptions()
    {
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), list = ModSource(@"Meta\FeatureList.cs");
        Check(settings.Contains("public const string TwoWheelerOffencesId = \"offence_two_wheelers\";") && settings.Contains("public const string TwoWheelerCrashesId = \"crash_two_wheelers\";")
              && settings.Contains("public static bool TwoWheelerOffences = true;") && settings.Contains("public static bool TwoWheelerCrashes = true;")
              && settings.Contains("TwoWheelerOffences = Bool(modId, TwoWheelerOffencesId, TwoWheelerOffences);") && settings.Contains("TwoWheelerCrashes = Bool(modId, TwoWheelerCrashesId, TwoWheelerCrashes);"),
            "two-wheelers: both options exist, are on by default, and are read with the others");
        Check(!Regex.IsMatch(Between(settings, "internal static readonly string[] OffenceIds", "};"), @"TwoWheeler"), "two-wheelers: the eight offence options an older switch seeds are still eight");
        Check(mod.Contains("AddToggle(Settings.TwoWheelerOffencesId, \"reallife_offence_two_wheelers\", Settings.TwoWheelerOffences,")
              && mod.Contains("AddToggle(Settings.TwoWheelerCrashesId, \"reallife_crash_two_wheelers\", Settings.TwoWheelerCrashes,")
              && mod.Contains("AddButton(\"reallife_test_crash_two_wheeler\", () => CrashConsequences.Instance?.TestCrash())"), "two-wheelers: both options and the test button are on the options page");
        Check(tree.Contains(".Opts(\"offence_two_wheelers\")") && tree.Contains(".Opt(\"crash_two_wheelers\", \"crash_consequences\")"),
            "two-wheelers: the rider's offence option stands with the other offences, the crash option in the streets' section needing the crashes' own");
        Check(list.Contains(".Preset(Settings.TwoWheelerOffencesId, 0, 1, 1)") && list.Contains(".Preset(Settings.TwoWheelerCrashesId, 0, 1, 1)")
              && list.Contains("\"reallife_test_crash_two_wheeler\", ") && list.Contains(".Fact(\"two_wheeler_share\"") && list.Contains(".Fact(\"two_wheeler_injury\""),
            "two-wheelers: both are off in the Relaxed preset and on in the others, the crash test is listed, and the Guide's two figures are filled");
        string meta = ModSource(@"..\..\..\..\docs\features\meta.md");
        Check(meta.Contains("| `offence_two_wheelers` | off | on | on | on |") && meta.Contains("| `crash_two_wheelers` | off | on | on | on |"), "two-wheelers: the presets' page lists both");
        // With the option off the game is as it was: the look names the option, the crash hook names its own, and the strike's box answers as before.
        Check(ModSource(@"Crime\PoliceAttention.cs").Contains("Settings.TwoWheelerOffences") && ModSource(@"Traffic\CrashConsequences.cs").Contains("Settings.TwoWheelerCrashes")
              && ModSource(@"Ragdoll\CarStrikes.cs").Contains("Settings.TwoWheelerCrashes"), "two-wheelers: with an option off its part is as it was");
    }

    private static void TwoWheelerWords()
    {
        Dictionary<string, string> en = EnglishOf();
        string[] keys =
        {
            "reallife_offence_two_wheelers", "reallife_opt_tip_offence_two_wheelers", "reallife_crash_two_wheelers", "reallife_opt_tip_crash_two_wheelers", "reallife_crime_pullover_drunk_bike",
            "reallife_crime_ticket_drunk_bike", "reallife_crime_stop_escaped_bike", "reallife_crime_stop_dodged_bike", "reallife_streets_crash_player_bike", "reallife_test_crash_two_wheeler",
            "reallife_test_refused_not_riding", "reallife_crime_pullover_wrongside_bike", "reallife_crime_pullover_reckless_bike", "reallife_crime_ticket_reckless_bike",
            "reallife_crime_ticket_wrongside_bike", "reallife_crime_ticket_crash_bike", "reallife_test_refused_not_driving_or_riding"
        };
        bool present = true, style = true, length = true;
        foreach (string key in keys)
        {
            present &= en.TryGetValue(key, out string text) && text.Length > 0;
            text = text ?? string.Empty;
            style &= !text.Contains("—") && !text.Contains("–") && !text.Contains(" - ") && !text.Contains("!") && !text.Contains(";");
            length &= text.Length <= 240;
        }
        Check(present, "two-wheelers: its seventeen English texts are there");
        Check(style && length, "two-wheelers: none has a dash, an exclamation mark or a semicolon, and none is over 240 characters");
        en.TryGetValue("reallife_offence_two_wheelers", out string offence);
        en.TryGetValue("reallife_crash_two_wheelers", out string crashLabel);
        en.TryGetValue("reallife_opt_tip_offence_two_wheelers", out string tipOffence);
        en.TryGetValue("reallife_opt_tip_crash_two_wheelers", out string tipCrash);
        Check(offence.Split(' ').Length <= 9 && offence.Length <= 60 && crashLabel.Split(' ').Length <= 9 && crashLabel.Length <= 60
              && tipOffence.Split(' ').Length <= 32 && tipOffence.Length <= 190 && tipCrash.Split(' ').Length <= 32 && tipCrash.Length <= 190,
            "two-wheelers: the labels are at most nine words and 60 characters, the tips at most 32 words and 190 characters");
        Check(!en["reallife_crime_pullover_drunk_bike"].Contains("your car") && !en["reallife_crime_stop_escaped_bike"].Contains("your car") && !en["reallife_crime_stop_dodged_bike"].Contains("your car")
              && !en["reallife_crime_stop_dodged_bike"].Contains("plate") && !en["reallife_streets_crash_player_bike"].Contains("your car") && en["reallife_crime_ticket_drunk_bike"].Contains("{amount}"),
            "two-wheelers: a rider's lines never say it is their car or their plate, and the ticket has its amount");
        Check(en["reallife_test_crime_stop"] == "Get pulled over while riding or driving", "two-wheelers: the stop test says it works on a ride");
        Check(!en["reallife_crime_pullover_wrongside_bike"].Contains("driving") && !en["reallife_crime_pullover_reckless_bike"].Contains("driving") && !en["reallife_crime_ticket_wrongside_bike"].Contains("driving")
              && !en["reallife_crime_ticket_reckless_bike"].Contains("driving") && !en["reallife_crime_ticket_crash_bike"].Contains("driving")
              && en["reallife_crime_ticket_wrongside_bike"].Contains("{amount}") && en["reallife_crime_ticket_reckless_bike"].Contains("{amount}") && en["reallife_crime_ticket_crash_bike"].Contains("{amount}")
              && en["reallife_test_refused_not_driving_or_riding"].Contains("riding"), "two-wheelers: a rider's wrong-way, pavement and crash-bill lines say riding and keep their amount");
        Check(en["reallife_guide_traffic"].Contains("A bike of your own stays where it stopped: <b>My vehicles</b> brings it back.") && en["reallife_guide_traffic"].Contains("A scooter hired from a stand stays too"),
            "two-wheelers: the Guide says My vehicles brings back a bike of the player's own, and a scooter hired from a stand is not on that list");
        string crime = en["reallife_guide_crime"], traffic = en["reallife_guide_traffic"], garage = en["reallife_guide_garage"], licences = en["reallife_guide_licences"];
        Check(crime.Contains("{two_wheeler_share}") && crime.Contains("<b>" + en["reallife_offence_two_wheelers"] + "</b>") && crime.Contains("A bicycle or a scooter on the pavement is never an offence")
              && traffic.Contains("{two_wheeler_injury}") && traffic.Contains("<b>" + en["reallife_crash_two_wheelers"] + "</b>") && garage.Contains("a rider is policed as a driver is")
              && licences.Contains("puts none on your licence"), "two-wheelers: the Guide's four pages say what a rider is stopped for, what it costs, the limit and the switches by their names");
    }
}

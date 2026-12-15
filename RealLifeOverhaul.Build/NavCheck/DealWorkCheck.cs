using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul;

// Work ordered with a car at the game's dealership (Garage/DealWorkRules.cs with Garage/GarageCatalogue.cs, Garage/GarageFit.cs and Driving/CarModel.cs): what the
// order costs is what the shop would charge, what a new car does with the parts is what the model says it does, a showcase car is told from the body the shop's
// table describes before anything is fitted on it, and the new car is the one id the save did not hold before the press. The rules have no game types; the money,
// the panel and the sources are held by EconomyCheck's --deal-work.
internal static partial class Program
{
    private static readonly CarKind[] DealKinds =
    {
        CarKind.Economy, CarKind.Saloon, CarKind.Luxury, CarKind.Sports, CarKind.Utility, CarKind.Van, CarKind.Truck
    };

    private static void DealWorks()
    {
        string scripts = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        DealWorkOffered();
        DealWorkBills();
        DealWorkFigures(scripts);
        DealWorkModel();
        DealWorkFrames();
        DealWorkNewCars();
        DealWorkStands(scripts);
    }

    private static void DealWorkOffered()
    {
        Check(DealWorkRules.Offer(true, CarKind.Economy) && DealWorkRules.Offer(true, CarKind.Truck) && !DealWorkRules.Offer(true, CarKind.Untouched)
              && !DealWorkRules.Offer(false, CarKind.Saloon) && !DealWorkRules.Offer(false, CarKind.Untouched), "deal work: a motor car of a kind the shop works on is offered work, a scooter, a hand truck or a boat is not");
        var traits = new CarTraits(true, false, 70, 8, false, 1200f);
        Check(!DealWorkRules.Offer(true, CarCatalogue.For("ba:vehicletype_electricscooter", new CarTraits(true, false, 45, 0, false, 40f)).Kind)
              && DealWorkRules.Offer(true, CarCatalogue.For("ba:vehicletype_bima320", traits).Kind), "deal work: the game's scooter is left alone and a family saloon is offered work by the catalogue's own kind");
    }

    // ---- the bill: the shop's own price of turning a stock car into the build.
    private static void DealWorkBills()
    {
        Check(DealWorkRules.Bill(null, CarKind.Saloon) == 0 && DealWorkRules.Bill(new GarageBuild(), CarKind.Saloon) == 0, "deal work: no work costs nothing");
        var builds = new List<GarageBuild>();
        builds.Add(new GarageBuild { Paint = 0xF4F4F2 });                                 // a chart colour
        builds.Add(new GarageBuild { Paint = 0x123456 });                                 // a mixed one
        builds.Add(new GarageBuild { Finish = PaintFinish.Pearl });
        builds.Add(new GarageBuild { Paint = 0x2E3033, Finish = PaintFinish.Matte, Lamps = LampTint.Ice, Glow = 0xFF2D95 });
        builds.Add(new GarageBuild { Spoiler = true, Rack = true, Bar = true });
        builds.Add(new GarageBuild { Rack = true, RoofCargo = true });
        builds.Add(new GarageBuild { Wheels = "wheel_mesh" });
        for (int s = 0; s < GarageCatalogue.Slots; s++)
        {
            var b = new GarageBuild();
            foreach (PartDef part in GarageCatalogue.Parts)
            {
                if ((int)part.Slot == s)
                {
                    b.Parts[s] = part.Id;
                    builds.Add(b.Copy());
                }
            }
        }
        var full = new GarageBuild { Paint = 0x0C0D0E, Finish = PaintFinish.Metallic, Lamps = LampTint.Warm, Glow = 0x00B4FF, Spoiler = true, Rack = true, RoofCargo = true, Bar = true, Wheels = "wheel_5spoke" };
        foreach (PartDef part in GarageCatalogue.Parts)
        {
            full.Parts[(int)part.Slot] = part.Id;
        }
        builds.Add(full);
        bool same = true, positive = true, cheaper = true;
        foreach (CarKind kind in DealKinds)
        {
            foreach (GarageBuild b in builds)
            {
                int bill = DealWorkRules.Bill(b, kind);
                int shop = GarageCatalogue.Price(new GarageBuild(), b, kind, b.Paint < 0 || GarageCatalogue.InPalette(b.Paint));
                same &= bill == shop;
                positive &= bill > 0;
            }
        }
        Check(same, "deal work: the bill is the shop's own price from a stock car, on every kind of car and for " + builds.Count + " builds (paint, finish, lamps, underglow, parts, wheels, every part of every slot, a full build)");
        Check(positive, "deal work: every choice the shop sells costs something when ordered");
        foreach (CarKind kind in DealKinds)
        {
            cheaper &= DealWorkRules.Bill(new GarageBuild { Paint = 0xF4F4F2 }, kind) < DealWorkRules.Bill(new GarageBuild { Paint = 0x123456 }, kind);
        }
        Check(cheaper, "deal work: a mixed colour costs more than a chart colour, as at the shop's own pages");
        Check(DealWorkRules.Bill(full, CarKind.Luxury) > DealWorkRules.Bill(full, CarKind.Economy), "deal work: the same build costs more on a dearer body, as at the shop");

        // The verdict: the first reason that stops an order.
        Check(DealWorkRules.Verdict(false, true, false, 1000000, 1000, 100) == DealVerdict.Off && DealWorkRules.Verdict(true, false, false, 1000000, 1000, 100) == DealVerdict.NotACar
              && DealWorkRules.Verdict(true, true, true, 1000000, 1000, 100) == DealVerdict.Delivery, "deal work: the option off, a thing that is not a car and a delivery each stop an order");
        Check(DealWorkRules.Verdict(true, true, false, 1099, 1000, 100) == DealVerdict.Cash && DealWorkRules.Verdict(true, true, false, 1100, 1000, 100) == DealVerdict.Ok
              && DealWorkRules.Verdict(true, true, false, 1101, 1000, 100) == DealVerdict.Ok, "deal work: one unit short of the car and the work is cash, exactly enough is ok");
        Check(DealWorkRules.Verdict(true, true, false, 1000, 1000, 0) == DealVerdict.Ok && DealWorkRules.Verdict(true, true, false, 0, 0, 0) == DealVerdict.Ok
              && DealWorkRules.Verdict(true, true, false, 2000000000L, 2000000000L, 2000000000L) == DealVerdict.Cash, "deal work: no work needs only the car's price, and big sums do not wrap");
        Check(DealWorkRules.Verdict(false, false, true, 0, 1000, 100) == DealVerdict.Off, "deal work: with the option off that is the one reason, whatever else holds");
    }

    // ---- the figures: the standard car's time and top speed through the shop's sums, never beyond its limits.
    private static void DealWorkFigures(string scripts)
    {
        bool faster = true, topped = true, bounded = true, exact = true;
        foreach (PartDef part in GarageCatalogue.Parts)
        {
            var b = new GarageBuild();
            b.Parts[(int)part.Slot] = part.Id;
            GarageModifiers m = b.Modifiers();
            DealWorkRules.Figures(8.5f, 210f, m, out float seconds, out float top);
            exact &= Near(seconds, 8.5f / m.Acceleration, 1e-4f) && Near(top, Math.Min(210f * m.TopSpeed, 350f), 1e-3f);
            if (part.Accel >= 1f && part.Top >= 1f && part.Mass <= 1f)
            {
                faster &= seconds <= 8.5f + 1e-4f;
                topped &= top >= 210f - 1e-3f;
            }
        }
        Check(exact, "deal work: the time is the standard over the part's acceleration and the top speed the standard times its top speed, for every part");
        Check(faster && topped, "deal work: a part that only gains is never slower nor lower than standard");
        var every = new GarageBuild();
        for (int s = 0; s < GarageCatalogue.Slots; s++)
        {
            PartDef best = null;
            foreach (PartDef part in GarageCatalogue.Parts)
            {
                if ((int)part.Slot == s && (best == null || part.Accel * part.Top > best.Accel * best.Top))
                {
                    best = part;
                }
            }
            every.Parts[s] = best != null ? best.Id : null;
        }
        GarageModifiers all = every.Modifiers();
        DealWorkRules.Figures(10f, 200f, all, out float quickest, out float fastest);
        bounded = quickest >= 10f / GarageCatalogue.MaxAcceleration - 1e-3f && fastest <= 200f * GarageCatalogue.MaxTopSpeed + 1e-3f && quickest < 10f && fastest > 200f;
        Check(bounded, "deal work: the best of every slot together is capped at " + GarageCatalogue.MaxAcceleration + " times the acceleration and " + GarageCatalogue.MaxTopSpeed + " times the top speed ("
              + quickest + " s, " + fastest + " km/h)");
        var most = GarageModifiers.None;
        most.TopSpeed = 1.25f;
        DealWorkRules.Figures(4.5f, 290f, most, out _, out float capped);
        Check(capped == 350f && DealWorkRules.MaxTopKmh == 350f, "deal work: no figure goes over 350 km/h (a 290 km/h car with the top speed parts reads " + capped + ")");
        DealWorkRules.Figures(-1f, -1f, all, out float none, out float noTop);
        Check(none == -1f && noTop == -1f, "deal work: with car tuning off the standard is unknown and so are the figures");
        string tuning = File.ReadAllText(Path.Combine(scripts, @"Garage\GarageTuning.cs")), car = File.ReadAllText(Path.Combine(scripts, @"Driving\CarTuning.cs"));
        Check(tuning.Contains("private const float MaxTopKmh = 350f;") && car.Contains("private const float MaxTopKmh = 350f;"),
            "deal work: the 350 km/h cap is the same in the shop's figures, in car tuning and in the rules");
    }

    // ---- what the model says: the target the figures name is a run of the model's own that reaches it.
    private static void DealWorkModel()
    {
        CarPhysics car = TuningCar();
        int solved = 0;
        foreach ((CarKind kind, float seconds, float top) in new[] { (CarKind.Economy, 12.5f, 170f), (CarKind.Saloon, 9f, 200f), (CarKind.Sports, 5f, 265f), (CarKind.Van, 16f, 140f), (CarKind.Truck, 20f, 130f) })
        {
            foreach (string ids in new[] { "engine_1", "engine_2,turbo_1", "exhaust_sport,gear_short", "engine_3,exhaust_straight" })
            {
                var b = new GarageBuild();
                foreach (string id in ids.Split(','))
                {
                    b.Parts[(int)GarageCatalogue.Part(id).Slot] = id;
                }
                GarageModifiers m = b.Modifiers();
                DealWorkRules.Figures(seconds, top, m, out float wantSeconds, out float wantTop);
                var setup = new CarSetup();
                bool ok = CarModel.Solve(car, kind, wantSeconds, wantTop, true, setup, out CarRun run);
                if (!ok)
                {
                    continue;
                }
                solved++;
                Check(Math.Abs(run.To100 - wantSeconds) <= 0.1f && Math.Abs(run.TopKmh - wantTop) <= 1f,
                    "deal work: " + kind + " with " + ids + ": the model's own run reads " + run.To100 + " s and " + run.TopKmh + " km/h for the " + wantSeconds + " s and " + wantTop + " km/h the figures name");
            }
        }
        Check(solved >= 12, "deal work: the model reaches the figures' targets for most builds on every kind of car (" + solved + " of 20)");
    }

    // ---- the showcase car's frame against the shop's table.
    private static void DealWorkFrames()
    {
        string[] names =
        {
            "ba:vehicletype_anselmoaf90", "ba:vehicletype_bima320", "ba:vehicletype_deliverytruck", "ba:vehicletype_ferdinand112", "ba:vehicletype_honzamimic", "ba:vehicletype_limo",
            "ba:vehicletype_mersaidis500", "ba:vehicletype_umcdesert", "ba:vehicletype_vordpony", "ba:vehicletype_vordv150", "reallife:vehicletype_haldenpip", "reallife:vehicletype_haldencarrier"
        };
        bool self = true, shifted = true, rejectsFar = true, rejectsScale = true, rejectsWide = true, rejectsTurned, scaleEdge = true;
        int asymmetric = 0, turnedRejected = 0;
        foreach (string name in names)
        {
            if (!GarageFit.TryGet(name, out CarFit fit))
            {
                self = false;
                continue;
            }
            self &= DealWorkRules.FrameFits(fit, fit.Rear, fit.Front, fit.HalfWidth, 1f, 1f, 1f);
            shifted &= DealWorkRules.FrameFits(fit, fit.Rear + 0.2f, fit.Front + 0.2f, fit.HalfWidth + 0.15f, 1f, 1f, 1f)
                       && DealWorkRules.FrameFits(fit, fit.Rear - 0.2f, fit.Front - 0.2f, fit.HalfWidth - 0.15f, 1.02f, 0.98f, 1.01f);
            rejectsFar &= !DealWorkRules.FrameFits(fit, fit.Rear + 0.5f, fit.Front + 0.5f, fit.HalfWidth, 1f, 1f, 1f) && !DealWorkRules.FrameFits(fit, fit.Rear, fit.Front - 0.5f, fit.HalfWidth, 1f, 1f, 1f);
            rejectsScale &= !DealWorkRules.FrameFits(fit, fit.Rear, fit.Front, fit.HalfWidth, 1.1f, 1f, 1f) && !DealWorkRules.FrameFits(fit, fit.Rear, fit.Front, fit.HalfWidth, 1f, 1f, 0.9f)
                            && !DealWorkRules.FrameFits(fit, fit.Rear, fit.Front, fit.HalfWidth, 1f, 1.5f, 1f);
            rejectsWide &= !DealWorkRules.FrameFits(fit, fit.Rear, fit.Front, fit.HalfWidth + 0.3f, 1f, 1f, 1f);
            scaleEdge &= DealWorkRules.FrameFits(fit, fit.Rear, fit.Front, fit.HalfWidth, 0.97f, 1.03f, 1f) && !DealWorkRules.FrameFits(fit, fit.Rear, fit.Front, fit.HalfWidth, 0.96f, 1f, 1f)
                         && !DealWorkRules.FrameFits(fit, fit.Rear, fit.Front, fit.HalfWidth, 1f, 1.04f, 1f);
            if (Math.Abs(fit.Front + fit.Rear) > DealWorkRules.EndMetres + 0.01f)
            {
                asymmetric++;
                turnedRejected += DealWorkRules.FrameFits(fit, -fit.Front, -fit.Rear, fit.HalfWidth, 1f, 1f, 1f) ? 0 : 1;   // a body turned about: its rear where the front is
            }
        }
        rejectsTurned = asymmetric > 0 && turnedRejected == asymmetric;
        Check(self, "deal work: every body of the table is accepted against its own row");
        Check(shifted, "deal work: a body a fifth of a metre off its row, a little wider or narrower, or off in scale by 3 per cent is accepted");
        Check(rejectsFar && rejectsWide && rejectsScale, "deal work: a body half a metre along, 30 cm too wide, or a tenth too long or half as tall again is refused");
        Check(scaleEdge, "deal work: the scale is held to 0.97 to 1.03 on each axis");
        Check(rejectsTurned, "deal work: a body turned about, with its rear where the table has the front, is refused wherever the table's body is not the same both ways (" + asymmetric + " of " + names.Length + ")");
    }

    // ---- the new car: the one id the snapshot did not hold.
    private static void DealWorkNewCars()
    {
        var before = new HashSet<string> { "a", "b", "c", "d" };
        string[] types = { "ba:vehicletype_bima320", "ba:vehicletype_honzamimic", "ba:vehicletype_bima320", "ba:vehicletype_bima320" };
        var ids = new List<string> { "a", "b", "c", "d" };
        var kinds = new List<string>(types);
        Check(DealWorkRules.NewCar(before, ids, kinds, "ba:vehicletype_bima320", out int none) == -1 && none == 0, "deal work: no new car yet is found as none");
        ids.Add("e");
        kinds.Add("ba:vehicletype_bima320");
        Check(DealWorkRules.NewCar(before, ids, kinds, "ba:vehicletype_bima320", out int one) == 4 && one == 1, "deal work: the one new car of the model among older cars of the same model is found");
        Check(DealWorkRules.NewCar(before, ids, kinds, "ba:vehicletype_honzamimic", out int other) == -1 && other == 0, "deal work: a new car of another model is not the car");
        ids.Add("f");
        kinds.Add("ba:vehicletype_honzamimic");
        Check(DealWorkRules.NewCar(before, ids, kinds, "ba:vehicletype_bima320", out int still) == 4 && still == 1, "deal work: decoys of other models do not hide the car");
        ids.Add("g");
        kinds.Add("ba:vehicletype_bima320");
        Check(DealWorkRules.NewCar(before, ids, kinds, "ba:vehicletype_bima320", out int two) == -2 && two == 2, "deal work: two new cars of the model are -2 and nothing is fitted");
        var after = new HashSet<string>(ids);
        Check(DealWorkRules.NewCar(after, ids, kinds, "ba:vehicletype_bima320", out int taken) == -1 && taken == 0,
            "deal work: a snapshot taken after the car was made, as one taken in the Buy press would be, finds none: the snapshot is taken before");
        Check(DealWorkRules.NewCar(before, ids, kinds, null, out int nothing) == -1 && nothing == 0 && DealWorkRules.NewCar(null, ids, kinds, "x", out _) == -1
              && DealWorkRules.NewCar(before, null, kinds, "x", out _) == -1 && DealWorkRules.NewCar(before, ids, null, "x", out _) == -1, "deal work: nothing to look in, or for, finds none");
        var shorter = new List<string> { "z" };
        Check(DealWorkRules.NewCar(before, ids, shorter, "ba:vehicletype_bima320", out int cut) == -1 && cut == 0, "deal work: lists of unequal length are read as far as both go");
        var copy = new List<string> { "a", "h" };
        var copyTypes = new List<string> { "ba:vehicletype_bima320", RoofCargoRules.CloneName("ba:vehicletype_bima320") };
        Check(DealWorkRules.NewCar(before, copy, copyTypes, "ba:vehicletype_bima320", out int cloned) == 1 && cloned == 1, "deal work: a car whose type became its roof-box copy's is read as its model");
        var nulls = new List<string> { null, "i" };
        var nullTypes = new List<string> { "ba:vehicletype_bima320", null };
        Check(DealWorkRules.NewCar(before, nulls, nullTypes, "ba:vehicletype_bima320", out int hole) == -1 && hole == 0, "deal work: a hole in the save's list is passed over");
    }

    // ---- stage 2: the stands, and a car sold by the Car Showroom.
    private static void DealWorkStands(string scripts)
    {
        Check(DealWorkRules.WorthAfter(DealSource.Showroom, 3240, GarageCatalogue.Resale) == 3240 && DealWorkRules.WorthAfter(DealSource.Stand, 3240, GarageCatalogue.Resale) == (int)Math.Round(3240 * GarageCatalogue.Resale)
              && DealWorkRules.WorthAfter(DealSource.Showcase, 1000, GarageCatalogue.Resale) == 500 && DealWorkRules.WorthAfter(DealSource.Stand, 0, GarageCatalogue.Resale) == 0,
            "deal work: what the work is worth after is the shop's list price in the Car Showroom and the shop's resale at the item panel");
        // The Car Showroom's sale line carries the car's name and the showroom's, never the vehicle type, so the Garage never takes a showroom's sale for a car sold at the item panel and pays its work again.
        string[] types = { "ba:vehicletype_bima320", "ba:vehicletype_honzamimic", "ba:vehicletype_vordpony" };
        bool never = true;
        foreach (string type in types)
        {
            string name = type.Substring(type.LastIndexOf('_') + 1);
            never &= !TuningRules.IsSale(TuningRules.SoldType, RoofCargoRules.Base(name + " (Main Street Motors)"), 21000f, RoofCargoRules.Base(type), 21000f)
                     && !TuningRules.IsSale(TuningRules.SoldType, RoofCargoRules.Base(type + " (Main Street Motors)"), 21000f, RoofCargoRules.Base(type), 21000f)
                     && TuningRules.IsSale(TuningRules.SoldType, RoofCargoRules.Base(type), 21000f, RoofCargoRules.Base(type), 21000f);   // the item panel's own line still is a sale
        }
        Check(never, "deal work: a sale line shaped as the Car Showroom's (the car's name and the showroom's in brackets) is never a sale at the item panel, and the panel's own line still is");
        string cars = File.ReadAllText(Path.Combine(scripts, @"Garage\ModCars.cs"));
        int at = cars.IndexOf("public static bool Buy(ModCarDef d, BikePlace place, DealOrder order = null)", StringComparison.Ordinal);
        string buy = at >= 0 ? cars.Substring(at, Math.Min(cars.Length - at, 6000)) : string.Empty;
        int cover = buy.IndexOf("DealWorkGame.Money() < d.Price + work", StringComparison.Ordinal), pay = buy.IndexOf("BizBooks.Book(-d.Price", StringComparison.Ordinal);
        int spawn = buy.IndexOf("WholeCar.Spawn(", StringComparison.Ordinal), failed = buy.IndexOf("if (car == null)", StringComparison.Ordinal), fit = buy.IndexOf("FitWork(d, order, car, work);", StringComparison.Ordinal);
        Check(cover > 0 && pay > cover && spawn > pay && failed > spawn && fit > failed, "deal work: at a stand both prices are checked before either moves, the car is paid and made, and only then is the work paid");
        int refund = buy.IndexOf("ba:transaction_itemsold", StringComparison.Ordinal), fitStart = buy.IndexOf("return false;", failed, StringComparison.Ordinal);
        Check(refund > failed && fitStart > refund && fit > fitStart && !buy.Substring(failed, fitStart - failed).Contains("work"),
            "deal work: a car the game could not make at a stand gives back its price and books nothing for the work, which is paid after the car stands");
    }
}

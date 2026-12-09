using System;
using System.IO;
using RealLifeOverhaul;

// The Garage's money and what its car shows: a respray or a finish costs what lamps, wheels and parts cost at the city's
// prices; a car with its looks off shows nothing of them, so they go on again when looks are on; the parts' wear, premium
// and loudness all follow the one gate of the Garage's options; a performance build goes back on the car once car tuning
// lets go of it (Garage/GarageCatalogue.cs, GarageCar.cs, GarageTuning.cs, GarageState.cs).
internal static partial class Program
{
    private static void GarageFixes()
    {
        string scripts = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        GaragePrices();
        GarageUnlooked();
        GarageSources(scripts);
    }

    // Every price of the custom shop is written at the start's prices and asked through Prices.At.
    private static void GaragePrices()
    {
        Func<int> was = Prices.Factor;
        try
        {
            Prices.Factor = null;
            Check(GarageCatalogue.PaintPrice(CarKind.Economy, false) == 600 && GarageCatalogue.PaintPrice(CarKind.Economy, true) == 900
                  && GarageCatalogue.FinishPrice(PaintFinish.Pearl, CarKind.Economy) == 1200 && GarageCatalogue.FinishPrice(PaintFinish.Satin, CarKind.Economy) == 300,
                "garage prices: at the start's prices a respray costs 600 (900 mixed) and a Pearl finish 1,200 on an economy car");
            Prices.Factor = () => 1500;
            Check(GarageCatalogue.PaintPrice(CarKind.Economy, false) == 900 && GarageCatalogue.PaintPrice(CarKind.Economy, true) == 1350
                  && GarageCatalogue.FinishPrice(PaintFinish.Pearl, CarKind.Economy) == 1800 && GarageCatalogue.FinishPrice(PaintFinish.Satin, CarKind.Economy) == 450
                  && GarageCatalogue.PaintPrice(CarKind.Sports, false) == 1800,
                "garage prices: with prices half as high again a respray and a finish cost half as much again, as the lamps, wheels and parts do");
            foreach (CarKind kind in new[] { CarKind.Economy, CarKind.Saloon, CarKind.Luxury, CarKind.Sports, CarKind.Utility, CarKind.Van, CarKind.Truck })
            {
                Prices.Factor = null;
                int paint = GarageCatalogue.PaintPrice(kind, false), pearl = GarageCatalogue.FinishPrice(PaintFinish.Pearl, kind), lamps = GarageCatalogue.LampPrice;
                Prices.Factor = () => 2000;
                Check(GarageCatalogue.PaintPrice(kind, false) > paint && GarageCatalogue.FinishPrice(PaintFinish.Pearl, kind) > pearl && GarageCatalogue.LampPrice > lamps,
                    "garage prices: on a " + kind + " the bodywork moves with the city's prices when they have doubled");
            }
        }
        finally
        {
            Prices.Factor = was;
        }
    }

    // What the car's own record holds once its looks are off: the car as it was made, with the parts and the money kept.
    private static void GarageUnlooked()
    {
        var build = new GarageBuild { Paint = 0x2040A0, Finish = PaintFinish.Pearl, Lamps = LampTint.Warm, Glow = 0x00FFAA, Spoiler = true, Rack = true, Bar = true, Wheels = "wheels_a", Spent = 4200 };
        build.Parts[0] = "turbo_1";
        var shown = new GarageBuild();
        shown.Take(build);
        shown.TakeUnlooked(build);
        Check(shown.Paint < 0 && shown.Finish == PaintFinish.Gloss && shown.Lamps == LampTint.Stock && shown.Glow < 0 && !shown.Spoiler && !shown.Rack && !shown.Bar && shown.Wheels.Length == 0,
            "garage looks: a car shown with its looks off claims none of them (a lamp tint and an underglow are put on again when looks come back)");
        Check(shown.Spent == 4200 && shown.Parts[0] == "turbo_1" && shown.HasParts, "garage looks: its parts and what was spent are still the build's");
        Check(shown.Lamps != build.Lamps && shown.Glow != build.Glow, "garage looks: so the next showing with looks on finds the lamps and the glow to do again");
    }

    private static void GarageSources(string scripts)
    {
        string car = Source(scripts, @"Garage\GarageCar.cs");
        string show = Body(car, "public void Show(");
        Check(show.Contains("_shown.TakeUnlooked(build)") && show.IndexOf("_shown.TakeUnlooked(build)", StringComparison.Ordinal) > show.IndexOf("ClearLooks();", StringComparison.Ordinal),
            "garage looks source: after the looks are taken off the car, its record of what it shows is not the build's looks");
        string state = Source(scripts, @"Garage\GarageState.cs");
        string tuning = Source(scripts, @"Garage\GarageTuning.cs");
        Check(tuning.Contains("public static bool Active => Settings.Garage && Settings.GarageTuning;"),
            "garage options source: one gate says whether the parts act: the Garage on and its tuning on");
        Check(Body(state, "public static float WearOf(").Contains("GarageTuning.Of(vehicleId).Wear") && Body(state, "public static float InsuranceOf(").Contains("GarageTuning.Of(vehicleId).Insurance")
              && Body(state, "public static int LoudnessOf(").Contains("GarageTuning.Of(vehicleId).Loudness") && tuning.Contains("GarageBuild build = Active ? GarageState.Of(vehicleId) : null;"),
            "garage options source: wear, premium and loudness follow the same gate as the parts' effect, so none is paid for parts that are switched off");
        string late = Body(tuning, "private void OnLateUpdate(");
        Check(late.Contains("if (Claimed || _failed)") && late.IndexOf("_version = -1;", StringComparison.Ordinal) > late.IndexOf("Restore();", StringComparison.Ordinal)
              && late.IndexOf("_version = -1;", StringComparison.Ordinal) < late.IndexOf("var gm =", StringComparison.Ordinal),
            "garage tuning source: parts taken off for car tuning forget what was seen, so they go on again when car tuning lets go");
    }
}

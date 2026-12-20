using System;
using System.Collections.Generic;
using RealLifeOverhaul.Ui;

// Brands, Ventures and the Web shop on the kit: every state laid out at every frame in every language (UiCases).
internal static partial class Program
{
    static partial void UiCasesVentures(UiScreenDef def, List<UiScreenCase> cases)
    {
        if (def.Id == "webshop")
        {
            foreach (string state in UiSamples.ShopStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "webshop (" + st + ")", Title = "Web shop", Commands = VentFace.Commands,
                    Lay = (s, f, dark, k, t) => VentFace.Lay(s, UiSamples.Shop(t, st), f, dark, k)
                });
            }
        }
        if (def.Id == "brands")
        {
            foreach (string state in UiSamples.BrandsStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "brands (" + st + ")", Title = "Brands", Commands = VentFace.Commands,
                    Lay = (s, f, dark, k, t) => VentFace.Lay(s, UiSamples.Brands(t, st), f, dark, k)
                });
            }
        }
        if (def.Id == "holding")
        {
            foreach (string state in UiSamples.HoldingStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "holding (" + st + ")", Title = "Group", Commands = VentFace.Commands,
                    Lay = (s, f, dark, k, t) => VentFace.Lay(s, UiSamples.Holding(t, st), f, dark, k)
                });
            }
        }
        if (def.Id == "insurance")
        {
            foreach (string state in UiSamples.InsuranceStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "insurance (" + st + ")", Title = "Insurance", Commands = VentFace.Commands,
                    Lay = (s, f, dark, k, t) => VentFace.Lay(s, UiSamples.Insurance(t, st), f, dark, k)
                });
            }
        }
        if (def.Id == "giving")
        {
            foreach (string state in UiSamples.GivingStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "giving (" + st + ")", Title = "Giving", Commands = VentFace.Commands,
                    Lay = (s, f, dark, k, t) => VentFace.Lay(s, UiSamples.Giving(t, st), f, dark, k)
                });
            }
        }
        if (def.Id == "health")
        {
            foreach (string state in UiSamples.HealthStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "health (" + st + ")", Title = "Health", Commands = VentFace.Commands,
                    Lay = (s, f, dark, k, t) => VentFace.Lay(s, UiSamples.Health(t, st), f, dark, k)
                });
            }
        }
        if (def.Id == "suppliers")
        {
            foreach (string state in UiSamples.SuppliersStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "suppliers (" + st + ")", Title = "Suppliers", Commands = VentFace.Commands,
                    Lay = (s, f, dark, k, t) => VentFace.Lay(s, UiSamples.Suppliers(t, st), f, dark, k)
                });
            }
        }
        if (def.Id == "dynasty")
        {
            foreach (string state in UiSamples.DynastyStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "dynasty (" + st + ")", Title = "Legacy", Commands = VentFace.Commands,
                    Lay = (s, f, dark, k, t) => VentFace.Lay(s, UiSamples.Dynasty(t, st), f, dark, k)
                });
            }
        }
        if (def.Id == "pets")
        {
            foreach (string state in UiSamples.PetsStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "pets (" + st + ")", Title = "Pets", Commands = VentFace.Commands,
                    Lay = (s, f, dark, k, t) => VentFace.Lay(s, UiSamples.Pets(t, st), f, dark, k)
                });
            }
        }
        if (def.Id == "ventures")
        {
            foreach (string state in UiSamples.VenturesStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "ventures (" + st + ")", Title = "Ventures", Commands = VentFace.Commands,
                    Lay = (s, f, dark, k, t) => VentFace.Lay(s, UiSamples.Ventures(t, st), f, dark, k)
                });
            }
        }
    }
}

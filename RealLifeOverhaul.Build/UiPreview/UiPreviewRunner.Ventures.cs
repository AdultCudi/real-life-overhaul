using System;
using System.Collections.Generic;
using RealLifeOverhaul.Ui;
using UnityEngine;

public static partial class UiPreviewRunner
{
    // Ventures: every state over the street, the investors' page at its busiest first. The mouse rests on the second tab in the hover shot, the pad walks down the tabs and in.
    static partial void AddVentures(List<Screen> screens)
    {
        for (int i = 0; i < UiSamples.VenturesStates.Length; i++)
        {
            string st = UiSamples.VenturesStates[i];
            screens.Add(new Screen
            {
                Name = "ventures_" + st,
                AppName = "Ventures",
                Icon = UiIcon.Coin,
                Backdrop = st.StartsWith("raise", StringComparison.Ordinal) || st.StartsWith("property", StringComparison.Ordinal) ? "02.jpg" : i % 2 == 0 ? "13.jpg" : "02.jpg",
                HoverCommand = UiAppWindow.NavCommand,
                HoverArg = 1,
                Walk = Moves("DDR"),
                Lay = (s, f, d, k) => VentFace.Lay(s, UiSamples.Ventures(ModEnglish, st), f, d, k)
            });
        }
        for (int i = 0; i < UiSamples.BrandsStates.Length; i++)
        {
            string st = UiSamples.BrandsStates[i];
            screens.Add(new Screen
            {
                Name = "brands_" + st,
                AppName = "Brands",
                Icon = UiIcon.Tag,
                Backdrop = i % 2 == 0 ? "13.jpg" : "02.jpg",
                HoverCommand = UiAppWindow.NavCommand,
                HoverArg = 1,
                Walk = Moves("DDR"),
                Lay = (s, f, d, k) => VentFace.Lay(s, UiSamples.Brands(ModEnglish, st), f, d, k)
            });
        }
        for (int i = 0; i < UiSamples.ShopStates.Length; i++)
        {
            string st = UiSamples.ShopStates[i];
            screens.Add(new Screen
            {
                Name = "webshop_" + st, AppName = "Web shop", Icon = UiIcon.ShoppingCart, Backdrop = i % 2 == 0 ? "13.jpg" : "02.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                Walk = Moves("DDR"), Lay = (s, f, d, k) => VentFace.Lay(s, UiSamples.Shop(ModEnglish, st), f, d, k)
            });
        }
        for (int i = 0; i < UiSamples.SuppliersStates.Length; i++)
        {
            string st = UiSamples.SuppliersStates[i];
            screens.Add(new Screen
            {
                Name = "suppliers_" + st, AppName = "Suppliers", Icon = UiIcon.Truck, Backdrop = i % 2 == 0 ? "13.jpg" : "02.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                Walk = Moves("DDR"), Lay = (s, f, d, k) => VentFace.Lay(s, UiSamples.Suppliers(ModEnglish, st), f, d, k)
            });
        }
        for (int i = 0; i < UiSamples.GivingStates.Length; i++)
        {
            string st = UiSamples.GivingStates[i];
            screens.Add(new Screen
            {
                Name = "giving_" + st, AppName = "Giving", Icon = UiIcon.Heart, Backdrop = i % 2 == 0 ? "13.jpg" : "02.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                Walk = Moves("DDR"), Lay = (s, f, d, k) => VentFace.Lay(s, UiSamples.Giving(ModEnglish, st), f, d, k)
            });
        }
        for (int i = 0; i < UiSamples.HoldingStates.Length; i++)
        {
            string st = UiSamples.HoldingStates[i];
            screens.Add(new Screen
            {
                Name = "holding_" + st, AppName = "Group", Icon = UiIcon.Layout, Backdrop = i % 2 == 0 ? "13.jpg" : "02.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                Walk = Moves("DDR"), Lay = (s, f, d, k) => VentFace.Lay(s, UiSamples.Holding(ModEnglish, st), f, d, k)
            });
        }
        for (int i = 0; i < UiSamples.InsuranceStates.Length; i++)
        {
            string st = UiSamples.InsuranceStates[i];
            screens.Add(new Screen
            {
                Name = "insurance_" + st, AppName = "Insurance", Icon = UiIcon.ShieldCheck, Backdrop = i % 2 == 0 ? "13.jpg" : "02.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                Walk = Moves("DDR"), Lay = (s, f, d, k) => VentFace.Lay(s, UiSamples.Insurance(ModEnglish, st), f, d, k)
            });
        }
        for (int i = 0; i < UiSamples.HealthStates.Length; i++)
        {
            string st = UiSamples.HealthStates[i];
            screens.Add(new Screen
            {
                Name = "health_" + st, AppName = "Health", Icon = UiIcon.Heart, Backdrop = i % 2 == 0 ? "13.jpg" : "02.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                Walk = Moves("DDR"), Lay = (s, f, d, k) => VentFace.Lay(s, UiSamples.Health(ModEnglish, st), f, d, k)
            });
        }
        for (int i = 0; i < UiSamples.DynastyStates.Length; i++)
        {
            string st = UiSamples.DynastyStates[i];
            screens.Add(new Screen
            {
                Name = "dynasty_" + st, AppName = "Legacy", Icon = UiIcon.Key, Backdrop = i % 2 == 0 ? "13.jpg" : "02.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                Walk = Moves("DDR"), Lay = (s, f, d, k) => VentFace.Lay(s, UiSamples.Dynasty(ModEnglish, st), f, d, k)
            });
        }
        for (int i = 0; i < UiSamples.PetsStates.Length; i++)
        {
            string st = UiSamples.PetsStates[i];
            screens.Add(new Screen
            {
                Name = "pets_" + st, AppName = "Pets", Icon = UiIcon.TennisBall, Backdrop = i % 2 == 0 ? "13.jpg" : "02.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                Walk = Moves("DDR"), Lay = (s, f, d, k) => VentFace.Lay(s, UiSamples.Pets(ModEnglish, st), f, d, k)
            });
        }
        foreach (string lang in new[] { "pt", "zh-cn" })
        {
            UiWords words = ModWords(lang);
            string suffix = lang == "pt" ? "pt" : "zh";
            foreach (string st in new[] { "brand", "shops", "applicant", "agreement_rebate" })
            {
                string name = st;
                screens.Add(new Screen
                {
                    Name = "brands_" + name + "_" + suffix, AppName = "Brands", Icon = UiIcon.Tag, Backdrop = "13.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                    Walk = Moves("DDR"), Lay = (sc, f, d, k) => VentFace.Lay(sc, UiSamples.Brands(words, name), f, d, k)
                });
            }
            foreach (string st in new[] { "hub", "catalogue" })
            {
                string name = st;
                screens.Add(new Screen
                {
                    Name = "webshop_" + name + "_" + suffix, AppName = "Web shop", Icon = UiIcon.ShoppingCart, Backdrop = "13.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                    Walk = Moves("DDR"), Lay = (sc, f, d, k) => VentFace.Lay(sc, UiSamples.Shop(words, name), f, d, k)
                });
            }
            foreach (string st in new[] { "investors", "offer", "deal", "raise_who" })
            {
                string name = st;
                screens.Add(new Screen
                {
                    Name = "ventures_" + name + "_" + suffix, AppName = "Ventures", Icon = UiIcon.Coin, Backdrop = "13.jpg", HoverCommand = UiAppWindow.NavCommand, HoverArg = 1,
                    Walk = Moves("DDR"), Lay = (sc, f, d, k) => VentFace.Lay(sc, UiSamples.Ventures(words, name), f, d, k)
                });
            }
        }
    }
}

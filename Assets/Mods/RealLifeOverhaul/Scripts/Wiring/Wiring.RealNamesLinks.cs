using System;
using System.Collections.Generic;
using RealLifeOverhaul.Construction;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Utilities;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The company names the mod writes, handed to the player's names file (<see cref="RealNamesBook"/>) once at each load, and the file
        /// read. The tables are read in <see cref="RealNamesTables"/>; this adds the two that need the game's side: the tech towers' names and
        /// the rival builders' offices, whose names are texts. Nothing is renamed, saved or sent. COST: nothing per frame; a few hundred
        /// strings read once a load.
        /// </summary>
        public static class RealNamesLinks
        {
            internal static void Connect()
            {
                RealNamesGame.Connect(Logger);
            }

            /// <summary>Every company name of the mod made known to the book: the tables, the tech towers and the rival builders' offices. Again adds only what is new.</summary>
            internal static void Register()
            {
                RealNamesTables.Register(Headquarters.TowerNames, BuilderNames());
                for (int i = 0; i < ProviderKeys.Count; i++)
                {
                    string name = UtilitiesText.T(ProviderKeys[i]);
                    if (!string.IsNullOrEmpty(name) && !name.StartsWith("reallife_", StringComparison.Ordinal))
                    {
                        RealNamesBook.Register(RealNamesGroup.Broadband, name);   // the internet providers' names are texts too: the player's file may change them
                    }
                }
            }

            // The names of the internet providers: the four of the city, the three carriers of the leased lines and the buyer of a sold network (not the player's own, which is a description).
            private static List<string> ProviderKeys
            {
                get
                {
                    var keys = new List<string>(8);
                    for (int i = 0; i < InternetCatalogue.Providers.Length; i++)
                    {
                        keys.Add(InternetCatalogue.Providers[i].NameKey);
                    }
                    keys.AddRange(LineProviderCatalogue.NameKey);
                    keys.Add(BroadbandCatalogue.SoldNameKey);
                    return keys;
                }
            }

            internal static void Disconnect()
            {
                RealNamesGame.Disconnect();
            }

            // The rival builders' names are the mod's texts (a proper name, the same in every language): read once they are loaded.
            private static string[] BuilderNames()
            {
                var names = new List<string>(BuildCatalogue.RivalKeys.Length);
                for (int i = 0; i < BuildCatalogue.RivalKeys.Length; i++)
                {
                    string name = ConstructionText.T(BuildCatalogue.RivalKeys[i]);
                    if (!string.IsNullOrEmpty(name) && !name.StartsWith("reallife_", StringComparison.Ordinal))
                    {
                        names.Add(name);
                    }
                }
                return names.ToArray();
            }
        }
    }
}

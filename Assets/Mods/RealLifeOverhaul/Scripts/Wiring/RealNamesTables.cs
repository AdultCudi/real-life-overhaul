using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Dealership;
using RealLifeOverhaul.Economy.Ventures;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Networking;
using RealLifeOverhaul.Rivals;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Uptown;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Every table of company names the mod's features hold, read once into the names file's book (<see cref="RealNamesBook"/>): the stock
    /// market's companies with the tech firms among them, the tycoons' holdings and their arms, the investors, cleaning firms, studios,
    /// dealers, professional firms, the tech firms' clients and the places the mod stands. Game-free, so the offline checks run the very
    /// registration the game does. It is the one place that names the features' tables so that Core need not; a table of company names
    /// that is not read here is a name the player's file cannot reach, and EconomyCheck's audit fails on one. Only strings are read:
    /// nothing is renamed, saved or sent. COST: nothing per frame; a few hundred strings read once a load.
    /// </summary>
    public static class RealNamesTables
    {
        /// <summary>Registers every table once (a book that holds names already is left as it is); the tower and builder names come from the game-bound features.</summary>
        public static void Register(IList<string> towerNames, IList<string> builderNames)
        {
            if (RealNamesBook.Origins.Count > 0)
            {
                return;
            }
            Markets();
            Others();
            Places(towerNames, builderNames);
        }

        // The tech firms first (the file's [Tech] part), then every company the stock market lists, the rival holdings apart.
        private static void Markets()
        {
            CompanyDef[] all = MarketCatalogue.All;
            var byName = new Dictionary<string, CompanyDef>(all.Length, StringComparer.Ordinal);
            for (int i = 0; i < all.Length; i++)
            {
                byName[all[i].Name] = all[i];
            }
            for (int i = 0; i < HiringCatalogue.RivalFirms.Length; i++)
            {
                string name = HiringCatalogue.RivalFirms[i];
                CompanyDef d = byName.TryGetValue(name, out CompanyDef found) ? found : null;
                RealNamesBook.Register(RealNamesGroup.Tech, name, d != null ? d.Ticker : null, d != null ? d.RevenueM : 0, d != null ? d.Id : 0, d != null && !d.Holding);
            }
            for (int i = 0; i < all.Length; i++)
            {
                CompanyDef d = all[i];
                RealNamesBook.Register(d.Holding ? RealNamesGroup.Holdings : RealNamesGroup.Listed, d.Name, d.Ticker, d.RevenueM, d.Id, !d.Holding);
            }
            for (int i = 0; i < RivalCatalogue.Tycoons.Length; i++)
            {
                string holding = RivalCatalogue.Tycoons[i].Holding;
                RealNamesBook.Register(RealNamesGroup.Holdings, holding, null, 0, RivalCatalogue.Tycoons[i].StockId);
                for (int k = 0; k < ExtrasCatalogue.ArmWords.Length; k++)
                {
                    RealNamesBook.Register(RealNamesGroup.Holdings, RivalMarket.ArmName(holding, k), null, 0, RivalCatalogue.Tycoons[i].StockId);   // a tycoon's bank and labs
                }
            }
        }

        private static void Others()
        {
            Group(RealNamesGroup.Investors, VenturesCatalogue.FirmNames);
            for (int i = 0; i < VentureCatalogue.Firms.Length; i++)
            {
                if (VentureCatalogue.Firms[i].Id != VentureCatalogue.FamilyId)
                {
                    RealNamesBook.Register(RealNamesGroup.Investors, VentureCatalogue.Firms[i].Name);
                }
            }
            for (int i = 0; i < MarketBots.All.Length; i++)
            {
                RealNamesBook.Register(RealNamesGroup.Investors, MarketBots.All[i].Name);
            }
            RealNamesBook.Register(RealNamesGroup.Investors, ExtrasCatalogue.FundName, ExtrasCatalogue.FundTicker);
            Group(RealNamesGroup.Cleaning, ServicesCatalogue.RivalFirms);
            Group(RealNamesGroup.Studios, StudioCatalogue.RivalNames);
            Group(RealNamesGroup.Dealers, DealerCatalogue.RivalNames);
            for (int role = (int)NetRole.Buyer; role <= (int)NetRole.Landlord; role++)
            {
                string[] orgs = NetworkCatalogue.OrgsOf((NetRole)role);
                for (int i = 0; orgs != null && i < orgs.Length; i++)
                {
                    if (!orgs[i].StartsWith("reallife_", StringComparison.Ordinal))
                    {
                        RealNamesBook.Register(RealNamesGroup.Professional, orgs[i]);   // the roles with a key are the council's offices: texts, not company names
                    }
                }
            }
            Group(RealNamesGroup.Clients, FirmsCatalogue.Clients);
        }

        // The places the mod stands: the shops and offices of Uptown, its big places, the tech towers and the rival builders' offices.
        private static void Places(IList<string> towerNames, IList<string> builderNames)
        {
            for (int i = 0; i < SpecialsRules.All.Length; i++)
            {
                RealNamesBook.Register(RealNamesGroup.Places, SpecialsRules.All[i].Name);
            }
            for (int i = 0; i < BigPlacesRules.All.Length; i++)
            {
                RealNamesBook.Register(RealNamesGroup.Places, BigPlacesRules.All[i].Name);
            }
            Group(RealNamesGroup.Places, towerNames);
            Group(RealNamesGroup.Places, builderNames);
        }

        private static void Group(RealNamesGroup group, IList<string> names)
        {
            for (int i = 0; names != null && i < names.Count; i++)
            {
                RealNamesBook.Register(group, names[i]);
            }
        }
    }
}

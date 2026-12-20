using System;
using System.Collections.Generic;
using RealLifeOverhaul.Markets;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The other side of the support business: the city's own providers (<see cref="SupportCatalogue.RivalProviders"/>), whom every outside client is with while no firm of the player's holds
    /// it, and what bought support does to a rival's product, as it does to the player's. A client chooses its provider again each time it shops; which one is a hash of the client and its
    /// cycle, the same in every save and on every machine, so nothing of it is saved or sent. Game-free.
    /// </summary>
    public static partial class SupportRules
    {
        /// <summary>How many providers the city has beside the player's firms.</summary>
        public static int Providers => SupportCatalogue.RivalProviders.Length;

        /// <summary>A provider's name: the company's, as the city knows it.</summary>
        public static string ProviderName(int provider)
        {
            int company = provider >= 0 && provider < Providers ? SupportCatalogue.RivalProviders[provider] : -1;
            return company >= 0 && company < HiringCatalogue.RivalFirms.Length ? HiringCatalogue.RivalFirms[company] : string.Empty;
        }

        /// <summary>The provider a company of HiringCatalogue.RivalFirms is, or -1 for one that sells no support.</summary>
        public static int ProviderOfCompany(int company) => Array.IndexOf(SupportCatalogue.RivalProviders, company);

        /// <summary>The cycle of its shopping a client is in on a day: one more each time its window opens (<see cref="Shopping"/> is the cycle's first days).</summary>
        public static int CycleOf(int kind, int client, int day)
        {
            int cycle = SupportCatalogue.WindowCycle;
            long shifted = (long)day + (TechRandom.Hash(WorldSeed, kind, client, StreamWindow) % (uint)cycle);
            return (int)(shifted >= 0 ? shifted / cycle : -((cycle - 1 - shifted) / cycle));
        }

        /// <summary>The provider a client is with while no firm of the player's holds it, chosen again each time it shops: an index of <see cref="SupportCatalogue.RivalProviders"/>.</summary>
        public static int ProviderOf(int kind, int client, int day) =>
            (int)(TechRandom.Hash(WorldSeed, client, kind * 4096 + CycleOf(kind, client, day), StreamRival) % (uint)Providers);

        /// <summary>The service level a client buys, by its size and a hash of itself: the larger the account, the better the service it pays for.</summary>
        public static int ClientLevel(int kind, int client, int size)
        {
            int roll = TechRandom.Mille(WorldSeed, kind, client, StreamLevel);
            if (size >= 2)
            {
                return roll < 500 ? SupportCatalogue.Premium : SupportCatalogue.Standard;
            }
            if (size == 1)
            {
                return roll < 300 ? SupportCatalogue.Premium : roll < 800 ? SupportCatalogue.Standard : SupportCatalogue.Basic;
            }
            return roll < 600 ? SupportCatalogue.Basic : SupportCatalogue.Standard;
        }

        /// <summary>
        /// True for a company of the city's that buys its support from outside: every company a tech firm can work for, the holdings, the ones not trading yet and the providers themselves aside.
        /// </summary>
        public static bool CityClient(CompanyDef def) =>
            def != null && ClientFilter.Allows(def) && !def.Holding && !def.Pipeline && ProviderOfCompany(CompetitorRules.CompanyOfStock(def.Id)) < 0;

        /// <summary>The rival's product with this number, or null.</summary>
        public static RivalProduct RivalOf(SectorFile world, int id)
        {
            for (int i = 0; world != null && i < world.Rivals.Count; i++)
            {
                if (world.Rivals[i].Id == id)
                {
                    return world.Rivals[i];
                }
            }
            return null;
        }

        /// <summary>The contract at work one of the player's firms holds a client under, or null.</summary>
        public static SupportContract RunningFor(SupportFile f, int kind, int client)
        {
            for (int i = 0; f != null && i < f.Contracts.Count; i++)
            {
                SupportContract c = f.Contracts[i];
                if (c.Running && c.Kind == kind && c.Client == client)
                {
                    return c;
                }
            }
            return null;
        }

        /// <summary>
        /// What bought support makes of a rival product's churn, thousandths of what it was: the rule of the player's own products (<see cref="Aim"/> where the service settles, the tickets
        /// left unanswered on top), without a charge, and held between <see cref="SupportCatalogue.RivalChurnLeast"/> and <see cref="SupportCatalogue.RivalChurnMost"/>. Basic service with
        /// every ticket answered is 1000: churn as it was.
        /// </summary>
        public static int RivalChurn(int level, int cover)
        {
            int answered = TalentCatalogue.Clamp(cover, 0, 1000);
            long mille = SupportCatalogue.ChurnNeutral - Aim(level, answered, 1000, SupportCatalogue.SegmentConsumers) / 2;
            mille = mille * (1000 + Math.Min(FirmsCatalogue.SupportChurnMost, 1000 - answered)) / 1000;
            return TalentCatalogue.Clamp((int)mille, SupportCatalogue.RivalChurnLeast, SupportCatalogue.RivalChurnMost);
        }

        /// <summary>
        /// The rivals' products take what their support does to them today (<see cref="RivalProduct.SupportMille"/>, read by their day): a product that buys its support from outside is
        /// answered by the player's firm that holds its contract, at the cover it was given today, or by the city's provider it is with; one that answers its own customers is left as it
        /// was. Returns how many buy from outside. Nothing with the rivals' side off.
        /// </summary>
        public static int Rivals(SupportFile f, SectorFile world, int day)
        {
            int n = 0;
            for (int i = 0; world != null && i < world.Rivals.Count; i++)
            {
                RivalProduct r = world.Rivals[i];
                if (!BuysOutside(r))
                {
                    r.SupportMille = 1000;
                    continue;
                }
                n++;
                SupportContract c = RunningFor(f, 1, r.Id);
                r.SupportMille = c != null ? RivalChurn(c.Level, c.Cover) : RivalChurn(ClientLevel(1, r.Id, RivalSize(r)), SupportCatalogue.RivalCover[ProviderOf(1, r.Id, day)]);
            }
            return n;
        }

        /// <summary>Every rival's product as it was before the support companies: what the part leaves behind when it stops.</summary>
        public static void Calm(SectorFile world)
        {
            for (int i = 0; world != null && i < world.Rivals.Count; i++)
            {
                world.Rivals[i].SupportMille = 1000;
            }
        }

        /// <summary>
        /// Who holds the city's clients today: the companies and the rivals' products each of the city's providers answers for (<paramref name="companies"/> and <paramref name="products"/>,
        /// one figure a provider), and how many the player's firms hold under contract. For a page; one pass over the market's companies and the rivals' products.
        /// </summary>
        public static int Held(SupportFile f, SectorFile world, int day, int[] companies, int[] products)
        {
            Array.Clear(companies, 0, companies.Length);
            Array.Clear(products, 0, products.Length);
            int mine = 0;
            CompanyDef[] all = MarketCatalogue.All;
            for (int i = 0; i < all.Length; i++)
            {
                if (!CityClient(all[i]))
                {
                    continue;
                }
                if (RunningFor(f, 0, all[i].Id) != null)
                {
                    mine++;
                }
                else
                {
                    companies[ProviderOf(0, all[i].Id, day)]++;
                }
            }
            for (int i = 0; world != null && i < world.Rivals.Count; i++)
            {
                RivalProduct r = world.Rivals[i];
                if (!BuysOutside(r))
                {
                    continue;
                }
                if (RunningFor(f, 1, r.Id) != null)
                {
                    mine++;
                }
                else
                {
                    products[ProviderOf(1, r.Id, day)]++;
                }
            }
            return mine;
        }
    }
}

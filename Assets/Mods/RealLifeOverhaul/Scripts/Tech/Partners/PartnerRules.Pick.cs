using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>A city startup that could be a partner: what the sector knows of its product. Game-free.</summary>
    public struct PartnerStartup
    {
        public int Id, Stage, Market;
        public string Name;
    }

    /// <summary>One partner a product could ask to the table, with what the page says of it. Game-free.</summary>
    public sealed class PartnerChoice
    {
        public int Kind, Who, Stage;
        public string Name = string.Empty;
        public int Cap;                  // the most points a day it can put on the product
        public bool Sells;               // it sells in the product's market
        public int Reach;                // the awareness its sales would add, thousandths
        public int Odds;                 // its yes on the default terms, thousandths
        public int Why;                  // PartnerWhy: 0 it can be asked
        public int Until;                // the day a busy or refusing partner is free to talk again; 0 not known
        public int Rank;                 // the order it is offered in
        public bool Resells;             // the firm's launch channel already sells the product through this company: it cannot be asked to sell it too

        public bool Open => Why == PartnerWhy.None;
    }

    /// <summary>
    /// What the rules need to know of one product and the world around it to name its partners: the product, its market, the firm's name and the player's skills, who is already busy, and
    /// the startups that could partner. Filled by the director, once, when a page is written or a desk is held. Game-free.
    /// </summary>
    public struct PartnerSight
    {
        public string Place;
        public int ProductId;
        public int Market;               // SectorMarket of the product; -1 when it sells in none (a game)
        public int Day;
        public int Reputation;           // the firm's name, thousandths
        public int Features, MarketAverage;
        public bool Live;                // the product is on sale with paying customers
        public bool Partnerable;         // a product of a kind that can partner, under the sector, not withdrawn
        public bool Game;                // a game of the studio: its one partner is the game studio company, for its people alone
        public bool Published;           // a game that took a publisher's advance at its pitch: a game takes a publisher or a partner, not both
        public bool NoDesks;             // desk sessions are off: the talks are held at the owner's desk, so none can be asked for
        public int Reseller;             // a founded firm's launch channel "Through a partner": the company that resells the product, plus one; 0 none
        public int Relationships, Selling, Law;
        public int[] CityBusy;           // deals the city's companies already have, by company (a company in two is full); null none
        public IReadOnlyList<int> CityStartups;   // startups the city already backs; null none
        public IReadOnlyList<PartnerStartup> Startups;   // startups with a product that are running and not bought; null none
    }

    public static partial class PartnerRules
    {
        /// <summary>
        /// Why no partner can be asked for the product at all: <see cref="PartnerWhy.Product"/> for one that cannot partner (a game, one withdrawn, one that sells in no market),
        /// <see cref="PartnerWhy.Taken"/> for one that has a partner already; none otherwise.
        /// </summary>
        public static int ProductWhy(PartnerFile file, in PartnerSight s)
        {
            if (!s.Partnerable)
            {
                return PartnerWhy.Product;
            }
            if (s.Game && s.Published)
            {
                return PartnerWhy.Published;
            }
            if (s.NoDesks)
            {
                return PartnerWhy.Desks;
            }
            return file != null && file.DealFor(s.ProductId) != null ? PartnerWhy.Taken : PartnerWhy.None;
        }

        /// <summary>
        /// Whether a partner has no room for another deal: the deals it has with the player and the city's together against its slots. <paramref name="until"/> is the day its soonest
        /// deal of the player's ends, or 0 when the room is taken by the city's.
        /// </summary>
        public static bool Busy(PartnerFile file, int kind, int who, int[] cityBusy, IReadOnlyList<int> cityStartups, out int until)
        {
            int slots = kind == PartnerKind.Startup ? PartnerCatalogue.SlotsStartup : PartnerCatalogue.SlotsCompany;
            int taken = file != null ? file.DealsWith(kind, who) : 0;
            if (kind == PartnerKind.Startup)
            {
                taken += Has(cityStartups, who) ? 1 : 0;
            }
            else
            {
                taken += cityBusy != null && who >= 0 && who < cityBusy.Length ? cityBusy[who] : 0;
            }
            until = 0;
            if (taken < slots)
            {
                return false;
            }
            for (int i = 0; file != null && i < file.Deals.Count; i++)
            {
                Partnership d = file.Deals[i];
                if (d.Kind == kind && d.Who == who && (until == 0 || LastDay(d) < until))
                {
                    until = LastDay(d);
                }
            }
            return true;
        }

        private static bool Has(IReadOnlyList<int> list, int id)
        {
            for (int i = 0; list != null && i < list.Count; i++)
            {
                if (list[i] == id)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// The partners a product could ask to the table, at most <see cref="PartnerCatalogue.CandidatesMost"/>, best fit first: a company that sells in the product's market and has a better
        /// name than the firm, then the listed companies by their name, then the startups. Each says why it cannot be asked, if it cannot. Empty for a product that cannot partner or has a
        /// partner. A list of the caller's, cleared first; the same on every machine.
        /// </summary>
        public static int Candidates(PartnerFile file, in PartnerSight s, List<PartnerChoice> into)
        {
            into.Clear();
            if (ProductWhy(file, s) != PartnerWhy.None)
            {
                return 0;
            }
            PartnerTerms terms = PartnerTerms.Default;
            if (s.Game)
            {
                var g = new PartnerChoice
                {
                    Kind = PartnerKind.Company, Who = PartnerCatalogue.StudioCompany, Name = HiringCatalogue.RivalFirms[PartnerCatalogue.StudioCompany],
                    Cap = Cap(PartnerKind.Company, PartnerCatalogue.StudioCompany, 0), Rank = 0
                };
                Fill(file, s, terms, g);
                g.Reach = 0;   // a game's partner brings people alone: the pitch's publisher is the money and the reach
                into.Add(g);
                return 1;
            }
            for (int c = 0; c < SectorCatalogue.CompanyTeam.Length && c < HiringCatalogue.RivalFirms.Length; c++)
            {
                if (!Partners(c))
                {
                    continue;
                }
                bool sells = SellsIn(PartnerKind.Company, c, s.Market, -1);
                int rep = c < SectorCatalogue.CompanyReputation.Length ? SectorCatalogue.CompanyReputation[c] : 500;
                var x = new PartnerChoice { Kind = PartnerKind.Company, Who = c, Name = HiringCatalogue.RivalFirms[c], Cap = Cap(PartnerKind.Company, c, 0), Sells = sells };
                x.Rank = (sells && rep > s.Reputation ? 0 : 1000) + (1000 - rep) + c;
                Fill(file, s, terms, x);
                Place(into, x);
            }
            for (int i = 0; s.Startups != null && i < s.Startups.Count; i++)
            {
                PartnerStartup st = s.Startups[i];
                bool sells = SellsIn(PartnerKind.Startup, st.Id, s.Market, st.Market);
                var x = new PartnerChoice { Kind = PartnerKind.Startup, Who = st.Id, Name = st.Name ?? string.Empty, Stage = st.Stage, Cap = Cap(PartnerKind.Startup, st.Id, st.Stage), Sells = sells };
                x.Rank = 100000 + st.Id;
                Fill(file, s, terms, x);
                Place(into, x);
            }
            while (into.Count > PartnerCatalogue.CandidatesMost)
            {
                into.RemoveAt(into.Count - 1);
            }
            return into.Count;
        }

        private static void Fill(PartnerFile file, in PartnerSight s, in PartnerTerms terms, PartnerChoice x)
        {
            x.Reach = Boost(PartnerCatalogue.BringsReach, x.Sells);
            x.Resells = x.Kind == PartnerKind.Company && s.Reseller == x.Who + 1;
            x.Odds = Accept(terms, s.Relationships, s.Selling, s.Law, s.Reputation, x.Kind == PartnerKind.Startup, x.Sells, s.Features < s.MarketAverage, s.Live);
            PartnerRefusal r = file != null ? file.RefusalOf(s.ProductId, x.Kind, x.Who) : null;
            if (r != null && r.Until > s.Day)
            {
                x.Why = PartnerWhy.Refused;
                x.Until = r.Until;
            }
            else if (Busy(file, x.Kind, x.Who, s.CityBusy, s.CityStartups, out int until))
            {
                x.Why = PartnerWhy.Busy;
                x.Until = until;
            }
        }

        // Inserted by rank, stable: equal ranks keep the order they came in.
        private static void Place(List<PartnerChoice> into, PartnerChoice x)
        {
            int at = into.Count;
            while (at > 0 && into[at - 1].Rank > x.Rank)
            {
                at--;
            }
            into.Insert(at, x);
        }
    }
}

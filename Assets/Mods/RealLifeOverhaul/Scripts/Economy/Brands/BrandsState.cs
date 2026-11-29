using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy.Brands
{
    /// <summary>A brand's recognition in one district, by the game's own name for the neighbourhood.</summary>
    public sealed class DistrictFile
    {
        public string Name = string.Empty;
        public int Rec;             // hundredths of a point, 0 to 10000
    }

    /// <summary>A brand of the player's.</summary>
    public sealed class Brand
    {
        public int Id;
        public string Name = string.Empty;
        public string Type = string.Empty;       // the game's business type it covers
        public string Flagship = string.Empty;   // the place of the shop shared prices and hours are copied from
        public int Founded;
        public int Age;                          // the brand's own clock, in days
        public int City;                         // city-wide recognition, hundredths
        public int Standards;                    // points, as last worked out
        public int Minimum;                      // the required minimum the player set, points; 0 for none
        public bool Offered;                     // on offer as a franchise
        public int Push = -1;                    // a brand campaign: BrandCatalogue.PushLocal or PushCity; -1 for none
        public int PushFrom, PushEnd;            // brand days: runs from PushFrom up to, not including, PushEnd
        public string PushDistrict = string.Empty;
        public int Fund;                         // levy collected and not yet spent on a brand campaign
        public int Ticket;                       // what a customer spends at a member shop, hundredths
        public int Net;                          // what the franchises bring in a day after support, a week's moving average
        public int Earned;                       // royalties in all
        public int Failed;                       // franchisees that closed
        public int Bid, BidBy, BidUntil;         // a franchisee's bid for the brand: the price, who, the last day to answer
        public int AskRest;                      // no new second shop or bid before this day
        public bool Keep;                        // the member shops are kept on the flagship's prices (KeptPrices)
        public bool Local;                       // ...with an adjustment for each one's district
        public readonly List<DistrictFile> Districts = new List<DistrictFile>(8);

        public bool Pushing => Push >= 0 && Age >= PushFrom && Age < PushEnd;

        public DistrictFile District(string name)
        {
            for (int i = 0; name != null && i < Districts.Count; i++)
            {
                if (string.Equals(Districts[i].Name, name, StringComparison.Ordinal))
                {
                    return Districts[i];
                }
            }
            return null;
        }
    }

    /// <summary>A shop of the player's under a brand. Only the first four fields are saved; the rest are read each day.</summary>
    public sealed class Member
    {
        public string Place = string.Empty;
        public int BrandId;
        public int Joined;
        public bool Told;                        // told once that a price changed here by something else was put back

        public string District;
        public int Satisfaction = 50, Clean = 100, Stock = 100, Skill = 50;   // the game's own figures, 0 to 100
        public int Standards = 50;
        public int Customers, Takings;           // yesterday, by the game's order history
        public int X, Z;                         // its door, in whole metres
        public bool HasSpot, Seen;
        public int PriceLoss;                    // the customers its prices cost by the city's economy, per cent (0 or negative)
        public int Rec, Forgiven, Cannibal;      // the three parts of what the brand asks for here, per cent of customers
    }

    /// <summary>Somebody who wants to open a shop under a brand.</summary>
    public sealed class Applicant
    {
        public int Id;
        public int BrandId;
        public string Name = string.Empty;
        public Temper Temper;
        public int Capital;
        public int Experience;                   // years in the trade
        public int ShopsRun, ShopsClosed;        // shops run before, and how many of those closed
        public int Ability;                      // 0 to 100: not shown, only what it is made of
        public string District = string.Empty;
        public int Until;                        // the last day they wait
        public int From;                         // the franchise whose owner this is, for a second shop; 0 for a newcomer
    }

    /// <summary>A franchise agreement and its shop.</summary>
    public sealed class Franchise
    {
        public int Id;
        public int BrandId;
        public string Name = string.Empty;
        public Temper Temper;
        public int Ability;
        public string District = string.Empty;
        public string Place = string.Empty;      // the building, written as a business's place is
        public string GameName = string.Empty;   // the game's own name for the business there, kept (see BrandsGame)
        public Hold Hold = Hold.Books;
        public int Born = -1;                    // a converted shop's start day in the game, put back when the agreement ends
        public int X, Z;
        public bool HasSpot;
        public int Base;                         // customers an ordinary day brings, by the game's own formula
        public int Signed, Until;                // game days
        public int Term;                         // the agreement's length in days: a renewal adds it again
        public bool NoRenewal;                   // a renewal was asked for and not given: it runs out on its day
        public int EntryFee, RoyaltyBp, LevyBp;
        public bool Exclusive;
        public int True = 6000;                  // its standards, hundredths: what an inspection finds
        public int Seen = -1;                    // points, as last inspected; -1 for never
        public int SeenDay;
        public int Warnings, WarnedUntil, RetrainedUntil;
        public int Health;                       // the franchisee's cash
        public bool Trouble;
        public Ask Ask;
        public int AskUntil, AskAmount, AskRest;
        public int Suit;                         // the court's number for a dispute; 0 for none
        public int WaivedUntil;                  // no royalty before this day
        public int Takings, Royalty, Customers;  // yesterday; Royalty includes the levy
        public int Paid;                         // royalties and levy in all

        public int StandardsNow => True / 100;
    }

    /// <summary>A shop of the player's that trades under one of the city's chains.</summary>
    public sealed class Taken
    {
        public string Place = string.Empty;
        public int Chain;
        public int From, Until;
        public int Breach;                       // days running outside the chain's standards or prices
        public int Average;                      // an ordinary day's royalty, a moving average
        public int Paid;
        public bool Keep;                        // its prices are kept inside the chain's range (KeptPrices)
        public bool Told;                        // told once that a price changed here by something else was put back
        public int Yesterday;                    // the royalty paid this morning, on yesterday's takings

        public int Standards = 50, Prices = 1000;   // read each day, not saved
        public bool Seen;
    }

    /// <summary>Everything brands and franchises keep for one save. A look-up walks a short list.</summary>
    public sealed class BrandsState
    {
        /// <summary>
        /// A business moved to another building (BusinessMoves): its place under a brand and under a chain go with it. One already at the new place is the replaced business's and stays. The franchise
        /// records are the buildings' and are not moved.
        /// </summary>
        public int Moved(string from, string to, bool replaced)
        {
            int n = MoveRecords.Own(Members, m => m.Place, (m, p) => { m.Place = p; return m; }, from, to)
                    + MoveRecords.Own(Taken, t => t.Place, (t, p) => { t.Place = p; return t; }, from, to);
            for (int i = 0; i < Brands.Count && !replaced; i++)
            {
                if (Brands[i].Flagship == from && !string.IsNullOrEmpty(to))
                {
                    Brands[i].Flagship = to;   // the shop a brand's prices and hours are copied from
                    n++;
                }
            }
            return n;
        }

        public int Seed;
        public int FirstDay, LastDay;
        public int NextId = 1;
        public readonly List<Brand> Brands = new List<Brand>(4);
        public readonly List<Member> Members = new List<Member>(16);
        public readonly List<Applicant> Applicants = new List<Applicant>(4);
        public readonly List<Franchise> Franchises = new List<Franchise>(16);
        public readonly List<Taken> Taken = new List<Taken>(4);

        public Brand Brand(int id)
        {
            for (int i = 0; i < Brands.Count; i++)
            {
                if (Brands[i].Id == id)
                {
                    return Brands[i];
                }
            }
            return null;
        }

        public Member Member(string place)
        {
            for (int i = 0; place != null && i < Members.Count; i++)
            {
                if (string.Equals(Members[i].Place, place, StringComparison.Ordinal))
                {
                    return Members[i];
                }
            }
            return null;
        }

        public Franchise Franchise(int id)
        {
            for (int i = 0; i < Franchises.Count; i++)
            {
                if (Franchises[i].Id == id)
                {
                    return Franchises[i];
                }
            }
            return null;
        }

        public Applicant Applicant(int id)
        {
            for (int i = 0; i < Applicants.Count; i++)
            {
                if (Applicants[i].Id == id)
                {
                    return Applicants[i];
                }
            }
            return null;
        }

        public Taken TakenAt(string place)
        {
            for (int i = 0; place != null && i < Taken.Count; i++)
            {
                if (string.Equals(Taken[i].Place, place, StringComparison.Ordinal))
                {
                    return Taken[i];
                }
            }
            return null;
        }
    }
}

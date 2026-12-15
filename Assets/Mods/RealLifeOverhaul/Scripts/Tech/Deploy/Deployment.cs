using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// One product at work for one client: offered, signed (a pilot month first, or not), paid, ended. Money is cents at the start's prices; days are the game's. A deal is kept under its firm's
    /// place and follows the firm when it moves. Saved in <see cref="DeployStore"/>: new fields are appended at the end, and a few of them are for the failure side of a deal.
    /// </summary>
    public sealed class Deployment
    {
        public int Id;
        public string Place = string.Empty;       // the firm
        public int ProductId;                     // FirmsFile.ProductOf; a product that is gone ends the deal quietly
        public int Class;                         // DeployClass
        public int Size;                          // DeploySize of a listed client
        public int Client;                        // a listed client's market id; a department's brief number; an own business 0
        public string ClientPlace = string.Empty; // an own business's place key (follows moves)
        public string ClientName = string.Empty;  // as the page and the notices name it
        public int Brief;                         // DeployCatalogue.BriefOf
        public int Stage;                         // DeployStage
        public int Form;                          // DeployForm, set at signing
        public bool Exclusive, Pilot;
        public int Offered, OfferEnd, Start, End, LastBilled;   // days
        public long Value;                        // the year's value at the start's prices, fixed when offered
        public long Paid, Owed;                   // cents received and billed and not yet paid
        public int PayDay, Lag;                   // the day Owed arrives; the days after a bill
        public int Perf;                          // the result now, thousandths (0 to 1300)
        public long PerfSum;                      // the results of every day, summed...
        public int PerfDays;                      // ...and how many days
        public int Uplift;                        // thousandths of the covered base the product lifts the client by now
        public DeployMarks Marks0;                // the marks at signing (at the offer, until then), for the page
        public int Attempts, Repelled, Incidents, Contained;   // hacks tried at the client and what became of them
        public long Loss;                         // money the client lost, cents
        public int Claims;                        // suits filed
        public int Short, Weak;                   // days short of support; days in a row under the floor
        public int Gave = -1;                     // the points the engineers gave it today; -1 until a day has run (not saved)
        public int CallBy, Claim;                 // the day an incident call waits until (0 none); the suit's number
        public int LostTo = -1;                   // the rival product the offer was lost to; -1 none
        public int Told;                          // bits of the notices told once
        public int Renews;                        // the deal this offer renews; 0 none
        public long MonthSum;                     // the month's results, summed...
        public int MonthDays;                     // ...and how many days
        public int Bills;                         // bills sent
        public int Closed;                        // the day it ended, lapsed or was declined; 0 while open
        public int Perf0;                         // the result the marks give with no drift or shortfall (the page's), thousandths
        public long Gain;                         // what the client has gained of the product so far at its covered base, cents (modelled; an own business's customers are real)
        public int Mood;                          // basis points the deal has moved a listed client's share price in all
        public int Fame;                          // points of the public's trust a department's deal has moved in all
        public long CallLoss;                     // what the incident the firm has not yet called about cost the client, cents (the claim's size if it sues)
        public int MonthTries, MonthHits;         // this month's attempts at the client and those that got through, for the month's line
        public readonly List<DeployMonth> Months = new List<DeployMonth>(4);   // each bill's month as it went, newest last, at most DeployCatalogue.MonthsMost

        public const int ToldPaid = 1;            // the first payment was told
        public const int ToldRenewal = 2;         // a renewal was offered
        public const int ToldWinding = 4;         // the product was withdrawn: the deal winds down
        public const int ToldPilotLeft = 8;       // the client left after the pilot month
        public const int ToldByPlayer = 16;       // the player ended it
        public const int ToldShort = 32;          // the engineers' shortfall was told

        public DeployClass K => (DeployClass)Class;
        public DeployStage At => (DeployStage)Stage;

        /// <summary>Offered, or at work (a pilot month or the term).</summary>
        public bool Open => Stage == (int)DeployStage.Offered;
        public bool Running => Stage == (int)DeployStage.Pilot || Stage == (int)DeployStage.Active;
        public bool Over => Stage >= (int)DeployStage.Ended;

        /// <summary>Signed at some time: at work, or over after it was at work. An offer declined, lapsed or lost to a rival has no form, no term and no end of its own.</summary>
        public bool Signed => Running || Stage == (int)DeployStage.Ended || Stage == (int)DeployStage.Cancelled;

        /// <summary>The average result of the deal so far (thousandths); its marks' result with none yet.</summary>
        public int Average => PerfDays > 0 ? (int)(PerfSum / PerfDays) : Perf0;

        /// <summary>An incident the firm has not yet called the client about: the client waits for the call until <see cref="CallBy"/>.</summary>
        public bool Calling => CallBy > 0;

        /// <summary>A month of the deal as the history lists it: the day it was billed, the month's average result, the bill, and how many attacks came and got through.</summary>
        public void AddMonth(DeployMonth m)
        {
            Months.Add(m);
            while (Months.Count > DeployCatalogue.MonthsMost)
            {
                Months.RemoveAt(0);
            }
        }
    }

    /// <summary>One month of a deal for its page: the day of its bill, the average result, what was billed (cents at the start's prices), the attacks that came and got through.</summary>
    public struct DeployMonth
    {
        public int Day, Average, Tries, Hits;
        public long Billed;
    }

    /// <summary>What happened to a deal today, for the director to tell the player.</summary>
    public struct DeployNote
    {
        public int Deal, Kind;
        public long Amount;
        public int Day;
    }

    /// <summary>One product of a firm as a client sees it today: the product, its firm, its marks, and the firm's selling.</summary>
    public sealed class DeployInput
    {
        public Product P;
        public Firm Firm;
        public DeployMarks Marks;
        public int Selling;       // the firm's selling points a day
        public bool Moving;       // an AI model off sale while it is re-launched
    }

    /// <summary>One of the player's own businesses a deal may be with (its place, its name and its trade).</summary>
    public sealed class DeployOwn
    {
        public string Place = string.Empty;
        public string Name = string.Empty;
        public ClientTrade Trade;
        public long Year;                         // what it took yesterday over a money year, cents at the start's prices (the base a deal reaches; none: nothing to lift)
    }

    /// <summary>Everything the deployments keep in a save.</summary>
    public sealed class DeployFile
    {
        public int Seed, LastDay = -1, NextId = 1;
        public readonly List<Deployment> Deals = new List<Deployment>(DeployCatalogue.Most);

        public Deployment DealOf(int id)
        {
            for (int i = 0; i < Deals.Count; i++)
            {
                if (Deals[i].Id == id)
                {
                    return Deals[i];
                }
            }
            return null;
        }

        public int Next() => NextId++;

        /// <summary>Deals at work for a product.</summary>
        public int AtWork(int productId)
        {
            int n = 0;
            for (int i = 0; i < Deals.Count; i++)
            {
                n += Deals[i].ProductId == productId && Deals[i].Running ? 1 : 0;
            }
            return n;
        }
    }
}

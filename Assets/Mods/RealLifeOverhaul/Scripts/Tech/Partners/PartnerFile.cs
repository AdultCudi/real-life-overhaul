using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// One partnership: one product of one of the player's firms and one partner, on four terms agreed at the desk and a running ledger of what each side has put in. The share of
    /// the takings is never saved: it is worked each day from the ledger (<see cref="PartnerRules.Share"/>). Points in the ledger are thousandths of a point. Game-free.
    /// </summary>
    public sealed class Partnership
    {
        public int Id;
        public string Place = string.Empty;       // the firm
        public int ProductId;
        public int Kind;                          // PartnerKind
        public int Who;                           // a listed company's index (HiringCatalogue.RivalFirms), or a startup's id
        public string Called = string.Empty;      // the partner's name when it signed
        public int Start, End;                    // days; End is the term's last day
        public int Notice;                        // the day a notice the player gave runs out; 0 none
        public int Help, Brings, Costs;           // the terms, as the choices' places
        public long Advance;                      // cents at the start's prices paid up front; 0 none
        public long Recouped;                     // ...and how much of it the partner's share has earned back
        public long Head;                         // the head start of Mine: the work already built into the product, thousandths of a point
        public long Mine, Theirs;                 // the ledger: the firm's points and the partner's (with the worth of its money and its sales), thousandths of a point
        public long Paid;                         // cents at the start's prices paid to the partner out of the takings
        public long Carried;                      // cents at the start's prices of the product's costs the partner carried
        public int Low;                           // days running that the firm's name has been under PartnerCatalogue.LowName
        public int LastDay = -1;                  // the last day the ledger and the books were worked
        public int Term;                          // the term's place among PartnerCatalogue.TermMonths (appended to the saved record)
        public string Named = string.Empty;       // the product's name as last seen, for the notices of a deal whose product is gone (appended to the saved record)

        public long Owed => Advance > Recouped ? Advance - Recouped : 0;
    }

    /// <summary>A partner the player has asked to the desk: kept so many days, one a firm. Game-free.</summary>
    public sealed class PartnerApproach
    {
        public string Place = string.Empty;
        public int ProductId, Kind, Who, Day;
    }

    /// <summary>A partner that said no: it will not talk about that product until the day. Game-free.</summary>
    public sealed class PartnerRefusal
    {
        public string Place = string.Empty;
        public int ProductId, Kind, Who, Until;
    }

    /// <summary>A deal that is over, for the product's page. Game-free.</summary>
    public sealed class PartnerEnded
    {
        public int Day;
        public string Place = string.Empty, Called = string.Empty, Product = string.Empty;
        public int Why;                           // PartnerEnd
        public long Paid, Carried;                // cents at the start's prices over the deal
    }

    /// <summary>Everything partnerships keep in a save. Game-free.</summary>
    public sealed class PartnerFile
    {
        public int Seed, NextId = 1;
        public int LastDay = -1;                  // the last day the part ran: days it was off are given back to the deals' clocks
        public int Since = -1;                    // the day the part first ran on this save
        public readonly List<Partnership> Deals = new List<Partnership>(4);
        public readonly List<PartnerApproach> Approaches = new List<PartnerApproach>(2);
        public readonly List<PartnerRefusal> Refusals = new List<PartnerRefusal>(4);
        public readonly List<PartnerEnded> Log = new List<PartnerEnded>(PartnerCatalogue.LogMost);

        public int Next() => NextId++;

        public Partnership DealOf(int id)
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

        /// <summary>The deal on a product, or null: a product has at most one.</summary>
        public Partnership DealFor(int productId)
        {
            for (int i = 0; i < Deals.Count; i++)
            {
                if (Deals[i].ProductId == productId)
                {
                    return Deals[i];
                }
            }
            return null;
        }

        /// <summary>True when a deal, an approach, a refusal or a line of the log names the place (the firm's building).</summary>
        public bool HoldsPlace(string place)
        {
            for (int i = 0; i < Deals.Count; i++)
            {
                if (Deals[i].Place == place)
                {
                    return true;
                }
            }
            for (int i = 0; i < Approaches.Count; i++)
            {
                if (Approaches[i].Place == place)
                {
                    return true;
                }
            }
            for (int i = 0; i < Refusals.Count; i++)
            {
                if (Refusals[i].Place == place)
                {
                    return true;
                }
            }
            for (int i = 0; i < Log.Count; i++)
            {
                if (Log[i].Place == place)
                {
                    return true;
                }
            }
            return false;
        }

        public PartnerApproach ApproachOf(string place)
        {
            for (int i = 0; i < Approaches.Count; i++)
            {
                if (Approaches[i].Place == place)
                {
                    return Approaches[i];
                }
            }
            return null;
        }

        public PartnerRefusal RefusalOf(int productId, int kind, int who)
        {
            for (int i = 0; i < Refusals.Count; i++)
            {
                PartnerRefusal r = Refusals[i];
                if (r.ProductId == productId && r.Kind == kind && r.Who == who)
                {
                    return r;
                }
            }
            return null;
        }

        /// <summary>The deals a partner takes part in, the player's.</summary>
        public int DealsWith(int kind, int who)
        {
            int n = 0;
            for (int i = 0; i < Deals.Count; i++)
            {
                n += Deals[i].Kind == kind && Deals[i].Who == who ? 1 : 0;
            }
            return n;
        }

        /// <summary>An ended deal written first in the log; the oldest go when it is full.</summary>
        public void Say(PartnerEnded e)
        {
            Log.Insert(0, e);
            while (Log.Count > PartnerCatalogue.LogMost)
            {
                Log.RemoveAt(Log.Count - 1);
            }
        }

        /// <summary>
        /// Gives back the days the part was off: every clock of a deal, an approach and a refusal moves on so nothing lapses meanwhile. Returns the days given.
        /// </summary>
        public int Resume(int day)
        {
            int off = LastDay >= 0 && day > LastDay + 1 ? day - LastDay - 1 : 0;
            if (off <= 0)
            {
                return 0;
            }
            for (int i = 0; i < Deals.Count; i++)
            {
                Partnership d = Deals[i];
                d.End += off;
                d.Notice = d.Notice > 0 ? d.Notice + off : 0;
            }
            for (int i = 0; i < Approaches.Count; i++)
            {
                Approaches[i].Day += off;
            }
            for (int i = 0; i < Refusals.Count; i++)
            {
                Refusals[i].Until += off;
            }
            return off;
        }
    }
}

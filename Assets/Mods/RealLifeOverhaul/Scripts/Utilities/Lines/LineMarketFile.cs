using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>One rival tech firm's hall, as the market keeps it: when its next tender opens, who holds its line now and until when, and the tender open for it.</summary>
    public sealed class LineHall
    {
        public int NextOpen;            // the day its next tender opens; 0 when it is not yet scheduled
        public int Holder = -1;         // the bidder that serves it now (0 carriers, 1 to 3 the rivals, 4 the company); -1 none yet
        public int HolderUntil;         // the day that line ends
        public int OpenId = -1;         // the tender open for it, or -1
        public int Seq;                 // the tenders it has put out: a tender's number is built from it, so no other hall's tenders move it
    }

    /// <summary>One bidder's quote on a tender, frozen when the tender opened: the maker (0 the carriers, 1 to 3 a rival), its share of the carriers' list, its wait and its service level.</summary>
    public sealed class LineQuote
    {
        public int Maker, Share, Days, Uptime;
    }

    /// <summary>The player's company's bid on a tender: the two stances taken at the desk and the quote they came to, held as placed.</summary>
    public sealed class LineBid
    {
        public int Stance, Crew;        // the price stance (0 undercut, 1 match, 2 premium) and the crews (0 fast, 1 standard, 2 economy)
        public int Share, Days, FeeShare, Uptime;   // per mille of the carriers' list; days to go live; per mille of the company's usual fee; the service level
        public int PlacedDay;
        public bool Floored;            // the stance would have quoted under the company's cost plus its margin and was held at the floor
    }

    /// <summary>What a tender came to on its closing morning, kept so a reload or the option cannot change it.</summary>
    public sealed class LineResult
    {
        public int Winner = -1;         // the bidder (0 to 4)
        public int Share, Days;         // what it quoted
        public int Live;                // the day its line goes live
    }

    /// <summary>A rival firm's tender for a dedicated line: what it wants, the quotes the rivals made (frozen when it opened), the player's bid if any and the result once closed.</summary>
    public sealed class LineTender
    {
        public int Id, Hall;
        public string District = string.Empty;
        public int Step;
        public int OpenDay, CloseDay;
        public int Holder = -1;         // the bidder that served the hall when it opened (a renewal when there is one), -1 for a first tender
        public readonly List<LineQuote> Quotes = new List<LineQuote>(4);
        public LineBid Bid;             // null: the company has not bid
        public LineResult Result;       // null: still open
        public bool Told;               // the player has been told it opened

        public bool Closed => Result != null;

        public bool OpenOn(int day) => Result == null && day >= OpenDay && day < CloseDay;
    }

    /// <summary>A line the player's company won and carries: who, where, what size, at what price, and its life. Takings are booked from the day it is live to the day it ends.</summary>
    public sealed class LineHeld
    {
        public int TenderId, Hall;
        public string District = string.Empty;
        public int Step;
        public int Share, FeeShare;     // the price held, per mille of the carriers' list; the fee, per mille of the company's usual
        public int LiveDay, EndDay;     // the first day it bills and the day it stops (not counting it)
        public bool Installed;          // the installation's fee and cost are booked
        public bool Ended;
        public bool Renewal;            // it continues the line the company already carried (no installation, no wait)
        public long Taken;              // what it has taken so far, money
    }

    /// <summary>The line tenders of this save: the halls, the tenders and the lines held. A plain record the store writes and the director runs.</summary>
    public sealed class LineMarketFile
    {
        public int Since;               // the day the market began in this save (0 not yet): the halls' first tenders are counted from it
        public readonly LineHall[] Halls = NewHalls();
        public readonly List<LineTender> Tenders = new List<LineTender>(16);
        public readonly List<LineHeld> Lines = new List<LineHeld>(8);

        private static LineHall[] NewHalls()
        {
            var halls = new LineHall[LineMarketCatalogue.Halls];
            for (int i = 0; i < halls.Length; i++)
            {
                halls[i] = new LineHall();
            }
            return halls;
        }

        public LineTender Find(int id)
        {
            for (int i = 0; i < Tenders.Count; i++)
            {
                if (Tenders[i].Id == id)
                {
                    return Tenders[i];
                }
            }
            return null;
        }

        /// <summary>The oldest closed tender dropped while there are more than the books keep; an open tender is never dropped.</summary>
        public void Trim()
        {
            while (Tenders.Count > LineMarketCatalogue.TendersMost)
            {
                int drop = -1;
                for (int i = 0; i < Tenders.Count && drop < 0; i++)
                {
                    drop = Tenders[i].Closed ? i : drop;
                }
                if (drop < 0)
                {
                    break;
                }
                Tenders.RemoveAt(drop);
            }
            while (Lines.Count > LineMarketCatalogue.LinesMost)
            {
                int drop = -1;
                for (int i = 0; i < Lines.Count && drop < 0; i++)
                {
                    drop = Lines[i].Ended ? i : drop;
                }
                if (drop < 0)
                {
                    break;
                }
                Lines.RemoveAt(drop);
            }
        }

        public int LiveLines(int day)
        {
            int n = 0;
            for (int i = 0; i < Lines.Count; i++)
            {
                n += !Lines[i].Ended && day >= Lines[i].LiveDay && day < Lines[i].EndDay ? 1 : 0;
            }
            return n;
        }

        public bool HoldsAny()
        {
            for (int i = 0; i < Lines.Count; i++)
            {
                if (!Lines[i].Ended)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

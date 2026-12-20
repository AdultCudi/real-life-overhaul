using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>What the log tells. Saved as a number: never renumber.</summary>
    public enum LogKind
    {
        Incorporated = 0, Joined = 1, Left = 2, PoolIn = 3, PoolOut = 4, Strained = 5, Recovered = 6, Board = 7, BoardLapsed = 8, Unseated = 9, Reseated = 10, Dissolved = 11,
        DraftMade = 12, DraftLapsed = 13, DraftSigned = 14, HeadUnpaid = 15, Cover = 16, Merged = 17, Demerged = 18, Clash = 19,
        Bought = 20, BoughtMerged = 21, StartupHeld = 22, StartupMerged = 23, Dividend = 24, DraftRaced = 25, HeldGone = 26,
        TalksOpened = 27, TalksMerged = 28, TalksRefused = 29, TalksEnded = 30,
        Count = 31
    }

    /// <summary>A business of the player's that the group holds. A company (entity) is made of one or more of them.</summary>
    public sealed class HoldingSub
    {
        public string Place = string.Empty;
        public int Entity;              // the company it belongs to
        public bool InPool;             // its daily result is in the pool
        public int PoolSince;           // the day it last went into the pool
        public int RestUntil;           // it may not switch again before this day
        public int Culture;             // the Ventures sector of its business type: retail 0, food 1, office 2, leisure 3, industry 4
        public int Joined;              // the day the group took it on
        public long Value;              // what it was worth at joining, whole money
        public HowCame Came;
        public int Pending = -1;        // a switch asked for and not yet made: 1 into the pool, 0 out of it, -1 none (it is made at the next morning)

        // Read each day, never saved.
        public bool Seen;
        public long Result;             // yesterday's profit by the game's statement
        public long Takings;            // yesterday's takings
        public long Takings30;          // the last 30 days' takings
        public string Name = string.Empty;
    }

    /// <summary>A company: the unit the group counts. At first one for each subsidiary; a merger (stage C) puts two or more in one.</summary>
    public sealed class HoldingEntity
    {
        public int Id;
        public string Name = string.Empty;
        public int Created;
        public readonly List<string> Members = new List<string>(4);   // the places of its businesses, for a demerger
        public int ClashUntil;          // a merger's culture clash runs to this day
        public int ClashSteps;          // the Mondays of it already done
        public int IntegrationEnd;      // the daily integration cost runs to this day
        public int LastMerge;           // the day of the last merger into it
        public int DemergeRest;         // its members may not be merged or bought in before this day
        public bool TownHall;           // a town hall was held at the signing
        public int ClashDistance;       // the culture distance of the clash that is running, 0 to 2
        public long IntegrationDay;     // what the integration costs a day, whole money at the prices of the merger, until IntegrationEnd
        public int TalksRest;           // the boards' talks about it ended badly: no talks before this day
        public bool Joined;             // two tech firms of it stand on one cap table since their boards merged them, as the tech sector last said
    }

    /// <summary>The group's one draft: a paper prepared in the app and signed at the HQ's desk.</summary>
    public sealed class HoldingDraft
    {
        public DraftKind Kind;
        public int A, B;                // companies it is about (stage C), or the number a feature outside the group gives
        public string Target = string.Empty;   // the place or the key of what it is about
        public long Price;              // the quote, whole money at the day's prices
        public int QuoteDay;            // the day it was quoted
        public int Expires;             // the last day the quote stands
        public bool Straight;           // a purchase merged straight in
        public string TechPlace = string.Empty;
        public int StartupId, RivalId;
        public string Seller = string.Empty;    // the rival's id of the game's, for a business bought: it must still be theirs at the signing
        public string Business = string.Empty;  // its name as the game has it, so that a business that closed and was replaced is not taken for it
        public string Label = string.Empty;   // what the paper names, for the page
        public int Extra;               // a number a feature outside the group keeps with its draft

        public bool Any => Kind != DraftKind.None;
    }

    /// <summary>A startup the group holds outright (stage B).</summary>
    public sealed class HeldStartup
    {
        public int Id;
        public long Paid;
        public int Day;
        public int LastDividend;
        public string Name = string.Empty;
    }

    /// <summary>One line of the log.</summary>
    public struct LogRow
    {
        public int Day;
        public LogKind Kind;
        public string Name;
        public long A, B;
    }

    /// <summary>
    /// The group of one save: its header, its subsidiaries, companies, the draft, the pool's ledger, the held startups and the log. Game-free. Nothing here reads the game.
    /// </summary>
    public sealed class HoldingFile
    {
        // The header.
        public int Seed;
        public string HqPlace = string.Empty;
        public int Incorporated = -1;           // the day the group was signed; -1 while only a draft exists
        public GroupState State = GroupState.Seated;
        public int UnseatedFrom;
        public Course Course;
        public int CourseUntil;
        public int NextBoard;                   // the day the next board meeting is due
        public int LastBoard = -1;
        public int NegDays;                     // days running the pool has been under zero
        public int CalmDays;                    // days running it has been at zero or over
        public int HeadUnpaid;                  // days running the head office cost could not be paid
        public int NextId = 1;
        public bool Strained;
        public Care Care;
        public int CareUntil;
        public int LastDay;                     // the last day the group's day ran
        public int HeadPaidDay = -1;            // the last day the head office cost was settled

        public readonly List<HoldingSub> Subs = new List<HoldingSub>(8);
        public readonly List<HoldingEntity> Concerns = new List<HoldingEntity>(8);
        public readonly HoldingDraft Draft = new HoldingDraft();
        public BoardTalks Talks;                // the boards' talks about a merger with outside owners; null when none stand
        public readonly long[] Ring = new long[HoldingCatalogue.PoolWindow];
        public int RingAt;
        public readonly List<HeldStartup> Held = new List<HeldStartup>(2);
        public readonly List<LogRow> Log = new List<LogRow>(HoldingCatalogue.LogMost);

        /// <summary>True once the group is signed: before that only a draft of it may exist.</summary>
        public bool Signed => Incorporated >= 0;

        public bool Seated => Signed && State == GroupState.Seated;

        public HoldingSub Sub(string place)
        {
            for (int i = 0; place != null && i < Subs.Count; i++)
            {
                if (string.Equals(Subs[i].Place, place, StringComparison.Ordinal))
                {
                    return Subs[i];
                }
            }
            return null;
        }

        public HoldingEntity Entity(int id)
        {
            for (int i = 0; i < Concerns.Count; i++)
            {
                if (Concerns[i].Id == id)
                {
                    return Concerns[i];
                }
            }
            return null;
        }

        /// <summary>How many companies the group counts: the distinct companies of its subsidiaries.</summary>
        public int Companies()
        {
            int n = 0;
            for (int i = 0; i < Subs.Count; i++)
            {
                bool first = true;
                for (int j = 0; j < i && first; j++)
                {
                    first = Subs[j].Entity != Subs[i].Entity;
                }
                n += first ? 1 : 0;
            }
            return n;
        }

        /// <summary>How many subsidiaries a company holds.</summary>
        public int MembersOf(int entity)
        {
            int n = 0;
            for (int i = 0; i < Subs.Count; i++)
            {
                n += Subs[i].Entity == entity ? 1 : 0;
            }
            return n;
        }

        /// <summary>The pool's last <see cref="HoldingCatalogue.PoolWindow"/> days of results added up.</summary>
        public long Pool30()
        {
            long sum = 0;
            for (int i = 0; i < Ring.Length; i++)
            {
                sum += Ring[i];
            }
            return sum;
        }

        public void Add(LogKind kind, int day, string name, long a = 0, long b = 0)
        {
            Log.Add(new LogRow { Day = day, Kind = kind, Name = name ?? string.Empty, A = a, B = b });
            while (Log.Count > HoldingCatalogue.LogMost)
            {
                Log.RemoveAt(0);
            }
        }

        /// <summary>
        /// A business moved to another building (Core/BusinessMoves): the places that name it follow. A subsidiary of the group at the new place stays as it is
        /// (a business of the player's was replaced there). Returns the records moved.
        /// </summary>
        public int Moved(string from, string to, bool replaced)
        {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to)
            {
                return 0;
            }
            int n = MoveRecords.Own(Subs, s => s.Place, (s, p) =>
            {
                s.Place = p;
                return s;
            }, from, to);
            if (string.Equals(HqPlace, from, StringComparison.Ordinal))
            {
                HqPlace = to;
                n++;
            }
            for (int i = 0; i < Concerns.Count; i++)
            {
                List<string> members = Concerns[i].Members;
                int at = members.IndexOf(from);
                if (at >= 0 && !members.Contains(to))
                {
                    members[at] = to;
                    n++;
                }
            }
            if (string.Equals(Draft.Target, from, StringComparison.Ordinal))
            {
                Draft.Target = to;
                n++;
            }
            if (string.Equals(Draft.TechPlace, from, StringComparison.Ordinal))
            {
                Draft.TechPlace = to;   // the firm a bought startup is to be folded into
                n++;
            }
            if (Talks != null && string.Equals(Talks.PlaceS, from, StringComparison.Ordinal))
            {
                Talks.PlaceS = to;
                n++;
            }
            if (Talks != null && string.Equals(Talks.PlaceO, from, StringComparison.Ordinal))
            {
                Talks.PlaceO = to;
                n++;
            }
            return n;
        }
    }
}

using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>What the owners of a firm weigh in a merger. Saved nowhere as a number but the order is the texts': never reorder.</summary>
    public enum BoardWant
    {
        Value = 0,      // what their lines are worth in the joint firm against what they were worth
        Profit = 1,     // the daily profit the joint firm earns on each unit of value, against theirs alone
        Growth = 2,     // how fast the joint firm grows against how fast theirs did
        Debt = 3,       // what the joint firm owes against what it is worth, against theirs
        Control = 4,    // their say: the player's half, an investor's share of the votes
        Terms = 5,      // how safely their preference is covered when the preferences of two firms stand on one table
        Count = 6
    }

    /// <summary>Where the boards' talks stand. Saved as a number.</summary>
    public enum TalksState
    {
        Open = 0,       // terms are being set; the boards may sit
        Notice = 1      // the boards agreed; the shareholders have been given notice and vote on <see cref="BoardTalks.VoteDay"/>
    }

    /// <summary>What the last sitting said. Saved as a number.</summary>
    public enum SittingResult
    {
        None = 0, Agreed = 1, Refused = 2, Adjourned = 3
    }

    /// <summary>Why the boards cannot talk now, or Ok.</summary>
    public enum BoardWhy
    {
        Ok = 0, NoSuch = 1, Same = 2, NotSeated = 3, Strained = 4, NotPooled = 5, Rest = 6, TooBig = 7, InSession = 8, NoFirm = 9, TwoBoards = 10, Raising = 11, BothPublic = 12,
        Talking = 13, Off = 14, NoValue = 15, NoPlan = 16, Cash = 17, TooManyLines = 18, Plain = 19, PublicOther = 20, Contract = 21, OnWay = 22
    }

    /// <summary>
    /// The boards' talks the group keeps, one at a time: two companies, the firms whose cap tables become one, the terms, and how the sittings have gone. Saved in part b of the group's line.
    /// </summary>
    public sealed class BoardTalks
    {
        public int Id;                  // a number for the rolls: every talks has its own, so no two draw the same
        public int A, B;                // the companies; A opened the talks
        public string PlaceS = string.Empty, PlaceO = string.Empty;   // the firms: the one that runs the joint company, and the one that joins it
        public int PremiumBp, CashBp;   // the terms of the exchange
        public bool Seat;               // the joining firm's largest venture firm is given a seat, when one can be given (BoardPlan.SeatFree)
        public int Staff;               // how the staff are brought together: 0 gently, 1 hard (a cheaper integration, more profit counted on, more mood lost)
        public int Lines;               // 0 every product line kept, 1 two lines in one market become the stronger
        public int Opened, Expires;     // the day the talks began, and the last day they stand
        public int Opinion;             // the day a fairness opinion was bought, 0 none
        public int Sittings;            // held
        public int Next;                // the first day the boards may sit again
        public TalksState State;
        public int VoteDay;             // the day the shareholders vote (State Notice)
        public SittingResult Last;      // what the last sitting said
        public int LastKind, LastWho;   // the owners who held it up, as <see cref="BoardRules.Key"/> reads them
        public int LastWant;            // ...and what weighed most with them (a <see cref="BoardWant"/>)
        public int LastDay;
    }

    /// <summary>What one body of owners weighs and would get, as the boards' plan has it. Whole money at today's prices. Made by the wiring from the cap tables.</summary>
    public sealed class BoardGroup
    {
        public int Kind, Who;           // the holder's kind (Tech's HolderKind) and, for a venture firm, which one
        public int Sides;               // 1 it holds in the firm that runs the joint company, 2 in the one that joins it, 3 in both
        public int Pull;                // which way the exchange serves it: 1 less for the joining firm (it holds the larger share of the firm that runs it), 2 more
        public int Seats;               // board seats it holds in the two boards
        public int SeatsAfter;
        public int Temper;              // 0 to 1000: how hard it is to please (a venture firm's diligence); 500 for the others
        public long ValueBefore, ValueAfter, CashIn;
        public long PrefBefore, PrefAfter;
        public int ShareBeforeMille, ShareAfterMille;
        public string Name = string.Empty;
        public int Key => BoardRules.Key(Kind, Who);
    }

    /// <summary>One firm as the boards see it: its worth, its daily profit, how it grows, what it owes. Whole money at today's prices.</summary>
    public struct BoardSide
    {
        public string Place, Name;
        public long Value, ProfitDay, Debt;
        public int GrowthBp;
        public bool Listed;
        public int Staff;
        public bool Capped;             // it has outside owners on a cap table of its own
    }

    /// <summary>What the talks would do now at their terms: both firms, every body of owners before and after, the cash, and who loses control. Made by the wiring and read by the rules.</summary>
    public sealed class BoardPlan
    {
        public BoardWhy Why;
        public BoardSide S, O;
        public readonly List<BoardGroup> Groups = new List<BoardGroup>(12);
        public long Cash;               // paid by the player to the other firm's outside owners, whole money
        public int RatioMille;          // joint-firm shares for 1000 of the joining firm's
        public int PlayerBeforeS, PlayerBeforeO, PlayerAfter;
        public bool ControlLost;
        public int CoverS, CoverO, CoverJoint;
        public bool PublicS;            // the firm that runs it trades: its shareholders vote
        public long Fee;                // the group's merger fee, whole money
        public long Integration;
        public long OpinionFee;         // what a fairness opinion costs
        public bool Overlap;            // the two firms have a product in the same market: <see cref="BoardTalks.Lines"/> has something to do
        public bool SeatFree;           // the joining firm's largest venture firm sits on neither board yet: <see cref="BoardTalks.Seat"/> has something to do
        public bool Ok => Why == BoardWhy.Ok;
    }

    /// <summary>What one body of owners says, with the figures it said it from.</summary>
    public struct BoardVerdict
    {
        public int Key, Kind, Who;
        public int Chance;              // thousandths that it agrees, 50 to 950; 1000 for the player
        public bool Required;           // its agreement is needed: it holds a seat or a large stake
        public bool Votes;              // the shareholders' vote, not the board's
        public int Lean;                // -100 to 100: how far its wants are met
        public int Want, Against;       // what weighs most for it, and what weighs most against (a BoardWant); -1 none
        public int ScoreWant, ScoreAgainst;
        public bool Unmet => Against >= 0 && ScoreAgainst < 0;
    }

    /// <summary>The make-up of a sitting's answer.</summary>
    public struct SittingOutcome
    {
        public bool Agreed;
        public int Kind, Who, Want;     // who held it up, when it is not agreed, and the want that weighs against the terms with it (-1: none does, it was not won over)
        public int Votes, Needed;       // owners that agreed of those whose say was needed
    }

    /// <summary>One body of owners as the Boards page shows it: its lines before and after, how likely it is to agree, and what it wants.</summary>
    public sealed class BoardOwnerFacts
    {
        public string Name = string.Empty;
        public int Kind, Who, Chance, Lean, Want, Against, ScoreWant, ScoreAgainst;
        public int Pull;                // which way the exchange serves it (BoardGroup.Pull): 1 less for the joining firm, 2 more
        public bool Required, Votes;
        public long ValueBefore, ValueAfter, CashIn;
        public int ShareBeforeMille, ShareAfterMille, Seats, SeatsAfter;
    }

    /// <summary>Two companies that could hold talks, or why they cannot.</summary>
    public sealed class BoardPairFacts
    {
        public int A, B;
        public string NameA = string.Empty, NameB = string.Empty;
        public BoardWhy Why;
        public int Rest;
    }

    /// <summary>The Boards page's facts, filled by the director on both interfaces: the talks that stand with the plan at their terms and every owner's answer, or the pairs that could talk.</summary>
    public sealed class BoardFacts
    {
        public bool Run;                // the feature is on and the tech sector can be read
        public bool Stand;              // talks stand
        public BoardTalks Talks;
        public string RunName = string.Empty, JoinName = string.Empty, NameA = string.Empty, NameB = string.Empty;
        public BoardPlan Plan;
        public readonly List<BoardOwnerFacts> Owners = new List<BoardOwnerFacts>(12);
        public readonly List<BoardPairFacts> Pairs = new List<BoardPairFacts>(8);
        public int Overall, Day;        // thousandths that every needed body agrees at one sitting, and the day read
        public bool Backed, Advised, PublicToo;
        public int SittingsLeft, NextIn, ExpiresIn, VoteIn;
        public long Fee, Cash, OpinionFee, Daily, Integration;
        public string Blocked = string.Empty;   // a text key: why the boards cannot sit now, or empty
        public int ChanceVote;          // the public's own chance, thousandths, when it votes
        public BoardWhy Why;            // why the talks that stand cannot go on now by the group's own rules or the plan, or Ok
        public int Rest;                // days of rest behind that reason
        public bool AtHouse;            // the shareholders' meeting is held at the Exchange House's desk; false: from this page
        public string HouseWords = string.Empty;   // where that is, in words
        public bool CanSwap;            // the other firm could run the joint company instead
        public bool Desks;              // desk sessions are on: the boards can sit
        public int Options;             // the talks' own switch is on (1) or off (0)

        public void Clear()
        {
            Run = false;
            Stand = false;
            Talks = null;
            Plan = null;
            RunName = JoinName = NameA = NameB = string.Empty;
            Owners.Clear();
            Pairs.Clear();
            Overall = ChanceVote = 0;
            Backed = Advised = PublicToo = false;
            SittingsLeft = NextIn = ExpiresIn = VoteIn = 0;
            Fee = Cash = OpinionFee = Daily = Integration = 0;
            Blocked = string.Empty;
            Why = BoardWhy.Ok;
            Rest = 0;
            AtHouse = CanSwap = Desks = false;
            HouseWords = string.Empty;
            Options = 0;
        }
    }
}

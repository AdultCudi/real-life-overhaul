using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>How a figure on a page is inked: plain, good, a warning, bad.</summary>
    public enum HoldingTone
    {
        Plain = 0, Good = 1, Warn = 2, Bad = 3
    }

    /// <summary>One line of a page: a label and its value, or a requirement kept or not.</summary>
    public struct HoldingLine
    {
        public string Label, Value;
        public HoldingTone Tone;
        public bool Check;              // a requirement: Met says whether it is kept
        public bool Met;
    }

    /// <summary>A subsidiary as the pages show it.</summary>
    public sealed class HoldingSubFacts
    {
        public string Place = string.Empty, Name = string.Empty, Type = string.Empty, Company = string.Empty;
        public int Members, Joined, Culture;
        public bool InPool, Covered, HasBooks;
        public int Pending = -1;        // a switch asked for: 1 in, 0 out, -1 none
        public int RestLeft;            // days before it may switch
        public long Takings30, Profit30, Result;

        // The company it belongs to (stage C).
        public int Entity;
        public string MembersText = string.Empty;       // the names of the businesses of its company, when it holds more than one
        public long CompanyValue;                       // the company's value: 60 days of profit of its businesses
        public int Rest;                                // days the company rests from a merger or a demerger
        public int ClashLeft, IntegrationLeft;          // days a clash and an integration still run
        public long IntegrationDay;                     // what the integration costs a day
        public DemergeWhy DemergeWhy;                   // whether the company may be split now
        public int DemergeWait;                         // days before a merged company may be split
        public long DemergeFee;
    }

    /// <summary>A company a chosen company could merge with, as the pages show it: what it would cost and why it cannot be, if it cannot.</summary>
    public sealed class HoldingPartner
    {
        public int Entity;
        public string Name = string.Empty, Place = string.Empty, Culture = string.Empty;
        public int Members, Distance, Rest;
        public long Fee, Integration, Daily, Saved;
        public MergeWhy Why;
        public BoardWhy Board = BoardWhy.NoSuch;   // for a partner refused for a firm's investors: whether the two boards can talk (stage D), and the days of rest behind a no
        public int BoardRest;
    }

    /// <summary>One of the five synergies as the Synergies tab shows it.</summary>
    public sealed class HoldingSynergyFacts
    {
        public int Kind;                // 0 hosting, 1 purchasing, 2 cross-promotion, 3 cover and licences, 4 the pooled lab
        public bool Active;             // at least one business is in it now
        public int Count;               // businesses (companies, for cover) it reaches
        public int Param;               // thousandths. Hosting: the rate paid. Purchasing: the most off. Promotion: the share of a campaign's lift. Cover: the greatest cut. Lab: the share given
        public long Last, Total;        // what it saved yesterday and since the game was loaded, whole money (promotion counts nothing in money; the pooled lab counts thousandths of a research point)
    }

    /// <summary>One way a purchase on the paper can join the group: kept apart, or folded into a company or a tech firm. What it costs more and why it cannot be, if it cannot.</summary>
    public sealed class HoldingJoin
    {
        public int Kind;                // 0 kept apart (a business a company of its own, a startup held), 1 merged into a company, 2 folded into a tech firm
        public int Entity;              // the company, for kind 1
        public string Place = string.Empty, Label = string.Empty;
        public long Merge, Daily;       // the merger fee more, and the integration a day (kind 1)
        public int Distance;            // the culture distance of the clash (kind 1)
        public int Rest;                // days the company still rests from a merger or a demerger (kind 1)
        public MergeWhy Why;            // why it cannot be chosen (kind 1)
        public bool Chosen;
    }

    /// <summary>A startup the group holds outright, as the Deals page shows it.</summary>
    public sealed class HoldingHeldFacts
    {
        public int Id, In;              // In: days before its next dividend
        public string Name = string.Empty;
        public long Paid, Monthly, Dividend;
        public bool Gone;               // it is no longer there or no longer held outright
    }

    /// <summary>A line of the log as the pages show it.</summary>
    public struct HoldingLogFacts
    {
        public int Day;
        public LogKind Kind;
        public string Name;
        public long A, B;
    }

    /// <summary>
    /// Everything the Group app's pages show, on both interfaces, filled by the director from its state and the last read of the game: the old app and the kit's pages write the same
    /// lines from it (<see cref="HoldingView"/>). Game-free.
    /// </summary>
    public sealed class HoldingFacts
    {
        public bool Ready;
        public string OffKey = string.Empty;    // why it is not running: a text key
        public bool InSession;
        public bool NoDesks;                    // desk sessions are off: no paper can be signed, no board sat
        public int Day, Level;

        // The requirements, read live.
        public UnlockResult Unlock;
        public int ShopsNow;
        public long TakingsNow;
        public bool HasHq;
        public int Workstations;
        public string BestHq = string.Empty, BestHqPlace = string.Empty;
        public bool Diploma, Question, TaxLate;

        // The group.
        public bool Signed;
        public GroupState State;

        /// <summary>True while the group is to be founded: it was never signed, or it was dissolved (no new seat in time) and can be signed again.</summary>
        public bool Founding => !Signed || State == GroupState.Dissolved;
        public string HqPlace = string.Empty, HqName = string.Empty;
        public int UnseatLeft;
        public int Companies, Subs;
        public long Pool30;
        public bool Covered, Strained;
        public long HeadDay;
        public int Capture, ClashLoss, SpanLoss;
        public Course Course;
        public int CourseLeft;
        public Care Care;
        public bool HasBoard, BoardDue;
        public int NextBoardIn;
        public long Takings30, Profit30;
        public int NegDays, CalmDays, HeadUnpaid;
        public int Held;                        // startups the group holds outright
        public long Fee;                        // the incorporation fee at today's prices

        // The draft.
        public DraftKind DraftKind;
        public string DraftLabel = string.Empty, DraftTarget = string.Empty;
        public long DraftPrice, DraftPriceNow;
        public int QuoteLeft;
        public Refuse DraftWhy;
        public bool CanDraft;                   // the incorporation can be drafted now

        // What the Companies page asks for: the company whose merger partners are listed (0 for none). Set by the page before the facts are filled; the facts leave it as it is.
        public int PartnersFor;
        public long CompanyNow;                 // the value of the company asked for
        public readonly List<HoldingPartner> Partners = new List<HoldingPartner>(8);
        public readonly List<HoldingSynergyFacts> Synergies = new List<HoldingSynergyFacts>(HoldingCatalogue.Synergies);
        public int Linked;                      // businesses with a link to another
        public long MergeSaving;                // what a merger saves a day on the head office

        public readonly List<HoldingSubFacts> SubList = new List<HoldingSubFacts>(12);
        public readonly List<HoldingLogFacts> LogList = new List<HoldingLogFacts>(HoldingCatalogue.LogMost);
        public readonly List<HoldingTarget> Targets = new List<HoldingTarget>(8);

        // Acquisitions (stage B). WantDeals is set by the Deals page: the rivals' businesses and the startups are read only then.
        public bool WantDeals;
        public readonly List<HoldingJoin> Joins = new List<HoldingJoin>(6);
        public PurchaseQuote Purchase;          // the lines of the purchase on the paper
        public readonly List<HoldingHeldFacts> HeldList = new List<HoldingHeldFacts>(4);

        // The boards' talks (stage D). WantBoards is set by the Boards tab: the pairs of companies that could talk are read only then.
        public bool WantBoards;
        public readonly BoardFacts Boards = new BoardFacts();
        public bool TalksStand;                 // talks stand, whatever the tab: the Boards tab is marked

        public bool HasDraft => DraftKind != DraftKind.None;
    }
}

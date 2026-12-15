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
        public long Fee;                        // the incorporation fee at today's prices

        // The draft.
        public DraftKind DraftKind;
        public string DraftLabel = string.Empty, DraftTarget = string.Empty;
        public long DraftPrice, DraftPriceNow;
        public int QuoteLeft;
        public Refuse DraftWhy;
        public bool CanDraft;                   // the incorporation can be drafted now

        public readonly List<HoldingSubFacts> SubList = new List<HoldingSubFacts>(12);
        public readonly List<HoldingLogFacts> LogList = new List<HoldingLogFacts>(HoldingCatalogue.LogMost);
        public readonly List<HoldingTarget> Targets = new List<HoldingTarget>(8);

        public bool HasDraft => DraftKind != DraftKind.None;
    }
}

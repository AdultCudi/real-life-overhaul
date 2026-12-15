using System.Collections.Generic;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>The tone a cell or a line is written in on both interfaces: plain, good, to do, bad.</summary>
    public enum LineTone : byte
    {
        Plain = 0, Green = 1, Yellow = 2, Red = 3
    }

    /// <summary>The kind of a row of the Lines tab.</summary>
    public enum LineRowKind : byte
    {
        Tender = 0, Held = 1, Result = 2
    }

    /// <summary>One row of the Lines tab as words and sort keys: the same for the game's table and the kit's. Plain data; nothing per frame.</summary>
    public sealed class LineRowView
    {
        public string Id = string.Empty;        // "t|7", "l|7" or "r|7": the tender's number
        public LineRowKind Kind;
        public string Buyer = string.Empty, District = string.Empty, Size = string.Empty, Going = string.Empty, When = string.Empty, State = string.Empty;
        public LineTone Tone;
        public int Mbps, GoingMoney, WhenDay;   // the sort keys of the size, the price and the day
        public bool Ended;                      // a line held that has ended: the rows put those after the live ones
    }

    /// <summary>A line of the box beside the table: a label and its value, with a tone.</summary>
    public struct LineBoxLine
    {
        public string Label, Value;
        public LineTone Tone;
    }

    /// <summary>The words of the box for the row picked, or for none: a title, a sentence, its lines, notes and whether the player can be sent to the desk from it.</summary>
    public sealed class LineBoxView
    {
        public string Title = string.Empty, Intro = string.Empty;
        public string Chip = string.Empty;
        public LineTone ChipTone;
        public readonly List<LineBoxLine> Lines = new List<LineBoxLine>(12);
        public readonly List<string> Notes = new List<string>(4);
        public bool CanGo;                      // a bid can be made at the desk: the button that sets the destination is offered

        public void Add(string label, string value, LineTone tone = LineTone.Plain)
        {
            Lines.Add(new LineBoxLine { Label = label, Value = value, Tone = tone });
        }

        public void Clear()
        {
            Title = Intro = Chip = string.Empty;
            ChipTone = LineTone.Plain;
            Lines.Clear();
            Notes.Clear();
            CanGo = false;
        }
    }
}

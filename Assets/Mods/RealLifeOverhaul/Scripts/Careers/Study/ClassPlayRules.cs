using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Careers
{
    /// <summary>What the computer at home offers beside Pass the time: the class button (<see cref="Class"/>, now or greyed) and the homework button.</summary>
    public struct ComputerOffer
    {
        public int Class;      // the course whose online class the class button is for; -1 for no class button
        public bool ClassNow;  // ...its class can be attended now (else the button is greyed with NextAt)
        public int NextAt;     // ...its next class, day * 1440 + its starting minute; -1 while it is on now
        public int Homework;   // the course whose homework the homework button is for; -1 for no homework button

        public bool Any => Class >= 0 || Homework >= 0;

        public static ComputerOffer None => new ComputerOffer { Class = -1, NextAt = -1, Homework = -1 };
    }

    /// <summary>How a class, a piece of homework or an exam at a desk or a computer ended, as <see cref="ClassTally.Settle"/> says it once.</summary>
    public enum TallyEnd
    {
        Settled = 0,     // it had been settled already: nothing more is counted
        CalledOff = 1,   // it ended before it began (the walk there called off): nothing is counted, nothing is said
        Counted = 2      // it had begun: its minutes are counted, once
    }

    /// <summary>
    /// The minutes of one class, homework or exam at a desk or computer, or of a shift, a session or a routine on the game's
    /// panel, from the moment the player sits (or sets to work), counted once however it ends. Begun with the game's clock
    /// (<see cref="Begin(int)"/>), the minutes are the clock's since then: the game's panel performs a skip's minutes as it
    /// goes and again at its end, or not at all when its own Update does not run under the skip, so the sum of what it
    /// performs is neither here nor there. Every activity of the mod that offers the time machine counts by it. Game-free.
    /// </summary>
    public sealed class ClassTally
    {
        public readonly int Length;   // game minutes the sitting is for
        private bool _clocked;        // begun with the game's clock: the minutes are the clock's
        private int _from;            // ...the clock's minute the player sat down at
        public int Done { get; private set; }
        public bool Begun { get; private set; }
        public bool Over { get; private set; }

        public ClassTally(int length)
        {
            Length = Math.Max(1, length);
        }

        /// <summary>The player has sat down: from now on the minutes the game's panel performs count.</summary>
        public void Begin()
        {
            if (!Over)
            {
                Begun = true;
            }
        }

        /// <summary>The player has sat down at this minute of the game's clock (the save's minutes since day 0): from now on the clock's minutes count.</summary>
        public void Begin(int clock)
        {
            if (!Over)
            {
                Begun = true;
                _clocked = true;
                _from = clock;
            }
        }

        /// <summary>
        /// The player sets to work at this minute of the game's clock with <paramref name="done"/> minutes behind them already (a session
        /// taken up from a save): the clock's minutes count on from there.
        /// </summary>
        public void Begin(int clock, int done)
        {
            if (!Over)
            {
                Begin(clock);
                Done = Math.Max(0, Math.Min(Length, done));
                _from = clock - Done;
            }
        }

        /// <summary>Minutes of the game's clock passed while sitting. True once the whole length has passed.</summary>
        public bool Add(int minutes)
        {
            if (!Begun || Over || minutes <= 0)
            {
                return Begun && !Over && Done >= Length;
            }
            Done = Math.Min(Length, Done + minutes);
            return Done >= Length;
        }

        /// <summary>The game's panel performs minutes with the clock now at <paramref name="clock"/>: a tally begun with the clock counts the clock's. True once the whole length has passed.</summary>
        public bool Add(int minutes, int clock)
        {
            if (!_clocked)
            {
                return Add(minutes);
            }
            if (Begun && !Over)
            {
                Clock(clock);
            }
            return Begun && !Over && Done >= Length;
        }

        // The minutes sat by the clock, never fewer than counted already and never more than the length.
        private void Clock(int clock)
        {
            long sat = (long)clock - _from;
            if (sat > Done)
            {
                Done = sat >= Length ? Length : (int)sat;
            }
        }

        /// <summary>The minutes still to go, for the game's panel and its skip time.</summary>
        public int Left => Math.Max(0, Length - Done);

        /// <summary>The end with the clock now at <paramref name="clock"/>, said once: a tally begun with the clock counts every minute the clock passed while sitting.</summary>
        public TallyEnd Settle(int clock, out int minutes, out bool whole)
        {
            if (_clocked && Begun && !Over)
            {
                Clock(clock);
            }
            return Settle(out minutes, out whole);
        }

        /// <summary>The end, said once: how it ended, the minutes to count and whether the whole was sat.</summary>
        public TallyEnd Settle(out int minutes, out bool whole)
        {
            minutes = 0;
            whole = false;
            if (Over)
            {
                return TallyEnd.Settled;
            }
            Over = true;
            if (!Begun)
            {
                return TallyEnd.CalledOff;
            }
            minutes = Done;
            whole = Done >= Length;
            return TallyEnd.Counted;
        }
    }

    /// <summary>How a study desk of the school, or a classroom door of the university, comes to the game's activity panel (<see cref="ClassPlayRules.WayToDesk"/>).</summary>
    public enum DeskWay
    {
        GameStudy = 0,   // the game's own study panel (the door's StartLearning), given the class by the mod's desk as it opens
        OwnPanel = 1     // the desk's own activity of the mod's, which is not the game's StudyActivity, on the game's panel
    }

    /// <summary>What a course's own desk begins now (<see cref="ClassPlayRules.AtDesk"/>): the class or the exam, and if not, why.</summary>
    public struct DeskStart
    {
        public SittingKind Kind;   // the class, or the exam
        public bool On;            // ...it is on now: only the player's seat (busy, too tired) can stop it
        public bool Can;           // ...and it can be begun now
        public string Why;         // the reason key while it cannot; null when it can
    }

    /// <summary>Game-free rules for classes played as the game's own studying: which button a computer shows, and where a class is held.</summary>
    public static class ClassPlayRules
    {
        /// <summary>
        /// The one rule for what a course's own desk (a university classroom, a desk of the school) begins now, read alike by the
        /// desk's panel at its door and by the Campus app's Attend and Sit: the class first, then the exam. classWhy and examWhy
        /// are the course's reasons (null when possible); seatWhy is why the player cannot sit down now (busy, too tired), or null;
        /// away: asked by the Campus app, which walks the player to the classroom, so being elsewhere is no reason.
        /// </summary>
        public static DeskStart AtDesk(string classWhy, string examWhy, bool feeLate, string seatWhy, bool away)
        {
            bool cls = Excused(classWhy, away), exam = Excused(examWhy, away);
            var start = new DeskStart { Kind = !cls && exam ? SittingKind.Exam : SittingKind.Class, On = cls || exam };
            if (!start.On)
            {
                start.Why = feeLate ? "reallife_study_why_fee_owed" : examWhy != "reallife_study_why_no_exam" ? examWhy : classWhy;
                return start;
            }
            start.Why = seatWhy;
            start.Can = seatWhy == null;
            return start;
        }

        /// <summary>True if a reason (null for none) leaves the sitting possible; away, being elsewhere is none, as the player is walked there.</summary>
        public static bool Excused(string why, bool away)
        {
            return why == null || (away && StudyRules.Elsewhere(why));
        }

        /// <summary>Null if a press for this kind of sitting begins it by the desk's rule (<see cref="AtDesk"/>), else the reason key; kindWhy is that kind's own reason.</summary>
        public static string BeginWhy(DeskStart start, SittingKind kind, string kindWhy)
        {
            if (start.Kind != kind || !start.On)
            {
                return kindWhy ?? start.Why ?? "reallife_study_why_no_class";
            }
            return start.Why;
        }

        /// <summary>The save's minutes (day * 1440 + minute) from which a class starting at <paramref name="at"/> can be begun, and until which.</summary>
        public static void BeginSpan(int at, out int from, out int until)
        {
            from = at - StudyCatalogue.ArriveEarlyMinutes;
            until = at + StudyCatalogue.LateMinutes;
        }

        /// <summary>The one rule for how a desk's panel is opened: the game's study panel alone; in a Going Public session the desk's own, as Going Public takes every StudyActivity.</summary>
        public static DeskWay WayToDesk(bool inSession)
        {
            return inSession ? DeskWay.OwnPanel : DeskWay.GameStudy;
        }

        /// <summary>
        /// The names of a desk's own buttons. Going Public hides the game's activity panel in a session and, for the player,
        /// presses the first button whose name holds "start" as the activity opens, and takes one holding "stop" or "cancel"
        /// for its own stand up (<see cref="SessionPick"/>), as the game names its own (StartStudy, CancelStudy). A begin
        /// button named otherwise is never pressed there, so a class or exam at a desk would never begin in a session.
        /// </summary>
        public const string DeskStartName = "StartRealLifeClass";
        public const string DeskCancelName = "CancelRealLifeClass";
        public const string DeskStopName = "StopRealLifeClass";

        /// <summary>The most buttons of an activity Going Public reads in a session (its dock's four).</summary>
        public const int SessionButtons = 4;

        /// <summary>
        /// Which of an activity's buttons Going Public presses for the player in a session (start, or -1) and which its stand up
        /// presses (cancel, or -1), as its Rest dock reads them: the first four that can be pressed, by name, whatever the case.
        /// on: whether each can be pressed (null for all).
        /// </summary>
        public static void SessionPick(IList<string> names, IList<bool> on, out int start, out int cancel)
        {
            start = -1;
            cancel = -1;
            int read = 0;
            for (int i = 0; names != null && i < names.Count && read < SessionButtons; i++)
            {
                if (on != null && i < on.Count && !on[i])
                {
                    continue;   // Going Public leaves out a button that cannot be pressed
                }
                read++;
                string name = names[i] ?? string.Empty;
                if (start < 0 && name.IndexOf("start", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    start = i;
                }
                else if (cancel < 0 && (name.IndexOf("stop", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("cancel", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    cancel = i;
                }
            }
        }

        /// <summary>
        /// True if a desk opened shows its panel: alone always; in a Going Public session only when it can begin, as Going
        /// Public hides the panel and the reasons on it, so a notice says why instead.
        /// </summary>
        public static bool ShowsDesk(bool inSession, bool can)
        {
            return !inSession || can;
        }

        /// <summary>True if a click on a university classroom door (room from 1) is the mod's: in a Going Public session only.</summary>
        public static bool TakesRoomClick(bool inSession, int room)
        {
            return inSession && room > 0;
        }

        /// <summary>True if the school's classes are offered by the panel where the player stands: in a Going Public session, where its desks' clicks are Going Public's.</summary>
        public static bool SchoolInPlace(bool inSession)
        {
            return inSession;
        }

        /// <summary>Whether the panel where the player stands offers a course's class and exam: not where a school desk, the home computer or a classroom offers them.</summary>
        public static void InPlace(bool classAtSchool, bool online, bool examAtSchool, bool inRooms, bool inSession, out bool classHere, out bool examHere)
        {
            bool desks = !SchoolInPlace(inSession);
            classHere = !inRooms && !online && !(classAtSchool && desks);
            examHere = !inRooms && !(examAtSchool && desks);
        }

        /// <summary>True if a course's class (or, with <paramref name="exam"/>, its exam) is held at the game's school, at its desks.</summary>
        public static bool AtSchool(Enrolment e, bool exam)
        {
            CourseDef c = e != null ? e.Def : null;
            if (c == null)
            {
                return false;
            }
            bool home = (StudyMode)e.Mode == StudyMode.Distance || c.Campus == Campus.Online;
            return exam ? home || c.Campus == Campus.School : !home && c.Campus == Campus.School;
        }

        /// <summary>True while an enrolment's class at the school is in its join window and not yet settled today, or its exam at the school can be sat this hour.</summary>
        public static bool DueAtSchool(Enrolment e, int day, int minuteOfDay)
        {
            CourseDef c = e != null ? e.Def : null;
            if (c == null)
            {
                return false;
            }
            if (AtSchool(e, false) && e.Stage == (int)EnrolStage.Studying && c.Timetabled && e.SettledDay < day && day >= e.Start
                && StudyRules.Joinable(c, (StudyMode)e.Mode, day, minuteOfDay, out _))
            {
                return true;
            }
            int hour = minuteOfDay / 60;
            return AtSchool(e, true) && StudyRules.ExamDay(e, day) && hour >= StudyCatalogue.ExamOpens && hour < StudyCatalogue.ExamCloses;
        }

        /// <summary>
        /// The school desk's keys, decided as its panel opens: true while a class or exam of the player's at the school is in its
        /// window, when the class's button is on the game's Start key and the game's own course on the secondary key, as a
        /// classroom of the university has it; false otherwise, the class's button on the secondary key beside the game's Start.
        /// </summary>
        public static bool ClassOnStart(IList<Enrolment> courses, int day, int minuteOfDay)
        {
            for (int i = 0; courses != null && i < courses.Count; i++)
            {
                if (DueAtSchool(courses[i], day, minuteOfDay))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True for a course whose classes are held online, from home: an online course, or one followed at a distance.</summary>
        public static bool HeldOnline(CourseDef c, StudyMode mode)
        {
            return c != null && (mode == StudyMode.Distance || c.Campus == Campus.Online);
        }

        /// <summary>True if the enrolment's class can be attended at this minute, with the minutes it still runs: the one rule the Campus app, desks and computer read.</summary>
        public static bool ClassNow(Enrolment e, int day, int minuteOfDay, out int minutes)
        {
            minutes = 0;
            CourseDef c = e != null ? e.Def : null;
            if (c == null || e.Stage != (int)EnrolStage.Studying || !c.Timetabled || e.FeeLate || e.SettledDay >= day)
            {
                return false;
            }
            return StudyRules.Joinable(c, (StudyMode)e.Mode, day, minuteOfDay, out minutes);
        }

        /// <summary>What the home computer offers now: the first online class open now, else the soonest (greyed), and the first homework open; the same on every look.</summary>
        public static ComputerOffer AtComputer(IList<Enrolment> courses, int day, int minuteOfDay, int sitting)
        {
            ComputerOffer offer = ComputerOffer.None;
            int nextCourse = -1, nextAt = int.MaxValue;
            for (int i = 0; courses != null && i < courses.Count; i++)
            {
                Enrolment e = courses[i];
                CourseDef c = e != null ? e.Def : null;
                if (c == null)
                {
                    continue;
                }
                if (offer.Homework < 0 && StudyRules.HomeworkOpen(e))
                {
                    offer.Homework = c.Id;
                }
                if (offer.ClassNow || !HeldOnline(c, (StudyMode)e.Mode))
                {
                    continue;
                }
                if (sitting != c.Id && ClassNow(e, day, minuteOfDay, out _))
                {
                    offer.Class = c.Id;
                    offer.ClassNow = true;
                    offer.NextAt = -1;
                    continue;
                }
                int at = StudyRules.NextClass(e, day, minuteOfDay, sitting);
                if (at >= 0 && at < nextAt)
                {
                    nextAt = at;
                    nextCourse = c.Id;
                }
            }
            if (!offer.ClassNow && nextCourse >= 0)
            {
                offer.Class = nextCourse;
                offer.NextAt = nextAt;
            }
            return offer;
        }
    }
}

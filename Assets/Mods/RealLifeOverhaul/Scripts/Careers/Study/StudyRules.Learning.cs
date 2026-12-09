using System;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Careers
{
    /// <summary>What a class and homework teach, homework set and open, and how skills are learnt, used and fade.</summary>
    public static partial class StudyRules
    {
        /// <summary>Thousandths of a point one class adds to a skill at <paramref name="points"/>: the course's gain over its classes, less near the top, by the learning.</summary>
        public static int ClassGain(int gain, int classes, int points, int learning)
        {
            if (gain <= 0 || classes <= 0)
            {
                return 0;
            }
            int per = gain * 1000 / classes;
            int factor = 1000 - (1000 - StudyCatalogue.GainAtTop) * TalentCatalogue.Clamp(points, 0, 100) / 100;
            return per * factor / 1000 * TalentCatalogue.Clamp(learning, 500, 1500) / 1000;
        }

        /// <summary>What a piece of homework teaches: a share of a class, or for a certificate (no classes) its own part of the gain.</summary>
        public static int HomeworkGain(CourseDef c, bool first, int points, int learning)
        {
            if (c == null)
            {
                return 0;
            }
            int gain = first ? c.GainA : c.GainB;
            if (!c.Timetabled)
            {
                return ClassGain(gain, Math.Max(1, c.Homework), points, learning);
            }
            return ClassGain(gain, c.Sessions, points, learning) * StudyCatalogue.HomeworkShare / 1000;
        }

        /// <summary>How well the player learns, thousandths: by the best schooling they hold (the professions' own figures).</summary>
        public static int Learning(int school)
        {
            return TalentCatalogue.SchoolLearning[TalentCatalogue.Clamp(school, 0, TalentCatalogue.Schools - 1)];
        }

        /// <summary>
        /// Homework set so far: by the counted classes attended (an excused class sets none and takes none away), up to the course's number (all of a
        /// certificate's at once). Rounded up, so the first piece comes with the first class and the last a class or more before the end: a short course
        /// is marked at its last class, and a piece set only then could never be done (the rule used to round down, and the last piece of every short
        /// course with homework came too late). A save in progress reads the same count or more, never fewer.
        /// </summary>
        public static int HomeworkSet(Enrolment e)
        {
            CourseDef c = e.Def;
            if (c == null)
            {
                return 0;
            }
            if (!c.Timetabled)
            {
                return c.Homework;
            }
            int counted = Counted(e);
            if (counted <= 0)
            {
                return c.Homework;
            }
            return Math.Min(c.Homework, (e.Done * c.Homework + counted - 1) / counted);
        }

        /// <summary>The class (by the timetable, nothing excused) after which piece <paramref name="piece"/> (1 to the course's number) is set: the page's promise of when each one comes.</summary>
        public static int HomeworkSetAfter(CourseDef c, int piece)
        {
            if (c == null || !c.Timetabled || c.Homework <= 0 || piece < 1 || piece > c.Homework)
            {
                return 0;
            }
            return (piece - 1) * c.Sessions / c.Homework + 1;
        }

        /// <summary>The number of counted classes attended after which the next piece is set, 0 once every piece is (a course with no classes sets all at once).</summary>
        public static int HomeworkNext(Enrolment e)
        {
            CourseDef c = e.Def;
            int set = HomeworkSet(e), counted = Counted(e);
            if (c == null || !c.Timetabled || c.Homework <= 0 || set >= c.Homework || counted <= 0)
            {
                return 0;
            }
            return set * counted / c.Homework + 1;
        }

        /// <summary>Pieces of homework set and not yet done.</summary>
        public static int HomeworkWaiting(Enrolment e)
        {
            return Math.Max(0, HomeworkSet(e) - e.Homework);
        }

        /// <summary>True for a course marked at its last class, with no exam of its own to sit: a short course (its homework has to be done before that class).</summary>
        public static bool MarkedAtLastClass(CourseDef c) => c != null && c.Timetabled && c.Kind == CourseKind.Short;

        /// <summary>Game minutes in a piece of homework (or of revision): <see cref="StudyCatalogue.HomeworkHours"/> hours.</summary>
        public const int HomeworkFull = StudyCatalogue.HomeworkHours * 60;

        /// <summary>Game minutes a sitting on the current piece still has to sit: the piece less the minutes already carried on the enrolment.</summary>
        public static int HomeworkLeft(Enrolment e)
        {
            int carried = e == null ? 0 : Math.Max(0, Math.Min(HomeworkFull - 1, e.HomeworkMinutes));
            return HomeworkFull - carried;
        }

        /// <summary>
        /// A homework sitting ends having sat <paramref name="minutes"/> on top of the <paramref name="carried"/> already: true if the piece
        /// is finished (the whole sitting was sat, or the minutes add up to the piece); otherwise <paramref name="kept"/> is what stays on
        /// the enrolment for the next sitting. Counted across sittings, so two hours in two sittings make one piece.
        /// </summary>
        public static bool HomeworkSat(int carried, int minutes, bool whole, out int kept)
        {
            long total = (long)Math.Max(0, carried) + Math.Max(0, minutes);
            if (whole || total >= HomeworkFull)
            {
                kept = 0;
                return true;
            }
            kept = (int)total;
            return false;
        }

        /// <summary>The minutes carried on the piece while a sitting runs: what it began with and what it has sat so far, never a whole piece.</summary>
        public static int HomeworkRunning(int carried, int sat)
        {
            long total = (long)Math.Max(0, carried) + Math.Max(0, sat);
            return (int)Math.Min(HomeworkFull - 1, total);
        }

        /// <summary>True if a piece of homework can be done now: one is set and not done, or the classes are over and revision is still worth something.</summary>
        public static bool HomeworkOpen(Enrolment e)
        {
            CourseDef c = e.Def;
            if (c == null || !e.Live)
            {
                return false;
            }
            if (e.Homework < HomeworkSet(e))
            {
                return true;
            }
            return e.Stage != (int)EnrolStage.Studying && e.Homework < c.Homework + StudyCatalogue.RevisionMost;
        }

        /// <summary>Thousandths added to a skill, to 100 points at most; the best ever is kept and the day it was used.</summary>
        public static void Learn(StudyFile f, int skill, int thousandths, int day)
        {
            if (skill < 0 || skill >= Skills.Count || thousandths <= 0)
            {
                return;
            }
            f.Skill[skill] = Math.Min(100000, f.Skill[skill] + thousandths);
            f.Best[skill] = Math.Max(f.Best[skill], f.Skill[skill]);
            f.Used[skill] = day;
        }

        /// <summary>A skill used at work or in a class without being taught: it stops fading for a while.</summary>
        public static void Use(StudyFile f, int skill, int day)
        {
            if (skill >= 0 && skill < Skills.Count)
            {
                f.Used[skill] = day;
            }
        }

        /// <summary>
        /// The thousandths of a point that minutes of work teach a skill: <see cref="StudyCatalogue.WorkLearn"/> an hour at 0 points, less the more of it is held,
        /// by the management ladder's factor (thousandths; 1000 with none). A job's day (CareersDirector.LearnAtWork) and a stint of own work (OwnRules.Practise) use this one sum,
        /// by the minutes really worked: a patrol saved mid-hour and one that goes on teach together what the whole hour does (a whole hour gives the same as ever).
        /// </summary>
        public static int WorkGain(StudyFile f, int skill, int minutes, int ladder)
        {
            return StudyCatalogue.WorkLearn * Math.Max(0, minutes) * (100 - Points(f, skill)) / 100 / 60 * ladder / 1000;
        }

        /// <summary>
        /// Whether a skill is fading on <paramref name="day"/>: above the least that fades and unused for more than
        /// <see cref="StudyCatalogue.FadeAfterDays"/> days, counted from <see cref="StudyFile.FadeFrom"/> at the earliest.
        /// </summary>
        public static bool Fading(StudyFile f, int skill, int day)
        {
            return skill >= 0 && skill < Skills.Count && f.Skill[skill] > StudyCatalogue.FadeLeast * 1000
                   && day - Math.Max(f.Used[skill], f.FadeFrom) > StudyCatalogue.FadeAfterDays;
        }

        /// <summary>
        /// A midnight with "Skills fade without practice" off: nothing fades, and the day is kept so that switching it on again does
        /// not take a long idle spell off in one go: fading starts again from that day.
        /// </summary>
        public static void Hold(StudyFile f, int day)
        {
            f.FadeFrom = Math.Max(f.FadeFrom, day);
        }

        /// <summary>A day gone by: a skill unused for over <see cref="StudyCatalogue.FadeAfterDays"/> days fades, within its floors; returns the thousandths lost.</summary>
        public static int Fade(StudyFile f, int day)
        {
            int lost = 0;
            for (int s = 0; s < Skills.Count; s++)
            {
                int now = f.Skill[s];
                if (!Fading(f, s, day))
                {
                    continue;
                }
                int floor = Math.Max(StudyCatalogue.FadeLeast * 1000, (int)((long)f.Best[s] * StudyCatalogue.FadeFloor / 1000));
                int next = Math.Max(floor, now - StudyCatalogue.FadePerDay);
                lost += now - next;
                f.Skill[s] = next;
            }
            return lost;
        }

        /// <summary>A skill in whole points.</summary>
        public static int Points(StudyFile f, int skill) => skill >= 0 && skill < Skills.Count ? f.Skill[skill] / 1000 : 0;

        /// <summary>The week's minutes of study, the week starting again each seventh day. True if the week has just passed the stressed mark.</summary>
        public static bool Studied(StudyFile f, int day, int minutes)
        {
            int week = (day - 1) / 7;
            if (week != f.WeekOf)
            {
                f.WeekOf = week;
                f.WeekMinutes = 0;
            }
            int before = f.WeekMinutes;
            f.WeekMinutes += Math.Max(0, minutes);
            int mark = StudyCatalogue.StressedWeekHours * 60;
            return before < mark && f.WeekMinutes >= mark;
        }
    }
}

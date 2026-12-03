using System;
using RealLifeOverhaul.Tech;
using UI.Notification;

namespace RealLifeOverhaul.Careers
{
    /// <summary>
    /// What a police shift keeps across a save and a load, and what it owes for the people the officer's own vehicle puts down. A shift under way when the game is
    /// saved is written as the day it was on (DutyFile.Live) and picked up again at the load, with its rating and its count; a shift that cannot come back (the
    /// hours are over, the officer is not well) and a save made before this was kept never count as the officer's absence. Cost: nothing per frame; one flag test
    /// a second on the timer until the one look at the saved shift, then none; the hit's work runs once for each person put down.
    /// </summary>
    public sealed partial class CareersDirector
    {
        private bool _dutyLooked;   // the one look at a saved shift, made once for a city
        private int _lostHonoured = -1;   // the day a load cut a shift short, as the save says; -1 none (never set by a save made in this session)

        /// <summary>True if a working day cut short by a save and a load is never counted as missed: the job's own stamp, or an officer's shift begun and never ended in its own ways.</summary>
        private bool ShiftLost(Job j, int day)
        {
            if (_lostHonoured == day)
            {
                return true;   // read from the save: only a load can cut a shift short, an autosave in the middle of one cuts nothing
            }
            if (!IsPolice(j) || _dutyOn)
            {
                return false;   // a shift still under way is settled by its own ending
            }
            DutyFile f = Duty;
            return f != null && PoliceRules.LostShift(f.Day, f.RingDay, day, j.TodayDay, j.TodayMinutes, j.Def.Hours, ProRules.CountedShare, f.Mended);
        }

        // At a save: the day is stamped, and the minutes a desk day or overtime has run are written, in the job's line only (WorkSavedDone takes them off the live job
        // after the line is written). Nothing is paid or told here, so any number of autosaves in one day change nothing: the load pays the minutes once (LostRead).
        // A patrol under way is written as the day it is on, and its minutes are banked as at every hour.
        private void WorkSaved()
        {
            if (_dutyRead && _duty != null)
            {
                _duty.Live = _dutyOn ? _dutyDay : -1;
            }
            Job j = Work != null ? Work.Job : null;
            if (j == null || Save == null)
            {
                return;
            }
            Sitting s = _sitting;
            bool sitting = s != null && (s.Kind == SittingKind.Work || s.Kind == SittingKind.Overtime) && s.Record.Begun && !s.Record.Settled;
            ProRules.LostWrite(j, sitting || _dutyOn, Save.Day, _lostHonoured, sitting ? s.Passed : 0, sitting && s.Kind == SittingKind.Overtime);
        }

        private void WorkSavedDone()
        {
            Job j = Work != null ? Work.Job : null;
            if (j != null)
            {
                ProRules.LostDone(j);
            }
        }

        // At a load: a shift the save says was cut short is excused for its day, and the minutes it had run are worked and paid now, once (the save's money lacks them).
        private void LostRead()
        {
            Job j = _study.Work.Job;
            _lostHonoured = -1;
            if (j == null)
            {
                return;
            }
            int was = ProRules.LostRead(j, Save.Day, out int minutes);
            _lostHonoured = was == Save.Day ? was : -1;
            if (minutes != 0)
            {
                WorkBanked(j, minutes < 0, Math.Abs(minutes));
                Logger?.Info("Careers: " + Math.Abs(minutes) + " minute(s) of a working day cut short by the save were worked and paid on loading.");
            }
        }

        // Once for a city, at the first look of the working life: a shift saved under way picks up where it was, and a warning a lost shift earned is taken back.
        private void DutyResume()
        {
            if (_dutyLooked || _dutyOn || Save == null)
            {
                return;
            }
            _dutyLooked = true;
            Job j = Work != null ? Work.Job : null;
            if (!IsPolice(j))
            {
                return;
            }
            DutyLoad();
            DutyFile f = _duty;
            int was = f.Live, day = Save.Day;
            f.Live = -1;
            DutyMend(j, f);
            if (was < 0 || was != day || j.TodayDay != day)
            {
                return;
            }
            int end = (j.Def.Hour + j.Def.Hours) * 60;
            if (CareersGame.MinuteOfDay >= end || !CareersBridges.ConductOver(0).Fit)
            {
                return;   // the hours are over, or the officer is not well: the shift does not come back, and the day is not held against them (ShiftLost)
            }
            bool dressed = DutyStart(day);
            _lostHonoured = -1;   // it came back, so nothing was lost
            Logger?.Info("Careers: the patrol saved on day " + day + " carries on, rating " + f.Rating + ", " + f.Today + " incident(s) answered"
                         + (dressed ? "." : "; the uniform could not be put on."));
            Tell2(NotificationType.Info, "reallife_police_note_resumed", Data("until", CareersText.Hour((j.Def.Hour + j.Def.Hours) % 24)), TabJob, null);
            Changed();
        }

        // A save made before the shift was kept: a day settled as missed whose shift was begun and never ended in its own ways was lost to a load, not skipped. Its
        // warning is taken back, once, when everything the job and the file keep fits (PoliceRules.LostShift) and nothing else excused the day.
        private void DutyMend(Job j, DutyFile f)
        {
            int day = j.SettledDay;
            if (day < 0 || _lostHonoured == day || j.ShutDay == day || j.OffUntil >= day || j.Warnings <= 0 || j.Absent <= 0 || Excused(day))
            {
                return;
            }
            if (!PoliceRules.LostShift(f.Day, f.RingDay, day, j.TodayDay, j.TodayMinutes, j.Def.Hours, ProRules.CountedShare, f.Mended))
            {
                return;
            }
            j.Warnings--;
            ProRules.Excuse(j);
            f.Mended = day;
            Tell2(NotificationType.Info, "reallife_police_note_strike_back", Data("employer", CareersText.Employer(j.Post.Employer), "day", CareersText.Day(day)), TabJob, null);
            Logger?.Info("Careers: the working day " + day + " at " + j.Post.Employer + " was a patrol lost to a load; its warning is taken back (warnings " + j.Warnings + ").");
        }

        /// <summary>The player's vehicle put somebody down while the officer is on a shift: the shift's rating pays for it clearly, and repeated ones weigh on the file's reviews.</summary>
        internal void DutyStruck(int outcome)
        {
            if (!_dutyOn || Save == null)
            {
                return;
            }
            try
            {
                Job j = Work != null ? Work.Job : null;
                if (!IsPolice(j))
                {
                    return;
                }
                DutyLoad();
                DutyFile f = _duty;
                int day = Save.Day, loss = PoliceRules.HitLoss(outcome);
                int window = TalentCatalogue.Scaled(PoliceRules.StruckDays, GameCalendar.DaysPerYear);
                f.StruckRun = PoliceRules.StruckRun(f.StruckDay, f.StruckRun, day, window);
                f.StruckDay = day;
                f.Struck++;
                f.Rating = PoliceRules.Clamp(f.Rating - loss);
                Notifications.Show(NotificationType.Warning, "reallife_police_note_struck", Data("points", loss.ToString(), "rating", f.Rating.ToString()), 8f);
                Logger?.Info("Careers: a person was put down by the officer's own vehicle on duty (outcome " + outcome + "): rating -" + loss + " to " + f.Rating
                             + ", " + f.StruckRun + " in the run.");
                Changed();
            }
            catch (Exception e)
            {
                Fault("a hit on duty", e);
            }
        }

        // Somebody the officer's own vehicle put down is still tended to (first aid or the call for the ambulance is done as for anyone), but it counts for nothing: no
        // rating, no tally, no commendation, no case, and nothing is lost either, the hit has been paid for already.
        private void DutyTendOwn(DutyCall call, DutyMove move)
        {
            DutyKeep(call.Key);
            if (move == DutyMove.BackOff)
            {
                Changed();
                return;
            }
            bool took = false;
            try
            {
                took = CareersBridges.Settle != null && CareersBridges.Settle(call, move, DutyResult.Success);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            Notifications.Show(NotificationType.Info, "reallife_police_note_own", null, 8f);
            Logger?.Info("Careers: the officer tended to somebody their own vehicle put down (" + move + (took ? ", the scene took it" : ", the scene was gone") + "): nothing earned.");
            Changed();
        }
    }
}

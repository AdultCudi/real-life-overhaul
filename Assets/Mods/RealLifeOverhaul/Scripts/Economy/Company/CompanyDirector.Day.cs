using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The company's hour, day and save, and the one reading of the game they share.</summary>
    public sealed partial class CompanyDirector
    {
        // The businesses, yesterday's statements and the staff, read once, with the economy's figures. With 'refresh'
        // (the day's pass) yesterday's statement first takes in what the economy's day booked for it before the company's
        // (the city's lines, a dealership's sales).
        private void Read(int day, bool ranBefore, bool refresh, out int added, out int dropped, out int gone)
        {
            _index = Prices.Level;
            _cycle = CityEconomy.State;
            CompanyGame.ReadShops(_state, _shops, _pool, day, ranBefore, out added, out dropped);
            _read++;
            if (refresh)
            {
                Refresh(day - 1);
            }
            CompanyGame.ReadBooks(_shops, day);
            ReadPeople(out gone);
        }

        // Yesterday's statements read again once the parts have booked their own costs for that day (raises, sick pay,
        // overtime, a give-away) and those are in them: the profit the app shows and the run of losses are the game's
        // Finance app's figures, not the ones from before.
        private void Books(int day, bool countLoss)
        {
            Refresh(day - 1);
            CompanyGame.ReadBooks(_shops, day);
            int books = 0, losses = 0;
            for (int i = 0; i < _shops.Count; i++)
            {
                ShopFile file = _shops[i].File;
                books += _shops[i].HasBooks ? 1 : 0;
                losses += _shops[i].HasBooks && _shops[i].Profit < 0 ? 1 : 0;
                if (countLoss)
                {
                    file.LossRun = LossRunRules.Next(file.LossRun, _shops[i].HasBooks, _shops[i].Profit);
                }
            }
            if (_mendLoss || !countLoss)   // after a jump of many days no day was counted: the run is put to what the statements show
            {
                _mendLoss = false;
                MendLosses(day);
            }
            if (Verbose)
            {
                Logger?.Info("Company check (books, day " + day + "): yesterday's statements read again after the company's own costs for that day were put in them: "
                             + books + " business(es) with a statement, " + losses + " of them at a loss" + (countLoss ? ", counted towards a run of losses" : string.Empty)
                             + ": PASS");
            }
        }

        // A save made while the bug stood (a business's takings missing from the day the company read) holds a run of losses that
        // the game's statements, which have the takings in them, do not show: the run is put to what they show, once after a load,
        // where a day with a profit ends it. Where the statements run out first the run is left as it was. It runs at the load before the
        // Planner's rows are built, and again at the first day pass and at a pass after a jump of many days.
        private void MendLosses(int day)
        {
            int mended = 0;
            for (int i = 0; i < _shops.Count; i++)
            {
                ShopFile file = _shops[i].File;
                if (file.LossRun <= 0 || !_shops[i].HasBooks)
                {
                    continue;
                }
                int run = LossRunRules.Mended(file.LossRun, CompanyGame.LossesBack(_shops[i], day, out bool ended), ended);
                if (run != file.LossRun)
                {
                    file.LossRun = run;
                    mended++;
                }
            }
            if (Verbose && mended > 0)
            {
                Logger?.Info("Company check (books): the run of losses of " + mended + " business(es) put to what the game's statements show: PASS");
            }
        }

        // A day's statement brought up to date with what the mod has booked for it since the game made it (Economy/GameBooks;
        // as often as asked, nothing is counted twice). On a fault it is read as it stands.
        private void Refresh(int day)
        {
            try
            {
                GameBooks.Refresh(day);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private void ReadPeople(out int gone)
        {
            for (int i = 0; i < _shops.Count; i++)
            {
                _shops[i].Sick = 0;
            }
            CompanyGame.ReadStaff(_state, _shops, _index, _cycle, out gone);
            Recount();
        }

        /// <summary>Each business's staff counted from their files: how many, how many stand low, their standing summed.</summary>
        internal void Recount()
        {
            for (int i = 0; i < _shops.Count; i++)
            {
                _shops[i].Staff = _shops[i].Low = _shops[i].Standing = 0;
            }
            List<StaffFile> staff = _state.Staff;
            for (int i = 0; i < staff.Count; i++)
            {
                CompanyShop shop = ShopAt(staff[i].Place);
                if (shop != null)
                {
                    shop.Staff++;
                    shop.Standing += staff[i].Standing;
                    shop.Low += StaffRules.StandsLow(staff[i]) ? 1 : 0;
                }
            }
        }

        private static readonly int HotOnHour = HotSpots.Slot("Economy: CompanyDirector.OnHour");
        // The game raises its hour event every hour and first thing in NewDay, before its daily run.
        private void OnHour()
        {
            using var hotSpot = HotSpots.Time(HotOnHour);
            if (!_running || _broken || Save == null)
            {
                return;
            }
            try
            {
                _holding = false;
                int day = Save.Day;
                if (_dayDue && Save.Hour != 0)
                {
                    DayDue();   // the game's new day has finished (this is the hour after midnight): the day's pass runs before this hour does its own work, not a second later
                }
                if (day > _state.LastDay)
                {
                    if (_notedDay != day)
                    {
                        _notedDay = day;   // once for the day that ended: the hours before the pass are not the end of a day, and noted again they would be paid nothing and counted late
                        AvailabilityGame.Logger = Logger;
                        CompanyGame.NoteHours(_state, day - 1);   // before the game's run pays and clears them: the day that has ended
                    }
                    return;                          // the day event writes every figure in a moment
                }
                for (int i = 0; i < _shops.Count; i++)
                {
                    int asked = Footfall(_shops[i], day);
                    if (asked != 0 || _shops[i].Applied)
                    {
                        WriteFootfall(_shops[i], asked, false, false);
                    }
                }
                if (On(CompanyPart.Staff))
                {
                    try
                    {
                        StaffHour(day, Save.Hour);
                    }
                    catch (Exception e)
                    {
                        PartFault(CompanyPart.Staff, "the hour", e);
                    }
                }
                ManagerHour(day, Save.Hour);   // after the company's own hour: a manager answers what the parts have asked
                PricePlansHour(day, Save.Hour);   // after the game's hour, in which its pricing plans reprice
            }
            catch (Exception e)
            {
                Fault("the hour", e);
            }
        }

        private static readonly int HotOnDay = HotSpots.Slot("Economy: CompanyDirector.OnDay");
        // The day's parts each under a name of their own in the session record (the midnight line names every part over a tenth of a millisecond),
        // so the next player's log says which of them the ten milliseconds of the company's day are.
        private static readonly int[] HotPartDay =
        {
            HotSpots.Slot("Economy: Company day, staff"), HotSpots.Slot("Economy: Company day, insurance"), HotSpots.Slot("Economy: Company day, marketing"),
            HotSpots.Slot("Economy: Company day, tax"), HotSpots.Slot("Economy: Company day, licences")
        };
        private static readonly int HotManagersDay = HotSpots.Slot("Economy: Company day, managers");
        private static readonly int HotBooksDay = HotSpots.Slot("Economy: Company day, the books read again");
        private static readonly int HotHierarchyDay = HotSpots.Slot("Economy: Company day, the hierarchy");
        private static readonly int HotWriteDay = HotSpots.Slot("Economy: Company day, footfall and rows");
        // The game's day event comes after its daily run; the credit side and the city's economy have done their day. The day's
        // pass itself waits for the next hour event or the next second (OnHour, EachSecond), whichever comes first: the game's new-day event runs every feature's own day in one go, in
        // the order they were put on it, and a business's takings are booked by those, the tech firms' and the others'. Read here,
        // the statement could still lack them, and a business that took money showed no takings and a loss.
        private void OnDay()
        {
            if (_running && !_broken && Save != null && Save.Day > _state.LastDay)
            {
                _dayDue = true;
            }
        }

        // The day's pass, once every feature's own day has booked its lines (called from the first hour event
        // after midnight or the timer, with the morning's footfall writes held as in the economy's day).
        private void DayDue()
        {
            _dayDue = false;
            CustomerDraw.Hold("the company's day");
            try
            {
                RunDay();
            }
            finally
            {
                CustomerDraw.Release();
            }
        }

        private void RunDay()
        {
            using var hotSpot = HotSpots.Time(HotOnDay);
            if (!_running || _broken || Save == null)
            {
                return;
            }
            try
            {
                int day = Save.Day;
                if (day <= _state.LastDay)
                {
                    return;
                }
                float started = Time.realtimeSinceStartup;
                _holding = false;
                bool next = day == _state.LastDay + 1;   // a jump of many days is one pass, for today
                _state.LastDay = day;
                _state.Age++;
                int added, dropped, gone;
                Read(day, false, true, out added, out dropped, out gone);
                float read = Time.realtimeSinceStartup;
                for (int p = 0; p < (int)CompanyPart.Count; p++)
                {
                    var part = (CompanyPart)p;
                    if (!On(part))
                    {
                        continue;
                    }
                    try
                    {
                        using var partSpot = HotSpots.Time(HotPartDay[p]);
                        PartDay(part, day);
                    }
                    catch (Exception e)
                    {
                        PartFault(part, "the day", e);
                    }
                }
                ReserveFreed();   // with the tax part off nothing tops up or pays the reserve out: what was set aside goes back to the cash, not held for a part that does not run
                using (HotSpots.Time(HotManagersDay))
                {
                    ManagerDay(day);   // the allowances are yesterday's costs: in the books read next
                }
                LeaseDay(day);   // after the managers read the places: the rent's rises paid, an offer made, an answer applied
                using (HotSpots.Time(HotBooksDay))
                {
                    Books(day, next);
                }
                using (HotSpots.Time(HotHierarchyDay))
                {
                    HierarchyDay(day);   // after the managers' day and the books: a place's targets are judged on yesterday's profit after its costs
                }
                float ruled = Time.realtimeSinceStartup;
                int written;
                using (HotSpots.Time(HotWriteDay))
                {
                    written = WriteAll(day, true, true);
                    RotaRead();
                    Changed();
                }
                if (Verbose)
                {
                    float done = Time.realtimeSinceStartup;
                    Logger?.Info("Company check (day " + day + "): " + _shops.Count + " business(es)" + (added > 0 ? ", " + added + " new" : string.Empty)
                                 + (dropped > 0 ? ", " + dropped + " no longer the player's" : string.Empty)
                                 + ", " + _state.Staff.Count + " employee(s)" + (gone > 0 ? ", " + gone + " gone and their files dropped" : string.Empty)
                                 + ", prices " + (_index / 10f).ToString("0.0", CultureInfo.InvariantCulture) + ", the economy " + _cycle
                                 + ", " + written + " footfall figure(s) written, " + _alerts.Count + " row(s) for the Planner; reading the game "
                                 + ((read - started) * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms, the rules "
                                 + ((ruled - read) * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms, footfall and rows "
                                 + ((done - ruled) * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms, "
                                 + ((done - started) * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms in all: PASS");
                }
            }
            catch (Exception e)
            {
                Fault("the day", e);
            }
        }

        // The registration that holds a footfall figure is saved, so the figures are the game's own until the next hour.
        private void OnSave()
        {
            try
            {
                if (!_running || Save == null || _state == null)
                {
                    return;
                }
                int put = 0;
                _holding = true;
                for (int i = 0; i < _shops.Count; i++)
                {
                    if (_shops[i].Applied)
                    {
                        WriteFootfall(_shops[i], 0, false, false);
                        put++;
                    }
                }
                Write(Save);
                if (Verbose)
                {
                    Logger?.Info("Company check (before a save): " + put
                                 + " footfall figure(s) put at the game's own until the next game hour; the state written under its own key: PASS");
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private void Write(GameInstance save)
        {
            if (save.modData == null)
            {
                save.modData = new Dictionary<string, string>();
            }
            save.modData[CompanyStore.Key] = CompanyStore.Write(_state);
            RotaSave(save);
            RotaPlansSave(save);
            ManagerSave(save);
            HierarchySave(save);
            LeaseSave(save);
            PricePlansSave(save);
            if (_beforeTests != null)
            {
                save.modData[CompanyStore.TestKey] = _beforeTests;
            }
            else
            {
                save.modData.Remove(CompanyStore.TestKey);
            }
        }
    }
}

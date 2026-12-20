using System;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>The group's day: the businesses read, the subsidiaries kept, the pool, the head office's cost, strain, the board and the seat. Called once from the game's day event.</summary>
    public sealed partial class HoldingDirector
    {
        private int _dayDone = -1;      // the last day OnDay ran for, with or without a group

        // After the game's daily run: the statements of yesterday are in.
        private void OnDay()
        {
            using var hotSpot = HotSpots.Time(HotDay);
            if (!_running || _broken || Save == null)
            {
                return;
            }
            try
            {
                int day = Save.Day;
                if (day <= _dayDone)
                {
                    return;
                }
                float started = UnityEngine.Time.realtimeSinceStartup;
                _dayDone = day;
                OffersStale();
                RollSaved();
                ReadGame(day);
                if (_file != null && HoldingGame.InSession)
                {
                    _file.LastDay = day;   // a shared game: the group stands down, nothing is charged and the days are not counted
                }
                else if (_file != null)
                {
                    DayGroup(day);
                    TalksQueue();   // the boards' talks have their day in a later frame
                }
                UnlockWatch();
                BuildAlerts(day);
                Changed(false);
                if (Verbose)
                {
                    Logger?.Info("Holding check (day " + day + "): " + _biz.Count + " business(es) read, " + (_file != null && _file.Signed ? _file.Subs.Count + " subsidiary(ies), pool "
                                 + _file.Pool30().ToString(CultureInfo.InvariantCulture) + (_file.Strained ? ", strained" : _file.Seated && _file.Pool30() > 0 ? ", covering" : string.Empty)
                                 + ", state " + _file.State : "no group signed") + ", " + _alerts.Count + " row(s) for the Planner; "
                                 + ((UnityEngine.Time.realtimeSinceStartup - started) * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms: PASS");
                }
            }
            catch (Exception e)
            {
                Fault("the day", e);
            }
        }

        // The requirements met for the first time while the game runs: one notice, so the player knows where to go.
        private void UnlockWatch()
        {
            UnlockResult u = UnlockNow(out _, out _, out _);
            bool met = u.All && HoldingRules.NeedsFounding(_file);
            if (_unlockKnown && met && !_unlockWas && (_file == null || !_file.Draft.Any))
            {
                HoldingGame.Tell(NotificationType.Info, "reallife_hold_note_unlocked", HoldingGame.Data("days", Num(HoldingCatalogue.UnlockDays)), () => Open(TabOverview));
            }
            _unlockWas = met;
            _unlockKnown = true;
        }

        // The group's own day, on the day's read of the game.
        private void DayGroup(int day)
        {
            HoldingFile f = _file;
            if (f.Draft.Any && day > f.Draft.Expires && f.Draft.Kind != DraftKind.None)
            {
                string label = f.Draft.Label;
                f.Add(LogKind.DraftLapsed, day, label);
                HoldingRules.Discard(f.Draft);
                HoldingGame.Tell(NotificationType.Warning, "reallife_hold_note_draft_lapsed", HoldingGame.Data("name", label), () => Open(TabDeals));
            }
            if (f.Draft.Any && IsPurchase(f.Draft))
            {
                RaceDay(day);   // a startup the city bought, or a business another rival took, before the paper was signed
            }
            if (f.Held.Count > 0)
            {
                HeldDay(day);
            }
            if (!f.Signed || f.State == GroupState.Dissolved)
            {
                f.LastDay = day;
                return;
            }
            Sync(day, true);
            int prev = f.LastDay;
            int elapsed = HoldingCatalogue.Clamp(day - f.LastDay, 1, 30);
            f.LastDay = day;
            if (f.State == GroupState.Unseated)
            {
                if (HoldingRules.UnseatOut(f, day))
                {
                    HoldingRules.Dissolve(f);
                    f.Add(LogKind.Dissolved, day, f.HqPlace);
                    HoldingGame.Tell(NotificationType.Warning, "reallife_hold_note_dissolved", HoldingGame.Data("hq", HoldingGame.AddressWords(f.HqPlace)), () => Open(TabOverview));
                }
                return;
            }
            // The head office is paid for the days since the last day; what cannot be paid counts against the group.
            long cost = HoldingRules.HeadCost(f, day, HoldingGame.Level) * elapsed;
            bool paid = HoldingGame.Take(cost, HoldingGame.HeadKey, HeadName(f), f.HqPlace, false);
            ClashDays(prev, day);
            JoinedDay();
            paid &= IntegrationDay(prev, day);
            if (paid)
            {
                f.HeadUnpaid = 0;
                f.HeadPaidDay = day;
            }
            else
            {
                f.HeadUnpaid++;
                if (f.HeadUnpaid == 1)
                {
                    f.Add(LogKind.HeadUnpaid, day, HeadName(f), cost);
                    HoldingGame.Tell(NotificationType.Warning, "reallife_hold_note_head_unpaid",
                        HoldingGame.Data("amount", HoldingGame.Money(cost), "days", Num(HoldingCatalogue.HeadUnpaidDays)), () => Open(TabOverview));
                }
            }
            string[] pendingNames = null;
            int pending = 0;
            for (int i = 0; i < f.Subs.Count; i++)
            {
                pending += f.Subs[i].Pending >= 0 ? 1 : 0;
            }
            if (pending > 0)
            {
                pendingNames = new string[pending];
                int k = 0;
                for (int i = 0; i < f.Subs.Count; i++)
                {
                    if (f.Subs[i].Pending >= 0)
                    {
                        pendingNames[k++] = f.Subs[i].Place + (f.Subs[i].Pending == 1 ? "+" : "-");
                    }
                }
            }
            GroupDay o = HoldingRules.StepDay(f, day);
            for (int i = 0; pendingNames != null && i < pendingNames.Length; i++)
            {
                string place = pendingNames[i].Substring(0, pendingNames[i].Length - 1);
                bool into = pendingNames[i][pendingNames[i].Length - 1] == '+';
                HoldingBiz biz = BizAt(place);
                f.Add(into ? LogKind.PoolIn : LogKind.PoolOut, day, biz != null ? biz.Name : place);
            }
            if (o.StrainBegan)
            {
                f.Add(LogKind.Strained, day, string.Empty, o.Pool);
                HoldingGame.Tell(NotificationType.Warning, "reallife_hold_note_strain", HoldingGame.Data("days", Num(HoldingCatalogue.StrainDays), "out", Num(HoldingCatalogue.StrainOutDays),
                    "percent", Num(HoldingCatalogue.StrainHeadBp / 100)), () => Open(TabOverview));
            }
            else if (o.StrainEnded)
            {
                f.Add(LogKind.Recovered, day, string.Empty, o.Pool);
                HoldingGame.Tell(NotificationType.Success, "reallife_hold_note_recovered", HoldingGame.Data("pool", HoldingGame.Money(o.Pool)), () => Open(TabOverview));
            }
            if (!HoldingRules.HasBoard(f))
            {
                f.NextBoard = Math.Max(f.NextBoard, day + HoldingCatalogue.BoardEveryDays);   // a board starts counting when there are two companies
            }
            else if (HoldingRules.BoardLapse(f, day))
            {
                f.Add(LogKind.BoardLapsed, day, string.Empty);
                HoldingGame.Tell(NotificationType.Warning, "reallife_hold_note_board_lapsed", HoldingGame.Data("days", Num(HoldingCatalogue.BoardLapseDays)), () => Open(TabOverview));
            }
            else if (day == f.NextBoard)
            {
                HoldingGame.Tell(NotificationType.Info, "reallife_hold_note_board_due", HoldingGame.Data("hq", HoldingGame.AddressWords(f.HqPlace)), () => Open(TabOverview));
            }
        }

        private static string HeadName(HoldingFile f) => string.IsNullOrEmpty(f.HqPlace) ? "?" : HoldingGame.AddressWords(f.HqPlace);

        /// <summary>
        /// The seat and the subsidiaries as the game stands: an HQ no longer the player's unseats the group; a business with a month of books joins; one no longer the player's leaves; each
        /// kept one has yesterday's figures read into it. Called on the day and when the group is signed.
        /// </summary>
        private void Sync(int day, bool tell)
        {
            HoldingFile f = _file;
            if (f == null || !f.Signed || f.State == GroupState.Dissolved)
            {
                return;
            }
            if (f.State == GroupState.Seated && HqAt(f.HqPlace) == null)
            {
                HoldingRules.Unseat(f, day);
                f.Add(LogKind.Unseated, day, f.HqPlace);
                if (tell)
                {
                    HoldingGame.Tell(NotificationType.Warning, "reallife_hold_note_unseated",
                        HoldingGame.Data("hq", HoldingGame.AddressWords(f.HqPlace), "days", Num(HoldingCatalogue.UnseatDays)), () => Open(TabOverview));
                }
            }
            for (int i = 0; i < f.Subs.Count; i++)
            {
                f.Subs[i].Seen = false;
            }
            int joined = 0;
            string first = null;
            for (int i = 0; i < _biz.Count; i++)
            {
                HoldingBiz b = _biz[i];
                HoldingSub s = f.Sub(b.Place);
                if (s == null && f.State == GroupState.Seated && b.Days >= HoldingCatalogue.UnlockDays && f.Subs.Count < HoldingCatalogue.SubsMost)
                {
                    s = HoldingRules.Register(f, b.Place, b.Name, b.Culture, day, Math.Max(0, b.Profit30 * 2), HowCame.Own, true);
                    if (s != null)
                    {
                        joined++;
                        first = first ?? b.Name;
                        f.Add(LogKind.Joined, day, b.Name);
                    }
                }
                if (s != null)
                {
                    s.Seen = true;
                    s.Name = b.Name;
                    s.Result = b.HasBooks ? b.Profit : 0;
                    s.Takings = b.HasBooks ? b.Takings : 0;
                    s.Takings30 = b.Takings30;
                    s.Culture = b.Culture;
                }
            }
            for (int i = f.Subs.Count - 1; i >= 0; i--)
            {
                HoldingSub s = f.Subs[i];
                if (!s.Seen)
                {
                    string name = string.IsNullOrEmpty(s.Name) ? s.Place : s.Name;
                    string place = s.Place;
                    HoldingRules.Leave(f, place);
                    f.Add(LogKind.Left, day, name);
                    HoldingBridges.Left?.Invoke(place);
                    if (tell)
                    {
                        HoldingGame.Tell(NotificationType.Info, "reallife_hold_note_left", HoldingGame.Data("name", name), () => Open(TabCompanies));
                    }
                }
            }
            if (joined > 0 && tell)
            {
                HoldingGame.Tell(NotificationType.Info, joined == 1 ? "reallife_hold_note_joined" : "reallife_hold_note_joined_many",
                    HoldingGame.Data("name", first ?? "?", "n", Num(joined), "days", Num(HoldingCatalogue.UnlockDays)), () => Open(TabCompanies));
            }
        }

        // The seat and the subsidiaries once the save is read, without a notice for each.
        private void Seats()
        {
            if (_file != null && _file.Signed && Save != null)
            {
                Sync(Save.Day, false);
            }
        }
    }
}

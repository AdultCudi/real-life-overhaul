using System;
using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    public sealed partial class LogisticsDirector
    {
        private readonly List<BuildingRegistration> _owned = new List<BuildingRegistration>(32);
        private readonly List<string> _spoilItems = new List<string>(8);
        private readonly List<int> _spoilLives = new List<int>(8);
        private readonly List<int> _spoilChilled = new List<int>(8);      // pieces of each the place's fridges and freezers keep cold
        private readonly List<int> _spoilColdLives = new List<int>(8);    // and the days those keep at the usual pace
        // The same of a second look: the place a trip's goods came to (LifeThere), or a place as the next turn of the day finds it (NextTurn)
        private readonly List<string> _otherItems = new List<string>(8);
        private readonly List<int> _otherLives = new List<int>(8), _otherChilled = new List<int>(8), _otherColdLives = new List<int>(8);
        private bool _thereRead;          // the place a stop's goods came to has been read for this stop
        private readonly List<string> _gone = new List<string>(8);
        private readonly List<string> _staleUse = new List<string>(8);   // the products whose week of use holds no day of the last seven, at a place's turn of the day
        private readonly List<Cohort> _taken = new List<Cohort>(SpoilRules.CohortsMost);
        private int _ownedHour = -1;          // the absolute game hour the list of places was read in
        private int _spoilAt;                 // the next place looked at
        private int _roundSpoiled, _roundCents, _roundPlaces, _roundDay = -1;   // what the turn of the day threw out, for its one notice

        private void SpoilStart()
        {
            _ownedHour = -1;
            _spoilAt = 0;
            _roundDay = -1;
            _roundAt = -1;
            _roundAgain = false;
        }

        private void SpoilStop()
        {
            _owned.Clear();
            _ownedHour = -1;
        }

        // One of the player's places a second: its goods that spoil matched to what it holds, and at the turn of a day what is
        // past its life thrown out. The list of places is read again each game hour.
        private void SpoilSecond(int today)
        {
            RoundStep(today);
            ColdSecond(today);
            int hour = LogisticsGame.Now / 60;
            if (hour != _ownedHour)
            {
                _ownedHour = hour;
                LogisticsGame.Owned(_owned);
                if (_spoilAt >= _owned.Count)
                {
                    _spoilAt = 0;
                }
            }
            if (_owned.Count == 0)
            {
                return;
            }
            if (_spoilAt >= _owned.Count)
            {
                _spoilAt = 0;
                Told(today);   // a whole round of the places: the turn's notice, once
            }
            Visit(_owned[_spoilAt++], today);
        }

        private void Visit(BuildingRegistration reg, int today)
        {
            SpoilPlace p = Settle(reg, today);
            if (p == null)
            {
                return;
            }
            if (p.Turned < today)
            {
                Turn(reg, p, today);   // after the batches were made to hold what the place holds now: stock that came in since the last look is today's, never an older batch's
            }
            GiveEvening(reg, p, today);
        }

        // The place's batches made to hold what it holds now (stock come in is today's, stock gone is taken from the oldest), its lives and cold
        // shares read again. Nothing is thrown out here. Also run for every place once each game hour (a round, spread over the seconds), so a day of selling out and stocking up again
        // (or a skip of several days) is read hour by hour and never as one net figure that leaves the old batch standing for the new stock. The lists in hand (_spoil*) are the
        // place as today's turn judges it; what the record keeps for the pages, the planner and the evening's gift is the place as the next turn will.
        private SpoilPlace Settle(BuildingRegistration reg, int today)
        {
            if (reg == null || reg.Address == null)
            {
                return null;
            }
            string key = LogisticsGame.Key(reg.Address);
            LogisticsGame.Spoilable(reg, _spoilItems, _spoilLives, _spoilChilled, _spoilColdLives);
            if (_spoilItems.Count == 0 && !_spoil.Places.ContainsKey(key))
            {
                return null;   // nothing here spoils: no record is made
            }
            SpoilPlace p = _spoil.Place(key);
            if (p.Turned < 0)
            {
                p.Turned = today;   // first seen (a save from before, or new stock): everything held is taken as stocked today
            }
            int pace = SpoilRules.Pace;
            if (p.Pace != pace)
            {
                Repace(p, pace, today);
            }
            for (int i = 0; i < _spoilItems.Count; i++)
            {
                p.Lives[_spoilItems[i]] = SpoilRules.Scale(_spoilLives[i], pace);
                p.Chilled[_spoilItems[i]] = _spoilChilled[i];
                p.ColdLives[_spoilItems[i]] = SpoilRules.Scale(_spoilColdLives[i], pace);
                List<Cohort> held = p.Of(_spoilItems[i]);
                int had = SpoilRules.Total(held), onSite = LogisticsGame.InStock(reg, _spoilItems[i]);
                p.UsedRing(_spoilItems[i]).Add(today, Math.Max(0, had - onSite));   // the planner's use rate: what left, never what spoiled (those were taken from the batches already)
                int came = SpoilRules.Match(held, onSite, today);
                if (GiveWanted && onSite < had)
                {
                    Sold(p, _spoilItems[i], had - onSite, today);
                }
                p.Note(today, 0, came, 0);
            }
            if (CoverChanges(key, reg))
            {
                NextTurn(reg, p);
            }
            _gone.Clear();
            foreach (KeyValuePair<string, List<Cohort>> kv in p.Batches)
            {
                if (!_spoilItems.Contains(kv.Key))
                {
                    _gone.Add(kv.Key);   // none of it here now: sold, used or moved
                }
            }
            for (int i = 0; i < _gone.Count; i++)
            {
                p.UsedRing(_gone[i]).Add(today, SpoilRules.Total(p.Batches[_gone[i]]));
                if (GiveWanted)
                {
                    Sold(p, _gone[i], SpoilRules.Total(p.Batches[_gone[i]]), today);   // all of it left
                }
                p.Batches.Remove(_gone[i]);
                p.Lives.Remove(_gone[i]);
                p.Chilled.Remove(_gone[i]);
                p.ColdLives.Remove(_gone[i]);
            }
            return p;
        }

        // A cold room that failed or lost its power today still kept its goods at this day's turn and will not at the next (and one that is back tomorrow will): the record
        // then holds what that one will judge by, so the pages and the planner say what is lost unless the room is put right, and the evening's gift takes that and no more.
        // A second look, on such a day only.
        private void NextTurn(BuildingRegistration reg, SpoilPlace p)
        {
            _coverAhead = 1;
            try
            {
                LogisticsGame.Spoilable(reg, _otherItems, _otherLives, _otherChilled, _otherColdLives);
            }
            finally
            {
                _coverAhead = 0;
            }
            for (int i = 0; i < _otherItems.Count; i++)
            {
                p.Chilled[_otherItems[i]] = _otherChilled[i];
                p.ColdLives[_otherItems[i]] = SpoilRules.Scale(_otherColdLives[i], p.Pace);
            }
        }

        // The game hour only marks that a round of the places is due (HourRound); the second then settles them a few at a time inside a small
        // budget, so a player with many places gets no spike at the hour. A new hour that comes before the round ends carries the round on and
        // asks for one more after it (never restarting at the first place, so the last places are not starved in a skip). Not saved.
        private static readonly long RoundBudgetTicks = System.Diagnostics.Stopwatch.Frequency / 1000;   // one millisecond of a second's look
        private int _roundAt = -1;       // the next place of the hour's round, -1 when no round is due
        private bool _roundAgain;        // an hour came while a round was on

        private void HourRound()
        {
            if (_roundAt < 0)
            {
                _roundAt = 0;
            }
            else
            {
                _roundAgain = true;
            }
        }

        private void RoundStep(int today)
        {
            if (_roundAt < 0)
            {
                return;
            }
            if (_roundAt == 0)
            {
                LogisticsGame.Owned(_owned);
                _ownedHour = LogisticsGame.Now / 60;
            }
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            while (_roundAt < _owned.Count)
            {
                Settle(_owned[_roundAt++], today);
                if (System.Diagnostics.Stopwatch.GetTimestamp() - start >= RoundBudgetTicks)
                {
                    break;
                }
            }
            if (_roundAt >= _owned.Count)
            {
                _roundAt = _roundAgain ? 0 : -1;
                _roundAgain = false;
            }
        }

        // A save from before the batches were read at every arrival may hold ages that are wrong (new stock under an old day, which the next turn
        // would throw out). Once, the places' batches are dropped, and what each holds is taken as stocked the day it is next read, as when the
        // option is first switched on. Saved, so it is not done again.
        private void MendAges()
        {
            if (_spoil == null || _spoil.Mended)
            {
                return;
            }
            int n = 0;
            foreach (KeyValuePair<string, SpoilPlace> kv in _spoil.Places)
            {
                n += kv.Value.Batches.Count;
                kv.Value.Batches.Clear();
            }
            _spoil.Mended = true;
            if (n > 0)
            {
                Logger?.Info("Food spoilage: the ages of the goods kept before this version were read afresh (" + n + " product(s) at "
                             + _spoil.Places.Count + " place(s)); what is held counts as stocked today.");
            }
        }

        // The option moved since this place was last looked at: its batches keep the share of their life they have used, so nothing
        // is thrown out at once by a shorter life and nothing is made fresh by a longer one.
        private void Repace(SpoilPlace p, int pace, int today)
        {
            foreach (KeyValuePair<string, List<Cohort>> kv in p.Batches)
            {
                int at = _spoilItems.IndexOf(kv.Key);
                int usual = at >= 0 ? _spoilLives[at] : SpoilRules.UsualLife(kv.Key, LogisticsGame.Weighed(kv.Key), false);
                SpoilRules.Rebase(kv.Value, usual, p.Pace, pace, today);
            }
            p.Pace = pace;
        }

        // The turn of a day at a place: each product's pieces past their life thrown out by the game's own calls.
        private void Turn(BuildingRegistration reg, SpoilPlace p, int today)
        {
            SpoilPlanRules.Forget(p.Used, today, _staleUse);   // the planner's rate of a product not held for a week is gone with it
            int spoiled = 0, cents = 0;
            foreach (KeyValuePair<string, List<Cohort>> kv in p.Batches)
            {
                int at = _spoilItems.IndexOf(kv.Key);
                int life = at >= 0 ? SpoilRules.Scale(_spoilLives[at], p.Pace) : SpoilRules.Life(kv.Key, LogisticsGame.Weighed(kv.Key), false);
                int coldLife = at >= 0 ? SpoilRules.Scale(_spoilColdLives[at], p.Pace) : 0;
                int due = SpoilRules.Expired(kv.Value, life, coldLife, at >= 0 ? _spoilChilled[at] : 0, today);
                if (due <= 0)
                {
                    continue;
                }
                int gone = LogisticsGame.Discard(reg, kv.Key, due, out int paid);
                SpoilRules.Take(kv.Value, gone, null);
                spoiled += gone;
                cents += paid;
            }
            p.Turned = today;
            if (spoiled <= 0)
            {
                return;
            }
            p.Note(today, spoiled, 0, cents);
            _changes++;
            if (_roundDay != today)
            {
                _roundDay = today;
                _roundSpoiled = _roundCents = _roundPlaces = 0;
            }
            _roundSpoiled += spoiled;
            _roundCents += cents;
            _roundPlaces++;
            Logger?.Info("Food spoilage: " + spoiled + " piece(s) past their shelf life thrown out at " + LogisticsGame.NameOf(reg) + " (cost " + cents + " cents).");
        }

        // The day's one notice of stock thrown out, after a whole round of the places.
        private void Told(int today)
        {
            if (GaveLastEvening(today) && _spoil.Told < today)
            {
                TellGave(today);
                return;
            }
            if (_roundDay != today || _roundSpoiled <= 0 || _spoil.Told >= today)
            {
                return;
            }
            _spoil.Told = today;
            Notifications.Show(NotificationType.Warning, "reallife_spoil_note", new Dictionary<string, string>
            {
                { "count", _roundSpoiled.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                { "places", _roundPlaces.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                { "amount", Ui.UiText.Money(_roundCents / 100f) }
            }, 9f, null, null, true, false);
        }

        // A stop's goods are about to leave their warehouse (the trip's Arrive): its batches are made to hold what it holds now, and how long it keeps each product is read
        // into the lists in hand for Moved, for what the last look kept may be from before a load or an hour old. Nothing is read for a stop without goods that spoil.
        private void Leaving(BuildingRegistration from, TripStop stop)
        {
            _thereRead = false;
            for (int g = 0; SpoilOn && g < stop.Items.Count; g++)
            {
                if (SpoilRules.Life(stop.Items[g], LogisticsGame.Weighed(stop.Items[g]), true) > 0)
                {
                    Settle(from, LogisticsGame.Day);
                    return;
                }
            }
        }

        // Goods moved by a trip, their warehouse settled just before they went (Leaving): their batches go with them, oldest first. They keep their day, but for those that
        // kept longer where they lay (a cold room, a fridge, a freezer) than the place they come to keeps them, or where the two places last read their batches at different
        // paces: those bring the share of their life they have used, so goods not yet due where they were are not due when they come, and none is made fresh.
        private void Moved(string fromKey, string toKey, string item, int count)
        {
            bool weighed = LogisticsGame.Weighed(item);
            if (!SpoilOn || count <= 0 || SpoilRules.Life(item, weighed, true) <= 0)
            {
                return;
            }
            int today = LogisticsGame.Day;
            SpoilPlace to = _spoil.Place(toKey);
            if (to.Turned < 0)
            {
                to.Turned = today;
            }
            _taken.Clear();
            if (_spoil.Places.TryGetValue(fromKey, out SpoilPlace from) && from.Batches.TryGetValue(item, out List<Cohort> b))
            {
                int at = _spoilItems.IndexOf(item), usual = SpoilRules.UsualLife(item, weighed, false), life = at >= 0 ? _spoilLives[at] : usual, coldLife = at >= 0 ? _spoilColdLives[at] : 0;
                int warm = Math.Max(0, SpoilRules.Total(b) - (at >= 0 ? _spoilChilled[at] : 0));   // the newest are the cold ones, as at the turn of the day
                SpoilRules.Take(b, count, _taken);
                from.UsedRing(item).Add(today, count);   // sent on: use, to the planner
                if (_taken.Count > 0 && (life > usual || coldLife > usual || from.Pace != to.Pace))
                {
                    int there = LifeThere(toKey, item, usual);
                    SpoilRules.OutOfCold(_taken, warm, SpoilRules.Scale(life, from.Pace), SpoilRules.Scale(coldLife, from.Pace), SpoilRules.Scale(there, from.Pace), today);
                    SpoilRules.Arrive(_taken, there, from.Pace, to.Pace, today);
                }
            }
            List<Cohort> into = to.Of(item);
            for (int i = 0; i < _taken.Count; i++)
            {
                SpoilRules.Add(into, _taken[i].Day, _taken[i].Count);
            }
            to.Note(today, 0, count, 0);
        }

        // Days a product keeps at the usual pace at the place it has just come to, read as it stands now (once a stop, and only where it can matter): its cold room's where
        // that covers all the place holds of it (and goes on doing so at the next turn), else by its coldest holder there, the life its turn of the day judges the first by.
        private int LifeThere(string toKey, string item, int usual)
        {
            BuildingRegistration reg = LogisticsGame.Reg(toKey);
            if (!_thereRead)
            {
                _thereRead = true;
                LogisticsGame.Spoilable(reg, _otherItems, _otherLives, _otherChilled, _otherColdLives);
            }
            int at = _otherItems.IndexOf(item);
            if (at < 0)
            {
                return usual;
            }
            bool covered = _otherChilled[at] > 0 && _otherChilled[at] >= LogisticsGame.InStock(reg, item) && !CoverChanges(toKey, reg);
            return covered ? Math.Max(_otherLives[at], _otherColdLives[at]) : _otherLives[at];
        }

        // ------------------------------------------------------------------------------------------------- what the pages read

        /// <summary>
        /// Turns of the day until the oldest of a product at a place spoils (1: tonight), as the place keeps it now; -1 when it never
        /// spoils, the place holds none, or spoilage is off. For the stock pages and the buy page.
        /// </summary>
        public int SpoilsIn(BuildingRegistration place, string item)
        {
            if (!SpoilOn || place == null || place.Address == null || string.IsNullOrEmpty(item)
                || !_spoil.Places.TryGetValue(LogisticsGame.Key(place.Address), out SpoilPlace p) || !p.Batches.TryGetValue(item, out List<Cohort> b))
            {
                return -1;
            }
            int life = p.Lives.TryGetValue(item, out int kept) ? kept : SpoilRules.Life(item, LogisticsGame.Weighed(item), false);
            return SpoilRules.SpoilsIn(b, life, p.ColdLives.TryGetValue(item, out int coldLife) ? coldLife : 0, p.Chilled.TryGetValue(item, out int cold) ? cold : 0, LogisticsGame.Day);
        }

        /// <summary>
        /// Pieces of a product at a place that its fridges and freezers keep cold as the place last looked (0 when none, when the game's
        /// own cold shelves take the product, or when spoilage is off). For the stock page's plain line on what a fridge does.
        /// </summary>
        public int Chilled(BuildingRegistration place, string item)
        {
            return SpoilOn && place != null && place.Address != null && !string.IsNullOrEmpty(item)
                   && _spoil.Places.TryGetValue(LogisticsGame.Key(place.Address), out SpoilPlace p) && p.Chilled.TryGetValue(item, out int n) ? n : 0;
        }

        /// <summary>
        /// Days a product bought now keeps (out of or in cold storage); -1 when it never spoils or spoilage is off. Static, so the
        /// buy page may ask before the feature has started: it reads only the switch and the rules.
        /// </summary>
        public static int ShelfLife(string item, bool cold)
        {
            if (!SpoilWanted || string.IsNullOrEmpty(item))
            {
                return -1;
            }
            int life = SpoilRules.Life(item, LogisticsGame.Weighed(item), cold);
            return life > 0 ? life : -1;
        }

        /// <summary>A place's pieces spoiled and their cost (cents) today or over the last seven days, and the share of what came in, per cent (-1 none).</summary>
        public bool Spoiled(BuildingRegistration place, bool today, out int pieces, out int cents, out int percent)
        {
            pieces = cents = 0;
            percent = -1;
            if (!SpoilOn || place == null || place.Address == null || !_spoil.Places.TryGetValue(LogisticsGame.Key(place.Address), out SpoilPlace p))
            {
                return false;
            }
            p.Sum(LogisticsGame.Day, today, out pieces, out int came, out cents);
            percent = SpoilRules.Percent(pieces, came);
            return true;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using BAModAPI;
using UI.Load;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// Pets in the family: the player adopts or buys an animal, keeps it at home (it rests, eats, wanders and comes to them; they feed, play with, groom and clean up after it by hand), takes
    /// a dog for walks on a lead, has it checked at the vet, may insure it and enter a dog in the city's show, and grieves when it dies. The rules are game-free (PetRules, PetCatalogue,
    /// PetStore) and run here against the game (PetGame). Under its own option: off, nothing is shown, charged or aged, and what the save holds is kept. COST: no Update of its own;
    /// a one-second timer on the real clock that compares the game's hour (a pass over at most four pets), the day's round queued through DaySpread, and while the player is
    /// at home or on a walk one look a second at the bodies; a body moves itself (PetBody) only while it is made, which is near the player.
    /// </summary>
    public sealed partial class PetDirector : MonoBehaviour
    {
        public const string AppId = "RealLifePets";
        private static readonly int HotTick = HotSpots.Slot("Pets: PetDirector.Tick");

        public static IModLogger Logger;
        public static PetDirector Instance { get; private set; }

        private PetSave _s;
        private GameInstance _save;
        private Action _onSave;
        private bool _broken;
        private int _revision;
        private int _day = -1;
        private PetApp _app;
        private bool _wasOn;

        private static GameInstance Save => SaveGameManager.Current;
        private static bool Verbose => Meta.Dev.Verbose;

        /// <summary>True while pets run: their option is on and no fault has stopped them.</summary>
        public static bool On => Settings.Pets && Instance != null && !Instance._broken;

        /// <summary>The save's pets, for the pages; null before the open save has been read (a previous save's are never handed out).</summary>
        public PetSave S => Mine ? _s : null;

        private bool Mine => _s != null && ReferenceEquals(Save, _save);

        /// <summary>Moves whenever what a page shows may have changed.</summary>
        public int Revision => _revision;

        private bool Ageless => Settings.PetsAgeless;

        private void Awake()
        {
            Instance = this;
            _onSave = OnSave;
            InitHome();
            InitWalk();
            GameUi.GameSprites.Want(PetApp.AppGlyphs);
            StartCoroutine(Guard.Routine(Tick()));
        }

        private void OnDestroy()
        {
            SaveHook.Drop(_onSave);
            DaySpread.Shared.Drop(this);
            HomeDown("the city is going");
            EndWalk(false, "the city is going");
            PetPlace.Down();
            try
            {
                _app?.Remove();
                _app = null;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Touch()
        {
            _revision++;
        }

        private IEnumerator Tick()
        {
            var second = new WaitForSecondsRealtime(1f);
            while (true)
            {
                yield return second;
                if (_broken)
                {
                    continue;
                }
                try
                {
                    Slow();
                }
                catch (Exception e) when (Guard.StandsDown(e, "pets"))
                {
                    Break();
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                    Logger?.Warn("Pets: pets are off for this session after the error above; what the save holds is kept as it is.");
                    Break();
                }
            }
        }

        private void Break()
        {
            _broken = true;
            try
            {
                HomeDown("pets stood down");
                EndWalk(false, "pets stood down");
                PetPlace.Down();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private void Slow()
        {
            using var hotSpot = HotSpots.Time(HotTick);
            GameInstance save = Save;
            if (save == null || LoadScene.isLoading || GameManager.isCitySceneBeingUnloaded || Meta.SaveTools.Dormant || !ModState.Loaded)
            {
                return;
            }
            if (!ReferenceEquals(save, _save))
            {
                HomeDown("another save");
                EndWalk(false, "another save");
                _save = save;
                Load(save);
            }
            SaveHook.Keep(_onSave);   // the line is written while off too, so switching off keeps the pets
            AppLook();
            bool on = Settings.Pets;
            if (!on)
            {
                if (_wasOn)
                {
                    _wasOn = false;
                    HomeDown("its option is off");
                    EndWalk(false, "its option is off");
                    PetPlace.Down();
                    Touch();
                }
                return;
            }
            _wasOn = true;
            PetPlace.Up(this);
            Hours();
            HomeLook();
            WalkLook();
            PlaceLook();
            CounterLook();
        }

        private void Load(GameInstance save)
        {
            if (save.modData == null)
            {
                save.modData = new Dictionary<string, string>();
            }
            PetSave loaded = PetStore.Load(save.modData, out int version);
            bool fresh = loaded == null;
            if (fresh && save.modData.ContainsKey(PetStore.Key))
            {
                SaveLines.Unreadable(save.modData, PetStore.Key, "it could not be read");
                Logger?.Warn("Pets: the save's line of pets could not be read (" + PetStore.Key + "); no pets are shown, and the line is kept in the save as it is.");
            }
            _s = loaded ?? new PetSave { Seed = new System.Random().Next(1, int.MaxValue) };
            _s.LastDay = _s.LastDay > 0 ? _s.LastDay : PetGame.Day;
            _s.LastStamp = _s.LastStamp > 0 ? _s.LastStamp : PetGame.Stamp;
            _day = PetGame.Day;
            Touch();
            if (!fresh || Verbose)
            {
                Logger?.Info("Pets: " + (fresh ? "opened for this save" : "loaded (version " + version + ")") + ": " + _s.Pets.Count + " pets, " + _s.Memories.Count + " remembered.");
            }
        }

        // Inside the game's save event: the line from the very first save, so the seed every draw comes from is kept.
        private void OnSave()
        {
            GameInstance save = Save;
            if (save == null || save.modData == null || _s == null || !ReferenceEquals(save, _save) || SaveLines.IsKept(save.modData, PetStore.Key))
            {
                return;
            }
            DaySpread.Shared.Flush(this);   // a day's round still queued is finished before the line is written
            save.modData[PetStore.Key] = PetStore.Write(_s);
        }

        /// <summary>The feature's data is reset (Meta/SaveTools): the pets are forgotten. Nothing is given back: a reset is the player's own.</summary>
        public void Forget()
        {
            DaySpread.Shared.Drop(this);
            HomeDown("its data was reset");
            EndWalk(false, "its data was reset");
            _s = new PetSave { Seed = new System.Random().Next(1, int.MaxValue), LastDay = PetGame.Day, LastStamp = PetGame.Stamp };
            Save?.modData?.Remove(PetStore.Key);
            Touch();
        }

        /// <summary>The app off the phone (the options' clean-up); it comes back with the next look.</summary>
        public void Release()
        {
            try
            {
                _app?.Remove();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            _app = null;
        }

        private void AppLook()
        {
            if (!Settings.Pets)
            {
                if (_app != null)
                {
                    Release();
                }
                return;
            }
            if (_app == null)
            {
                _app = new PetApp(this);
            }
            _app.Install();
        }

        // ---- the clock

        // The hour's round: needs run down, the carers see to what they can, the day's work is queued once a day.
        private void Hours()
        {
            if (!Mine)
            {
                return;
            }
            int stamp = PetGame.Stamp;
            if (stamp == _s.LastStamp)
            {
                return;
            }
            int from = _s.LastStamp, to = Math.Min(stamp, from + 24 * 4);
            if (stamp < from)
            {
                _s.LastStamp = stamp;   // the clock went back (a loaded older save): nothing runs backwards
                return;
            }
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                PetRules.Run(_s.Pets[i], from, to);
            }
            int dpy = PetGame.DaysPerYear;
            for (int h = from + 1; h <= stamp && h <= from + 24 * 4; h++)
            {
                int hour = h % 24;
                Carers(h / 24, hour);
                if (hour == PetCatalogue.ShowHour)
                {
                    ShowHour(h / 24);
                }
            }
            _s.LastStamp = stamp;
            int day = PetGame.Day;
            if (day != _s.LastDay)
            {
                int firstDay = Math.Max(_s.LastDay + 1, day - 4);
                _s.LastDay = day;
                for (int d = firstDay; d <= day; d++)
                {
                    QueueDay(d, dpy);
                }
            }
            Touch();
        }

        private void QueueDay(int day, int dpy)
        {
            int at = 0;
            bool household = false;
            DaySpread.Shared.Add(this, "Pets: the day " + day, () =>
            {
                if (!Mine)
                {
                    return true;
                }
                if (!household)
                {
                    household = true;
                    Household(day, dpy);
                    return false;
                }
                if (at >= _s.Pets.Count)
                {
                    return true;
                }
                PetRecord p = _s.Pets[at];
                if (!Pet(p, day, dpy))
                {
                    at++;   // (a pet that died is out of the list: the same place now holds the next)
                }
                return false;
            }, Time.frameCount);
        }

        // ---- one pet's day (true: it died and went from the list)

        private bool Pet(PetRecord p, int day, int dpy)
        {
            PetDay events = PetRules.Day(p, day, dpy, _s.Seed, Ageless);
            if ((events & PetDay.Died) != 0)
            {
                Died(p, day, p.Ill == (int)PetIllness.Serious && PetRules.AgeDays(p, day) < p.LifeDays ? 1 : 0);
                return true;
            }
            string name = p.Name;
            if ((events & PetDay.FellIll) != 0)
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_ill", "name", name);
            }
            if ((events & PetDay.TurnedSerious) != 0)
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_serious", "name", name);
            }
            if ((events & PetDay.Neglected) != 0)
            {
                PetText.Say(NotificationType.Warning, p.Food < PetCatalogue.FoodStarving ? "reallife_pet_note_hungry" : "reallife_pet_note_filthy", "name", name);
            }
            if ((events & PetDay.CheckDue) != 0)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_note_check_due", "name", name);
            }
            if ((events & PetDay.Warned) != 0)
            {
                PetText.Say(NotificationType.Info, p.WarnedOld >= 2 ? "reallife_pet_note_slowing" : "reallife_pet_note_old", "name", name);
            }
            Touch();
            return false;
        }

        // The pet has died: told with care, remembered, the home a little quieter.
        private void Died(PetRecord p, int day, int cause)
        {
            _s.Pets.Remove(p);
            _s.Lost++;
            _s.Memories.Add(PetRules.Remember(p, day, cause));
            while (_s.Memories.Count > PetRules.MemoriesKept)
            {
                _s.Memories.RemoveAt(0);
            }
            if (_s.ShowPet == p.Id)
            {
                _s.ShowDay = _s.ShowPet = 0;
            }
            if (_walkPet == p.Id)
            {
                EndWalk(false, "the pet died");
            }
            RemoveBody(p.Id);
            string key = cause == 1 ? "reallife_pet_note_died_ill" : "reallife_pet_note_died_old";
            PetText.Say(NotificationType.Info, key, "name", p.Name, "age", PetText.Age(p, day, PetGame.DaysPerYear));
            PetBridges.Mood?.Invoke(PetModifiers.Grief, PetModifiers.GriefHours);
            PetBridges.Moment?.Invoke(2, p.Name);
            if (_s.Pets.Count == 0)
            {
                ReturnDeposit();
            }
            Logger?.Info("Pets: " + p.Name + " died (" + (cause == 1 ? "an illness" : "old age") + ") on day " + day + " at the age of " + PetText.Age(p, day, PetGame.DaysPerYear) + ".");
            Touch();
        }

        // ---- the household's day: the bag on its way, the policy's month, the pet company, the home's remarks

        private void Household(int day, int dpy)
        {
            if (_s.Due > 0 && day >= _s.DueDay)
            {
                _s.Meals = Math.Min(PetCatalogue.MealsMost, _s.Meals + _s.Due);
                int arrived = _s.Due;
                _s.Due = 0;
                _s.DueDay = 0;
                PetText.Say(NotificationType.Info, "reallife_pet_note_bag", "n", PetText.Whole(arrived));
            }
            if (_s.Pets.Count == 0)
            {
                _s.PlanMissed = 0;
                return;
            }
            Premium(day, dpy);
            bool happy = false;
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                happy |= PetRules.Mood(_s.Pets[i]) >= PetCatalogue.MoodFine && _s.Pets[i].Bond >= PetCatalogue.BondSteps[1];
            }
            if (happy)
            {
                PetBridges.Mood?.Invoke(PetModifiers.Company, PetModifiers.CompanyHours);
            }
            int remark = PetRules.Remark(_s, day);
            if (remark != 0)
            {
                _s.RemarkDay = day;
                Remark(remark);
            }
            if (_s.Meals <= 3 && _s.Due == 0)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_note_low_food");
            }
        }

        // The partner, the flatmate or a neighbour has a word about the mess or the noise.
        private void Remark(int what)
        {
            PetHome home = PetGame.Home();
            int carers = home.Valid && PetBridges.Carers != null ? PetBridges.Carers(home.Street, home.Number) : 0;
            string who = (carers & PetBridges.CarerPartner) != 0 ? PetBridges.PartnerName?.Invoke() : (carers & PetBridges.CarerMate) != 0 ? PetBridges.MateName?.Invoke() : null;
            string key = what == 1 ? (string.IsNullOrEmpty(who) ? "reallife_pet_remark_mess_neighbour" : "reallife_pet_remark_mess")
                : (string.IsNullOrEmpty(who) ? "reallife_pet_remark_noise_neighbour" : "reallife_pet_remark_noise");
            PetText.Say(NotificationType.Info, key, "name", who ?? string.Empty);
        }

        // ---- what the carers do: the partner, a flatmate or the staff feed a hungry pet and walk a dog

        private void Carers(int day, int hour)
        {
            if (hour != PetCatalogue.CarerFeedHour && hour != PetCatalogue.CarerWalkHour)
            {
                return;
            }
            PetHome home = PetGame.Home();
            int carers = home.Valid && PetBridges.Carers != null ? PetBridges.Carers(home.Street, home.Number) : 0;
            if (carers == 0)
            {
                return;
            }
            int who = (carers & PetBridges.CarerPartner) != 0 ? 1 : (carers & PetBridges.CarerStaff) != 0 ? 2 : (carers & PetBridges.CarerMate) != 0 ? 3 : 0;
            if (who == 0)
            {
                return;
            }
            int stamp = day * 24 + hour;
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                PetRecord p = _s.Pets[i];
                if (hour == PetCatalogue.CarerFeedHour && p.Food < 60)
                {
                    PetResult r = PetRules.Do(p, PetAct.Feed, day, stamp, TakeMeal(p));
                    if (r == PetResult.Done)
                    {
                        p.Carer = who;
                    }
                }
                else if (hour == PetCatalogue.CarerWalkHour && PetRules.Walkable(p.Def) && p.Fun < PetCatalogue.CarerWalkFunBelow && p.Ill == 0 && p.Food > 25 && day != p.LastWalk)
                {
                    PetRules.Walked(p, PetCatalogue.WalkMetres, day);
                    p.Carer = who;
                }
                if (p.Mess >= PetCatalogue.MessSick - 20 && (carers & PetBridges.CarerStaff) != 0)
                {
                    p.Mess = 0;   // the cleaner sees to the mess
                }
            }
        }

        // A meal from the cupboard; false (nothing taken) when it is empty.
        private bool TakeMeal(PetRecord p)
        {
            if (_s.Meals <= 0)
            {
                return false;
            }
            _s.Meals--;
            return true;
        }

        private void ReturnDeposit()
        {
            if (_s.Deposit > 0)
            {
                int back = _s.Deposit;
                _s.Deposit = 0;
                PetGame.Receive(back, "reallife_transaction_pet_deposit_back");
                PetText.Say(NotificationType.Info, "reallife_pet_note_deposit_back", "amount", PetText.Money(back));
            }
        }
    }
}

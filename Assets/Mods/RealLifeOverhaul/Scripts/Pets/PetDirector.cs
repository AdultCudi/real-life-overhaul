using System;
using System.Collections;
using System.Collections.Generic;
using BAModAPI;
using Helpers;
using Localizor;
using RealLifeOverhaul.GameUi;
using UI.Load;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// Pets in the family: the player adopts an animal at the shelter or buys one at the pet shop, names it and keeps it at home (it rests, eats, wanders and comes to them; they
    /// feed, play with, groom, train and clean up after it by hand), takes a dog for walks on a lead, has it seen at the vet's, may insure it, enter a dog in the city's show and
    /// run a pet counter in a shop of their own, and says goodbye when it dies. The rules are game-free (PetRules, PetCatalogue, PetStore) and run here against the game
    /// (PetGame). Under its own option: off, nothing is shown, charged or aged, and what the save holds is kept. COST: no Update of its own; a one-second timer on the real
    /// clock that compares the game's hour (a pass over at most four pets), the day's round queued through DaySpread, and while the player is at home, on a walk, at one of
    /// the three places or in the shop with the counter, one look a second at what stands there; a body moves itself (PetBody) only while it is made, which is near the player.
    /// </summary>
    public sealed partial class PetDirector : MonoBehaviour
    {
        private static readonly int HotTick = HotSpots.Slot("Pets: PetDirector.Tick");

        public static IModLogger Logger;
        public static PetDirector Instance { get; private set; }

        private PetSave _s;
        private GameInstance _save;
        private Action _onSave;
        private bool _broken;
        private int _revision;
        private bool _wasOn;
        private JobProps _handProps;
        private JobBody _hands;      // the player's own body, for kneeling down to an animal
        private PetHome _home;       // where the pets live, as of the last look (LookHome)
        private bool _homeKnown;     // ...and whether the game could be asked at all
        private BuildingRegistration _insideReg;   // the building the player was in at the last look, null in the street

        private static GameInstance Save => SaveGameManager.Current;
        private static bool Verbose => Meta.Dev.Verbose;

        public static void Attach(GameObject root, IModLogger logger)
        {
            Logger = logger;
            PetGame.Logger = logger;
            root.AddComponent<PetDirector>();
        }

        /// <summary>True while pets run: their option is on and no fault has stopped them.</summary>
        public static bool On => Settings.Pets && Instance != null && !Instance._broken;

        /// <summary>True while a save is read, the option is on and nothing has failed.</summary>
        public bool Running => Mine && !_broken && Settings.Pets;

        /// <summary>The save's pets, for the pages; null before the open save has been read (a previous save's are never handed out).</summary>
        public PetSave S => Mine ? _s : null;

        private bool Mine => _s != null && ReferenceEquals(Save, _save);

        /// <summary>Moves whenever what a page shows may have changed.</summary>
        public int Revision => _revision;

        /// <summary>No pet grows old or dies of an illness while the option is on.</summary>
        private static bool Ageless => Settings.PetsAgeless;

        private void Awake()
        {
            Instance = this;
            _onSave = OnSave;
            _handProps = new JobProps(transform);
            _hands = new JobBody(_handProps, Logger);
            InitHome();
            InitWalk();
            InitPlaces();
            GameSprites.Want(AppGlyphs);   // asked for before the one look behind the loading screen (GameSprites.Prewarm)
            StartCoroutine(Guard.Routine(Tick()));
        }

        private void OnDestroy()
        {
            SaveHook.Drop(_onSave);
            DaySpread.Shared.Drop(this);
            Down("the city is going");
            try
            {
                RemoveApp();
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

        // Everything the pets put in the world is taken out again: the bodies, the things at home, the lead, the panels, the floors asked for.
        private void Down(string why)
        {
            try
            {
                EndWalk(false, why);
                HomeDown(why);
                PlacesDown(why);
                CounterDown(why);
                CityDogsDown();
                _hands?.Release();
                PetPlace.Down();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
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
            Down("pets stood down");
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
                EndWalk(false, "another save");
                HomeDown("another save");
                PlacesDown("another save");
                CounterDown("another save");
                _save = save;
                Load(save);
            }
            SaveHook.Keep(_onSave);   // the line is written while off too, so switching off keeps the pets
            bool on = Settings.Pets;
            if (!on)
            {
                if (_wasOn)
                {
                    _wasOn = false;
                    Down("its option is off");
                    Touch();
                }
                RemoveApp();
                if (_s.LastStamp != PetGame.Stamp)
                {
                    PetRules.Wait(_s, PetGame.Day, PetGame.Stamp);   // the pets wait in the save as they are while its clock goes on
                }
                return;
            }
            if (!_wasOn)
            {
                _wasOn = true;
                LookHome();
            }
            if (_app == null && !_gaveUp)
            {
                Install();
            }
            PetPlace.Up();
            HomeSeen();
            Hours();
            ShowLook();
            PlayerController player = PlayerHelper.PlayerController;
            if (player != null)
            {
                _hands.Bind(player);
                _hands.Tick(Time.time);
            }
            WalkLook();   // (first: a walk that ends at the door leaves the dog to the home's own look below)
            HomeLook();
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
            int day = PetGame.Day, stamp = PetGame.Stamp;
            _s.LastDay = _s.LastDay > 0 ? _s.LastDay : day;
            _s.LastStamp = _s.LastStamp > 0 ? _s.LastStamp : stamp;
            if (stamp - _s.LastStamp > PetRules.AwayHours)
            {
                PetRules.Wait(_s, day, stamp);   // played without the pets since its line was written: none of that time was theirs
            }
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                if (Ageless || _s.Pets[i].Ageless)
                {
                    PetRules.Keep(_s.Pets[i], day, 0, PetGame.DaysPerYear);   // (one kept by an older version, whose years ran on, is told before its age may take it)
                }
            }
            _home = default;
            _homeKnown = false;
            _insideReg = null;
            LookHome();
            _beforeTests = null;
            LoadTests(save);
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
            WalkSaved();
            save.modData[PetStore.Key] = PetStore.Write(_s);
            SaveTests(save);
        }

        /// <summary>The feature's data is reset (Meta/SaveTools): the pets are forgotten. Nothing is given back: a reset is the player's own.</summary>
        public void Forget()
        {
            DaySpread.Shared.Drop(this);
            EndWalk(false, "its data was reset");
            HomeDown("its data was reset");
            CounterDown("its data was reset");
            _s = new PetSave { Seed = new System.Random().Next(1, int.MaxValue), LastDay = PetGame.Day, LastStamp = PetGame.Stamp };
            _beforeTests = null;
            Save?.modData?.Remove(PetStore.Key);
            Save?.modData?.Remove(TestKey);
            Touch();
        }

        /// <summary>The app off the phone (the options' clean-up); it comes back with the next look.</summary>
        public void Release()
        {
            try
            {
                RemoveApp();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        // ---- the home

        // Where the pets live, looked up again: each hour, when the player comes into another building or goes out, for a page and at a desk.
        private PetHome LookHome()
        {
            string own = _s.HomePlace;
            if (PetGame.Home(ref own, ref _home, _s.Pets.Count > 0, _walkPet != 0 && _walkOut))
            {
                _homeKnown = true;
                if (own != _s.HomePlace)
                {
                    _s.HomePlace = own;
                    if (Verbose)
                    {
                        Logger?.Info("Pets check (the pets' home): they live at " + own + " from now on: " + (_home.Valid ? "PASS" : "FAIL") + ".");
                    }
                }
            }
            return _home;
        }

        // The player has come into another building, or gone out of one: a home of theirs may be the pets' from now on.
        private void HomeSeen()
        {
            BuildingRegistration inside = PetGame.Inside();
            if (ReferenceEquals(inside, _insideReg))
            {
                return;
            }
            _insideReg = inside;
            string before = _s.HomePlace;
            LookHome();
            if (_s.HomePlace != before)
            {
                Touch();
            }
        }

        // Whether the pets have no home of the player's to live in now. Never said of a game that could not be asked.
        private bool Boarded => _homeKnown && PetRules.Boarded(_s.Pets.Count, _home.Valid, PetGame.Guest);

        // Told once when the player is left without a home for their pets, and again only after they have had one.
        private void Board(bool boarded)
        {
            if (boarded == ((_s.Told & PetRules.ToldBoard) != 0))
            {
                return;
            }
            _s.Told ^= PetRules.ToldBoard;
            if (boarded)
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_boarded");
            }
        }

        // ---- the clock

        // The hour's round: needs run down, the carers see to what they can, the day's work is queued once a day. Of a longer jump the pets live the last days, and with no home to
        // live in none of it: the rest goes by without them.
        private void Hours()
        {
            int day = PetGame.Day, stamp = PetGame.Stamp;
            if (!Mine || stamp == _s.LastStamp)
            {
                return;
            }
            LookHome();
            bool boarded = Boarded;
            Board(boarded);
            int last = _s.LastDay, dpy = PetGame.DaysPerYear;
            if (boarded || stamp < _s.LastStamp)
            {
                PetRules.Wait(_s, day, stamp);   // (a clock that went back, as in an older save: nothing runs backwards)
            }
            else if (stamp - _s.LastStamp > PetRules.LivedDays * 24)
            {
                PetRules.Wait(_s, day - PetRules.LivedDays, stamp - PetRules.LivedDays * 24);
            }
            int waited = _s.LastDay;
            for (int h = _s.LastStamp + 1; h <= stamp; h++)
            {
                for (int i = 0; i < _s.Pets.Count; i++)
                {
                    PetRules.Run(_s.Pets[i], h - 1, h);   // (an hour at a time, so that a meal in the middle of a skip counts from its own hour)
                }
                Carers(h / 24, h % 24);
            }
            _s.LastStamp = stamp;
            _s.LastDay = day;
            for (int d = Math.Max(last + 1, day - PetRules.LivedDays); d <= day; d++)
            {
                QueueDay(d, dpy, d > waited);
            }
            Touch();
        }

        // A day's round, a piece a frame: the household first, then each pet, the shop's counter last. A day the pets did not live through is the counter's only.
        private void QueueDay(int day, int dpy, bool lived)
        {
            int at = lived ? 0 : int.MaxValue;
            int phase = lived ? 0 : 1;
            DaySpread.Shared.Add(this, "Pets: the day " + day, () =>
            {
                if (!Mine)
                {
                    return true;
                }
                if (phase == 0)
                {
                    phase = 1;
                    Household(day, dpy);
                    return false;
                }
                if (phase == 1 && at < _s.Pets.Count)
                {
                    PetRecord p = _s.Pets[at];
                    if (!Pet(p, day, dpy))
                    {
                        at++;   // (a pet that died is out of the list: the same place now holds the next)
                    }
                    return false;
                }
                CounterDay(day);
                if (Verbose)
                {
                    Logger?.Info("Pets check (day " + day + "): " + (lived ? _s.Pets.Count + " pets lived the day, " : "the pets were waiting, ") + _s.Meals
                                 + " meals in the cupboard: " + (Sound() ? "PASS" : "FAIL") + ".");
                }
                Touch();
                return true;
            }, Time.frameCount);
        }

        // Every figure a pet carries is inside its bounds.
        private bool Sound()
        {
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                PetRecord p = _s.Pets[i];
                if (p.Food < 0 || p.Food > 100 || p.Fun < 0 || p.Fun > 100 || p.Coat < 0 || p.Coat > 100 || p.Mess < 0 || p.Mess > 100 || p.Health < 0 || p.Health > 100
                    || p.Bond < 0 || p.Bond > PetCatalogue.BondMax || p.Training < 0 || p.Training > PetCatalogue.TrainMax || string.IsNullOrEmpty(p.Name))
                {
                    return false;
                }
            }
            return _s.Meals >= 0 && _s.Meals <= PetCatalogue.MealsMost;
        }

        // ---- one pet's day (true: it died and went from the list)

        private bool Pet(PetRecord p, int day, int dpy)
        {
            PetDay events = PetRules.Day(p, day, dpy, _s.Seed, Ageless);
            if ((events & PetDay.Died) != 0)
            {
                Died(p, day, (events & PetDay.OfIllness) != 0 ? 1 : 0);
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
            return false;
        }

        // The pet has died: told with care, remembered, the home a little quieter.
        private void Died(PetRecord p, int day, int cause)
        {
            Gone(p, day, cause);
            string key = cause == 1 ? "reallife_pet_note_died_ill" : "reallife_pet_note_died_old";
            PetText.Say(NotificationType.Info, key, "name", p.Name, "age", PetText.Age(p, day, PetGame.DaysPerYear));
            ModState.AddModifier(PetModifiers.Grief, PetModifiers.GriefHours);
            PetBridges.Moment?.Invoke(3, p.Name);
            Logger?.Info("Pets: " + p.Name + " died (" + (cause == 1 ? "an illness" : "old age") + ") on day " + day + " at the age of " + PetText.Age(p, day, PetGame.DaysPerYear) + ".");
        }

        // A pet leaves the home for good (it died, or went to a new home): out of the list, remembered, and what hung on it is put right.
        private void Gone(PetRecord p, int day, int cause)
        {
            if (_walkPet == p.Id)
            {
                EndWalk(false, "the pet is gone");
            }
            _s.Pets.Remove(p);
            _s.Lost += cause == 2 ? 0 : 1;
            _s.Memories.Add(PetRules.Remember(p, day, cause));
            while (_s.Memories.Count > PetRules.MemoriesKept)
            {
                _s.Memories.RemoveAt(0);
            }
            if (_s.ShowPet == p.Id)
            {
                _s.ShowDay = _s.ShowPet = 0;
            }
            RemoveBody(p.Id);
            if (_s.Pets.Count == 0)
            {
                ReturnDeposit();
                if (_s.Plan != 0)
                {
                    _s.Plan = 0;
                    _s.PlanMissed = 0;
                    PetText.Say(NotificationType.Info, "reallife_pet_note_cover_ended");
                }
            }
            Touch();
        }

        // ---- the household's day: the bag on its way, the policy's month, the pets' company, the children, the home's remarks, the show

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
            Premium(day);
            Landlord(_home, day);
            int atHome = AtHome(_home);
            bool happy = false;
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                PetRecord p = _s.Pets[i];
                PetRules.Company(p, atHome);
                happy |= PetRules.Mood(p) >= PetCatalogue.MoodFine && p.Bond >= PetCatalogue.BondSteps[1];
            }
            if (happy)
            {
                ModState.AddModifier(PetModifiers.Company, PetModifiers.CompanyHours);
            }
            int remark = PetRules.Remark(_s, day);
            if (remark != 0)
            {
                _s.RemarkDay = day;
                Remark(remark, atHome);
            }
            if (_s.Meals <= 3 && _s.Due == 0)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_note_low_food");
            }
            if (_s.ShowDay == day && _s.Find(_s.ShowPet) != null)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_note_show_today", "name", _s.Find(_s.ShowPet).Name, "from", PetText.Hour(PetCatalogue.ShowFrom),
                    "until", PetText.Hour(PetCatalogue.ShowHour));
            }
        }

        // Who of the household lives at a home (PetRules' bits); nobody at none.
        private static int AtHome(PetHome home) => home.Valid && PetBridges.AtHome != null ? PetBridges.AtHome(home.Street, home.Number) : 0;

        // A rented home's landlord, for a player who moved with their animals: the deposit asked where none is held and given back in a home of their own, and a month's
        // fee for an animal the home does not allow.
        private void Landlord(PetHome home, int day)
        {
            if (!home.Valid)
            {
                return;
            }
            if (home.Owned)
            {
                ReturnDeposit();
                return;
            }
            int rent = PetGame.AtStart(home.RentPerDay);
            if (_s.Deposit == 0)
            {
                int deposit = PetRules.Deposit(rent);
                if (deposit > 0 && PetGame.Pay(deposit, PetGame.DepositKey))
                {
                    _s.Deposit = deposit;
                    PetText.Say(NotificationType.Info, "reallife_pet_note_deposit", "amount", PetText.Money(deposit));
                }
            }
            if (day - _s.LandlordDay < PetGame.MonthDays)
            {
                return;
            }
            int landlord = PetRules.Landlord(_s.Seed, home.Street, home.Number, false);
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                PetRecord p = _s.Pets[i];
                int fee = PetRules.LandlordFee(landlord, p.Species, rent);
                if (fee > 0 && PetGame.Pay(fee, PetGame.LandlordKey))
                {
                    _s.LandlordDay = day;
                    PetText.Say(NotificationType.Warning, "reallife_pet_note_landlord", "name", p.Name, "amount", PetText.Money(fee));
                    return;
                }
            }
        }

        // The partner, the roommate or a neighbour has a word about the mess or the noise.
        private void Remark(int what, int atHome)
        {
            string who = (atHome & PetRules.HelpPartner) != 0 ? PetBridges.PartnerName?.Invoke() : (atHome & PetRules.HelpMate) != 0 ? PetBridges.MateName?.Invoke() : null;
            string key = what == 1 ? (string.IsNullOrEmpty(who) ? "reallife_pet_remark_mess_neighbour" : "reallife_pet_remark_mess")
                : (string.IsNullOrEmpty(who) ? "reallife_pet_remark_noise_neighbour" : "reallife_pet_remark_noise");
            PetText.Say(NotificationType.Info, key, "name", who ?? string.Empty);
        }

        // ---- what the people of the home do: the partner, the staff, a roommate or a child feed a hungry pet, and one of the grown ones walks a dog

        private void Carers(int day, int hour)
        {
            if (hour != PetCatalogue.CarerFeedHour && hour != PetCatalogue.CarerWalkHour)
            {
                return;
            }
            int atHome = AtHome(_home);
            int who = PetRules.Helper(atHome, _s.Helpers);
            if (who == 0)
            {
                return;
            }
            int stamp = day * 24 + hour;
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                PetRecord p = _s.Pets[i];
                if (p.Id == _walkPet)
                {
                    continue;   // out with the player
                }
                if (hour == PetCatalogue.CarerFeedHour && p.Food < 60)
                {
                    bool meal = TakeMeal() || PetGame.Pay(PetCatalogue.CarerFoodCost, PetGame.FoodKey);   // an empty cupboard: they buy a meal on the way, with the player's money
                    PetRules.Do(p, PetAct.Feed, day, stamp, meal, who);
                }
                else if (hour == PetCatalogue.CarerWalkHour && who != 4 && PetRules.Walkable(p.Def) && p.Fun < PetCatalogue.CarerWalkFunBelow && p.Ill == 0 && p.Food > 25
                         && day != p.LastWalk)
                {
                    PetRules.Walked(p, PetCatalogue.WalkMetres, day, 0, who);
                }
                if (p.Mess >= PetCatalogue.MessSick - 20 && (atHome & _s.Helpers & PetRules.HelpStaff) != 0)
                {
                    p.Mess = 0;   // the household's staff see to the mess
                }
            }
        }

        // A meal from the cupboard; false (nothing taken) when it is empty.
        private bool TakeMeal()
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
                PetGame.Receive(back, PetGame.DepositBackKey);
                PetText.Say(NotificationType.Info, "reallife_pet_note_deposit_back", "amount", PetText.Money(back));
            }
        }

        // ---- the policy

        /// <summary>A month's premium for the pets the home holds now under a plan, at the start's prices.</summary>
        internal int PremiumOf(int plan)
        {
            int old = 0;
            int day = PetGame.Day;
            for (int i = 0; _s != null && i < _s.Pets.Count; i++)
            {
                old += PetRules.Senior(_s.Pets[i], day) ? 1 : 0;
            }
            return _s != null ? PetRules.Premium(plan, Math.Max(1, _s.Pets.Count), Math.Min(old, Math.Max(1, _s.Pets.Count))) : 0;
        }

        private void Premium(int day)
        {
            if (_s.Plan == 0 || day < _s.PlanDue)
            {
                return;
            }
            if (PetGame.Pay(PremiumOf(_s.Plan), PetGame.PremiumKey))
            {
                _s.PlanDue = Math.Max(day, _s.PlanDue) + PetGame.MonthDays;
                _s.PlanMissed = 0;
                return;
            }
            _s.PlanMissed++;
            if (_s.PlanMissed >= PetCatalogue.PlanLapseMisses)
            {
                _s.Plan = 0;
                _s.PlanMissed = 0;
                PetText.Say(NotificationType.Warning, "reallife_pet_note_cover_lapsed");
            }
            else
            {
                _s.PlanDue = day + 1;
                PetText.Say(NotificationType.Warning, "reallife_pet_note_cover_missed");
            }
        }

        /// <summary>Takes a plan (1 basic, 2 full) or changes to it: the first month is paid now, and the waiting days begin again. 0 cancels. False with no pet or no money.</summary>
        public bool TakePlan(int plan)
        {
            if (!Running || PetGame.Guest)
            {
                return false;
            }
            int day = PetGame.Day;
            if (plan <= 0)
            {
                if (_s.Plan == 0)
                {
                    return false;
                }
                _s.Plan = 0;
                _s.PlanMissed = 0;
                PetText.Say(NotificationType.Info, "reallife_pet_note_cover_cancelled");
                Touch();
                return true;
            }
            plan = Math.Min(PetCatalogue.PlanFull, plan);
            if (_s.Pets.Count == 0 || plan == _s.Plan)
            {
                return false;
            }
            int premium = PremiumOf(plan);
            if (!PetGame.Pay(premium, PetGame.PremiumKey))
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_no_money", "amount", PetText.Money(premium));
                return false;
            }
            _s.Plan = plan;
            _s.PlanSince = day;
            _s.PlanDue = day + PetGame.MonthDays;
            _s.PlanMissed = 0;
            PetText.Say(NotificationType.Info, "reallife_pet_note_cover_taken", "plan", PetText.PlanName(plan), "amount", PetText.Money(premium),
                "days", PetText.Whole(PetCatalogue.PlanWait));
            if (Verbose)
            {
                Logger?.Info("Pets check (cover): the " + (plan == PetCatalogue.PlanFull ? "full" : "basic") + " plan taken for " + _s.Pets.Count + " pets, "
                             + Prices.At(premium) + " a month, pays from day " + (day + PetCatalogue.PlanWait) + ": PASS.");
            }
            Touch();
            return true;
        }

        // ---- the app's other buttons

        /// <summary>This pet never grows old, or does again: the player's own choice on its page.</summary>
        public void SetAgeless(int petId, bool on)
        {
            PetRecord p = Running ? _s.Find(petId) : null;
            if (p != null && p.Ageless != on)
            {
                p.Ageless = on;
                Touch();
            }
        }

        /// <summary>Who of the home may feed and walk the pets: one of PetRules' bits on or off.</summary>
        public void SetHelper(int bit, bool on)
        {
            if (!Running)
            {
                return;
            }
            int helpers = on ? _s.Helpers | bit : _s.Helpers & ~bit;
            if (helpers != _s.Helpers)
            {
                _s.Helpers = helpers & PetRules.HelpAll;
                Touch();
            }
        }

        /// <summary>A bag of food ordered to the door: paid now with the delivery, in the cupboard tomorrow. False with one already on its way, a full cupboard or no money.</summary>
        public bool OrderBag()
        {
            if (!Running || _s.Due > 0 || _s.Meals + PetCatalogue.MealsPerBag > PetCatalogue.MealsMost)
            {
                return false;
            }
            int price = PetCatalogue.BagPrice + PetCatalogue.BagDeliveryFee;
            if (!PetGame.Pay(price, PetGame.FoodKey))
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_no_money", "amount", PetText.Money(price));
                return false;
            }
            _s.Due = PetCatalogue.MealsPerBag;
            _s.DueDay = PetGame.Day + 1;
            PetText.Say(NotificationType.Info, "reallife_pet_note_bag_ordered", "amount", PetText.Money(price));
            Touch();
            return true;
        }

        /// <summary>A new name for a pet, typed in the game's own box.</summary>
        public void Rename(int petId)
        {
            PetRecord p = Running ? _s.Find(petId) : null;
            if (p == null)
            {
                return;
            }
            TextBox.Ask("reallife_pet_name_placeholder", "common_confirm", text => UiClone.Safe(() =>
            {
                string name = PetRules.Clean(text);
                PetRecord still = Running ? _s.Find(petId) : null;
                if (still != null && !string.IsNullOrEmpty(name))
                {
                    still.Name = name;
                    Touch();
                }
            }), null, p.Name, false, PetRules.NameMost);
        }

        /// <summary>The pet goes to a new home through the shelter, after the game's own question: it is not coming back.</summary>
        public void Rehome(int petId)
        {
            PetRecord p = Running ? _s.Find(petId) : null;
            if (p == null)
            {
                return;
            }
            string name = p.Name;
            GameConfirm.Show("reallife_pet_rehome_title".Localize(new { name }), "reallife_pet_rehome_body".Localize(new { name }), () => UiClone.Safe(() =>
            {
                PetRecord still = Running ? _s.Find(petId) : null;
                if (still == null)
                {
                    return;
                }
                Gone(still, PetGame.Day, 2);
                PetText.Say(NotificationType.Info, "reallife_pet_note_rehomed", "name", still.Name);
                Logger?.Info("Pets: " + still.Name + " went to a new home through the shelter.");
            }), null, "reallife_pet_rehome_yes", "reallife_pet_rehome_no", false, true);
        }
    }
}

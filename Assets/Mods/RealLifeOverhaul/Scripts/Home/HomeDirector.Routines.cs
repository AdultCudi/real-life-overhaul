using System.Collections.Generic;
using Extensions;
using Helpers;
using Parking.UndergroundParking;
using PlayerActivity;
using UI;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>The director's part that starts a routine: the refusals, the game's activity panel, cooking.</summary>
    public sealed partial class HomeDirector
    {
        private readonly System.Collections.Generic.List<PantryItem> _pantry = new System.Collections.Generic.List<PantryItem>(16);
        private HomeActivity _dropped;

        /// <summary>A toast and a log line for something that could not be started: one sentence per cause.</summary>
        public static void Refuse(string key, string what, string detail = null)
        {
            Logger?.Info("Home: '" + what + "' not started (" + key + (detail != null ? "; " + detail : string.Empty) + ").");
            Notifications.Show(NotificationType.Warning, key, null, 8f);
            CookingTogether.Finish(false);   // (a meal together that did not get started)
        }

        /// <summary>
        /// Says why a wish was not started. From the options page's test button it is the test's sentence; from the Wellbeing page, a click on a cooker or the doctor it is a
        /// sentence for the player, who pressed no test.
        /// </summary>
        private void Decline(bool test, string what, TestRefusal why, string detail = null)
        {
            if (test)
            {
                TestRefusals.Tell(Logger, "Home " + what, why, 0, detail);
                return;
            }
            Refuse(why == TestRefusal.Indoors ? "reallife_home_refused_indoors" : why == TestRefusal.NotLoaded ? "reallife_home_refused_not_ready" : "reallife_home_refused_option_off", what, detail);
        }

        private void Act(HomeWish wish, bool test)
        {
            string what = wish.ToString();
            var gm = InstanceBehavior<GameManager>.Instance;
            PlayerController player = gm != null ? gm.playerController : null;
            if (!HomeState.Loaded || player == null || SaveGameManager.Current == null)
            {
                Decline(test, what, TestRefusal.NotLoaded);
                return;
            }
            if (!Settings.HomeLife || _broken)
            {
                Decline(test, what, TestRefusal.FeatureOff, _broken ? "switched off after an error" : null);
                return;
            }
            if (wish == HomeWish.StopRun)
            {
                if (_run.Active)
                {
                    _run.End("reallife_home_run_ended_stopped");
                }
                return;
            }
            if (JobDirector.OnShift)
            {
                Refuse("reallife_home_refused_on_job", what);
                return;
            }
            if (PlayerHelper.IsUsingVehicle)
            {
                Refuse("reallife_home_refused_vehicle", what);
                return;
            }
            if (_run.Active)
            {
                Refuse("reallife_home_refused_running", what);
                return;
            }
            if (!Free(player))
            {
                Refuse(BusyKey(), what);
                return;
            }
            Vector3 at = player.transform.position;
            float energy = SaveGameManager.Current.Energy;
            switch (wish)
            {
                case HomeWish.Cook:
                case HomeWish.CookFirst:
                {
                    if (!Settings.HomeRoutines)
                    {
                        Decline(test, what, TestRefusal.FeatureOff);
                        return;
                    }
                    if (!HomeTidy.AtHome())
                    {
                        Refuse("reallife_home_refused_not_home", what);
                        return;
                    }
                    HomePlace.Scan(true);
                    if (wish == HomeWish.Cook)
                    {
                        // The list says for itself what is missing: no fridge, nothing in it, no cooker.
                        string found = HomeCookList.Open(this);
                        if (found != null)
                        {
                            Logger?.Info("Home: cooking list opened: " + found);
                            return;
                        }
                        // The game's window could not be copied: the first dish the fridges allow is cooked.
                    }
                    HomePlace.ReadPantry(_pantry);
                    bool cooker = HomePlace.Cookers.Count > 0;
                    CookPlan first = cooker ? Cooking.Reheat(HomeState.Leftovers, HomeState.LeftoverDish, HomeState.LeftoverFill) : null;
                    for (int d = 0; first == null && d < HomeBalance.Dishes.Length; d++)
                    {
                        if (cooker || !HomeBalance.Dishes[d].Cooker)
                        {
                            first = Cooking.Plan(HomeBalance.Dishes[d], 0, _pantry);
                        }
                    }
                    if (first == null)
                    {
                        Refuse("reallife_home_refused_no_food", what, HomePlace.Fridges.Count + " fridge(s), " + HomePlace.Cookers.Count + " cooker(s)");
                        return;
                    }
                    Cook(first);
                    return;
                }
                case HomeWish.Coffee:
                {
                    if (!Settings.HomeRoutines && !Settings.HomeWorkBreaks)
                    {
                        Decline(test, what, TestRefusal.FeatureOff);
                        return;
                    }
                    bool inHome = HomeTidy.AtHome();
                    bool atHome = inHome && Settings.HomeRoutines;
                    bool atWork = !inHome && Settings.HomeWorkBreaks && WorkBreaks.AtWork();
                    if (!atHome && !atWork)
                    {
                        Refuse(Settings.HomeWorkBreaks ? "reallife_work_refused_not_here" : "reallife_home_refused_not_home", what);
                        return;
                    }
                    if (atWork && WorkBreaks.Left(BreakKind.Coffee) > 0)
                    {
                        Refuse("reallife_work_refused_wait", what, WorkBreaks.Left(BreakKind.Coffee) + " game minutes left");
                        return;
                    }
                    HomePlace.Scan(true);
                    List<ItemController> machines = atWork ? HomePlace.OfficeCoffeeMachines : HomePlace.CoffeeMachines;
                    ItemController item = _clicked != null && machines.Contains(_clicked) ? _clicked : HomePlace.Nearest(machines, at, 200f);
                    if (item == null)
                    {
                        Refuse(atWork ? "reallife_work_refused_no_coffee_machine" : "reallife_home_refused_no_coffee_machine", what);
                        return;
                    }
                    Show(new CoffeeActivity(this, item, atWork));
                    return;
                }
                case HomeWish.Water:
                {
                    if (!Settings.HomeWorkBreaks)
                    {
                        Decline(test, what, TestRefusal.FeatureOff);
                        return;
                    }
                    if (HomeTidy.AtHome() || !WorkBreaks.AtWork())
                    {
                        Refuse("reallife_work_refused_not_here", what);
                        return;
                    }
                    if (WorkBreaks.Left(BreakKind.Water) > 0)
                    {
                        Refuse("reallife_work_refused_wait", what, WorkBreaks.Left(BreakKind.Water) + " game minutes left");
                        return;
                    }
                    HomePlace.Scan(true);
                    ItemController cooler = _clicked != null && HomePlace.WaterCoolers.Contains(_clicked) ? _clicked : HomePlace.Nearest(HomePlace.WaterCoolers, at, 200f);
                    if (cooler == null)
                    {
                        Refuse("reallife_work_refused_no_water_cooler", what);
                        return;
                    }
                    Show(new WaterActivity(this, cooler));
                    return;
                }
                case HomeWish.Tidy:
                    if (!Settings.HomeRoutines)
                    {
                        Decline(test, what, TestRefusal.FeatureOff);
                    }
                    else if (!HomeTidy.AtHome())
                    {
                        Refuse("reallife_home_refused_not_home", what);
                    }
                    else if (HomeTidy.Read() >= 97f)
                    {
                        Refuse("reallife_home_refused_spotless", what);
                    }
                    else
                    {
                        Show(new TidyActivity(this));
                    }
                    return;
                case HomeWish.Stretch:
                case HomeWish.PushUps:
                case HomeWish.SitUps:
                    if (!Settings.HomeRoutines)
                    {
                        Decline(test, what, TestRefusal.FeatureOff);
                    }
                    else if (BuildingManager.IsInsideBuilding && !GoingPublic.Mine(InstanceBehavior<BuildingManager>.Instance.buildingRegistration))
                    {
                        Refuse("reallife_home_refused_not_here", what);
                    }
                    else if (wish != HomeWish.Stretch && HomeHealth.TooIllToTrain)
                    {
                        Refuse("reallife_home_refused_ill", what, HomeState.Ill.ToString());
                    }
                    else if (energy < 15f)
                    {
                        Refuse("reallife_home_refused_tired", what, "energy " + (int)energy);
                    }
                    else if (!CanPerform(player, wish))
                    {
                        Refuse("reallife_home_refused_no_animation", what);   // never a routine with nothing to see
                    }
                    else
                    {
                        Show(new ExerciseActivity(this, wish == HomeWish.PushUps ? FloorExercise.PushUps : wish == HomeWish.SitUps ? FloorExercise.SitUps : FloorExercise.Stretch));
                    }
                    return;
                case HomeWish.Run:
                    if (!Settings.HomeJog)
                    {
                        Decline(test, what, TestRefusal.FeatureOff);
                    }
                    else if (BuildingManager.IsInsideBuilding || UndergroundParkingManager.IsInsideParking)
                    {
                        Decline(test, what, TestRefusal.Indoors);
                    }
                    else if (HomeHealth.TooIllToTrain)
                    {
                        Refuse("reallife_home_refused_ill", what, HomeState.Ill.ToString());
                    }
                    else if (energy < 25f)
                    {
                        Refuse("reallife_home_refused_tired", what, "energy " + (int)energy);
                    }
                    else if (!_run.Begin(player, transform, out string refusal))
                    {
                        Refuse(refusal, what);
                    }
                    else
                    {
                        _nextRunTick = Time.time + 0.25f;
                    }
                    return;
                case HomeWish.Doctor:
                    if (!Settings.HomeIllness)
                    {
                        Decline(test, what, TestRefusal.FeatureOff);
                    }
                    else if (test)
                    {
                        DoctorVisit.Free = true;
                        DoctorVisit.Open();
                    }
                    else if (!HomePlace.InHospital())
                    {
                        Refuse("reallife_home_refused_not_hospital", what);
                    }
                    else if (SaveGameManager.Current.Money < HomeBalance.ConsultationFee)
                    {
                        Refuse("reallife_doctor_no_money_toast", what);
                    }
                    else
                    {
                        DoctorVisit.Free = false;
                        WaitOrPay(new WaitingRoomActivity(this));
                    }
                    return;
            }
        }

        // The doctor's desk: the wait is built first (its constructor is the one place Health is asked about an appointment, so it is asked once), then Wealth may put the way past
        // it to the player, for a fee, in the game's own question box. With no offer (the option off, an appointment kept, a strict desk, too little money) the waiting room opens
        // as it always did. Pay and go in now opens the doctor's conversation once the box has closed; Wait my turn, or closing the box, opens the waiting room.
        private void WaitOrPay(WaitingRoomActivity wait)
        {
            int price = DoctorFast.Offer != null ? DoctorFast.Offer(wait.Minutes, HomeBalance.ConsultationFee) : 0;
            if (price <= 0 || DoctorFast.Pay == null)
            {
                Show(wait);
                return;
            }
            var header = new Localizor.LanguageChangeEvent.LanguageChangeEventDataHolder { Key = "reallife_wealth_fast_header" };
            var body = Localizor.LanguageChangeEvent.LanguageChangeEventDataHolder.Create("reallife_wealth_fast_body",
                new { minutes = wait.Minutes, price = JobText.Money(price) });
            bool asked = GameConfirm.TryShow(header, body, () =>
            {
                // The question box leaves the clock running: the wallet is asked again for the price and the fee together, and the way in must be free (one Later at a time).
                if (_later == null && DoctorFast.Pay(price, HomeBalance.ConsultationFee))
                {
                    Later(DoctorVisit.Open, 3);
                }
                else
                {
                    Show(wait);   // the wallet could not hold it by now: the wait is as it was
                }
            }, () => Show(wait), "reallife_wealth_fast_yes", "reallife_wealth_fast_no", false, false);
            if (!asked)
            {
                Show(wait);   // no question box on this game: the waiting room, as ever
            }
        }

        private bool CanPerform(PlayerController player, HomeWish wish)
        {
            Body.Bind(player);
            Animator animator = player.Character != null ? player.Character.animator : null;
            switch (wish)
            {
                case HomeWish.PushUps: return ClipLibrary.Has("pushup") || Body.Knows(BigAmbitions.Characters.PermanentAnimationType.PushUpIdle);
                case HomeWish.SitUps: return ClipLibrary.Has("situp") || Body.Knows(BigAmbitions.Characters.PermanentAnimationType.Crunches);
                default: return ClipLibrary.Has("stretch") || ClipLibrary.Has("tai_chi") || (animator != null && animator.HasParameter("StretchArms"));
            }
        }

        // Puts a routine on the game's own activity panel. The game may still say no (no energy for an exercise): then nothing is on.
        private void Show(HomeActivity activity, bool startForThePlayer = false)
        {
            bool panelBusy = PlayerActivityUI.IsPanelOpen;   // the game's Show then does nothing and says nothing
            PlayerActivityUI.Show(activity);
            var uis = InstanceBehavior<UIs>.Instance;
            _activity = uis != null && ReferenceEquals(uis.playerActivityUI.GetCurrentActivity, activity) ? activity : null;
            Logger?.Info("Home: " + activity.GetType().Name + (_activity == null ? " was turned down by the game."
                : startForThePlayer ? " on the game's panel; it starts by itself." : " offered."));
            if (_activity == null)
            {
                activity.Abandoned();
                if (panelBusy)
                {
                    Refuse("reallife_home_refused_busy_activity", activity.GetType().Name, "the game's activity panel was open");
                }
                return;   // otherwise the game has said why itself (no energy, in a vehicle)
            }
            if (startForThePlayer)
            {
                // Two frames on: the game's panel must have seen the routine waiting once before it sees it under
                // way, or it neither hides itself nor lets the clock run (it compares with the state it saw last).
                _starting = activity;
                Later(StartChosen, 2);
            }
        }

        private void StartChosen()
        {
            HomeActivity activity = _starting;
            _starting = null;
            var uis = InstanceBehavior<UIs>.Instance;
            if (activity != null && uis != null && ReferenceEquals(uis.playerActivityUI.GetCurrentActivity, activity))
            {
                activity.StartNow();
                activity.CallOff();   // it could not start after all and has said why: its panel is not left standing
            }
        }

        /// <summary>A routine the game's panel dropped as it set off is shown again and started for the player, who has said yes once.</summary>
        public void Again(HomeActivity activity)
        {
            _dropped = activity;
            Later(ShowAgain, 1);
        }

        private void ShowAgain()
        {
            HomeActivity activity = _dropped;
            _dropped = null;
            if (activity != null)
            {
                activity.ChangeState(PlayerActivityState.NotStarted);
                Show(activity, true);
            }
        }

        /// <summary>A dish chosen on the cooking list: it starts once the player is free, within 20 seconds, or they are told why not.</summary>
        public void Cook(CookPlan plan)
        {
            if (plan == null || _broken)
            {
                return;
            }
            _plan = plan;
            _planUntil = Time.unscaledTime + 20f;
        }

        // Per frame only while a dish is waiting to be started.
        private void TryCook(float now)
        {
            var gm = InstanceBehavior<GameManager>.Instance;
            PlayerController player = gm != null ? gm.playerController : null;
            string what = _plan.NameKey;
            if (player == null || !Settings.HomeLife || !Settings.HomeRoutines)
            {
                _plan = null;
                CookingTogether.Finish(false);   // (a meal together that will not be started)
                return;
            }
            if (!Free(player) || _run.Active || _later != null)
            {
                if (now > _planUntil)
                {
                    _plan = null;
                    Refuse(_run.Active ? "reallife_home_refused_running" : BusyKey(), what, "waited 20 s");
                }
                return;
            }
            CookPlan plan = _plan;
            _plan = null;
            if (!HomeTidy.AtHome())
            {
                Refuse("reallife_home_refused_not_home", what);
                return;
            }
            HomePlace.Scan(true);
            Vector3 at = player.transform.position;
            ItemController where = HomePlace.Nearest(HomePlace.Cookers, at, 200f);
            if (!plan.Cooker)
            {
                where = HomePlace.NearestFridge(at, 200f) ?? where;   // put together at the fridge
            }
            if (where == null)
            {
                Refuse(plan.Cooker ? "reallife_home_refused_no_cooker" : "reallife_home_refused_no_fridge", what);
                return;
            }
            Show(new CookActivity(this, where, plan), true);
        }
    }
}

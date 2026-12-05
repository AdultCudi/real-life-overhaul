using BigAmbitions.Characters;
using Helpers;
using UI.Elements;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A cup from a coffee machine in the player's home, or in a business of their own or the building of their job (<see cref="WorkBreakRules"/>): a
    /// little energy (inside the game's own daily limit for food and drink), a little calm, three a day, and at work a wait before the next.
    /// </summary>
    public sealed class CoffeeActivity : HomeActivity
    {
        private readonly ItemController _machine;
        private readonly bool _atWork;

        public CoffeeActivity(HomeDirector host, ItemController machine, bool atWork = false) : base(host)
        {
            _machine = machine;
            _atWork = atWork;
            Total = WorkBreakRules.CoffeeMinutes;
        }

        public override Doing Kind => Doing.HomeRoutine;
        protected override string Title => "reallife_home_coffee_title";
        protected override string StartKey => "reallife_home_coffee_start";
        protected override EntityController Furniture => _machine;

        protected override LabelInfo[] Labels()
        {
            return new[] { Line("reallife_home_coffee_info", new { cups = HomeState.CoffeesToday, most = HomeBalance.CoffeesADay }) };
        }

        protected override void Begin(PlayerController player)
        {
            Gesture(player, AnimationType.UsingProducer);
        }

        protected override void End(PlayerController player, bool completed, int minutes)
        {
            if (!completed)
            {
                return;
            }
            HomeState.CoffeesToday++;
            if (_atWork)
            {
                WorkBreaks.Took(BreakKind.Coffee);
            }
            Gesture(player, AnimationType.ConsumeDrink);
            if (HomeState.CoffeesToday > HomeBalance.CoffeesADay)
            {
                HomeState.Stress = HomeState.Clamp(HomeState.Stress + 4f, 0f, 100f);
                Toast(NotificationType.Warning, "reallife_home_coffee_too_many");
                return;
            }
            GameInstance save = SaveGameManager.Current;
            float room = EnergyHelper.MaxDailyEnergyGeneratedFromConsumables - save.EnergyGeneratedFromConsumables;
            float energy = WorkBreakRules.Given(BreakKind.Coffee, room);
            if (energy > 0f)
            {
                save.EnergyGeneratedFromConsumables += energy;
                EnergyHelper.GenerateEnergy(energy);
            }
            HomeState.Stress = HomeState.Clamp(HomeState.Stress - 3f, 0f, 100f);
            Toast(NotificationType.Success, energy > 0f ? "reallife_home_coffee_done" : "reallife_home_coffee_no_kick");
        }
    }
}

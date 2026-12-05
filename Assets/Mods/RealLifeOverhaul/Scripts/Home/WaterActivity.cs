using BigAmbitions.Characters;
using Helpers;
using UI.Elements;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A glass from a water cooler in a business of the player's own or the building of their job: a very little energy (inside the game's own
    /// daily limit for food and drink), a few minutes, with a wait before the next.
    /// </summary>
    public sealed class WaterActivity : HomeActivity
    {
        private readonly ItemController _cooler;

        public WaterActivity(HomeDirector host, ItemController cooler) : base(host)
        {
            _cooler = cooler;
            Total = WorkBreakRules.WaterMinutes;
        }

        public override Doing Kind => Doing.HomeRoutine;
        protected override string Title => "reallife_work_water_title";
        protected override string StartKey => "reallife_work_water_start";
        protected override EntityController Furniture => _cooler;

        protected override LabelInfo[] Labels()
        {
            return new[] { Line("reallife_work_water_info") };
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
            WorkBreaks.Took(BreakKind.Water);
            Gesture(player, AnimationType.ConsumeDrink);
            GameInstance save = SaveGameManager.Current;
            float energy = WorkBreakRules.Given(BreakKind.Water, EnergyHelper.MaxDailyEnergyGeneratedFromConsumables - save.EnergyGeneratedFromConsumables);
            if (energy > 0f)
            {
                save.EnergyGeneratedFromConsumables += energy;
                EnergyHelper.GenerateEnergy(energy);
            }
            Toast(NotificationType.Success, energy > 0f ? "reallife_work_water_done" : "reallife_work_water_no_kick");
        }
    }
}

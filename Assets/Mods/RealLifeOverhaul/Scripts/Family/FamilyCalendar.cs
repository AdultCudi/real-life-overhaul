namespace RealLifeOverhaul.Family
{
    /// <summary>By the in-game hour and day: "at six" means "at six or later, if not done today", so a skipped hour loses nothing.</summary>
    internal static class FamilyCalendar
    {
        private const int DayFrom = 9, DayTo = 21;   // the hours in which the partner texts about the player's fortune

        public static void Daily(int day, int elapsed)
        {
            FamilySave s = FamilyState.S;
            FamilyState.RollMonth(day);
            Partner.Resync();
            HomeLife.Daily(day);
            Children.Daily(day, elapsed);
            Outings.Daily(day);
            Relatives.Daily(day);
            HardTimes.Daily(day);
            FamilyState.RecordIncome();
            PartnerWealth.Daily(day);
            PartnerWish.Daily(day);
            PartnerExpect.Daily(day);
            bool warm = s.Harmony >= 40f;
            FamilyModifiers.Keep(FamilyModifiers.Married, FamilyState.Bond == Bond.Married && warm);
            FamilyModifiers.Keep(FamilyModifiers.Engaged, FamilyState.Bond == Bond.Engaged && warm);
        }

        public static void Hourly(int day, int hour)
        {
            bool held = FamilyBridges.Law != null && FamilyBridges.Law.InCustody;
            FamilyText.SendHeld();
            HomeLife.Contribution(day, hour);
            PartnerCar.Hourly();
            Children.Hourly(day, hour);
            if (held)
            {
                return;   // family life waits while the player is locked up
            }
            Chores.Hourly(day, hour);
            if (hour >= DayFrom && hour < DayTo)
            {
                PartnerVoice.Hourly(day);   // the partner's words about the player's fortune, in the day only
                PartnerWork.Hourly(day);
                PartnerGlad.Hourly(day);
                PartnerWealth.Hourly(day);
                PartnerWish.Hourly(day);
                PartnerExpect.Hourly(day);
            }
            HomeLife.Support(day, hour);
            WeddingPlanner.Eve(day, hour);
            HardTimesWatch.Hourly(day, hour);
        }
    }
}

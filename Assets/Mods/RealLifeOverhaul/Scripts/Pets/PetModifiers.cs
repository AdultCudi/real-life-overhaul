using RealLifeOverhaul.Family;

namespace RealLifeOverhaul.Pets
{
    /// <summary>The moods a pet brings, kept with the family's in the game's registry of happiness modifiers (Family/FamilyModifiers).</summary>
    public static class PetModifiers
    {
        public const string Company = FamilyModifiers.PetCompany;
        public const string Walk = FamilyModifiers.PetWalk;
        public const string Grief = FamilyModifiers.PetGrief;
        public const int CompanyHours = 36, WalkHours = 12, GriefHours = 96;
    }
}

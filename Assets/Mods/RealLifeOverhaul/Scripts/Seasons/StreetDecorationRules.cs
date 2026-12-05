namespace RealLifeOverhaul.Seasons
{
    /// <summary>What to do about the game's Christmas street decorations (game-free, checked by EconomyCheck).</summary>
    public enum DecorationStep
    {
        Nothing,
        Unload,
        Load
    }

    /// <summary>
    /// The game puts its Christmas decorations in the streets by loading one extra scene of its own (GameScenes.ChristmasStreetDecorations)
    /// on top of the city, while its own seasonal decorations option is on and the date is in the Christmas season. The mod's
    /// option takes that one scene out and puts it back; the decorations inside a business a player placed are items, never in this
    /// scene, and are not touched.
    /// </summary>
    public static class StreetDecorationRules
    {
        /// <summary>The name of the scene, as the game's GameScenes and its Christmas season name it.</summary>
        public const string SceneName = "ChristmasStreetDecorations";

        /// <summary>
        /// <paramref name="optionOn"/> is the mod's option, <paramref name="gameOn"/> the game's own seasonal decorations option,
        /// <paramref name="christmas"/> the game's current season is its Christmas one with a scene of its own, <paramref name="there"/>
        /// the scene is loaded. The scene is brought back only where the game itself would have had it.
        /// </summary>
        public static DecorationStep Decide(bool optionOn, bool gameOn, bool christmas, bool there)
        {
            if (!christmas)
            {
                return DecorationStep.Nothing;
            }
            if (!optionOn)
            {
                return there ? DecorationStep.Unload : DecorationStep.Nothing;
            }
            return gameOn && !there ? DecorationStep.Load : DecorationStep.Nothing;
        }
    }
}

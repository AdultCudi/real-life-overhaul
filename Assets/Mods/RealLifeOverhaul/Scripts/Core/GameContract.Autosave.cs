namespace RealLifeOverhaul
{
    /// <summary>
    /// The game contract's lines for the autosave (Core/SaveMarks): the game's "something changed since the last save" mark, which
    /// the mod's windows set when the player does something in them, and the flag that holds the autosave back while an
    /// activity or a placement runs. Each part and its members in this file alone; the fields are made in their own order and
    /// lean on nothing in another part file.
    /// </summary>
    public static partial class GameContract
    {
        public static readonly GamePart AutosaveMarks = ContractBook.Part("autosave_marks", null, "the game's autosave told of what the player does in the mod's windows");

        // The mark the game's autosave looks for (SaveGameManager.HasChangesSinceLastSave): without it only the game's own events and a step of a metre mark one.
        public static readonly GameMember MarkChange = Optional(StaticMethod(AutosaveMarks, Game, "SaveGameManager", "MarkChange", "Boolean"));

        // The flag an activity or a placement sets while it runs, and the way the game clears it (which also plays a midnight save kept waiting).
        public static readonly GameMember AutosaveHeld = Optional(StaticField(AutosaveMarks, Game, "GameManager", "preventAutoSave", "Boolean"));
        public static readonly GameMember AutosaveRelease = Optional(StaticMethod(AutosaveMarks, Game, "GameManager", "SetPreventAutoSave", "Void", "Boolean"));
    }
}

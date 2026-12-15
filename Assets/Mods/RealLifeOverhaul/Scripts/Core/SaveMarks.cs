using System;
using PlayerActivity;

namespace RealLifeOverhaul
{
    /// <summary>
    /// What the mod tells the game's autosave. The game saves by itself only when something changed since the last save
    /// (SaveGameManager.HasChangesSinceLastSave: its mark, set by its own events, or the player more than a metre from where
    /// the last save was made), so a player who stands still and works in the mod's windows (the stocks, the bank, giving, the
    /// planner, the company) was not saved over until midnight. <see cref="Player"/> sets the game's mark; the places where
    /// the player's own press, switch, slider, entry or answer in a window of the mod is carried out call it, and nothing that
    /// happens by itself does (an hour's or a day's bookings never mark, so a player who does nothing is not saved over and
    /// over): the old interface in Core/GameUi (UiClone.Rewire, the box's switches and sliders, the lists' picks, the door panel,
    /// the text box, Guard.Entry's answers) and the RLO interface in Ui/UiHost.
    /// The other half is the flag that holds the autosave back (GameManager.preventAutoSave), which an activity or a placement
    /// sets and clears when it ends: a death that leaves for the main menu in the middle of one left it set for the next
    /// city, so <see cref="CityLoaded"/> clears it once a city has loaded with no activity and no placement running, and
    /// <see cref="Held"/> says whether it is set, for the pause menu's line.
    /// COST: a press sets one static bool in the game and tests one of the mod's; the load's clear is one comparison.
    /// </summary>
    public static class SaveMarks
    {
        private static bool _noMark, _noHold;   // the game lacks the mark, or the flag: said once, then nothing

        /// <summary>From Core/Guard once the contract is resolved, so nothing here is compiled against a missing member.</summary>
        public static void Known()
        {
            _noMark = GameContract.MarkChange.Missing;
            _noHold = GameContract.AutosaveHeld.Missing || GameContract.AutosaveRelease.Missing;
        }

        /// <summary>The player did something in a window of the mod: the game's autosave has something to save.</summary>
        public static void Player()
        {
            if (_noMark)
            {
                return;
            }
            try
            {
                Mark();
            }
            catch (Exception e) when (Guard.Missing(e))
            {
                _noMark = true;
                Guard.DoesWithout(e, "marking a change for the game's autosave");
            }
        }

        private static void Mark()
        {
            SaveGameManager.MarkChange();
        }

        /// <summary>True while the game holds its autosave back (an activity or a placement running); false where that cannot be read.</summary>
        public static bool Held
        {
            get
            {
                if (_noHold)
                {
                    return false;
                }
                try
                {
                    return IsHeld();
                }
                catch (Exception e) when (Guard.Missing(e))
                {
                    _noHold = true;
                    Guard.DoesWithout(e, "reading whether the game's autosave is held back");
                    return false;
                }
            }
        }

        private static bool IsHeld()
        {
            return GameManager.preventAutoSave;
        }

        /// <summary>
        /// A city has loaded: a hold left by the last one (a death in the middle of an activity, in Permadeath) is cleared, once,
        /// through the game's own call, when no activity panel is open and no placement is running to own it. Never at any other time.
        /// </summary>
        public static void CityLoaded()
        {
            try
            {
                if (Held && !Running())
                {
                    Release();
                    SaveHook.Logger?.Info("Save: the game's autosave was held back from an earlier city, with nothing running to hold it; it is on again.");
                }
            }
            catch (Exception e) when (Guard.Missing(e))
            {
                _noHold = true;
                Guard.DoesWithout(e, "clearing a hold on the game's autosave");
            }
            catch (Exception e)
            {
                SaveHook.Logger?.Error(e);
            }
        }

        // An activity's panel is open, or a piece is being placed: what the flag is for.
        private static bool Running()
        {
            return PlayerActivityUI.IsPanelOpen || BigAmbitions.PlacementSystem.PlacementSystem.IsInPlacementMode;
        }

        private static void Release()
        {
            GameManager.SetPreventAutoSave(false);
        }
    }
}

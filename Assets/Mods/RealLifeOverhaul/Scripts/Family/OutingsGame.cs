using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Helpers;
using Items.SpecialItems;
using PlayerActivity;
using UI;
using UnityEngine;

namespace RealLifeOverhaul.Family
{
    /// <summary>
    /// The one file of the days out with the children that reads the game: whether the player holds a Hamptons house (the game's own rule for the golf course:
    /// the clubhouse's exit zone asks OwnsAHamptonsHouseExitCondition, which is Building.IsHamptonsHouse, size t, rented or owned),
    /// whether a round of golf is under way and which kind, and feeding the player at a treat. Each read is in a small method of its
    /// own, called in a try, so a game without the member does without it and the rest runs. COST: the house is one pass over the save's building registrations,
    /// when the menu is asked, never per frame; the golf watch is one static and one type test a second, only while a golf day out is armed.
    /// </summary>
    internal static class OutingsGame
    {
        private static bool _noGolf, _noHouse;

        /// <summary>
        /// True while the player rents or owns a Hamptons house of their own (building size t, as OwnsAHamptonsHouseExitCondition.PlayerOwnsHamptonsHouse reads it):
        /// the game's gate to the course through the Halcyon Fairway clubhouse. It is not the private fence's flag: eight of the sixteen houses a player can hold
        /// open no fence and still open the course. False without one, and for another player's building in a Going Public session.
        /// </summary>
        public static bool HamptonsHouse()
        {
            if (_noHouse)
            {
                return false;
            }
            try
            {
                return House();
            }
            catch (Exception e) when (Guard.StandsDown(e, "the Hamptons house a golf day out needs"))
            {
                _noHouse = true;
                return false;
            }
            catch (Exception e)
            {
                FamilyDirector.Logger?.Error(e);
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool House()
        {
            GameInstance save = SaveGameManager.Current;
            List<BuildingRegistration> all = save != null ? save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg == null || !(reg.RentedByPlayer || reg.BuildingOwnedByPlayer) || !GoingPublic.Mine(reg))
                {
                    continue;
                }
                Buildings.Building building = GameRegistrations.BuildingOf(reg);
                if (building != null && building.IsHamptonsHouse())
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Whether a round of golf is under way now: 0 none, 1 the aiming minigame (the game's own static says so), 2 the timed pass the time (the player's
        /// activity is a golf one). Never throws; a game without the types reads as none.
        /// </summary>
        public static int GolfRound()
        {
            if (_noGolf)
            {
                return 0;
            }
            try
            {
                return Round();
            }
            catch (Exception e) when (Guard.StandsDown(e, "the golf round a golf day out waits for"))
            {
                _noGolf = true;
                return 0;
            }
            catch (Exception e)
            {
                FamilyDirector.Logger?.Error(e);
                return 0;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Round()
        {
            if (GolfPlatformController.PlayingInstance != null)
            {
                return 1;
            }
            var uis = InstanceBehavior<UIs>.Instance;
            return uis != null && uis.playerActivityUI != null && uis.playerActivityUI.GetCurrentActivity is GolfActivity ? 2 : 0;
        }

        /// <summary>The player has eaten: hunger up to 80 at the least, as the child's birthday party does.</summary>
        public static void Fed()
        {
            EnergyHelper.SetCurrentHunger(Mathf.Max(SaveGameManager.Current.Hunger, 80f));
        }
    }
}

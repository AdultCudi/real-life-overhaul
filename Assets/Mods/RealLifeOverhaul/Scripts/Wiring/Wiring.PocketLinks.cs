using System;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Giving;
using RealLifeOverhaul.Tech;
using UnityEngine;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// Cash on you (Economy/Pocket) with the rest of the mod:
        ///
        ///   Pocket.Floor   the investors' floor of the player's firms (Tech's firm account): the part of the wallet that is not the player's to carry
        ///                  or to take out of the account, in whole money as Giving counts it
        ///   AtmActivity.Machine   the cash machine nearest a point of the city's life, for the passers-by who stand at one
        ///   JobDirector.AtmKey    a cash machine's panel has the game's interact key: the mod's own E and F stand aside
        ///
        /// Asked when a booking is made, a page is drawn or a request is judged, never per frame; a fault is said once (<see cref="Fault"/>) and nothing held back answered.
        /// </summary>
        public static class PocketLinks
        {
            internal static void Connect()
            {
                Pocket.Floor = Held;
                AtmActivity.Machine = Machine;
                JobDirector.AtmKey = Key;
            }

            internal static void Disconnect()
            {
                Pocket.Floor = null;
                AtmActivity.Machine = null;
                JobDirector.AtmKey = null;
            }

            private static bool Key()
            {
                try
                {
                    return PocketDirector.TakesInteractKey;
                }
                catch (Exception e)
                {
                    Fault("PocketLinks.Key", e);
                    return false;
                }
            }

            private static bool Machine(Vector3 from, float within, out Vector3 front, out Vector3 outward)
            {
                front = default;
                outward = default;
                try
                {
                    PocketDirector director = PocketDirector.Instance;
                    return director != null && director.NearestFront(from, within, out front, out outward);
                }
                catch (Exception e)
                {
                    Fault("PocketLinks.Machine", e);
                    return false;
                }
            }

            private static long Held()
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? GivingRules.Reserve(tech.FloorNow) : 0L;   // cents to whole money, rounded up: the wallet never ends a cent under the floor
                }
                catch (Exception e)
                {
                    Fault("PocketLinks.Held", e);
                    return 0L;
                }
            }
        }
    }
}

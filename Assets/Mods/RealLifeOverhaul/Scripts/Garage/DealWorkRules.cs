using System;
using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>Whether work may be ordered with a car now, and why not.</summary>
    public enum DealVerdict : byte
    {
        Ok,
        Off,        // the option, or the Garage, is switched off
        Delivery,   // the dealer brings the car to a warehouse later: the work is for a car handed over at once
        Cash,       // the money does not cover the car and the work together
        NotACar     // not a car the custom shop works on
    }

    /// <summary>Where a work order is made: at the game's dealership (the showcase car), at a stand that sells the mod's own cars, or in the Car Showroom's market.</summary>
    public enum DealSource : byte
    {
        Showcase,
        Stand,
        Showroom
    }

    /// <summary>
    /// Work ordered with a car at the game's dealership, at the mod's own stands and in the Car Showroom: the rules, with no Unity or game types, linked into the offline checkers. The
    /// bill is the custom shop's own (<see cref="GarageCatalogue.Price"/> from a stock car, with the shop's palette test), the figures
    /// are the shop's own sums on the car's standard, the new car is the one id the save did not hold before the press, and the
    /// showcase's frame is compared with the shop's body table before any fitted part is drawn on it. COST: nothing per frame; a few
    /// sums on a click, one pass over the save's vehicle list while a purchase is awaited.
    /// </summary>
    public static class DealWorkRules
    {
        /// <summary>Seconds of real time that a purchase is awaited after the Buy press: the game makes the car inside the click, so this is a margin.</summary>
        public const float WaitSeconds = 4f;

        public const float EndMetres = 0.35f;     // how far the showcase's rear and front may stand from the body table's row
        public const float WidthMetres = 0.25f;   // and its half width
        public const float ScaleLow = 0.97f;      // the showcase's scale on every axis
        public const float ScaleHigh = 1.03f;
        public const float MaxTopKmh = 350f;      // as GarageTuning and CarTuning keep it

        /// <summary>A motor car of a kind the custom shop works on is offered work; a scooter, a hand truck, a boat is not.</summary>
        public static bool Offer(bool motor, CarKind kind)
        {
            return motor && kind != CarKind.Untouched;
        }

        /// <summary>What an order costs: the shop's own price of turning a stock car into this build, the shop's own test of a palette colour.</summary>
        public static int Bill(GarageBuild build, CarKind kind)
        {
            return build == null ? 0 : GarageCatalogue.Price(new GarageBuild(), build, kind, build.Paint < 0 || GarageCatalogue.InPalette(build.Paint));
        }

        /// <summary>
        /// What the work on a car is worth to the one who sells it on. A car sold at the game's item panel pays half of what the shop was paid (the shop's resale), and
        /// the Car Showroom values the work at the shop's list price, aged as the car is.
        /// </summary>
        public static int WorthAfter(DealSource source, int bill, float resale)
        {
            if (bill <= 0)
            {
                return 0;
            }
            return source == DealSource.Showroom ? bill : (int)Math.Round(bill * resale);   // as Mathf.RoundToInt does, half to the even
        }

        /// <summary>Whether the order may be made and kept: the first reason that stops it, or Ok.</summary>
        public static DealVerdict Verdict(bool optionOn, bool offered, bool delivery, long money, long carPrice, long work)
        {
            if (!optionOn)
            {
                return DealVerdict.Off;
            }
            if (!offered)
            {
                return DealVerdict.NotACar;
            }
            if (delivery)
            {
                return DealVerdict.Delivery;
            }
            return money < carPrice + work ? DealVerdict.Cash : DealVerdict.Ok;
        }

        /// <summary>How much the money lacks for the car and the work together, zero when it covers both.</summary>
        public static long Missing(long money, long carPrice, long work)
        {
            long need = carPrice + Math.Max(0L, work);
            return money < need ? need - money : 0L;
        }

        /// <summary>
        /// The 0 to 100 km/h time and the top speed of a new car with these parts: the standard time over the build's acceleration, the
        /// standard top speed times its top speed, never above the cap (the lines GarageTuning.Figures reads for the car it knows).
        /// A standard of nothing (car tuning off) stays nothing.
        /// </summary>
        public static void Figures(float standardSeconds, float standardTopKmh, GarageModifiers m, out float seconds, out float topKmh)
        {
            seconds = standardSeconds > 0f ? standardSeconds / (m.Acceleration > 0f ? m.Acceleration : 1f) : -1f;
            topKmh = standardTopKmh > 0f ? Math.Min(standardTopKmh * m.TopSpeed, Math.Max(MaxTopKmh, standardTopKmh)) : -1f;
        }

        /// <summary>
        /// Whether a showcase car is the body the shop's table describes, so that a part fitted from the table's row sits on it: its
        /// rear and front along the car within <see cref="EndMetres"/> of the row's, its half width within <see cref="WidthMetres"/>, and
        /// no scale but 1 (within 3 per cent) on any axis. All in the local space of the object the table's row is in (the vehicle's own).
        /// </summary>
        public static bool FrameFits(in CarFit fit, float minZ, float maxZ, float halfWidth, float scaleX, float scaleY, float scaleZ)
        {
            return Within(scaleX) && Within(scaleY) && Within(scaleZ)
                   && Math.Abs(minZ - fit.Rear) <= EndMetres && Math.Abs(maxZ - fit.Front) <= EndMetres && Math.Abs(halfWidth - fit.HalfWidth) <= WidthMetres;
        }

        private static bool Within(float scale)
        {
            return scale >= ScaleLow && scale <= ScaleHigh;
        }

        /// <summary>
        /// The one new car of an ordered type: the index in the list now of the single id the save did not hold before (the snapshot taken
        /// when the panel opened or the order was kept, never at the press: the game has made the car by then) whose type is the ordered one.
        /// -1: none yet. -2: more than one (a delivery of the same model came meanwhile), and nothing is fitted. A copy's type
        /// (roof boxes) is read as its model.
        /// </summary>
        public static int NewCar(ISet<string> before, IReadOnlyList<string> nowIds, IReadOnlyList<string> nowTypes, string type, out int count)
        {
            count = 0;
            int found = -1;
            if (before == null || nowIds == null || nowTypes == null || type == null)
            {
                return -1;
            }
            string wanted = RoofCargoRules.Base(type);
            int n = Math.Min(nowIds.Count, nowTypes.Count);
            for (int i = 0; i < n; i++)
            {
                if (nowIds[i] == null || before.Contains(nowIds[i]) || RoofCargoRules.Base(nowTypes[i]) != wanted)
                {
                    continue;
                }
                count++;
                found = found < 0 ? i : found;
            }
            return count == 0 ? -1 : count == 1 ? found : -2;
        }
    }
}

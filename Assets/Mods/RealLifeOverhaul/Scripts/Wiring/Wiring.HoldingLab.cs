using System;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The pooled lab, the holding company's fifth synergy, with the tech sector's labs: a lab asks the group once a day how much of its own points the labs linked to it add
        /// (TechBridges.LabPool), is told what it was given, and the group reads what each lab earned yesterday (HoldingBridges.LabIncome). Each call is made on the firms' day or when a
        /// page is written; nothing per frame, nothing allocated.
        /// </summary>
        public static partial class HoldingLinks
        {
            private static void ConnectLab()
            {
                HoldingBridges.LabIncome = LabIncome;
                TechBridges.LabPool = LabPool;
                TechBridges.LabPoolGave = LabGave;
            }

            private static void DisconnectLab()
            {
                TechBridges.LabPool = null;
                TechBridges.LabPoolGave = null;
            }

            private static int LabPool(string place)
            {
                try
                {
                    return HoldingDirector.LabPool(place);
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.LabPool", e);
                    return 0;
                }
            }

            private static void LabGave(string place, long milli)
            {
                try
                {
                    HoldingDirector.LabGave(place, milli);
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.LabGave", e);
                }
            }

            private static long LabIncome(string place)
            {
                try
                {
                    return TechDirector.Instance != null ? TechDirector.Instance.LabIncomeOf(place) : 0L;
                }
                catch (Exception e)
                {
                    Fault("HoldingLinks.LabIncome", e);
                    return 0L;
                }
            }
        }
    }
}

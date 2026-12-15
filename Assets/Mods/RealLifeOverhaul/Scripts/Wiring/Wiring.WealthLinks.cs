using System;
using Dialogs;
using Entities;
using RealLifeOverhaul.Giving;
using RealLifeOverhaul.Wealth;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// Wealth (Wealth/WealthBridges) with the rest of the mod:
        ///
        ///   Reserved               the investors' floor of the player's firms (Tech's firm account): only the cash over it is spent here, as Giving's gifts are
        ///   SocialPhone.WealthAsk  the call that answers a person's hint for a gift (the social life's one place for what the cast asks of the player)
        ///   DoctorFast.Offer, Pay  the hospital desk's question before the waiting room (Home), and what it costs when the player says yes
        ///
        /// Each delegate reads the option on every call and answers "nothing" while it is off, so a switch made on the options page takes effect at once; a fault is said once
        /// (<see cref="Fault"/>) and the default answered. Asked on a press or an hour's look, never per frame.
        /// </summary>
        public static class WealthLinks
        {
            internal static void Connect()
            {
                WealthBridges.Reserved = Reserved;
                SocialPhone.WealthAsk = Asked;
                DoctorFast.Offer = FastOffer;
                DoctorFast.Pay = FastPay;
            }

            internal static void Disconnect()
            {
                DoctorFast.Pay = null;
                DoctorFast.Offer = null;
                SocialPhone.WealthAsk = null;
                WealthBridges.Reset();
            }

            // The same floor as Giving's, the one read (GivingLinks.Reserved): the investors of the player's firms are owed it, and a gift from there would be misuse.
            private static long Reserved()
            {
                try
                {
                    return GivingLinks.Reserved();
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.Reserved", e);
                    return 0L;
                }
            }

            private static DialogEntry Asked(SocialPerson person, IGivingTalkHost host)
            {
                try
                {
                    return Settings.Wealth ? WealthTalk.Asked(person, host) : null;
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.Asked", e);
                    return null;
                }
            }

            private static int FastOffer(int minutes, int fee)
            {
                try
                {
                    WealthDirector director = WealthDirector.Instance;
                    return Settings.Wealth && director != null ? director.FastOffer(minutes, fee) : 0;
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.FastOffer", e);
                    return 0;
                }
            }

            private static bool FastPay(int price)
            {
                try
                {
                    WealthDirector director = WealthDirector.Instance;
                    return Settings.Wealth && director != null && director.FastPay(price);
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.FastPay", e);
                    return false;
                }
            }
        }
    }
}

using System;
using RealLifeOverhaul.Fame;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Giving;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The Flare giveaway (Social/Flare/FlareBridges.Give) with the rest of the mod:
        ///
        ///   Reserved     the investors' floor of the player's firms (Giving's, the one read): a giveaway's prizes come only out of the cash over it
        ///   TycoonPay    a rival tycoon's prizes out of their worth over their floor, through Giving's one call for it (what really left them)
        ///   Press        a giveaway so big it is talked about as showing off: Standing's press
        ///   FriendWon    a friend of the player's who won a prize: a little closer, and a text
        ///
        /// Each reads its option on every call and answers "nothing" while it is off, so a switch made on the options page takes effect at once. Asked on a post, an hour or a day,
        /// never per frame; a fault is said once (<see cref="Fault"/>) and the default answered.
        /// </summary>
        public static class WealthFlareLinks
        {
            private static readonly string[] FriendKeys =
            {
                "reallife_wealth_give_friend_won_0", "reallife_wealth_give_friend_won_1", "reallife_wealth_give_friend_won_2"
            };

            internal static void Connect()
            {
                FlareBridges.Reserved = Reserved;
                FlareBridges.TycoonPay = TycoonPay;
                FlareBridges.Press = Press;
                FlareBridges.FriendWon = FriendWon;
            }

            internal static void Disconnect()
            {
                FlareBridges.FriendWon = null;
                FlareBridges.Press = null;
                FlareBridges.TycoonPay = null;
                FlareBridges.Reserved = null;
            }

            private static bool On => Settings.Wealth && Settings.WealthGiveaway;

            private static long Reserved()
            {
                try
                {
                    return GivingLinks.Reserved();
                }
                catch (Exception e)
                {
                    Fault("WealthFlareLinks.Reserved", e);
                    return 0L;
                }
            }

            private static long TycoonPay(int index, long pool)
            {
                try
                {
                    return On && GivingBridges.RivalPay != null ? Math.Max(0L, GivingBridges.RivalPay(index, pool)) : 0L;
                }
                catch (Exception e)
                {
                    Fault("WealthFlareLinks.TycoonPay", e);
                    return 0L;
                }
            }

            private static void Press(int tenths)
            {
                try
                {
                    if (On && FameDirector.Instance != null)
                    {
                        FameDirector.Instance.Publicised(tenths, FameCause.Show);
                    }
                }
                catch (Exception e)
                {
                    Fault("WealthFlareLinks.Press", e);
                }
            }

            // A friend won a prize: affection up a little (no familiarity, no trust), and their text, which the social life may hold back (quiet hours, texts off).
            private static bool FriendWon(int person, long prize, int variant)
            {
                try
                {
                    SocialPerson p = On && Settings.Social && SocialState.Loaded ? SocialState.Get(person) : null;
                    if (p == null || !p.Met)
                    {
                        return false;
                    }
                    SocialLife.Change(p, 0f, FlareGiveRules.FriendAffection, 0f);
                    SocialDirector.Logger?.Info("Social: " + p.Name + " won a prize in the player's giveaway on Flare (affection +" + FlareGiveRules.FriendAffection + ").");
                    return SocialLife.SendText(p, FriendKeys[Math.Max(0, Math.Min(variant, FlareGiveRules.FriendTexts - 1))], SocialLife.Data(p, "prize", FlareText.Money(prize)));
                }
                catch (Exception e)
                {
                    Fault("WealthFlareLinks.FriendWon", e);
                    return false;
                }
            }
        }
    }
}

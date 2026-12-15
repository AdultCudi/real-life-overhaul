using System;
using System.Collections.Generic;
using Dialogs;
using Entities;
using RealLifeOverhaul.Fame;
using RealLifeOverhaul.Flare;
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
        ///   SocialPhone.WealthAsk  the call that answers a person's hint for a gift or their asking for more (the social life's one place for what the cast asks of the player)
        ///   DoctorFast.Offer, Pay  the hospital desk's question before the waiting room (Home), and what it costs when the player says yes
        ///   LoveLinks.NightKnown   an awkward or regretted night while the player is taken: the other person knows of it, and may be paid to keep it quiet
        ///   NightsOn, Gossiped     whether such nights are on (Love's option), and the love life's telling of one that got out
        ///   Recognition, Dent,
        ///   Gossip                 Standing's and Flare's side of somebody's talk: how well the city knows the player, a few points of business standing, a few per mille of followers
        ///   RivalWorth, RivalPay,
        ///   RivalName              the rival tycoons' worth and what they pay for a secret, the same targets as Giving's
        ///   News.Extra             the morning's City Ledger: a rival's secret that did not hold
        ///
        /// Each delegate reads the option on every call and answers "nothing" while it is off, so a switch made on the options page takes effect at once; a fault is said once
        /// (<see cref="Fault"/>) and the default answered. Asked on a press or an hour's look, never per frame.
        /// </summary>
        public static class WealthLinks
        {
            private static Action<int, List<NewsItem>> _paperBefore;
            private static readonly List<WealthStory> Stories = new List<WealthStory>(2);

            internal static void Connect()
            {
                WealthBridges.Reserved = Reserved;
                WealthBridges.NightsOn = NightsOn;
                WealthBridges.Recognition = () => Standing.Recognition;
                WealthBridges.Dent = points => FameDirector.Instance?.PrivateScandal(points, 0);
                WealthBridges.Gossip = (lost, gained) => FlareDirector.Instance?.Gossip(lost, gained);
                WealthBridges.Gossiped = Gossiped;
                WealthBridges.RivalWorth = GivingLinks.RivalWorth;
                WealthBridges.RivalPay = GivingLinks.RivalPay;
                WealthBridges.RivalName = GivingLinks.RivalName;
                SocialPhone.WealthAsk = Asked;
                SocialLinks.WealthForget = Forgot;
                DoctorFast.Offer = FastOffer;
                DoctorFast.Pay = FastPay;
                LoveLinks.NightKnown = NightKnown;
                LoveLinks.PaidCompany = PaidCompany;
                _paperBefore = News.Extra;
                News.Extra = Paper;
            }

            internal static void Disconnect()
            {
                News.Extra = _paperBefore;
                _paperBefore = null;
                LoveLinks.PaidCompany = null;
                LoveLinks.NightKnown = null;
                DoctorFast.Pay = null;
                DoctorFast.Offer = null;
                SocialLinks.WealthForget = null;
                SocialPhone.WealthAsk = null;
                WealthBridges.Reset();
            }

            // Nights the player had while taken can be known of only where the love life's option for nights is on and the clock is the player's own.
            private static bool NightsOn()
            {
                try
                {
                    return LoveHooks.HookupsOn;
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.NightsOn", e);
                    return false;
                }
            }

            // The love life says an awkward or a regretted night was had while taken: the other person knows (Wealth keeps the secret and what it costs to keep it).
            private static void NightKnown(LoveHook hook)
            {
                try
                {
                    WealthDirector director = WealthDirector.Instance;
                    if (Settings.Wealth && director != null && hook != null)
                    {
                        director.Knows(hook.Person, hook.Day);
                    }
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.NightKnown", e);
                }
            }

            // Somebody who took the player's money for their time these days: the love life has no offer from them after an evening.
            private static bool PaidCompany(int person)
            {
                try
                {
                    WealthDirector director = WealthDirector.Instance;
                    return Settings.Wealth && director != null && director.PaidCompany(person);
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.PaidCompany", e);
                    return false;
                }
            }

            // The person who knows of a night tells it: the love life does what a night that got around does.
            private static void Gossiped(int person, int nightDay)
            {
                try
                {
                    LoveLife.Gossiped(person, nightDay);
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.Gossiped", e);
                }
            }

            // A rival's secret that did not hold, in the morning's City Ledger after the pieces before it.
            private static void Paper(int day, List<NewsItem> into)
            {
                try
                {
                    _paperBefore?.Invoke(day, into);
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.Paper (the pieces before)", e);
                }
                try
                {
                    WealthDirector director = WealthDirector.Instance;
                    if (director == null)
                    {
                        return;
                    }
                    director.Stories(day, Stories);
                    for (int i = 0; i < Stories.Count; i++)
                    {
                        string name = GivingLinks.RivalName(Stories[i].Tycoon);
                        var data = new Dictionary<string, string> { { "rival", name }, { "amount", WealthGame.MoneyText(Stories[i].Paid) } };
                        into.Add(new NewsItem { Key = Stories[i].Key, Data = data });
                    }
                    Stories.Clear();
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.Paper", e);
                }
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

            // The player left the cast's slot (Social's lose touch, the played heir leaving it): what money did with them goes, in the save's line too while the option is off.
            private static void Forgot(int person)
            {
                try
                {
                    WealthDirector director = WealthDirector.Instance;
                    if (director != null)
                    {
                        director.ForgetPerson(person);
                    }
                }
                catch (Exception e)
                {
                    Fault("WealthLinks.Forgot", e);
                }
            }

            private static bool FastPay(int price, int fee)
            {
                try
                {
                    WealthDirector director = WealthDirector.Instance;
                    return Settings.Wealth && director != null && director.FastPay(price, fee);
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

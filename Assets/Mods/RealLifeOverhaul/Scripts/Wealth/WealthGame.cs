using System;
using System.Collections.Generic;
using BAModAPI;
using Extensions;
using Helpers;
using Localizor;
using RealLifeOverhaul.Economy;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// The one file of wealth that touches the game: the clock, the player's cash through the mod's one booking call (never under the investors' floor), the social life's own calls for
    /// the cast, its texts and its one place for an ask. It answers <see cref="IWealthWorld"/> for the desk. Nothing per frame.
    /// </summary>
    public sealed class WealthGame : IWealthWorld
    {
        public static IModLogger Logger;

        /// <summary>The world the director and the dialogs act in.</summary>
        public static readonly WealthGame World = new WealthGame();

        private static GameInstance Save => SaveGameManager.Current;

        public static int DayNow => Save != null ? Save.Day : 0;

        public static int Level => Prices.Level;

        /// <summary>The player's cash in whole money, never under nothing.</summary>
        public static long Cash => Save != null ? (long)Math.Floor(Mathf.Max(0f, Mathf.Min(Save.Money, 1e12f))) : 0L;

        /// <summary>The cash that may be spent: over what the investors of the player's firms are owed.</summary>
        public static long SpareNow => Math.Max(0L, Cash - ReservedNow);

        public static long ReservedNow
        {
            get
            {
                long reserved = 0;
                try
                {
                    reserved = WealthBridges.Reserved != null ? WealthBridges.Reserved() : 0L;
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
                return Math.Max(0L, reserved);
            }
        }

        /// <summary>Money out of the player's cash, whole money, through the mod's one call; false, nothing taken, if the spare cash does not cover it.</summary>
        public static bool PayNow(long amount, string key)
        {
            if (amount <= 0)
            {
                return true;
            }
            if (amount > SpareNow || amount > int.MaxValue / 2)
            {
                return false;
            }
            return BizBooks.Book(-(float)amount, new TransactionInfo(key), null, null, force: false, showNotification: false);
        }

        /// <summary>A whole sum as the game writes money, from the long itself.</summary>
        public static string MoneyText(long amount) => amount.ToString("C", CultureHelper.CultureInfo);

        public static void Tell(NotificationType type, string key, Dictionary<string, string> data, Action click = null)
        {
            Notifications.Show(type, key, data, 10f, null, click != null ? Guard.Wrap(click) : null, true, false);
        }

        public static Dictionary<string, string> Data(params string[] pairs)
        {
            var d = new Dictionary<string, string>(pairs.Length / 2 + 1);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                d[pairs[i]] = pairs[i + 1] ?? string.Empty;
            }
            return d;
        }

        // ---- the world, as the desk asks it

        public bool On => WealthDirector.Instance != null && WealthDirector.Instance.Running;

        public int Day => DayNow;

        public int Hour => TimeHelper.CurrentHour;

        int IWealthWorld.Level => Level;

        public long Money => Cash;

        public long Spare => SpareNow;

        public long Reserved => ReservedNow;

        public int People => SocialState.Count;

        public SocialPerson Person(int index) => SocialState.Get(index);

        public int Age(SocialPerson person) => SocialTalk.AgeOf(person);

        public SocialTrait Passion(SocialPerson person) => SocialPassionRules.Of(person);

        public bool Pay(long amount, string key) => PayNow(amount, key);

        public void Change(SocialPerson person, float familiarity, float affection, float trust) => SocialLife.Change(person, familiarity, affection, trust);

        public void Remember(SocialPerson person, MemoryCode code) => SocialLife.Remember(person, code);

        public void Forgive(SocialPerson person, int day, int days) => SocialLife.Forgive(person, day, days);

        public void Contacted(SocialPerson person) => SocialLife.Contacted(person);

        public void Clue(SocialPerson person, int points, string what) => SocialPassionGame.Clue(person, points, what);

        public bool OfferFree => SocialState.Loaded && !SocialState.Offer.Active && !SocialState.Plan.Active;

        public void SetOffer(SocialPerson person, int kind, int amount, int minutes)
        {
            SocialOffer offer = SocialState.Offer;
            offer.Person = person.Index;
            offer.Kind = kind;
            offer.Amount = amount;
            offer.Expires = SocialLife.Now + minutes;
        }

        public void ClearOffer() => SocialState.Offer.Clear();

        public bool Text(SocialPerson person, string key, params string[] pairs)
        {
            Dictionary<string, string> data = SocialLife.Data(person);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                data[pairs[i]] = pairs[i + 1] ?? string.Empty;
            }
            return SocialLife.SendText(person, key, data);
        }

        public bool OfferIs(int person) => SocialState.Loaded && SocialState.Offer.Active && SocialState.Offer.Person == person && SocialState.Offer.Kind == SocialOffer.Wealth;

        public bool KnowersOn => Safe(WealthBridges.NightsOn, false);

        public int Recognition => Safe(WealthBridges.Recognition, -1);

        public void Dent(int points) => WealthBridges.Dent?.Invoke(points);

        public void Gossip(int lost, int gained) => WealthBridges.Gossip?.Invoke(lost, gained);

        public void Gossiped(int person, int nightDay) => WealthBridges.Gossiped?.Invoke(person, nightDay);

        public void NightOut(SocialPerson person) => Tell(NotificationType.Warning, "reallife_wealth_hush_out", SocialLife.Data(person));

        public long RivalWorth(int tycoon) => WealthBridges.RivalWorth != null ? WealthBridges.RivalWorth(tycoon) : -1L;

        public long RivalPay(int tycoon, long amount) => WealthBridges.RivalPay != null ? WealthBridges.RivalPay(tycoon, amount) : 0L;

        public string RivalName(int tycoon) => WealthBridges.RivalName != null ? WealthBridges.RivalName(tycoon) : string.Empty;

        private static T Safe<T>(Func<T> read, T fallback) => read != null ? read() : fallback;

        public void Log(string line)
        {
            if (Meta.Dev.Verbose)
            {
                Logger?.Info(line);
            }
        }
    }
}

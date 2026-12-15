using System;
using System.Collections.Generic;
using Dialogs;
using Entities;
using Localizor;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Giving;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// How the player gives somebody they know a gift, in the game's own dialogue panel whichever interface is on: the gifts one at a time (flowers, a present, a fine gift, a lavish one, a
    /// ridiculous one), each with its price shown under the button, and the person's answer in their own words. The same talk is held on a call and on a person's page; both are the
    /// host's, the one host interface Giving's talk uses, so there is no second copy of it. The rules and the money are the desk's (<see cref="WealthDesk"/>); nothing here is kept
    /// between presses. COST: nothing per frame; a few lookups when a line is made.
    /// </summary>
    public sealed class WealthTalk
    {
        private readonly IGivingTalkHost _host;
        private readonly SocialPerson _p;

        // A goodbye that claims no time apart: this talk does not read how long it is since they last spoke.
        private static string Goodbye() => SocialLines.Pick(SocialCatalogue.ChatByeBy[(int)GreetSpan.Same]);

        public WealthTalk(IGivingTalkHost host)
        {
            _host = host;
            _p = host.Person;
        }

        private static WealthDirector Dir => WealthDirector.Instance != null && WealthDirector.Instance.Running ? WealthDirector.Instance : null;

        /// <summary>Whether there is any gift to offer this person now: wealth runs, the person is met, and one gift is close enough and within what the wallet holds.</summary>
        public static bool Offered(SocialPerson p) => Dir != null && p != null && p.Met && WealthDesk.GiftsShown(WealthGame.World, p) > 0;

        /// <summary>Whether the gift of this tier is among those offered this person now.</summary>
        public static bool TierShown(SocialPerson p, int tier)
        {
            return Dir != null && p != null && p.Met && WealthRules.GiftShown(tier, p.Closeness, SocialTalk.AgeOf(p), WealthGame.SpareNow, WealthGame.Level);
        }

        /// <summary>What their page says of gifts: what the player has given them, and that this month's gifts have done all they can when the window is full. Built when a page opens.</summary>
        public static string PageLines(SocialPerson p)
        {
            WealthDirector dir = Dir;
            PersonWealth g = dir != null && p != null ? dir.State.PersonOf(p.Index, false) : null;
            if (g == null || g.Gifts == 0)
            {
                return SocialLife.T("reallife_wealth_people_none", SocialLife.Data(p));
            }
            int today = WealthGame.DayNow;
            Dictionary<string, string> data = SocialLife.Data(p, "count", g.Gifts.ToString());
            data["gift"] = WealthText.Tier(g.LastTier);
            data["days"] = Math.Max(0, today - g.LastGift).ToString();
            string text = SocialLife.T("reallife_wealth_people_given", data);
            bool full = g.Start > 0 && today >= g.Start && today - g.Start < WealthCatalogue.WindowDays && g.AffDone >= WealthCatalogue.GiftAffectionMost * 10;
            return full ? text + "\n" + SocialLife.T("reallife_wealth_people_full", data) : text;
        }

        // ---- the gifts: one at a time

        /// <summary>The gifts, one at a time: the first is offered, the second button shows the next.</summary>
        public DialogEntry Menu(int at)
        {
            WealthDirector dir = Dir;
            int n = dir != null ? WealthDesk.GiftsShown(WealthGame.World, _p) : 0;
            if (n == 0)
            {
                return _host.Close("reallife_wealth_gift_none", SocialLife.Data(_p));
            }
            int tier = WealthDesk.GiftTier(WealthGame.World, _p, at % n);
            int price = WealthRules.GiftCost(tier, WealthGame.Level);
            Dictionary<string, string> data = WealthText.Data(_p, tier, price);
            DialogEntry entry = _host.Ask(WealthKeys.TierAsk[tier], data);
            entry.ConfirmTextOverride = WealthKeys.TierButton[tier].Localize(data);
            entry.Pays(DialogButton.Confirm, "reallife_ui_dialog_cost_now", "amount", SocialLife.Money(price));
            entry.OnConfirm = () => Give(tier);
            entry.SecondOptionTextOverride = n > 1 ? "reallife_social_btn_else" : "reallife_giving_btn_not_now";
            entry.OnSecondOption = n > 1 ? (Func<DialogEntry>)(() => Menu(at + 1)) : () => _host.Close(Goodbye(), SocialLife.Data(_p));
            return entry;
        }

        /// <summary>The player gives the gift of a tier: the person answers, and only then is money taken.</summary>
        public DialogEntry Give(int tier)
        {
            WealthDirector dir = Dir;
            if (dir == null)
            {
                return _host.Close("reallife_wealth_off", SocialLife.Data(_p));
            }
            return Settled(WealthDesk.Gift(dir.State, WealthGame.World, _p, tier));
        }

        /// <summary>A gift's result as the end of the conversation: their words, or why not.</summary>
        public DialogEntry Settled(GiftResult r)
        {
            WealthDirector dir = Dir;
            Dictionary<string, string> data = WealthText.Data(_p, r.Tier, r.Price);
            if (r.Outcome == GiftOutcome.Off || r.Outcome == GiftOutcome.Gone || dir == null)
            {
                return _host.Close("reallife_wealth_off", data);
            }
            if (r.Outcome == GiftOutcome.Short)
            {
                return _host.Close("reallife_wealth_gift_short", data);
            }
            PersonWealth g = dir.State.PersonOf(_p.Index, false);
            int moves = g != null ? g.Gifts : 0;
            if (!r.Moved)
            {
                return _host.End(WealthKeys.RefusalFor(r.Outcome, dir.State.Seed, _p.Index, moves), data);
            }
            return _host.End(WealthKeys.ThanksFor(r, WealthGame.World.Passion(_p), dir.State.Seed, _p.Index, moves), data);
        }

        // ---- the birthday: the present is the gifts' second tier, and the other gifts are one press away

        /// <summary>The birthday's present as the gift of the second tier (60 at the start's prices), and "Something else" for the rest of the gifts.</summary>
        public void BirthdayOffer(DialogEntry entry)
        {
            entry.OnConfirm = () => Give(1);
            entry.SecondOptionTextOverride = "reallife_social_btn_else";
            entry.OnSecondOption = () => Menu(0);
        }

        // ---- a hint answered: they said they could not stop thinking about it

        /// <summary>
        /// What they say when the player rings after their text: the gift they were thinking of, with its price and two answers, Buy it or Not this time. Called with the host of the
        /// call. With the option off, or nothing waiting, the ask is taken out of its place and the call ends with a line.
        /// </summary>
        public static DialogEntry Asked(SocialPerson p, IGivingTalkHost host)
        {
            WealthDirector dir = Dir;
            int tier = dir != null ? WealthDesk.AskTier(dir.State, p) : -1;
            if (tier < 0)
            {
                SocialState.Offer.Clear();
                return host.Close("reallife_wealth_ask_sorted", SocialLife.Data(p));
            }
            int price = WealthRules.GiftCost(tier, WealthGame.Level);
            Dictionary<string, string> data = WealthText.Data(p, tier, price);
            PersonWealth g = dir.State.PersonOf(p.Index, false);
            string[] pool = WealthKeys.Ask[tier - WealthCatalogue.HintTierFrom];
            DialogEntry entry = host.Say(WealthKeys.Pick(pool, dir.State.Seed, p.Index, g != null ? g.Hints : 0, 31), data);
            entry.ConfirmTextOverride = "reallife_wealth_btn_buy".Localize(data);
            entry.Pays(DialogButton.Confirm, "reallife_ui_dialog_cost_now", "amount", SocialLife.Money(price));
            entry.OnConfirm = () => new WealthTalk(host).Bought();
            entry.SecondOptionTextOverride = "reallife_wealth_btn_not_this_time";
            entry.OnSecondOption = () => new WealthTalk(host).Declined();
            return entry;
        }

        private DialogEntry Bought()
        {
            WealthDirector dir = Dir;
            return dir == null ? _host.Close("reallife_wealth_off", SocialLife.Data(_p)) : Settled(WealthDesk.Buy(dir.State, WealthGame.World, _p));
        }

        // No: the first time costs nothing, they were only dreaming out loud; every later no costs a little affection.
        private DialogEntry Declined()
        {
            WealthDirector dir = Dir;
            SocialState.Offer.Clear();   // (the ask leaves its place even when wealth is off by now)
            bool free = dir == null || WealthDesk.Refuse(dir.State, WealthGame.World, _p);
            return _host.End(free ? "reallife_wealth_ask_no_first" : "reallife_wealth_ask_no", SocialLife.Data(_p));
        }
    }
}

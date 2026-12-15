using System;
using System.Collections.Generic;
using Dialogs;
using Entities;
using Localizor;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Giving;
using UI.Notification;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// How the player gives somebody they know a gift, or pays to keep a night quiet, in the game's own dialogue panel whichever interface is on: the gifts one at a time (flowers, a
    /// present, a fine gift, a lavish one, a ridiculous one), the offers of silence (half of what they would ask, what they would ask, double it), and what a person says when they come back
    /// for more, each with its price shown under the button and the person's answer in their own words. The same talk is held on a call and on a person's page; both are the host's,
    /// the one host interface Giving's talk uses, so there is no second copy of it. Money for somebody's time is offered on a call only, where a plan is made (PersonDialog.Wealth uses the
    /// statics here). The rules and the money are the desk's (<see cref="WealthDesk"/>); nothing here is kept between presses. COST: nothing per frame; a few lookups when a line is made.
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

        // ---- money for somebody's time: what the call asks of the desk

        /// <summary>Whether somebody who has said no to a plan can be offered money for their time: wealth runs, and they are an adult who is not family or the player's partner.</summary>
        public static bool PaidShown(SocialPerson p) => Dir != null && p != null && WealthDesk.PaidShown(WealthGame.World, p);

        /// <summary>Whether they say "not for free" to a plan now.</summary>
        public static bool Expects(SocialPerson p) => Dir != null && p != null && WealthDesk.Expects(Dir.State, WealthGame.World, p);

        public static int PaidPrice(int step) => WealthDesk.PaidPrice(WealthGame.World, step);

        public static bool PaidCovers(int price) => WealthDesk.PaidCovers(WealthGame.World, price);

        /// <summary>The offer is answered: nothing is taken, the answer is their words and what it moves.</summary>
        public static PaidResult PaidAnswer(SocialPerson p, WealthKind kind, int step)
        {
            WealthDirector dir = Dir;
            return dir != null ? WealthDesk.PaidAnswer(dir.State, WealthGame.World, p, kind, step) : new PaidResult { Outcome = PaidOutcome.Off, Kind = kind, Step = step };
        }

        /// <summary>The plan is made: what was agreed is paid. False, nothing taken, when the wallet cannot hold it by now.</summary>
        public static bool PaidBook(SocialPerson p, int price)
        {
            WealthDirector dir = Dir;
            return dir != null && WealthDesk.PaidBook(dir.State, WealthGame.World, p, price);
        }

        /// <summary>The key of their words to an offer for their time: by the answer and the reason, one of the variants chosen by the seed, the person and how often they have been paid.</summary>
        public static string PaidWords(SocialPerson p, PaidResult r)
        {
            WealthDirector dir = Dir;
            int seed = dir != null ? dir.State.Seed : 0;
            PersonWealth g = dir != null ? dir.State.PersonOf(p.Index, false) : null;
            int moves = (g != null ? g.PaidYes : 0) * 3 + r.Step;
            string[] pool = r.Outcome == PaidOutcome.Takes ? (r.Kind == WealthKind.MoodRefusal ? WealthKeys.PaidTakesMood : WealthKeys.PaidTakesBusy)
                : r.Outcome == PaidOutcome.Offended ? WealthKeys.PaidOffended : WealthKeys.PaidDeclines;
            return WealthKeys.Pick(pool, seed, p.Index, moves, 60 + (int)r.Outcome);
        }

        /// <summary>The key of what they say when they expect to be paid.</summary>
        public static string PaidExpectsWords(SocialPerson p)
        {
            WealthDirector dir = Dir;
            PersonWealth g = dir != null ? dir.State.PersonOf(p.Index, false) : null;
            return WealthKeys.Pick(WealthKeys.PaidExpects, dir != null ? dir.State.Seed : 0, p.Index, g != null ? g.PaidYes : 0, 70);
        }

        // ---- keeping a night quiet

        /// <summary>Whether there is a night with this person that can be paid for now.</summary>
        public static bool HushOffered(SocialPerson p) => Dir != null && p != null && WealthDesk.HushShown(Dir.State, WealthGame.World, p);

        /// <summary>The three offers of silence, one at a time: half of what they would ask, what they would ask, double it. The first is shown; "Something else" shows the next.</summary>
        public DialogEntry HushMenu(int at)
        {
            WealthDirector dir = Dir;
            if (dir == null || !WealthDesk.HushShown(dir.State, WealthGame.World, _p))
            {
                return _host.Close("reallife_wealth_hush_none", SocialLife.Data(_p));
            }
            int step = at % WealthCatalogue.HushStep.Length;
            int price = WealthDesk.HushPrice(WealthGame.World, step);
            Dictionary<string, string> data = SocialLife.Data(_p, "amount", SocialLife.Money(price));
            DialogEntry entry = _host.Ask(WealthKeys.HushAsk[step], data);
            entry.ConfirmTextOverride = WealthKeys.HushButton[step].Localize(data);
            entry.Pays(DialogButton.Confirm, "reallife_ui_dialog_cost_now", "amount", SocialLife.Money(price));
            entry.OnConfirm = () => Quiet(step);
            entry.SecondOptionTextOverride = "reallife_social_btn_else";
            entry.OnSecondOption = () => HushMenu(at + 1);
            return entry;
        }

        // The offer is made: the person answers, and only when they take it is money taken.
        private DialogEntry Quiet(int step)
        {
            WealthDirector dir = Dir;
            if (dir == null)
            {
                return _host.Close("reallife_wealth_off", SocialLife.Data(_p));
            }
            HushResult r = WealthDesk.Hush(dir.State, WealthGame.World, _p, step);
            Dictionary<string, string> data = SocialLife.Data(_p, "amount", SocialLife.Money(r.Price));
            WealthKnower k = dir.State.KnowerOf(_p.Index);
            int moves = k != null ? k.Since * 4 + step : step;
            switch (r.Outcome)
            {
                case HushOutcome.Short:
                    return _host.Close("reallife_wealth_gift_short", data);
                case HushOutcome.Takes:
                    WealthGame.Tell(NotificationType.Info, "reallife_wealth_hush_notice", data);
                    return _host.End(WealthKeys.Pick(WealthKeys.HushTakes, dir.State.Seed, _p.Index, moves, 80), data);
                case HushOutcome.Declines:
                    return _host.End(WealthKeys.Pick(WealthKeys.HushDeclines, dir.State.Seed, _p.Index, moves, 81), data);
                case HushOutcome.Offended:
                case HushOutcome.Exposes:
                    if (r.Talked)
                    {
                        WealthGame.Tell(NotificationType.Warning, "reallife_wealth_hush_out", data);
                    }
                    return _host.End(WealthKeys.Pick(r.Outcome == HushOutcome.Exposes ? WealthKeys.HushExposes : WealthKeys.HushOffended, dir.State.Seed, _p.Index, moves, 82), data);
                default:
                    return _host.Close("reallife_wealth_off", data);
            }
        }

        /// <summary>What their page says of a night they know of.</summary>
        public static string HushPageLines(SocialPerson p) => SocialLife.T("reallife_wealth_hush_page_knows", SocialLife.Data(p));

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
            if (dir != null && WealthDesk.DemandOf(dir.State, p) > 0)
            {
                return DemandAsked(p, host, dir);
            }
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

        // A person who was paid to keep quiet comes back for more: what they say, with the sum, and Pay or Refuse.
        private static DialogEntry DemandAsked(SocialPerson p, IGivingTalkHost host, WealthDirector dir)
        {
            int price = WealthDesk.DemandOf(dir.State, p);
            WealthKnower k = dir.State.KnowerOf(p.Index);
            Dictionary<string, string> data = SocialLife.Data(p, "amount", SocialLife.Money(price));
            DialogEntry entry = host.Say(WealthKeys.Pick(WealthKeys.DemandAsk, dir.State.Seed, p.Index, k != null ? k.Paid : 0, 42), data);
            entry.ConfirmTextOverride = "reallife_wealth_btn_pay".Localize(data);
            entry.Pays(DialogButton.Confirm, "reallife_ui_dialog_cost_now", "amount", SocialLife.Money(price));
            entry.OnConfirm = () => new WealthTalk(host).DemandPaid();
            entry.SecondOptionTextOverride = "reallife_wealth_btn_refuse";
            entry.OnSecondOption = () => new WealthTalk(host).DemandRefused();
            return entry;
        }

        private DialogEntry DemandPaid()
        {
            WealthDirector dir = Dir;
            if (dir == null)
            {
                SocialState.Offer.Clear();
                return _host.Close("reallife_wealth_off", SocialLife.Data(_p));
            }
            DemandOutcome o = WealthDesk.DemandPay(dir.State, WealthGame.World, _p, out int price);
            Dictionary<string, string> data = SocialLife.Data(_p, "amount", SocialLife.Money(price));
            WealthKnower k = dir.State.KnowerOf(_p.Index);
            int moves = k != null ? k.Paid : 0;
            switch (o)
            {
                case DemandOutcome.Short:
                    return _host.Close("reallife_wealth_gift_short", data);
                case DemandOutcome.Paid:
                    WealthGame.Tell(NotificationType.Info, "reallife_wealth_hush_notice", data);
                    return _host.End(WealthKeys.Pick(WealthKeys.DemandPaid, dir.State.Seed, _p.Index, moves, 43), data);
                case DemandOutcome.Last:
                    WealthGame.Tell(NotificationType.Info, "reallife_wealth_hush_notice", data);
                    return _host.End(WealthKeys.Pick(WealthKeys.DemandLast, dir.State.Seed, _p.Index, moves, 44), data);
                default:
                    return _host.Close("reallife_wealth_ask_sorted", data);
            }
        }

        private DialogEntry DemandRefused()
        {
            WealthDirector dir = Dir;
            SocialState.Offer.Clear();   // (the ask leaves its place even when wealth is off by now)
            if (dir == null)
            {
                return _host.Close("reallife_wealth_off", SocialLife.Data(_p));
            }
            DemandOutcome o = WealthDesk.DemandNo(dir.State, WealthGame.World, _p, false);
            Dictionary<string, string> data = SocialLife.Data(_p);
            WealthKnower k = dir.State.KnowerOf(_p.Index);
            int moves = k != null ? k.Since : 0;
            if (o == DemandOutcome.Talked)
            {
                WealthGame.Tell(NotificationType.Warning, "reallife_wealth_hush_out", data);
                return _host.End(WealthKeys.Pick(WealthKeys.DemandTalked, dir.State.Seed, _p.Index, moves, 45), data);
            }
            return o == DemandOutcome.LetGo ? _host.End(WealthKeys.Pick(WealthKeys.DemandLetGo, dir.State.Seed, _p.Index, moves, 46), data) : _host.Close("reallife_wealth_ask_sorted", data);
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

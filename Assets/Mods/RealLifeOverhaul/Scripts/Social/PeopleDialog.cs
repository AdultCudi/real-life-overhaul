using System;
using System.Collections.Generic;
using System.Text;
using Dialogs;
using Entities;
using Localizor;
using RealLifeOverhaul.Giving;
using RealLifeOverhaul.Wealth;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>The "People" page: everybody the player knows, closest first, how things stand with each, and what they would like to do.</summary>
    public sealed class PeopleDialog : Dialog
    {
        // By origin (SocialOrigin's numbers): where somebody not yet met may be found.
        private static readonly string[] Hints =
        {
            null, null, "reallife_social_hint_gym", "reallife_social_hint_work", "reallife_social_hint_cart", "reallife_social_hint_neighbour",
            "reallife_social_hint_helped", "reallife_social_hint_customer"
        };

        private readonly List<SocialPerson> _known = new List<SocialPerson>(SocialRules.BaseCast);

        public PeopleDialog()
        {
            npcNameKey = SocialPhone.PeopleId;
            if (!SocialState.Loaded || !Settings.Social)
            {
                DialogController.current.ShowEntry(Guard.Entry(PhoneContacts.Closing("reallife_social_call_off")));
                return;
            }
            for (int i = 0; i < SocialState.Count; i++)
            {
                SocialPerson p = SocialState.Get(i);
                if (p != null && p.Met)
                {
                    _known.Add(p);
                }
            }
            _known.Sort((a, b) => b.Closeness.CompareTo(a.Closeness));
            DialogController.current.ShowEntry(Guard.Entry(Overview()));
        }

        private DialogEntry Overview()
        {
            // Every place while somebody new can still come from it; once the cast is full, the places with somebody left.
            var text = new StringBuilder(256);
            bool room = SocialState.Count < SocialRules.MaxCast || SocialDirector.RoomToMake();
            for (int o = 0; o < Hints.Length; o++)
            {
                if (Hints[o] != null && (room || SocialState.Unmet((SocialOrigin)o) != null))
                {
                    text.Append(text.Length > 0 ? ", " : string.Empty).Append(SocialLife.T(Hints[o]));
                }
            }
            SocialPlan plan = SocialState.Plan;
            SocialPerson with = SocialState.Get(plan.Person);
            string planLine = plan.Active && with != null
                ? SocialLife.T("reallife_social_people_plan", new Dictionary<string, string>
                {
                    { "name", with.Name }, { "outing", SocialLife.T(SocialCatalogue.Outing(plan.Kind).Name) }, { "place", plan.Place ?? string.Empty },
                    { "time", SocialLife.Clock(plan.Time) }
                })
                : SocialLife.T("reallife_social_people_noplan");
            var data = new Dictionary<string, string>
            {
                { "count", _known.Count.ToString() },
                { "plan", planLine },
                {
                    "hints", text.Length > 0 ? SocialLife.T("reallife_social_people_hints").Replace("{list}", text.ToString())
                        : SocialLife.T("reallife_social_people_full").Replace("{cast}", SocialRules.MaxCast.ToString())
                }
            };
            var entry = new DialogEntry { messageData = "reallife_social_people_overview".Localize(data), OnCancel = PhoneContacts.HangUp };
            if (_known.Count > 0)
            {
                entry.ConfirmTextOverride = "reallife_social_btn_next".Localize();
                entry.OnConfirm = () => Page(0);
            }
            string party = SocialPhone.PartyLabel != null ? SocialPhone.PartyLabel() : null;
            if (party != null)
            {
                entry.SecondOptionTextOverride = party;
                entry.OnSecondOption = HostParty;
            }
            return entry;
        }

        // Parties: the call ends and the Parties app opens on Host a party.
        private static DialogEntry HostParty()
        {
            DialogEntry closing = PhoneContacts.Closing("reallife_party_people_closing");
            Action finish = closing.OnVisible;
            closing.OnVisible = () =>
            {
                finish?.Invoke();
                SocialPhone.PartyOpen?.Invoke();
            };
            return closing;
        }

        private DialogEntry Page(int at)
        {
            SocialPerson p = _known[at % _known.Count];
            Dictionary<string, string> data = SocialLife.Data(p);
            data["age"] = SocialTalk.AgeOf(p).ToString();
            data["stage"] = SocialLife.StageName(p);
            data["mood"] = SocialLife.MoodName(p);
            data["closeness"] = p.Closeness.ToString();
            data["f"] = Mathf.RoundToInt(p.Familiarity).ToString();
            data["a"] = Mathf.RoundToInt(p.Affection).ToString();
            data["t"] = Mathf.RoundToInt(p.Trust).ToString();
            data["said"] = string.IsNullOrEmpty(p.LastSaid) ? SocialLife.T("reallife_social_people_nothing_said") : p.LastSaid;
            data["wants"] = SocialLife.T(SocialCatalogue.Outing(p.Wants).Name);
            int birthday = SocialTalk.BirthdayIn(p);
            data["birthday"] = birthday == 0 ? SocialLife.T("reallife_social_people_birthday_today")
                : SocialLife.T("reallife_social_people_birthday_in").Replace("{days}", birthday.ToString());
            string network = SocialPhone.NetworkLine != null ? SocialPhone.NetworkLine(p) : null;   // their position, and what they could do next
            // Who Ask them out is for, or the one line that says why it is not there for them.
            string extra = LoveHooks.MayAskOut(p) ? SocialLife.T("reallife_social_people_romance") : LoveHooks.WhyLine(p);
            if (network != null)
            {
                extra = extra == null ? network : extra + "\n" + network;
            }
            string love = LoveTalk.PeopleLine(p);   // whose second they are, a child, an offer to date (Social/Love)
            string next = p == SocialState.Partner && LoveLinks.NextStep != null ? LoveLinks.NextStep(p) : null;   // the ring, the wedding, hard times
            if (love != null)
            {
                extra = extra == null ? love : extra + "\n" + love;
            }
            if (next != null)
            {
                extra = extra == null ? next : extra + "\n" + next;
            }
            string passion = SocialPassionGame.PageLine(p);   // what they live for, or that there is more to them than the player knows
            if (passion != null)
            {
                extra = extra == null ? passion : extra + "\n" + passion;
            }
            string known = SocialHintGame.KnownLines(p);   // what they have let slip (the quiz's hints), once any is on
            if (known != null)
            {
                extra = extra == null ? known : extra + "\n" + known;
            }
            var entry = new DialogEntry
            {
                messageData = extra != null
                    ? SocialLinks.WordsKey.Localize(new Dictionary<string, string> { { "text", SocialLife.T("reallife_social_people_page", data) + "\n" + extra } })
                    : "reallife_social_people_page".Localize(data),
                OnCancel = PhoneContacts.HangUp
            };
            entry.ConfirmTextOverride = "reallife_social_btn_next".Localize();
            entry.OnConfirm = () => Page(at + 1);
            entry.SecondOptionTextOverride = "reallife_social_btn_history";
            entry.OnSecondOption = () => History(at);
            return entry;
        }

        private DialogEntry History(int at)
        {
            SocialPerson p = _known[at % _known.Count];
            int day = SocialLife.Day;
            var text = new StringBuilder(256);
            for (int i = p.Memories.Count - 1; i >= 0; i--)
            {
                int ago = Mathf.Max(0, day - p.Memories[i].Day);
                text.Append(text.Length > 0 ? "\n" : string.Empty).Append(SocialLife.T(SocialCatalogue.MemoryName(p.Memories[i].Code))).Append(" (")
                    .Append(ago == 0 ? SocialLife.T("reallife_social_people_today") : SocialLife.T("reallife_social_people_days_ago").Replace("{days}", ago.ToString()))
                    .Append(')');
            }
            var traits = new StringBuilder(64);
            for (int i = 0; i < SocialCatalogue.TraitNames.Length; i++)
            {
                if (((int)p.Traits & (1 << i)) != 0)
                {
                    traits.Append(traits.Length > 0 ? ", " : string.Empty).Append(SocialLife.T(SocialCatalogue.TraitNames[i]));
                }
            }
            Dictionary<string, string> data = SocialLife.Data(p);
            data["memories"] = text.Length > 0 ? text.ToString() : SocialLife.T("reallife_social_people_no_memories");
            string passionPart = SocialPassionGame.HistoryPart(p);
            data["traits"] = passionPart != null ? traits + ". " + passionPart : traits.ToString();
            data["days"] = Mathf.Max(0, day - p.MetDay).ToString();
            data["money"] = p.Debt > 0 ? SocialLife.T("reallife_social_people_you_owe").Replace("{amount}", SocialLife.Money(p.Debt))
                : p.Loan > 0 ? SocialLife.T("reallife_social_people_owes_you").Replace("{amount}", SocialLife.Money(p.Loan))
                : string.Empty;
            var entry = new DialogEntry { messageData = "reallife_social_people_history".Localize(data), OnCancel = PhoneContacts.HangUp };
            if (GivingTalk.Offered || WealthTalk.Offered(p) || WealthTalk.HushOffered(p))
            {
                // their money page: what they are short of and the ways to help (Giving), a gift and a night to keep quiet (Wealth)
                entry.ConfirmTextOverride = "reallife_giving_btn_money".Localize();
                entry.OnConfirm = () => MoneyPage(at);
            }
            else
            {
                entry.ConfirmTextOverride = "reallife_social_btn_next".Localize();
                entry.OnConfirm = () => Page(at + 1);
            }
            entry.SecondOptionTextOverride = "reallife_social_lose_btn";
            entry.OnSecondOption = () => LoseTouch(at);
            return entry;
        }

        // Their money page, one thing at a time as a call's menu is: what they are short of, what the player has given or lent them, how they lean on it, and the ways to help
        // (Giving); a gift and a night they know of, which money can keep quiet (Wealth); and last the way to the next person. "Something else" shows the next of them.
        private DialogEntry MoneyPage(int at, int step = 0)
        {
            SocialPerson p = _known[at % _known.Count];
            var fact = new GivePersonFact();
            GivingDirector giver = GivingDirector.Instance;
            bool help = GivingTalk.Offered && giver != null && giver.MoneyOf(p, fact);
            bool gift = WealthTalk.Offered(p), hush = WealthTalk.HushOffered(p);
            int steps = (help ? 1 : 0) + (gift ? 1 : 0) + (hush ? 1 : 0);
            if (steps == 0)
            {
                return Page(at + 1);
            }
            int shown = step % steps;
            if (!help || shown > 0)
            {
                shown -= help ? 1 : 0;   // (help is the first thing; then a gift, then a night to keep quiet)
                return gift && shown == 0 ? GiftPage(at, p, step, steps) : HushPage(at, p, step, steps);
            }
            var lines = new StringBuilder(160);
            lines.Append(SocialLife.T(fact.Need == GivingNeed.Work ? "reallife_giving_need_work" : fact.Need == GivingNeed.Debt ? "reallife_giving_need_debt" : fact.Need == GivingNeed.Rent
                ? "reallife_giving_need_rent" : "reallife_giving_need_none"));
            lines.Append('\n').Append(SocialLife.T("reallife_giving_people_given", new Dictionary<string, string> { { "amount", SocialLife.Money(fact.Given) } }));
            if (fact.Loan > 0)
            {
                lines.Append('\n').Append(SocialLife.T("reallife_giving_people_loan", new Dictionary<string, string> { { "amount", SocialLife.Money(fact.Loan) } }));
            }
            if (fact.CoveredDays > 0)
            {
                lines.Append('\n').Append(SocialLife.T("reallife_giving_people_covered", new Dictionary<string, string> { { "days", fact.CoveredDays.ToString() } }));
            }
            lines.Append('\n').Append(SocialLife.T(fact.Dependence == 0 ? "reallife_giving_lean_0" : fact.Dependence < 3 ? "reallife_giving_lean_1" : "reallife_giving_lean_2"));
            Dictionary<string, string> data = SocialLife.Data(p);
            data["money"] = lines.ToString();
            var entry = new DialogEntry { messageData = "reallife_giving_people_page".Localize(data), OnCancel = PhoneContacts.HangUp };
            entry.ConfirmTextOverride = "reallife_giving_btn_help".Localize();
            entry.OnConfirm = () => new GivingTalk(new MoneyHost(p)).Menu(0);
            More(entry, at, step, steps);
            return entry;
        }

        // The second button of a money page: the next thing, or after the last one the next person.
        private void More(DialogEntry entry, int at, int step, int steps)
        {
            bool last = step % steps == steps - 1;
            entry.SecondOptionTextOverride = last ? "reallife_social_btn_next" : "reallife_social_btn_else";
            entry.OnSecondOption = last ? (Func<DialogEntry>)(() => Page(at + 1)) : () => MoneyPage(at, step + 1);
        }

        // The page of a gift (Wealth): what the player has given them, and the gifts one at a time as on a call.
        private DialogEntry GiftPage(int at, SocialPerson p, int step, int steps)
        {
            Dictionary<string, string> data = SocialLife.Data(p);
            data["gifts"] = WealthTalk.PageLines(p);
            var entry = new DialogEntry { messageData = "reallife_wealth_people_page".Localize(data), OnCancel = PhoneContacts.HangUp };
            entry.ConfirmTextOverride = "reallife_wealth_btn_gift".Localize();
            entry.OnConfirm = () => new WealthTalk(new MoneyHost(p)).Menu(0);
            More(entry, at, step, steps);
            return entry;
        }

        // The page of a night they know of (Wealth): what the player can do about it, the offers one at a time as on a call.
        private DialogEntry HushPage(int at, SocialPerson p, int step, int steps)
        {
            Dictionary<string, string> data = SocialLife.Data(p);
            data["night"] = WealthTalk.HushPageLines(p);
            var entry = new DialogEntry { messageData = "reallife_wealth_hush_page".Localize(data), OnCancel = PhoneContacts.HangUp };
            entry.ConfirmTextOverride = "reallife_wealth_btn_quiet".Localize();
            entry.OnConfirm = () => new WealthTalk(new MoneyHost(p)).HushMenu(0);
            More(entry, at, step, steps);
            return entry;
        }

        // Where the help talk is held on their page: the lines are the page's own, and a result ends the conversation as a call's does.
        private sealed class MoneyHost : IGivingTalkHost
        {
            public MoneyHost(SocialPerson person)
            {
                Person = person;
            }

            public SocialPerson Person { get; }

            public DialogEntry Say(string key, Dictionary<string, string> data) => new DialogEntry { messageData = key.Localize(data), OnCancel = PhoneContacts.HangUp };

            public DialogEntry Ask(string key, Dictionary<string, string> data) => Say(key, data);

            public DialogEntry End(string key, Dictionary<string, string> data) => PhoneContacts.Closing(key, data);

            public DialogEntry Close(string key, Dictionary<string, string> data) => PhoneContacts.Closing(key, data);
        }

        // Losing touch: why not, on the page, or the call ends and the game's question box asks, as its Contacts app does before
        // it deletes a contact.
        private DialogEntry LoseTouch(int at)
        {
            SocialPerson p = _known[at % _known.Count];
            LoseBlock block = SocialDirector.LoseBlockOf(p);
            string whyNot = (int)block < SocialCatalogue.LoseBlocks.Length ? SocialCatalogue.LoseBlocks[(int)block] : null;
            if (block != LoseBlock.None && whyNot != null)
            {
                var refused = new DialogEntry { messageData = whyNot.Localize(SocialLife.Data(p)), OnCancel = PhoneContacts.HangUp };
                refused.ConfirmTextOverride = "reallife_social_btn_next".Localize();
                refused.OnConfirm = () => Page(at + 1);
                return refused;
            }
            DialogEntry closing = PhoneContacts.Closing("reallife_social_lose_closing", SocialLife.Data(p));
            Action finish = closing.OnVisible;
            closing.OnVisible = () =>
            {
                finish?.Invoke();
                SocialDirector.AskLoseTouch(p);
            };
            return closing;
        }
    }
}

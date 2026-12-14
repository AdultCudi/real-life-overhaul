using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using RealLifeOverhaul;

// Lines that speak of time apart (calls, partings, texts, the model's words) fit the days since the player last had any contact, and the people a
// friend brings to be met: a turned down person is not brought again, and the sex follows the mix of the people met (Scripts/Social).
internal static partial class Program
{
    // The words that claim a stretch of time apart. A line with none of them fits any gap; one with them is kept to the days it needs.
    private static readonly string[] TimeWords = { "too long", "so long", "been a while", "in a while", "ages", "forever", "stranger", "finally.", "lost your phone", "remembered my number", "saving things up", "long time" };

    private static void PeopleTime()
    {
        // The days apart are read from any contact, not the last outing alone.
        Check(SocialDateRules.ApartDays(100, 99, 60, 10) == 1 && SocialDateRules.ApartDays(100, 100, 60, 10) == 0 && SocialDateRules.ApartDays(100, 90, 98, 10) == 2
              && SocialDateRules.ApartDays(100, 0, 0, 0) == 0 && SocialDateRules.ApartDays(100, 0, 0, 80) == 20 && SocialDateRules.ApartDays(100, 105, 0, 0) == 0,
            "people, time: the days apart count from the latest of the last word, the last outing and the day they met (a call yesterday after an outing a month ago is one day), and nothing known is none");
        Check(SocialDateRules.SpanOfApart(0) == GreetSpan.Same && SocialDateRules.SpanOfApart(1) == GreetSpan.Days && SocialDateRules.SpanOfApart(5) == GreetSpan.Week
              && SocialDateRules.SpanOfApart(10) == GreetSpan.Long && SocialDateRules.GreetSpanOf(100, 99, 40) == SocialDateRules.SpanOfApart(1),
            "people, time: the span of a number of days is the one the greetings use");

        Dictionary<string, string> words = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(System.IO.Path.Combine(DateLocales(), "en.json")).TrimStart('\uFEFF'));
        bool fits = true, pools = true;
        string wrong = string.Empty;
        var lists = new (string name, string[] all, int[] needs, string[][] by)[]
        {
            ("call friend", SocialCatalogue.CallFriend, SocialCatalogue.CallFriendDays, SocialCatalogue.CallFriendBy),
            ("call close", SocialCatalogue.CallClose, SocialCatalogue.CallCloseDays, SocialCatalogue.CallCloseBy),
            ("call love", SocialCatalogue.CallLove, SocialCatalogue.CallLoveDays, SocialCatalogue.CallLoveBy),
            ("call mom", SocialCatalogue.CallMom, SocialCatalogue.CallMomDays, SocialCatalogue.CallMomBy),
            ("parting", SocialCatalogue.Parting, SocialCatalogue.PartingDays, SocialCatalogue.PartingBy),
            ("goodbye", SocialCatalogue.ChatBye, SocialCatalogue.ChatByeDays, SocialCatalogue.ChatByeBy),
            ("news text", SocialCatalogue.TextNews, SocialCatalogue.TextNewsDays, SocialCatalogue.TextNewsBy),
        };
        foreach (var list in lists)
        {
            pools &= list.needs.Length == list.all.Length && list.by.Length == Enum.GetValues(typeof(GreetSpan)).Length;
            for (int s = 0; s < list.by.Length && pools; s++)
            {
                pools &= list.by[s].Length >= 2;   // (a pool of one says the same line every time)
                foreach (string key in list.by[s])
                {
                    int at = Array.IndexOf(list.all, key);
                    fits &= at >= 0 && list.needs[at] <= SocialDateRules.SpanDays((GreetSpan)s);
                }
            }
            // The words: a line that needs no days says nothing of time apart; one that does is in no pool of a shorter span.
            for (int i = 0; i < list.all.Length; i++)
            {
                words.TryGetValue(list.all[i], out string text);
                bool claims = false;
                foreach (string word in TimeWords)
                {
                    claims |= text != null && text.ToLowerInvariant().Contains(word);
                }
                if (claims && list.needs[i] == 0)
                {
                    fits = false;
                    wrong += " " + list.name + ":" + list.all[i];
                }
            }
        }
        Check(fits && pools, "people, time: a call opener, a parting, a goodbye or a news text that speaks of a while, ages or a stranger is in the pools of five days or more only, and every pool has two or more lines (" + wrong.Trim() + ")");

        string[][] friend = SocialCatalogue.CallFriendBy, parting = SocialCatalogue.PartingBy, bye = SocialCatalogue.ChatByeBy, news = SocialCatalogue.TextNewsBy;
        Check(Array.IndexOf(friend[(int)GreetSpan.Same], "reallife_social_call_friend_1") < 0 && Array.IndexOf(friend[(int)GreetSpan.Days], "reallife_social_call_friend_1") < 0
              && Array.IndexOf(friend[(int)GreetSpan.Week], "reallife_social_call_friend_1") >= 0
              && Array.IndexOf(parting[(int)GreetSpan.Same], "reallife_social_part_1") < 0 && Array.IndexOf(parting[(int)GreetSpan.Days], "reallife_social_part_1") < 0
              && Array.IndexOf(parting[(int)GreetSpan.Long], "reallife_social_part_1") >= 0
              && Array.IndexOf(bye[(int)GreetSpan.Days], "reallife_social_chat_bye_2") < 0 && Array.IndexOf(bye[(int)GreetSpan.Week], "reallife_social_chat_bye_2") >= 0
              && Array.IndexOf(news[(int)GreetSpan.Days], "reallife_social_text_news_11") < 0 && Array.IndexOf(news[(int)GreetSpan.Long], "reallife_social_text_news_11") >= 0,
            "people, time: \"it had been a while\", \"let's not leave it so long\", \"don't be a stranger\" and \"I hadn't said hello in a while\" are not said to somebody the player had contact with in the last few days");

        // The model's words: a greeting or text of a long time apart is turned down for a gap of days.
        Check(SocialDateRules.SpeaksOfTimeApart("Come here, you. It's been too long!") && SocialDateRules.SpeaksOfTimeApart("Don't be a Stranger, okay?")
              && SocialDateRules.SpeaksOfTimeApart("I haven't heard from you in ages") && SocialDateRules.SpeaksOfTimeApart("Let's not leave it so long next time")
              && !SocialDateRules.SpeaksOfTimeApart("Hi! Right on time") && !SocialDateRules.SpeaksOfTimeApart("I missed you today") && !SocialDateRules.SpeaksOfTimeApart(null)
              && !SocialDateRules.SpeaksOfTimeApart("Good to see you. Shall we go in?"),
            "people, time: words of a long time apart are told from words that are not");

        // Every path reads the days before the contact is noted, and uses them.
        string meeting = ModSource(@"Social\OutingScene.Meeting.cs"), after = ModSource(@"Social\OutingScene.After.cs"), meet = ModSource(@"Social\MeetScene.cs");
        string dialog = ModSource(@"Social\PersonDialog.cs"), contact = ModSource(@"Social\SocialDirector.Contact.cs"), phone = ModSource(@"Wiring\TextsPhone.cs");
        string arrived = MemberText(meeting, "private void Arrived()");
        string outcome = MemberText(meet, "private void Outcome(float now)");
        Check(arrived.IndexOf("_apart = SocialDateRules.ApartDays(", StringComparison.Ordinal) is int a1 && a1 > 0 && a1 < arrived.IndexOf("SocialLife.Contacted(_who);", StringComparison.Ordinal)
              && MemberText(meeting, "private void OpenTalk(float now)").Contains("_apart < SocialDateRules.GreetWeekDays && SocialDateRules.SpeaksOfTimeApart(guessed)")
              && after.Contains("SocialCatalogue.PartingBy[(int)SocialDateRules.SpanOfApart(_apart)]") && !after.Contains("SocialCatalogue.Parting)"),
            "people, time: a meeting reads the days apart before its contact is noted, and its greeting, the model's greeting and its parting all go by them");
        Check(outcome.IndexOf("GreetSpan apart = SocialDateRules.SpanOfApart(", StringComparison.Ordinal) is int a2 && a2 > 0 && a2 < outcome.IndexOf("SocialLife.Contacted(_who);", StringComparison.Ordinal)
              && outcome.Contains("SocialCatalogue.PartingBy[(int)apart]") && !outcome.Contains("SocialCatalogue.Parting)"),
            "people, time: a drop by reads the days apart before its contact is noted and parts by them");
        Check(dialog.Contains("_apartDays = _p != null ? SocialDateRules.ApartDays(SocialLife.Day, _p.LastContactDay, _p.LastOutingDay, _p.MetDay) : 0;")
              && dialog.Contains("_apart = SocialDateRules.SpanOfApart(_apartDays);")
              && dialog.Contains("SocialCatalogue.CallFriendBy[(int)_apart]") && dialog.Contains("SocialCatalogue.CallCloseBy[(int)_apart]") && dialog.Contains("SocialCatalogue.CallLoveBy[(int)_apart]")
              && dialog.Contains("SocialCatalogue.CallMomBy[(int)_apart]") && Occurs(dialog, "SocialCatalogue.ChatByeBy[(int)_apart]") == 3 && !dialog.Contains("SocialCatalogue.ChatBye)") && !dialog.Contains(": SocialCatalogue.ChatBye));")
              && !ModSource(@"Giving\GivingTalk.cs").Contains("SocialCatalogue.ChatBye)"),
            "people, time: a call reads the days apart as it opens, and its opener and every goodbye of it go by them");
        Check(contact.Contains("SocialCatalogue.TextNewsBy[(int)apart]") && contact.Contains("SocialDateRules.ApartDays(day, person.LastContactDay, person.LastOutingDay, person.MetDay)")
              && MemberText(phone, "private static Action<string, Dictionary<string, string>> KeepToTheDays(").Contains("SocialDateRules.SpeaksOfTimeApart(words)")
              && MemberText(phone, "private static bool Social(").Contains("KeepToTheDays(person, intent, key, data, send)"),
            "people, time: a news text goes by the days apart, and the model's text of a long time apart gives way to the written one for a gap of days");

        // The model's reply to words typed in a call, the family's model texts and the drinks invitation keep to the days too.
        Check(SocialDateRules.WordsFit(1, "Hi. What's new?") && !SocialDateRules.WordsFit(1, "Hey you, it's been too long!") && !SocialDateRules.WordsFit(0, "Don't be a stranger")
              && SocialDateRules.WordsFit(SocialDateRules.GreetWeekDays - 1, "Hello, long time no see") == false && SocialDateRules.WordsFit(SocialDateRules.GreetWeekDays, "It's been too long")
              && SocialDateRules.WordsFit(30, "I haven't heard from you in ages") && SocialDateRules.WordsFit(1, null),
            "people, time: the model's words of a long time apart fit a gap of five days or more and not one of a day or two");
        string composer = ModSource(@"Social\PersonDialog.Composer.cs");
        string held = MemberText(phone, "private static bool Hold(");
        Check(MemberText(composer, "private void AnswerCame(").Contains("!_drifted && !SocialDateRules.WordsFit(_apartDays, words)")
              && dialog.Contains("_drifted = _p != null && _p.Drifted;")
              && held.IndexOf("HeldPerson(who)", StringComparison.Ordinal) is int h1 && h1 > 0 && h1 < held.IndexOf("Request(intent, branch, from, key, data,", StringComparison.Ordinal)
              && held.Contains("KeepToTheDays(person, intent, key, data, send)") && !held.Contains("data, send);"),
            "people, time: a call's model reply to typed words and the partner's, Mom's and the roommate's model texts are kept to the days apart like a friend's");
        bool soon = true;
        foreach (OutingDef def in SocialCatalogue.Outings)
        {
            string recent = def.InviteFor(1), longAgo = def.InviteFor(SocialDateRules.GreetWeekDays);
            words.TryGetValue(recent ?? string.Empty, out string said);
            soon &= recent != null && longAgo == def.Invite && said != null && !SocialDateRules.SpeaksOfTimeApart(said)
                    && said.IndexOf("been a week", StringComparison.OrdinalIgnoreCase) < 0 && said.IndexOf("a while", StringComparison.OrdinalIgnoreCase) < 0;
        }
        Check(soon && SocialCatalogue.Outing(PlanKind.Drinks).InviteFor(1) != SocialCatalogue.Outing(PlanKind.Drinks).Invite
              && contact.Contains("def.InviteFor(apart)") && !contact.Contains("def.Invite,"),
            "people, time: an invitation that says it has been a week is sent only after five days apart, and one made a day or two after has no time claim");

        // The old friend's lines and his texts never claim a time.
        bool plain = true;
        foreach (string key in new[] { "reallife_friend_greeting", "reallife_friend_bye", "reallife_ev_fr01", "reallife_ev_fr03", "reallife_social_follow_fr01" })
        {
            words.TryGetValue(key, out string text);
            foreach (string word in TimeWords)
            {
                plain &= text != null && !text.ToLowerInvariant().Contains(word);
            }
        }
        Check(plain, "people, time: the old friend's greeting, goodbye, his two texts that spoke of a long time and their follow up say nothing of time apart");
    }

    private static void FriendsBrought()
    {
        Check(SocialFriendsRules.BringsWoman(5, 2, 100) && !SocialFriendsRules.BringsWoman(2, 5, 100) && SocialFriendsRules.BringsWoman(3, 3, 100) && !SocialFriendsRules.BringsWoman(3, 3, 101),
            "friends brought: the sex that is due is the one fewer of the people met are, and on a tie it goes by the day");
        Check(!SocialFriendsRules.StillTurnedAway(0, 100) && SocialFriendsRules.StillTurnedAway(100, 100) && SocialFriendsRules.StillTurnedAway(100, 100 + SocialFriendsRules.TurnedAwayDays - 1)
              && !SocialFriendsRules.StillTurnedAway(100, 100 + SocialFriendsRules.TurnedAwayDays) && SocialFriendsRules.StillTurnedAway(150, 100),
            "friends brought: somebody turned down is left alone for " + SocialFriendsRules.TurnedAwayDays + " days, never on a save set back");

        // A real cast: the first of those not met, as before, until the player turns them down.
        var cast = new SocialPerson[8];
        SocialCatalogue.MakeCast(cast, 4321, 3, 28, 9);
        for (int i = 0; i < cast.Length; i++)
        {
            cast[i].Met = i < 2;
            cast[i].Female = i % 2 == 0;
        }
        int day = 100;
        int first = SocialFriendsRules.Bring(cast, cast.Length, day, out bool woman, out int other);
        bool pick = first >= 2 && cast[first].Female == woman && !cast[first].Met;
        cast[first].TurnedAwayDay = day;
        int second = SocialFriendsRules.Bring(cast, cast.Length, day, out _, out _);
        pick &= second != first && second != -1 && !cast[second].Met;
        int later = SocialFriendsRules.Bring(cast, cast.Length, day + SocialFriendsRules.TurnedAwayDays, out _, out _);
        pick &= later == first;
        for (int i = 2; i < cast.Length; i++)
        {
            cast[i].TurnedAwayDay = day;
        }
        pick &= SocialFriendsRules.Bring(cast, cast.Length, day + 1, out _, out int none) == -1 && none == -1;
        Check(pick, "friends brought: the same person is not brought again after they were turned down, whoever the friend, and with everybody turned down nobody is brought");

        // The mix follows the people met: the next to be brought is of the sex that is fewer, and the cast's order alone never decides.
        for (int i = 0; i < cast.Length; i++)
        {
            cast[i].TurnedAwayDay = 0;
            cast[i].Met = i < 3;
            cast[i].Female = i >= 5;   // met: three men; to meet: two men then three women
        }
        int pickWoman = SocialFriendsRules.Bring(cast, cast.Length, 100, out bool wantWoman, out _);
        bool mix = wantWoman && pickWoman == 5 && cast[pickWoman].Female;
        for (int i = 0; i < cast.Length; i++)
        {
            cast[i].Met = i < 3 || i >= 6;   // met: two men and two women (Mom is family and is not counted); to meet: two men, then a woman
        }
        mix &= SocialFriendsRules.Bring(cast, cast.Length, 100, out bool tieWoman, out _) == 5 && tieWoman && SocialFriendsRules.Bring(cast, cast.Length, 101, out bool tieMan, out _) == 3 && !tieMan;
        Check(mix, "friends brought: with more men met a woman is brought although two men come first in the cast; on a tie it goes by the day");

        // A player who keeps saying no is not brought one sex: the people turned down count in the mix, and on a tie the sex turned down last is not repeated.
        for (int i = 0; i < cast.Length; i++)
        {
            cast[i].TurnedAwayDay = 0;
            cast[i].Met = i < 2;
            cast[i].Female = i % 2 == 1;   // Mom is family and the one met is a woman; to meet: men at 2, 4, 6 and women at 3, 5, 7
        }
        bool rotate = true;
        foreach (int when in new[] { 100, 101 })
        {
            for (int i = 0; i < cast.Length; i++)
            {
                cast[i].TurnedAwayDay = 0;
            }
            int at = SocialFriendsRules.Bring(cast, cast.Length, when, out bool due, out _);
            rotate &= at == 2 && !due;   // one woman met: a man is due
            cast[at].TurnedAwayDay = when;
            at = SocialFriendsRules.Bring(cast, cast.Length, when, out due, out _);
            rotate &= at == 3 && due;    // a man turned down: the tally is level and he is not repeated, on an even day and on an odd one
            cast[at].TurnedAwayDay = when;
            at = SocialFriendsRules.Bring(cast, cast.Length, when, out due, out _);
            rotate &= at == 4 && !due;   // a woman turned down too: two women to one man
            cast[at].TurnedAwayDay = when;
            at = SocialFriendsRules.Bring(cast, cast.Length, when, out due, out _);
            rotate &= at == 5 && due;
            at = SocialFriendsRules.Bring(cast, cast.Length, when + SocialFriendsRules.TurnedAwayDays, out due, out _);
            rotate &= at == 2 && !due;   // after the days the mix is of those met again
        }
        for (int i = 0; i < cast.Length; i++)
        {
            cast[i].TurnedAwayDay = i == 2 ? 100 : i == 3 ? 101 : i == 4 ? 99 : 0;   // two men and a woman turned down, the woman on the latest day
        }
        rotate &= SocialFriendsRules.Bring(cast, cast.Length, 102, out bool lastWoman, out _) == 6 && !lastWoman;   // level at two and two: not a woman again
        Check(rotate, "friends brought: somebody turned down counts in the mix, so a friend does not bring the same sex again after a no, and after the days it is of the people met");

        // The save: a turned down person is kept, a record from before it loads as it was.
        const string key = "reallife:social_friends";
        var data = new Dictionary<string, string>();
        SocialState.Load(data, 10, F29Year, F29Districts, 4321);
        SocialPerson p = SocialState.Get(4);
        string name = p.Name;
        p.TurnedAwayDay = 77;
        SocialState.Save(data);
        bool kept = data.TryGetValue(key, out string record) && record.Contains("|" + name + "|");
        SocialState.Load(data, 10, F29Year, F29Districts, 4321);
        kept &= SocialState.Get(4).TurnedAwayDay == 77 && SocialState.Get(0).TurnedAwayDay == 0;
        var old = new Dictionary<string, string>(data) { [key] = "1|0\n4|" + name + "|5|0|0|0|0|0" };
        SocialState.Load(old, 10, F29Year, F29Districts, 4321);
        kept &= SocialState.Get(4).TurnedAwayDay == 0;
        old[key] = "1|0\n4|" + name + "|5|0|0|0|0|0|-9";
        SocialState.Load(old, 10, F29Year, F29Districts, 4321);
        kept &= SocialState.Get(4).TurnedAwayDay == 0;
        Check(kept, "friends brought: the day somebody was turned down is saved and read back, a record from before it has none, and a damaged one is never negative");

        string meeting = ModSource(@"Social\SocialDirector.Meetings.cs"), meet = ModSource(@"Social\MeetScene.cs");
        string next = MemberText(meeting, "public static SocialPerson NextStranger()");
        string outcome = MemberText(meet, "private void Outcome(float now)"), giveUp = MemberText(meet, "private void GiveUp(float now)");
        Check(next.Contains("SocialFriendsRules.Bring(SocialState.People, SocialState.Count, SocialLife.Day, out bool woman, out int other)") && next.Contains("Newcomer(SocialOrigin.Street, woman ? 1 : 0)")
              && !next.Contains("p != null && !p.Met") && Occurs(outcome, "TurnedAway();") == 2 && giveUp.Contains("if (_step == Step.Offer)") && giveUp.Contains("TurnedAway();")
              && MemberText(meet, "private void TurnedAway()").Contains("if (_kind == Kind.Introduction)") && MemberText(meet, "private void TurnedAway()").Contains("_who.TurnedAwayDay = SocialLife.Day;"),
            "friends brought: a friend's pick goes through the rule, and brushing off the person brought, leaving without numbers or leaving the offer unanswered notes the day");
    }
}

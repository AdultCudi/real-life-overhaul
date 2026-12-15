using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Flare;

// The Flare giveaway (Scripts/Social/Flare, run with --wealth-give): its five sizes and what they cost, what the entrants do to the account (never more than quadruple it, a post that went
// badly gains nobody, a stingy prize is doubted), the one a week, the draw once, the replies that chase it, the rival tycoons' giveaway that is paid or is only a line, the save with the
// numbers a post's Arg carries, the sources and the texts. Every figure is the very code the game runs (FlareGiveRules, FlareLiveRules); the director's steps that touch the game are read
// as sources.
internal static partial class Program
{
    private static void WealthGive()
    {
        WealthGiveTableChecks();
        WealthGiveEffectChecks();
        WealthGiveDrawChecks();
        WealthGiveRivalChecks();
        WealthGiveReplyChecks();
        WealthGiveSaveChecks();
        WealthGiveSourceChecks();
        WealthGiveTextChecks();
    }

    private static FlarePost GivePost(int id, int day, int hour, int arg, int reach = 100, bool bad = false, FlareAuthor author = FlareAuthor.Player)
    {
        return new FlarePost
        {
            Id = id, Day = day, Hour = hour, Minute = 20, Author = author, Source = FlareSource.Life, Arg = arg, Reach = reach, Bad = bad, Seed = 1000 + id * 37
        };
    }

    // ---- 1: the sizes, their Args and what may be shown

    private static void WealthGiveTableChecks()
    {
        long[] pools = { 75, 500, 2500, 25000, 500000 };
        bool table = FlareGiveRules.Presets == 5 && FlareGiveRules.Winners.Length == 5 && FlareGiveRules.PrizeAtStart.Length == 5;
        for (int p = 1; p <= 5; p++)
        {
            table &= FlareGiveRules.Pool(p, PriceRules.Start) == pools[p - 1] && FlareGiveRules.Pool(p, PriceRules.Start) == FlareGiveRules.Winners[p - 1] * FlareGiveRules.Prize(p, PriceRules.Start);
        }
        Check(table && FlareGiveRules.Pool(0, 1000) == 0 && FlareGiveRules.Pool(6, 1000) == 0 && FlareGiveRules.Prize(-1, 1000) == 0, "giveaway: the five sizes are 3 x 25, 5 x 100, 10 x 250, 25 x 1,000 and 100 x 5,000, and the pool is always winners times prize");
        bool levels = true, rises = true;
        foreach (int level in new[] { 500, 800, 1000, 1500, 2000, 4000 })
        {
            long last = 0;
            for (int p = 1; p <= 5; p++)
            {
                long pool = FlareGiveRules.Pool(p, level);
                levels &= pool == FlareGiveRules.Winners[p - 1] * FlareGiveRules.Prize(p, level) && pool > 0;
                rises &= pool > last;
                last = pool;
            }
        }
        Check(levels && rises, "giveaway: at any price level the pool is winners times the prize at that level and each size is dearer than the one before");
        bool shown = FlareGiveRules.Shown(0, 1000) == 0 && FlareGiveRules.Shown(149, 1000) == 0 && FlareGiveRules.Shown(150, 1000) == 1 && FlareGiveRules.Shown(999, 1000) == 1
                     && FlareGiveRules.Shown(1000, 1000) == 2 && FlareGiveRules.Shown(1000000, 1000) == 5 && FlareGiveRules.Shown(999999, 1000) == 4;
        int before = 0;
        for (long spare = 0; spare <= 2100000; spare += 997)
        {
            int n = FlareGiveRules.Shown(spare, 1000);
            shown &= n >= before && (n == 0 || FlareGiveRules.Pool(n, 1000) * FlareGiveRules.SpareTimes <= spare) && (n == 5 || FlareGiveRules.Pool(n + 1, 1000) * FlareGiveRules.SpareTimes > spare);
            before = n;
        }
        Check(shown, "giveaway: a size is shown only when the spare cash is twice its pool, and the sizes shown are always those from the smallest up");
        bool args = true;
        for (int arg = -5; arg < 400; arg++)
        {
            bool giveaway = (arg >= 101 && arg <= 105) || (arg >= 201 && arg <= 205);
            args &= (FlareGiveRules.PresetOf(arg) > 0) == giveaway && FlareGiveRules.IsPending(arg) == (arg >= 101 && arg <= 105) && FlareGiveRules.IsDrawn(arg) == (arg >= 201 && arg <= 205);
            args &= !giveaway || arg / 10 >= 10;   // a friend's life topic is 0 to 16 (Arg / 10 of a post of a friend, and 0 to 7 of the topics a comment thread reads): never taken for one
        }
        FlarePost mine = GivePost(1, 3, 10, 102);
        Check(args && FlareGiveRules.IsGiveaway(mine) && FlareGiveRules.PresetOf(mine.Arg) == 2 && !FlareGiveRules.IsGiveaway(GivePost(2, 3, 10, 102, author: FlareAuthor.Friend))
              && !FlareGiveRules.IsGiveaway(GivePost(3, 3, 10, 7)) && !FlareGiveRules.IsGiveaway(null), "giveaway: a pending giveaway is Arg 101 to 105 and a drawn one 201 to 205, never a topic of a life post, and only the player's own post is one");
        FlarePost reply = GivePost(4, 3, 10, 102);
        reply.Source = FlareSource.Reply;
        Check(!FlareGiveRules.IsGiveaway(reply) && FlareGiveRules.TycoonGiveArg > FlareLiveRules.TycoonMoveArg + FlareLiveRules.TycoonMoves - 1 && FlareGiveRules.TycoonGiveArg > FlareLiveRules.TycoonLines
              && Enumerable.Range(1, 5).All(p => FlareGiveRules.IsTycoonGive(FlareGiveRules.TycoonArg(p))) && !FlareGiveRules.IsTycoonGive(FlareLiveRules.TycoonMoveArg + 10) && !FlareGiveRules.IsTycoonGive(2),
            "giveaway: a rival's giveaway post has an Arg above the moves and everyday lines, and none of those reads as one");
    }

    // ---- 2: what the entrants do to the account

    private static void WealthGiveEffectChecks()
    {
        bool cap = true, entrantsOk = true, bad = true, same = true, shape = true;
        foreach (int followers in new[] { 0, 1, 5, 130, 500, 5000, 100000, 10000000 })
        {
            foreach (int reach in new[] { 0, 1, 40, 500, 5000, 50000 })
            {
                foreach (int level in new[] { 500, 1000, 2000, 4000 })
                {
                    for (int preset = 1; preset <= 5; preset++)
                    {
                        GiveEffect e = FlareGiveRules.Effects(preset, level, reach, followers, false), again = FlareGiveRules.Effects(preset, level, reach, followers, false);
                        GiveEffect b = FlareGiveRules.Effects(preset, level, reach, followers, true);
                        cap &= e.Followers >= 0 && e.Followers <= 3L * followers + 100;   // (the words of the design, not the constants)
                        entrantsOk &= e.Entrants <= FlareGiveRules.EntrantsMost && e.Entrants >= Math.Min(reach, FlareGiveRules.EntrantsMost) && e.Strangers >= 0 && e.Likes >= 0;
                        shape &= e.Pool == FlareGiveRules.Pool(preset, level) && e.Preset == preset && e.Followers <= e.Entrants * FlareGiveRules.EntryShare / 1000 + 1;
                        bad &= b.Followers == 0 && b.Entrants == e.Entrants && b.Pool == e.Pool;
                        same &= e.Followers == again.Followers && e.Entrants == again.Entrants && e.Stingy == again.Stingy;
                    }
                }
            }
        }
        Check(cap, "giveaway: new followers never pass three times the account's followers plus a hundred, for any account, reach, size and price level");
        Check(entrantsOk && shape, "giveaway: entrants never pass 20,000 and are at least the post's own reach, and the pool is what the size costs");
        Check(bad, "giveaway: a post that went down badly gains nobody, though the prize is spent and the crowd still sees it");
        Check(same, "giveaway: the same account and post give the same result every time");
        GiveEffect small = FlareGiveRules.Effects(1, 1000, 39, 130, false), big = FlareGiveRules.Effects(5, 1000, 3000, 1000, false), none = FlareGiveRules.Effects(0, 1000, 100, 100, false);
        Check(small.Entrants == 48 && small.Followers == 13 && big.Entrants == 20000 && big.Followers == 3100 && none.Pool == 0 && none.Followers == 0 && none.Preset == 0 && FlareGiveRules.Effects(6, 1000, 100, 100, false).Preset == 0,
            "giveaway: the smallest size at 130 followers brings about 13, the biggest is held to 20,000 entrants and the cap, and no size is no effect");
        GiveEffect wide = FlareGiveRules.Effects(1, 1000, 300, 5000, false), narrow = FlareGiveRules.Effects(1, 1000, 50, 5000, false), other = FlareGiveRules.Effects(2, 1000, 300, 5000, false);
        long plain = (long)wide.Entrants * 400 / 1000 * 700 / 1000;
        Check(wide.Stingy && wide.Followers == plain - plain * 200 / 1000 && !narrow.Stingy && !other.Stingy && narrow.Followers == (long)narrow.Entrants * 400 / 1000 * 700 / 1000,
            "giveaway: a small prize in front of a wide crowd is stingy and a fifth of those who followed back out, and no other size or crowd is");
        bool grows = true;
        for (int preset = 1; preset < 5; preset++)
        {
            grows &= FlareGiveRules.Effects(preset + 1, 1000, 200, 1000000, false).Entrants >= FlareGiveRules.Effects(preset, 1000, 200, 1000000, false).Entrants;
        }
        Check(grows, "giveaway: a bigger prize draws at least as many entrants");
        int day = 40;
        var posts = new List<FlarePost> { GivePost(1, 10, 9, 0), GivePost(2, 20, 9, 7), GivePost(3, 30, 9, 103, author: FlareAuthor.Friend) };
        bool week = FlareGiveRules.DaysLeft(posts, day) == 0 && FlareGiveRules.DaysLeft(null, day) == 0;
        posts.Add(GivePost(4, 33, 9, 102));
        for (int d = 33; d <= 45; d++)
        {
            int left = FlareGiveRules.DaysLeft(posts, d);
            week &= d >= 40 ? left == 0 : left == 40 - d;
        }
        posts[3].Arg = 204;   // drawn, still one of the week's
        week &= FlareGiveRules.DaysLeft(posts, 35) == 5;
        Check(week, "giveaway: one a week, counted from the player's last, drawn or not, and nobody else's post or an ordinary post counts");
    }

    // ---- 3: the draw

    private static void WealthGiveDrawChecks()
    {
        FlarePost p = GivePost(7, 20, 13, 103);
        long at = p.At;
        bool due = !FlareGiveRules.DrawDue(p, at, 20) && !FlareGiveRules.DrawDue(p, at + 359, 20) && FlareGiveRules.DrawDue(p, at + 360, 20) && FlareGiveRules.DrawDue(p, at + 3000, 22)
                   && FlareGiveRules.DrawDue(p, at + 4000, 23) && !FlareGiveRules.DrawDue(p, at + 6000, 24);
        p.Arg = FlareGiveRules.DrawnArg + 3;
        due &= !FlareGiveRules.DrawDue(p, at + 400, 20) && !FlareGiveRules.DrawDue(GivePost(8, 20, 13, 3), at + 400, 20) && !FlareGiveRules.DrawDue(GivePost(9, 20, 13, 103, author: FlareAuthor.Friend), at + 400, 20)
               && !FlareGiveRules.DrawDue(null, at + 400, 20);
        Check(due, "giveaway: a pending giveaway is drawn six hours after it went up, once (a drawn one is no longer due), and an old one, an ordinary post and a friend's are never");
        int bots = 0;
        bool fakes = true;
        for (int id = 1; id <= 10000; id++)
        {
            bots += FlareGiveRules.Bots(77, id) ? 1 : 0;
            fakes &= FlareGiveRules.Bots(77, id) == FlareGiveRules.Bots(77, id);
        }
        foreach (int winners in new[] { 3, 5, 10, 25, 100 })
        {
            int f = FlareGiveRules.Fakes(winners);
            fakes &= f >= 1 && f < winners && f == Math.Max(1, winners / 5);
        }
        Check(bots >= 1500 && bots <= 1850 && fakes, "giveaway: bots take a part of about one giveaway in six, by the post alone, and the fakes are a fifth of the winners, never all of them (" + bots + " of 10,000)");
        bool friend = FlareGiveRules.FriendChance(3, 48) == 62 && FlareGiveRules.FriendChance(100, 20000) == 50 && FlareGiveRules.FriendChance(3, 3) == 900 && FlareGiveRules.FriendChance(5, 0) == 900;
        for (int w = 1; w <= 100; w += 7)
        {
            for (int entrants = 0; entrants <= 25000; entrants += 311)
            {
                int c = FlareGiveRules.FriendChance(w, entrants);
                friend &= c >= 50 && c <= 900;
            }
        }
        Check(friend && FlareGiveRules.FriendAge >= 21 && FlareGiveRules.FriendAffection == 2, "giveaway: a friend who liked it wins by the share of entrants who win, held to five in a hundred at least and ninety at most, and only a grown one");
        long level1 = FlareGiveRules.Pool(5, 1000), level2 = FlareGiveRules.Pool(5, 2000);
        Check(FlareGiveRules.Showy(FlareGiveRules.Pool(4, 1000), 1000) == false && FlareGiveRules.Showy(FlareGiveRules.Pool(5, 1000), 1000) && FlareGiveRules.Showy(50000, 1000) && !FlareGiveRules.Showy(49999, 1000)
              && FlareGiveRules.Showy(100000, 2000) && !FlareGiveRules.Showy(99999, 2000) && level2 == 2 * level1, "giveaway: only a pool of 50,000 or more at the start's prices is talked about as showing off");
    }

    // ---- 4: the rivals

    private static void WealthGiveRivalChecks()
    {
        bool preset = FlareGiveRules.TycoonPreset(40000000, 1000000000, 1000) == 3 && FlareGiveRules.TycoonPreset(60000000, 1000000000, 1000) == 4 && FlareGiveRules.TycoonPreset(90000000, 1000000000, 1000) == 4
                      && FlareGiveRules.TycoonPreset(5000000, 1000000000, 1000) == 3 && FlareGiveRules.TycoonPreset(4000000, 1000000000, 1000) == 0 && FlareGiveRules.TycoonPreset(0, 1000000000, 1000) == 0
                      && FlareGiveRules.TycoonPreset(60000000, 2000, 1000) == 0 && FlareGiveRules.TycoonPreset(60000000, 2500, 1000) == 3 && FlareGiveRules.TycoonPreset(60000000, 25000, 1000) == 4;
        bool never = true;
        foreach (long worth in new long[] { 1, 1000000, 40000000, 1000000000, 100000000000L, 4000000000000L })
        {
            foreach (long spare in new long[] { 0, 1000, 5000, 30000, 1000000, 500000000 })
            {
                foreach (int level in new[] { 500, 1000, 2000, 4000 })
                {
                    int sized = FlareGiveRules.TycoonPreset(worth, spare, level);
                    never &= (sized == 0 || (sized >= 3 && sized <= 4)) && (sized == 0 || FlareGiveRules.Pool(sized, level) <= spare) && (sized == 0 || FlareGiveRules.Pool(sized, level) * 10000 <= worth * 5);
                }
            }
        }
        Check(preset && never, "giveaway: a rival gives size 3 or 4 only, the largest whose pool is at most five in ten thousand of their worth and no more than they can spare, and never size 5");
        Check(FlareGiveRules.TycoonSettled(33, 2500, 2500, 1) == 33 && FlareGiveRules.TycoonSettled(33, 2499, 2500, 1) == 1 && FlareGiveRules.TycoonSettled(34, 0, 25000, 2) == 2 && FlareGiveRules.TycoonSettled(33, 0, 0, 1) == 1
              && FlareGiveRules.TycoonSettled(34, 30000, 25000, 0) == 34, "giveaway: a rival's post claims a giveaway only when the whole pool was paid, and is an ordinary line otherwise");
        FlareFile f = FlareRules.Open(4242, 0, 0, 50);
        var tycoons = new List<FlareTycoon>
        {
            new FlareTycoon { Index = 0, Name = "A", Worth = 40000000, Spare = 3000000 }, new FlareTycoon { Index = 1, Name = "B", Worth = 60000000, Spare = 3000000 },
            new FlareTycoon { Index = 2, Name = "C", Worth = 90000000, Spare = 3000000 }
        };
        int posts = 0, gives = 0, ordinary = 0, golden = 0;
        bool shaped = true, moves = true, plainOnes = true;
        for (int day = 1; day <= 6000; day++)
        {
            FlarePost post = FlareLiveRules.TycoonPost(f, tycoons, day, 1000);
            FlarePost again = FlareLiveRules.TycoonPost(f, tycoons, day, 1000);
            if (post == null)
            {
                moves &= again == null;
                continue;
            }
            posts++;
            shaped &= again != null && again.Arg == post.Arg && again.Name == post.Name;
            if (FlareGiveRules.IsTycoonGive(post.Arg))
            {
                gives++;
                int size = post.Arg - FlareGiveRules.TycoonGiveArg;
                shaped &= size >= 3 && size <= 4 && post.Author == FlareAuthor.Tycoon && post.Who >= 0 && post.Who < FlareLiveRules.TycoonVoices;
            }
            else
            {
                ordinary++;
                golden += post.Arg == FlareRules.Roll(FlareLiveRules.CitySeed(f), day, 951) % FlareLiveRules.TycoonLines ? 1 : 0;
            }
        }
        // (the second call of each day took an id too: the posts are not kept, so the file's counter is all that moved)
        double share = posts > 0 ? gives * 1000.0 / posts : 0;
        Check(posts > 1800 && shaped && moves && share >= 40 && share <= 130, "giveaway: a rival gives on about 8 in 100 of the days they post (" + gives + " of " + posts + "), only sizes 3 and 4, the same every time");
        Check(ordinary > 1500 && golden == ordinary, "giveaway: every other post of a rival is the line it was before (" + golden + " of " + ordinary + ")");
        var poor = new List<FlareTycoon> { new FlareTycoon { Index = 0, Name = "A", Worth = 0, Spare = 0 }, new FlareTycoon { Index = 1, Name = "B", Worth = 60000000, Spare = 0 },
            new FlareTycoon { Index = 2, Name = "C", Worth = 3000000, Spare = 90000000 } };
        bool none = true;
        for (int day = 1; day <= 4000; day++)
        {
            FlarePost post = FlareLiveRules.TycoonPost(f, poor, day, 1000);
            none &= post == null || !FlareGiveRules.IsTycoonGive(post.Arg);
        }
        var news = new List<FlareTycoon> { new FlareTycoon { Index = 0, Name = "A", Worth = 60000000, Spare = 3000000, Move = 2 } };
        bool talk = true;
        for (int day = 1; day <= 4000; day++)
        {
            FlarePost post = FlareLiveRules.TycoonPost(f, news, day, 1000);
            talk &= post == null || post.Arg == FlareLiveRules.TycoonMoveArg + 2;
        }
        Check(none && talk, "giveaway: a rival who cannot spare it, or is worth too little, or has a move to announce, never gives (the move is said as it was)");
    }

    // ---- 5: the replies

    private static void WealthGiveReplyChecks()
    {
        var kinds = new Dictionary<FlareReplyKind, int>();
        FlarePost post = GivePost(11, 5, 10, 102, 400);
        for (int roll = 0; roll < 1000; roll++)
        {
            FlareReplyKind k = FlareLiveRules.ReplyKindOf(post, roll);
            kinds[k] = (kinds.TryGetValue(k, out int n) ? n : 0) + 1;
        }
        bool chase = kinds.Keys.All(k => k == FlareReplyKind.Chase || k == FlareReplyKind.Love) && kinds[FlareReplyKind.Chase] == 850;
        FlarePost stingy = GivePost(12, 5, 10, 101, 400);
        int doubt = Enumerable.Range(0, 1000).Count(r => FlareLiveRules.ReplyKindOf(stingy, r) == FlareReplyKind.Doubt);
        FlarePost smallCrowd = GivePost(13, 5, 10, 101, 50);
        bool angry = Enumerable.Range(0, 1000).All(r => FlareLiveRules.ReplyKindOf(GivePost(14, 5, 10, 102, 400, bad: true), r) == (r < 800 ? FlareReplyKind.Angry : FlareReplyKind.Doubt));
        bool plain = Enumerable.Range(0, 1000).All(r => FlareLiveRules.ReplyKindOf(GivePost(15, 5, 10, 0, 100), r) == (r < 350 ? FlareReplyKind.Love : r < 700 ? FlareReplyKind.Agree : FlareReplyKind.Question));
        Check(chase && doubt == 700 && angry && plain && Enumerable.Range(0, 1000).All(r => FlareLiveRules.ReplyKindOf(smallCrowd, r) != FlareReplyKind.Doubt),
            "giveaway: people chase a giveaway, a stingy prize in front of a crowd is doubted by most, a bad post is still pilled on, and an ordinary post is answered as it was");
        FlareFile f = FlareRules.Open(9, 0, 0, 50);
        bool counts = true;
        foreach (int reach in new[] { 0, 1, 100, 500, 899, 900, 2400, 5000, 20000 })
        {
            int before = f.Posts.Count;
            FlarePost g = GivePost(100 + reach % 97, 6, 12, 103, reach);
            int made = FlareLiveRules.CityReplies(f, g, null);
            counts &= made == FlareGiveRules.Replies(reach) && made >= 3 && made <= 12 && f.Posts.Count == before + made;
            FlarePost o = GivePost(300 + reach % 97, 6, 12, 0, reach);
            counts &= FlareLiveRules.CityReplies(f, o, null) <= 5;
        }
        bool replyKinds = f.Posts.Where(r => r.Source == FlareSource.Reply && r.Author == FlareAuthor.Citizen).All(r => r.Arg >= 0 && r.Arg <= (int)FlareReplyKind.Chase);
        Check(counts && replyKinds && FlareGiveRules.Replies(0) == 3 && FlareGiveRules.Replies(900) == 5 && FlareGiveRules.Replies(100000) == 12 && (int)FlareReplyKind.Chase == 7 && Enum.GetValues(typeof(FlareReplyKind)).Length == 8,
            "giveaway: the city answers a giveaway with three to twelve replies by how wide it was seen, and an ordinary post with at most five, as before");
        string rows = ModSource(@"Social\Flare\FlareText.Live.cs");
        int from = rows.IndexOf("CitizenReplyKeys =", StringComparison.Ordinal), upTo = rows.IndexOf("};", from, StringComparison.Ordinal);
        string block = rows.Substring(from, upTo - from);
        Check(CountOfText(block, "new[]") == Enum.GetValues(typeof(FlareReplyKind)).Length && CountOfText(block, "reallife_wealth_give_chase_") == 6 && rows.IndexOf("IsTycoonGive(p.Arg)", StringComparison.Ordinal)
              < rows.IndexOf("p.Arg >= FlareLiveRules.TycoonMoveArg ? Fill(Of(TycoonMoveKeys", StringComparison.Ordinal),
            "giveaway: the reply words have a row for every kind of reply, six lines for the chase, and a rival's giveaway is worded before the moves' lines are looked at");
        string map = ModSource(@"Social\Flare\FlareTextsMap.cs");
        Check(map.Contains("kind == FlareReplyKind.Chase") && map.IndexOf("FlareReplyKind.Chase", StringComparison.Ordinal) < map.IndexOf("bool v3 = data >= TextIntents.DataV3;", StringComparison.Ordinal),
            "giveaway: the chase keeps its written lines, as a pile-on does");
    }

    // ---- 6: the save

    private static void WealthGiveSaveChecks()
    {
        FlareFile f = FlareRules.Open(31, 0, 0, 50);
        f.Posts.Add(GivePost(40, 5, 10, 102));
        f.Posts.Add(GivePost(41, 6, 11, 203));
        f.Posts.Add(GivePost(42, 6, 12, 5));
        var tycoon = GivePost(43, 7, 9, 34, 20000, author: FlareAuthor.Tycoon);
        tycoon.Source = FlareSource.BusinessPost;
        f.Posts.Add(tycoon);
        var chase = GivePost(44, 5, 10, 7, 30, author: FlareAuthor.Citizen);
        chase.Source = FlareSource.Reply;
        chase.ReplyTo = 40;
        f.Posts.Add(chase);
        f.NextId = 90;
        string account = FlareStore.WriteAccount(f), written = FlareStore.WritePosts(f);
        FlareFile back = FlareStore.Read(account, written);
        FlarePost a = back.Post(40), b = back.Post(41), c = back.Post(42), t = back.Post(43), r = back.Post(44);
        Check(a != null && b != null && c != null && t != null && r != null && a.Arg == 102 && b.Arg == 203 && c.Arg == 5 && t.Arg == 34 && r.Arg == 7 && FlareGiveRules.IsGiveaway(a) && FlareGiveRules.IsGiveaway(b)
              && !FlareGiveRules.IsGiveaway(c) && FlareStore.WritePosts(back) == written, "giveaway save: a pending, a drawn and an ordinary post, a rival's giveaway and a chasing reply come back as they were and are written the same");
        FlareFile old = FlareStore.Read(account, FlareStore.WritePosts(FlareRules.Open(31, 0, 0, 50)));
        Check(old.Posts.Count == 0 && FlareGiveRules.DaysLeft(old.Posts, 10) == 0, "giveaway save: an account from before has no giveaway, and may post one at once");
    }

    // ---- 7: the sources

    private static void WealthGiveSourceChecks()
    {
        string[] free = { @"Social\Flare\FlareGiveRules.cs" };
        bool gameFree = free.All(file =>
        {
            string t = ModSource(file);
            return t.Length > 0 && !t.Contains("UnityEngine") && !t.Contains("System.Random") && !t.Contains("DateTime") && !t.Contains("GetHashCode") && !t.Contains("Random.") && !t.Contains("Environment.TickCount");
        });
        Check(gameFree, "giveaway sources: the rules are game-free and draw only from the save's seed through the one roll");
        string[] own = { @"Social\Flare\FlareGiveRules.cs", @"Social\Flare\FlareDirector.Giveaway.cs", @"Social\Flare\FlareBridges.Give.cs", @"Social\Flare\FlareGiveGuide.cs", @"Wiring\Wiring.WealthFlareLinks.cs" };
        bool clean = true, narrow = true;
        foreach (string file in own.Concat(new[] { @"Social\Flare\FlareDirector.Posting.cs", @"Social\Flare\FlareDirector.Live.cs", @"Ui\Flare\FlareScreen.Compose.cs", @"Social\Flare\FlareApp.Compose.cs" }))
        {
            string text = ModSource(file);
            clean &= text.Length > 0 && !text.Contains("TODO") && !text.Contains("NotImplemented") && !text.Contains("FindObjectsByType") && !text.Contains("GameManager.ChangeMoney") && !text.Contains("Update()");
            narrow &= !text.Split('\n').Any(l => l.TrimEnd('\r').Length > 200);
        }
        Check(clean && narrow, "giveaway sources: the giveaway's files have no stub, no per-frame code, no scene search, no money booked outside Flare's one call and no line over 200 columns");
        string posting = ModSource(@"Social\Flare\FlareDirector.Posting.cs");
        int pay = posting.IndexOf("!PayGiveaway(give, out pool, out why)", StringComparison.Ordinal), built = posting.IndexOf("p = Built(c, day, minute, out why);", StringComparison.Ordinal);
        int up = posting.IndexOf("GiveawayUp(p, give);", StringComparison.Ordinal), heard = posting.IndexOf("CityPlayerPost(p);", StringComparison.Ordinal), post = posting.IndexOf("FlareRules.Post(_file, d, tone", StringComparison.Ordinal);
        Check(pay > 0 && built > pay && post > 0 && up > post && heard > up && posting.Contains("PutGiveawayBack(pool, firstId);") && CountOfText(posting, "PutGiveawayBack(") == 2 && posting.Contains("GiveWords(give)")
              && posting.Contains("FlareGiveRules.IsGiveaway(p) ? \"giveaway\" : null") && posting.Contains("Arg = give > 0 ? FlareGiveRules.GiveArg + give : c.Arg"),
            "giveaway sources: the pool is taken before the post is made and put back if it never went up, the entrants count right after the account's own rules and before the residents hear it, and the post has its tag and words");
        string game = ModSource(@"Social\Flare\FlareGame.cs");
        Check(game.Contains("BizBooks.Book(-(float)amount, new TransactionInfo(GiveawayKey), null, null, force: false, showNotification: false)") && game.Contains("amount > Spare || amount > int.MaxValue / 2")
              && game.Contains("FlareBridges.Ask(FlareBridges.Reserved, 0L)") && game.Contains("reallife_transaction_wealth_giveaway") && game.Contains("ResetGive();"),
            "giveaway sources: the prizes leave the account through the one booking call, from the cash over the investors' floor only, and come back whole if the post fails");
        string director = ModSource(@"Social\Flare\FlareDirector.Giveaway.cs");
        Check(director.Contains("Running && Settings.Wealth && Settings.WealthGiveaway && !Following && CityOn") && director.Contains("if (!GiveOn || _file == null)") && director.Contains("FlareRules.Counts(_file, day)")
              && director.Contains("FlareGiveRules.DaysLeft(_file.Posts, day) > 0") && director.Contains("FlareGiveRules.SpareTimes > FlareGame.Spare") && CountOfText(director, "Meta.Dev.Verbose") >= 2
              && director.Contains("Flare check (a giveaway goes up)") && director.Contains("Flare check (a giveaway is drawn)") && director.Contains("Flare check (a rival's giveaway)"),
            "giveaway sources: with the option off, a guest of a session or the residents off there is no giveaway, no draw and no pay, and the post, the draw and the rival's each write a check line");
        string live = ModSource(@"Social\Flare\FlareDirector.Live.cs"), steps = ModSource(@"Social\Flare\FlareHourSteps.cs");
        int outStep = live.IndexOf("step == FlareHourSteps.Out", StringComparison.Ordinal), unread = live.IndexOf("step == FlareHourSteps.Unread", StringComparison.Ordinal), draws = live.IndexOf("Draws(day, hour);", StringComparison.Ordinal);
        Check(draws > outStep && draws < unread && steps.Contains("public const int Steps = 6;") && live.Contains("FlareLiveRules.TycoonPost(_file, _tycoonsIn, day, Prices.Level)")
              && live.IndexOf("TycoonGave(p, day);", StringComparison.Ordinal) < live.IndexOf("_file.Posts.Add(p);", live.IndexOf("TycoonGave(p, day);", StringComparison.Ordinal), StringComparison.Ordinal),
            "giveaway sources: the draw is in the hour's existing step for the posts going out (no seventh step) and a rival's pool is paid before their post is kept");
        string wiring = ModSource(@"Wiring\Wiring.cs"), links = ModSource(@"Wiring\Wiring.WealthFlareLinks.cs");
        int at = links.IndexOf("internal static void Connect()", StringComparison.Ordinal), until = links.IndexOf("internal static void Disconnect()", StringComparison.Ordinal);
        string connect = links.Substring(at, until - at), disconnect = links.Substring(until, 500);
        bool symmetric = Regex.Matches(connect, @"(FlareBridges\.\w+) = ").Cast<Match>().All(m => disconnect.Contains(m.Groups[1].Value + " = null"));
        Check(symmetric && Regex.Matches(connect, @"FlareBridges\.\w+ = ").Count == 4 && CountOfText(links, "catch (Exception e)") >= 4 && links.Contains("Settings.Wealth && Settings.WealthGiveaway")
              && wiring.IndexOf("WealthFlareLinks.Connect", StringComparison.Ordinal) > wiring.IndexOf("GivingLinks.Connect", StringComparison.Ordinal)
              && wiring.IndexOf("WealthFlareLinks.Connect", StringComparison.Ordinal) > wiring.IndexOf("FlareLinks.Connect", StringComparison.Ordinal)
              && wiring.IndexOf("WealthFlareLinks.Disconnect", StringComparison.Ordinal) < wiring.IndexOf("GivingLinks.Disconnect", StringComparison.Ordinal) && links.Contains("GivingLinks.Reserved()")
              && links.Contains("GivingBridges.RivalPay(index, pool)"), "giveaway sources: every delegate set at connect is put back at disconnect, each reads its option on every call, each has its fault catch, and the order of the steps keeps Giving's floor");
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs");
        Check(settings.Contains("WealthGiveawayId = \"wealth_giveaway\"") && settings.Contains("WealthGiveaway = Bool(modId, WealthGiveawayId, WealthGiveaway)") && settings.Contains("public static bool WealthGiveaway = true;")
              && mod.Contains("Flare.FlareGiveOptions.AddFlareGive(o)") && ModSource(@"Meta\FeatureList.cs").Contains("Flare.FlareGiveGuide.Register();") && ModSource(@"Meta\FeatureCities.cs").Contains("new Line(\"wealth_giveaway\"")
              && tree.Contains("S(\"wealthgive\").For(\"wealth_giveaway\").Need(\"wealth\", \"social_media\").Opt(\"wealth_giveaway\", \"living_population\", \"living_flare\")"),
            "giveaway sources: the option is on by default, needs wealth and Flare, and has its owner, its entry in the feature list, its city line and its row on the options page");
        string kit = ModSource(@"Ui\Flare\FlareScreen.Compose.cs"), sheet = ModSource(@"Ui\Flare\FlareScreen.Sheet.cs"), old = ModSource(@"Social\Flare\FlareApp.Compose.cs"), face = ModSource(@"Ui\Flare\FlareFace.Sheet.cs");
        var groups = new List<int>();
        foreach (string file in Directory.GetFiles(System.IO.Path.GetDirectoryName(WealthPath(@"Ui\Flare\FlareScreen.Compose.cs")), "FlareScreen*.cs"))
        {
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\bGroup[A-Za-z]+ = (\d+)"))
            {
                groups.Add(int.Parse(m.Groups[1].Value));
            }
        }
        Check(kit.Contains("GroupGive = 23") && groups.Count(g => g == 23) == 1 && groups.Distinct().Count() == groups.Count && face.Contains("GroupStride = 16") && FlareGiveRules.Presets + 1 <= 16
              && kit.Contains("_compose.Give = _kind == KindLife && _promote == 0 ? _give : 0;") && kit.Contains("case GroupGive:") && kit.Contains("&& _give == 0") && sheet.Contains("_compose.Give == 0")
              && kit.Contains("GiveGroup(groups, chips, chosen);"), "giveaway sources: the kit's sheet has its own group id (23, unique, six chips of sixteen), writes the choice into the compose, and posts with no typed words");
        Check(old.Contains("y = Giveaway(c, y, width);") && old.IndexOf("y = Tags(file, c, y, width);", StringComparison.Ordinal) < old.IndexOf("y = Giveaway(c, y, width);", StringComparison.Ordinal) && old.Contains("_director.GiveWhy(c)")
              && old.Contains("_compose.Give = 0;"), "giveaway sources: the old Flare's sheet has the same chips, line and refusal after the tags");
        Check(!AnyGiveSourceSays("escort"), "giveaway sources: no text, key, comment or doc of the giveaway uses the word the coordinator ruled out");
    }

    private static bool AnyGiveSourceSays(string word)
    {
        string[] files = { @"Social\Flare\FlareGiveRules.cs", @"Social\Flare\FlareDirector.Giveaway.cs", @"Social\Flare\FlareBridges.Give.cs", @"Social\Flare\FlareGiveGuide.cs", @"Wiring\Wiring.WealthFlareLinks.cs" };
        if (files.Any(f => ModSource(f).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0))
        {
            return true;
        }
        foreach (KeyValuePair<string, string> pair in LocaleFile("en"))
        {
            if (pair.Key.Contains("wealth_give") && (pair.Key + pair.Value).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }
        string doc = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\wealth.md"));
        return File.Exists(doc) && File.ReadAllText(doc).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // ---- 8: the texts and the option

    private static void WealthGiveTextChecks()
    {
        string[] sources = { @"Social\Flare\FlareDirector.Giveaway.cs", @"Social\Flare\FlareGiveGuide.cs", @"Social\Flare\FlareGame.cs", @"Wiring\Wiring.WealthFlareLinks.cs", @"Social\Flare\FlareText.Live.cs" };
        var keys = new HashSet<string>();
        foreach (string source in sources)
        {
            foreach (Match m in Regex.Matches(ModSource(source), "\"(reallife_(?:wealth_give|wealth_tycoon_give|transaction_wealth_giveaway|guide_wealth_give|meta_title_wealth_giveaway|opt_sec_wealthgive|opt_tip_wealth_giveaway)[a-z0-9_]*)\""))
            {
                keys.Add(m.Groups[1].Value);
            }
        }
        Dictionary<string, string> en = LocaleFile("en");
        List<string> lacking = keys.Where(k => !en.TryGetValue(k, out string v) || string.IsNullOrWhiteSpace(v)).ToList();
        Check(keys.Count >= 40 && lacking.Count == 0, "giveaway texts: all " + keys.Count + " keys are in English (" + (lacking.Count > 0 ? lacking[0] : "none missing") + ")");
        List<string> marks = keys.Where(k => en.TryGetValue(k, out string v) && (v.Contains("!") || v.Contains("—") || v.Contains("–") || v.Contains(" - ") || v.Contains(";"))).ToList();
        Check(marks.Count == 0, "giveaway texts: no exclamation mark, dash or semicolon (" + string.Join(", ", marks.Take(3)) + ")");
        List<string> tooLong = keys.Where(k => !k.StartsWith("reallife_guide_wealth", StringComparison.Ordinal) && en.TryGetValue(k, out string v) && v.Length > 240).ToList();
        Check(tooLong.Count == 0, "giveaway texts: no notice or line is over 240 characters (" + string.Join(", ", tooLong.Take(3)) + ")");
        Check(en.ContainsKey("reallife_transaction_wealth_giveaway") && en.ContainsKey("reallife_transaction_wealth_giveaway_label"), "giveaway texts: the prizes' transaction has its label");
        string label = en["reallife_wealth_give_enabled"], tip = en["reallife_opt_tip_wealth_giveaway"];
        Check(label.Split(' ').Length <= 9 && label.Length <= 60 && tip.Split(' ').Length <= 32 && tip.Length <= 190 && !new[] { "tier", "pool", "feature", "toggle", "bridge" }.Any(b => (label + " " + tip).ToLowerInvariant().Contains(b)),
            "giveaway texts: the option's label is at most 9 words and 60 characters, its tip at most 32 words and 190, and neither uses a banned word");
        string[] tests = { "reallife_wealth_give_test_btn_post", "reallife_wealth_give_test_btn_rival" };
        Check(tests.All(k => en[k].Split(' ').Length <= 13 && en[k].Length <= 80), "giveaway texts: every test button is at most 13 words and 80 characters");
        var fills = new Dictionary<string, string[]>
        {
            { "reallife_wealth_give_chip", new[] { "prize", "winners" } }, { "reallife_wealth_give_cost", new[] { "entrants", "followers", "cost" } }, { "reallife_wealth_give_wait_days", new[] { "days" } },
            { "reallife_wealth_give_counted_line", new[] { "count" } }, { "reallife_wealth_give_poor", new[] { "cost", "spare" } }, { "reallife_wealth_give_text", new[] { "prize", "winners" } },
            { "reallife_wealth_give_drawn", new[] { "count", "followers", "prize" } }, { "reallife_wealth_give_drawn_friend", new[] { "count", "followers", "friend", "prize" } },
            { "reallife_wealth_give_drawn_bots", new[] { "fakes", "followers", "prize", "real", "winners" } }, { "reallife_wealth_give_friend_won_0", new[] { "prize" } },
            { "reallife_wealth_give_friend_won_1", new[] { "prize" } }, { "reallife_wealth_give_friend_won_2", new[] { "prize" } }, { "reallife_wealth_give_test_refused", new[] { "why" } },
            { "reallife_wealth_give_test_no_spare", new[] { "name" } }, { "reallife_wealth_give_test_rival", new[] { "name" } }
        };
        for (int voice = 0; voice < 3; voice++)
        {
            for (int line = 0; line < 3; line++)
            {
                fills["reallife_wealth_tycoon_give_" + voice + "_" + line] = new[] { "prize", "winners" };
            }
        }
        var wrong = new List<string>();
        foreach (string code in ModLanguages.All)
        {
            Dictionary<string, string> words = LocaleFile(code);
            foreach (KeyValuePair<string, string[]> fill in fills)
            {
                if (!words.TryGetValue(fill.Key, out string text))
                {
                    continue;   // a language that has not the key yet reads it in English
                }
                string[] names = Regex.Matches(text, "\\{([a-z_]+)\\}").Cast<Match>().Select(x => x.Groups[1].Value).Distinct().OrderBy(x => x).ToArray();
                if (!names.SequenceEqual(fill.Value.OrderBy(x => x)))
                {
                    wrong.Add(code + ":" + fill.Key);
                }
            }
        }
        Check(wrong.Count == 0, "giveaway texts: each line's names are the ones the code fills, in every language that has it (" + string.Join(", ", wrong.Take(3)) + ")");
        var chase = Enumerable.Range(0, 6).Select(i => en["reallife_wealth_give_chase_" + i]).ToList();
        var rivals = Enumerable.Range(0, 9).Select(i => en["reallife_wealth_tycoon_give_" + i / 3 + "_" + i % 3]).ToList();
        Check(chase.Distinct().Count() == 6 && rivals.Distinct().Count() == 9 && ModSource(@"Social\Flare\FlareText.Live.cs").Contains("reallife_wealth_tycoon_give_2_2"),
            "giveaway texts: six lines chase a giveaway, each rival has three of their own, and every one is different");
        string page = en["reallife_guide_wealth_give"], guide = ModSource(@"Social\Flare\FlareGiveGuide.cs");
        List<string> asked = Regex.Matches(page, "\\{(give_[a-z_]+)\\}").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
        Check(asked.Count >= 12 && asked.All(a => guide.Contains(".Fact(\"" + a + "\"")), "giveaway texts: every fact the Guide page asks for is filled by the entry (" + asked.Count + ")");
        Check(Regex.Matches(page, "<b>").Count == Regex.Matches(page, "</b>").Count && !page.Contains("!") && guide.Contains("reallife_guide_wealth_give") && guide.Contains("reallife_wealth_give_test_btn_rival"),
            "giveaway texts: the Guide page's bold marks are paired and the entry names the page and the tests");
    }
}

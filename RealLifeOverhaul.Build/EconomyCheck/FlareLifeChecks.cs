using System;
using System.Collections.Generic;
using RealLifeOverhaul.Flare;

// Flare's moments of life, the second round (--flare-life): the game's own diplomas read as a mask and drafted once, the partner moving in and a child
// born or adopted (FlareSource 43 and 44), the friends' own rare milestone posts (seeded, 40 in 1,000 of a friend's posts, local), a diploma told as it
// happens instead of read by the day, and the two numbers the account keeps for a save (DiplomaSeen, CarSince).
internal static partial class Program
{
    private static void FlareLifeChecks()
    {
        FlareLifeNumbers();
        FlareLifeDiplomas();
        FlareLifeFriends();
        FlareLifeSave();
        FlareLifeTexts();
        FlareLifeWiring();
    }

    private static void FlareLifeNumbers()
    {
        Check((int)FlareSource.MovedIn == 43 && (int)FlareSource.Parent == 44 && FlareRules.LastSource == FlareSource.Parent, "Flare life: moving in is 43 and a child 44 (they are in saves), and the last kind is a child");
        Check(FlareRules.SourceQuality.Length == (int)FlareSource.Parent + 1 && FlareRules.SourceQuality[(int)FlareSource.MovedIn] > 0 && FlareRules.SourceQuality[(int)FlareSource.Parent] > 0
              && FlareRules.SourceQuality[(int)FlareSource.Parent] > FlareRules.SourceQuality[(int)FlareSource.MovedIn]
              && FlareRules.SourceQuality[(int)FlareSource.Parent] < FlareRules.SourceQuality[(int)FlareSource.Married],
            "Flare life: a quality for every source, moving in and a child worth followers, a child more than moving in and less than a wedding");
        bool fits = true;
        for (FlareTone t = FlareTone.Cheerful; t <= FlareTone.Cheeky; t++)
        {
            fits &= FlareRules.ToneFit(FlareSource.MovedIn, t) > FlareRules.BadFit && FlareRules.ToneFit(FlareSource.Parent, t) > FlareRules.BadFit;
        }
        Check(fits && FlareRules.BestTone(FlareSource.Parent) != FlareTone.Cheeky && FlareRules.BestTone(FlareSource.MovedIn) != FlareTone.Honest
              && FlareRules.ToneFit(FlareSource.Parent, FlareTone.Cheeky) < FlareRules.ToneFit(FlareSource.Parent, FlareTone.Cheerful),
            "Flare life: no tone of them goes badly, and cheek about a child suits it least");
        FlareFile f = FlareRules.Open(7, 10, 2, 50);
        FlareDraft first = FlareRules.Draft(f, FlareSource.MovedIn, 10, 9, -1, null, "Rae", 0);
        FlareDraft again = FlareRules.Draft(f, FlareSource.MovedIn, 10, 12, -1, null, "Rae", 0);
        FlareDraft born = FlareRules.Draft(f, FlareSource.Parent, 10, 9, -1, null, "Ava", 0);
        FlareDraft adopted = FlareRules.Draft(f, FlareSource.Parent, 10, 9, -1, null, "Ava", 1);
        Check(first != null && again == null && born != null && adopted != null && f.Drafts.Count == 3, "Flare life: moving in is drafted once a day, a birth and an adoption are two moments");
        FlareFile back = FlareStore.Read(FlareStore.WriteAccount(f), FlareStore.WritePosts(f));
        Check(back != null && back.Drafts.Count == 3 && back.Drafts[0].Source == FlareSource.MovedIn && back.Drafts[1].Source == FlareSource.Parent && back.Drafts[1].Arg == 0
              && back.Drafts[2].Arg == 1 && back.Drafts[2].Name == "Ava", "Flare life: the new drafts are kept in the save, a birth apart from an adoption");
        Check(FlareNetShare.GuestSource(43) && FlareNetShare.GuestSource(44) && !FlareNetShare.GuestSource(45) && !FlareNetShare.GuestSource(0),
            "Flare life: a guest's moving in and child reach the host, and a kind past the last is left out");
    }

    private static void FlareLifeDiplomas()
    {
        FlareFile f = FlareRules.Open(3, 5, 0, 50);
        Check(f.DiplomaSeen == -1 && FlareRules.DiplomasNew(f, 0b0000_0110) == 0 && f.DiplomaSeen == 0b0000_0110,
            "Flare life: an account that has not read the game's diplomas takes what is done as known and has no news");
        Check(FlareRules.DiplomasNew(f, 0b0000_0110) == 0 && FlareRules.DiplomasNew(f, 0b0001_0110) == 0b0001_0000 && FlareRules.DiplomasNew(f, 0b0001_0110) == 0,
            "Flare life: a diploma finished later is news once, and never twice");
        Check(FlareRules.DiplomasNew(f, 0b0000_0010) == 0 && f.DiplomaSeen == 0b0001_0110 && FlareRules.DiplomasNew(f, 0b0001_0110) == 0,
            "Flare life: a mask that loses a bit gives nothing, and the bit does not come back as news");
        Check(FlareRules.DiplomasNew(f, 0b1111_1110) == 0b1110_1000 && FlareRules.DiplomasNew(f, unchecked((int)0xFFFFFF00)) == 0 && f.DiplomaSeen == 0xFE,
            "Flare life: several at once are all news, and nothing above the game's seven counts");
        FlareFile fresh = FlareRules.Open(3, 5, 0, 50);
        fresh.DiplomaSeen = 0;
        Check(FlareRules.DiplomasNew(fresh, 1 << 1) == 1 << 1 && FlareRules.DiplomasNew(fresh, 1 << 1) == 0, "Flare life: a new account that started with none has the first as news");
        FlareFile one = FlareRules.Open(3, 5, 0, 50), two = FlareRules.Open(3, 5, 0, 50);
        one.DiplomaSeen = 0;
        two.DiplomaSeen = 0;
        Check(FlareRules.DiplomasNew(one, 0b0101_0000) == FlareRules.DiplomasNew(two, 0b0101_0000), "Flare life: the same account and the same diplomas give the same news");
        // Saved just after finishing one and read again before the hour: the news is still there, as the account's seen bits were not moved.
        FlareFile saved = FlareRules.Open(3, 5, 0, 50);
        saved.DiplomaSeen = 0b0000_0010;
        FlareFile loaded = FlareStore.Read(FlareStore.WriteAccount(saved), FlareStore.WritePosts(saved));
        Check(loaded != null && FlareRules.DiplomasNew(loaded, 0b0000_1010) == 0b0000_1000, "Flare life: a diploma finished just before a save is news at the first hour after the load");
    }

    private static void FlareLifeFriends()
    {
        var people = FlarePeople();
        var follows = new List<FlarePerson>();
        for (int i = 0; i < people.Count; i++)
        {
            if (people[i].Follows)
            {
                follows.Add(people[i]);
            }
        }
        const int days = 4000;
        int posts = 0, milestones = 0, kinds = 0, outside = 0, oldRule = 0, oldAll = 0, noPost = 0;
        var seen = new HashSet<int>();
        FlareFile a = FlareRules.Open(41, 1, 0, 50), b = FlareRules.Open(41, 1, 0, 50);
        bool same = true;
        for (int day = 2; day < 2 + days; day++)
        {
            a.Posts.Clear();
            b.Posts.Clear();
            FlareRules.Day(a, day, 50, people);
            FlareRules.Day(b, day, 50, people);
            same &= a.Posts.Count == b.Posts.Count;
            for (int i = 0; i < a.Posts.Count && i < b.Posts.Count; i++)
            {
                same &= a.Posts[i].Arg == b.Posts[i].Arg && a.Posts[i].Who == b.Posts[i].Who && a.Posts[i].Hour == b.Posts[i].Hour;
            }
            int expected = 0;
            for (int i = 0; i < follows.Count; i++)
            {
                int chance = (follows[i].Taste & FlareTaste.Flaky) != 0 ? FlareRules.FlakyPostChance : FlareRules.FriendPostChance;
                expected += FlareRules.Roll(a.Seed, day, 300 + follows[i].Index) < chance ? 1 : 0;
            }
            int made = 0;
            for (int i = 0; i < a.Posts.Count; i++)
            {
                FlarePost p = a.Posts[i];
                if (p.Author != FlareAuthor.Friend)
                {
                    continue;
                }
                made++;
                posts++;
                int topic = p.Arg / 10, variant = p.Arg % 10;
                if (topic == (int)FlareRules.LifeTopic.Milestone)
                {
                    milestones++;
                    seen.Add(variant);
                    kinds += variant < FlareRules.MilestoneKinds ? 1 : 0;
                }
                else
                {
                    // the topic and its variant are the ones the roll gave before milestones came
                    FlarePerson who = follows.Find(x => x.Index == p.Who);
                    int roll = FlareRules.Roll(a.Seed, day, 400 + p.Who);
                    int want = roll < 250 ? 0 : roll < 450 ? 1 : 6;
                    if (roll >= 450 && roll < 800)
                    {
                        want = (who.Taste & FlareTaste.Sport) != 0 ? 2 : (who.Taste & FlareTaste.Food) != 0 ? 3 : (who.Taste & FlareTaste.Night) != 0 ? 4 : (who.Taste & FlareTaste.Shops) != 0 ? 5 : 6;
                    }
                    oldAll++;
                    oldRule += topic == want && variant == roll % FlareRules.LifeVariants ? 1 : 0;
                }
                outside += topic < 0 || topic > (int)FlareRules.LifeTopic.Milestone ? 1 : 0;
            }
            noPost += made == expected ? 0 : 1;
        }
        int share = posts == 0 ? 0 : milestones * 1000 / posts;
        Check(posts > 3000 && share >= 25 && share <= 55, "Flare life: about 40 in 1,000 of a friend's posts are a milestone (" + milestones + " of " + posts + ", " + share + " per mille)");
        Check(same, "Flare life: the same account, day and friends give the same posts, milestones and all (nothing but the account's seed)");
        Check(noPost == 0, "Flare life: a milestone changes no friend's chance of a post, only what the post is about");
        Check(oldAll > 3000 && oldRule == oldAll, "Flare life: a post that is not a milestone has the topic and variant it always had (" + oldRule + " of " + oldAll + ")");
        Check(kinds == milestones && outside == 0 && seen.Count == FlareRules.MilestoneKinds, "Flare life: every milestone line is used and none is outside the table (" + seen.Count + " of " + FlareRules.MilestoneKinds + ")");
        FlareFile t = FlareRules.Open(9, 1, 0, 50);
        int before = t.Posts.Count;
        FlareRules.FriendMilestone(t, people[1], 12);
        FlarePost m = t.Posts.Count == before + 1 ? t.Posts[t.Posts.Count - 1] : null;
        Check(m != null && m.Author == FlareAuthor.Friend && m.Who == people[1].Index && m.Arg / 10 == (int)FlareRules.LifeTopic.Milestone && m.Arg % 10 < FlareRules.MilestoneKinds
              && m.Source == FlareSource.Life, "Flare life: the test tool's milestone is a friend's own post of the milestone topic");
        Check(FlareRules.MilestoneChance == 40 && FlareRules.MilestoneKinds == 8 && FlareRules.FriendPostChance == 300, "Flare life: the chance and the table are the ones designed");
    }

    private static void FlareLifeSave()
    {
        FlareFile f = FlareRules.Open(11, 3, 1, 50);
        f.DiplomaSeen = 0b0010_0110;
        f.CarSince = 123456;
        FlareFile back = FlareStore.Read(FlareStore.WriteAccount(f), FlareStore.WritePosts(f));
        Check(back != null && back.DiplomaSeen == 0b0010_0110 && back.CarSince == 123456, "Flare life: the diplomas seen and the minute the cars were read to are kept in the save");
        string account = FlareStore.WriteAccount(f);
        string[] lines = account.Split('\n');
        string[] header = lines[0].Split('|');
        lines[0] = string.Join("|", header, 0, 33);   // a save from before the two fields: the header ends at the issue day
        FlareFile old = FlareStore.Read(string.Join("\n", lines), FlareStore.WritePosts(f));
        Check(old != null && old.DiplomaSeen == -1 && old.CarSince == -1 && old.IssueDay == f.IssueDay && old.Followers == f.Followers,
            "Flare life: a save from before them reads both as not read yet, and the rest as it was");
        FlareFile fresh = FlareRules.Open(1, 1, 0, 50);
        Check(fresh.DiplomaSeen == -1 && fresh.CarSince == -1, "Flare life: a new account has not read either until Flare starts");
    }

    private static void FlareLifeTexts()
    {
        Dictionary<string, string> en = LocaleFile("en");
        string[] keys =
        {
            "reallife_flare_draft_moved_in", "reallife_flare_draft_parent", "reallife_flare_draft_adopted",
            "reallife_flare_post_moved_in_1", "reallife_flare_post_moved_in_2", "reallife_flare_post_moved_in_3", "reallife_flare_post_moved_in_4",
            "reallife_flare_post_parent_1", "reallife_flare_post_parent_2", "reallife_flare_post_parent_3", "reallife_flare_post_parent_4",
            "reallife_flare_post_adopted_1", "reallife_flare_post_adopted_2", "reallife_flare_post_adopted_3", "reallife_flare_post_adopted_4",
            "reallife_flare_life_milestone_0", "reallife_flare_life_milestone_1", "reallife_flare_life_milestone_2", "reallife_flare_life_milestone_3",
            "reallife_flare_life_milestone_4", "reallife_flare_life_milestone_5", "reallife_flare_life_milestone_6", "reallife_flare_life_milestone_7",
            "reallife_flare_test_life", "reallife_flare_test_friend", "reallife_flare_test_friend_done", "reallife_flare_test_partner", "reallife_flare_test_child",
            "reallife_flare_test_car", "reallife_flare_test_course", "reallife_flare_test_degree"
        };
        string text = ModSource(@"Social\Flare\FlareText.cs") + ModSource(@"Social\Flare\FlareDirector.Tests.cs") + ModSource(@"Core\RealLifeOverhaulMod.cs");
        bool there = true, used = true, plain = true;
        string missing = null;
        foreach (string key in keys)
        {
            bool has = en.TryGetValue(key, out string value) && !string.IsNullOrWhiteSpace(value);
            there &= has;
            used &= text.Contains("\"" + key + "\"");
            plain &= has && !value.Contains("!") && !value.Contains(";") && !value.Contains("–") && !value.Contains("—") && value.Length <= 240;
            missing = has || missing != null ? missing : key;
        }
        Check(there && used && plain, "Flare life: every new text is in en.json, is written whole in the code, and has no dash, exclamation mark or semicolon (" + (missing ?? "none missing") + ")");
        bool named = true;
        foreach (string key in keys)
        {
            if (key.Contains("_post_moved_in") || key.Contains("_post_parent") || key.Contains("_post_adopted") || key.Contains("_draft_"))
            {
                named &= en[key].Contains("{name}");
            }
            else if (key.Contains("_life_milestone"))
            {
                named &= !en[key].Contains("{");   // a friend's own words need no job or district
            }
        }
        Check(named, "Flare life: a draft and a post name the partner or the child, and a friend's milestone needs no name or place");
    }

    private static void FlareLifeWiring()
    {
        string director = ModSource(@"Social\Flare\FlareDirector.cs"), game = ModSource(@"Social\Flare\FlareGame.cs"), links = ModSource(@"Wiring\FlareLinks.cs");
        string home = ModSource(@"Family\HomeLife.cs"), arrival = ModSource(@"Family\Children.Arrival.cs"), degrees = ModSource(@"Careers\CareersDirector.Degrees.cs");
        string tests = ModSource(@"Social\Flare\FlareDirector.Tests.cs"), text = ModSource(@"Social\Flare\FlareText.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        Check(director.Contains("FlareRules.DiplomasNew(_file, FlareGame.DiplomasDone())") && director.Contains("FlareGame.DiplomaWords(bit)") && director.Contains("_file.CarSince")
              && !director.Contains("_diplomaMade") && !director.Contains("_gradMade") && !director.Contains("_carSince")
              && game.Contains("save.PlayerDiplomas") && game.Contains("d.completed") && game.Contains("GetLocalization()") && !game.Contains("Func<string> Diploma"),
            "Flare life: the hour reads the game's seven diplomas as a mask against the ones seen, the car's minute is the account's, and the mod's diploma is no longer read by the day");
        Check(director.Contains("file.DiplomaSeen = file.DiplomaSeen < 0 ? FlareGame.DiplomasDone() : file.DiplomaSeen"),
            "Flare life: an account takes the diplomas done before as known when it starts");
        Check(home.Contains("FamilyBridges.Moment?.Invoke(0, Partner.Name)") && arrival.Contains("FamilyBridges.Moment?.Invoke(child.Adopted ? 2 : 1, child.Name)")
              && System.Text.RegularExpressions.Regex.Matches(arrival, @"Announce\(child\);").Count == 3 && ModSource(@"Family\FamilyBridges.cs").Contains("Moment = null;"),
            "Flare life: the partner moving in is told once, and a child once, in each of the three places the name is final (not a birth the player missed)");
        Check(System.Text.RegularExpressions.Regex.Matches(degrees, @"CareersBridges\.Finished\?\.Invoke\(1, ").Count == 2 && degrees.Contains("CareersBridges.Finished?.Invoke(0, CareersText.Course(c.Id))")
              && !degrees.Contains("DiplomaToday") && ModSource(@"Careers\CareersBridges.cs").Contains("Finished = null;"),
            "Flare life: a diploma or certificate and a graduation, at the ceremony or the day after it, are told as they happen");
        Check(links.Contains("Careers.CareersBridges.Finished = Finished;") && links.Contains("Careers.CareersBridges.Finished = null;") && links.Contains("FamilyBridges.Moment = Moment;")
              && links.Contains("FamilyBridges.Moment = null;") && links.Contains("kind == 0 ? FlareSource.MovedIn : FlareSource.Parent, -1, null, name, kind == 2 ? 1 : 0")
              && links.Contains("Fault(\"FlareLinks.Moment\", e)") && links.Contains("Fault(\"FlareLinks.Finished\", e)")
              && ModSource(@"Family\Courtship.cs").Contains("FamilyBridges.Wed?.Invoke(false") && ModSource(@"Family\WeddingDay.cs").Contains("FamilyBridges.Wed?.Invoke(true"),
            "Flare life: the bridges are wired with Flare, cleared when it stops, guarded, and the engagement and the wedding are still told");
        Check(text.Contains("AdoptKeys") && text.Contains("d.Source == FlareSource.Parent && d.Arg == 1") && text.Contains("p.Source == FlareSource.Parent && p.Arg == 1"),
            "Flare life: an adoption is worded apart from a birth, in the draft and in the post");
        Check(tests.Contains("FlareSource.Engaged") && tests.Contains("FlareSource.NewJob") && tests.Contains("FlareSource.NewCar") && tests.Contains("FlareSource.Diploma")
              && tests.Contains("FlareSource.Graduated") && tests.Contains("FlareSource.MovedIn") && tests.Contains("FlareSource.Parent, day, hour, -1, null, child, 1")
              && tests.Contains("FlareRules.FriendMilestone") && mod.Contains("TestLifeDrafts()") && mod.Contains("TestFriendMilestone()"),
            "Flare life: the Tests page has a button for the moments of life and one for a friend's milestone");
        Check(ModSource(@"Social\Flare\FlareNetShare.cs").Contains("s <= FlareSource.Parent"), "Flare life: a guest's moving in and child are taken at the host");
        Check(ModSource(@"Hustles\HustleGame.cs").Contains("{ ResaleKey, \"1\" }") && game.Contains("HustleGame.ResaleKey"),
            "Flare life: a car bought to resell in the Hustles carries the resale key, and the new car moment skips it");
    }
}

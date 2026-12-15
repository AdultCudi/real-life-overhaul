using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Flare
{
    /// <summary>Flare by rule, the upkeep: liked replies, the posts kept, drafts and the daily round.</summary>
    public static partial class FlareRules
    {
        public const int ReplyLikesMost = 128;   // more than any save has, and a bound for a damaged line

        /// <summary>A friend's reply's stable key: its post's number and its place among the post's reactions.</summary>
        public static int ReplyKey(int parentId, int slot)
        {
            return parentId * 32 + slot;
        }

        public static bool ReplyLiked(FlareFile f, int parentId, int slot)
        {
            return f != null && slot >= 0 && slot < 32 && f.ReplyLikes.Contains(ReplyKey(parentId, slot));
        }

        /// <summary>The player likes a friend's reply, or takes the like back; the new state. Moves nothing else and sends nothing.</summary>
        public static bool ToggleReplyLike(FlareFile f, int parentId, int slot)
        {
            if (f == null || slot < 0 || slot >= 32 || f.Post(parentId) == null)
            {
                return false;
            }
            int key = ReplyKey(parentId, slot);
            if (f.ReplyLikes.Remove(key))
            {
                return false;
            }
            if (f.ReplyLikes.Count >= ReplyLikesMost)
            {
                f.ReplyLikes.RemoveAt(0);
            }
            f.ReplyLikes.Add(key);
            return true;
        }

        /// <summary>Lets go of the likes of replies whose post is gone. How many went.</summary>
        public static int DropReplyLikes(FlareFile f)
        {
            int n = 0;
            for (int i = f.ReplyLikes.Count - 1; i >= 0; i--)
            {
                if (f.Post(f.ReplyLikes[i] / 32) == null)
                {
                    f.ReplyLikes.RemoveAt(i);
                    n++;
                }
            }
            return n;
        }

        /// <summary>Keeps the posts within their bounds, the city's old ones first; a post on its way to a session's host is kept.</summary>
        public static void Prune(FlareFile f)
        {
            FlareLiveRules.PruneCity(f);
            int own = f.OwnPosts;
            while (own > OwnMost)
            {
                int at = Oldest(f.Posts, true);
                if (at < 0 || !OwnAfter(f.Posts, at))
                {
                    break;   // the only own post not on its way is the newest
                }
                f.Posts.RemoveAt(at);
                own--;
            }
            while (f.Posts.Count > PostsMost)
            {
                int at = Oldest(f.Posts, false);
                at = at >= 0 ? at : Oldest(f.Posts, true);
                if (at < 0)
                {
                    break;   // only posts on their way are left
                }
                f.Posts.RemoveAt(at);
            }
            DropLikesOfGone(f);
        }

        /// <summary>Lets go of the likes of display-only replies and comments whose post is gone. How many went.</summary>
        public static int DropLikesOfGone(FlareFile f)
        {
            return DropReplyLikes(f) + FlareCommentRules.DropLikes(f);
        }

        private static bool OwnAfter(List<FlarePost> posts, int at)
        {
            for (int i = at + 1; i < posts.Count; i++)
            {
                if (posts[i].Author == FlareAuthor.Player)
                {
                    return true;
                }
            }
            return false;
        }

        // The day of the player's newest post: the clock the one-giveaway-a-week rule is read by, from the posts alone.
        private static int NewestOwnDay(List<FlarePost> posts)
        {
            int newest = 0;
            for (int i = 0; i < posts.Count; i++)
            {
                if (posts[i].Author == FlareAuthor.Player && posts[i].Day > newest)
                {
                    newest = posts[i].Day;
                }
            }
            return newest;
        }

        // A giveaway of the last week is not folded away: the weekly rule (FlareGiveRules.DaysLeft) reads the player's own posts, so pruning it would let the next one go up early.
        private static bool Held(FlarePost p, int newestOwnDay) => FlareGiveRules.IsGiveaway(p) && newestOwnDay - p.Day < FlareGiveRules.WeekDays;

        private static int Oldest(List<FlarePost> posts, bool own)
        {
            int newest = own ? NewestOwnDay(posts) : 0;
            for (int i = 0; i < posts.Count; i++)
            {
                if ((posts[i].Author == FlareAuthor.Player) == own && !posts[i].Pending && !(own && Held(posts[i], newest)))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>A draft of something that happened, once a source and thing; the oldest of eight goes. Null if it was there.</summary>
        public static FlareDraft Draft(FlareFile f, FlareSource source, int day, int hour, int person, string place, string name, int arg)
        {
            for (int i = 0; i < f.Drafts.Count; i++)
            {
                FlareDraft d = f.Drafts[i];
                if (d.Source == source && d.Person == person && d.Place == place && d.Name == name && d.Arg == arg && d.Day == day)
                {
                    return null;
                }
            }
            while (f.Drafts.Count >= DraftsMost)
            {
                f.Drafts.RemoveAt(0);
            }
            var draft = new FlareDraft { Id = f.NextId++, Source = source, Day = day, Hour = hour, Person = person, Place = place, Name = name, Arg = arg };
            f.Drafts.Add(draft);
            return draft;
        }

        public static bool Lapsed(FlareDraft d, int day)
        {
            return day - d.Day >= DraftDays;
        }

        /// <summary>The ballot (1) and the endorsement (2) of the election on now, against what was drafted already: what is new to draft.</summary>
        public static int CivicNew(FlareFile f, int mask)
        {
            int fresh = mask & ~f.CivicSeen;
            f.CivicSeen = mask;   // a bit that clears (a new election) can be drafted again
            return fresh;
        }

        /// <summary>The employer and rank now (employer * 100 + rank, -1 out of work), against the last seen: true if it is a promotion.</summary>
        public static bool Promoted(FlareFile f, int key)
        {
            int before = f.CareerKey;
            f.CareerKey = key;
            return before >= 0 && key >= 0 && key / 100 == before / 100 && key % 100 > before % 100;
        }

        /// <summary>
        /// The game's own diplomas finished now (a mask, bit 1 &lt;&lt; DiplomaName) against the bits seen: the bits that are new, which are then seen. An account that has
        /// not read them yet (-1: new, or from before this) takes what is done as known and has no news; a bit that is lost is not seen again.
        /// </summary>
        public static int DiplomasNew(FlareFile f, int mask)
        {
            if (f.DiplomaSeen < 0)
            {
                f.DiplomaSeen = mask & 0xFF;
                return 0;
            }
            int fresh = mask & ~f.DiplomaSeen & 0xFF;
            f.DiplomaSeen |= mask & 0xFF;
            return fresh;
        }

        /// <summary>A job now against the last seen (employer * 100 + rank, -1 out of work, -2 not known yet): true if the player took up a different job, or one after none.</summary>
        public static bool NewJob(int before, int key)
        {
            return key >= 0 && before >= -1 && (before < 0 || key / 100 != before / 100);
        }

        /// <summary>
        /// A business's hours seen: the first time it is open for custom is the opening, drafted once. A business there when Flare began
        /// is already opened. Returns true on that first time; the shop is recorded if it was not yet.
        /// </summary>
        public static bool ShopOpening(FlareFile f, string place, bool openNow, int day)
        {
            FlareShopSeen s = f.Shop(place);
            if (s == null)
            {
                s = new FlareShopSeen { Place = place, FirstDay = day };
                f.Shops.Add(s);
            }
            if (s.Opened || !openNow)
            {
                return false;
            }
            s.Opened = true;
            return true;
        }

        /// <summary>
        /// An opening was drafted another way (the ribbon cut at a building the player had built, which names its place as an address):
        /// the shop at that address is opened, so its first open hour is not a second moment. Returns how many shops it marked.
        /// </summary>
        public static int OpeningDrafted(FlareFile f, string address, Func<string, string> addressOf)
        {
            int marked = 0;
            for (int i = 0; !string.IsNullOrEmpty(address) && i < f.Shops.Count; i++)
            {
                FlareShopSeen s = f.Shops[i];
                if (!s.Opened && s.Place != null && string.Equals(addressOf(s.Place), address, StringComparison.OrdinalIgnoreCase))
                {
                    s.Opened = true;
                    marked++;
                }
            }
            return marked;
        }

        /// <summary>A business's day: a record a fifth over its best after three days of figures. A business first seen here is opened only if it was there from Flare's first day.</summary>
        public static FlareSource ShopDay(FlareFile f, string place, int takings, int day)
        {
            FlareShopSeen s = f.Shop(place);
            if (s == null)
            {
                f.Shops.Add(new FlareShopSeen { Place = place, FirstDay = day, Best = Math.Max(0, takings), Days = takings > 0 ? 1 : 0, Opened = day <= f.StartDay || takings > 0 });
                return FlareSource.None;
            }
            if (takings <= 0)
            {
                return FlareSource.None;
            }
            s.Opened = true;   // it took money: it has been open
            s.Days++;
            bool record = s.Days > 3 && takings > s.Best + s.Best / 5;
            s.Best = Math.Max(s.Best, takings);
            return record ? FlareSource.RecordDay : FlareSource.None;
        }

        /// <summary>The daily round, once a day: reputation, silence, the friends following and posting, drafts, the chart.</summary>
        public static FlareDayReport Day(FlareFile f, int day, int publicReputation, IReadOnlyList<FlarePerson> people)
        {
            var r = new FlareDayReport { Day = day, FollowersBefore = f.Followers, ReputationBefore = f.Reputation };
            f.SettledDay = day;
            int gap = Clamp(publicReputation, 0, 100) - f.Reputation;
            int step = gap * PullTenths / 10;
            f.Reputation = Clamp(f.Reputation + (step != 0 ? step : Math.Sign(gap)), 0, 100);
            r.Silent = f.LastPostDay < 0 ? day - f.StartDay : day - f.LastPostDay;
            if (r.Silent >= SilentFrom && f.Followers > StartExtra)
            {
                r.Lost = Math.Max(1, (int)((long)f.Followers * SilentShare / 1000));
                f.Followers -= r.Lost;
            }
            int following = 0;
            for (int i = 0; people != null && i < people.Count; i++)
            {
                FlarePerson p = people[i];
                if (p.Follows && p.Index >= 0 && p.Index <= 30)
                {
                    following |= 1 << p.Index;
                    int chance = (p.Taste & FlareTaste.Flaky) != 0 ? FlakyPostChance : FriendPostChance;
                    if (Roll(f.Seed, day, 300 + p.Index) < chance)
                    {
                        FriendPost(f, p, day, false);
                        r.FriendPosts++;
                    }
                }
            }
            f.Following = following;
            r.Following = Count(following);
            for (int i = f.Drafts.Count - 1; i >= 0; i--)
            {
                if (Lapsed(f.Drafts[i], day))
                {
                    f.Drafts.RemoveAt(i);
                    r.DraftsGone++;
                }
            }
            BuzzDay(f, day);
            Array.Copy(f.History, 1, f.History, 0, f.History.Length - 1);
            f.History[f.History.Length - 1] = f.Followers;
            Prune(f);
            r.FollowersAfter = f.Followers;
            r.ReputationAfter = f.Reputation;
            return r;
        }

        /// <summary>The topics a friend's own post can be about (FlareText words them).</summary>
        public enum LifeTopic { Work = 0, District = 1, Sport = 2, Food = 3, Night = 4, Shops = 5, Plain = 6, Milestone = 7 }

        public const int LifeVariants = 2;

        /// <summary>A friend's own milestone post now, whatever the roll (the test tool's): a new job, a car, a course or a flat, by the account's own seed.</summary>
        public static void FriendMilestone(FlareFile f, in FlarePerson p, int day)
        {
            FriendPost(f, p, day, true);
        }

        // A friend posts something of their own: a topic by what they like, a variant by the day. Now and then (MilestoneChance, on rolls of its
        // own, so the topic of the other posts is the one it always was) the post is a milestone: which one is the account's seed and the day.
        private static void FriendPost(FlareFile f, in FlarePerson p, int day, bool milestone)
        {
            int roll = Roll(f.Seed, day, 400 + p.Index);
            LifeTopic topic = roll < 250 ? LifeTopic.Work : roll < 450 ? LifeTopic.District : LifeTopic.Plain;
            if (roll >= 450 && roll < 800)
            {
                topic = (p.Taste & FlareTaste.Sport) != 0 ? LifeTopic.Sport : (p.Taste & FlareTaste.Food) != 0 ? LifeTopic.Food
                    : (p.Taste & FlareTaste.Night) != 0 ? LifeTopic.Night : (p.Taste & FlareTaste.Shops) != 0 ? LifeTopic.Shops : LifeTopic.Plain;
            }
            int variant = roll % LifeVariants;
            if (milestone || Roll(f.Seed, day, 640 + p.Index) < MilestoneChance)
            {
                topic = LifeTopic.Milestone;
                variant = Roll(f.Seed, day, 680 + p.Index) % MilestoneKinds;
            }
            int id = f.NextId++;
            int reach = 40 + Roll(f.Seed, id, 5) / 4;
            f.Posts.Add(new FlarePost
            {
                Id = id, Day = day, Hour = 9 + roll % 12, Author = FlareAuthor.Friend, Who = p.Index, Source = FlareSource.Life, Arg = (int)topic * 10 + variant,
                Seed = Roll(f.Seed, id, 17) * 1000 + Roll(f.Seed, id, 29), Reach = reach, Likes = reach / 6, Replies = reach / 40
            });
        }
    }
}

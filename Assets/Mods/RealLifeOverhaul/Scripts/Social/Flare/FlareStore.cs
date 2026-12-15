using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Flare
{
    /// <summary>
    /// Flare in a save: four entries of the save's data, short lines each.
    ///
    ///   reallife:flare_account
    ///     FL1|seed|start|settled|followers|reputation|last post day|last post minute|posts day|posts today|last viral|
    ///         posts|likes|next id|unseen|following|civic seen|career|history,history,...|notice day|hype day|
    ///         complaint day|noticed day|story day|arrest day|online day|partner tag day|others tag day|never day|neglect day|
    ///         ledger day|mayor mood|issue day
    ///     D|id|source|day|hour|person|place|name|arg          a draft
    ///     S|place|first day|best|days                         a business as Flare has seen it
    ///     B|place|percent|until                               talk about a business, in its customers
    ///     V|stock|name|day                                    a viral post about a company the player holds
    ///     R|key                                               a friend's reply the player liked (post number * 32 + its place)
    ///     C|post|slot|kind|who                                a comment the player liked (kind 0 the city's, 1 a friend, 2 an influencer)
    ///   reallife:flare_posts
    ///     P|id|day|hour|author|who|source|tone|tag|place|name|arg|seed|quality|reach|likes|replies|likers|repliers|gained|flags|
    ///         minute|reply to|text|picture|net id|token|author id|author name|district|topic|reactors|mention|reposts|player likes|
    ///         case|flags2|when|picture in the session        (the living network's fields, appended: an older save's lines lack them)
    ///   reallife:flare_cast
    ///     FC1|cast seed|month day|follow notice day|news today|news day|viral niche day|viral niche
    ///     I|id|handle|niche|district|followers|engagement|reliability|style|reputation|start|quit|star|person|scandal day|seed|staff
    ///     H|id|kind|place|name|from|to|percent|who,who|late|off message|backfired|ended
    ///     F|account                                           an account the player follows
    ///   reallife:flare_net                                    (FlareLiveStore: the City Office's cases, the watches, the messages)
    ///
    /// Numbers are in the invariant culture. What is not understood is left out a line at a time (a kind from a later
    /// version is dropped, never read as another), so a damaged or later entry never stops a load. Game-free.
    /// </summary>
    public static class FlareStore
    {
        public const string AccountKey = "reallife:flare_account";
        public const string PostsKey = "reallife:flare_posts";
        public const string CastKey = "reallife:flare_cast";
        private const string CastVersion = "FC1";
        public const string Keys = "reallife:flare_*";
        private const string Version = "FL1";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // The kinds this version knows: anything past them is from a later one.
        private const int Sources = (int)FlareRules.LastSource + 1;
        private const int Tones = (int)FlareTone.Cheeky + 1;
        private const int Authors = (int)FlareAuthor.Tycoon + 1;
        private const int Niches = (int)FlareNiche.Business + 1;
        private const int Styles = (int)FlareStyle.Wholesome + 1;

        public static void Save(Dictionary<string, string> data, FlareFile f)
        {
            if (data == null || f == null)
            {
                return;
            }
            data[AccountKey] = WriteAccount(f);
            data[PostsKey] = WritePosts(f);
            data[CastKey] = WriteCast(f);
            data[FlareLiveStore.Key] = FlareLiveStore.Write(f.Net);
        }

        /// <summary>The save's file, or null if it has none this version can read (a new account is opened then).</summary>
        public static FlareFile Load(Dictionary<string, string> data)
        {
            if (data == null || !data.ContainsKey(AccountKey))
            {
                return null;
            }
            FlareFile f = Peek(data);
            if (f == null)
            {
                // An account that cannot be read is kept as it is, with its posts and cast, for the version that wrote it.
                SaveLines.Unreadable(data, AccountKey, "it could not be read");
                if (SaveLines.IsKept(data, AccountKey))
                {
                    SaveLines.Unreadable(data, PostsKey, "its account could not be read");
                    SaveLines.Unreadable(data, CastKey, "its account could not be read");
                    SaveLines.Unreadable(data, FlareLiveStore.Key, "its account could not be read");
                }
            }
            return f;
        }

        /// <summary>The save's file as <see cref="Load"/> reads it, the save's data left as it is: for the faces drawn while loading.</summary>
        public static FlareFile Peek(Dictionary<string, string> data)
        {
            string account, posts;
            if (data == null || !data.TryGetValue(AccountKey, out account))
            {
                return null;
            }
            data.TryGetValue(PostsKey, out posts);
            FlareFile f = Read(account, posts);
            string cast;
            if (f != null && data.TryGetValue(CastKey, out cast))
            {
                ReadCast(f, cast);
            }
            string net;
            if (f != null && data.TryGetValue(FlareLiveStore.Key, out net))
            {
                FlareLiveStore.Read(f.Net, net);
            }
            return f;
        }

        public static string WriteCast(FlareFile f)
        {
            var b = new StringBuilder(256 + f.Influencers.Count * 90 + f.Hires.Count * 70 + f.Follows.Count * 20);
            b.Append(CastVersion);
            Join(b, f.CastSeed, f.MonthDay, f.FollowNoticeDay, f.NewsToday, f.NewsDay, f.ViralNicheDay, f.ViralNiche);
            for (int i = 0; i < f.Influencers.Count; i++)
            {
                FlareInfluencer n = f.Influencers[i];
                b.Append("\nI");
                Join(b, n.Id);
                b.Append('|').Append(Clean(n.Handle));
                Join(b, (int)n.Niche);
                b.Append('|').Append(Clean(n.District));
                Join(b, n.Followers, n.Engagement, n.Reliability, (int)n.Style, n.Reputation, n.StartDay, n.Quit ? 1 : 0, n.Star ? 1 : 0, n.Person, n.ScandalDay, n.Seed,
                    n.Staff ? 1 : 0, n.BookedUntil);
                b.Append('|').Append(Clean(n.BookedBy));
            }
            for (int i = 0; i < f.Hires.Count; i++)
            {
                FlareHire h = f.Hires[i];
                b.Append("\nH");
                Join(b, h.Id, h.Kind);
                b.Append('|').Append(Clean(h.Place)).Append('|').Append(Clean(h.Name));
                Join(b, h.From, h.To, h.Percent);
                b.Append('|');
                for (int k = 0; k < h.Who.Count; k++)
                {
                    b.Append(k > 0 ? "," : string.Empty).Append(h.Who[k].ToString(Inv));
                }
                // Hour, flop and viral are appended: an older save lacks them.
                Join(b, h.Late ? 1 : 0, h.OffMessage ? 1 : 0, h.Backfired ? 1 : 0, h.Ended ? 1 : 0, h.Posted, h.LastPost, h.Counted ? 1 : 0, h.Hour,
                    h.Flopped ? 1 : 0, h.WentViral ? 1 : 0);
            }
            for (int i = 0; i < f.Follows.Count; i++)
            {
                b.Append("\nF|").Append(Clean(f.Follows[i]));
            }
            return b.ToString();
        }

        /// <summary>The cast, the hires and the follows into a file; another version's entry leaves them out, and a new cast is made.</summary>
        public static void ReadCast(FlareFile f, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            try
            {
                string[] lines = text.Split('\n');
                string[] h = lines[0].TrimEnd('\r').Split('|');
                if (h.Length < 8 || h[0] != CastVersion)
                {
                    return;
                }
                f.CastSeed = I(h, 1);
                f.MonthDay = I(h, 2, -1);
                f.FollowNoticeDay = I(h, 3, -1);
                f.NewsToday = I(h, 4);
                f.NewsDay = I(h, 5, -1);
                f.ViralNicheDay = I(h, 6, -100);
                f.ViralNiche = I(h, 7, -1);
                for (int i = 1; i < lines.Length; i++)
                {
                    string[] c = lines[i].TrimEnd('\r').Split('|');
                    if (c[0] == "I" && c.Length >= 17 && f.Influencers.Count < FlareCast.KeptMost)
                    {
                        int niche = I(c, 3, -1), style = I(c, 8, -1);
                        if (niche < 0 || niche >= Niches || style < 0 || style >= Styles)
                        {
                            continue;   // a kind of a later version's
                        }
                        f.Influencers.Add(new FlareInfluencer
                        {
                            Id = I(c, 1), Handle = Text(c[2]) ?? "@?", Niche = (FlareNiche)niche, District = Text(c[4]), Followers = Math.Max(0, I(c, 5)),
                            Engagement = FlareRules.Clamp(I(c, 6), 0, 10000),
                            Reliability = FlareRules.Clamp(I(c, 7), 0, 100), Style = (FlareStyle)style, Reputation = FlareRules.Clamp(I(c, 9), 0, 100), StartDay = I(c, 10), Quit = I(c, 11) != 0,
                            Star = I(c, 12) != 0, Person = I(c, 13, -1), ScandalDay = I(c, 14, -100), Seed = I(c, 15), Staff = I(c, 16) != 0,
                            BookedUntil = I(c, 17, -1), BookedBy = c.Length > 18 ? Text(c[18]) : null
                        });
                    }
                    else if (c[0] == "H" && c.Length >= 13 && f.Hires.Count < 32)
                    {
                        var hire = new FlareHire
                        {
                            Id = I(c, 1), Kind = I(c, 2), Place = Text(c[3]), Name = Text(c[4]), From = I(c, 5), To = I(c, 6), Percent = I(c, 7),
                            Late = I(c, 9) != 0, OffMessage = I(c, 10) != 0, Backfired = I(c, 11) != 0, Ended = I(c, 12) != 0, Posted = Math.Max(0, I(c, 13)), LastPost = I(c, 14, -1),
                            Counted = c.Length >= 15 && I(c, 15, 1) != 0, Hour = I(c, 16, -1), Flopped = I(c, 17) != 0, WentViral = I(c, 18) != 0
                        };
                        string[] who = c[8].Split(',');
                        for (int k = 0; k < who.Length && hire.Who.Count < 3; k++)
                        {
                            int id;
                            if (int.TryParse(who[k], NumberStyles.Integer, Inv, out id))
                            {
                                hire.Who.Add(id);
                            }
                        }
                        if (hire.Place != null && hire.Who.Count > 0)
                        {
                            f.Hires.Add(hire);
                        }
                    }
                    else if (c[0] == "F" && c.Length >= 2 && c[1].Length > 0 && f.Follows.Count < 64 && !f.Follows.Contains(c[1]))
                    {
                        f.Follows.Add(c[1]);
                    }
                }
            }
            catch (Exception)
            {
                f.Influencers.Clear();
                f.Hires.Clear();
                f.Follows.Clear();
            }
        }

        public static string WriteAccount(FlareFile f)
        {
            var b = new StringBuilder(512 + f.Drafts.Count * 60 + f.Shops.Count * 40);
            b.Append(Version);
            Join(b, f.Seed, f.StartDay, f.SettledDay, f.Followers, f.Reputation, f.LastPostDay, f.LastPostMinute, f.PostsDay, f.PostsToday, f.LastViralDay,
                f.TotalPosts, f.TotalLikes, f.NextId, f.Unseen, f.Following, f.CivicSeen, f.CareerKey);
            b.Append('|');
            for (int i = 0; i < f.History.Length; i++)
            {
                b.Append(i > 0 ? "," : string.Empty).Append(f.History[i].ToString(Inv));
            }
            Join(b, f.NoticeDay, f.HypeDay, f.ComplaintDay, f.NoticedDay, f.StoryDay, f.ArrestDay, f.OnlineDay, f.PartnerTagDay, f.OthersTagDay, f.NeverDay, f.NeglectDay,
                f.LedgerDay, f.MayorMood, f.IssueDay, f.DiplomaSeen, f.CarSince);
            for (int i = 0; i < f.Drafts.Count; i++)
            {
                FlareDraft d = f.Drafts[i];
                b.Append("\nD");
                Join(b, d.Id, (int)d.Source, d.Day, d.Hour, d.Person);
                b.Append('|').Append(Clean(d.Place)).Append('|').Append(Clean(d.Name)).Append('|').Append(d.Arg.ToString(Inv));
            }
            for (int i = 0; i < f.Shops.Count; i++)
            {
                FlareShopSeen s = f.Shops[i];
                b.Append("\nS|").Append(Clean(s.Place));
                Join(b, s.FirstDay, s.Best, s.Days, s.Opened ? 1 : 0);
            }
            for (int i = 0; i < f.Buzz.Count; i++)
            {
                FlareBuzz z = f.Buzz[i];
                b.Append("\nB|").Append(Clean(z.Place));
                Join(b, z.Percent, z.Until);
            }
            for (int i = 0; i < f.ViralShares.Count; i++)
            {
                FlareViralShares v = f.ViralShares[i];
                b.Append("\nV");
                Join(b, v.Stock);
                b.Append('|').Append(Clean(v.Name));
                Join(b, v.Day);
            }
            for (int i = 0; i < f.ReplyLikes.Count; i++)
            {
                if (f.Post(f.ReplyLikes[i] / 32) != null)   // a like whose post is gone is not kept
                {
                    b.Append("\nR");
                    Join(b, f.ReplyLikes[i]);
                }
            }
            for (int i = 0; i < f.CommentLikes.Count; i++)
            {
                int post, slot, kind, who;
                FlareCommentRules.Parts(f.CommentLikes[i], out post, out slot, out kind, out who);
                if (f.Post(post) != null)   // the same
                {
                    b.Append("\nC");
                    Join(b, post, slot, kind, who);
                }
            }
            bool reach = f.ReachDay >= 0;
            bool tiers = FlareNoticeRules.AnyTierDay(f);
            if (!string.IsNullOrEmpty(f.Bio) || !string.IsNullOrEmpty(f.Banner) || f.TierSeen != 0 || f.ReviewWarnDay != -1 || reach || tiers)
            {
                b.Append("\nU|").Append(Clean(f.Bio)).Append('|').Append(Clean(f.Banner));
                Join(b, f.TierSeen, f.ReviewWarnDay, f.ReachDay);
                b.Append('|');
                for (int i = 0; i < f.ReachDays.Length; i++)
                {
                    b.Append(i > 0 ? "," : string.Empty).Append(f.ReachDays[i].ToString(Inv));
                }
                b.Append('|');   // after the reach series, so an older reader stops before it: the day each tier was reached
                for (int i = 0; i < f.TierDays.Length; i++)
                {
                    b.Append(i > 0 ? "," : string.Empty).Append(f.TierDays[i].ToString(Inv));
                }
            }
            for (int i = 0; i < f.Boosts.Count; i++)
            {
                FlareBoost m = f.Boosts[i];
                b.Append("\nM");
                Join(b, m.Post);
                b.Append('|').Append(Clean(m.Place));
                Join(b, m.FromMinute, m.Hours, m.Visitors, m.Cents, m.GivenVisitors, m.GivenCents, m.Percent, m.Hour, m.Flags);
                b.Append('|').Append(Clean(m.PicPlace));
            }
            for (int i = 0; i < f.PastHires.Count; i++)
            {
                FlarePastHire p = f.PastHires[i];
                b.Append("\nQ");
                Join(b, p.Who, p.Day, p.Visitors, p.Cents, p.Flopped ? 1 : 0);
                b.Append('|').Append(Clean(p.Place)).Append('|').Append(Clean(p.Name));
            }
            for (int i = 0; i < f.Answers.Count; i++)
            {
                FlareReviewNote n = f.Answers[i];
                b.Append("\nN|").Append(Clean(n.Key));
                Join(b, n.Person, n.Stars, n.Day, n.Why, n.Quality);
                b.Append('|').Append(Clean(n.Answer));
            }
            for (int i = 0; i < f.Counted.Count; i++)
            {
                FlareStarRow s = f.Counted[i];
                b.Append("\nK|").Append(Clean(s.Key));
                Join(b, s.One, s.Two, s.Three, s.Four, s.Five, s.Eased, s.EasedStars, s.Raised, s.RaisedStars);
            }
            if (f.CountedPosts.Count > 0)
            {
                b.Append("\nJ|");
                for (int i = 0; i < f.CountedPosts.Count; i++)
                {
                    b.Append(i > 0 ? "," : string.Empty).Append(f.CountedPosts[i].ToString(Inv));
                }
            }
            return b.ToString();
        }

        public static string WritePosts(FlareFile f)
        {
            var b = new StringBuilder(f.Posts.Count * 90);
            for (int i = 0; i < f.Posts.Count; i++)
            {
                FlarePost p = f.Posts[i];
                b.Append(i > 0 ? "\nP" : "P");
                Join(b, p.Id, p.Day, p.Hour, (int)p.Author, p.Who, (int)p.Source, (int)p.Tone, p.Tag);
                b.Append('|').Append(Clean(p.Place)).Append('|').Append(Clean(p.Name));
                Join(b, p.Arg, p.Seed, p.Quality, p.Reach, p.Likes, p.Replies, p.Likers, p.Repliers, p.Gained, (p.Viral ? 1 : 0) | (p.Bad ? 2 : 0) | (p.Disclosed ? 4 : 0));
                Join(b, p.Minute, p.ReplyTo);
                Esc(b, p.Text, p.Pic);
                Join(b, p.NetId, p.Token);
                Esc(b, p.AuthorId, p.AuthorName, p.District, p.Topic, p.Reactors, p.Mention);
                Join(b, p.Reposts, p.PlayerLikes, p.Case, (p.Liked ? 1 : 0) | (p.Reposted ? 2 : 0) | (p.Shared ? 4 : 0) | (p.Pending ? 8 : 0), p.When);
                Esc(b, p.NetPic);
            }
            return b.ToString();
        }

        public static FlareFile Read(string account, string posts)
        {
            if (string.IsNullOrEmpty(account))
            {
                return null;
            }
            try
            {
                string[] lines = account.Split('\n');
                string[] h = lines[0].TrimEnd('\r').Split('|');
                if (h.Length < 19 || h[0] != Version)
                {
                    return null;
                }
                var f = new FlareFile
                {
                    Seed = I(h, 1), StartDay = I(h, 2), SettledDay = I(h, 3), Followers = Math.Max(0, I(h, 4)), Reputation = FlareRules.Clamp(I(h, 5, FlareRules.ReputationStart), 0, 100),
                    LastPostDay = I(h, 6, -1), LastPostMinute = I(h, 7, -1), PostsDay = I(h, 8, -1), PostsToday = Math.Max(0, I(h, 9)), LastViralDay = I(h, 10, -100),
                    TotalPosts = Math.Max(0, I(h, 11)), TotalLikes = Math.Max(0, I(h, 12)), NextId = Math.Max(1, I(h, 13, 1)), Unseen = Math.Max(0, I(h, 14)),
                    Following = I(h, 15), CivicSeen = I(h, 16), CareerKey = I(h, 17, -1), NoticeDay = I(h, 19, -1),
                    HypeDay = I(h, 20, -100), ComplaintDay = I(h, 21, -1), NoticedDay = I(h, 22, -1), StoryDay = I(h, 23, -1), ArrestDay = I(h, 24, -1),
                    OnlineDay = I(h, 25, -100), PartnerTagDay = I(h, 26, -1), OthersTagDay = I(h, 27, -1), NeverDay = I(h, 28, -100), NeglectDay = I(h, 29, -100), LedgerDay = I(h, 30, -1),
                    MayorMood = FlareRules.Clamp(I(h, 31), -100, 100), IssueDay = I(h, 32, -1), DiplomaSeen = I(h, 33, -1), CarSince = I(h, 34, -1)
                };
                string[] history = h[18].Split(',');
                for (int i = 0; i < f.History.Length; i++)
                {
                    f.History[i] = i < history.Length ? Math.Max(0, I(history, i, f.Followers)) : f.Followers;
                }
                for (int i = 1; i < lines.Length; i++)
                {
                    string[] c = lines[i].TrimEnd('\r').Split('|');
                    if (c[0] == "D" && c.Length >= 9 && f.Drafts.Count < FlareRules.DraftsMost)
                    {
                        int source = I(c, 2, -1);
                        if (source > 0 && source < Sources)
                        {
                            f.Drafts.Add(new FlareDraft
                            {
                                Id = I(c, 1), Source = (FlareSource)source, Day = I(c, 3), Hour = I(c, 4), Person = I(c, 5, -1), Place = Text(c[6]), Name = Text(c[7]), Arg = I(c, 8)
                            });
                        }
                    }
                    else if (c[0] == "S" && c.Length >= 5 && c[1].Length > 0 && f.Shops.Count < 64)
                    {
                        // a record from before the cell has no flag: its business was drafted when first seen, so it counts as opened
                        f.Shops.Add(new FlareShopSeen
                        {
                            Place = c[1], FirstDay = I(c, 2), Best = Math.Max(0, I(c, 3)), Days = Math.Max(0, I(c, 4)), Opened = c.Length <= 5 || I(c, 5) != 0
                        });
                    }
                    else if (c[0] == "V" && c.Length >= 4 && f.ViralShares.Count < 16)
                    {
                        f.ViralShares.Add(new FlareViralShares { Stock = I(c, 1, -1), Name = Text(c[2]), Day = I(c, 3) });
                    }
                    else if (c[0] == "B" && c.Length >= 4 && c[1].Length > 0 && f.Buzz.Count < 64)
                    {
                        f.Buzz.Add(new FlareBuzz { Place = c[1], Percent = FlareRules.Clamp(I(c, 2), -FlareRules.BuzzMost, FlareRules.BuzzMost), Until = I(c, 3) });
                    }
                    else if (c[0] == "U" && c.Length >= 6)
                    {
                        f.Bio = Text(c[1]);
                        f.Banner = Text(c[2]);
                        f.TierSeen = I(c, 3);
                        f.ReviewWarnDay = I(c, 4, -1);
                        f.ReachDay = I(c, 5, -1);
                        if (c.Length >= 7)
                        {
                            string[] days = c[6].Split(',');
                            for (int d = 0; d < f.ReachDays.Length && d < days.Length; d++)
                            {
                                f.ReachDays[d] = Math.Max(0, I(days, d));
                            }
                        }
                        if (c.Length >= 8)
                        {
                            string[] tierDays = c[7].Split(',');
                            for (int d = 0; d < f.TierDays.Length && d < tierDays.Length; d++)
                            {
                                f.TierDays[d] = I(tierDays, d, -1);
                            }
                        }
                    }
                    else if (c[0] == "M" && c.Length >= 12 && f.Boosts.Count < 32)
                    {
                        f.Boosts.Add(new FlareBoost
                        {
                            Post = I(c, 1), Place = Text(c[2]), FromMinute = I(c, 3), Hours = Math.Max(0, I(c, 4)), Visitors = Math.Max(0, I(c, 5)),
                            Cents = Math.Max(0, I(c, 6)), GivenVisitors = Math.Max(0, I(c, 7)), GivenCents = Math.Max(0, I(c, 8)), Percent = Math.Max(0, I(c, 9)),
                            Hour = I(c, 10, -1), Flags = I(c, 11), PicPlace = c.Length > 12 ? Text(c[12]) : null
                        });
                    }
                    else if (c[0] == "Q" && c.Length >= 8 && f.PastHires.Count < 32)
                    {
                        f.PastHires.Add(new FlarePastHire { Who = I(c, 1), Day = I(c, 2), Visitors = I(c, 3), Cents = I(c, 4), Flopped = I(c, 5) != 0, Place = Text(c[6]), Name = Text(c[7]) });
                    }
                    else if (c[0] == "N" && c.Length >= 7 && f.Answers.Count < 64)
                    {
                        f.Answers.Add(new FlareReviewNote
                        {
                            Key = Text(c[1]), Person = I(c, 2), Stars = I(c, 3), Day = I(c, 4), Why = I(c, 5), Quality = I(c, 6), Answer = c.Length > 7 ? Text(c[7]) : null
                        });
                    }
                    else if (c[0] == "K" && c.Length >= 11 && c[1].Length > 0 && f.Counted.Count < FlareReviewBook.RowsMost)
                    {
                        f.Counted.Add(new FlareStarRow
                        {
                            Key = Text(c[1]), One = Math.Max(0, I(c, 2)), Two = Math.Max(0, I(c, 3)), Three = Math.Max(0, I(c, 4)), Four = Math.Max(0, I(c, 5)), Five = Math.Max(0, I(c, 6)),
                            Eased = Math.Max(0, I(c, 7)), EasedStars = Math.Max(0, I(c, 8)), Raised = Math.Max(0, I(c, 9)), RaisedStars = Math.Max(0, I(c, 10))
                        });
                    }
                    else if (c[0] == "J" && c.Length >= 2)
                    {
                        string[] ids = c[1].Split(',');
                        for (int d = Math.Max(0, ids.Length - FlareReviewBook.PostsKept); d < ids.Length; d++)
                        {
                            int id = I(ids, d, -1);
                            if (id >= 0 && !f.CountedPosts.Contains(id))
                            {
                                f.CountedPosts.Add(id);
                            }
                        }
                    }
                }
                ReadPosts(f, posts);
                for (int i = 1; i < lines.Length; i++)
                {
                    string[] c = lines[i].TrimEnd('\r').Split('|');
                    int key = c.Length >= 2 && c[0] == "R" ? I(c, 1, -1) : -1;
                    if (key >= 0 && f.ReplyLikes.Count < FlareRules.ReplyLikesMost && !f.ReplyLikes.Contains(key))
                    {
                        f.ReplyLikes.Add(key);
                    }
                    long like = c.Length >= 5 && c[0] == "C" ? FlareCommentRules.FromParts(I(c, 1, -1), I(c, 2, -1), I(c, 3, -1), I(c, 4, -1)) : -1;
                    if (like >= 0 && f.CommentLikes.Count < FlareCommentRules.LikesKept && !f.CommentLikes.Contains(like))
                    {
                        f.CommentLikes.Add(like);
                    }
                }
                FlareRules.DropLikesOfGone(f);   // after the posts: a like whose post is gone goes
                return f;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void ReadPosts(FlareFile f, string posts)
        {
            if (string.IsNullOrEmpty(posts))
            {
                return;
            }
            string[] lines = posts.Split('\n');
            for (int i = 0; i < lines.Length && f.Posts.Count < FlareRules.PostsMost; i++)
            {
                string[] c = lines[i].TrimEnd('\r').Split('|');
                if (c[0] != "P" || c.Length < 21)
                {
                    continue;
                }
                int author = I(c, 4, -1), source = I(c, 6, -1), tone = I(c, 7, -1);
                if (author < 0 || author >= Authors || source <= 0 || source >= Sources || tone < 0 || tone >= Tones)
                {
                    continue;   // a kind of a later version's
                }
                int flags = I(c, 20), flags2 = I(c, 36);
                f.Posts.Add(new FlarePost
                {
                    Id = I(c, 1), Day = I(c, 2), Hour = I(c, 3), Author = (FlareAuthor)author, Who = I(c, 5, -1), Source = (FlareSource)source, Tone = (FlareTone)tone, Tag = I(c, 8, -1),
                    Place = Text(c[9]), Name = Text(c[10]), Arg = I(c, 11), Seed = I(c, 12), Quality = I(c, 13), Reach = Math.Max(0, I(c, 14)), Likes = Math.Max(0, I(c, 15)),
                    Replies = Math.Max(0, I(c, 16)), Likers = I(c, 17), Repliers = I(c, 18), Gained = I(c, 19), Viral = (flags & 1) != 0, Bad = (flags & 2) != 0, Disclosed = (flags & 4) != 0,
                    Minute = FlareRules.Clamp(I(c, 21), 0, 59), ReplyTo = I(c, 22, -1), Text = U(c, 23), Pic = U(c, 24), NetId = I(c, 25), Token = I(c, 26), AuthorId = U(c, 27),
                    AuthorName = U(c, 28), District = U(c, 29), Topic = U(c, 30), Reactors = U(c, 31), Mention = U(c, 32), Reposts = Math.Max(0, I(c, 33)),
                    PlayerLikes = Math.Max(0, I(c, 34)), Case = I(c, 35, -1), Liked = (flags2 & 1) != 0, Reposted = (flags2 & 2) != 0, Shared = (flags2 & 4) != 0,
                    Pending = (flags2 & 8) != 0, When = I(c, 37, -1), NetPic = U(c, 38)
                });
            }
        }

        private static void Join(StringBuilder b, params int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                b.Append('|').Append(values[i].ToString(Inv));
            }
        }

        // Typed text and the network's fields: escaped, so that what the player typed is kept as typed ('|' and all).
        private static void Esc(StringBuilder b, params string[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                b.Append('|').Append(FlareNetShare.Esc(values[i]));
            }
        }

        private static string U(string[] c, int at)
        {
            return at < c.Length ? FlareNetShare.Unesc(c[at]) : null;
        }

        private static string Clean(string text)
        {
            return string.IsNullOrEmpty(text) ? string.Empty : text.Replace('|', '/').Replace('\n', ' ').Replace('\r', ' ');
        }

        private static string Text(string field)
        {
            return string.IsNullOrEmpty(field) ? null : field;
        }

        private static int I(string[] c, int at, int otherwise = 0)
        {
            int value;
            return at < c.Length && int.TryParse(c[at], NumberStyles.Integer, Inv, out value) ? value : otherwise;
        }
    }
}

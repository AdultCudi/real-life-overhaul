using System;
using UI.Notification;

namespace RealLifeOverhaul.Flare
{
    /// <summary>What the compose sheet shows of a giveaway: whether its chips are there, how many sizes, and the one line under them.</summary>
    public struct FlareGiveSheet
    {
        public bool Shown;       // the Giveaway chips are in the sheet
        public int Sizes;        // sizes after the "no giveaway" chip (1 to 5)
        public string Line;      // what the sheet says under the chips: why there is none, or what the chosen one costs and brings; null for nothing to say
    }

    /// <summary>
    /// Flare's director, the Giveaway (design money-power 4.5): the compose sheet's chips, the pool taken when the post goes up, what the entrants do to the account, the draw
    /// six hours later, and the rival tycoons' giveaways. A giveaway keeps no state of its own: it is a post of the player's whose Arg says its size and whether it is drawn
    /// (<see cref="FlareGiveRules"/>). COST: nothing per frame; the sheet asks when it is rewritten, a post once, the draw one pass over the posts an hour.
    /// </summary>
    public sealed partial class FlareDirector
    {
        private static readonly string[] DrawnKeys =
        {
            "reallife_wealth_give_drawn", "reallife_wealth_give_drawn_friend", "reallife_wealth_give_drawn_bots"
        };

        /// <summary>Whether giveaways are on at all here: the option on, Flare in the city running, and this machine not a guest of a session (a guest posts the host's way).</summary>
        public bool GiveOn => Running && Settings.Wealth && Settings.WealthGiveaway && !Following && CityOn;

        /// <summary>The sheet's giveaway: its chips and line for the size chosen (0 for none) and the tone the post will have.</summary>
        public FlareGiveSheet GiveSheet(int chosen, FlareTone tone)
        {
            var s = new FlareGiveSheet();
            if (!GiveOn || _file == null || Save == null)
            {
                if (!GiveOn && _file != null && Running && Settings.Wealth && Settings.WealthGiveaway)
                {
                    s.Line = FlareText.T("reallife_wealth_give_off");   // the option is on but Flare in the city does not run here (or this is a guest): say so
                }
                return s;
            }
            int day = Save.Day, level = Prices.Level;
            int left = FlareGiveRules.DaysLeft(_file.Posts, day);
            if (left > 0)
            {
                s.Line = FlareText.Fill("reallife_wealth_give_wait_days", "days", FlareText.N(left));
                return s;
            }
            if (!FlareRules.Counts(_file, day))
            {
                s.Line = FlareText.Fill("reallife_wealth_give_counted_line", "count", FlareRules.PostsCounted.ToString());
                return s;
            }
            s.Sizes = FlareGiveRules.Shown(FlareGame.Spare, level);
            if (s.Sizes == 0)
            {
                s.Line = FlareText.Fill("reallife_wealth_give_poor", "cost", FlareText.Money(FlareGiveRules.Pool(1, level)),
                    "spare", FlareText.Money(FlareGiveRules.Pool(1, level) * FlareGiveRules.SpareTimes));
                return s;
            }
            s.Shown = true;
            if (chosen >= 1 && chosen <= s.Sizes)
            {
                GiveEffect e = GiveFigures(chosen, tone);
                s.Line = FlareText.Fill("reallife_wealth_give_cost", "cost", FlareText.Money(e.Pool), "entrants", FlareText.N(e.Entrants), "followers", FlareText.N(e.Followers));
            }
            return s;
        }

        /// <summary>The chips' words: the none chip, then each size by its winners and prize.</summary>
        public string[] GiveChips(int sizes)
        {
            var chips = new string[Math.Max(0, sizes) + 1];
            chips[0] = FlareText.T("reallife_wealth_give_none");
            for (int i = 1; i < chips.Length; i++)
            {
                chips[i] = FlareText.Fill("reallife_wealth_give_chip", "winners", FlareText.N(FlareGiveRules.Winners[i - 1]),
                    "prize", FlareText.Money(FlareGiveRules.Prize(i, Prices.Level)));
            }
            return chips;
        }

        /// <summary>What a giveaway of a size would do for a post now, as the sheet says it: about, because the tone's fit and the day's repeat are not known until it is up.</summary>
        public GiveEffect GiveFigures(int preset, FlareTone tone)
        {
            int followers = _file != null ? _file.Followers : 0;
            int fit = FlareRules.ToneFit(FlareSource.Life, tone);
            int reach = FlareRules.Reach(followers, FlareRules.Quality(FlareSource.Life, false, false), fit);
            return FlareGiveRules.Effects(preset, Prices.Level, Math.Max(1, reach), followers, fit < FlareRules.BadFit);
        }

        /// <summary>The sheet's why for a giveaway the player cannot post now (a locale key), or null: the old interface shows it in red where the kit shows the line.</summary>
        public string GiveWhy(FlareCompose c)
        {
            int give = GivePreset(c);
            return give > 0 ? GiveRefusal(give) : null;
        }

        // The size of the giveaway a compose asks for, 0 if it asks for none or is not a post of now without a promotion (a promotion is a business's, a giveaway has none).
        private static int GivePreset(FlareCompose c)
        {
            bool ask = c != null && c.Give >= 1 && c.Give <= FlareGiveRules.Presets && c.Kind == FlareSource.Life && c.Draft < 0 && c.PromoteReach <= 0;
            return ask ? c.Give : 0;
        }

        // A giveaway's own words when the player typed none: what it is, what is won and by how many.
        public static string GiveWords(int preset)
        {
            return FlareText.Fill("reallife_wealth_give_text", "prize", FlareText.Money(FlareGiveRules.Prize(preset, Prices.Level)),
                "winners", FlareText.N(FlareGiveRules.Winners[preset - 1]));
        }

        private string GiveRefusal(int preset)
        {
            if (!GiveOn)
            {
                return "reallife_wealth_give_off";
            }
            int day = Save.Day;
            if (FlareGiveRules.DaysLeft(_file.Posts, day) > 0)
            {
                return "reallife_wealth_give_wait";
            }
            if (!FlareRules.Counts(_file, day))
            {
                return "reallife_wealth_give_counted";
            }
            return FlareGiveRules.Pool(preset, Prices.Level) * FlareGiveRules.SpareTimes > FlareGame.Spare ? "reallife_wealth_give_no_money" : null;
        }

        // The pool taken first, as a promotion is, before anything is posted: refused with its reason, nothing taken, when the account cannot pay or the rules say no.
        private bool PayGiveaway(int preset, out long pool, out string why)
        {
            pool = 0;
            why = null;
            if (preset <= 0)
            {
                return true;
            }
            why = GiveRefusal(preset);
            if (why != null)
            {
                return false;
            }
            long amount = FlareGiveRules.Pool(preset, Prices.Level);
            if (!FlareGame.PayGiveaway(amount))
            {
                why = "reallife_wealth_give_no_money";
                return false;
            }
            pool = amount;
            Logger?.Info("Flare: the player pays " + amount + " of prizes for a giveaway of " + FlareGiveRules.Winners[preset - 1] + " x " + FlareGiveRules.Prize(preset, Prices.Level) + ".");
            return true;
        }

        // A pool taken for a post that never went up goes back: nothing was posted if no post of the player's carries an id from this attempt on.
        private void PutGiveawayBack(long pool, int firstId)
        {
            if (pool <= 0 || _file == null)
            {
                return;
            }
            for (int i = _file.Posts.Count - 1; i >= 0; i--)
            {
                FlarePost p = _file.Posts[i];
                if (p.Author == FlareAuthor.Player && p.Id >= firstId && FlareGiveRules.IsGiveaway(p))
                {
                    return;   // it is up: the prizes are owed
                }
            }
            FlareGame.RefundGiveaway(pool);
            Logger?.Info("Flare: the giveaway did not go up, so its " + pool + " is back in the account.");
        }

        // The post is made and the pool taken: who entered, who followed to enter, the likes, the replies it will draw and the talk a very big one gets.
        private void GiveawayUp(FlarePost p, int preset)
        {
            int level = Prices.Level, followers = _file.Followers, reachBefore = p.Reach;
            GiveEffect e = FlareGiveRules.Effects(preset, level, p.Reach, followers, p.Bad);
            p.Reach = Math.Max(p.Reach, e.Entrants);
            p.Likes += e.Likes;
            _file.TotalLikes += e.Likes;
            p.Gained += e.Followers;
            _file.Followers += e.Followers;
            bool press = FlareGiveRules.Showy(e.Pool, level);
            if (press)
            {
                try
                {
                    FlareBridges.Press?.Invoke(FlareGiveRules.ShowOffTenths);
                }
                catch (Exception ex)
                {
                    Logger?.Warn("Flare: the talk about a very big giveaway could not be told (" + ex.Message + ").");
                }
            }
            if (Meta.Dev.Verbose)
            {
                bool pass = e.Followers <= FlareGiveRules.GainTimes * followers + FlareGiveRules.GainPlus && e.Entrants <= FlareGiveRules.EntrantsMost && p.Reach >= reachBefore
                            && (!p.Bad || e.Followers == 0);
                Logger?.Info("Flare check (a giveaway goes up): size " + preset + ", pool " + e.Pool + ", " + e.Entrants + " entered (" + e.Strangers + " strangers), " + e.Followers
                             + " new followers of " + followers + (e.Stingy ? ", a stingy prize in front of a wide reach" : string.Empty) + (p.Bad ? ", a post that went badly" : string.Empty)
                             + (press ? ", talked of as showing off" : string.Empty) + ": " + (pass ? "PASS" : "FAIL"));
            }
        }

        // One pass an hour, in the hour's Out step: the player's giveaways six hours old are drawn. A guest draws none (the host does), and with the option off a pending one waits.
        private void Draws(int day, int hour)
        {
            if (!GiveOn || _file == null)
            {
                return;
            }
            long now = FlareLiveRules.Now(day, hour, 0);
            for (int i = 0; i < _file.Posts.Count; i++)
            {
                FlarePost p = _file.Posts[i];
                if (FlareGiveRules.DrawDue(p, now, day))
                {
                    Draw(p);
                }
            }
        }

        // The draw: winners, what bots took, a friend who liked it and won one; the account tells the player in a notice (always: it is what they paid for).
        private void Draw(FlarePost p)
        {
            int preset = FlareGiveRules.PresetOf(p.Arg), level = Prices.Level;
            int winners = FlareGiveRules.Winners[preset - 1];
            long prize = FlareGiveRules.Prize(preset, level);
            int fakes = FlareGiveRules.Bots(_file.Seed, p.Id) ? FlareGiveRules.Fakes(winners) : 0;
            int real = winners - fakes;
            string friend = null;
            int person = FriendWinner(p, real);
            if (person >= 0)
            {
                friend = FriendName(person);
                int variant = FlareRules.Roll(_file.Seed, p.Id, FlareGiveRules.SaltFriend + 1) % FlareGiveRules.FriendTexts;
                try
                {
                    FlareBridges.FriendWon?.Invoke(person, prize, variant);
                }
                catch (Exception e)
                {
                    Logger?.Warn("Flare: a friend's win could not be told (" + e.Message + ").");
                }
            }
            p.Arg = FlareGiveRules.DrawnArg + preset;
            string followers = FlareText.N(Math.Max(0, p.Gained));
            if (fakes > 0)
            {
                Tell(NotificationType.Warning, DrawnKeys[2], _openFeed, "real", FlareText.N(real), "winners", FlareText.N(winners), "fakes", FlareText.N(fakes), "prize", FlareText.Money(prize),
                    "followers", followers);
            }
            else if (friend != null)
            {
                Tell(NotificationType.Success, DrawnKeys[1], _openFeed, "count", FlareText.N(winners), "prize", FlareText.Money(prize), "friend", friend, "followers", followers);
            }
            else
            {
                Tell(NotificationType.Success, DrawnKeys[0], _openFeed, "count", FlareText.N(winners), "prize", FlareText.Money(prize), "followers", followers);
            }
            if (Meta.Dev.Verbose)
            {
                bool pass = real >= 1 && real + fakes == winners && FlareGiveRules.IsDrawn(p.Arg);
                Logger?.Info("Flare check (a giveaway is drawn): size " + preset + ", " + winners + " winners of " + prize + " (" + fakes + " fake)"
                             + (friend != null ? ", " + friend + " won one" : string.Empty) + ": " + (pass ? "PASS" : "FAIL"));
            }
            Changed();
        }

        // The closest of the friends who liked the post, if the draw falls to them: a seeded roll against the share of the entrants who win.
        private int FriendWinner(FlarePost p, int winners)
        {
            ReadPeople();
            int best = -1, closeness = -1;
            for (int i = 0; i < _people.Count; i++)
            {
                FlarePerson f = _people[i];
                if (f.Index < 0 || f.Index > 30 || (p.Likers & (1 << f.Index)) == 0 || !f.Follows || f.Age < FlareGiveRules.FriendAge || f.Closeness <= closeness)
                {
                    continue;
                }
                best = f.Index;
                closeness = f.Closeness;
            }
            if (best < 0 || FlareRules.Roll(_file.Seed, p.Id, FlareGiveRules.SaltFriend) >= FlareGiveRules.FriendChance(winners, p.Reach))
            {
                return -1;
            }
            return best;
        }

        private string FriendName(int person)
        {
            for (int i = 0; i < _people.Count; i++)
            {
                if (_people[i].Index == person)
                {
                    return _people[i].First;
                }
            }
            return string.Empty;
        }

        // A rival's giveaway is paid out of their worth when the post goes up. Short of the pool, or with the option off, it is one of their ordinary lines: never a claim that is not true.
        private void TycoonGave(FlarePost p, int day)
        {
            if (!FlareGiveRules.IsTycoonGive(p.Arg))
            {
                return;
            }
            int preset = p.Arg - FlareGiveRules.TycoonGiveArg;
            long pool = FlareGiveRules.Pool(preset, Prices.Level), paid = 0;
            int index = TycoonVoice(p.Name);
            if (Settings.Wealth && Settings.WealthGiveaway && index >= 0 && FlareBridges.TycoonPay != null)
            {
                try
                {
                    paid = FlareBridges.TycoonPay(index, pool);
                }
                catch (Exception e)
                {
                    Logger?.Warn("Flare: a rival's giveaway could not be paid (" + e.Message + ").");
                }
            }
            p.Arg = FlareGiveRules.TycoonSettled(p.Arg, paid, pool, FlareRules.Roll(FlareLiveRules.CitySeed(_file), day, 951) % FlareLiveRules.TycoonLines);
            if (!FlareGiveRules.IsTycoonGive(p.Arg))
            {
                Logger?.Info("Flare: " + p.Name + " could not give " + pool + " away, so posts an ordinary line.");
            }
        }

        // ---- the tests

        /// <summary>Test: the smallest giveaway posted for real and drawn at once; what it cost, who entered and who won in a notice and a line of the log.</summary>
        public void TestGiveaway()
        {
            if (!TestReady("a giveaway"))
            {
                return;
            }
            Guarded(() =>
            {
                if (!GiveOn)
                {
                    Tell(NotificationType.Warning, "reallife_wealth_give_test_off", null);
                    Logger?.Info("Flare check (a giveaway): giveaways are off here (the option, the residents' side or a guest's machine): not run.");
                    return;
                }
                var c = new FlareCompose { Kind = FlareSource.Life, Give = 1 };
                string why = GiveRefusal(1);
                if (why == null && !Compose(c, out why))
                {
                    why = why ?? "reallife_wealth_give_off";
                }
                if (why != null)
                {
                    Tell(NotificationType.Warning, "reallife_wealth_give_test_refused", null, "why", FlareText.T(why));
                    Logger?.Info("Flare check (a giveaway): not posted (" + why + "): not run.");
                    return;
                }
                for (int i = _file.Posts.Count - 1; i >= 0; i--)
                {
                    FlarePost p = _file.Posts[i];
                    if (FlareGiveRules.IsGiveaway(p) && FlareGiveRules.IsPending(p.Arg))
                    {
                        Draw(p);
                        return;
                    }
                }
            });
        }

        /// <summary>Test: the first rival gives a prize away now, paid from their worth, or the notice says what stops it.</summary>
        public void TestTycoonGiveaway()
        {
            if (!TestReady("a rival's giveaway"))
            {
                return;
            }
            Guarded(() =>
            {
                ReadTycoons();
                if (_tycoonsIn.Count == 0)
                {
                    Tell(NotificationType.Warning, "reallife_wealth_give_test_no_rival", null);
                    Logger?.Info("Flare check (a rival's giveaway): no rival tycoon is in play (the end game is not reached, or this is a session): not run.");
                    return;
                }
                FlareTycoon t = _tycoonsIn[0];
                int preset = FlareGiveRules.TycoonPreset(t.Worth, t.Spare, Prices.Level);
                if (preset == 0)
                {
                    Tell(NotificationType.Warning, "reallife_wealth_give_test_no_spare", null, "name", t.Name);
                    Logger?.Info("Flare check (a rival's giveaway): " + t.Name + " cannot spare a prize over their floor (worth " + t.Worth + ", spare " + t.Spare + "): not run.");
                    return;
                }
                int day = Save.Day, id = _file.NextId++;
                var p = new FlarePost
                {
                    Id = id, Author = FlareAuthor.Tycoon, Source = FlareSource.BusinessPost, Who = FlareRules.Clamp(t.Index, 0, FlareLiveRules.TycoonVoices - 1),
                    Arg = FlareGiveRules.TycoonArg(preset), Name = t.Name, Seed = FlareRules.Roll(FlareLiveRules.CitySeed(_file), id, 17) * 1000, Reach = 20000, Likes = 400,
                    Topic = "business"
                };
                FlareLiveRules.SetAt(p, FlareLiveRules.Now(day, Save.Hour, FlareGame.MinuteOfDay % 60));
                long before = t.Worth;
                TycoonGave(p, day);
                bool gave = FlareGiveRules.IsTycoonGive(p.Arg);
                _file.Posts.Add(p);
                Logger?.Info("Flare check (a rival's giveaway): " + t.Name + " size " + preset + ", pool " + FlareGiveRules.Pool(preset, Prices.Level) + " from a worth of " + before + ": "
                             + (gave ? "PASS" : "it came to an ordinary line (the option is off or the pool could not be paid)"));
                Tell(NotificationType.Info, gave ? "reallife_wealth_give_test_rival" : "reallife_wealth_give_test_no_spare", _openFeed, "name", t.Name);
                Changed();
            });
        }
    }
}

using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Flare
{
    /// <summary>What a giveaway on Flare does, in whole numbers: its five sizes, what they cost and bring, who is turned off by a stingy one, when it is drawn and how a rival tycoon gives.</summary>
    public struct GiveEffect
    {
        public int Preset;       // 1 to 5, 0 for none
        public long Pool;        // whole money, taken from the player's account when the post goes up
        public int Strangers;    // people who came across it only because of the prize
        public int Entrants;     // everyone who saw it and entered, the post's own reach included
        public int Followers;    // new followers, after those who back out
        public int Likes;        // likes the strangers add
        public bool Stingy;      // a small prize under a wide reach: the city doubts it and some who entered back out
    }

    /// <summary>
    /// The player's giveaway on Flare and the rival tycoons' (design money-power 4.5). Game-free, no state of its own: a pending giveaway is a post of the player's whose
    /// <see cref="FlarePost.Arg"/> is <see cref="GiveArg"/> plus its size, drawn once it is <see cref="DrawHours"/> old (Arg <see cref="DrawnArg"/> plus the size). Every figure is
    /// whole money at the start's prices and turned into today's by <see cref="PriceRules"/>. Nothing here runs per frame: the sheet asks when it is rewritten, the director once
    /// when the post goes up and once an hour for the draw.
    /// </summary>
    public static class FlareGiveRules
    {
        public const int Presets = 5;                       // the sizes of a giveaway
        public static readonly int[] Winners = { 3, 5, 10, 25, 100 };   // people who win, by size
        public static readonly int[] PrizeAtStart = { 25, 100, 250, 1000, 5000 };   // what each wins, at the start's prices: 75, 500, 2,500, 25,000 and 500,000 in all
        public const int GiveArg = 100;                     // a pending giveaway's Arg is this plus its size: 10 to 29 are a friend's life topics, which nothing here may be taken for
        public const int DrawnArg = 200;                    // ...and drawn: this plus its size
        public const int TycoonGiveArg = 30;                // a rival's giveaway post: this plus its size (the moves use 10 to 21, the everyday lines 0 to 2)
        public const int SpareTimes = 2;                    // a size shows only when the spare cash is this many times its pool: the player is left something to live on
        public const int WeekDays = 7;                      // days between two giveaways
        public const int DrawHours = 6;                     // game hours from the post to the draw
        public const int DrawDays = 3;                      // a post older than this many days is no longer drawn (it has come and gone)
        public const int StrangerPer = 8;                   // one stranger comes across it for each of this much of the pool, at the start's prices
        public const int EntrantsMost = 20000;              // who can enter, however big the prize
        public const int EntryShare = 400;                  // thousandths of those who enter who follow the account to do it
        public const int StayShare = 700;                   // thousandths of those who followed who stay once the draw is done (three in ten leave)
        public const int GainTimes = 3, GainPlus = 100;     // a giveaway cannot more than quadruple an account: at most this many times its followers, plus this
        public const int StingyPreset = 1;                  // the size whose prize is under 40 at the start's prices
        public const int StingyEntrants = 200;              // a small prize in front of this many reads as a boast: the city doubts it
        public const int StingyOut = 200;                   // thousandths of the new followers who back out of a stingy one
        public const int BotsChance = 167;                  // thousandths of the giveaways (one in six) that bots take a part of

        /// <summary>The bots' chance as the Guide says it, in whole percent: a figure reads the same in every language, words beside it would not.</summary>
        public static int BotsPercent => (int)Math.Round(BotsChance / 10.0);
        public const int BotsShare = 200;                   // thousandths of the winners who turn out to be fake accounts
        public const int ShowOffPool = 50000;               // a pool this big, at the start's prices, is talked about as showing off
        public const int ShowOffTenths = 3;                 // ...the press it gets, in tenths of a point
        public const int RepliesBase = 2, RepliesPer = 300, RepliesLeast = 3, RepliesMost = 12;   // the city's replies: 2 and one for each 300 who saw it, 3 to 12
        public const int FriendChanceLeast = 50, FriendChanceMost = 900;   // thousandths: a friend who liked it wins one, by the share of the entrants who win
        public const int FriendAffection = 2;               // points a friend who wins one comes closer
        public const int FriendAge = 21;                    // only a grown friend is among the winners
        public const int FriendTexts = 3;                   // the variants of the text a friend who won sends
        public const int TycoonChance = 80;                 // thousandths of the days a tycoon posts at all that they give something away
        public const int TycoonShare = 5;                   // a rival gives at most this many in ten thousand of their worth
        public const int TycoonLeast = 3, TycoonMost = 4;   // the sizes a rival gives: never the pocket ones, never the biggest
        public const int SaltBots = 872, SaltFriend = 873, SaltTycoon = 960;

        public static bool IsPending(int arg) => arg > GiveArg && arg <= GiveArg + Presets;

        public static bool IsDrawn(int arg) => arg > DrawnArg && arg <= DrawnArg + Presets;

        public static bool IsTycoonGive(int arg) => arg > TycoonGiveArg && arg <= TycoonGiveArg + Presets;

        /// <summary>The size (1 to 5) of a giveaway's Arg, pending or drawn; 0 for any other Arg.</summary>
        public static int PresetOf(int arg) => IsPending(arg) ? arg - GiveArg : IsDrawn(arg) ? arg - DrawnArg : 0;

        /// <summary>A post of the player's own that is a giveaway, pending or drawn.</summary>
        public static bool IsGiveaway(FlarePost p) => p != null && p.Author == FlareAuthor.Player && p.Source == FlareSource.Life && PresetOf(p.Arg) > 0;

        /// <summary>A prize at today's prices, whole money.</summary>
        public static long Prize(int preset, int level)
        {
            return preset < 1 || preset > Presets ? 0L : (long)Math.Round((double)PriceRules.At(PrizeAtStart[preset - 1], level));
        }

        /// <summary>The whole pool, winners times prize, at today's prices.</summary>
        public static long Pool(int preset, int level) => preset < 1 || preset > Presets ? 0L : Winners[preset - 1] * Prize(preset, level);

        /// <summary>How many sizes the player may be shown: those whose pool is at most half the spare cash (they come in order of price).</summary>
        public static int Shown(long spare, int level)
        {
            int n = 0;
            while (n < Presets && Pool(n + 1, level) * SpareTimes <= spare)
            {
                n++;
            }
            return n;
        }

        /// <summary>Days before the next giveaway may go up (0 when it may now), from the player's own posts.</summary>
        public static int DaysLeft(IReadOnlyList<FlarePost> posts, int day)
        {
            int last = -1000;
            for (int i = 0; posts != null && i < posts.Count; i++)
            {
                FlarePost p = posts[i];
                if (IsGiveaway(p) && p.Day > last)
                {
                    last = p.Day;
                }
            }
            return Math.Max(0, last + WeekDays - day);
        }

        /// <summary>What a giveaway of this size does to a post that reached <paramref name="reach"/> people, for an account with <paramref name="followers"/>.</summary>
        public static GiveEffect Effects(int preset, int level, int reach, int followers, bool bad)
        {
            var e = new GiveEffect { Preset = preset };
            if (preset < 1 || preset > Presets)
            {
                e.Preset = 0;
                return e;
            }
            e.Pool = Pool(preset, level);
            long per = Math.Max(1L, (long)Math.Round((double)PriceRules.At(StrangerPer, level)));
            e.Strangers = (int)Math.Min(EntrantsMost, e.Pool / per);
            long own = Math.Max(0, reach);
            e.Entrants = (int)Math.Min(EntrantsMost, own + e.Strangers);
            e.Likes = (int)(Math.Max(0L, e.Entrants - own) * FlareRules.LikeShare / 1000);
            e.Stingy = preset == StingyPreset && e.Entrants >= StingyEntrants;
            if (bad)
            {
                return e;   // a post that went down badly gains nobody, and the prize is spent all the same
            }
            long gain = (long)e.Entrants * EntryShare / 1000 * StayShare / 1000;
            gain = Math.Min(gain, (long)GainTimes * Math.Max(0, followers) + GainPlus);
            if (e.Stingy)
            {
                gain -= gain * StingyOut / 1000;
            }
            e.Followers = (int)Math.Max(0L, gain);
            return e;
        }

        /// <summary>The city's replies under a giveaway: more than under an ordinary post, more the wider it was seen.</summary>
        public static int Replies(int reach) => FlareRules.Clamp(RepliesBase + Math.Max(0, reach) / RepliesPer, RepliesLeast, RepliesMost);

        /// <summary>Whether bots took a part of this giveaway: one in six, by the post alone.</summary>
        public static bool Bots(int seed, int postId) => FlareRules.Roll(seed, postId, SaltBots) < BotsChance;

        /// <summary>How many of the winners were fake accounts (at least one), when bots took a part.</summary>
        public static int Fakes(int winners) => Math.Max(1, Math.Min(winners - 1, winners * BotsShare / 1000));

        /// <summary>A pool big enough to be talked about as showing off.</summary>
        public static bool Showy(long pool, int level) => pool >= (long)Math.Round((double)PriceRules.At(ShowOffPool, level));

        /// <summary>The chance, in thousandths, that a friend who liked the post is one of the winners: the share of entrants who win, held to a few in a hundred at the least.</summary>
        public static int FriendChance(int winners, int entrants)
        {
            int share = entrants > 0 ? (int)Math.Min(1000L, (long)winners * 1000 / entrants) : FriendChanceMost;
            return FlareRules.Clamp(share, FriendChanceLeast, FriendChanceMost);
        }

        /// <summary>Whether the draw of this pending giveaway is due: six hours have passed since it went up, and it is not too old to matter.</summary>
        public static bool DrawDue(FlarePost p, long nowMinutes, int day)
        {
            return IsGiveaway(p) && IsPending(p.Arg) && nowMinutes >= p.At + DrawHours * 60L && day - p.Day <= DrawDays;
        }

        /// <summary>The size a rival tycoon gives: the largest of 3 and 4 whose pool is at most 5 in 10,000 of their worth and no more than what they can spare; 0 for none.</summary>
        public static int TycoonPreset(long worth, long spare, int level)
        {
            int best = 0;
            for (int preset = TycoonLeast; preset <= TycoonMost; preset++)
            {
                long pool = Pool(preset, level);
                if (pool * 10000 <= worth * TycoonShare && pool <= spare)
                {
                    best = preset;
                }
            }
            return best;
        }

        /// <summary>The Arg a rival's post ends with: the giveaway's own when the pool was paid in full, else their ordinary line's, never a claim that is not true.</summary>
        public static int TycoonSettled(int arg, long paid, long pool, int ordinary) => pool > 0 && paid >= pool ? arg : ordinary;

        /// <summary>The Arg of a rival's giveaway of this size.</summary>
        public static int TycoonArg(int preset) => TycoonGiveArg + preset;

        /// <summary>Whether a rival's post on a day is a giveaway: a few of the days they post at all, and only if their worth allows a size.</summary>
        public static bool TycoonGives(int seed, int day) => FlareRules.Roll(seed, day, SaltTycoon) < TycoonChance;
    }
}

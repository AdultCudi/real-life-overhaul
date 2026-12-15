namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// The locale keys of wealth's lines that come in variants, written out whole as the text checks read them, and the one seeded pick among them. A line the player sees often has
    /// several variants; the pick comes from the save's seed, the person and how many gifts they have had, so the same moment reads the same after a reload and the same gift is not
    /// said twice running. Game-free.
    /// </summary>
    public static class WealthKeys
    {
        /// <summary>Their thanks for a taken gift, by tier (flowers, a present, a fine gift, a lavish gift, a ridiculous gift): three each.</summary>
        public static readonly string[][] Thanks =
        {
            new[] { "reallife_wealth_gift_thanks_0_1", "reallife_wealth_gift_thanks_0_2", "reallife_wealth_gift_thanks_0_3" },
            new[] { "reallife_wealth_gift_thanks_1_1", "reallife_wealth_gift_thanks_1_2", "reallife_wealth_gift_thanks_1_3" },
            new[] { "reallife_wealth_gift_thanks_2_1", "reallife_wealth_gift_thanks_2_2", "reallife_wealth_gift_thanks_2_3" },
            new[] { "reallife_wealth_gift_thanks_3_1", "reallife_wealth_gift_thanks_3_2", "reallife_wealth_gift_thanks_3_3" },
            new[] { "reallife_wealth_gift_thanks_4_1", "reallife_wealth_gift_thanks_4_2", "reallife_wealth_gift_thanks_4_3" }
        };

        /// <summary>A gold digger's thanks for a small gift (it is small), and for a grand one (it is not).</summary>
        public static readonly string[] GoldSmall = { "reallife_wealth_gift_gold_small_1", "reallife_wealth_gift_gold_small_2" };
        public static readonly string[] GoldBig = { "reallife_wealth_gift_gold_big_1", "reallife_wealth_gift_gold_big_2" };

        /// <summary>A romantic's thanks for one of the first three, and a kind soul's for one of the two grandest.</summary>
        public static readonly string[] Romantic = { "reallife_wealth_gift_romantic_1", "reallife_wealth_gift_romantic_2" };
        public static readonly string[] Kind = { "reallife_wealth_gift_kind_1", "reallife_wealth_gift_kind_2" };

        /// <summary>A gift that mended a quarrel, and one the window held back (they take it gladly, and nothing more moves).</summary>
        public static readonly string[] Mended = { "reallife_wealth_gift_mended_1", "reallife_wealth_gift_mended_2" };
        public static readonly string[] Full = { "reallife_wealth_gift_full_1", "reallife_wealth_gift_full_2" };

        /// <summary>Nothing taken: too much for how well they know the giver, an insult, a proud person who will not be bought out of a quarrel.</summary>
        public static readonly string[] TooMuch = { "reallife_wealth_gift_toomuch_1", "reallife_wealth_gift_toomuch_2" };
        public static readonly string[] Offended = { "reallife_wealth_gift_offended_1", "reallife_wealth_gift_offended_2", "reallife_wealth_gift_offended_3" };
        public static readonly string[] Cross = { "reallife_wealth_gift_cross_1", "reallife_wealth_gift_cross_2" };

        /// <summary>The text a greedy person sends when they lean, by tier (lavish, ridiculous): four each.</summary>
        public static readonly string[][] Hint =
        {
            new[] { "reallife_wealth_hint_3_1", "reallife_wealth_hint_3_2", "reallife_wealth_hint_3_3", "reallife_wealth_hint_3_4" },
            new[] { "reallife_wealth_hint_4_1", "reallife_wealth_hint_4_2", "reallife_wealth_hint_4_3", "reallife_wealth_hint_4_4" }
        };

        /// <summary>What they say when the player rings after a hint, by tier: two each.</summary>
        public static readonly string[][] Ask =
        {
            new[] { "reallife_wealth_ask_3_1", "reallife_wealth_ask_3_2" },
            new[] { "reallife_wealth_ask_4_1", "reallife_wealth_ask_4_2" }
        };

        /// <summary>The player's gift, by tier: what the call asks, one line each.</summary>
        public static readonly string[] TierAsk =
        {
            "reallife_wealth_ask_tier_0", "reallife_wealth_ask_tier_1", "reallife_wealth_ask_tier_2", "reallife_wealth_ask_tier_3", "reallife_wealth_ask_tier_4"
        };

        /// <summary>The button of each gift.</summary>
        public static readonly string[] TierButton =
        {
            "reallife_wealth_btn_tier_0", "reallife_wealth_btn_tier_1", "reallife_wealth_btn_tier_2", "reallife_wealth_btn_tier_3", "reallife_wealth_btn_tier_4"
        };

        // ---- money for somebody who says no to a plan

        /// <summary>What the call asks at each offer (a little, well, a lot), and the button of each.</summary>
        public static readonly string[] PaidAsk = { "reallife_wealth_paid_ask_0", "reallife_wealth_paid_ask_1", "reallife_wealth_paid_ask_2" };
        public static readonly string[] PaidButton = { "reallife_wealth_btn_offer_0", "reallife_wealth_btn_offer_1", "reallife_wealth_btn_offer_2" };

        /// <summary>Their words when they take it, for a rough day and for a week with no free hour; when they decline; when they are insulted; and "not for free".</summary>
        public static readonly string[] PaidTakesMood = { "reallife_wealth_paid_takes_mood_1", "reallife_wealth_paid_takes_mood_2", "reallife_wealth_paid_takes_mood_3" };
        public static readonly string[] PaidTakesBusy = { "reallife_wealth_paid_takes_busy_1", "reallife_wealth_paid_takes_busy_2", "reallife_wealth_paid_takes_busy_3" };
        public static readonly string[] PaidDeclines = { "reallife_wealth_paid_declines_1", "reallife_wealth_paid_declines_2", "reallife_wealth_paid_declines_3" };
        public static readonly string[] PaidOffended = { "reallife_wealth_paid_offended_1", "reallife_wealth_paid_offended_2", "reallife_wealth_paid_offended_3" };
        public static readonly string[] PaidExpects = { "reallife_wealth_paid_expects_1", "reallife_wealth_paid_expects_2", "reallife_wealth_paid_expects_3" };

        // ---- money to keep a night quiet

        /// <summary>What the call asks at each offer (half, what they would ask, double), and the button of each.</summary>
        public static readonly string[] HushAsk = { "reallife_wealth_hush_ask_0", "reallife_wealth_hush_ask_1", "reallife_wealth_hush_ask_2" };
        public static readonly string[] HushButton = { "reallife_wealth_btn_hush_0", "reallife_wealth_btn_hush_1", "reallife_wealth_btn_hush_2" };

        public static readonly string[] HushTakes = { "reallife_wealth_hush_takes_1", "reallife_wealth_hush_takes_2", "reallife_wealth_hush_takes_3" };
        public static readonly string[] HushDeclines = { "reallife_wealth_hush_declines_1", "reallife_wealth_hush_declines_2" };
        public static readonly string[] HushOffended = { "reallife_wealth_hush_offended_1", "reallife_wealth_hush_offended_2" };
        public static readonly string[] HushExposes = { "reallife_wealth_hush_exposes_1", "reallife_wealth_hush_exposes_2" };

        /// <summary>Their own text to the player when the night comes out.</summary>
        public static readonly string[] KnowerTold = { "reallife_wealth_knower_told_1", "reallife_wealth_knower_told_2", "reallife_wealth_knower_told_3" };

        /// <summary>The text of a greedy knower who comes back for more; what they say when the player rings; and the words after each answer.</summary>
        public static readonly string[] DemandText = { "reallife_wealth_demand_text_1", "reallife_wealth_demand_text_2", "reallife_wealth_demand_text_3" };
        public static readonly string[] DemandAsk = { "reallife_wealth_demand_ask_1", "reallife_wealth_demand_ask_2" };
        public static readonly string[] DemandPaid = { "reallife_wealth_demand_paid_1", "reallife_wealth_demand_paid_2" };
        public static readonly string[] DemandLast = { "reallife_wealth_demand_last_1", "reallife_wealth_demand_last_2" };
        public static readonly string[] DemandTalked = { "reallife_wealth_demand_talked_1", "reallife_wealth_demand_talked_2" };
        public static readonly string[] DemandLetGo = { "reallife_wealth_demand_letgo_1", "reallife_wealth_demand_letgo_2" };

        // ---- the rivals

        /// <summary>The City Ledger's piece when a tycoon's secret does not hold.</summary>
        public static readonly string[] PaperRival = { "reallife_wealth_paper_rival_1", "reallife_wealth_paper_rival_2", "reallife_wealth_paper_rival_3" };

        /// <summary>One key of a pool, by the seeded roll of the save, the person and a number that moves with what they have had (a gift count).</summary>
        public static string Pick(string[] pool, int seed, int person, int moves, int salt)
        {
            return pool[WealthRules.Roll(seed, WealthCatalogue.SaltLine, person * 31 + salt, moves) * pool.Length / 1000];
        }

        /// <summary>The key of their thanks for a taken gift: the one reason that holds first (the window full, a quarrel mended, who they are), else the tier's own.</summary>
        public static string ThanksFor(GiftResult r, SocialTrait passion, int seed, int person, int moves)
        {
            if (r.Full)
            {
                return Pick(Full, seed, person, moves, 1);
            }
            if (r.Mended)
            {
                return Pick(Mended, seed, person, moves, 2);
            }
            if ((passion & SocialTrait.GoldDigger) != 0)
            {
                return r.Tier < WealthCatalogue.SmallBelow ? Pick(GoldSmall, seed, person, moves, 3) : Pick(GoldBig, seed, person, moves, 4);
            }
            if ((passion & SocialTrait.Romantic) != 0 && r.Tier <= WealthCatalogue.RomanticThrough)
            {
                return Pick(Romantic, seed, person, moves, 5);
            }
            if ((passion & SocialTrait.KindSoul) != 0 && r.Tier >= WealthCatalogue.KindFrom)
            {
                return Pick(Kind, seed, person, moves, 6);
            }
            return Pick(Thanks[WealthCatalogue.Clamp(r.Tier, 0, Thanks.Length - 1)], seed, person, moves, 7 + r.Tier);
        }

        /// <summary>The key of their words when a gift is not taken.</summary>
        public static string RefusalFor(GiftOutcome outcome, int seed, int person, int moves)
        {
            return outcome == GiftOutcome.Offended ? Pick(Offended, seed, person, moves, 20) : outcome == GiftOutcome.Cross ? Pick(Cross, seed, person, moves, 21)
                : Pick(TooMuch, seed, person, moves, 22);
        }
    }
}

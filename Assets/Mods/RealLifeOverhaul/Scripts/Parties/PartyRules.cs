using System;

namespace RealLifeOverhaul.Parties
{
    /// <summary>
    /// The rules of a party with friends, game-free: time as the game counts it, the seeded draws, the cap that refills over a
    /// window (<see cref="Lift"/>), what a party costs, who it holds, what somebody answers and why, whether they turn up, how
    /// it went and what it is worth to each who came. Whole numbers and the save's own seed only, so every machine reads the
    /// same. Nothing here allocates.
    /// </summary>
    public static class PartyRules
    {
        public const int PurposeAnswer = 811, PurposeFar = 812, PurposeRough = 813, PurposeShow = 814, PurposeInvite = 815, PurposeHost = 816;
        public const int PurposeFound = 817;   // word gets out that the guests were paid
        public const int PurposeStaff = 821, PurposeRivalKind = 822, PurposeRivalWhen = 823, PurposeInvitePlace = 824;

        /// <summary>The game minute a day's hour starts at, as the game's own clock counts (day x 1440 + hour x 60).</summary>
        public static int Stamp(int day, int hour) => day * 1440 + hour * 60;

        /// <summary>
        /// The game minute a planned company event is moved to by the test button: this hour while the hour is less than
        /// EventLateMinutes less EventTestMargin in, else the next one. The event's look comes a second or more later, at a clock that
        /// may have run several minutes, and it is called off once that is past EventLateMinutes from its start.
        /// </summary>
        public static int EventTestStart(int now)
        {
            int hour = now / 60 * 60;
            return now - hour < PartyCatalogue.EventLateMinutes - PartyCatalogue.EventTestMargin ? hour : hour + 60;
        }

        /// <summary>
        /// Travel: how many of the host's parties that are booked and not yet begun start in the days of a trip that sets off on <paramref name="fromDay"/> and lasts <paramref name="days"/>
        /// (the day it sets off to the day before it is back), and the money paid for them that a miss would keep. A party missed gives nothing back; called off in time it gives part.
        /// </summary>
        public static int BookedBetween(PartyFile f, int fromDay, int days, out int paid)
        {
            paid = 0;
            int count = 0;
            for (int i = 0; f != null && days > 0 && i < f.Parties.Count; i++)
            {
                Party p = f.Parties[i];
                if (p != null && p.State == PartyState.Planned && p.Day >= fromDay && p.Day < fromDay + days)
                {
                    count++;
                    paid += Math.Max(0, p.Paid);
                }
            }
            return count;
        }

        /// <summary>Saturday or Sunday, as the game names its days: day 1 is a Monday.</summary>
        public static bool Weekend(int day) => day >= 1 && (day - 1) % 7 >= 5;

        /// <summary>A number from 0 to 999, always the same for the same save, purpose and two subjects.</summary>
        public static int Roll(int seed, int purpose, int a, int b)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)seed) * 16777619u;
                h = (h ^ (uint)purpose) * 16777619u;
                h = (h ^ (uint)a) * 16777619u;
                h = (h ^ (uint)b) * 16777619u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return (int)(h % 1000u);
            }
        }

        /// <summary>A text as a number for <see cref="Roll"/>, worked out letter by letter: the same on every machine, which the runtime's own hash of a text is not.</summary>
        public static int Hash(string text)
        {
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; text != null && i < text.Length; i++)
                {
                    h = (h ^ text[i]) * 16777619u;
                }
                return (int)h;
            }
        }

        // ------------------------------------------------------------------------------------------------- the cap

        /// <summary>
        /// What counts against the cap on a day, per mille: every gain of the last window of days, in full (a gain dated after
        /// today, a clock set back, counts too). So the gains of any window of days never come to more than the cap.
        /// </summary>
        public static int Counted(Lift lift, int day, int window)
        {
            int sum = 0;
            for (int i = 0; lift != null && i < lift.Gains.Count; i++)
            {
                sum += day - lift.Gains[i].Day < window ? lift.Gains[i].Amount : 0;
            }
            return Math.Min(1000, sum);
        }

        /// <summary>What is still felt of a lift on a day, per mille: each gain wears off evenly over the window from the day it was given.</summary>
        public static int Faded(Lift lift, int day, int window)
        {
            long sum = 0;
            window = Math.Max(1, window);
            for (int i = 0; lift != null && i < lift.Gains.Count; i++)
            {
                int age = Math.Max(0, day - lift.Gains[i].Day);
                sum += age < window ? (long)lift.Gains[i].Amount * (window - age) / window : 0;
            }
            return (int)Math.Min(1000L, sum);
        }

        /// <summary>
        /// Gives what there is room for of a worth (per mille of the cap) and returns it: never more than the cap less what the
        /// window already holds, however many parties or events ask and however the money was split.
        /// </summary>
        public static int Give(Lift lift, int day, int window, int worth)
        {
            int gain = PartyCatalogue.Clamp(worth, 0, 1000 - Counted(lift, day, window));
            if (gain <= 0)
            {
                return 0;
            }
            int last = lift.Gains.Count - 1;
            if (last >= 0 && lift.Gains[last].Day == day)
            {
                lift.Gains[last] = new LiftGain { Day = day, Amount = lift.Gains[last].Amount + gain };
            }
            else
            {
                lift.Gains.Add(new LiftGain { Day = day, Amount = gain });
            }
            return gain;
        }

        /// <summary>Drops the gains a window has left behind; true when none is left.</summary>
        public static bool Prune(Lift lift, int day, int window)
        {
            for (int i = lift.Gains.Count - 1; i >= 0; i--)
            {
                if (day - lift.Gains[i].Day >= window)
                {
                    lift.Gains.RemoveAt(i);
                }
            }
            return lift.Gains.Count == 0;
        }

        // ------------------------------------------------------------------------------------------------- money and room

        /// <summary>The food and drink a head at a place, at a price level: at a venue of the player's own the goods at cost.</summary>
        public static int HeadCost(PartyTier tier, PartyPlace place, bool own, int level)
        {
            int share = own ? PartyCatalogue.OwnShare : PartyCatalogue.PlaceShare[PartyCatalogue.Clamp((int)place, 0, PartyCatalogue.PlaceShare.Length - 1)];
            return Math.Max(1, PriceRules.At(PartyCatalogue.HeadBase(tier) * share / 100, level));
        }

        /// <summary>What a party costs: a head for everybody who said yes and for the host.</summary>
        public static int Cost(PartyTier tier, PartyPlace place, bool own, int level, int coming)
        {
            return HeadCost(tier, place, own, level) * (Math.Max(0, coming) + 1);
        }

        // ------------------------------------------------------------------------------------------------- paying people to come (wealth_party)

        /// <summary>
        /// Whether somebody's soft no can be turned by a fee at a level of what the host pays (1 a little, 2 well, 3 a lot): a rough day, something else on or a long way to come from
        /// level 1, a shift they would have to give up from level 2. Never somebody who does not know the host well, is still cross, or is asleep: money does not buy those.
        /// </summary>
        public static bool PayCan(PartyAnswer answer, int level)
        {
            return level >= 1 && (answer == PartyAnswer.Busy || answer == PartyAnswer.RoughDay || answer == PartyAnswer.Far
                                  || (answer == PartyAnswer.Working && level >= PartyCatalogue.PayWorkingFrom));
        }

        /// <summary>What a head is paid to come at a level of paying, at a price level, whole money; 0 for none.</summary>
        public static int Fee(int level, int priceLevel)
        {
            int at = PartyCatalogue.Clamp(level, 0, PartyCatalogue.PayLevels);
            return at <= 0 ? 0 : Math.Max(1, PriceRules.At(PartyCatalogue.PayFee[at], priceLevel));
        }

        /// <summary>What a VIP table costs at a price level, whole money.</summary>
        public static int TableCost(int priceLevel) => Math.Max(1, PriceRules.At(PartyCatalogue.TableFee, priceLevel));

        /// <summary>A table is kept for a party at a nightclub's bar that is not the player's own: at their own there is nobody to pay.</summary>
        public static bool CanTable(PartyPlace place, bool own) => place == PartyPlace.Bar && !own;

        /// <summary>The strangers a host who pays people to come fills the room with: what room there is left after those coming, never more than <see cref="PartyCatalogue.ExtrasMost"/>.</summary>
        public static int Hired(int level, int capacity, int coming)
        {
            return level <= 0 ? 0 : PartyCatalogue.Clamp(capacity - Math.Max(0, coming), 0, PartyCatalogue.ExtrasMost);
        }

        /// <summary>
        /// What a party costs with paid guests, a hired crowd and a table: a head of food and drink for everybody in the room and the host, a fee for every paid guest and
        /// stranger, and the table.
        /// </summary>
        public static int Cost(PartyTier tier, PartyPlace place, bool own, int level, int coming, int extras, int fee, int paid, bool table)
        {
            long cost = (long)HeadCost(tier, place, own, level) * (Math.Max(0, coming) + Math.Max(0, extras) + 1) + (long)Math.Max(0, fee) * (Math.Max(0, paid) + Math.Max(0, extras));
            return (int)Math.Min(int.MaxValue / 2, cost + (table ? TableCost(level) : 0));
        }

        /// <summary>Guests a place holds, by its floor: a guest to <see cref="PartyCatalogue.SqmPerGuest"/> square metres, within the place's bounds.</summary>
        public static int Capacity(PartyPlace place, int sqm)
        {
            int most = PartyCatalogue.GuestsMost[PartyCatalogue.Clamp((int)place, 0, PartyCatalogue.GuestsMost.Length - 1)];
            return sqm <= 0 ? PartyCatalogue.GuestsLeast : PartyCatalogue.Clamp(sqm / PartyCatalogue.SqmPerGuest, PartyCatalogue.GuestsLeast, most);
        }

        /// <summary>What comes back when the host calls a party or an event off so long before its start, per cent of what was paid.</summary>
        public static int RefundShare(int start, int now)
        {
            int ahead = start - now;
            return ahead >= PartyCatalogue.EarlyHours * 60 ? PartyCatalogue.RefundEarly : ahead >= PartyCatalogue.LeadHours * 60 ? PartyCatalogue.RefundLate
                : PartyCatalogue.RefundLast;
        }

        public static int Refund(int paid, int start, int now) => (int)((long)Math.Max(0, paid) * RefundShare(start, now) / 100);

        // ------------------------------------------------------------------------------------------------- who comes

        /// <summary>A quarrel that keeps somebody away: stood up, snapped at, their money kept or a break-up, in the last days.</summary>
        public static bool Quarrelled(SocialPerson p, int today)
        {
            for (int i = 0; i < p.Memories.Count; i++)
            {
                MemoryCode code = p.Memories[i].Code;
                if ((code == MemoryCode.StoodUp || code == MemoryCode.Rude || code == MemoryCode.NotRepaid || code == MemoryCode.BreakUp)
                    && today - p.Memories[i].Day <= PartyCatalogue.QuarrelDays)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// What somebody answers to an invitation, by the first reason that holds, from what the social life keeps of them:
        /// how close they are, a quarrel, their sleep and working hours, the district, the day they are having, and a draw
        /// for something else on. The same for a save, a party and a person.
        /// </summary>
        public static PartyAnswer Answer(int seed, int party, SocialPerson p, PartyPlace place, int day, int hour, int today, int district)
        {
            if (p == null || !p.Met || p.Drifted)
            {
                return PartyAnswer.NotClose;
            }
            if (Quarrelled(p, today))
            {
                return PartyAnswer.Quarrel;
            }
            bool close = p.IsFamily || p.Together || p.Stage >= SocialStage.Friend;
            if (!close && p.Closeness < (place == PartyPlace.Home ? PartyCatalogue.HomeCloseness : PartyCatalogue.VenueCloseness))
            {
                return PartyAnswer.NotClose;
            }
            if (p.Asleep(hour))
            {
                return PartyAnswer.Asleep;
            }
            if (!p.FreeAt(hour, Weekend(day)))
            {
                return PartyAnswer.Working;
            }
            bool away = district >= 0 && p.District != district;
            if (away && !p.MovedIn && (p.Has(SocialTrait.Homebody) || (!close && Roll(seed, PurposeFar, party, p.Index) < PartyCatalogue.FarChance)))
            {
                return PartyAnswer.Far;
            }
            if (p.Mood <= -2 && !p.IsFamily && Roll(seed, PurposeRough, party, p.Index) < PartyCatalogue.RoughChance)
            {
                return PartyAnswer.RoughDay;
            }
            if (!p.Has(SocialTrait.Reliable) && !p.IsFamily && !p.Together
                && Roll(seed, PurposeAnswer, party, p.Index) < (p.Has(SocialTrait.Flaky) ? PartyCatalogue.BusyFlaky : PartyCatalogue.BusyChance))
            {
                return PartyAnswer.Busy;
            }
            return PartyAnswer.Yes;
        }

        /// <summary>Whether somebody who said yes turns up, by the odds the social life cancels any plan with (never the reliable), drawn once a party.</summary>
        public static bool ShowsUp(int seed, int party, SocialPerson p, PartyPlace place)
        {
            if (p == null || !p.Met)
            {
                return false;
            }
            int odds = (int)Math.Round(SocialRules.CancelOdds(p, PartyCatalogue.KindOf(place), false) * 1000f);
            return Roll(seed, PurposeShow, party, p.Index) >= odds;
        }

        // ------------------------------------------------------------------------------------------------- how it went

        /// <summary>
        /// A party's quality, 0 to 100: its tier, how many of those who said yes came, the home it was held in (tidiness,
        /// power, water; a venue has none of these), and a host who came late or was gone at the end.
        /// </summary>
        public static int Quality(PartyTier tier, PartyPlace place, int came, int coming, HomeFacts home, bool late, bool left, int extras = 0, int room = 0, bool table = false)
        {
            int q = PartyCatalogue.TierQuality[PartyCatalogue.Clamp((int)tier, 0, PartyCatalogue.TierQuality.Length - 1)];
            extras = Math.Max(0, extras);
            if (coming + extras > 0)
            {
                int turnout = (came + extras) * 100 / (coming + extras);   // the hired crowd always comes
                q += turnout >= PartyCatalogue.TurnoutGood ? PartyCatalogue.TurnoutBonus : turnout < PartyCatalogue.TurnoutPoor ? PartyCatalogue.TurnoutPenalty : 0;
            }
            if (place == PartyPlace.Home)
            {
                if (home.Tidy >= 0)
                {
                    q += home.Tidy >= PartyCatalogue.TidyGood ? PartyCatalogue.TidyBonus : home.Tidy < PartyCatalogue.TidyPoor ? PartyCatalogue.TidyPenalty : 0;
                }
                q += home.Dark ? PartyCatalogue.DarkPenalty : 0;
                q += home.Dry ? PartyCatalogue.DryPenalty : 0;
            }
            q += late ? PartyCatalogue.LatePenalty : 0;
            q += left ? PartyCatalogue.LeftPenalty : 0;
            q += extras > 0 && room > 0 && (came + extras) * 100 >= room * PartyCatalogue.RoomShare ? PartyCatalogue.RoomBonus : 0;   // a hired crowd fills the room
            q += table ? PartyCatalogue.TableQuality : 0;
            return PartyCatalogue.Clamp(q, 0, 100);
        }

        /// <summary>
        /// What a party is worth to one who came, per mille of the week's cap: its tier, how it went and how much it is their
        /// kind of thing (the social life's own liking, 0.7 to 1.4). A bad party is worth nothing.
        /// </summary>
        public static int Worth(PartyTier tier, int quality, SocialPerson p, PartyPlace place, bool table = false)
        {
            if (quality < PartyCatalogue.BadBelow)
            {
                return 0;
            }
            int liking = (int)Math.Round(SocialRules.Liking(p, PartyCatalogue.KindOf(place)) * 1000f);
            long worth = (long)PartyCatalogue.TierWorth[PartyCatalogue.Clamp((int)tier, 0, PartyCatalogue.TierWorth.Length - 1)] * quality / 100 * liking / 1000;
            worth = (long)Math.Round(SocialPassionRules.Party(p, worth));   // a social butterfly takes a party for half as much again (Social/SocialPassionRules)
            worth = table ? worth * PartyCatalogue.TableWorth / 1000 : worth;   // a table: sooner at the cap, never past it (Points and the window bind)
            return (int)Math.Min(1000L, worth);
        }

        /// <summary>
        /// A share of the cap as points for one figure, never past the ceiling parties stop at: what is already at or over it
        /// gains nothing, so no number of parties makes a close friend or a partner by itself.
        /// </summary>
        public static float Points(float cap, int gain, float now)
        {
            float points = cap * gain / 1000f;
            float room = PartyCatalogue.Ceiling - now;
            return room <= 0f ? 0f : Math.Min(points, room);
        }
    }
}

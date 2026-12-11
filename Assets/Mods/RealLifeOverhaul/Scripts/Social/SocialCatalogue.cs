using System;
using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>One thing to do together: where, what it costs a head, how long it takes, what it is worth.</summary>
    public sealed class OutingDef
    {
        public PlanKind Kind;
        public string Name;            // locale key: "coffee"
        public string Offer;           // what they say when it is proposed, with {place} and {cost}
        public string[] Match;         // parts of the game's business type names that will do as the venue; null = anywhere
        public int BaseCost;           // per head, at the start's prices
        public int Cost => Prices.At(BaseCost);   // per head, at the prices of now (Prices.Level)
        public int Minutes;            // game minutes spent inside
        public bool SeatedRest;        // rested as in the game's own cinema seat through the time skip (before the settlement)
        public string MealItem;        // the game's food item whose saturation fills the player after a completed outing
        public int From, To;           // hours of the day it can be agreed for (To may be past midnight: 27 = 3 in the morning)
        public float Energy;           // of the game's hundred, to the player
        public float Familiarity, Affection, Trust;   // points it is worth, before liking and how it went
        public SocialStage Needs = SocialStage.Acquaintance;
        public string Caption;         // shown while the time passes
        public string Transaction;
        public MemoryCode Memory;
        public string[] After;         // what they say afterwards when it went well
        public string Invite;          // the text they send when it is their idea
        public string InviteSoon;      // the same when they spoke less than a week ago and the Invite speaks of a time apart; null = Invite fits any gap

        /// <summary>The text they send when it is their idea, for this many whole days since they last had contact: one that claims a week only once it has been one.</summary>
        public string InviteFor(int apartDays) => InviteSoon != null && apartDays < SocialDateRules.GreetWeekDays ? InviteSoon : Invite;
    }

    /// <summary>
    /// Something to talk about: their openers, the player's two answers (the first the warm one) and what each gets back; and
    /// what they say to an answer the player types (a call's composer), by what it is read as (SocialComposerRules.Read).
    /// </summary>
    public sealed class SocialTopic
    {
        public int Id;
        public string[] Open;
        public string ReplyA, ReplyB;
        public string ReactA, ReactB;
        public bool BothFine;          // the second answer is a joke, not a slight
        public string[] TypedGood;     // their answer to typed words read as good news: its own line where one fits, else the glad lines
        public string[] TypedBad;      // ...as bad news: its own line where one fits, else the sorry or the neutral lines
        public SocialRead YesIs;       // what a bare yes means to its question: good news, bad news, or not clear
        public SocialRead NoIs;        // ...and a bare no
    }

    /// <summary>The social life's data: names, outings, every line. Free of game types; every key in full, for the catalogue check.</summary>
    public static class SocialCatalogue
    {
        internal static readonly string[] Women =
        {
            "Dana", "Priya", "Marisol", "Keisha", "Hannah", "Mei", "Sofia", "Nadia", "Ruth", "Imani", "Greta", "Yuki", "Carmen", "Leila", "Bridget", "Tasha",
            "Ines", "Chloe", "Farah", "Odette", "Rosa", "Anika", "Joan", "Zoe"
        };
        internal static readonly string[] Men =
        {
            "Marcus", "Theo", "Luis", "Dev", "Sam", "Kofi", "Anton", "Ray", "Jun", "Malik", "Pete", "Emil", "Hugo", "Omar", "Declan", "Victor",
            "Andre", "Nico", "Tariq", "Walt", "Bao", "Felix", "Isaac", "Ronan"
        };
        internal static readonly string[] Surnames =
        {
            "Whitlock", "Okafor", "Reyes", "Castellano", "Brennan", "Nakamura", "Petrov", "Delgado", "Abara", "Lindqvist", "Morrow", "Shah", "Oyelaran", "Fitzgerald",
            "Kowalski", "Tran", "Haddad", "Mercer", "Vasquez", "Blum", "Achebe", "Sorensen", "Quinn", "Batista", "Ferrante", "Novak", "Idowu", "Halloran",
            "Yoon", "Marchetti", "Dupree", "Kaplan"
        };

        // More names for the people met after the first eight, who also draw on the lists above. Kept apart from them, so
        // the first eight are dealt as they always were.
        internal static readonly string[] LaterWomen =
        {
            "Abigail", "Amara", "Astrid", "Beatriz", "Camille", "Daphne", "Elena", "Esme", "Fatima", "Gemma", "Harriet", "Ingrid", "Isla", "Jasmine",
            "Kaia", "Lucia", "Maeve", "Mira", "Naomi", "Olivia", "Paloma", "Petra", "Rania", "Rhea", "Saoirse", "Selma", "Talia", "Thandi", "Ursula",
            "Valeria", "Wendy", "Ximena", "Yasmin", "Zara", "Anya", "Clara", "Elif", "Freya", "Lorna", "Noor"
        };
        internal static readonly string[] LaterMen =
        {
            "Aaron", "Ade", "Ali", "Ben", "Bruno", "Caleb", "Dario", "Eamon", "Elias", "Femi", "Gareth", "Hassan", "Ivan", "Jonah", "Kenji", "Lars",
            "Leon", "Mateo", "Mikhail", "Nate", "Oscar", "Pablo", "Rafael", "Rohan", "Sean", "Silas", "Tomas", "Umar", "Vikram", "Wesley", "Xavier",
            "Yusuf", "Zane", "Arjun", "Callum", "Diego", "Gabriel", "Henrik", "Joel", "Stefan"
        };
        internal static readonly string[] LaterSurnames =
        {
            "Abbott", "Adeyemi", "Almeida", "Andersen", "Bauer", "Bianchi", "Carver", "Chen", "Costa", "Dalton", "Dimitriou", "Ellison", "Eze",
            "Fischer", "Garrow", "Gupta", "Hartley", "Hoang", "Jensen", "Kaur", "Keane", "Larsen", "Lowell", "Mahmoud", "Mendes", "Moreau", "Navarro",
            "Osei", "Park", "Pereira", "Ramsey", "Rinaldi", "Rossi", "Santos", "Schmidt", "Sato", "Thorne", "Ueda", "Varga", "Walsh", "Weber",
            "Wolfe", "Xu", "Yilmaz", "Zielinski", "Kim", "Lopez", "Okoro"
        };

        /// <summary>What they do for a living, as it is said after "a".</summary>
        public static readonly string[] Jobs =
        {
            "reallife_social_job_barista", "reallife_social_job_nurse", "reallife_social_job_teacher", "reallife_social_job_mechanic", "reallife_social_job_cook",
            "reallife_social_job_accountant", "reallife_social_job_bartender", "reallife_social_job_cabbie", "reallife_social_job_designer",
            "reallife_social_job_electrician", "reallife_social_job_librarian", "reallife_social_job_courier", "reallife_social_job_trainer",
            "reallife_social_job_florist", "reallife_social_job_reporter", "reallife_social_job_retired"
        };

        public static readonly string[] TraitNames =
        {
            "reallife_social_trait_punctual", "reallife_social_trait_late", "reallife_social_trait_generous", "reallife_social_trait_careful",
            "reallife_social_trait_sporty", "reallife_social_trait_foodie", "reallife_social_trait_nightowl", "reallife_social_trait_homebody",
            "reallife_social_trait_reliable", "reallife_social_trait_flaky", "reallife_social_trait_supportive", "reallife_social_trait_envious"
        };

        public static readonly string[] StageNames =
        {
            "reallife_social_stage_stranger", "reallife_social_stage_acquaintance", "reallife_social_stage_friend", "reallife_social_stage_close",
            "reallife_social_stage_dating", "reallife_social_stage_partner"
        };
        public const string StageFamily = "reallife_social_stage_family";
        public const string StageLivesWith = "reallife_social_stage_lives_with";
        public const string StageDrifted = "reallife_social_stage_drifted";

        /// <summary>Why the player cannot lose touch with somebody, by LoseBlock (None and NotKnown have no line).</summary>
        public static readonly string[] LoseBlocks =
        {
            null, null, "reallife_social_lose_no_family", "reallife_social_lose_no_oldfriend", "reallife_social_lose_no_together", "reallife_social_lose_no_home",
            "reallife_social_lose_no_plan", "reallife_social_lose_no_money", "reallife_social_lose_no_flare"
        };

        public static readonly string[] MoodNames =
        {
            "reallife_social_mood_rough", "reallife_social_mood_low", "reallife_social_mood_fine", "reallife_social_mood_good", "reallife_social_mood_great"
        };

        /// <summary>Under the contact's name, by origin.</summary>
        public static readonly string[] OriginDesc =
        {
            "reallife_contact_mom_desc", "reallife_contact_friend_desc", "reallife_social_desc_gym", "reallife_social_desc_work", "reallife_social_desc_cart",
            "reallife_social_desc_neighbour", "reallife_social_desc_helped", "reallife_social_desc_customer", "reallife_social_desc_online", "reallife_social_desc_event",
            "reallife_social_desc_street"
        };

        /// <summary>The first text in a new contact's thread, by origin.</summary>
        public static readonly string[] OriginWelcome =
        {
            "reallife_text_mom_welcome", "reallife_text_friend_welcome", "reallife_social_welcome_gym", "reallife_social_welcome_work", "reallife_social_welcome_cart",
            "reallife_social_welcome_neighbour", "reallife_social_welcome_helped", "reallife_social_welcome_customer", "reallife_social_welcome_online",
            "reallife_social_welcome_event", "reallife_social_welcome_street"
        };

        /// <summary>What they say when they walk up, two ways each, by origin (from Gym on).</summary>
        public static readonly string[][] MeetOpen =
        {
            null, null,
            new[] { "reallife_social_meet_gym_1", "reallife_social_meet_gym_2" },
            new[] { "reallife_social_meet_work_1", "reallife_social_meet_work_2" },
            new[] { "reallife_social_meet_cart_1", "reallife_social_meet_cart_2" },
            new[] { "reallife_social_meet_neighbour_1", "reallife_social_meet_neighbour_2" },
            new[] { "reallife_social_meet_helped_1", "reallife_social_meet_helped_2" },
            new[] { "reallife_social_meet_customer_1", "reallife_social_meet_customer_2" },
            new[] { "reallife_social_meet_online_1", "reallife_social_meet_online_2" },
            new[] { "reallife_social_meet_event_1", "reallife_social_meet_event_2" },
            new[] { "reallife_social_meet_street_1", "reallife_social_meet_street_2" }
        };

        // Never two that contradict each other.
        internal static readonly SocialTrait[][] TraitPairs =
        {
            new[] { SocialTrait.Punctual, SocialTrait.Sporty }, new[] { SocialTrait.Late, SocialTrait.Generous }, new[] { SocialTrait.Foodie, SocialTrait.Supportive },
            new[] { SocialTrait.NightOwl, SocialTrait.Flaky }, new[] { SocialTrait.Homebody, SocialTrait.Reliable }, new[] { SocialTrait.Careful, SocialTrait.Envious },
            new[] { SocialTrait.Generous, SocialTrait.NightOwl }, new[] { SocialTrait.Reliable, SocialTrait.Foodie }, new[] { SocialTrait.Sporty, SocialTrait.Supportive },
            new[] { SocialTrait.Punctual, SocialTrait.Careful }, new[] { SocialTrait.Late, SocialTrait.Homebody }, new[] { SocialTrait.Flaky, SocialTrait.Generous }
        };

        /// <summary>
        /// Rolls the first <see cref="SocialRules.BaseCast"/> people of a new save into the start of
        /// <paramref name="people"/>: Mom, Alex and one person to be met at each place. The same people for a seed, whatever
        /// the array's length; the slots after them are left as they are. Whoever is open to a romance is then made to fit the
        /// player (<see cref="FitToPlayer"/>): of the sex <paramref name="interest"/> asks for, near <paramref name="playerAge"/>.
        /// </summary>
        public static void MakeCast(SocialPerson[] people, int seed, int day, int daysPerYear, int districts, int playerAge = 0, int interest = RomanceRules.Anyone)
        {
            var random = new Random(seed);
            daysPerYear = Math.Max(8, daysPerYear);
            districts = Math.Max(1, districts);
            int count = Math.Min(people.Length, SocialRules.BaseCast);

            // Dealt without replacement: no two share a first name or a surname.
            int[] first = Shuffled(random, Math.Min(Women.Length, Men.Length));
            int[] last = Shuffled(random, Surnames.Length);
            int[] pairs = Shuffled(random, TraitPairs.Length);
            int[] jobs = Shuffled(random, Jobs.Length - 1);   // the last job is "retired": Mom's
            int romances = 0;

            for (int i = 0; i < count; i++)
            {
                var origin = (SocialOrigin)i;
                var p = new SocialPerson { Index = i, Origin = origin, Seed = random.Next(1, int.MaxValue) };
                p.Female = origin == SocialOrigin.Family || random.Next(2) == 0;
                p.Traits = TraitPairs[pairs[i]][0] | TraitPairs[pairs[i]][1];
                p.District = random.Next(districts);
                p.Birthday = 1 + random.Next(daysPerYear);
                p.Wants = (PlanKind)random.Next((int)PlanKind.Walk + 1);
                p.WantsDay = day;
                p.Mood = 0;
                switch (origin)
                {
                    case SocialOrigin.Family:
                        p.Name = "Mom";
                        p.Age = 56 + random.Next(10);
                        p.Job = Jobs.Length - 1;
                        p.Traits = SocialTrait.Supportive | SocialTrait.Reliable | SocialTrait.Homebody;
                        p.FreeFrom = 9;
                        p.FreeTo = 21;
                        p.Met = true;
                        p.MetDay = 0;
                        p.Familiarity = 80f;
                        p.Affection = 70f;
                        p.Trust = 75f;
                        p.Stage = SocialStage.Friend;
                        p.Shared = 9;
                        break;
                    case SocialOrigin.OldFriend:
                        p.Name = "Alex";
                        p.Age = 24 + random.Next(14);
                        p.Job = jobs[i];
                        p.Met = true;
                        p.MetDay = 0;
                        p.Familiarity = 55f;
                        p.Affection = 45f;
                        p.Trust = 45f;
                        p.Stage = SocialStage.Friend;
                        p.Shared = 4;
                        p.FreeFrom = 17;
                        p.FreeTo = 24;
                        break;
                    default:
                        p.Name = (p.Female ? Women[first[i]] : Men[first[i]]) + " " + Surnames[last[i]];
                        p.Age = 22 + random.Next(34);
                        p.Job = origin == SocialOrigin.Gym && random.Next(3) == 0 ? Array.IndexOf(Jobs, "reallife_social_job_trainer") : jobs[i];
                        if (origin == SocialOrigin.Gym)
                        {
                            p.Traits |= SocialTrait.Sporty;
                        }
                        // Office hours, shifts that end in the afternoon, nights.
                        int shape = p.Has(SocialTrait.NightOwl) ? 2 : random.Next(3);
                        p.FreeFrom = shape == 0 ? 17 : shape == 1 ? 14 : 11;
                        p.FreeTo = shape == 0 ? 23 : shape == 1 ? 22 : 18;
                        // About half could become more than friends, and never fewer than two.
                        p.Compatible = (p.Age < 50 && random.Next(2) == 0) || (romances < 2 && i >= SocialRules.BaseCast - 2);
                        if (p.Compatible)
                        {
                            romances++;
                            if (FitToPlayer(p, true, playerAge, interest))
                            {
                                p.Name = (p.Female ? Women[first[i]] : Men[first[i]]) + " " + Surnames[last[i]];   // (named for the sex they now are)
                            }
                        }
                        break;
                }
                p.LastContactDay = day;
                p.StageDay = day;
                p.AgeDay = day;   // the rolled age is their age today, in a save that took the mod up late too
                FixLook(p);   // after the rolls, so the rest of the cast is dealt the same for a seed
                people[i] = p;
            }
            OneTrainer(people, jobs);
            for (int i = 0; i < count; i++)
            {
                _ = people[i].Passion;   // each one's passion, from their own seed on a stream of its own: no roll of the cast above is touched
            }
        }

        // A gym person who trains people is the one trainer: whoever else was dealt it has the job the gym person was dealt.
        // No roll is made here, so the rest of the cast is the same for a seed.
        private static void OneTrainer(SocialPerson[] people, int[] jobs)
        {
            int gym = (int)SocialOrigin.Gym;
            int trainer = Array.IndexOf(Jobs, "reallife_social_job_trainer");
            if (gym >= people.Length || gym >= jobs.Length || people[gym] == null || people[gym].Job != trainer || jobs[gym] == trainer)
            {
                return;
            }
            for (int i = 0; i < Math.Min(people.Length, SocialRules.BaseCast); i++)
            {
                SocialPerson p = people[i];
                if (i != gym && p != null && p.Origin != SocialOrigin.Family && p.Job == trainer)
                {
                    p.Job = jobs[gym];
                }
            }
        }

        private const int NameTries = 24;   // rolled names tried for one nobody has, before the lists are walked in turn

        /// <summary>
        /// Somebody new for slot <paramref name="index"/> past the first eight, to be met at <paramref name="origin"/>: a woman
        /// (<paramref name="sex"/> 1), a man (0) or either (-1), with a full name none of the first <paramref name="count"/>
        /// of <paramref name="people"/> has. Everything else is rolled from the cast's seed and the slot, so the same slot of
        /// a save is the same person on every machine. Never the gym's trainer or retired: the first eight hold those.
        /// Open to a romance, they are made to fit the player (<see cref="FitToPlayer"/>). Allocates the person and a few name
        /// strings; made once, when somebody is about to be met.
        /// </summary>
        public static SocialPerson MakeNew(int index, SocialOrigin origin, int sex, int castSeed, int day, int daysPerYear, int districts,
            SocialPerson[] people, int count, int playerAge = 0, int interest = RomanceRules.Anyone)
        {
            return MakeRolled(index, SocialRules.SlotSeed(castSeed, index), origin, sex, day, daysPerYear, districts, people, count, playerAge, interest);
        }

        /// <summary>
        /// As <see cref="MakeNew"/>, everything rolled from <paramref name="seed"/> instead of the slot's own: for whoever takes
        /// the slot of somebody the player lost touch with (<see cref="SocialRules.ReplaceSeed"/>).
        /// </summary>
        public static SocialPerson MakeRolled(int index, int seed, SocialOrigin origin, int sex, int day, int daysPerYear, int districts,
            SocialPerson[] people, int count, int playerAge = 0, int interest = RomanceRules.Anyone)
        {
            var random = new Random(seed);
            daysPerYear = Math.Max(8, daysPerYear);
            districts = Math.Max(1, districts);
            bool rolledFemale = random.Next(2) == 0;
            var p = new SocialPerson { Index = index, Origin = origin, Seed = random.Next(1, int.MaxValue), Female = sex < 0 ? rolledFemale : sex == 1 };
            SocialTrait[] pair = TraitPairs[random.Next(TraitPairs.Length)];
            p.Traits = pair[0] | pair[1];
            if (origin == SocialOrigin.Gym)
            {
                p.Traits |= SocialTrait.Sporty;
            }
            p.District = random.Next(districts);
            p.Birthday = 1 + random.Next(daysPerYear);
            p.Wants = (PlanKind)random.Next((int)PlanKind.Walk + 1);
            p.WantsDay = day;
            p.Age = 22 + random.Next(34);
            int trainer = Array.IndexOf(Jobs, "reallife_social_job_trainer");
            p.Job = random.Next(Jobs.Length - 2);   // neither retired (the last) nor the trainer, skipped below
            p.Job += p.Job >= trainer ? 1 : 0;
            int shape = p.Has(SocialTrait.NightOwl) ? 2 : random.Next(3);
            p.FreeFrom = shape == 0 ? 17 : shape == 1 ? 14 : 11;
            p.FreeTo = shape == 0 ? 23 : shape == 1 ? 22 : 18;
            p.Compatible = p.Age < 50 && random.Next(2) == 0;
            FitToPlayer(p, sex < 0, playerAge, interest);   // (before the name: it is of the sex they now are)
            p.Name = FreeName(random, p.Female, people, count);
            p.LastContactDay = day;
            p.StageDay = day;
            p.AgeDay = day;
            _ = p.Passion;   // their passion, from their own seed on a stream of its own (SocialPassionRules.Roll)
            return p;
        }

        private const int FitSalt = 7001;   // theirs alone: the roll of an age near the player's, apart from every roll the cast makes

        /// <summary>
        /// Makes somebody open to a romance fit the player they will be met by: of the sex the player is interested in (only when
        /// <paramref name="sexOpen"/>: nobody has asked for one in particular), and of an age that stays near the player's through
        /// every birthday (<see cref="RomanceRules.AgeSteady"/>: one on the edge of the gap is made again like one beyond it, since
        /// a birthday on either side would take them out of it for part of every year). The age is rolled from the person's own seed
        /// and a stream of its own, so no other roll of the cast moves. True if their sex or age changed. With the player's age not
        /// known (0) and anyone wanted nothing changes. Allocates one generator; made once a person.
        /// </summary>
        internal static bool FitToPlayer(SocialPerson p, bool sexOpen, int playerAge, int interest)
        {
            if (p == null || !p.Compatible)
            {
                return false;
            }
            bool changed = false;
            if (sexOpen && !RomanceRules.SexFits(interest, p.Female))
            {
                p.Female = interest == RomanceRules.Women;
                changed = true;
            }
            if (playerAge > 0 && !RomanceRules.AgeSteady(p.Age, playerAge))
            {
                p.Age = RomanceRules.AgeNear(playerAge, new Random(SocialRules.SlotSeed(p.Seed, FitSalt)).Next());
                changed = true;
            }
            return changed;
        }

        // A first name and a surname from both lists that nobody of the cast has yet.
        private static string FreeName(Random random, bool female, SocialPerson[] people, int count)
        {
            string[] firsts = female ? Women : Men, laterFirsts = female ? LaterWomen : LaterMen;
            int firstCount = firsts.Length + laterFirsts.Length, lastCount = Surnames.Length + LaterSurnames.Length;
            for (int t = 0; t < NameTries; t++)
            {
                string name = Pick(firsts, laterFirsts, random.Next(firstCount)) + " " + Pick(Surnames, LaterSurnames, random.Next(lastCount));
                if (!Taken(people, count, name))
                {
                    return name;
                }
            }
            int start = random.Next(firstCount * lastCount);
            for (int k = 0; k < firstCount * lastCount; k++)
            {
                int at = (start + k) % (firstCount * lastCount);
                string name = Pick(firsts, laterFirsts, at / lastCount) + " " + Pick(Surnames, LaterSurnames, at % lastCount);
                if (!Taken(people, count, name))
                {
                    return name;
                }
            }
            return Pick(firsts, laterFirsts, 0) + " " + Pick(Surnames, LaterSurnames, 0);   // more people than names: never with these lists
        }

        private static string Pick(string[] first, string[] then, int at) => at < first.Length ? first[at] : then[at - first.Length];

        private static bool Taken(SocialPerson[] people, int count, string name)
        {
            for (int i = 0; i < Math.Min(count, people.Length); i++)
            {
                if (people[i] != null && string.Equals(people[i].Name, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Mom and Alex get the one fixed look of Phone/Contacts/FixedPeople, the same in every game: their gender, age and seed
        /// are set from there and nowhere else, and a look kept from the street is dropped. True if anything changed.
        /// </summary>
        public static bool FixLook(SocialPerson p)
        {
            if (p == null || (p.Origin != SocialOrigin.Family && p.Origin != SocialOrigin.OldFriend) || !FixedPeople.TryGet((int)p.Origin, out FixedPeople.Entry fixedLook))
            {
                return false;
            }
            bool changed = p.Female != fixedLook.Female || p.Age != fixedLook.Age || p.Seed != fixedLook.Seed || p.Look != null;
            p.Female = fixedLook.Female;
            p.Age = fixedLook.Age;
            p.Seed = fixedLook.Seed;
            p.Look = null;
            return changed;
        }

        /// <summary>
        /// As <see cref="FixLook"/>, at the moment somebody is stood in the world or drawn: the record is put right if it is one
        /// of the two, and the repair is noted (FixedPeople.Mended) for the log and the one notice. Allocates nothing unless it repaired.
        /// </summary>
        public static bool FixedFor(SocialPerson p, string where)
        {
            if (!FixLook(p))
            {
                return false;
            }
            FixedPeople.Mended(p.Name, where, p.Female, p.Age, p.Seed);
            return true;
        }

        /// <summary>
        /// One identity for one person: a copy of a person's record (the roommate keeps one) takes the record's gender, age and
        /// look seed. The record is the one the player met first, so it wins. True if the copy changed.
        /// </summary>
        public static bool SameAs(SocialPerson record, SocialPerson copy)
        {
            if (record == null || copy == null || ReferenceEquals(record, copy))
            {
                return false;
            }
            bool changed = copy.Female != record.Female || copy.Age != record.Age || copy.Seed != record.Seed;
            copy.Female = record.Female;
            copy.Age = record.Age;
            copy.Seed = record.Seed;
            copy.Look = record.Look;
            return changed;
        }

        private static int[] Shuffled(Random random, int count)
        {
            var order = new int[count];
            for (int i = 0; i < count; i++)
            {
                order[i] = i;
            }
            for (int i = count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int swap = order[i];
                order[i] = order[j];
                order[j] = swap;
            }
            return order;
        }

        public static readonly OutingDef[] Outings =
        {
            new OutingDef
            {
                Kind = PlanKind.Coffee, Name = "reallife_social_outing_coffee", Offer = "reallife_social_offer_coffee", Match = new[] { "coffeeshop" },
                BaseCost = 6, Minutes = 25, From = 7, To = 19, Energy = 6f, Familiarity = 6f, Affection = 5f, Trust = 2f,
                Caption = "reallife_social_tm_coffee", Transaction = "reallife_transaction_social_coffee", Memory = MemoryCode.Coffee,
                After = new[] { "reallife_social_after_coffee_1", "reallife_social_after_coffee_2", "reallife_social_after_coffee_3" }, Invite = "reallife_social_invite_coffee"
            },
            new OutingDef
            {
                Kind = PlanKind.Meal, Name = "reallife_social_outing_meal", Offer = "reallife_social_offer_meal", Match = new[] { "restaurant" },
                MealItem = "ba:itemname_burger",
                BaseCost = 24, Minutes = 70, From = 11, To = 23, Energy = 10f, Familiarity = 8f, Affection = 7f, Trust = 3f,
                Caption = "reallife_social_tm_meal", Transaction = "reallife_transaction_social_meal", Memory = MemoryCode.Meal,
                After = new[] { "reallife_social_after_meal_1", "reallife_social_after_meal_2", "reallife_social_after_meal_3" }, Invite = "reallife_social_invite_meal"
            },
            new OutingDef
            {
                Kind = PlanKind.Drinks, Name = "reallife_social_outing_drinks", Offer = "reallife_social_offer_drinks", Match = new[] { "nightclub" },
                BaseCost = 32, Minutes = 110, From = 19, To = 27, Energy = -6f, Familiarity = 8f, Affection = 8f, Trust = 2f, Needs = SocialStage.Friend,
                Caption = "reallife_social_tm_drinks", Transaction = "reallife_transaction_social_drinks", Memory = MemoryCode.Drinks,
                After = new[] { "reallife_social_after_drinks_1", "reallife_social_after_drinks_2", "reallife_social_after_drinks_3" }, Invite = "reallife_social_invite_drinks",
                InviteSoon = "reallife_social_invite_drinks_soon"
            },
            new OutingDef
            {
                Kind = PlanKind.Cinema, Name = "reallife_social_outing_cinema", Offer = "reallife_social_offer_cinema", Match = new[] { "cinema", "theater" },
                SeatedRest = true,
                BaseCost = 18, Minutes = 130, From = 12, To = 24, Energy = 2f, Familiarity = 7f, Affection = 6f, Trust = 2f,
                Caption = "reallife_social_tm_cinema", Transaction = "reallife_transaction_social_cinema", Memory = MemoryCode.Cinema,
                After = new[] { "reallife_social_after_cinema_1", "reallife_social_after_cinema_2", "reallife_social_after_cinema_3" }, Invite = "reallife_social_invite_cinema"
            },
            new OutingDef
            {
                Kind = PlanKind.Walk, Name = "reallife_social_outing_walk", Offer = "reallife_social_offer_walk", Match = null,
                BaseCost = 0, Minutes = 0, From = 7, To = 22, Energy = -3f, Familiarity = 7f, Affection = 6f, Trust = 3f,
                Caption = null, Transaction = null, Memory = MemoryCode.Walk,
                After = new[] { "reallife_social_after_walk_1", "reallife_social_after_walk_2", "reallife_social_after_walk_3" }, Invite = "reallife_social_invite_walk"
            },
            new OutingDef
            {
                Kind = PlanKind.Drive, Name = "reallife_social_outing_drive", Offer = "reallife_social_offer_drive", Match = null,
                BaseCost = 0, Minutes = 0, From = 8, To = 24, Energy = 0f, Familiarity = 7f, Affection = 6f, Trust = 4f, Needs = SocialStage.Friend,
                Caption = null, Transaction = null, Memory = MemoryCode.Drive,
                After = new[] { "reallife_social_after_drive_1", "reallife_social_after_drive_2", "reallife_social_after_drive_3" }, Invite = "reallife_social_invite_drive"
            },
            new OutingDef
            {
                Kind = PlanKind.Workout, Name = "reallife_social_outing_workout", Offer = "reallife_social_offer_workout", Match = new[] { "gym" },
                BaseCost = 15, Minutes = 60, From = 6, To = 22, Energy = -14f, Familiarity = 8f, Affection = 5f, Trust = 4f,
                Caption = "reallife_social_tm_workout", Transaction = "reallife_transaction_social_workout", Memory = MemoryCode.Workout,
                After = new[] { "reallife_social_after_workout_1", "reallife_social_after_workout_2", "reallife_social_after_workout_3" }, Invite = "reallife_social_invite_workout"
            },
            new OutingDef
            {
                Kind = PlanKind.Business, Name = "reallife_social_outing_business", Offer = "reallife_social_offer_business", Match = null,
                BaseCost = 0, Minutes = 30, From = 8, To = 22, Energy = 0f, Familiarity = 6f, Affection = 6f, Trust = 5f, Needs = SocialStage.Friend,
                Caption = "reallife_social_tm_business", Transaction = null, Memory = MemoryCode.Business,
                After = new[] { "reallife_social_after_business_1", "reallife_social_after_business_2", "reallife_social_after_business_3" }, Invite = "reallife_social_invite_business"
            },
            new OutingDef
            {
                Kind = PlanKind.Lift, Name = "reallife_social_outing_lift", Offer = "reallife_social_offer_lift", Match = null,
                BaseCost = 0, Minutes = 0, From = 0, To = 24, Energy = 0f, Familiarity = 4f, Affection = SocialRules.FavourAffection, Trust = SocialRules.FavourTrust,
                Caption = null, Transaction = "reallife_transaction_social_lift", Memory = MemoryCode.Lift,
                After = new[] { "reallife_social_after_lift_1", "reallife_social_after_lift_2", "reallife_social_after_lift_3" }, Invite = "reallife_social_invite_lift"
            },
            new OutingDef
            {
                Kind = PlanKind.Moving, Name = "reallife_social_outing_moving", Offer = "reallife_social_offer_moving", Match = null,
                BaseCost = 0, Minutes = 0, From = 0, To = 24, Energy = -12f, Familiarity = 6f, Affection = SocialRules.FavourAffection + 2f, Trust = SocialRules.FavourTrust + 2f,
                Caption = null, Transaction = "reallife_transaction_social_moving", Memory = MemoryCode.Moving,
                After = new[] { "reallife_social_after_moving_1", "reallife_social_after_moving_2", "reallife_social_after_moving_3" }, Invite = "reallife_social_invite_moving"
            }
        };

        public static OutingDef Outing(PlanKind kind) => Outings[(int)kind];

        public static string MemoryName(MemoryCode code)
        {
            switch (code)
            {
                case MemoryCode.Met: return "reallife_social_memory_met";
                case MemoryCode.Coffee: return "reallife_social_memory_coffee";
                case MemoryCode.Meal: return "reallife_social_memory_meal";
                case MemoryCode.Drinks: return "reallife_social_memory_drinks";
                case MemoryCode.Cinema: return "reallife_social_memory_cinema";
                case MemoryCode.Walk: return "reallife_social_memory_walk";
                case MemoryCode.Drive: return "reallife_social_memory_drive";
                case MemoryCode.Workout: return "reallife_social_memory_workout";
                case MemoryCode.Business: return "reallife_social_memory_business";
                case MemoryCode.Lift: return "reallife_social_memory_lift";
                case MemoryCode.Moving: return "reallife_social_memory_moving";
                case MemoryCode.Loan: return "reallife_social_memory_loan";
                case MemoryCode.Borrowed: return "reallife_social_memory_borrowed";
                case MemoryCode.Birthday: return "reallife_social_memory_birthday";
                case MemoryCode.StoodUp: return "reallife_social_memory_stoodup";
                case MemoryCode.Late: return "reallife_social_memory_late";
                case MemoryCode.Rude: return "reallife_social_memory_rude";
                case MemoryCode.Arrest: return "reallife_social_memory_arrest";
                case MemoryCode.Crash: return "reallife_social_memory_crash";
                case MemoryCode.AskedOut: return "reallife_social_memory_askedout";
                case MemoryCode.Official: return "reallife_social_memory_official";
                case MemoryCode.MovedIn: return "reallife_social_memory_movedin";
                case MemoryCode.BreakUp: return "reallife_social_memory_breakup";
                case MemoryCode.Introduced: return "reallife_social_memory_introduced";
                case MemoryCode.DroppedBy: return "reallife_social_memory_droppedby";
                case MemoryCode.NotRepaid: return "reallife_social_memory_notrepaid";
                case MemoryCode.Posted: return "reallife_social_memory_posted";
                case MemoryCode.Party: return "reallife_social_memory_party";
                case MemoryCode.PartyBad: return "reallife_social_memory_party_bad";
                case MemoryCode.PartyTheirs: return "reallife_social_memory_party_theirs";
                case MemoryCode.MomentSweet: return SocialMomentCatalogue.MemorySweet;
                case MemoryCode.MomentTense: return SocialMomentCatalogue.MemoryTense;
                case MemoryCode.MomentSilly: return SocialMomentCatalogue.MemorySilly;
                case MemoryCode.PassionFound: return SocialMomentCatalogue.MemoryPassion;
                case MemoryCode.QuizAced: return "reallife_social_memory_quiz_aced";
                case MemoryCode.QuizFlop: return "reallife_social_memory_quiz_flop";
                default: return LoveCatalogue.MemoryKey(code) ?? "reallife_social_memory_met";
            }
        }

        public static readonly string[] CallAcquaintance = { "reallife_social_call_acq_1", "reallife_social_call_acq_2", "reallife_social_call_acq_3" };
        public static readonly string[] CallFriend = { "reallife_social_call_friend_1", "reallife_social_call_friend_2", "reallife_social_call_friend_3", "reallife_social_call_friend_4" };
        public static readonly string[] CallClose = { "reallife_social_call_close_1", "reallife_social_call_close_2", "reallife_social_call_close_3" };
        public static readonly string[] CallLove = { "reallife_social_call_love_1", "reallife_social_call_love_2", "reallife_social_call_love_3", "reallife_social_call_love_4" };
        public static readonly string[] CallMom = { "reallife_social_call_mom_1", "reallife_social_call_mom_2", "reallife_social_call_mom_3" };
        public static readonly string[] CallAgain = { "reallife_social_call_again_1", "reallife_social_call_again_2", "reallife_social_call_again_3" };
        public static readonly string[] CallDrifted = { "reallife_social_call_drifted_1", "reallife_social_call_drifted_2" };
        public static readonly string[] Voicemail = { "reallife_social_voicemail_1", "reallife_social_voicemail_2" };
        public static readonly string[] RingOpen = { "reallife_social_ring_open_1", "reallife_social_ring_open_2", "reallife_social_ring_open_3" };
        public static readonly string[] ChatBye = { "reallife_social_chat_bye_1", "reallife_social_chat_bye_2", "reallife_social_chat_bye_3", "reallife_social_chat_bye_4" };
        public static readonly string[] ChatByeMom = { "reallife_social_chat_bye_mom_1", "reallife_social_chat_bye_mom_2" };
        public static readonly string[] PlanYes = { "reallife_social_plan_yes_1", "reallife_social_plan_yes_2", "reallife_social_plan_yes_3" };
        public static readonly string[] PlanBusy = { "reallife_social_plan_busy_1", "reallife_social_plan_busy_2" };
        public static readonly string[] PlanMood = { "reallife_social_plan_mood_1", "reallife_social_plan_mood_2" };
        public static readonly string[] PlanCancelled = { "reallife_social_plan_cancelled_1", "reallife_social_plan_cancelled_2" };
        public static readonly string[] AskOutYes = { "reallife_social_askout_yes_1", "reallife_social_askout_yes_2" };
        public static readonly string[] AskOutNo = { "reallife_social_askout_no_1", "reallife_social_askout_no_2" };
        public static readonly string[] BirthdayThanks = { "reallife_social_birthday_thanks_1", "reallife_social_birthday_thanks_2", "reallife_social_birthday_thanks_3" };
        public static readonly string[] LoanAsk = { "reallife_social_loan_ask_1", "reallife_social_loan_ask_2" };
        public static readonly string[] LoanThanks = { "reallife_social_loan_thanks_1", "reallife_social_loan_thanks_2" };
        public static readonly string[] LoanRefused = { "reallife_social_loan_refused_1", "reallife_social_loan_refused_2" };
        public static readonly string[] BorrowYes = { "reallife_social_borrow_yes_1", "reallife_social_borrow_yes_2" };
        public static readonly string[] BorrowNo = { "reallife_social_borrow_no_1", "reallife_social_borrow_no_2" };

        // What they say to typed words where a topic has no line of its own for what they were read as (SocialComposerRules.Reaction):
        // glad for good news, sorry for bad, and a neutral line for anything not clear. Before Topics, which names them.
        public static readonly string[] TypedGlad = { "reallife_social_typed_glad_1", "reallife_social_typed_glad_2" };
        public static readonly string[] TypedSorry = { "reallife_social_typed_sorry_1", "reallife_social_typed_sorry_2" };
        public static readonly string[] TypedNeutral = { "reallife_social_typed_neutral_1", "reallife_social_typed_neutral_2", "reallife_social_typed_neutral_3" };

        // Which can come up is decided by what really happened (SocialTalk), by these ids.
        public const int TopicCrash = 0, TopicArrest = 1, TopicAccident = 2, TopicCrime = 3, TopicShopGood = 4, TopicShopBad = 5, TopicWork = 6,
            TopicGoodDay = 7, TopicBadDay = 8, TopicTheirJob = 9, TopicRain = 10, TopicFine = 11, TopicMemory = 12, TopicBirthday = 13, TopicRich = 14,
            TopicSick = 15, TopicBreakIn = 16, TopicKnocked = 17, TopicDistrict = 18, TopicQuiet = 19;

        public static readonly SocialTopic[] Topics =
        {
            new SocialTopic { Id = TopicCrash, Open = new[] { "reallife_social_topic_crash_1", "reallife_social_topic_crash_2" },
                ReplyA = "reallife_social_topic_crash_a", ReplyB = "reallife_social_topic_crash_b",
                ReactA = "reallife_social_topic_crash_ra", ReactB = "reallife_social_topic_crash_rb", BothFine = true,
                TypedGood = new[] { "reallife_social_topic_crash_ra" }, TypedBad = TypedSorry, YesIs = SocialRead.Good, NoIs = SocialRead.Bad },
            new SocialTopic { Id = TopicArrest, Open = new[] { "reallife_social_topic_arrest_1", "reallife_social_topic_arrest_2" },
                ReplyA = "reallife_social_topic_arrest_a", ReplyB = "reallife_social_topic_arrest_b",
                ReactA = "reallife_social_topic_arrest_ra", ReactB = "reallife_social_topic_arrest_rb",
                TypedGood = TypedGlad, TypedBad = new[] { "reallife_social_topic_arrest_ra" }, YesIs = SocialRead.Bad, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicAccident, Open = new[] { "reallife_social_topic_accident_1", "reallife_social_topic_accident_2" },
                ReplyA = "reallife_social_topic_accident_a", ReplyB = "reallife_social_topic_accident_b",
                ReactA = "reallife_social_topic_accident_ra", ReactB = "reallife_social_topic_accident_rb", BothFine = true,
                TypedGood = TypedNeutral, TypedBad = TypedNeutral, YesIs = SocialRead.Unclear, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicCrime, Open = new[] { "reallife_social_topic_crime_1", "reallife_social_topic_crime_2" },
                ReplyA = "reallife_social_topic_crime_a", ReplyB = "reallife_social_topic_crime_b",
                ReactA = "reallife_social_topic_crime_ra", ReactB = "reallife_social_topic_crime_rb", BothFine = true,
                TypedGood = TypedNeutral, TypedBad = new[] { "reallife_social_topic_crime_rb" }, YesIs = SocialRead.Bad, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicShopGood, Open = new[] { "reallife_social_topic_shopgood_1", "reallife_social_topic_shopgood_2" },
                ReplyA = "reallife_social_topic_shopgood_a", ReplyB = "reallife_social_topic_shopgood_b",
                ReactA = "reallife_social_topic_shopgood_ra", ReactB = "reallife_social_topic_shopgood_rb",
                TypedGood = new[] { "reallife_social_topic_shopgood_ra" }, TypedBad = new[] { "reallife_social_topic_shopbad_ra" }, YesIs = SocialRead.Good, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicShopBad, Open = new[] { "reallife_social_topic_shopbad_1", "reallife_social_topic_shopbad_2" },
                ReplyA = "reallife_social_topic_shopbad_a", ReplyB = "reallife_social_topic_shopbad_b",
                ReactA = "reallife_social_topic_shopbad_ra", ReactB = "reallife_social_topic_shopbad_rb",
                TypedGood = TypedGlad, TypedBad = new[] { "reallife_social_topic_shopbad_ra" }, YesIs = SocialRead.Good, NoIs = SocialRead.Bad },
            new SocialTopic { Id = TopicWork, Open = new[] { "reallife_social_topic_work_1", "reallife_social_topic_work_2" },
                ReplyA = "reallife_social_topic_work_a", ReplyB = "reallife_social_topic_work_b",
                ReactA = "reallife_social_topic_work_ra", ReactB = "reallife_social_topic_work_rb", BothFine = true,
                TypedGood = new[] { "reallife_social_topic_work_ra" }, TypedBad = new[] { "reallife_social_topic_work_ra" }, YesIs = SocialRead.Good, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicGoodDay, Open = new[] { "reallife_social_topic_goodday_1", "reallife_social_topic_goodday_2", "reallife_social_topic_goodday_3" },
                ReplyA = "reallife_social_topic_goodday_a", ReplyB = "reallife_social_topic_goodday_b",
                ReactA = "reallife_social_topic_goodday_ra", ReactB = "reallife_social_topic_goodday_rb",
                TypedGood = new[] { "reallife_social_topic_goodday_ra" }, TypedBad = TypedNeutral, YesIs = SocialRead.Good, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicBadDay, Open = new[] { "reallife_social_topic_badday_1", "reallife_social_topic_badday_2", "reallife_social_topic_badday_3" },
                ReplyA = "reallife_social_topic_badday_a", ReplyB = "reallife_social_topic_badday_b",
                ReactA = "reallife_social_topic_badday_ra", ReactB = "reallife_social_topic_badday_rb",
                TypedGood = new[] { "reallife_social_topic_badday_ra" }, TypedBad = new[] { "reallife_social_topic_badday_ra" }, YesIs = SocialRead.Unclear, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicTheirJob, Open = new[] { "reallife_social_topic_theirjob_1", "reallife_social_topic_theirjob_2" },
                ReplyA = "reallife_social_topic_theirjob_a", ReplyB = "reallife_social_topic_theirjob_b",
                ReactA = "reallife_social_topic_theirjob_ra", ReactB = "reallife_social_topic_theirjob_rb",
                TypedGood = new[] { "reallife_social_topic_theirjob_ra" }, TypedBad = TypedNeutral, YesIs = SocialRead.Good, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicRain, Open = new[] { "reallife_social_topic_rain_1", "reallife_social_topic_rain_2" },
                ReplyA = "reallife_social_topic_rain_a", ReplyB = "reallife_social_topic_rain_b",
                ReactA = "reallife_social_topic_rain_ra", ReactB = "reallife_social_topic_rain_rb", BothFine = true,
                TypedGood = new[] { "reallife_social_topic_rain_rb" }, TypedBad = new[] { "reallife_social_topic_rain_ra" }, YesIs = SocialRead.Unclear, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicFine, Open = new[] { "reallife_social_topic_fine_1", "reallife_social_topic_fine_2" },
                ReplyA = "reallife_social_topic_fine_a", ReplyB = "reallife_social_topic_fine_b",
                ReactA = "reallife_social_topic_fine_ra", ReactB = "reallife_social_topic_fine_rb", BothFine = true,
                TypedGood = new[] { "reallife_social_topic_fine_ra" }, TypedBad = new[] { "reallife_social_topic_fine_rb" }, YesIs = SocialRead.Good, NoIs = SocialRead.Bad },
            new SocialTopic { Id = TopicMemory, Open = new[] { "reallife_social_topic_memory_1", "reallife_social_topic_memory_2" },
                ReplyA = "reallife_social_topic_memory_a", ReplyB = "reallife_social_topic_memory_b",
                ReactA = "reallife_social_topic_memory_ra", ReactB = "reallife_social_topic_memory_rb",
                TypedGood = new[] { "reallife_social_topic_memory_ra" }, TypedBad = TypedNeutral, YesIs = SocialRead.Good, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicBirthday, Open = new[] { "reallife_social_topic_birthday_1", "reallife_social_topic_birthday_2" },
                ReplyA = "reallife_social_topic_birthday_a", ReplyB = "reallife_social_topic_birthday_b",
                ReactA = "reallife_social_topic_birthday_ra", ReactB = "reallife_social_topic_birthday_rb",
                TypedGood = new[] { "reallife_social_topic_birthday_ra" }, TypedBad = TypedNeutral, YesIs = SocialRead.Good, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicRich, Open = new[] { "reallife_social_topic_rich_1", "reallife_social_topic_rich_2" },
                ReplyA = "reallife_social_topic_rich_a", ReplyB = "reallife_social_topic_rich_b",
                ReactA = "reallife_social_topic_rich_ra", ReactB = "reallife_social_topic_rich_rb",
                TypedGood = TypedGlad, TypedBad = TypedSorry, YesIs = SocialRead.Good, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicSick, Open = new[] { "reallife_social_topic_sick_1", "reallife_social_topic_sick_2" },
                ReplyA = "reallife_social_topic_sick_a", ReplyB = "reallife_social_topic_sick_b",
                ReactA = "reallife_social_topic_sick_ra", ReactB = "reallife_social_topic_sick_rb", BothFine = true,
                TypedGood = new[] { "reallife_social_topic_sick_rb" }, TypedBad = TypedSorry, YesIs = SocialRead.Bad, NoIs = SocialRead.Good },
            new SocialTopic { Id = TopicBreakIn, Open = new[] { "reallife_social_topic_breakin_1", "reallife_social_topic_breakin_2" },
                ReplyA = "reallife_social_topic_breakin_a", ReplyB = "reallife_social_topic_breakin_b",
                ReactA = "reallife_social_topic_breakin_ra", ReactB = "reallife_social_topic_breakin_rb", BothFine = true,
                TypedGood = new[] { "reallife_social_topic_breakin_ra" }, TypedBad = TypedSorry, YesIs = SocialRead.Bad, NoIs = SocialRead.Good },
            new SocialTopic { Id = TopicKnocked, Open = new[] { "reallife_social_topic_knocked_1", "reallife_social_topic_knocked_2" },
                ReplyA = "reallife_social_topic_knocked_a", ReplyB = "reallife_social_topic_knocked_b",
                ReactA = "reallife_social_topic_knocked_ra", ReactB = "reallife_social_topic_knocked_rb", BothFine = true,
                TypedGood = new[] { "reallife_social_topic_knocked_ra" }, TypedBad = TypedSorry, YesIs = SocialRead.Bad, NoIs = SocialRead.Good },
            new SocialTopic { Id = TopicDistrict, Open = new[] { "reallife_social_topic_district_1", "reallife_social_topic_district_2" },
                ReplyA = "reallife_social_topic_district_a", ReplyB = "reallife_social_topic_district_b",
                ReactA = "reallife_social_topic_district_ra", ReactB = "reallife_social_topic_district_rb", BothFine = true,
                TypedGood = new[] { "reallife_social_topic_district_ra" }, TypedBad = TypedNeutral, YesIs = SocialRead.Good, NoIs = SocialRead.Unclear },
            new SocialTopic { Id = TopicQuiet, Open = new[] { "reallife_social_topic_quiet_1", "reallife_social_topic_quiet_2", "reallife_social_topic_quiet_3" },
                ReplyA = "reallife_social_topic_quiet_a", ReplyB = "reallife_social_topic_quiet_b",
                ReactA = "reallife_social_topic_quiet_ra", ReactB = "reallife_social_topic_quiet_rb", BothFine = true,
                TypedGood = TypedGlad, TypedBad = TypedSorry, YesIs = SocialRead.Unclear, NoIs = SocialRead.Unclear }
        };

        public static readonly string[] GreetAcquaintance = { "reallife_social_greet_acq_1", "reallife_social_greet_acq_2", "reallife_social_greet_acq_3" };
        public static readonly string[] GreetFriend = { "reallife_social_greet_friend_1", "reallife_social_greet_friend_2", "reallife_social_greet_friend_3" };
        // Each greeting that speaks of time apart is kept for the days that fit it (SocialDateRules.GreetSpanOf): "it's been too long" only
        // after ten days, "so much to tell you" after five, "I missed you today" not on the day of the last meeting. The rest fit any gap.
        public static readonly string[] GreetCloseLines =
        {
            "reallife_social_greet_close_3", "reallife_social_greet_close_4", "reallife_social_greet_close_5", "reallife_social_greet_close_2", "reallife_social_greet_close_1"
        };
        public static readonly int[] GreetCloseDays = { 0, 0, 0, SocialDateRules.GreetWeekDays, SocialDateRules.GreetLongDays };
        public static readonly string[] GreetLoveLines = { "reallife_social_greet_love_1", "reallife_social_greet_love_2", "reallife_social_greet_love_4", "reallife_social_greet_love_3" };
        public static readonly int[] GreetLoveDays = { 0, 0, 0, SocialDateRules.GreetDays };

        /// <summary>The close friends' and family's greetings, one pool for each <see cref="GreetSpan"/>: a line is in the pools whose days reach what it needs.</summary>
        public static readonly string[][] GreetClose = BySpan(GreetCloseLines, GreetCloseDays);

        /// <summary>The partner's greetings, one pool for each <see cref="GreetSpan"/>.</summary>
        public static readonly string[][] GreetLove = BySpan(GreetLoveLines, GreetLoveDays);

        private static string[][] BySpan(string[] lines, int[] needs)
        {
            var pools = new string[Enum.GetValues(typeof(GreetSpan)).Length][];
            for (int span = 0; span < pools.Length; span++)
            {
                int days = SocialDateRules.SpanDays((GreetSpan)span), count = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    count += needs[i] <= days ? 1 : 0;
                }
                pools[span] = new string[count];
                count = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (needs[i] <= days)
                    {
                        pools[span][count++] = lines[i];
                    }
                }
            }
            return pools;
        }

        // The other lines that speak of time apart, kept to the days that fit them like the greetings above: a call's opener "it had been a while" only after
        // five days, "don't be a stranger" and "let's not leave it so long" likewise, a text "I hadn't said hello in a while" likewise. Every pool keeps lines
        // for a gap of no days, so a person met a few hours ago is never told it has been long.
        public static readonly int[] CallFriendDays = { SocialDateRules.GreetWeekDays, 0, 0, SocialDateRules.GreetWeekDays };
        public static readonly int[] CallCloseDays = { 0, SocialDateRules.GreetWeekDays, 0 };
        public static readonly int[] CallLoveDays = { 0, SocialDateRules.GreetDays, 0, 0 };
        public static readonly int[] CallMomDays = { 0, SocialDateRules.GreetWeekDays, 0 };
        public static readonly int[] ChatByeDays = { 0, SocialDateRules.GreetWeekDays, 0, 0 };

        /// <summary>A friend's call opener, one pool for each <see cref="GreetSpan"/>.</summary>
        public static readonly string[][] CallFriendBy = BySpan(CallFriend, CallFriendDays);

        /// <summary>A close friend's call opener, one pool for each <see cref="GreetSpan"/>.</summary>
        public static readonly string[][] CallCloseBy = BySpan(CallClose, CallCloseDays);

        /// <summary>The partner's call opener, one pool for each <see cref="GreetSpan"/>.</summary>
        public static readonly string[][] CallLoveBy = BySpan(CallLove, CallLoveDays);

        /// <summary>Mom's call opener, one pool for each <see cref="GreetSpan"/>.</summary>
        public static readonly string[][] CallMomBy = BySpan(CallMom, CallMomDays);

        /// <summary>What they say to end a call or a talk, one pool for each <see cref="GreetSpan"/>.</summary>
        public static readonly string[][] ChatByeBy = BySpan(ChatBye, ChatByeDays);

        public static readonly string[] GreetLate = { "reallife_social_greet_late_1", "reallife_social_greet_late_2", "reallife_social_greet_late_3" };
        public static readonly string[] GreetLateEasy = { "reallife_social_greet_late_easy_1", "reallife_social_greet_late_easy_2" };
        public static readonly string[] TheyAreLate = { "reallife_social_they_late_1", "reallife_social_they_late_2", "reallife_social_they_late_3" };
        public static readonly string[] Parting = { "reallife_social_part_1", "reallife_social_part_2", "reallife_social_part_3", "reallife_social_part_4" };
        public static readonly string[] PartingLove = { "reallife_social_part_love_1", "reallife_social_part_love_2" };
        public static readonly int[] PartingDays = { SocialDateRules.GreetWeekDays, 0, 0, 0 };

        /// <summary>What they say as they part after an outing or a drop by, one pool for each <see cref="GreetSpan"/>.</summary>
        public static readonly string[][] PartingBy = BySpan(Parting, PartingDays);
        public static readonly string[] WentBadly = { "reallife_social_after_bad_1", "reallife_social_after_bad_2", "reallife_social_after_bad_3" };
        public static readonly string[] WalkTalk =
        {
            "reallife_social_walk_talk_1", "reallife_social_walk_talk_2", "reallife_social_walk_talk_3", "reallife_social_walk_talk_4", "reallife_social_walk_talk_5"
        };
        public static readonly string[] WalkBehind = { "reallife_social_walk_behind_1", "reallife_social_walk_behind_2" };
        public static readonly string[] RideTalk = { "reallife_social_ride_talk_1", "reallife_social_ride_talk_2", "reallife_social_ride_talk_3", "reallife_social_ride_talk_4" };
        public static readonly string[] RideJolt = { "reallife_social_ride_jolt_1", "reallife_social_ride_jolt_2", "reallife_social_ride_jolt_3" };
        public static readonly string[] RideCrash = { "reallife_social_ride_crash_1", "reallife_social_ride_crash_2" };
        public static readonly string[] MovingTalk = { "reallife_social_moving_talk_1", "reallife_social_moving_talk_2", "reallife_social_moving_talk_3" };
        public static readonly string[] LeftBehind = { "reallife_social_left_1", "reallife_social_left_2" };
        public static readonly string[] MeetGaveUp = { "reallife_social_meet_gaveup_1", "reallife_social_meet_gaveup_2" };
        public static readonly string[] MeetNumbers = { "reallife_social_meet_numbers_1", "reallife_social_meet_numbers_2" };
        public static readonly string[] MeetWarm = { "reallife_social_meet_warm_1", "reallife_social_meet_warm_2", "reallife_social_meet_warm_3" };
        public static readonly string[] MeetCool = { "reallife_social_meet_cool_1", "reallife_social_meet_cool_2" };
        public static readonly string[] MeetBrushed = { "reallife_social_meet_brushed_1", "reallife_social_meet_brushed_2" };
        public static readonly string[] Introduces = { "reallife_social_intro_1", "reallife_social_intro_2", "reallife_social_intro_3" };
        public static readonly string[] DropBy = { "reallife_social_dropby_1", "reallife_social_dropby_2", "reallife_social_dropby_3" };
        public static readonly string[] DropByShopGood = { "reallife_social_dropby_good_1", "reallife_social_dropby_good_2" };
        public static readonly string[] DropByShopQuiet = { "reallife_social_dropby_quiet_1", "reallife_social_dropby_quiet_2" };
        public static readonly string[] DropByStreet = { "reallife_social_dropby_street_1", "reallife_social_dropby_street_2" };
        public static readonly string[] Closed = { "reallife_social_closed_1", "reallife_social_closed_2" };

        public static readonly string[] TextNews =
        {
            "reallife_social_text_news_1", "reallife_social_text_news_2", "reallife_social_text_news_3", "reallife_social_text_news_4", "reallife_social_text_news_5",
            "reallife_social_text_news_6", "reallife_social_text_news_7", "reallife_social_text_news_8", "reallife_social_text_news_9", "reallife_social_text_news_10",
            "reallife_social_text_news_11", "reallife_social_text_news_12"
        };
        public static readonly string[] TextBadDay = { "reallife_social_text_badday_1", "reallife_social_text_badday_2", "reallife_social_text_badday_3" };
        public static readonly string[] TextCancel = { "reallife_social_text_cancel_1", "reallife_social_text_cancel_2", "reallife_social_text_cancel_3", "reallife_social_text_cancel_4" };
        public static readonly string[] TextCancelRain = { "reallife_social_text_cancel_rain_1", "reallife_social_text_cancel_rain_2" };
        public static readonly string[] TextStoodUp = { "reallife_social_text_stoodup_1", "reallife_social_text_stoodup_2", "reallife_social_text_stoodup_3", "reallife_social_text_stoodup_4" };
        public static readonly string[] TextThanks = { "reallife_social_text_thanks_1", "reallife_social_text_thanks_2", "reallife_social_text_thanks_3" };
        public static readonly string[] TextBirthdayOwn = { "reallife_social_text_birthday_own_1", "reallife_social_text_birthday_own_2" };
        public static readonly string[] TextBirthdayMom = { "reallife_social_text_birthday_mom_1", "reallife_social_text_birthday_mom_2" };
        public static readonly string[] TextBirthdayMissed = { "reallife_social_text_birthday_missed_1", "reallife_social_text_birthday_missed_2" };
        public static readonly string[] TextRichKind = { "reallife_social_text_rich_kind_1", "reallife_social_text_rich_kind_2" };
        public static readonly string[] TextRichSour = { "reallife_social_text_rich_sour_1", "reallife_social_text_rich_sour_2" };
        public static readonly string[] TextArrestKind = { "reallife_social_text_arrest_kind_1", "reallife_social_text_arrest_kind_2" };
        public static readonly string[] TextArrestStern = { "reallife_social_text_arrest_stern_1", "reallife_social_text_arrest_stern_2" };
        public static readonly string[] TextArrestMom = { "reallife_social_text_arrest_mom_1", "reallife_social_text_arrest_mom_2" };
        public static readonly string[] TextCrash = { "reallife_social_text_crash_1", "reallife_social_text_crash_2" };
        public static readonly string[] TextBreakIn = { "reallife_social_text_breakin_1", "reallife_social_text_breakin_2" };
        public static readonly string[] TextMissedCall = { "reallife_social_text_missed_1", "reallife_social_text_missed_2" };
        public static readonly int[] TextNewsDays = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, SocialDateRules.GreetWeekDays, 0 };

        /// <summary>A friend's news text, one pool for each <see cref="GreetSpan"/>: the one that says nothing had been said in a while only after five days.</summary>
        public static readonly string[][] TextNewsBy = BySpan(TextNews, TextNewsDays);

        public static readonly string[] TextDrift = { "reallife_social_text_drift_1", "reallife_social_text_drift_2", "reallife_social_text_drift_3" };
        public static readonly string[] TextLoanBack = { "reallife_social_text_loan_back_1", "reallife_social_text_loan_back_2" };
        public static readonly string[] TextLoanExcuse = { "reallife_social_text_loan_excuse_1", "reallife_social_text_loan_excuse_2" };
        public static readonly string[] TextDebt = { "reallife_social_text_debt_1", "reallife_social_text_debt_2" };
        public static readonly string[] TextHome = { "reallife_social_text_home_1", "reallife_social_text_home_2", "reallife_social_text_home_3" };
        public static readonly string[] TextLove = { "reallife_social_text_love_1", "reallife_social_text_love_2", "reallife_social_text_love_3" };
        public static readonly string[] TextBreakUp = { "reallife_social_text_breakup_1", "reallife_social_text_breakup_2" };
        public static readonly string[] TextIntro = { "reallife_social_text_intro_1", "reallife_social_text_intro_2" };
        public static readonly string[] TextLiftAsk = { "reallife_social_text_lift_1", "reallife_social_text_lift_2" };
        public static readonly string[] TextLoanAsk = { "reallife_social_text_loan_1", "reallife_social_text_loan_2" };
        public static readonly string[] TextMovingAsk = { "reallife_social_text_moving_1", "reallife_social_text_moving_2" };

        // The day after an outing, how it went (SocialFollowRules.NextDay): a friend's, the partner's after a date, Mom's.
        public static readonly string[] TextNextDayGood = { "reallife_social_text_nextday_good_1", "reallife_social_text_nextday_good_2" };
        public static readonly string[] TextNextDayBad = { "reallife_social_text_nextday_bad_1", "reallife_social_text_nextday_bad_2" };
        public static readonly string[] TextNextDayDateGood = { "reallife_social_text_nextday_date_good_1", "reallife_social_text_nextday_date_good_2" };
        public static readonly string[] TextNextDayDateBad = { "reallife_social_text_nextday_date_bad_1", "reallife_social_text_nextday_date_bad_2" };
        public static readonly string[] TextNextDayMomGood = { "reallife_social_text_nextday_mom_good_1", "reallife_social_text_nextday_mom_good_2" };
        public static readonly string[] TextNextDayMomBad = { "reallife_social_text_nextday_mom_bad_1", "reallife_social_text_nextday_mom_bad_2" };

        public static readonly string[] NewsAccidentMinor = { "reallife_news_accident_minor_1", "reallife_news_accident_minor_2", "reallife_news_accident_minor_3" };
        public static readonly string[] NewsAccidentModerate = { "reallife_news_accident_moderate_1", "reallife_news_accident_moderate_2", "reallife_news_accident_moderate_3" };
        public static readonly string[] NewsAccidentSevere = { "reallife_news_accident_severe_1", "reallife_news_accident_severe_2", "reallife_news_accident_severe_3" };
        public static readonly string[] NewsPedestrianHurt = { "reallife_news_ped_hurt_1", "reallife_news_ped_hurt_2" };
        public static readonly string[] NewsPedestrianKilled = { "reallife_news_ped_killed_1", "reallife_news_ped_killed_2" };
        public static readonly string[] NewsHitAndRun = { "reallife_news_hitrun_1", "reallife_news_hitrun_2" };
        public static readonly string[] NewsCrime = { "reallife_news_crime_1", "reallife_news_crime_2", "reallife_news_crime_3" };
        public static readonly string[] NewsArrest = { "reallife_news_arrest_1", "reallife_news_arrest_2", "reallife_news_arrest_3" };
        public static readonly string[] NewsTally = { "reallife_news_tally_1", "reallife_news_tally_2" };
        public static readonly string[] NewsQuiet = { "reallife_news_quiet_1", "reallife_news_quiet_2", "reallife_news_quiet_3", "reallife_news_quiet_4" };
        public static readonly string[] NewsRainNow = { "reallife_news_rain_now_1", "reallife_news_rain_now_2" };
        public static readonly string[] NewsRained = { "reallife_news_rained_1", "reallife_news_rained_2" };
        public static readonly string[] NewsDry = { "reallife_news_dry_1", "reallife_news_dry_2", "reallife_news_dry_3" };
        public static readonly string[] NewsShopGood = { "reallife_news_shop_good_1", "reallife_news_shop_good_2", "reallife_news_shop_good_3" };
        public static readonly string[] NewsShopLoss = { "reallife_news_shop_loss_1", "reallife_news_shop_loss_2" };
        public static readonly string[] NewsShopNone = { "reallife_news_shop_none_1", "reallife_news_shop_none_2", "reallife_news_shop_none_3" };
        public static readonly string[] NewsBreakIn = { "reallife_news_breakin_1", "reallife_news_breakin_2" };
        public static readonly string[] NewsCarBreakIn = { "reallife_news_carbreakin_1", "reallife_news_carbreakin_2" };
        public static readonly string[] NewsPlayerCrash = { "reallife_news_playercrash_1", "reallife_news_playercrash_2" };
        public static readonly string[] NewsPlayerArrest = { "reallife_news_playerarrest_1", "reallife_news_playerarrest_2" };
        public static readonly string[] NewsPlayerKnocked = { "reallife_news_playerknocked_1", "reallife_news_playerknocked_2" };
        public static readonly string[] NewsPersonBirthday = { "reallife_news_person_birthday_1", "reallife_news_person_birthday_2" };
        public static readonly string[] NewsPersonJob = { "reallife_news_person_job_1", "reallife_news_person_job_2", "reallife_news_person_job_3" };
        public static readonly string[] NewsPersonSeen = { "reallife_news_person_seen_1", "reallife_news_person_seen_2" };
        public static readonly string[] NewsFiller =
        {
            "reallife_news_filler_1", "reallife_news_filler_2", "reallife_news_filler_3", "reallife_news_filler_4", "reallife_news_filler_5", "reallife_news_filler_6",
            "reallife_news_filler_7", "reallife_news_filler_8", "reallife_news_filler_9", "reallife_news_filler_10", "reallife_news_filler_11", "reallife_news_filler_12",
            "reallife_news_filler_13", "reallife_news_filler_14", "reallife_news_filler_15", "reallife_news_filler_16", "reallife_news_filler_17", "reallife_news_filler_18",
            "reallife_news_filler_19", "reallife_news_filler_20", "reallife_news_filler_21", "reallife_news_filler_22", "reallife_news_filler_23", "reallife_news_filler_24",
            "reallife_news_filler_25", "reallife_news_filler_26", "reallife_news_filler_27", "reallife_news_filler_28", "reallife_news_filler_29", "reallife_news_filler_30",
            "reallife_news_filler_31", "reallife_news_filler_32", "reallife_news_filler_33", "reallife_news_filler_34", "reallife_news_filler_35", "reallife_news_filler_36",
            "reallife_news_filler_37", "reallife_news_filler_38", "reallife_news_filler_39", "reallife_news_filler_40"
        };

        /// <summary>What a crime of the catalogue is called in print ("a mugging").</summary>
        public static string CrimeNoun(string id)
        {
            switch (id)
            {
                case "foot_chase": return "reallife_news_noun_foot_chase";
                case "questioning": return "reallife_news_noun_questioning";
                case "disturbance": return "reallife_news_noun_disturbance";
                case "snatch": return "reallife_news_noun_snatch";
                case "mugging": return "reallife_news_noun_mugging";
                case "assault": return "reallife_news_noun_assault";
                case "graffiti": return "reallife_news_noun_graffiti";
                case "car_breakin": return "reallife_news_noun_car_breakin";
                case "drunk": return "reallife_news_noun_drunk";
                case "street_vendor": return "reallife_news_noun_street_vendor";
                case "panhandler": return "reallife_news_noun_panhandler";
                case "fare_dodger": return "reallife_news_noun_fare_dodger";
                case "drug_deal": return "reallife_news_noun_drug_deal";
                case "car_theft": return "reallife_news_noun_car_theft";
                case "traffic_stop": return "reallife_news_noun_traffic_stop";
                case "reckless_driver": return "reallife_news_noun_reckless_driver";
                case "parking_ticket": return "reallife_news_noun_parking_ticket";
                case "shop_theft_own": return "reallife_news_noun_shoplifter";
                case "shoplifter": return "reallife_news_noun_shoplifter";
                case "holdup": return "reallife_news_noun_holdup";
                case "player_pickpocket": return "reallife_news_noun_pickpocket";
                case "player_mugging": return "reallife_news_noun_mugging";
                default: return "reallife_news_noun_incident";
            }
        }
    }

    /// <summary>
    /// A line from a pool, never the one picked from it last: so two people greeting in turn do not say the same thing. Never
    /// one whose words take for granted what the player has not got (Core/LineNeeds: a flat, a car).
    /// </summary>
    public static class SocialLines
    {
        private static readonly Dictionary<string[], int> Last = new Dictionary<string[], int>(64);
        private static readonly Dictionary<string, string[]> Pools = new Dictionary<string, string[]>(256, StringComparer.Ordinal);   // each line picked, with its pool
        private static readonly Random Dice = new Random();
        private static readonly Func<float> Random01 = () => (float)Dice.NextDouble();   // made once: handed to every pick

        /// <summary>Null for a null or empty pool, or one none of whose lines fits the player.</summary>
        public static string Pick(string[] pool)
        {
            if (pool == null || pool.Length == 0)
            {
                return null;
            }
            int index = LineNeeds.Pick(pool, Last.TryGetValue(pool, out int last) ? last : -1, Random01);
            if (index < 0)
            {
                return null;
            }
            Last[pool] = index;
            Pools[pool[index]] = pool;
            return pool[index];
        }

        /// <summary>
        /// The line somebody sends given the key of the one they sent last (SocialAskRules.Next): the line picked, another of
        /// its pool when it is the one they sent last, or null when it would only repeat them. A line that reports something
        /// that happened (<paramref name="must"/>) is sent again when it has no other.
        /// </summary>
        public static string After(string last, string key, bool must)
        {
            return SocialAskRules.Next(last, key, key != null && Pools.TryGetValue(key, out string[] pool) ? pool : null, must, Dice.Next(), Fits);
        }

        private static readonly Func<string, bool> Fits = LineNeeds.Fits;   // made once

        public static void Forget()
        {
            Last.Clear();
        }
    }
}

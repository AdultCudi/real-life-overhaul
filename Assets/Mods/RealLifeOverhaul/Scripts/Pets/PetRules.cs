using System;

namespace RealLifeOverhaul.Pets
{
    /// <summary>Why a pet cannot come home.</summary>
    public enum PetRefusal : byte
    {
        None = 0,
        Off = 1,
        NoHome = 2,
        Full = 3,
        NoRoom = 4,
        Landlord = 5,
        Money = 6,
        Guest = 7,
        NoKind = 8
    }

    /// <summary>What a day did to a pet, as bits for the director to tell.</summary>
    [Flags]
    public enum PetDay : byte
    {
        None = 0,
        FellIll = 1,
        TurnedSerious = 2,
        Warned = 4,
        Died = 8,
        Neglected = 16,
        CheckDue = 32,
        Grown = 64
    }

    /// <summary>One animal on offer at the shelter or the pet shop this week.</summary>
    public struct PetOffer
    {
        public int Kind, AgeDays, Price, Seed;
        public bool Male;
    }

    /// <summary>One pet's day at a show: the score, the place and what it won.</summary>
    public struct ShowResult
    {
        public int Score, Place, Prize;
        public bool Trophy;
        public int Winner;      // the tycoon (by index) whose dog took the ring, -1 when the ring went to the player's dog or to nobody they know
    }

    /// <summary>What a pet at home does next when it is left to itself.</summary>
    public enum PetWish : byte
    {
        Rest = 0,      // to its bed, and it lies down
        Eat = 1,       // to its bowl, and it waits there
        Wander = 2,    // to another spot of the home
        Come = 3,      // to the player
        Play = 4,      // with its toy, where it is
        Hide = 5,      // away from the player, to the far spot
        Stay = 6       // a caged animal: it is where it lives
    }

    /// <summary>
    /// Every rule of the pets, game-free and deterministic: the same save, the same pets and the same day give the same on every machine (a draw is one hash of the save's seed, what it is
    /// for and the day, so a load changes nothing). Money is whole, at the start's prices; the director puts today's prices on it. EconomyCheck's PetChecks runs each rule.
    /// </summary>
    public static class PetRules
    {
        public const int NameMost = 20;
        public const int MemoriesKept = 12;
        public const int OffersShelter = 3, OffersShop = 4;

        // The remarks made once.
        public const int ToldPartner = 1, ToldKids = 2, ToldRoommates = 4, ToldWalk = 16, ToldVet = 32;

        // Who may feed and walk the pets beside the player (the save's Helpers; the same bits say who is at home).
        public const int HelpPartner = 1, HelpStaff = 2, HelpMate = 4, HelpChild = 8, HelpAll = 15;
        public const int YoungChild = 16;                       // (only of who is at home: the children there are all too small to help)
        public const int AnyChild = HelpChild | YoungChild;     // a child at home, of whatever age

        /// <summary>Who of the people at home sees to the pets at a carer's hour: the partner first, then the staff, a roommate, a child; 0 nobody. 1 to 4 as a pet's Carer.</summary>
        public static int Helper(int atHome, int allowed)
        {
            int can = atHome & allowed;
            return (can & HelpPartner) != 0 ? 1 : (can & HelpStaff) != 0 ? 2 : (can & HelpMate) != 0 ? 3 : (can & HelpChild) != 0 ? 4 : 0;
        }

        /// <summary>A day with a child at home, however small, is company for an animal: a little fun. The bond is the player's own and stays as it was.</summary>
        public static void Company(PetRecord p, int atHome)
        {
            if ((atHome & AnyChild) != 0)
            {
                p.Fun = Math.Min(PetCatalogue.NeedMax, p.Fun + PetCatalogue.ChildFun);
            }
        }

        /// <summary>Who of the home has a word when an animal comes to it: 1 the partner (each time), 2 the children and 3 a roommate (each once in a save), 0 nobody.</summary>
        public static int Welcome(int atHome, int told)
        {
            return (atHome & HelpPartner) != 0 ? 1 : (atHome & AnyChild) != 0 && (told & ToldKids) == 0 ? 2 : (atHome & HelpMate) != 0 && (told & ToldRoommates) == 0 ? 3 : 0;
        }

        // ---- the draw

        /// <summary>One mixed number from a few: the same on every machine.</summary>
        public static uint Hash(int a, int b, int c, int d)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)a) * 16777619u;
                h ^= h >> 15;
                h = (h ^ (uint)b) * 2246822519u;
                h ^= h >> 13;
                h = (h ^ (uint)c) * 3266489917u;
                h ^= h >> 16;
                h = (h ^ (uint)d) * 668265263u;
                h ^= h >> 15;
                return h;
            }
        }

        /// <summary>A number from 0 to <paramref name="n"/> - 1, from the save's seed and what the draw is for.</summary>
        public static int Roll(int seed, int a, int b, int c, int n) => n <= 1 ? 0 : (int)(Hash(seed, a, b, c) % (uint)n);

        /// <summary>A string's number, for a place: the same on every machine.</summary>
        public static int Text(string text)
        {
            unchecked
            {
                int h = 17;
                for (int i = 0; text != null && i < text.Length; i++)
                {
                    h = h * 31 + text[i];
                }
                return h;
            }
        }

        // ---- a pet's life

        /// <summary>A pet's whole life in days: its kind's years, drawn between the least and the most.</summary>
        public static int LifeDays(int kind, int seed, int petSeed, int daysPerYear)
        {
            PetKindDef d = PetCatalogue.Kind(kind);
            int years10 = d.LifeMin * 10 + Roll(seed, petSeed, 11, 0, (d.LifeMax - d.LifeMin) * 10 + 1);
            return Math.Max(30, years10 * Math.Max(8, daysPerYear) / 10);
        }

        public static void Traits(int seed, int petSeed, out int a, out int b)
        {
            int n = PetCatalogue.Traits.Length;
            a = Roll(seed, petSeed, 21, 0, n);
            b = (a + 1 + Roll(seed, petSeed, 22, 0, n - 1)) % n;
        }

        public static string SuggestName(int seed, int petSeed)
        {
            string[] names = PetCatalogue.Names;
            return names[Roll(seed, petSeed, 31, 0, names.Length)];
        }

        public static string Clean(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }
            string t = name.Trim();
            var chars = new char[Math.Min(t.Length, NameMost)];
            int n = 0;
            for (int i = 0; i < t.Length && n < chars.Length; i++)
            {
                if (!char.IsControl(t[i]))
                {
                    chars[n++] = t[i];
                }
            }
            return new string(chars, 0, n).Trim();
        }

        public static int AgeDays(PetRecord p, int day) => Math.Max(0, day - p.Born);

        public static bool Senior(PetRecord p, int day) => AgeDays(p, day) * 100 >= p.LifeDays * PetCatalogue.SeniorPercent;

        public static bool Young(PetRecord p, int day, int daysPerYear) => AgeDays(p, day) < PetCatalogue.YoungYears * Math.Max(8, daysPerYear);

        /// <summary>0 young, 1 grown, 2 old.</summary>
        public static int Stage(PetRecord p, int day, int daysPerYear) => Young(p, day, daysPerYear) ? 0 : Senior(p, day) ? 2 : 1;

        // ---- the needs

        /// <summary>The points a need loses between two hours, from its rate in tenths an hour: exact over any run of hours, with nothing kept over.</summary>
        public static int Lost(int ratePerTenHours, int fromStamp, int toStamp) => (int)((toStamp * (long)ratePerTenHours) / 10 - (fromStamp * (long)ratePerTenHours) / 10);

        private static int Rate(int rate, int a, int b) => (int)((long)rate * a / 1000 * b / 1000);

        /// <summary>Runs a pet's needs from one hour to a later one. A pet that is ill runs down no faster; one that never grows old runs down all the same.</summary>
        public static void Run(PetRecord p, int fromStamp, int toStamp)
        {
            if (toStamp <= fromStamp)
            {
                return;
            }
            PetKindDef d = p.Def;
            PetTraitDef a = PetCatalogue.Traits[p.TraitA], b = PetCatalogue.Traits[p.TraitB];
            int toyCut = 100 - PetCatalogue.ToyFun * Math.Max(0, Math.Min(3, p.Toys));
            p.Food = Math.Max(0, p.Food - Lost(Rate(d.Food, a.FoodPm, b.FoodPm), fromStamp, toStamp));
            p.Fun = Math.Max(0, p.Fun - Lost(Rate(d.Fun, a.FunPm, b.FunPm) * toyCut / 100, fromStamp, toStamp));
            p.Coat = Math.Max(0, p.Coat - Lost(Rate(d.Coat, a.CoatPm, b.CoatPm), fromStamp, toStamp));
            p.Mess = Math.Min(PetCatalogue.NeedMax, p.Mess + Lost(d.Mess, fromStamp, toStamp));
        }

        public static bool Neglected(PetRecord p) => p.Food < PetCatalogue.FoodStarving || p.Mess >= PetCatalogue.MessSick;

        /// <summary>How a pet is: 0 to 100.</summary>
        public static int Mood(PetRecord p)
        {
            int m = (p.Food * 30 + p.Fun * 30 + p.Coat * 10 + (PetCatalogue.NeedMax - p.Mess) * 15 + p.Health * 15) / 100;
            m -= p.Ill == (int)PetIllness.Serious ? 30 : p.Ill == (int)PetIllness.Mild ? 15 : 0;
            m += p.Bond / 200;
            return Math.Max(0, Math.Min(100, m));
        }

        /// <summary>0 miserable, 1 sad, 2 fine, 3 happy.</summary>
        public static int MoodTier(int mood) => mood >= PetCatalogue.MoodHappy ? 3 : mood >= PetCatalogue.MoodFine ? 2 : mood >= PetCatalogue.MoodSad ? 1 : 0;

        /// <summary>0 a stranger, up to 4 devoted.</summary>
        public static int BondLevel(int bond)
        {
            int level = 0;
            for (int i = 0; i < PetCatalogue.BondSteps.Length; i++)
            {
                level += bond >= PetCatalogue.BondSteps[i] ? 1 : 0;
            }
            return level;
        }

        // ---- what the player does

        public static bool Trainable(PetKindDef d) => d.Species == PetSpecies.Dog || d.Id == "parrot";

        public static bool Walkable(PetKindDef d) => d.Species == PetSpecies.Dog;

        public static bool Groomable(PetKindDef d) => d.Species == PetSpecies.Dog || d.Species == PetSpecies.Cat;

        /// <summary>
        /// The actions the panel at a pet offers, three to a page and a fourth button for "more". The first page feeds, plays and grooms (a stroke for an animal that is not
        /// groomed); where there is a mess to clear, the clean-up takes the third place and the grooming waits on the second page.
        /// </summary>
        public static PetAct Action(PetKindDef d, int mess, int page, int slot)
        {
            bool dirty = mess >= PetCatalogue.CleanBelow;
            PetAct coat = Groomable(d) ? PetAct.Groom : PetAct.Stroke;
            if (page == 0)
            {
                return slot == 0 ? PetAct.Feed : slot == 1 ? PetAct.Play : slot == 2 ? (dirty ? PetAct.Clean : coat) : PetAct.None;
            }
            switch (slot)
            {
                case 0:
                    return Walkable(d) ? PetAct.Walk : Trainable(d) ? PetAct.Train : Groomable(d) ? PetAct.Stroke : PetAct.None;
                case 1:
                    return Walkable(d) && Trainable(d) ? PetAct.Train : PetAct.None;
                case 2:
                    return dirty ? coat : PetAct.Clean;
                default:
                    return PetAct.None;
            }
        }

        /// <summary>
        /// What a pet at home does next, left to itself: its needs first (an ill animal rests, a hungry one waits at its bowl, everybody sleeps at night), then its traits: a loyal or
        /// greedy one comes to the player, a curious or playful one is about the home, a lazy or calm one rests, a shy one keeps away from somebody it does not know well yet.
        /// <paramref name="roll"/> is the caller's draw, 0 to 999; the rule itself draws nothing.
        /// </summary>
        public static PetWish Wish(PetRecord p, int hour, bool playerNear, int roll)
        {
            PetKindDef d = p.Def;
            if (d.Species == PetSpecies.Hamster || d.Species == PetSpecies.Bird)
            {
                return PetWish.Stay;
            }
            if (p.Ill == (int)PetIllness.Serious)
            {
                return PetWish.Rest;
            }
            PetTraitDef a = PetCatalogue.Traits[p.TraitA], b = PetCatalogue.Traits[p.TraitB];
            int greed = a.FoodPm * b.FoodPm / 1000;
            if (p.Food < (greed >= 1200 ? 60 : 35))
            {
                return PetWish.Eat;
            }
            if (hour >= 22 || hour < 6)
            {
                return PetWish.Rest;
            }
            int comes = a.ComePm * b.ComePm / 1000, wanders = a.WanderPm * b.WanderPm / 1000;
            int level = BondLevel(p.Bond);
            if (playerNear && comes < 600 && level < 2)
            {
                return PetWish.Hide;
            }
            int come = playerNear ? 130 * comes / 1000 * (2 + level) / 3 : 0;
            int wander = 260 * wanders / 1000;
            int play = p.Toys > 0 && p.Fun < 80 ? 90 * wanders / 1000 : 0;
            int r = Math.Max(0, Math.Min(999, roll));
            return r < come ? PetWish.Come : r < come + wander ? PetWish.Wander : r < come + wander + play ? PetWish.Play : PetWish.Rest;
        }

        /// <summary>
        /// Does what a press asks of a pet and says what happened. Nothing is charged here: the meal is taken from the cupboard by the director before a feed. A meal given by one
        /// of the home's people (<paramref name="carer"/>, as <see cref="Helper"/> gives them; 0 the player) keeps the bond from fading and builds none.
        /// </summary>
        public static PetResult Do(PetRecord p, PetAct act, int day, int stamp, bool meal, int carer = 0)
        {
            PetKindDef d = p.Def;
            PetResult result = PetResult.Done;
            switch (act)
            {
                case PetAct.Feed:
                    if (p.Food >= PetCatalogue.HungryBelow)
                    {
                        return PetResult.NotHungry;
                    }
                    if (!meal)
                    {
                        return PetResult.NoFood;
                    }
                    p.Bond = Math.Min(PetCatalogue.BondMax, p.Bond + (carer == 0 ? Gain(p, PetCatalogue.BondFeed[p.Food < 50 ? 1 : 0]) : 0));
                    p.Food = PetCatalogue.FeedFills;
                    p.LastFed = day;
                    p.Ate = stamp;
                    p.Carer = carer;
                    break;
                case PetAct.Play:
                    if (p.Ill == (int)PetIllness.Serious)
                    {
                        return PetResult.Ill;
                    }
                    if (p.Fun >= PetCatalogue.PlayBelow)
                    {
                        return PetResult.NotBored;
                    }
                    if (p.Food < 10)
                    {
                        return PetResult.Tired;
                    }
                    p.Fun = Math.Min(PetCatalogue.NeedMax, p.Fun + PetCatalogue.PlayGives);
                    p.Food = Math.Max(0, p.Food - 4);
                    p.Bond = Math.Min(PetCatalogue.BondMax, p.Bond + Gain(p, PetCatalogue.BondPlay));
                    p.LastPlay = day;
                    break;
                case PetAct.Groom:
                    if (!Groomable(d))
                    {
                        return PetResult.CoatFine;
                    }
                    if (p.Coat >= PetCatalogue.GroomBelow)
                    {
                        return PetResult.CoatFine;
                    }
                    p.Coat = Math.Min(PetCatalogue.NeedMax, p.Coat + PetCatalogue.GroomGives);
                    p.Bond = Math.Min(PetCatalogue.BondMax, p.Bond + Gain(p, PetCatalogue.BondGroom));
                    p.LastGroom = day;
                    break;
                case PetAct.Clean:
                    if (p.Mess < PetCatalogue.CleanBelow)
                    {
                        return PetResult.NothingToClean;
                    }
                    p.Mess = 0;
                    break;
                case PetAct.Train:
                    if (!Trainable(d))
                    {
                        return PetResult.CannotTrain;
                    }
                    if (p.Ill == (int)PetIllness.Serious)
                    {
                        return PetResult.Ill;
                    }
                    if (Mood(p) < PetCatalogue.TrainBelowMood || p.Food < 20 || p.Fun < 15)
                    {
                        return PetResult.Tired;
                    }
                    p.Training = Math.Min(PetCatalogue.TrainMax, p.Training + PetCatalogue.TrainGives + (p.Bond >= PetCatalogue.BondSteps[1] ? 1 : 0));
                    p.Fun = Math.Max(0, p.Fun - 4);
                    p.Bond = Math.Min(PetCatalogue.BondMax, p.Bond + Gain(p, PetCatalogue.BondTrain));
                    break;
                case PetAct.Stroke:
                    p.Bond = Math.Min(PetCatalogue.BondMax, p.Bond + Gain(p, PetCatalogue.StrokeBond));
                    p.Fun = Math.Min(PetCatalogue.NeedMax, p.Fun + 3);
                    break;
                default:
                    return PetResult.NoWalk;
            }
            p.LastTouch = day;
            return result;
        }

        /// <summary>A bond's gain, by the pet's traits.</summary>
        public static int Gain(PetRecord p, int points)
        {
            int pm = PetCatalogue.Traits[p.TraitA].BondPm * PetCatalogue.Traits[p.TraitB].BondPm / 1000;
            return Math.Max(1, (points * pm + 500) / 1000);
        }

        // ---- the walk

        /// <summary>
        /// What a walk of so many metres does for a dog: the fun, the mess taken away, the bond, the day and its record. <paramref name="counted"/> of the metres are on the
        /// record already when the game was saved in the middle of the walk: only what is new is added, so a save in a walk changes nothing. A walk with one of the home's
        /// people (<paramref name="carer"/>, as <see cref="Helper"/> gives them; 0 the player) does it the same good, but builds no bond and is no walk with the player.
        /// </summary>
        public static void Walked(PetRecord p, int metres, int day, int counted = 0, int carer = 0)
        {
            if (metres < PetCatalogue.WalkPart || metres <= counted)
            {
                return;
            }
            bool first = counted < PetCatalogue.WalkPart;
            int before = first ? 0 : counted;
            int from = Math.Min(before, PetCatalogue.WalkMetres), to = Math.Min(metres, PetCatalogue.WalkMetres);
            p.Fun = Math.Min(PetCatalogue.NeedMax, p.Fun + PetCatalogue.WalkFun * to / PetCatalogue.WalkMetres - PetCatalogue.WalkFun * from / PetCatalogue.WalkMetres);
            int left = PetCatalogue.NeedMax - PetCatalogue.WalkMessCuts * from / PetCatalogue.WalkMetres;   // per cent of the mess that was left at the save
            if (left > 0)
            {
                p.Mess = p.Mess * (PetCatalogue.NeedMax - PetCatalogue.WalkMessCuts * to / PetCatalogue.WalkMetres) / left;
            }
            if (first)
            {
                p.Food = Math.Max(0, p.Food - 6);
                p.Health = Math.Min(PetCatalogue.HealthMax, p.Health + 1);
            }
            if (carer == 0)
            {
                p.Bond = Math.Min(PetCatalogue.BondMax, p.Bond + (first ? Gain(p, PetCatalogue.BondWalk) : 0));
                p.Walks += first ? 1 : 0;
                p.Metres = (int)Math.Min(int.MaxValue / 2, (long)p.Metres + metres - before);
            }
            p.LastWalk = day;
            p.LastTouch = day;
        }

        /// <summary>Whether the n-th place it could stop at is a stop, by a draw of the save's own.</summary>
        public static bool Stop(int seed, int petId, int n) => Roll(seed, petId, 41, n, 100) < 70;

        /// <summary>Which of the walk's sights is told, of so many lines.</summary>
        public static int Sight(int seed, int petId, int day, int n, int lines) => Roll(seed, petId, 72 + n, day, lines);

        /// <summary>Whether a chance of meeting another owner is a meeting.</summary>
        public static bool Meet(int seed, int petId, int day, int n) => Roll(seed, petId, 42 + n, day, 100) < PetCatalogue.MeetChance;

        /// <summary>Which of the owners' lines is said.</summary>
        public static int MeetLine(int seed, int petId, int day, int n, int lines) => Roll(seed, petId, 62 + n, day, lines);

        // ---- the day

        /// <summary>
        /// One game day for a pet: its health, an illness, its age, its bond. The draw is the save's own; <paramref name="ageless"/> is the whole feature's option, which also
        /// stops an illness ending a life.
        /// </summary>
        public static PetDay Day(PetRecord p, int day, int daysPerYear, int seed, bool ageless)
        {
            PetDay events = PetDay.None;
            bool neglected = Neglected(p);
            if (day - p.LastTouch > PetCatalogue.BondDropDays && p.Bond > 0)
            {
                int pm = PetCatalogue.Traits[p.TraitA].DropPm * PetCatalogue.Traits[p.TraitB].DropPm / 1000;
                p.Bond = Math.Max(0, p.Bond - Math.Max(1, PetCatalogue.BondDrop * pm / 1000));
            }
            if (neglected)
            {
                p.Health = Math.Max(0, p.Health - PetCatalogue.HealthNeglect);
                events |= PetDay.Neglected;
            }
            else if (p.Ill == (int)PetIllness.None)
            {
                p.Health = Math.Min(PetCatalogue.HealthMax, p.Health + PetCatalogue.HealthMend);
            }
            if (p.Ill != (int)PetIllness.None)
            {
                p.Health = Math.Max(0, p.Health - PetCatalogue.IllHealth);
            }
            if (p.Ill == (int)PetIllness.None)
            {
                if (Roll(seed, p.Id, day, 71, 1000) < IllChance(p, day, daysPerYear, neglected))
                {
                    p.Ill = (int)PetIllness.Mild;
                    p.IllSince = day;
                    events |= PetDay.FellIll;
                }
            }
            else if (p.Ill == (int)PetIllness.Mild && day - p.IllSince >= PetCatalogue.IllSeriousDays)
            {
                p.Ill = (int)PetIllness.Serious;
                events |= PetDay.TurnedSerious;
            }
            if (CheckDue(p, day, daysPerYear) && day - p.LastCheck == daysPerYear * PetCatalogue.CheckDays)
            {
                events |= PetDay.CheckDue;
            }
            if (!ageless)
            {
                int age = AgeDays(p, day);
                if (!p.Ageless)
                {
                    if (age * 100 >= p.LifeDays * PetCatalogue.WarnPercent && p.WarnedOld < 2)
                    {
                        p.WarnedOld = 2;
                        events |= PetDay.Warned;
                    }
                    else if (age * 100 >= p.LifeDays * PetCatalogue.SeniorPercent && p.WarnedOld < 1)
                    {
                        p.WarnedOld = 1;
                        events |= PetDay.Warned;
                    }
                    if (age >= p.LifeDays)
                    {
                        events |= PetDay.Died;
                    }
                }
                if (p.Ill == (int)PetIllness.Serious && (day - p.IllSince >= PetCatalogue.IllGraveDays || p.Health <= 0))
                {
                    events |= PetDay.Died;
                }
            }
            return events;
        }

        /// <summary>Per thousand: the chance an animal falls ill on a day.</summary>
        public static int IllChance(PetRecord p, int day, int daysPerYear, bool neglected)
        {
            int chance = PetCatalogue.IllChanceBase;
            if (Senior(p, day))
            {
                chance *= PetCatalogue.IllSenior;
            }
            if (neglected || p.Health < 50)
            {
                chance *= PetCatalogue.IllNeglect;
            }
            if (Overdue(p, day, daysPerYear))
            {
                chance *= 2;
            }
            return Math.Min(500, chance);
        }

        // ---- the vet

        public static bool CheckDue(PetRecord p, int day, int daysPerYear) => day - p.LastCheck >= daysPerYear * PetCatalogue.CheckDays;

        public static bool Overdue(PetRecord p, int day, int daysPerYear) => day - p.LastCheck >= daysPerYear * PetCatalogue.CheckDays + PetCatalogue.GraceDays;

        /// <summary>The check's days left (negative once it is due), for the page.</summary>
        public static int CheckIn(PetRecord p, int day, int daysPerYear) => p.LastCheck + daysPerYear * PetCatalogue.CheckDays - day;

        public static bool JabsDue(PetRecord p, int day) => p.Def.JabFee > 0 && day >= p.JabsUntil;

        /// <summary>What the vet asks for a pet today, at the start's prices: the check, the jabs when they are due and the cure when it is ill.</summary>
        public static void Bill(PetRecord p, int day, out int check, out int jab, out int cure)
        {
            PetKindDef d = p.Def;
            check = d.VetFee;
            jab = JabsDue(p, day) ? d.JabFee : 0;
            cure = p.Ill == (int)PetIllness.Serious ? PetCatalogue.CureSerious : p.Ill == (int)PetIllness.Mild ? PetCatalogue.CureMild : 0;
            if (p.Ill == (int)PetIllness.Serious)
            {
                check *= PetCatalogue.SeriousMore;
            }
        }

        /// <summary>What the visit does for the animal: the next check a year on, the jabs, the cure, and some health back.</summary>
        public static void Treat(PetRecord p, int day, int daysPerYear)
        {
            p.LastCheck = day;
            if (p.Def.JabFee > 0)
            {
                p.JabsUntil = day + daysPerYear * PetCatalogue.CheckDays;
            }
            p.Ill = (int)PetIllness.None;
            p.IllSince = 0;
            p.Health = Math.Min(PetCatalogue.HealthMax, p.Health + 25);
        }

        // ---- insurance

        /// <summary>A month's premium for the pets, at the start's prices.</summary>
        public static int Premium(int plan, int pets, int old)
        {
            if (plan <= 0 || plan > PetCatalogue.PlanFull)
            {
                return 0;
            }
            int each = PetCatalogue.PlanPremium[plan];
            return each * (pets - old) + each * PetCatalogue.PlanOldPercent / 100 * old;
        }

        /// <summary>
        /// What the policy pays of one visit to the vet (whole money): the cure where the illness is covered, and with the full plan the check and the jabs too; one excess
        /// a visit, the plan's share of the rest, within what is left of the year's cap.
        /// </summary>
        public static int VetClaim(int plan, int check, int jab, int cure, int paidThisYear, int sinceDay, int illSince, int today)
        {
            if (plan <= 0 || plan > PetCatalogue.PlanFull || today < sinceDay + PetCatalogue.PlanWait)
            {
                return 0;
            }
            bool cureCovered = cure > 0 && !(illSince > 0 && illSince < sinceDay + PetCatalogue.PlanWait);
            int covered = (cureCovered ? cure : 0) + (plan >= PetCatalogue.PlanFull ? Math.Max(0, check) + Math.Max(0, jab) : 0);
            if (covered <= 0)
            {
                return 0;
            }
            int share = (covered - PetCatalogue.PlanExcess[plan]) * PetCatalogue.PlanShare[plan] / 100;
            int room = PetCatalogue.PlanCap[plan] - paidThisYear;
            return Math.Max(0, Math.Min(Math.Min(share, room), covered));
        }

        /// <summary>Whether an animal on offer this week was taken home already; and the bits with one more taken. A new week starts with none taken.</summary>
        public static bool OfferGone(PetSave s, bool shop, int week, int slot) => s.OfferWeek == week && (s.OfferTaken & (1 << ((shop ? 8 : 0) + slot))) != 0;

        public static void OfferTake(PetSave s, bool shop, int week, int slot)
        {
            if (s.OfferWeek != week)
            {
                s.OfferWeek = week;
                s.OfferTaken = 0;
            }
            s.OfferTaken |= 1 << ((shop ? 8 : 0) + slot);
        }

        // ---- the home

        public static int Units(PetSpecies species) => species == PetSpecies.Dog ? 2 : 1;

        /// <summary>The room a home has for animals, in units: two for the first, and one more for each so many square metres.</summary>
        public static int Capacity(int sqm)
        {
            int s = sqm > 0 ? sqm : PetCatalogue.SqmUnknown;
            return Math.Min(PetCatalogue.UnitsMost, 2 + Math.Max(0, (s - PetCatalogue.SqmFirst) / PetCatalogue.SqmEach));
        }

        public static int Used(PetSave s)
        {
            int units = 0;
            for (int i = 0; i < s.Pets.Count; i++)
            {
                units += Units(s.Pets[i].Species);
            }
            return units;
        }

        /// <summary>0 the landlord allows animals, 1 no dogs, 2 none: a rented home's, drawn from the save and the address; an owned one has no landlord.</summary>
        public static int Landlord(int seed, string street, int number, bool owned)
        {
            if (owned)
            {
                return 0;
            }
            int r = Roll(seed, Text(street), number, 81, 100);
            return r < PetCatalogue.HomeNoneChance ? 2 : r < PetCatalogue.HomeNoneChance + PetCatalogue.HomeNoDogsChance ? 1 : 0;
        }

        public static bool Allowed(int landlord, PetSpecies species) => landlord == 0 || (landlord == 1 && species != PetSpecies.Dog);

        /// <summary>The deposit of a rented home that allows pets, whole money at the start's prices, from its day's rent; none for an owned home or for a pet already in it.</summary>
        public static int Deposit(float rentPerDay) => rentPerDay <= 0f ? 0 : (int)Math.Min(100000f, rentPerDay * PetCatalogue.DepositDays);

        /// <summary>
        /// What a landlord charges a month for an animal the home does not allow (the player moved in with it): so many days of the rent, whole money at the start's prices;
        /// nothing for an animal that is allowed or a home with no rent.
        /// </summary>
        public static int LandlordFee(int landlord, PetSpecies species, float rentPerDay) =>
            Allowed(landlord, species) || rentPerDay <= 0f ? 0 : (int)Math.Min(100000f, rentPerDay * PetCatalogue.LandlordFeeDays);

        /// <summary>Whether the player may take a pet of a kind home now.</summary>
        public static PetRefusal CanTake(PetSave s, int kind, int landlord, int sqm, bool off, bool guest)
        {
            if (off)
            {
                return PetRefusal.Off;
            }
            if (guest)
            {
                return PetRefusal.Guest;
            }
            PetKindDef d = PetCatalogue.Kind(kind);
            if (s.Pets.Count >= PetCatalogue.MostPets)
            {
                return PetRefusal.Full;
            }
            if (Used(s) + Units(d.Species) > Capacity(sqm))
            {
                return PetRefusal.NoRoom;
            }
            if (!Allowed(landlord, d.Species))
            {
                return PetRefusal.Landlord;
            }
            return PetRefusal.None;
        }

        // ---- what is on offer

        /// <summary>One animal on offer for a week at the shelter (<paramref name="shop"/> false) or the pet shop.</summary>
        public static PetOffer Offer(int seed, bool shop, int week, int slot, int daysPerYear)
        {
            int n = shop ? 0 : 1;
            int kind = 0;
            int tries = 0;
            do
            {
                kind = Roll(seed, 91 + n, week, slot * 7 + tries, PetCatalogue.KindCount);
                tries++;
            }
            while (tries < 12 && (shop ? PetCatalogue.Kinds[kind].Shop <= 0 : PetCatalogue.Kinds[kind].Shelter <= 0));
            PetKindDef d = PetCatalogue.Kind(kind);
            int yearsTenths = shop ? 2 + Roll(seed, 92, week, slot, 6) : 10 + Roll(seed, 93, week, slot, 50);   // the shop's are young, the shelter's from a year to six
            int life = Math.Max(1, d.LifeMax);
            yearsTenths = Math.Min(yearsTenths, life * 10 / 3);
            return new PetOffer
            {
                Kind = kind, Male = Roll(seed, 94, week, slot, 2) == 0, AgeDays = Math.Max(20, yearsTenths * Math.Max(8, daysPerYear) / 10), Price = shop ? d.Shop : d.Shelter,
                Seed = (int)(Hash(seed, 95, week, slot) & 0x7FFFFFFF)
            };
        }

        /// <summary>The week of a day, for the offers.</summary>
        public static int Week(int day) => Math.Max(0, day) / 7;

        /// <summary>
        /// What taking an animal home costs beside its price (whole money, the start's prices): its things when it is the home's first of its kind (a bed and bowls, a tray,
        /// a cage), and the landlord's deposit with the first pet in a rented home.
        /// </summary>
        public static void Extras(PetSave s, int kind, bool owned, float rentPerDay, out int kit, out int deposit)
        {
            PetSpecies species = PetCatalogue.SpeciesOf(kind);
            bool first = true;
            for (int i = 0; i < s.Pets.Count; i++)
            {
                first &= s.Pets[i].Species != species;
            }
            kit = first ? PetCatalogue.KitPrice[(int)species] : 0;
            deposit = !owned && s.Deposit == 0 && s.Pets.Count == 0 ? Deposit(rentPerDay) : 0;
        }

        /// <summary>
        /// An animal comes home: its record, with its life drawn from the save and the animal (a year together at the least), its traits, and seen by a vet on the day it
        /// came. A name of nothing is the one the offer suggested.
        /// </summary>
        public static PetRecord Arrive(PetSave s, PetOffer o, string name, int day, int daysPerYear)
        {
            int dpy = Math.Max(8, daysPerYear);
            var p = new PetRecord
            {
                Id = s.NextId++, Kind = o.Kind, Male = o.Male, Born = day - o.AgeDays, Adopted = day,
                LifeDays = Math.Max(LifeDays(o.Kind, s.Seed, o.Seed, dpy), o.AgeDays + dpy),
                Food = 80, Fun = 60, Coat = 80, LastCheck = day, LastFed = day, LastPlay = day, LastGroom = day, LastTouch = day
            };
            p.JabsUntil = p.Def.JabFee > 0 ? day + dpy * PetCatalogue.CheckDays : 0;
            Traits(s.Seed, o.Seed, out p.TraitA, out p.TraitB);
            string clean = Clean(name);
            p.Name = clean.Length > 0 ? clean : SuggestName(s.Seed, o.Seed);
            s.Pets.Add(p);
            return p;
        }

        // ---- the show

        public static bool ShowOn(int day) => day > 0 && day % PetCatalogue.ShowEvery == PetCatalogue.ShowDayOfCycle;

        /// <summary>The show a dog can still be entered for or walked in: today's until its ring closes, and one entry a show (<paramref name="last"/>: the day of the last one judged).</summary>
        public static int ShowDay(int day, int hour, int last) => NextShow(ShowOn(day) && (hour >= PetCatalogue.ShowHour || last == day) ? day + 1 : day);

        /// <summary>The day of the next show on or after a day.</summary>
        public static int NextShow(int day)
        {
            int d = Math.Max(1, day);
            int into = d % PetCatalogue.ShowEvery;
            return d + (into <= PetCatalogue.ShowDayOfCycle ? PetCatalogue.ShowDayOfCycle - into : PetCatalogue.ShowEvery - into + PetCatalogue.ShowDayOfCycle);
        }

        public static bool CanEnter(PetRecord p, int day, int daysPerYear, out PetRefusalShow why)
        {
            why = PetRefusalShow.None;
            if (p.Species != PetSpecies.Dog)
            {
                why = PetRefusalShow.NotADog;
            }
            else if (p.Ill != (int)PetIllness.None || p.Health < 60)
            {
                why = PetRefusalShow.Unwell;
            }
            else if (p.Training < PetCatalogue.ShowTrainLeast)
            {
                why = PetRefusalShow.Untrained;
            }
            else if (Young(p, day, daysPerYear))
            {
                why = PetRefusalShow.TooYoung;
            }
            return why == PetRefusalShow.None;
        }

        public static int BreedBonus(PetKindDef d) => d.Id == "shepherd" ? 25 : d.Id == "retriever" ? 20 : 10;

        /// <summary>A dog's score at a show: its training, its bond, its coat, its health, a groomed coat and the day's form; the same in every ring.</summary>
        public static int ShowScore(PetRecord p, int day, int seed)
        {
            int groomed = day - p.LastGroom <= PetCatalogue.ShowGroomWithin ? 60 : 0;
            return p.Training * 3 + p.Bond / 4 + p.Coat * 2 + p.Health + groomed + BreedBonus(p.Def) + Roll(seed, p.Id, day, 101, 60);
        }

        /// <summary>The score of one of the ring's other dogs. The first of them are the tycoons' own (<see cref="PetCatalogue.RivalRingDogs"/>), trained as a rich owner's dog is.</summary>
        public static int RingScore(int seed, int dog, int day) => 250 + Roll(seed, 102 + dog, day, 0, 500) + (dog < PetCatalogue.RivalRingDogs ? 60 : 0);

        /// <summary>
        /// The placing: the dogs of the ring drawn from the save, the day and the show, so every machine gives the same. <paramref name="rivals"/> has a bit for each tycoon
        /// in business: theirs are the ring's first dogs, and one who is not has no dog there.
        /// </summary>
        public static ShowResult Show(PetRecord p, int day, int seed, int rivals = 0)
        {
            int score = ShowScore(p, day, seed);
            int place = 1, best = score, winner = -1;
            for (int i = 0; i < PetCatalogue.ShowField; i++)
            {
                bool theirs = i < PetCatalogue.RivalRingDogs;
                if (theirs && (rivals & (1 << i)) == 0)
                {
                    continue;
                }
                int other = RingScore(seed, i, day);
                place += other > score ? 1 : 0;
                if (other > best)
                {
                    best = other;
                    winner = theirs ? i : -1;
                }
            }
            int prize = place < PetCatalogue.ShowPrize.Length ? PetCatalogue.ShowPrize[place] : 0;
            return new ShowResult { Score = score, Place = place, Prize = prize, Trophy = place == 1, Winner = place == 1 ? -1 : winner };
        }

        // ---- the pet counter

        public static bool CounterShop(string businessType)
        {
            for (int i = 0; businessType != null && i < PetCatalogue.CounterKinds.Length; i++)
            {
                if (businessType.IndexOf(PetCatalogue.CounterKinds[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A district's love of pets, per cent, by the save and the district's name.</summary>
        public static int DistrictLove(int seed, string district) =>
            PetCatalogue.CounterLoveFrom + Roll(seed, Text(district), 111, 0, PetCatalogue.CounterLoveTo - PetCatalogue.CounterLoveFrom + 1);

        /// <summary>What the counter did on a day at the start's prices: the goods sold, what the stock cost, the grooming and the animals.</summary>
        public static void Counter(int level, int shopDay, int love, int rivals, int seed, int day, out int goods, out int stock, out int groom, out int animals)
        {
            int l = Math.Max(0, Math.Min(PetCatalogue.CounterLevels, level));
            if (l == 0 || shopDay <= 0)
            {
                goods = stock = groom = animals = 0;   // (a shop that took nothing lately sold nothing at its pet counter either: it was shut)
                return;
            }
            int sold = Math.Max(PetCatalogue.CounterFloor[l], shopDay * PetCatalogue.CounterShare[l] / 100);
            int cut = Math.Max(0, 100 - PetCatalogue.CounterRivalCut * Math.Max(0, rivals));
            goods = sold * Math.Max(1, love) / 100 * cut / 100;
            stock = goods * PetCatalogue.CounterStockPercent / 100;
            groom = l >= PetCatalogue.CounterGroomLevel ? goods * PetCatalogue.CounterGroomShare / 100 : 0;
            animals = l >= PetCatalogue.CounterAnimalLevel ? PetCatalogue.CounterAnimalMargin * (60 + Roll(seed, 112, day, 0, 81)) / 100 * cut / 100 : 0;
        }

        /// <summary>Whether a tycoon (0 to 2) sells pet goods in their shops: two of the three do, and the one who does not is drawn from the save's seed.</summary>
        public static bool RivalSells(int seed, int tycoon)
        {
            return tycoon >= 0 && tycoon < 3 && tycoon != Roll(seed, 121, 0, 0, 3);
        }

        // ---- the people round the player

        /// <summary>How a person takes an animal: -1 minds, 0 does not mind, 1 is glad. A child is always glad.</summary>
        public static int Attitude(int seed, int person, PetSpecies species)
        {
            int r = Roll(seed, person, 131 + (int)species, 0, 100);
            return r < 18 ? -1 : r < 55 ? 0 : 1;
        }

        /// <summary>The home's remark on a day: 1 the mess, 2 the noise, 0 nothing. Seeded, at most once in <see cref="PetCatalogue.HomeReactionDays"/>.</summary>
        public static int Remark(PetSave s, int day)
        {
            if (day - s.RemarkDay < PetCatalogue.HomeReactionDays || s.Pets.Count == 0)
            {
                return 0;
            }
            for (int i = 0; i < s.Pets.Count; i++)
            {
                PetRecord p = s.Pets[i];
                if (p.Mess >= PetCatalogue.MessSick - 10)
                {
                    return 1;
                }
                int noise = PetCatalogue.Traits[p.TraitA].NoisePm * PetCatalogue.Traits[p.TraitB].NoisePm / 1000;
                if (noise >= 1500 && Roll(s.Seed, p.Id, day, 141, 100) < PetCatalogue.NoiseChance * 4)
                {
                    return 2;
                }
            }
            return 0;
        }

        // ---- the city's walkers

        public static int CityKind(int seed, int n) => Roll(seed, 151, n, 0, 100) < 40 ? PetCatalogue.Retriever : Roll(seed, 152, n, 0, 100) < 58 ? PetCatalogue.Terrier : PetCatalogue.Shepherd;

        // ---- a memory

        public static PetMemory Remember(PetRecord p, int day, int cause) =>
            new PetMemory { Name = p.Name, Kind = p.Kind, Born = p.Born, Died = day, Bond = p.Bond, Wins = p.Wins, Cause = cause };
    }

    /// <summary>Why a dog cannot be entered in the show.</summary>
    public enum PetRefusalShow : byte
    {
        None = 0,
        NotADog = 1,
        Unwell = 2,
        Untrained = 3,
        TooYoung = 4
    }
}

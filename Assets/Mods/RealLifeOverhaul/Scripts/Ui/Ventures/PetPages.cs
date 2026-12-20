using System;
using System.Collections.Generic;
using RealLifeOverhaul.Pets;

namespace RealLifeOverhaul.Ui
{
    /// <summary>What the Pets pages do in the game: each is the director's own call, so a page can only reach what the director allows.</summary>
    public interface IPetActions
    {
        /// <summary>This pet never grows old, or does again.</summary>
        void Ageless(int pet, bool on);

        /// <summary>A new name, typed in the game's own box.</summary>
        void Rename(int pet);

        /// <summary>The pet goes to a new home through the shelter, after the game's own question.</summary>
        void Rehome(int pet);

        /// <summary>A bag of food ordered to the door.</summary>
        void OrderBag();

        /// <summary>Who of the home may feed and walk the pets: one of PetRules' bits on or off.</summary>
        void Helper(int bit, bool on);

        /// <summary>The way to one of the three places (PetFacts' numbers) on the game's destination guider.</summary>
        void Guide(int place);

        /// <summary>Takes the pets' policy or changes it (1 basic, 2 full); 0 ends it. The Insurance app's page of the pets' cover makes the same call.</summary>
        void TakePlan(int plan);

        /// <summary>Sets up the pet counter in a shop of the player's, or builds the one there on by a level.</summary>
        void CounterSetUp(string place);

        /// <summary>Closes the pet counter, after the game's own question.</summary>
        void CounterClose();
    }

    /// <summary>
    /// The Pets pages: the animals at home each with its needs, its mood and its bond, the cupboard and the people who help, the vet and the cover, the city's dog show,
    /// and the pet counter in a shop of the player's own. What is done by hand (feeding, play, grooming, a walk, the vet's table, the ring) is done in the world; the pages
    /// show how things stand and hold the few choices that are choices. Every number comes from <see cref="PetFacts"/>, which the director fills. Game-free.
    /// </summary>
    public static class PetPages
    {
        public const int TabPets = 0, TabCare = 1, TabVet = 2, TabShows = 3, TabBusiness = 4, Tabs = 5;
        public const string PetKey = "p:", ShopKey = "s:";

        private static readonly UiIcon[] SpeciesIcons = { UiIcon.TennisBall, UiIcon.Eye, UiIcon.Ring, UiIcon.MusicNotes };
        private static readonly string[] PlaceKeys = { "reallife_pet_shelter_name", "reallife_pet_shop_name", "reallife_pet_vet_name" };
        private static readonly string[] PlaceEnglish = { "Animal shelter", "Pet shop", "Vet's practice" };
        private static readonly string[] HelperKeys = { "reallife_pet_helper_partner", "reallife_pet_helper_staff", "reallife_pet_helper_mate", "reallife_pet_helper_child" };
        private static readonly string[] HelperEnglish = { "Your partner", "The household's staff", "Your roommate", "Your children" };
        private static readonly int[] HelperBits = { PetRules.HelpPartner, PetRules.HelpStaff, PetRules.HelpMate, PetRules.HelpChild };
        private static readonly string[] KindEnglish = { "Retriever", "Terrier", "Shepherd dog", "Ginger cat", "Tabby cat", "Black cat", "Hamster", "Budgie", "Parrot" };
        private static readonly string[] TraitEnglish = { "Playful", "Calm", "Greedy", "Shy", "Loyal", "Curious", "Lazy", "Noisy" };
        private static readonly string[] MoodEnglish = { "Miserable", "Low", "Content", "Happy" };
        private static readonly string[] BondEnglish = { "Wary of you", "Used to you", "A friend", "Close to you", "Devoted to you" };
        private static readonly string[] IllEnglish = { "Well", "Unwell", "Seriously ill" };
        private static readonly string[] PlanEnglish = { "No cover", "Basic cover", "Full cover" };
        private static readonly string[] LevelEnglish = { "None", "Pet goods", "Pet goods and grooming", "Pet goods, grooming and animals" };
        private static readonly string[] CauseEnglish = { "Old age", "An illness", "A new home" };
        private static readonly string[] CarerEnglish = { "You", "Your partner", "The household's staff", "Your roommate", "A child" };
        private static readonly string[] LandlordEnglish = { "Allows animals", "Allows no dogs", "Allows no animals" };
        private static readonly string[] ShowWhyEnglish = { "Can enter", "Not a dog", "Unwell", "Needs training", "Too young" };

        /// <summary>The English the samples and the checks read a kind's name in; the locale's key is reallife_pet_kind_ and the kind's id.</summary>
        public static string KindName(VentWords w, int kind) =>
            w.T("reallife_pet_kind_" + PetCatalogue.Kind(kind).Id, KindEnglish[Math.Max(0, Math.Min(KindEnglish.Length - 1, kind))]);

        public static string TraitName(VentWords w, int trait)
        {
            int t = Math.Max(0, Math.Min(TraitEnglish.Length - 1, trait));
            return w.T("reallife_pet_trait_" + PetCatalogue.Traits[t].Id, TraitEnglish[t]);
        }

        public static string MoodName(VentWords w, int tier) => w.T("reallife_pet_mood_" + Math.Max(0, Math.Min(3, tier)), MoodEnglish[Math.Max(0, Math.Min(3, tier))]);

        public static string BondName(VentWords w, int level) => w.T("reallife_pet_bond_" + Math.Max(0, Math.Min(4, level)), BondEnglish[Math.Max(0, Math.Min(4, level))]);

        public static string IllName(VentWords w, int ill) => w.T("reallife_pet_ill_" + Math.Max(0, Math.Min(2, ill)), IllEnglish[Math.Max(0, Math.Min(2, ill))]);

        public static string PlanName(VentWords w, int plan) => w.T("reallife_pet_plan_" + Math.Max(0, Math.Min(2, plan)), PlanEnglish[Math.Max(0, Math.Min(2, plan))]);

        public static string LevelName(VentWords w, int level) =>
            w.T("reallife_pet_counter_level_" + Math.Max(0, Math.Min(3, level)), LevelEnglish[Math.Max(0, Math.Min(3, level))]);

        /// <summary>An age of so many days as "3 years" or "5 months", in the game's years.</summary>
        public static string Age(VentWords w, int days, int daysPerYear)
        {
            int years = days / Math.Max(8, daysPerYear);
            if (years >= 1)
            {
                return w.F(years == 1 ? "reallife_pet_age_year" : "reallife_pet_age_years", years == 1 ? "{n} year" : "{n} years", "n", years.ToString());
            }
            int months = Math.Max(1, days * 12 / Math.Max(8, daysPerYear));
            return w.F(months == 1 ? "reallife_pet_age_month" : "reallife_pet_age_months", months == 1 ? "{n} month" : "{n} months", "n", months.ToString());
        }

        /// <summary>"today", "tomorrow" or "in 5 days".</summary>
        public static string When(VentWords w, int days) => days <= 0 ? w.T("reallife_pet_when_today", "today") : days == 1 ? w.T("reallife_pet_when_tomorrow", "tomorrow")
            : w.F("reallife_pet_when_days", "in {n} days", "n", days.ToString());

        private static UiIcon IconOf(PetSpecies species) => SpeciesIcons[Math.Max(0, Math.Min(SpeciesIcons.Length - 1, (int)species))];

        private static UiRole MoodTone(int tier) => tier >= 2 ? UiRole.Ok : UiRole.Warn;

        public static void Fill(VentModel m, VentView v, PetFacts f, IPetActions act, VentWords w)
        {
            m.Title = w.T("reallife_pet_app", "Pets");
            m.Icon = UiIcon.TennisBall;
            m.Prompts = VenPages.Prompts(w);
            var runs = new VentRuns();
            int due = 0;
            for (int i = 0; i < f.Pets.Count; i++)
            {
                due += f.Pets[i].Ill != 0 || f.Pets[i].CheckIn <= 0 ? 1 : 0;
            }
            m.Nav = new[]
            {
                new UiNavEntry { Icon = UiIcon.Heart, Label = w.T("reallife_pet_tab_pets", "Your animals"), Count = f.Pets.Count > 0 ? f.Pets.Count.ToString() : null },
                new UiNavEntry { Icon = UiIcon.Home, Label = w.T("reallife_pet_tab_care", "Care") },
                new UiNavEntry { Icon = UiIcon.Heartbeat, Label = w.T("reallife_pet_tab_vet", "Vet and cover"), Count = due > 0 ? due.ToString() : null },
                new UiNavEntry { Icon = UiIcon.Trophy, Label = w.T("reallife_pet_tab_shows", "Dog show") },
                new UiNavEntry { Icon = UiIcon.Store, Label = w.T("reallife_pet_tab_business", "Pet counter") }
            };
            m.Tab = Math.Max(0, Math.Min(Tabs - 1, v.Tab));
            if (!f.Ready)
            {
                m.Shape = VentShape.Off;
                m.OffTitle = w.T("reallife_pet_off_title", "Pets are not running");
                m.OffBody = w.T("reallife_pet_off_body", "Load a save with Pets switched on to take an animal home, look after it by hand and walk a dog on its lead.");
                m.Runs = runs.ToArray();
                return;
            }
            m.HeroFigures = new[]
            {
                new UiFigureModel { Label = w.T("reallife_pet_fig_home", "Animals at home"), Value = f.Pets.Count.ToString() },
                new UiFigureModel { Label = w.T("reallife_pet_fig_meals", "Meals in the cupboard"), Value = f.Meals.ToString() },
                new UiFigureModel { Label = w.T("reallife_pet_fig_show", "The next dog show"), Value = When(w, f.ShowIn) }
            };
            switch (m.Tab)
            {
                case TabCare: Care(m, f, act, w, runs); break;
                case TabVet: Vet(m, f, act, w, runs); break;
                case TabShows: Shows(m, f, act, w, runs); break;
                case TabBusiness: Business(m, v, f, act, w, runs); break;
                default: Pets(m, v, f, act, w, runs); break;
            }
            m.Runs = runs.ToArray();
        }

        // ---- the animals

        private static void Pets(VentModel m, VentView v, PetFacts f, IPetActions act, VentWords w, VentRuns runs)
        {
            var left = new List<VentBlock>(8);
            var right = new List<VentBlock>(16);
            left.Add(VentBlock.Section(w.T("reallife_pet_sec_home", "At home")));
            if (f.Guest)
            {
                left.Add(VentBlock.Note(w.T("reallife_pet_guest", "A guest in a Going Public session takes no animal home. Those of your own save wait there for you."), UiRole.Warn));
            }
            int picked = -1;
            for (int i = 0; i < f.Pets.Count; i++)
            {
                picked = v.Pick == PetKey + f.Pets[i].Id ? i : picked;
            }
            picked = picked < 0 && f.Pets.Count > 0 ? 0 : picked;
            if (f.Pets.Count == 0)
            {
                left.Add(VentBlock.Note(w.T("reallife_pet_none", "No animal lives with you yet. The animal shelter has dogs, cats and small animals to adopt for a small fee,"
                    + " and the pet shop sells young ones and a parrot. Both are on a floor in the city, with new animals every week.")));
                left.Add(VentBlock.Link(w.T("reallife_pet_way_shelter", "Show the way to the animal shelter"), runs.Add(() => { act.Guide(PetFacts.ShelterPlace); return true; })));
                left.Add(VentBlock.Link(w.T("reallife_pet_way_shop", "Show the way to the pet shop"), runs.Add(() => { act.Guide(PetFacts.ShopPlace); return true; })));
            }
            else
            {
                var items = new VentItem[f.Pets.Count];
                for (int i = 0; i < items.Length; i++)
                {
                    PetFact p = f.Pets[i];
                    string key = PetKey + p.Id;
                    items[i] = new VentItem
                    {
                        Icon = IconOf(p.Species), Title = p.Name,
                        Sub = w.F("reallife_pet_item_sub", "{kind}, {age}", "kind", KindName(w, p.Kind), "age", Age(w, p.AgeDays, f.DaysPerYear)),
                        Chip = p.Ill != 0 ? IllName(w, p.Ill) : MoodName(w, p.MoodTier), ChipTone = p.Ill != 0 ? UiRole.Warn : MoodTone(p.MoodTier),
                        Amount = string.Empty, Run = runs.Add(() => { v.Pick = key; return true; })
                    };
                }
                left.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
            }
            if (f.HasHome)
            {
                left.Add(VentBlock.Row(w.T("reallife_pet_row_room", "Room at home"), w.F("reallife_pet_room_value", "{used} of {room} places taken", "used", f.Used.ToString(),
                    "room", f.Capacity.ToString())));
            }
            if (f.Memories.Count > 0)
            {
                left.Add(VentBlock.Section(w.T("reallife_pet_sec_memory", "In memory")));
                var gone = new VentItem[f.Memories.Count];
                for (int i = 0; i < gone.Length; i++)
                {
                    PetMemoryFact g = f.Memories[i];
                    gone[i] = new VentItem
                    {
                        Icon = UiIcon.Heart, Title = g.Name,
                        Sub = w.F("reallife_pet_item_sub", "{kind}, {age}", "kind", KindName(w, g.Kind), "age", Age(w, g.AgeDays, f.DaysPerYear)),
                        Chip = w.T("reallife_pet_cause_" + Math.Max(0, Math.Min(2, g.Cause)), CauseEnglish[Math.Max(0, Math.Min(2, g.Cause))]), ChipTone = UiRole.None,
                        Amount = string.Empty, Run = -1
                    };
                }
                left.Add(new VentBlock { Kind = VentBlockKind.Items, Items = gone });
            }
            if (picked >= 0)
            {
                One(right, f, f.Pets[picked], act, w, runs);
            }
            else
            {
                right.Add(VentBlock.Section(w.T("reallife_pet_sec_keeping", "Keeping an animal")));
                right.Add(VentBlock.Note(w.T("reallife_pet_keeping", "At home an animal rests, eats, wanders and comes to you. Stand by it and use the interact key to feed it, play,"
                    + " groom it, clean up after it and teach a dog or a parrot tricks. What you do by hand is what makes it yours.")));
                right.Add(VentBlock.Note(w.T("reallife_pet_keeping_cost", "It needs a meal a day from the cupboard, a yearly check at the vet's, and room: a dog takes two places"
                    + " and any other animal one. Some landlords allow no dog, and some no animal at all.")));
            }
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        // One animal's own page: who it is, how it is, and the two choices that are the player's alone.
        private static void One(List<VentBlock> right, PetFacts f, PetFact p, IPetActions act, VentWords w, VentRuns runs)
        {
            int id = p.Id;
            right.Add(VentBlock.Section(p.Name));
            right.Add(VentBlock.Row(w.T("reallife_pet_row_kind", "Kind"), KindName(w, p.Kind)));
            right.Add(VentBlock.Row(w.T("reallife_pet_row_sex_age", "Sex and age"), w.F("reallife_pet_desk_animal", "{sex}, {age}",
                "sex", p.Male ? w.T("reallife_pet_sex_male", "Male") : w.T("reallife_pet_sex_female", "Female"), "age", Age(w, p.AgeDays, f.DaysPerYear))));
            right.Add(VentBlock.Row(w.T("reallife_pet_row_nature", "Nature"), p.TraitA == p.TraitB ? TraitName(w, p.TraitA)
                : w.F("reallife_pet_traits", "{a}, {b}", "a", TraitName(w, p.TraitA), "b", TraitName(w, p.TraitB))));
            right.Add(VentBlock.Row(w.T("reallife_pet_row_mood", "Mood"), MoodName(w, p.MoodTier), p.MoodTier >= 2 ? UiRole.Text : UiRole.Warn));
            right.Add(VentBlock.Row(w.T("reallife_pet_row_bond", "Bond"), BondName(w, p.BondLevel)));
            int carer = Math.Max(0, Math.Min(CarerEnglish.Length - 1, p.Carer));
            right.Add(VentBlock.Row(w.T("reallife_pet_row_carer", "Fed last by"), w.T("reallife_pet_carer_" + carer, CarerEnglish[carer])));
            right.Add(VentBlock.Meter(w.T("reallife_pet_meter_food", "Fed"), p.Food, p.Food.ToString()));
            right.Add(VentBlock.Meter(w.T("reallife_pet_meter_fun", "Played with"), p.Fun, p.Fun.ToString()));
            right.Add(VentBlock.Meter(w.T("reallife_pet_meter_coat", "Coat"), p.Coat, p.Coat.ToString()));
            right.Add(VentBlock.Meter(w.T("reallife_pet_meter_clean", "Clean place"), 100 - p.Mess, (100 - p.Mess).ToString()));
            right.Add(VentBlock.Meter(w.T("reallife_pet_meter_health", "Health"), p.Health, p.Health.ToString()));
            if (p.Trainable)
            {
                right.Add(VentBlock.Row(w.T("reallife_pet_row_training", "Tricks learnt"), w.F("reallife_pet_of_hundred", "{n} of 100", "n", p.Training.ToString())));
            }
            if (p.Walkable)
            {
                right.Add(VentBlock.Row(w.T("reallife_pet_row_walks", "Walks with you"), w.F("reallife_pet_walks_value", "{n}, {m} m in all", "n", p.Walks.ToString(),
                    "m", p.Metres.ToString())));
            }
            if (p.Ill != 0)
            {
                right.Add(VentBlock.Note(w.T("reallife_pet_state_ill", "It is ill. Take it to the vet's practice: an illness left alone grows serious within days."), UiRole.Warn));
            }
            else if (p.OnWalk)
            {
                right.Add(VentBlock.Note(w.T("reallife_pet_state_walk", "Out on a walk with you now.")));
            }
            else if (p.Stage == 2 && !p.Ageless && !f.AllAgeless)
            {
                right.Add(VentBlock.Note(w.T("reallife_pet_state_old", "It is old now: it sleeps more, needs a rest sooner and falls ill more easily. It is glad of your company.")));
            }
            right.Add(VentBlock.Switch(w.T("reallife_pet_switch_ageless", "Never grows old"), p.Ageless || f.AllAgeless,
                runs.Add(() => { act.Ageless(id, !p.Ageless); return true; }), f.AllAgeless));
            if (f.AllAgeless)
            {
                right.Add(VentBlock.Note(w.T("reallife_pet_ageless_enabled", "No animal grows old or dies")));   // the option goes before the animal's own switch, which keeps its setting
            }
            right.Add(VentBlock.Buttons(
                new UiActionModel { Label = w.T("reallife_pet_btn_rehome", "Find it a new home"), Kind = UiButtonKind.Secondary, Icon = UiIcon.SignOut,
                    Arg = runs.Add(() => { act.Rehome(id); return true; }) },
                new UiActionModel { Label = w.T("reallife_pet_btn_rename", "Rename"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Pencil,
                    Arg = runs.Add(() => { act.Rename(id); return true; }) }));
        }

        // ---- care: the cupboard, the home, who helps and where the places are

        private static void Care(VentModel m, PetFacts f, IPetActions act, VentWords w, VentRuns runs)
        {
            var left = new List<VentBlock>(10);
            var right = new List<VentBlock>(10);
            left.Add(VentBlock.Section(w.T("reallife_pet_sec_cupboard", "The food cupboard")));
            left.Add(VentBlock.Row(w.T("reallife_pet_row_meals", "Meals in it"), f.Meals.ToString(), f.Meals <= 3 && f.Pets.Count > 0 ? UiRole.Warn : UiRole.Text));
            if (f.Due > 0)
            {
                left.Add(VentBlock.Row(w.T("reallife_pet_row_due", "On its way"), w.F("reallife_pet_due_value", "{n} meals, tomorrow", "n", f.Due.ToString())));
            }
            left.Add(VentBlock.Note(w.F("reallife_pet_cupboard_note", "A meal is taken from the cupboard each time an animal is fed. A bag holds {n} meals."
                + " The pet shop sells it for less than it costs brought to the door.", "n", f.MealsPerBag.ToString())));
            left.Add(VentBlock.Buttons(new UiActionModel
            {
                Label = w.F("reallife_pet_btn_bag", "Order a bag for {amount}", "amount", w.Money(f.BagPrice)), Kind = UiButtonKind.Primary, Icon = UiIcon.Package, Key = UiAction.Alt,
                Disabled = !f.CanOrder || f.Cash < f.BagPrice, Arg = runs.Add(() => { act.OrderBag(); return true; })
            }));
            left.Add(VentBlock.Section(w.T("reallife_pet_sec_house", "Your home")));
            if (f.Boarded)
            {
                left.Add(VentBlock.Note(w.T("reallife_pet_note_boarded", "You have no home now, so your animals are staying at the animal shelter. They want for nothing there,"
                    + " and they come home with you when you have one again."), UiRole.Warn));
            }
            else if (!f.HasHome)
            {
                left.Add(VentBlock.Note(w.T("reallife_pet_no_home", "You have no home yet. An animal needs one to come to."), UiRole.Warn));
            }
            else
            {
                left.Add(VentBlock.Row(w.T("reallife_bld_row_address", "Address"), f.Home));
                left.Add(VentBlock.Row(w.T("reallife_pet_row_room", "Room at home"), w.F("reallife_pet_room_value", "{used} of {room} places taken", "used", f.Used.ToString(),
                    "room", f.Capacity.ToString())));
                left.Add(VentBlock.Row(w.T("reallife_pet_row_landlord", "The landlord"), f.Owned ? w.T("reallife_pet_landlord_own", "The home is your own")
                    : w.T("reallife_pet_landlord_" + Math.Max(0, Math.Min(2, f.Landlord)), LandlordEnglish[Math.Max(0, Math.Min(2, f.Landlord))]),
                    !f.Owned && f.Landlord != 0 ? UiRole.Warn : UiRole.Text));
                if (f.Deposit > 0)
                {
                    left.Add(VentBlock.Row(w.T("reallife_pet_row_deposit", "Deposit the landlord holds"), w.Money(f.Deposit)));
                }
            }
            right.Add(VentBlock.Section(w.T("reallife_pet_sec_helpers", "Who may feed and walk them")));
            for (int i = 0; i < HelperBits.Length; i++)
            {
                int bit = HelperBits[i];
                bool on = (f.Helpers & bit) != 0;
                string where = (f.AtHome & bit) != 0 ? w.T("reallife_pet_helper_here", "in this home")
                    : bit == PetRules.HelpChild && (f.AtHome & PetRules.YoungChild) != 0 ? w.T("reallife_pet_helper_young", "still too young")
                    : w.T("reallife_pet_helper_away", "not in this home");
                right.Add(VentBlock.Switch(w.F("reallife_pet_helper_line", "{who} ({where})", "who", w.T(HelperKeys[i], HelperEnglish[i]), "where", where), on,
                    runs.Add(() => { act.Helper(bit, !on); return true; })));
            }
            right.Add(VentBlock.Note(w.T("reallife_pet_helpers_note", "Those you allow feed a hungry animal in the morning and walk a dog in the evening when it has had"
                + " little play. With an empty cupboard they buy a meal with your money. A child of school age feeds but does not walk a dog alone.")));
            right.Add(VentBlock.Section(w.T("reallife_pet_sec_places", "Places in the city")));
            var items = new VentItem[PetFacts.PlaceCount];
            for (int i = 0; i < items.Length; i++)
            {
                int place = i;
                items[i] = new VentItem
                {
                    Icon = UiIcon.MapPin, Title = w.T(PlaceKeys[i], PlaceEnglish[i]),
                    Sub = f.Places[i] ?? w.T("reallife_pet_place_none", "No floor in this city yet"),
                    Chip = f.Places[i] != null ? w.T("reallife_pet_place_way", "Show the way") : null, ChipTone = UiRole.None, Amount = string.Empty,
                    Run = runs.Add(() => { act.Guide(place); return true; })
                };
            }
            right.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        // ---- the vet and the cover

        private static void Vet(VentModel m, PetFacts f, IPetActions act, VentWords w, VentRuns runs)
        {
            var left = new List<VentBlock>(6);
            var right = new List<VentBlock>(12);
            left.Add(VentBlock.Section(w.T("reallife_pet_sec_vet", "At the vet's practice")));
            if (f.Pets.Count == 0)
            {
                left.Add(VentBlock.Note(w.T("reallife_pet_vet_empty", "With an animal at home, its yearly check, its jabs and what a visit costs today are listed here.")));
            }
            else
            {
                var items = new VentItem[f.Pets.Count];
                for (int i = 0; i < items.Length; i++)
                {
                    PetFact p = f.Pets[i];
                    items[i] = new VentItem
                    {
                        Icon = IconOf(p.Species), Title = p.Name,
                        Sub = p.Ill != 0 ? w.F("reallife_pet_vet_ill", "{ill}: it needs the vet", "ill", IllName(w, p.Ill))
                            : p.CheckIn <= 0 ? w.T("reallife_pet_vet_due", "Its yearly check is due")
                            : w.F("reallife_pet_vet_due_in", "Next yearly check {when}", "when", When(w, p.CheckIn)),
                        Chip = p.Pays > 0 ? w.F("reallife_pet_vet_pays", "Cover pays {amount}", "amount", w.Money(p.Pays)) : p.JabsDue ? w.T("reallife_pet_vet_jabs", "Jabs due") : null,
                        ChipTone = p.Pays > 0 ? UiRole.Ok : UiRole.Warn, Amount = w.Money(p.Bill), Run = -1
                    };
                }
                left.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
                left.Add(VentBlock.Note(w.T("reallife_pet_vet_note", "The sum is what a visit costs today: the check, the jabs when they are due and the cure when it is ill."
                    + " Go to the vet's desk to have it seen to. A dog can come along on its lead.")));
            }
            left.Add(VentBlock.Link(w.T("reallife_pet_way_vet", "Show the way to the vet's practice"), runs.Add(() => { act.Guide(PetFacts.VetPlace); return true; })));
            right.Add(VentBlock.Section(w.T("reallife_pet_sec_cover", "Pet insurance")));
            right.Add(VentBlock.Row(w.T("reallife_pet_row_plan", "Your policy"), PlanName(w, f.Plan), f.Plan != 0 ? UiRole.Ok : UiRole.Text));
            if (f.Plan != 0)
            {
                int plan = Math.Max(1, Math.Min(2, f.Plan));
                right.Add(VentBlock.Row(w.T("reallife_pet_row_premium", "A month, for your animals"), w.Money(f.Premium[plan])));
                right.Add(VentBlock.Row(w.T("reallife_pet_row_next_premium", "Next premium"), When(w, f.PlanDueIn), f.PlanMissed > 0 ? UiRole.Warn : UiRole.Text));
                right.Add(VentBlock.Row(w.T("reallife_pet_row_paid_year", "Paid back this year"), w.Money(f.PlanPaid)));
                right.Add(VentBlock.Row(w.T("reallife_pet_row_cap", "Pays at most in a year"), w.Money(f.Cap[plan])));
                if (f.PlanWaitLeft > 0)
                {
                    right.Add(VentBlock.Note(w.F("reallife_pet_cover_wait", "The policy starts to pay {when}. An illness that begins before then is not covered.",
                        "when", When(w, f.PlanWaitLeft)), UiRole.Warn));
                }
            }
            else
            {
                right.Add(VentBlock.Row(PlanName(w, 1), w.F("reallife_pet_month", "{amount} a month", "amount", w.Money(f.Premium[1]))));
                right.Add(VentBlock.Row(PlanName(w, 2), w.F("reallife_pet_month", "{amount} a month", "amount", w.Money(f.Premium[2]))));
                right.Add(VentBlock.Note(w.F("reallife_pet_cover_note", "Basic cover pays {basic}% of an illness's cure over the first {excess}. Full cover pays {full}%,"
                    + " and for the yearly check and the jabs too.", "basic", f.Share[1].ToString(), "excess", w.Money(f.Excess[1]), "full", f.Share[2].ToString())));
            }
            var acts = new List<UiActionModel>(3);
            if (f.Plan != 0)
            {
                acts.Add(new UiActionModel { Label = w.T("reallife_pet_btn_plan_end", "End the policy"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Close,
                    Arg = runs.Add(() => { act.TakePlan(0); return true; }) });
            }
            if (f.Plan != 1)
            {
                acts.Add(new UiActionModel { Label = w.T("reallife_pet_btn_plan_basic", "Take basic cover"), Kind = UiButtonKind.Secondary, Icon = UiIcon.ShieldCheck,
                    Disabled = f.Pets.Count == 0 || f.Guest || f.Cash < f.Premium[1], Arg = runs.Add(() => { act.TakePlan(1); return true; }) });
            }
            if (f.Plan != 2)
            {
                acts.Add(new UiActionModel { Label = w.T("reallife_pet_btn_plan_full", "Take full cover"), Kind = UiButtonKind.Primary, Icon = UiIcon.ShieldCheck, Key = UiAction.Alt,
                    Disabled = f.Pets.Count == 0 || f.Guest || f.Cash < f.Premium[2], Arg = runs.Add(() => { act.TakePlan(2); return true; }) });
            }
            right.Add(VentBlock.Buttons(acts.ToArray()));
            if (f.Claims.Count > 0)
            {
                right.Add(VentBlock.Section(w.T("reallife_pet_sec_claims", "Bills the policy answered")));
                var claims = new VentItem[Math.Min(4, f.Claims.Count)];
                for (int i = 0; i < claims.Length; i++)
                {
                    PetClaimFact c = f.Claims[i];
                    claims[i] = new VentItem
                    {
                        Icon = UiIcon.Receipt, Title = c.Name, Sub = w.F("reallife_pet_claim_sub", "Day {day}, a bill of {amount}", "day", c.Day.ToString(), "amount", w.Money(c.Bill)),
                        Amount = w.Money(c.Paid), Run = -1
                    };
                }
                right.Add(new VentBlock { Kind = VentBlockKind.Items, Items = claims });
            }
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        // ---- the city's dog show

        private static void Shows(VentModel m, PetFacts f, IPetActions act, VentWords w, VentRuns runs)
        {
            var left = new List<VentBlock>(10);
            var right = new List<VentBlock>(6);
            PetFact entered = f.ShowEntered != 0 ? f.Find(f.ShowEntered) : null;
            left.Add(VentBlock.Section(w.T("reallife_pet_show_name", "The city's dog show")));
            left.Add(VentBlock.Row(w.T("reallife_pet_row_show_next", "The next show is"), When(w, f.ShowIn)));
            left.Add(VentBlock.Row(w.T("reallife_pet_row_show_fee", "Entry fee"), w.Money(f.ShowFee)));
            left.Add(VentBlock.Row(w.T("reallife_pet_row_show_entered", "Your dog in it"), entered != null
                ? w.F("reallife_pet_show_entered_value", "{name}, {when}", "name", entered.Name, "when", When(w, f.ShowEnteredIn))
                : w.T("reallife_pet_show_nobody", "None entered"), entered != null ? UiRole.Ok : UiRole.Text));
            left.Add(VentBlock.Row(w.T("reallife_pet_row_show_rivals", "Rivals' dogs in the ring"), f.Rivals.ToString()));
            left.Add(VentBlock.Row(w.T("reallife_pet_row_trophies", "Trophies at home"), f.Trophies.ToString()));
            if (f.ShowLastPlace > 0)
            {
                left.Add(VentBlock.Row(w.T("reallife_pet_row_show_last", "Your last ring"), w.F("reallife_pet_show_place_value", "Place {n}", "n", f.ShowLastPlace.ToString())));
            }
            left.Add(VentBlock.Note(w.F("reallife_pet_show_how", "Enter a dog at the animal shelter's desk up to {days} days ahead. On the day bring it there on its lead between"
                + " {from} and {until}, walk it round the ring and stand still for the judge.", "days", PetCatalogue.ShowEnterAhead.ToString(),
                "from", f.ShowOpens ?? UiClockRules.Format(PetCatalogue.ShowFrom, 0, false), "until", f.ShowShuts ?? UiClockRules.Format(PetCatalogue.ShowHour, 0, false))));
            left.Add(VentBlock.Link(w.T("reallife_pet_way_shelter", "Show the way to the animal shelter"), runs.Add(() => { act.Guide(PetFacts.ShelterPlace); return true; })));
            right.Add(VentBlock.Section(w.T("reallife_pet_sec_dogs", "Your dogs")));
            var dogs = new List<VentItem>(4);
            for (int i = 0; i < f.Pets.Count; i++)
            {
                PetFact p = f.Pets[i];
                if (p.Species != PetSpecies.Dog)
                {
                    continue;
                }
                int why = Math.Max(0, Math.Min(ShowWhyEnglish.Length - 1, (int)p.ShowWhy));
                dogs.Add(new VentItem
                {
                    Icon = UiIcon.TennisBall, Title = p.Name,
                    Sub = w.F("reallife_pet_show_dog_sub", "Tricks {n} of 100, coat {coat} of 100", "n", p.Training.ToString(), "coat", p.Coat.ToString()),
                    Chip = p.Entered ? w.T("reallife_pet_show_chip_entered", "Entered") : w.T("reallife_pet_show_why_" + why, ShowWhyEnglish[why]),
                    ChipTone = p.Entered || why == 0 ? UiRole.Ok : UiRole.Warn,
                    Amount = p.Wins > 0 ? w.F("reallife_pet_show_wins", "{n} won", "n", p.Wins.ToString()) : string.Empty, Run = -1
                });
            }
            if (dogs.Count == 0)
            {
                right.Add(VentBlock.Note(w.T("reallife_pet_show_no_dogs", "Only a dog can be shown, and you have none.")));
            }
            else
            {
                right.Add(new VentBlock { Kind = VentBlockKind.Items, Items = dogs.ToArray() });
            }
            right.Add(VentBlock.Note(w.T("reallife_pet_show_tips", "The judge looks at the tricks a dog has learnt, its bond with you, its coat and its health. A dog groomed"
                + " on the day or the day before shows a better coat. The first three places win a prize, and the first a trophy.")));
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        // ---- the pet counter in a shop of the player's own

        private static void Business(VentModel m, VentView v, PetFacts f, IPetActions act, VentWords w, VentRuns runs)
        {
            var left = new List<VentBlock>(10);
            var right = new List<VentBlock>(8);
            left.Add(VentBlock.Section(w.T("reallife_pet_sec_counter", "Your pet counter")));
            if (f.CounterLevel <= 0)
            {
                if (f.Shops.Count == 0)
                {
                    left.Add(VentBlock.Note(w.T("reallife_pet_counter_no_shop", "A pet counter stands in a shop of your own: a gift shop, a supermarket, a greengrocer's,"
                        + " a florist's or a hairdresser's. You run none of these yet.")));
                }
                else
                {
                    int picked = 0;
                    for (int i = 0; i < f.Shops.Count; i++)
                    {
                        picked = v.Pick == ShopKey + f.Shops[i].Place ? i : picked;
                    }
                    var items = new VentItem[f.Shops.Count];
                    for (int i = 0; i < items.Length; i++)
                    {
                        string key = ShopKey + f.Shops[i].Place;
                        items[i] = new VentItem
                        {
                            Icon = UiIcon.Store, Title = f.Shops[i].Name, Sub = w.T("reallife_pet_counter_fits", "A pet counter fits here"),
                            Chip = i == picked ? w.T("reallife_pet_counter_chosen", "Chosen") : null, ChipTone = UiRole.Ok, Amount = string.Empty,
                            Run = runs.Add(() => { v.Pick = key; return true; })
                        };
                    }
                    left.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
                    string place = f.Shops[picked].Place;
                    left.Add(VentBlock.Buttons(new UiActionModel
                    {
                        Label = w.F("reallife_pet_btn_counter", "Set up the counter for {amount}", "amount", w.Money(f.LevelCost[1])), Kind = UiButtonKind.Primary,
                        Icon = UiIcon.Store, Key = UiAction.Alt, Disabled = f.Guest, Arg = runs.Add(() => { act.CounterSetUp(place); return true; })
                    }));
                }
            }
            else
            {
                string place = f.CounterPlace;
                left.Add(VentBlock.Row(w.T("reallife_pet_row_counter_shop", "The shop"), string.IsNullOrEmpty(f.CounterShop) ? w.T("reallife_pet_counter_shut", "Not yours now")
                    : f.CounterShop));
                left.Add(VentBlock.Row(w.T("reallife_pet_row_counter_level", "It sells"), LevelName(w, f.CounterLevel)));
                left.Add(VentBlock.Row(w.T("reallife_pet_row_counter_goods", "Goods and animals a day"), w.Money(f.Goods + f.Animals)));
                if (f.CounterLevel >= PetCatalogue.CounterGroomLevel)
                {
                    left.Add(VentBlock.Row(w.T("reallife_pet_row_counter_groom", "Grooming a day"), w.Money(f.Grooming)));
                }
                left.Add(VentBlock.Row(w.T("reallife_pet_row_counter_stock", "Its stock a day"), w.Money(f.Stock)));
                left.Add(VentBlock.Row(w.T("reallife_pet_row_counter_total", "Earned in all, after stock"), w.Money(f.CounterTotal)));
                var acts = new List<UiActionModel>(2);
                acts.Add(new UiActionModel { Label = w.T("reallife_pet_btn_counter_close", "Close the counter"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Close,
                    Arg = runs.Add(() => { act.CounterClose(); return true; }) });
                if (f.CounterLevel < PetCatalogue.CounterLevels)
                {
                    acts.Add(new UiActionModel
                    {
                        Label = w.F("reallife_pet_btn_counter_more", "Build it on for {amount}", "amount", w.Money(f.LevelCost[f.CounterLevel + 1])), Kind = UiButtonKind.Primary,
                        Icon = UiIcon.Hammer, Key = UiAction.Alt, Arg = runs.Add(() => { act.CounterSetUp(place); return true; })
                    });
                }
                left.Add(VentBlock.Buttons(acts.ToArray()));
            }
            right.Add(VentBlock.Section(w.T("reallife_pet_sec_trade", "How it trades")));
            if (f.CounterLevel > 0)
            {
                right.Add(VentBlock.Row(w.T("reallife_pet_row_love", "The district's love of animals"), f.Love + "%"));
                if (f.CounterLevel >= PetCatalogue.CounterGroomLevel)
                {
                    right.Add(VentBlock.Row(w.T("reallife_pet_row_grooms", "Dogs to groom by hand today"), w.F("reallife_pet_grooms_value", "{n}, {amount} each",
                        "n", f.GroomsLeft.ToString(), "amount", w.Money(f.GroomFee))));
                }
            }
            right.Add(VentBlock.Row(w.T("reallife_pet_row_rival_sellers", "Rivals selling pet goods"), f.RivalSellers.ToString(), f.RivalSellers > 0 ? UiRole.Warn : UiRole.Text));
            right.Add(VentBlock.Note(w.F("reallife_pet_counter_how", "The counter sells with the shop's own trade, so a busy shop in a district fond of animals sells most."
                + " Each rival who sells pet goods takes {cut}% of it while they are in business.", "cut", PetCatalogue.CounterRivalCut.ToString())));
            right.Add(VentBlock.Note(w.F("reallife_pet_counter_levels", "It begins with pet goods for {one}. Built on for {two} it has a grooming table: while you are in the"
                + " shop, customers bring dogs for you to groom by hand. Built on again for {three} it sells animals too.", "one", w.Money(f.LevelCost[1]),
                "two", w.Money(f.LevelCost[2]), "three", w.Money(f.LevelCost[3]))));
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }
    }
}

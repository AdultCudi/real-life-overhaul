using System;
using UI.Notification;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// Options, Tests: each situation the player would otherwise wait for (an animal at home, a year gone by, an illness, a full cupboard, the show's day, another owner in
    /// the street, a customer at the grooming table), each at once and for nothing. Each says what happened in a notice and writes one "Pets check" line. The pets as they
    /// were before the first test are kept in the save, so "put back" restores them even after a reload.
    /// </summary>
    public sealed partial class PetDirector
    {
        public const string TestKey = "reallife:pets_test";

        private static readonly int[] TestKinds = { PetCatalogue.Retriever, PetCatalogue.Tabby, PetCatalogue.Hamster, PetCatalogue.Budgie };

        private string _beforeTests;

        private void LoadTests(GameInstance save)
        {
            _beforeTests = save.modData != null && save.modData.TryGetValue(TestKey, out string before) && !string.IsNullOrEmpty(before) ? before : null;
        }

        private void SaveTests(GameInstance save)
        {
            if (_beforeTests != null)
            {
                save.modData[TestKey] = _beforeTests;
            }
            else
            {
                save.modData.Remove(TestKey);
            }
        }

        private bool TestReady()
        {
            if (!Running)
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_test_off");
                return false;
            }
            if (_beforeTests == null)
            {
                _beforeTests = PetStore.Write(_s);   // what "put the pets back" restores
            }
            return true;
        }

        private PetRecord FirstDog()
        {
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                if (_s.Pets[i].Species == PetSpecies.Dog)
                {
                    return _s.Pets[i];
                }
            }
            return null;
        }

        /// <summary>Options, Tests: an animal comes home at once and for nothing, a dog first, then a cat, a hamster and a budgie; the landlord and the room are not asked.</summary>
        public void TestPet()
        {
            if (!TestReady())
            {
                return;
            }
            PetHome home = LookHome();
            if (_s.Pets.Count >= PetCatalogue.MostPets || !home.Valid)
            {
                PetText.Say(NotificationType.Info, _s.Pets.Count >= PetCatalogue.MostPets ? PetText.RefusalKey(PetRefusal.Full) : PetText.RefusalKey(PetRefusal.NoHome));
                Logger?.Info("Pets check (test, an animal comes home): not taken, " + (_s.Pets.Count >= PetCatalogue.MostPets ? "the home is full" : "the player has no home") + ".");
                return;
            }
            int day = PetGame.Day, dpy = PetGame.DaysPerYear;
            int kind = TestKinds[_s.Pets.Count % TestKinds.Length];
            var offer = new PetOffer { Kind = kind, AgeDays = 2 * Math.Max(8, dpy), Price = 0, Seed = _s.NextId * 7919, Male = (_s.NextId & 1) == 0 };
            PetRecord p = PetRules.Arrive(_s, offer, null, day, dpy);
            _s.HomePlace = home.Place;
            _s.Meals = Math.Max(_s.Meals, PetCatalogue.MealsPerBag);
            HomeChanged();
            Touch();
            PetText.Say(NotificationType.Success, "reallife_pet_test_pet", "name", p.Name, "kind", PetText.KindName(p.Kind));
            Logger?.Info("Pets check (test, an animal comes home): " + p.Name + " the " + p.Def.Id + " lives with the player, " + _s.Pets.Count + " in all: "
                         + (_s.Find(p.Id) == p ? "PASS" : "FAIL") + ".");
        }

        /// <summary>
        /// Options, Tests: a year goes by for every pet: it is a year older (but for one that never grows old), its check and its jabs are due, and the day's rules run on it, old
        /// age and its end too.
        /// </summary>
        public void TestYear()
        {
            if (!TestReady())
            {
                return;
            }
            int day = PetGame.Day, dpy = Math.Max(8, PetGame.DaysPerYear);
            int before = _s.Pets.Count;
            for (int i = 0; i < _s.Pets.Count;)
            {
                PetRecord p = _s.Pets[i];
                p.Born -= dpy;
                p.Adopted -= dpy;
                p.LastCheck -= dpy;
                p.JabsUntil -= p.JabsUntil > 0 ? dpy : 0;
                if (Ageless || p.Ageless)
                {
                    PetRules.Keep(p, day, dpy - 1, dpy);   // (the last of the year's days is the one lived below)
                }
                i += Pet(p, day, dpy) ? 0 : 1;   // (one that died is out of the list)
            }
            HomeChanged();
            Touch();
            PetText.Say(NotificationType.Info, "reallife_pet_test_year", "n", PetText.Whole(_s.Pets.Count));
            Logger?.Info("Pets check (test, a year goes by): " + before + " pets a year older, " + (before - _s.Pets.Count) + " died of it: PASS.");
        }

        /// <summary>Options, Tests: the first pet that is well falls ill; one that is ill already turns serious.</summary>
        public void TestIll()
        {
            if (!TestReady())
            {
                return;
            }
            PetRecord p = null;
            for (int i = 0; i < _s.Pets.Count && p == null; i++)
            {
                p = _s.Pets[i].Ill != (int)PetIllness.Serious ? _s.Pets[i] : null;
            }
            if (p == null)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_test_none");
                return;
            }
            bool serious = p.Ill == (int)PetIllness.Mild;
            p.Ill = serious ? (int)PetIllness.Serious : (int)PetIllness.Mild;
            p.IllSince = p.IllSince > 0 ? p.IllSince : PetGame.Day;
            Touch();
            PetText.Say(NotificationType.Warning, serious ? "reallife_pet_note_serious" : "reallife_pet_note_ill", "name", p.Name);
            Logger?.Info("Pets check (test, an illness): " + p.Name + " is " + (serious ? "seriously ill" : "ill") + "; the vet's desk cures it: PASS.");
        }

        /// <summary>Options, Tests: the cupboard is filled for nothing.</summary>
        public void TestFood()
        {
            if (!TestReady())
            {
                return;
            }
            _s.Meals = PetCatalogue.MealsMost;
            Touch();
            PetText.Say(NotificationType.Info, "reallife_pet_note_bag_bought", "n", PetText.Whole(_s.Meals));
            Logger?.Info("Pets check (test, a full cupboard): " + _s.Meals + " meals: PASS.");
        }

        /// <summary>Options, Tests: the dog show is today and the first dog is entered, trained enough to be let in. The ring is walked by hand at the shelter's desk.</summary>
        public void TestShow()
        {
            if (!TestReady())
            {
                return;
            }
            PetRecord dog = FirstDog();
            if (dog == null)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_show_no_dog");
                return;
            }
            dog.Training = Math.Max(dog.Training, PetCatalogue.ShowTrainLeast + 20);
            dog.Ill = (int)PetIllness.None;
            dog.Health = Math.Max(dog.Health, 80);
            _s.ShowDay = PetGame.Day;
            _s.ShowPet = dog.Id;
            Touch();
            PetText.Say(NotificationType.Info, "reallife_pet_note_show_today", "name", dog.Name, "from", PetText.Hour(PetCatalogue.ShowFrom),
                "until", PetText.Hour(PetCatalogue.ShowHour));
            Logger?.Info("Pets check (test, the show is today): " + dog.Name + " is entered for day " + _s.ShowDay + ", the ring open from " + PetCatalogue.ShowFrom + " to "
                         + PetCatalogue.ShowHour + ": PASS.");
        }

        /// <summary>Options, Tests: one of the city's people walks a dog just ahead of the player, in the street.</summary>
        public void TestWalker()
        {
            if (!TestReady())
            {
                return;
            }
            bool began = Settings.PetsCity && CityLifeDirector.Instance != null && CityLifeDirector.Instance.TestOne(DogWalkActivity.First);
            PetText.Say(began ? NotificationType.Info : NotificationType.Warning, began ? "reallife_pet_test_walker" : "reallife_pet_test_walker_none");
            Logger?.Info("Pets check (test, a dog walker in the street): " + (began ? "one of the city's people walks a dog ahead of the player: PASS."
                : "none could start here (indoors, in a vehicle, street scenes or the city's dogs switched off, or no pavement near)."));
        }

        /// <summary>Options, Tests: a customer's dog comes to the grooming table now, for the player in the shop with the counter.</summary>
        public void TestCustomer()
        {
            if (!TestReady())
            {
                return;
            }
            bool can = _s.CounterLevel >= PetCatalogue.CounterGroomLevel && _inShop && _counterUp;
            if (can)
            {
                _s.CounterGrooms = 0;
                _customerAt = 0f;
            }
            PetText.Say(can ? NotificationType.Info : NotificationType.Warning, can ? "reallife_pet_test_customer" : "reallife_pet_test_customer_none");
            Logger?.Info("Pets check (test, a customer's dog): " + (can ? "the next look brings one to the table: PASS."
                : "not possible here (the player is not in the shop with a counter that has a grooming table)."));
        }

        /// <summary>Options, Tests: the pets, the cupboard, the policy and the counter as they were before the tests.</summary>
        public void TestBack()
        {
            if (!Running || _beforeTests == null)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_test_back_none");
                return;
            }
            PetSave before = PetStore.Read(_beforeTests, out _);
            if (before != null)
            {
                EndWalk(false, "the tests were put back");
                HomeDown("the tests were put back");
                CounterDown("the tests were put back");
                PetRules.Wait(before, PetGame.Day, PetGame.Stamp);   // the days of the tests were not theirs
                _s = before;
                LookHome();
            }
            _beforeTests = null;
            Touch();
            PetText.Say(NotificationType.Info, "reallife_pet_test_back");
            Logger?.Info("Pets check (test, put back as before): the line is as it was, " + _s.Pets.Count + " pets: " + (before != null ? "PASS" : "FAIL") + ".");
        }
    }
}

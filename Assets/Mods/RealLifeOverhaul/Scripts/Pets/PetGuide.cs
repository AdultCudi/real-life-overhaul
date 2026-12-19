using System.Globalization;
using BigAmbitions.Mods;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// The pets' entry in the feature list, its keys written out whole as the options checks read them. Its Guide page's numbers are facts filled from
    /// <see cref="PetCatalogue"/> when the page opens, money at today's prices.
    /// </summary>
    public static class PetGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static string Money(int atStart) => Guide.Money(Prices.At(atStart));

        public static void Register()
        {
            Features.Add("pets", "reallife_meta_title_pets")
                .Group("reallife_pet_header")
                .About("reallife_guide_pets_about").Help("reallife_guide_pets")
                .Owns(Settings.PetsId, Settings.PetsAgelessId, Settings.PetsCityId)
                .Data(PetStore.Key, PetDirector.TestKey)
                .Test("reallife_pet_test_btn_pet", "reallife_pet_test_btn_year", "reallife_pet_test_btn_ill", "reallife_pet_test_btn_food", "reallife_pet_test_btn_show",
                    "reallife_pet_test_btn_walker", "reallife_pet_test_btn_customer", "reallife_pet_test_btn_back")
                .Fact("pets_most", () => PetCatalogue.MostPets.ToString(Inv))
                .Fact("pets_walk", () => PetCatalogue.WalkMetres.ToString(Inv))
                .Fact("pets_walk_least", () => PetCatalogue.WalkLeast.ToString(Inv))
                .Fact("pets_bag_meals", () => PetCatalogue.MealsPerBag.ToString(Inv))
                .Fact("pets_bag", () => Money(PetCatalogue.BagPrice))
                .Fact("pets_bag_door", () => Money(PetCatalogue.BagPrice + PetCatalogue.BagDeliveryFee))
                .Fact("pets_toy", () => Money(PetCatalogue.ToyPrice))
                .Fact("pets_deposit_days", () => PetCatalogue.DepositDays.ToString(Inv))
                .Fact("pets_plan_basic", () => Money(PetCatalogue.PlanPremium[PetCatalogue.PlanBasic]))
                .Fact("pets_plan_full", () => Money(PetCatalogue.PlanPremium[PetCatalogue.PlanFull]))
                .Fact("pets_plan_wait", () => PetCatalogue.PlanWait.ToString(Inv))
                .Fact("pets_show_every", () => PetCatalogue.ShowEvery.ToString(Inv))
                .Fact("pets_show_ahead", () => PetCatalogue.ShowEnterAhead.ToString(Inv))
                .Fact("pets_show_from", () => PetCatalogue.ShowFrom.ToString(Inv))
                .Fact("pets_show_until", () => PetCatalogue.ShowHour.ToString(Inv))
                .Fact("pets_show_fee", () => Money(PetCatalogue.ShowFee))
                .Fact("pets_show_first", () => Money(PetCatalogue.ShowPrize[1]))
                .Fact("pets_show_train", () => PetCatalogue.ShowTrainLeast.ToString(Inv))
                .Fact("pets_counter_one", () => Money(PetCatalogue.CounterCost[1]))
                .Fact("pets_counter_two", () => Money(PetCatalogue.CounterCost[2]))
                .Fact("pets_counter_three", () => Money(PetCatalogue.CounterCost[3]))
                .Fact("pets_groom_fee", () => Money(PetCatalogue.CounterGroomFee))
                .Fact("pets_grooms", () => PetCatalogue.CounterGroomsADay.ToString(Inv))
                .Fact("pets_rival_cut", () => PetCatalogue.CounterRivalCut.ToString(Inv) + "%")
                .ResetData(() => PetDirector.Instance?.Forget());
        }
    }

    /// <summary>The pets' place on the options page.</summary>
    public static class PetOptions
    {
        public static ModOptions AddPets(this ModOptions options)
        {
            return options
                .AddHeader("reallife_pet_header")
                .AddToggle(Settings.PetsId, "reallife_pet_enabled", Settings.Pets, v => { Settings.Pets = v; })
                .AddToggle(Settings.PetsAgelessId, "reallife_pet_ageless_enabled", Settings.PetsAgeless, v => { Settings.PetsAgeless = v; })
                .AddToggle(Settings.PetsCityId, "reallife_pet_city_enabled", Settings.PetsCity, v => { Settings.PetsCity = v; })
                .AddButton("reallife_pet_test_btn_pet", () => PetDirector.Instance?.TestPet())
                .AddButton("reallife_pet_test_btn_year", () => PetDirector.Instance?.TestYear())
                .AddButton("reallife_pet_test_btn_ill", () => PetDirector.Instance?.TestIll())
                .AddButton("reallife_pet_test_btn_food", () => PetDirector.Instance?.TestFood())
                .AddButton("reallife_pet_test_btn_show", () => PetDirector.Instance?.TestShow())
                .AddButton("reallife_pet_test_btn_walker", () => PetDirector.Instance?.TestWalker())
                .AddButton("reallife_pet_test_btn_customer", () => PetDirector.Instance?.TestCustomer())
                .AddButton("reallife_pet_test_btn_back", () => PetDirector.Instance?.TestBack())
                .AddSplitter();
        }
    }
}

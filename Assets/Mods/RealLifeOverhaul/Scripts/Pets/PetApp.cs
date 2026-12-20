using System.Collections.Generic;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.GameUi;
using UI.Smartphone;
using UnityEngine;

namespace RealLifeOverhaul.Pets
{
    /// <summary>The Pets app's tables as data (GameUi.TableSpec).</summary>
    public static class PetColumns
    {
        public static readonly TableSpec Off = new TableSpec("Pets", "Off").Column("reallife_pet_col_name", 600f, TableSort.None, flexible: true);

        /// <summary>The animals: 0 name, 1 kind, 2 age, 3 mood, 4 bond.</summary>
        public static readonly TableSpec Animals = new TableSpec("Pets", "Animals")
            .Column("reallife_pet_col_name", 300f, TableSort.Text, flexible: true)
            .Column("reallife_pet_col_kind", 260f, TableSort.Text)
            .Column("reallife_pet_col_age", 200f, TableSort.Number)
            .Column("reallife_pet_col_mood", 200f, TableSort.Text)
            .Column("reallife_pet_col_bond", 260f, TableSort.Text, right: true)
            .Empty("reallife_pet_empty_pets");

        /// <summary>Care: 0 the place, 1 where it is.</summary>
        public static readonly TableSpec Places = new TableSpec("Pets", "Places")
            .Column("reallife_pet_col_place", 420f, TableSort.Text, flexible: true)
            .Column("reallife_pet_col_where", 560f, TableSort.Text, right: true);

        /// <summary>The vet: 0 name, 1 how it stands, 2 a visit today, 3 what the cover pays.</summary>
        public static readonly TableSpec Vet = new TableSpec("Pets", "Vet")
            .Column("reallife_pet_col_name", 300f, TableSort.Text, flexible: true)
            .Column("reallife_pet_col_state", 420f, TableSort.Text)
            .Column("reallife_pet_col_visit", 220f, TableSort.Money, sums: true)
            .Column("reallife_pet_col_pays", 240f, TableSort.Money, sums: true, right: true)
            .Empty("reallife_pet_empty_pets");

        /// <summary>The show: 0 the dog, 1 tricks, 2 coat, 3 whether it can enter, 4 rings won.</summary>
        public static readonly TableSpec Dogs = new TableSpec("Pets", "Dogs")
            .Column("reallife_pet_col_name", 300f, TableSort.Text, flexible: true)
            .Column("reallife_pet_col_tricks", 200f, TableSort.Number)
            .Column("reallife_pet_col_coat", 200f, TableSort.Number)
            .Column("reallife_pet_col_state", 300f, TableSort.Text)
            .Column("reallife_pet_col_wins", 200f, TableSort.Number, right: true)
            .Empty("reallife_pet_empty_dogs");

        /// <summary>The counter: 0 the shop, 1 what stands there.</summary>
        public static readonly TableSpec Shops = new TableSpec("Pets", "Shops")
            .Column("reallife_pet_col_shop", 520f, TableSort.Text, flexible: true)
            .Column("reallife_pet_col_state", 460f, TableSort.Text, right: true)
            .Empty("reallife_pet_empty_shops");
    }

    /// <summary>
    /// The Pets app in the game's frame (GameUi.AppShell), for a player with the RLO interface off: the animals, care, the vet and the cover, the dog show and the pet
    /// counter as tabs over a table, and the white box for what is picked. The same facts and the same director calls as the kit's page (Ui/Ventures/PetsLive). Nothing
    /// runs while it is closed.
    /// </summary>
    public sealed class PetApp
    {
        private const string GuideTitle = "reallife_meta_title_pets";
        private static readonly string[] TabKeys = { "reallife_pet_tab_pets", "reallife_pet_tab_care", "reallife_pet_tab_vet", "reallife_pet_tab_shows", "reallife_pet_tab_business" };
        private static readonly string[] HelperKeys = { "reallife_pet_helper_partner", "reallife_pet_helper_staff", "reallife_pet_helper_mate", "reallife_pet_helper_child" };
        private static readonly int[] HelperBits = { PetRules.HelpPartner, PetRules.HelpStaff, PetRules.HelpMate, PetRules.HelpChild };

        private readonly PetFacts _facts = new PetFacts();
        private readonly List<TableRow> _rows = new List<TableRow>(12);
        private readonly List<TableRow> _pool = new List<TableRow>(12);
        private AppShell _shell;
        private DataTable _table;
        private int _tab, _pick;
        private bool _writing;

        private static RealLifeOverhaul.Ui.PetsLive Live => RealLifeOverhaul.Ui.PetsLive.Instance;

        /// <summary>The app's panel, asleep; null if the game's parts are not as expected (each has said so in Player.log).</summary>
        public GameObject Build(FullMenu menu, Transform dormant)
        {
            using var piece = SessionWatch.Piece("pets: the app being built from the game's MyEmployees");
            _shell = AppShell.Make(menu, dormant, PetDirector.AppId);
            _table = DataTable.On(_shell, "Pets");
            if (_table == null || !_shell.SetTabCount(TabKeys.Length) || !_shell.SetColumns(PetColumns.Off))
            {
                return null;
            }
            _table.Money = amount => FinanceText.Money((float)amount);
            _table.onRowSelected.AddListener(row => UiClone.Safe(() => RowClicked(row)));
            for (int i = 0; i < TabKeys.Length; i++)
            {
                int tab = i;
                UiClone.Key(_shell.TabLabels[i], TabKeys[i]);
                UiClone.Rewire(_shell.Tabs[i], () => ShowTab(tab));
            }
            return _shell.Root;
        }

        public void Opened()
        {
            int want = PetDirector.TakeWantedTab();
            if (want >= 0)
            {
                _tab = Mathf.Clamp(want, 0, TabKeys.Length - 1);
                _pick = 0;
            }
            Refresh();
        }

        public void Closed()
        {
        }

        private void ShowTab(int tab)
        {
            _tab = tab;
            _pick = 0;
            Refresh();
        }

        private void RowClicked(TableRow row)
        {
            if (row != null && row.Pick)
            {
                _pick = row.Index;
                if (_tab == RealLifeOverhaul.Ui.PetPages.TabCare)
                {
                    Live.Guide(row.Index);   // a place's row marks the way to it
                }
            }
            Refresh();
        }

        private TableRow Row(string id)
        {
            TableRow row;
            if (_pool.Count > 0)
            {
                row = _pool[_pool.Count - 1];
                _pool.RemoveAt(_pool.Count - 1);
            }
            else
            {
                row = new TableRow();
            }
            row.Reset(id);
            row.Pick = true;
            row.Index = _rows.Count;
            _rows.Add(row);
            return row;
        }

        private static string T(string key) => PetText.T(key);

        private static string Money(long today) => FinanceText.Money(today);

        private void Refresh()
        {
            if (_shell == null || _table == null || _writing)
            {
                return;
            }
            _writing = true;
            try
            {
                for (int i = 0; i < _rows.Count; i++)
                {
                    _pool.Add(_rows[i]);
                }
                _rows.Clear();
                _shell.ShowTab(_tab);
                InfoBox box = _shell.Box;
                box.Clear();
                PetDirector d = PetDirector.Instance;
                bool ready = d != null && d.Facts(_facts);
                TableSpec spec = PetColumns.Off;
                UiClone.Words(_shell.Header, PetText.Fill("reallife_pet_app_head", "n", PetText.Whole(ready ? _facts.Pets.Count : 0),
                    "meals", PetText.Whole(ready ? _facts.Meals : 0)));
                if (!ready)
                {
                    box.Title(T("reallife_pet_off_title"));
                    box.Note(T("reallife_pet_off_body"));
                }
                else
                {
                    switch (_tab)
                    {
                        case RealLifeOverhaul.Ui.PetPages.TabCare: spec = Care(box); break;
                        case RealLifeOverhaul.Ui.PetPages.TabVet: spec = Vet(box); break;
                        case RealLifeOverhaul.Ui.PetPages.TabShows: spec = Shows(box); break;
                        case RealLifeOverhaul.Ui.PetPages.TabBusiness: spec = Business(box); break;
                        default: spec = Animals(box); break;
                    }
                    Meta.Guide.Point(box, GuideTitle);
                }
                box.Done();
                _table.Show(spec, _rows, null);
            }
            finally
            {
                _writing = false;
            }
        }

        private static CellTone Tone(int tier) => tier >= 2 ? TableRow.Plain : TableRow.Yellow;

        private static string Room(PetFacts f) => PetText.Fill("reallife_pet_room_value", "used", PetText.Whole(f.Used), "room", PetText.Whole(f.Capacity));

        // ---- the animals

        private TableSpec Animals(InfoBox box)
        {
            PetFacts f = _facts;
            for (int i = 0; i < f.Pets.Count; i++)
            {
                PetFact p = f.Pets[i];
                TableRow row = Row("p" + p.Id);
                row.Set(0, p.Name);
                row.Set(1, PetText.KindName(p.Kind));
                row.Set(2, PetText.Age(p.AgeDays, f.DaysPerYear), p.AgeDays);
                row.Set(3, p.Ill != 0 ? PetText.IllName(p.Ill) : PetText.MoodName(p.MoodTier), p.Ill != 0 ? TableRow.Yellow : Tone(p.MoodTier));
                row.Set(4, PetText.BondName(p.BondLevel));
            }
            if (f.Guest)
            {
                box.Line(T("reallife_pet_guest"), CellTone.Yellow);
            }
            if (f.Pets.Count == 0)
            {
                box.Title(T("reallife_pet_sec_keeping"));
                box.Note(T("reallife_pet_none"));
                box.Note(T("reallife_pet_keeping"));
                box.Note(T("reallife_pet_keeping_cost"));
                Transform ways = box.ButtonRow();
                InfoBox.Button(ways, InfoBox.Positive, "reallife_pet_way_shelter", () => { Live.Guide(PetFacts.ShelterPlace); Refresh(); });
                InfoBox.Button(ways, InfoBox.Additional, "reallife_pet_way_shop", () => { Live.Guide(PetFacts.ShopPlace); Refresh(); });
                Memories(box);
                return PetColumns.Animals;
            }
            PetFact one = f.Pets[Mathf.Clamp(_pick, 0, f.Pets.Count - 1)];
            int id = one.Id;
            box.Title(one.Name);
            box.RowWords(T("reallife_pet_row_kind"), PetText.KindName(one.Kind));
            box.RowWords(T("reallife_pet_row_sex_age"), PetText.Fill("reallife_pet_desk_animal", "sex", T(one.Male ? "reallife_pet_sex_male" : "reallife_pet_sex_female"),
                "age", PetText.Age(one.AgeDays, f.DaysPerYear)));
            box.RowWords(T("reallife_pet_row_nature"), one.TraitA == one.TraitB ? PetText.TraitName(one.TraitA)
                : PetText.Fill("reallife_pet_traits", "a", PetText.TraitName(one.TraitA), "b", PetText.TraitName(one.TraitB)));
            box.RowWords(T("reallife_pet_row_mood"), PetText.MoodName(one.MoodTier), Tone(one.MoodTier));
            box.RowWords(T("reallife_pet_row_bond"), PetText.BondName(one.BondLevel));
            box.RowWords(T("reallife_pet_row_carer"), T("reallife_pet_carer_" + Mathf.Clamp(one.Carer, 0, 4)));
            box.MeterWords(T("reallife_pet_meter_food"), one.Food / 100f, PetText.Whole(one.Food), one.Food < 30 ? CellTone.Yellow : CellTone.Plain);
            box.MeterWords(T("reallife_pet_meter_fun"), one.Fun / 100f, PetText.Whole(one.Fun), one.Fun < 30 ? CellTone.Yellow : CellTone.Plain);
            box.MeterWords(T("reallife_pet_meter_coat"), one.Coat / 100f, PetText.Whole(one.Coat), one.Coat < 30 ? CellTone.Yellow : CellTone.Plain);
            box.MeterWords(T("reallife_pet_meter_clean"), (100 - one.Mess) / 100f, PetText.Whole(100 - one.Mess), one.Mess > 70 ? CellTone.Yellow : CellTone.Plain);
            box.MeterWords(T("reallife_pet_meter_health"), one.Health / 100f, PetText.Whole(one.Health), one.Health < 50 ? CellTone.Yellow : CellTone.Plain);
            if (one.Trainable)
            {
                box.RowWords(T("reallife_pet_row_training"), PetText.Fill("reallife_pet_of_hundred", "n", PetText.Whole(one.Training)));
            }
            if (one.Walkable)
            {
                box.RowWords(T("reallife_pet_row_walks"), PetText.Fill("reallife_pet_walks_value", "n", PetText.Whole(one.Walks), "m", PetText.Whole(one.Metres)));
            }
            if (one.Ill != 0)
            {
                box.Line(T("reallife_pet_state_ill"), CellTone.Yellow);
            }
            else if (one.OnWalk)
            {
                box.Note(T("reallife_pet_state_walk"));
            }
            else if (one.Stage == 2 && !one.Ageless && !f.AllAgeless)
            {
                box.Note(T("reallife_pet_state_old"));
            }
            box.RowWords(T("reallife_pet_row_room"), Room(f));
            if (f.AllAgeless)
            {
                box.Note(T("reallife_pet_ageless_enabled"));   // the option goes before the animal's own switch, which keeps its setting
            }
            else
            {
                box.Switch("reallife_pet_switch_ageless", one.Ageless, on => { Live.Ageless(id, on); Refresh(); });
            }
            Transform buttons = box.ButtonRow();
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_pet_btn_rename", () => { Live.Rename(id); Refresh(); });
            InfoBox.Button(buttons, InfoBox.Negative, "reallife_pet_btn_rehome", () => { Live.Rehome(id); Refresh(); });
            Memories(box);
            return PetColumns.Animals;
        }

        private void Memories(InfoBox box)
        {
            PetFacts f = _facts;
            if (f.Memories.Count == 0)
            {
                return;
            }
            box.SectionWords(T("reallife_pet_sec_memory"));
            for (int i = 0; i < f.Memories.Count; i++)
            {
                PetMemoryFact g = f.Memories[i];
                box.RowWords(PetText.Fill("reallife_pet_memory_row", "name", g.Name, "kind", PetText.KindName(g.Kind), "age", PetText.Age(g.AgeDays, f.DaysPerYear)),
                    T("reallife_pet_cause_" + Mathf.Clamp(g.Cause, 0, 2)));
            }
            box.EndSection();
        }

        // ---- care

        private TableSpec Care(InfoBox box)
        {
            PetFacts f = _facts;
            for (int i = 0; i < PetFacts.PlaceCount; i++)
            {
                TableRow row = Row("w" + i);
                row.Set(0, T(PetPlace.KeyOf(i)));
                row.Set(1, f.Places[i] ?? T("reallife_pet_place_none"), f.Places[i] != null ? TableRow.Plain : TableRow.Yellow);
            }
            box.Title(T("reallife_pet_sec_cupboard"));
            box.RowWords(T("reallife_pet_row_meals"), PetText.Whole(f.Meals), f.Meals <= 3 && f.Pets.Count > 0 ? CellTone.Yellow : CellTone.Plain);
            if (f.Due > 0)
            {
                box.RowWords(T("reallife_pet_row_due"), PetText.Fill("reallife_pet_due_value", "n", PetText.Whole(f.Due)));
            }
            box.RowWords(T("reallife_pet_row_bag"), Money(f.BagPrice));
            box.Note(PetText.Fill("reallife_pet_cupboard_note", "n", PetText.Whole(f.MealsPerBag)));
            if (f.CanOrder && f.Cash >= f.BagPrice)
            {
                InfoBox.Button(box.ButtonRow(), InfoBox.Positive, "reallife_pet_btn_bag_plain", () => { Live.OrderBag(); Refresh(); });
            }
            box.SectionWords(T("reallife_pet_sec_house"));
            if (!f.HasHome)
            {
                box.Line(T(f.Boarded ? "reallife_pet_note_boarded" : "reallife_pet_no_home"), CellTone.Yellow);
            }
            else
            {
                box.RowWords(T("reallife_bld_row_address"), f.Home);
                box.RowWords(T("reallife_pet_row_room"), Room(f));
                box.RowWords(T("reallife_pet_row_landlord"), T(f.Owned ? "reallife_pet_landlord_own" : "reallife_pet_landlord_" + Mathf.Clamp(f.Landlord, 0, 2)),
                    !f.Owned && f.Landlord != 0 ? CellTone.Yellow : CellTone.Plain);
                if (f.Deposit > 0)
                {
                    box.RowWords(T("reallife_pet_row_deposit"), Money(f.Deposit));
                }
            }
            box.EndSection();
            box.SectionWords(T("reallife_pet_sec_helpers"));
            for (int i = 0; i < HelperBits.Length; i++)
            {
                int bit = HelperBits[i];
                box.Switch(HelperKeys[i], (f.Helpers & bit) != 0, on => { Live.Helper(bit, on); Refresh(); });
            }
            box.Note(T("reallife_pet_helpers_note"));
            box.EndSection();
            box.Note(T("reallife_pet_places_note"));
            return PetColumns.Places;
        }

        // ---- the vet and the cover

        private TableSpec Vet(InfoBox box)
        {
            PetFacts f = _facts;
            for (int i = 0; i < f.Pets.Count; i++)
            {
                PetFact p = f.Pets[i];
                TableRow row = Row("v" + p.Id);
                row.Pick = false;
                row.Set(0, p.Name);
                row.Set(1, p.Ill != 0 ? PetText.Fill("reallife_pet_vet_ill", "ill", PetText.IllName(p.Ill)) : p.CheckIn <= 0 ? T("reallife_pet_vet_due")
                    : PetText.Fill("reallife_pet_vet_due_in", "when", PetText.When(p.CheckIn)), p.Ill != 0 || p.CheckIn <= 0 ? TableRow.Yellow : TableRow.Plain);
                row.Set(2, Money(p.Bill), p.Bill);
                row.Set(3, Money(p.Pays), p.Pays, p.Pays > 0 ? TableRow.Green : TableRow.Plain);
            }
            box.Title(T("reallife_pet_sec_cover"));
            box.RowWords(T("reallife_pet_row_plan"), PetText.PlanName(f.Plan), f.Plan != 0 ? CellTone.Green : CellTone.Plain);
            if (f.Plan != 0)
            {
                int plan = Mathf.Clamp(f.Plan, 1, 2);
                box.RowWords(T("reallife_pet_row_premium"), Money(f.Premium[plan]));
                box.RowWords(T("reallife_pet_row_next_premium"), PetText.When(f.PlanDueIn), f.PlanMissed > 0 ? CellTone.Yellow : CellTone.Plain);
                box.RowWords(T("reallife_pet_row_paid_year"), Money(f.PlanPaid));
                box.RowWords(T("reallife_pet_row_cap"), Money(f.Cap[plan]));
                if (f.PlanWaitLeft > 0)
                {
                    box.Line(PetText.Fill("reallife_pet_cover_wait", "when", PetText.When(f.PlanWaitLeft)), CellTone.Yellow);
                }
            }
            else
            {
                box.RowWords(PetText.PlanName(1), PetText.Fill("reallife_pet_month", "amount", Money(f.Premium[1])));
                box.RowWords(PetText.PlanName(2), PetText.Fill("reallife_pet_month", "amount", Money(f.Premium[2])));
                box.Note(PetText.Fill("reallife_pet_cover_note", "basic", PetText.Whole(f.Share[1]), "excess", Money(f.Excess[1]), "full", PetText.Whole(f.Share[2])));
            }
            box.Note(T("reallife_pet_vet_note"));
            bool may = f.Pets.Count > 0 && !f.Guest;
            Transform buttons = box.ButtonRow();
            if (f.Plan != 2 && may)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_pet_btn_plan_full", () => { Live.TakePlan(2); Refresh(); });
            }
            if (f.Plan != 0)
            {
                InfoBox.Button(buttons, InfoBox.Negative, "reallife_pet_btn_plan_end", () => { Live.TakePlan(0); Refresh(); });
            }
            if (f.Plan != 1 && may)
            {
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_pet_btn_plan_basic", () => { Live.TakePlan(1); Refresh(); });
            }
            else
            {
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_pet_way_vet", () => { Live.Guide(PetFacts.VetPlace); Refresh(); });
            }
            if (f.Claims.Count > 0)
            {
                box.SectionWords(T("reallife_pet_sec_claims"));
                for (int i = 0; i < f.Claims.Count && i < 4; i++)
                {
                    PetClaimFact c = f.Claims[i];
                    box.RowWords(PetText.Fill("reallife_pet_claim_row", "name", c.Name, "day", PetText.Whole(c.Day), "amount", Money(c.Bill)), Money(c.Paid));
                }
                box.EndSection();
            }
            return PetColumns.Vet;
        }

        // ---- the dog show

        private TableSpec Shows(InfoBox box)
        {
            PetFacts f = _facts;
            for (int i = 0; i < f.Pets.Count; i++)
            {
                PetFact p = f.Pets[i];
                if (p.Species != PetSpecies.Dog)
                {
                    continue;
                }
                TableRow row = Row("d" + p.Id);
                row.Pick = false;
                row.Set(0, p.Name);
                row.Set(1, PetText.Whole(p.Training), p.Training);
                row.Set(2, PetText.Whole(p.Coat), p.Coat);
                row.Set(3, T(p.Entered ? "reallife_pet_show_chip_entered" : "reallife_pet_show_why_" + Mathf.Clamp((int)p.ShowWhy, 0, 4)),
                    p.Entered || p.ShowWhy == PetRefusalShow.None ? TableRow.Green : TableRow.Yellow);
                row.Set(4, PetText.Whole(p.Wins), p.Wins);
            }
            PetFact entered = f.ShowEntered != 0 ? f.Find(f.ShowEntered) : null;
            box.Title(T("reallife_pet_show_name"));
            box.RowWords(T("reallife_pet_row_show_next"), PetText.When(f.ShowIn));
            box.RowWords(T("reallife_pet_row_show_fee"), Money(f.ShowFee));
            box.RowWords(T("reallife_pet_row_show_entered"), entered != null
                ? PetText.Fill("reallife_pet_show_entered_value", "name", entered.Name, "when", PetText.When(f.ShowEnteredIn)) : T("reallife_pet_show_nobody"),
                entered != null ? CellTone.Green : CellTone.Plain);
            box.RowWords(T("reallife_pet_row_show_rivals"), PetText.Whole(f.Rivals));
            box.RowWords(T("reallife_pet_row_trophies"), PetText.Whole(f.Trophies));
            if (f.ShowLastPlace > 0)
            {
                box.RowWords(T("reallife_pet_row_show_last"), PetText.Fill("reallife_pet_show_place_value", "n", PetText.Whole(f.ShowLastPlace)));
            }
            box.Note(PetText.Fill("reallife_pet_show_how", "days", PetText.Whole(PetCatalogue.ShowEnterAhead), "from", PetText.Hour(PetCatalogue.ShowFrom),
                "until", PetText.Hour(PetCatalogue.ShowHour)));
            box.Note(T("reallife_pet_show_tips"));
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_pet_way_shelter", () => { Live.Guide(PetFacts.ShelterPlace); Refresh(); });
            return PetColumns.Dogs;
        }

        // ---- the pet counter

        private TableSpec Business(InfoBox box)
        {
            PetFacts f = _facts;
            int picked = Mathf.Clamp(_pick, 0, Mathf.Max(0, f.Shops.Count - 1));
            for (int i = 0; i < f.Shops.Count; i++)
            {
                TableRow row = Row("s" + i);
                bool here = f.CounterLevel > 0 && f.Shops[i].Place == f.CounterPlace;
                row.Set(0, f.Shops[i].Name);
                row.Set(1, here ? Level(f.CounterLevel) : f.CounterLevel > 0 ? string.Empty : T(i == picked ? "reallife_pet_counter_chosen" : "reallife_pet_counter_fits"),
                    here ? TableRow.Green : TableRow.Plain);
            }
            box.Title(T("reallife_pet_sec_counter"));
            if (f.CounterLevel <= 0)
            {
                if (f.Shops.Count == 0)
                {
                    box.Note(T("reallife_pet_counter_no_shop"));
                }
                else
                {
                    string place = f.Shops[picked].Place;
                    box.RowWords(T("reallife_pet_row_counter_shop"), f.Shops[picked].Name);
                    box.RowWords(T("reallife_pet_row_counter_cost"), Money(f.LevelCost[1]));
                    if (!f.Guest)
                    {
                        InfoBox.Button(box.ButtonRow(), InfoBox.Positive, "reallife_pet_btn_counter_plain", () => { Live.CounterSetUp(place); Refresh(); });
                    }
                }
            }
            else
            {
                string place = f.CounterPlace;
                box.RowWords(T("reallife_pet_row_counter_shop"), string.IsNullOrEmpty(f.CounterShop) ? T("reallife_pet_counter_shut") : f.CounterShop);
                box.RowWords(T("reallife_pet_row_counter_level"), Level(f.CounterLevel));
                box.RowWords(T("reallife_pet_row_counter_goods"), Money(f.Goods + f.Animals));
                if (f.CounterLevel >= PetCatalogue.CounterGroomLevel)
                {
                    box.RowWords(T("reallife_pet_row_counter_groom"), Money(f.Grooming));
                    box.RowWords(T("reallife_pet_row_grooms"), PetText.Fill("reallife_pet_grooms_value", "n", PetText.Whole(f.GroomsLeft), "amount", Money(f.GroomFee)));
                }
                box.RowWords(T("reallife_pet_row_counter_stock"), Money(f.Stock));
                box.RowWords(T("reallife_pet_row_counter_total"), Money(f.CounterTotal));
                box.RowWords(T("reallife_pet_row_love"), f.Love + "%");
                bool more = f.CounterLevel < PetCatalogue.CounterLevels;
                if (more)
                {
                    box.RowWords(T("reallife_pet_row_counter_more"), Money(f.LevelCost[f.CounterLevel + 1]));
                }
                Transform buttons = box.ButtonRow();
                if (more)
                {
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_pet_btn_counter_more_plain", () => { Live.CounterSetUp(place); Refresh(); });
                }
                InfoBox.Button(buttons, InfoBox.Negative, "reallife_pet_btn_counter_close", () => { Live.CounterClose(); Refresh(); });
            }
            box.RowWords(T("reallife_pet_row_rival_sellers"), PetText.Whole(f.RivalSellers), f.RivalSellers > 0 ? CellTone.Yellow : CellTone.Plain);
            box.Note(PetText.Fill("reallife_pet_counter_how", "cut", PetText.Whole(PetCatalogue.CounterRivalCut)));
            box.Note(PetText.Fill("reallife_pet_counter_levels", "one", Money(f.LevelCost[1]), "two", Money(f.LevelCost[2]), "three", Money(f.LevelCost[3])));
            return PetColumns.Shops;
        }

        private static string Level(int level) => T("reallife_pet_counter_level_" + Mathf.Clamp(level, 0, 3));
    }
}

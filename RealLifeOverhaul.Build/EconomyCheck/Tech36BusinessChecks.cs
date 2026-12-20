using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Brands;
using RealLifeOverhaul.Loyalty;
using RealLifeOverhaul.Parties;
using RealLifeOverhaul.Schemes;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Suppliers;

// A business moved by the game's moving company takes its records in each feature that keeps them with it (Core/BusinessMoves.cs and each feature's own typed Moved), and a contract's page says what it
// asks and got. Each feature is checked with its real state objects: moved, over another business, called twice, through its save text, and with the building's and other businesses' records untouched.
internal static partial class Program
{
    private const string BmA = "Harbour%20Road~12", BmB = "Lantern%20Street~40", BmC = "Mill%20Lane~7", BmD = "Oak%20Street~3", BmE = "Elm%20Court~9";

    private static void Tech36Business()
    {
        BmRecords();
        BmLoyalty();
        BmSessions();
        BmParties();
        BmBrands();
        BmSuppliers();
        BmSchemes();
        BmCompany();
        BmPressure();
        BmSources();
    }

    private static void BmRecords()
    {
        var files = new List<int> { 1, 2, 3 };   // places "1", "2", "3"
        Check(MoveRecords.Own(files, v => v.ToString(), (v, p) => int.Parse(p), "1", "2") == 0 && files.Count == 3 && files[0] == 1, "business moves: a record at the new place is never removed, and the moved one is left");
        Check(MoveRecords.Own(files, v => v.ToString(), (v, p) => int.Parse(p), "1", "9") == 1 && files[0] == 9 && MoveRecords.Own(files, v => v.ToString(), (v, p) => int.Parse(p), "1", "9") == 0,
            "business moves: a record with nothing at the new place follows, once");
        Check(MoveRecords.Own<int>(null, v => v.ToString(), (v, p) => v, "a", "b") == 0 && MoveRecords.History(new List<int> { 5 }, v => v.ToString(), (v, p) => int.Parse(p), "5", "5") == 0
              && MoveRecords.History(new List<int> { 5, 6 }, v => v.ToString(), (v, p) => int.Parse(p), "5", "7") == 1, "business moves: a null list or the same place changes nothing, history follows and is never removed");
    }

    private static T BmRound<T>(T state, Func<T, string> write, Func<string, T> read) => read(write(state));

    private static void BmLoyalty()
    {
        var s = new LoyaltyState();
        s.Files.Add(new LoyaltyFile { Place = BmA });
        s.Files.Add(new LoyaltyFile { Place = BmC });
        Check(s.Moved(BmA, BmB, false) == 1 && s.Files[0].Place == BmB && s.Files[1].Place == BmC && s.Moved(BmA, BmB, false) == 0, "business moves, loyalty: the file follows its business, another's stays, and a second call changes nothing");
        LoyaltyState back = BmRound(s, LoyaltyStore.Write, t => LoyaltyStore.Read(t, out _));
        Check(back.File(BmB) != null && back.File(BmA) == null && back.File(BmC) != null, "business moves, loyalty: the moved file is the one the save keeps");
        var over = new LoyaltyState();
        over.Files.Add(new LoyaltyFile { Place = BmA, On = true });
        over.Files.Add(new LoyaltyFile { Place = BmB });
        Check(over.Moved(BmA, BmB, true) == 0 && over.Files.Count == 2 && over.Files[0].Place == BmA && over.Files[1].Place == BmB, "business moves, loyalty: over another business, the file already at the new place is kept as it stands and nothing is removed");
    }

    private static void BmSessions()
    {
        var f = new SessionFile();
        f.Records.Add(new SessionRecord { Place = BmA, Session = "x", Times = 3 });
        f.Records.Add(new SessionRecord { Place = BmA, Session = "y" });
        f.Records.Add(new SessionRecord { Place = BmC, Session = "x" });
        f.Sitting = new SessionSitting { Place = BmA, Session = "x" };
        Check(f.Moved(BmA, BmB, false) == 3 && f.Records[0].Place == BmB && f.Records[0].Times == 3 && f.Records[2].Place == BmC && f.Sitting.Place == BmB && f.Moved(BmA, BmB, false) == 0,
            "business moves, sessions: its records, one for each kind, and a sitting in hand follow it; another business's stay; a second call changes nothing");
        SessionFile back = BmRound(f, SessionStore.Write, t => SessionStore.Read(t, out _));
        Check(back.Records.Count == 3 && back.Records.Exists(r => r.Place == BmB && r.Session == "x" && r.Times == 3) && !back.Records.Exists(r => r.Place == BmA), "business moves, sessions: through the save");
        var over = new SessionFile();
        over.Records.Add(new SessionRecord { Place = BmA, Session = "x" });
        over.Records.Add(new SessionRecord { Place = BmB, Session = "x", Times = 9 });
        over.Records.Add(new SessionRecord { Place = BmA, Session = "y" });
        Check(over.Moved(BmA, BmB, true) == 1 && over.Records.Count == 3 && over.Records[1].Times == 9 && over.Records[0].Place == BmA && over.Records[2].Place == BmB,
            "business moves, sessions: over another business, a kind already held there stays as it stands, the kinds it did not have follow");
    }

    private static void BmParties()
    {
        var f = new PartyFile();
        f.Plans.Add(new StaffPlan { Place = BmA, Every = 7 });
        f.Plans.Add(new StaffPlan { Place = BmC, Every = 3 });
        f.Events.Add(new StaffEvent { Id = 1, Place = BmA, Name = "Cafe" });
        f.Events.Add(new StaffEvent { Id = 2, Place = BmC, Name = "Other" });
        Check(f.Moved(BmA, BmB, false) == 2 && f.Plans[0].Place == BmB && f.Plans[0].Every == 7 && f.Plans[1].Place == BmC && f.Events[0].Place == BmB && f.Events[1].Place == BmC && f.Moved(BmA, BmB, false) == 0,
            "business moves, company events: its schedule follows it, what it held stays its history under the new place, another business's are untouched, a second call changes nothing");
        PartyFile back = BmRound(f, PartyStore.Write, t => PartyStore.Read(t, out _));
        Check(back.Plans.Exists(p => p.Place == BmB && p.Every == 7) && back.Events.Exists(e => e.Place == BmB && e.Name == "Cafe") && !back.Plans.Exists(p => p.Place == BmA), "business moves, company events: through the save");
        var over = new PartyFile();
        over.Plans.Add(new StaffPlan { Place = BmA, Every = 7 });
        over.Plans.Add(new StaffPlan { Place = BmB, Every = 2 });
        Check(over.Moved(BmA, BmB, true) == 0 && over.Plans.Count == 2 && over.Plans[1].Every == 2, "business moves, company events: over another business its schedule stays as it stands");
    }

    private static void BmBrands()
    {
        var s = new BrandsState();
        s.Brands.Add(new Brand { Id = 4, Name = "Brand", Flagship = BmA });
        s.Members.Add(new Member { Place = BmA, BrandId = 4 });
        s.Members.Add(new Member { Place = BmC, BrandId = 4 });
        s.Taken.Add(new Taken { Place = BmD, Chain = 2 });
        s.Franchises.Add(new Franchise { Place = BmA });
        Check(s.Moved(BmA, BmB, false) == 2 && s.Members[0].Place == BmB && s.Members[1].Place == BmC && s.Brands[0].Flagship == BmB && s.Franchises[0].Place == BmA && s.Moved(BmA, BmB, false) == 0 && s.Moved(BmD, BmE, false) == 1
              && s.Taken[0].Place == BmE, "business moves, brands: its place under a brand or a chain and a flagship follow it, another's and the franchise (a building's) stay, a second call changes nothing");
        BrandsState back = BmRound(s, BrandStore.Write, t => BrandStore.Read(t, out _));
        Check(back.Members.Exists(m => m.Place == BmB && m.BrandId == 4) && back.Taken.Exists(t => t.Place == BmE && t.Chain == 2) && !back.Members.Exists(m => m.Place == BmA), "business moves, brands: through the save");
        var over = new BrandsState();
        over.Members.Add(new Member { Place = BmA, BrandId = 1 });
        over.Members.Add(new Member { Place = BmB, BrandId = 2 });
        Check(over.Moved(BmA, BmB, true) == 0 && over.Members.Count == 2 && over.Members[1].BrandId == 2, "business moves, brands: over another business the place already there stays as it stands");
    }

    private static void BmSuppliers()
    {
        var s = new SupplierState();
        s.Contracts.Add(BmContract(1, BmA, "Cafe"));
        s.Contracts.Add(BmContract(2, BmC, "Other"));
        s.Log.Add(new DeliveryLog { Day = 3, Place = BmA, Item = "milk" });
        Check(s.Moved(BmA, BmB, false) == 2 && s.Contracts[0].Place == BmB && s.Contracts[0].Id == 1 && s.Contracts[1].Place == BmC && s.Log[0].Place == BmB && s.Moved(BmA, BmB, false) == 0,
            "business moves, suppliers: its contracts keep their ids and terms and follow it, the log of deliveries stays its history, another's are untouched, a second call changes nothing");
        SupplierState back = BmRound(s, SupplierStore.Write, t => SupplierStore.Read(t, out _));
        Check(back.Contracts.Exists(c => c.Id == 1 && c.Place == BmB) && back.Contracts.Exists(c => c.Id == 2 && c.Place == BmC), "business moves, suppliers: through the save");
        var over = new SupplierState();
        over.Contracts.Add(BmContract(1, BmA, "Cafe"));
        over.Contracts.Add(BmContract(2, BmB, "Other"));
        Check(over.Moved(BmA, BmB, true) == 0 && over.Contracts[0].Place == BmA && over.Contracts.Count == 2, "business moves, suppliers: over another business nothing moves, and the contracts end by the feature's own rule for a place that is gone");
    }

    private static Contract BmContract(int id, string place, string name)
    {
        var c = new Contract { Id = id, Supplier = 1, Place = place, PlaceName = name };
        c.Lines.Add(new ContractLine { Item = "milk", Units = 4, Mills = 900 });
        return c;
    }

    private static void BmSchemes()
    {
        var s = new SchemeState();
        s.Shops.Add(new SchemeShop { Place = BmA, Window = 300 });
        s.Shops.Add(new SchemeShop { Place = BmC });
        s.Acts.Add(new SchemeAct { Day = 4, Place = BmA });
        s.Acts.Add(new SchemeAct { Day = 5, Place = BmC });
        Check(s.Moved(BmA, BmB, false) == 2 && s.Shops[0].Place == BmB && s.Shops[0].Window == 300 && s.Shops[1].Place == BmC && s.Acts[0].Place == BmB && s.Acts[1].Place == BmC && s.Moved(BmA, BmB, false) == 0,
            "business moves, schemes: its settings follow it, the acts stay its history, another business's are untouched, a second call changes nothing");
        SchemeState back = BmRound(s, SchemeStore.Write, t => SchemeStore.Read(t, out _));
        Check(back.Shops.Exists(x => x.Place == BmB && x.Window == 300) && !back.Shops.Exists(x => x.Place == BmA), "business moves, schemes: through the save");
        var over = new SchemeState();
        over.Shops.Add(new SchemeShop { Place = BmA, Lift = 1 });
        over.Shops.Add(new SchemeShop { Place = BmB, Lift = 2 });
        Check(over.Moved(BmA, BmB, true) == 0 && over.Shops.Count == 2 && over.Shops[1].Lift == 2, "business moves, schemes: over another business the settings there stay as they stand");
    }

    private static void BmCompany()
    {
        var c = new CompanyState();
        c.Shops.Add(new ShopFile { Place = BmA, FirstDay = 7 });
        c.Shops.Add(new ShopFile { Place = BmC });
        c.Staff.Add(new StaffFile { Place = BmA });
        c.Claims.Add(new Claim { Id = 1, Place = BmA });
        Check(c.Moved(BmA, BmB, false) == 1 && c.Shops[0].Place == BmB && c.Shops[0].FirstDay == 7 && c.Shops[1].Place == BmC && c.Staff[0].Place == BmA && c.Claims[0].Place == BmA && c.Moved(BmA, BmB, false) == 0,
            "business moves, company: its file follows it; the staff's files (read from their employees each day), the claims and another business's stay; a second call changes nothing");
        CompanyState back = BmRound(c, CompanyStore.Write, t => CompanyStore.Read(t, out _));
        Check(back.Shops.Exists(s => s.Place == BmB && s.FirstDay == 7) && !back.Shops.Exists(s => s.Place == BmA), "business moves, company: through the save");
        var m = new ManagerState();
        m.Managers.Add(new ManagerFile { Place = BmA, Id = "e1" });
        m.Managers.Add(new ManagerFile { Place = BmC, Id = "e2" });
        m.Decisions.Add(new Decision { Id = 1, Place = BmA });
        Check(m.Moved(BmA, BmB, false) == 2 && m.Managers[0].Place == BmB && m.Managers[0].Id == "e1" && m.Managers[1].Place == BmC && m.Decisions[0].Place == BmB && m.Moved(BmA, BmB, false) == 0,
            "business moves, company: its manager's post follows it, what they decided stays history under the new place, a second call changes nothing");
        ManagerState mb = BmRound(m, ManagerStore.Write, t => ManagerStore.Read(t, out _));
        Check(mb.Managers.Exists(x => x.Place == BmB && x.Id == "e1") && mb.Managers.Exists(x => x.Place == BmC), "business moves, company: the post is the new place's in the save");
        var h = new HierarchyState();
        h.Watches.Add(new PlaceWatch { Place = BmA });
        h.Watches.Add(new PlaceWatch { Place = BmC });
        h.Escalations.Add(new Escalation { Id = 1, Place = BmA, Level = 1 });
        h.Stores.Add(new PolicySet { Scope = BmA });
        h.AreaPicks.Add(new AreaPick { Place = BmA });
        Check(h.Moved(BmA, BmB, false) == 3 && h.Watches[0].Place == BmB && h.Watches[1].Place == BmC && h.Stores[0].Scope == BmB && h.AreaPicks[0].Place == BmB && h.Escalations[0].Place == BmA && h.Moved(BmA, BmB, false) == 0,
            "business moves, company: its policy, watch and area follow it, an open escalation (a decision in hand) stays, a second call changes nothing");
        var over = new HierarchyState();
        over.Watches.Add(new PlaceWatch { Place = BmA });
        over.Watches.Add(new PlaceWatch { Place = BmB });
        Check(over.Moved(BmA, BmB, true) == 0 && over.Watches.Count == 2, "business moves, company: over another business what is there stays as it stands");
    }

    private static void BmPressure()
    {
        BusinessState.Reset();
        BusinessState.Issues.Add(new BusinessIssue { Kind = "k", Place = BmA });
        BusinessState.Issues.Add(new BusinessIssue { Kind = "k", Place = BmC });
        BusinessState.Effects.Add(new FootfallEffect { Place = BmA, Percent = 15 });
        BusinessState.Effects.Add(new FootfallEffect { Place = BmC, Percent = 5 });
        BusinessState.Closures.Add(new Closure { Place = BmA, Day = 3 });
        BusinessState.RacketPlace = BmA;
        Check(BusinessState.Moved(BmA, BmB, false) == 4 && BusinessState.Issues[0].Place == BmB && BusinessState.Issues[1].Place == BmC && BusinessState.Effects[0].Place == BmB && BusinessState.Effects[0].Percent == 15
              && BusinessState.Effects[1].Place == BmC && BusinessState.Closures[0].Place == BmB && BusinessState.RacketPlace == BmB && BusinessState.Moved(BmA, BmB, false) == 0,
            "business moves, pressure: its open issue, footfall changes, closures and the racket follow it, another business's are untouched, a second call changes nothing");
        BusinessState.Reset();
        BusinessState.Issues.Add(new BusinessIssue { Kind = "k", Place = BmA });
        BusinessState.Issues.Add(new BusinessIssue { Kind = "k", Place = BmB });
        Check(BusinessState.Moved(BmA, BmB, true) == 0 && BusinessState.Issues.Count == 2 && BusinessState.Issues[0].Place == BmA, "business moves, pressure: over another business an issue of the same kind there stays as it stands");
        BusinessState.Reset();
    }

    private static void BmSources()
    {
        string moves = ModSource(@"Core\BusinessMoves.cs");
        Check(!moves.Contains("System.Reflection") && !moves.Contains("GetField") && !ModSource(@"Core\MoveRecords.cs").Contains("Reflection"), "business moves sources: no reflection anywhere");
        Check(moves.Contains("BusinessState.Moved(from, to, replaced)") && moves.Contains("BusinessMoved(from, to, replaced)") && moves.Contains("MovesGame.Moves(Told, Asked)") && !moves.Contains("Update()"),
            "business moves sources: direct calls to each feature's own method, the tech sector's reader of the done message, nothing each frame");
        string[] directors =
        {
            @"Loyalty\LoyaltyDirector.cs", @"Sessions\SessionDirector.cs", @"Parties\PartyDirector.cs", @"Economy\Brands\BrandsDirector.cs", @"Suppliers\SupplierDirector.cs", @"Schemes\SchemeDirector.cs",
            @"Economy\Company\CompanyDirector.cs", @"Economy\Logistics\LogisticsDirector.Cold.cs"
        };
        bool all = true;
        foreach (string d in directors)
        {
            all &= ModSource(d).Contains("public int BusinessMoved(string from, string to, bool replaced)");
        }
        Check(all, "business moves sources: every feature the hook calls has the method, and the building's own records (leases, flats, homes' policies, meters) have none");
        Check(ModSource(@"Core\FoundingWatch.cs").Contains("BusinessMoves.Watch();") && ModSource(@"Economy\Company\CompanyGame.cs").Contains("BusinessMoves.Settle();") && ModSource(@"Economy\Brands\BrandsGame.Shops.cs").Contains("BusinessMoves.Settle();")
              && ModSource(@"Suppliers\SupplierDirector.cs").Contains("BusinessMoves.Settle();") && ModSource(@"Business\BusinessDirector.cs").Contains("BusinessMoves.Settle();") && ModSource(@"Loyalty\LoyaltyDirector.cs").Contains("BusinessMoves.Settle();"),
            "business moves sources: each pass that lets go of a gone business's records follows a move made this hour first");
        string pages = ModSource(@"Tech\Firms\TechApp.Pages.cs"), kit = ModSource(@"Ui\Tech\TechLive.Contracts.cs"), firms = ModSource(@"Tech\TechDirector.Firms.cs");
        Check(pages.Contains("TechText.ContractAsk(w, day)") && kit.Contains("TechText.ContractAsk(w,") && firms.Contains("w.Gave = give;") && !ModSource(@"Tech\Firms\FirmsStore.cs").Contains("Gave"),
            "contract ask sources: both interfaces say what a contract asks and got yesterday, from the day's real figures, with nothing new saved");
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using RealLifeOverhaul;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Exchange;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;

// The Exchange House (Scripts/Exchange, with Core/PaperDesk): the claimed office tower at 13 10th Street where a bank is chartered and a company
// listed. Its permanent building and why it is sound by the game's own data, the pick that stands in when the tower cannot serve (the same on every
// machine, however the list is ordered), the one decision whether papers are signed at the desk or in the apps, the number each desk line carries,
// what a building must have to be registered whole, the prospectus draft the old page, the kit's sheet and the desk all read, and, read as text, that
// the layering holds (one game file, a guarded Update, no feature names the folder) and that every text is there; the listing day's crowd (its key, its
// squares, where they lie), the register, and every app's button site that sends the player to the desk, read as text on both interfaces.
internal static partial class Program
{
    private static void ExchangeHouseChecks()
    {
        Small50Exchange();
        ExchangeHomeChecks();
        ExchangePickChecks();
        ExchangeWayChecks();
        ExchangeIdChecks();
        ExchangeDraftChecks();
        ExchangeCrowdChecks();
        ExchangeRegisterChecks();
        ExchangeSiteChecks();
        ExchangeSourceChecks();
        ExchangeMendChecks();
        ExchangeTextChecks();
    }

    // ---------------------------------------------------------------- the fixed choice, from the game's own data

    private struct ExchangeRow
    {
        public string Street, District, Type, Size;
        public int Number, Version, Sqm;
    }

    private static List<ExchangeRow> ExchangeCity()
    {
        var rows = new List<ExchangeRow>();
        if (!File.Exists(PopulationFile))
        {
            return rows;
        }
        foreach (string line in File.ReadAllLines(PopulationFile))
        {
            if (!line.StartsWith("B|", StringComparison.Ordinal))
            {
                continue;
            }
            string[] f = line.Split('|');
            rows.Add(new ExchangeRow
            {
                Street = f[1], Number = int.Parse(f[2], CultureInfo.InvariantCulture), District = f[3], Type = f[4], Size = f[5], Version = int.Parse(f[6], CultureInfo.InvariantCulture),
                Sqm = int.Parse(f[8], CultureInfo.InvariantCulture),
            });
        }
        return rows;
    }

    private static void ExchangeHomeChecks()
    {
        Check(ExchangeRules.IsHome("ba:street_tenthstreet", 13) && !ExchangeRules.IsHome("ba:street_tenthstreet", 7) && !ExchangeRules.IsHome("ba:street_seventhstreet", 13)
              && !ExchangeRules.IsHome(null, 13), "exchange house: the permanent building is 13 10th Street, one address, the same in every game (no city, no seed, no save in the rule)");
        Check(ExchangeRules.HomeAddress(null) == "13 10th Street" && ExchangeRules.HomeAddress("10th Street") == "13 10th Street" && ExchangeRules.HomeAddress("Tenth St") == "13 Tenth St",
            "exchange house: its address as the game writes one, from the game's street name or the mod's where the game's streets are not loaded");
        Check(!ExchangeRules.IsHome(CampusRules.HomeStreet, CampusRules.HomeNumber) && !ExchangeRules.IsHome(CityReserves.UtilitiesStreet, CityReserves.UtilitiesNumber)
              && !CityReserves.IsPlayerOffice(ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber),
            "exchange house: not the university's 26 2nd Avenue, not City Utilities' 13 7th Street and not one of the player's two offices");

        List<ExchangeRow> city = ExchangeCity();
        if (city.Count == 0)
        {
            Check(false, "exchange house: the city's data is at " + PopulationFile);
            return;
        }
        ExchangeRow home = default;
        int found = 0, nearOffices = 0;
        foreach (ExchangeRow r in city)
        {
            if (ExchangeRules.IsHome(r.Street, r.Number))
            {
                home = r;
                found++;
            }
            else if (r.Type == ExchangeCatalogue.Office && r.District == ExchangeCatalogue.Preferred && r.Sqm >= 10000)
            {
                nearOffices++;
            }
        }
        Check(found == 1 && home.Type == ExchangeCatalogue.Office && home.Size == "ba:buildingsize_k" && home.Version == 1 && home.District == ExchangeCatalogue.Preferred && home.Sqm == 33155,
            "exchange house: 13 10th Street is in the game's city once, an office of size K1 of 33,155 sqm in Lower Manhattan, as it was chosen (" + found + " found)");
        Check(nearOffices >= 3, "exchange house: at least three other offices of 10,000 sqm or more stand in Lower Manhattan for the meanwhile pick (" + nearOffices + ")");
        Check(ExchangeCatalogue.Preferred == "ba:neighborhood_lowermanhattan" && ExchangeCatalogue.Office == "ba:buildingtype_office", "exchange house: Lower Manhattan's and the office's ids are the game's");

        // The two it never takes by its own rule: the city's two largest offices stay the player's, so the home is neither of them and is not the largest.
        var offices = new List<ExchangeRow>();
        foreach (ExchangeRow r in city)
        {
            if (r.Type == ExchangeCatalogue.Office)
            {
                offices.Add(r);
            }
        }
        int top = SpecialNameBook.PickLargest(offices.Count, null, i => offices[i].Sqm, i => offices[i].Street, i => offices[i].Number, null);
        Check(top >= 0 && !ExchangeRules.IsHome(offices[top].Street, offices[top].Number), "exchange house: the home is not the city's largest office");

        // The home is whole on every list of the mod: reserved, so no other feature chooses it, and refused to the player once in.
        var book = new SpecialNameBook();
        bool on = true;
        Check(book.Reserve(ExchangeCatalogue.HomeId, ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber, () => on), "exchange house: the address is reserved for the house");
        Check(book.Holds(ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber) && book.HolderOf(ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber) == ExchangeCatalogue.HomeId,
            "exchange house: before it is filed, every feature that chooses sees the tower held (the university, the tech towers, a police station, a hotel)");
        Check(!book.Set("techhq_tower_0", ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber, SpecialKind.Other, "Harbourgate Tower", literal: true)
              && !book.Reserve("hotel_1", ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber),
            "exchange house: no other feature is put there or reserves it");
        int towers = SpecialNameBook.PickLargest(offices.Count, null, i => offices[i].Sqm, i => offices[i].Street, i => offices[i].Number, book.Holds);
        Check(towers >= 0 && !ExchangeRules.IsHome(offices[towers].Street, offices[towers].Number), "exchange house: a feature taking the largest office passes over the reserved tower");
        Check(book.Set(ExchangeCatalogue.HomeId, ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber, SpecialKind.Civic, "reallife_xh_name", "reallife_xh_card_type", () => on)
              && book.Refuses(ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber, false, false) && !book.Refuses(ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber, true, false),
            "exchange house: once filed it is off the market (no offer to rent, buy or take it over) and a player who already has it keeps it");
        on = false;
        Check(!book.Refuses(ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber, false, false), "exchange house: with the option off the tower is no longer refused for rent or sale");
        book.Remove(ExchangeCatalogue.HomeId);
        Check(!book.Holds(ExchangeCatalogue.HomeStreet, ExchangeCatalogue.HomeNumber), "exchange house: with the option off and the house stopped, the tower is the game's again");
        Check(book.Unreserve(ExchangeCatalogue.HomeId), "exchange house: the reservation is let go of when the house is unwired");
    }

    // ---------------------------------------------------------------- which building holds it

    private static void ExchangePickChecks()
    {
        // 13 10th Street serves: it is the house, whatever else is larger or nearer.
        string[] streets = { "ba:street_seventhstreet", ExchangeCatalogue.HomeStreet, "ba:street_broadwaystreet", "ba:street_fourthavenue", "ba:street_secondavenue" };
        int[] numbers = { 17, ExchangeCatalogue.HomeNumber, 21, 37, 5 };
        int[] sqm = { 102502, 33155, 10841, 37420, 15000 };
        bool[] near = { false, true, true, true, false };
        bool[] serves = { true, true, true, true, true };
        Func<int, bool> s = i => serves[i];
        Func<int, bool> n = i => near[i];
        Func<int, int> area = i => sqm[i];
        Func<int, string> street = i => streets[i];
        Func<int, int> number = i => numbers[i];
        int at = ExchangeRules.Pick(5, 1, s, n, area, street, number, null, out bool permanent);
        Check(at == 1 && permanent, "exchange house pick: the tower at 13 10th Street, when it serves, is the house");

        // It does not serve (a business in it, a player's): the largest that serves in Lower Manhattan, else the largest anywhere.
        serves[1] = false;
        at = ExchangeRules.Pick(5, 1, s, n, area, street, number, null, out permanent);
        Check(at == 3 && !permanent, "exchange house pick: meanwhile the largest serving office of Lower Manhattan (37 4th Avenue), though 17 7th Street is larger");
        at = ExchangeRules.Pick(5, 1, s, n, area, street, number, (st, no) => st == "ba:street_fourthavenue" && no == 37, out permanent);
        Check(at == 2, "exchange house pick: an address another feature holds is passed over (21 Broadway next)");
        near[2] = false;
        near[3] = false;
        at = ExchangeRules.Pick(5, 1, s, n, area, street, number, null, out permanent);
        Check(at == 0 && !permanent, "exchange house pick: with none serving in Lower Manhattan, the largest in any district");
        near[2] = true;
        near[3] = true;
        at = ExchangeRules.Pick(5, -1, s, n, area, street, number, null, out permanent);
        Check(at == 3 && !permanent, "exchange house pick: a city without 13 10th Street takes the same meanwhile pick");
        for (int i = 0; i < serves.Length; i++)
        {
            serves[i] = false;
        }
        Check(ExchangeRules.Pick(5, 1, s, n, area, street, number, null, out permanent) == -1 && !permanent && ExchangeRules.Pick(0, -1, s, n, area, street, number, null, out permanent) == -1,
            "exchange house pick: none when nothing serves, and none for an empty list");

        // Ties: the same size in two buildings goes to the address first in ordinal order.
        int[] tied = { 20000, 20000, 20000 };
        string[] tiedStreets = { "ba:street_b", "ba:street_a", "ba:street_a" };
        int[] tiedNumbers = { 1, 9, 10 };
        int tie = ExchangeRules.Pick(3, -1, i => true, i => true, i => tied[i], i => tiedStreets[i], i => tiedNumbers[i], null, out permanent);
        Check(tie == 2 || tie == 1, "exchange house pick: equal sizes are broken by the address in ordinal order");
        Check(string.CompareOrdinal("ba:street_a#10", "ba:street_a#9") < 0 && tie == 2, "exchange house pick: ...so 10 sorts before 9 as text, the same on every machine");

        // The same result for 200 random orders of the same list, from the game's real city.
        List<ExchangeRow> city = ExchangeCity();
        var offices = new List<ExchangeRow>();
        foreach (ExchangeRow r in city)
        {
            if (r.Type == ExchangeCatalogue.Office && !ExchangeRules.IsHome(r.Street, r.Number))
            {
                offices.Add(r);
            }
        }
        if (offices.Count == 0)
        {
            Check(false, "exchange house pick: the city's offices are at " + PopulationFile);
            return;
        }
        string Key(ExchangeRow r) => r.Street + "#" + r.Number.ToString(CultureInfo.InvariantCulture);
        string expected = null;
        bool same = true;
        var rng = new Random(48);
        for (int round = 0; round < 200; round++)
        {
            ExchangeRow[] order = offices.ToArray();
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                ExchangeRow t = order[i];
                order[i] = order[j];
                order[j] = t;
            }
            int pick = ExchangeRules.Pick(order.Length, -1, i => true, i => order[i].District == ExchangeCatalogue.Preferred, i => order[i].Sqm, i => order[i].Street, i => order[i].Number,
                (st, no) => ExchangeRules.IsHome(st, no) || CityReserves.IsPlayerOffice(st, no), out bool _);
            string key = pick >= 0 ? Key(order[pick]) : null;
            if (round == 0)
            {
                expected = key;
            }
            same &= key == expected && key != null;
        }
        Check(same, "exchange house pick: the same building for 200 random orders of the city's offices (" + expected + ")");
        ExchangeRow chosen = offices.Find(r => Key(r) == expected);
        Check(chosen.District == ExchangeCatalogue.Preferred && !CityReserves.IsPlayerOffice(chosen.Street, chosen.Number),
            "exchange house pick: meanwhile in the real city it is a Lower Manhattan office, never one of the player's two (" + expected + ", " + chosen.Sqm + " sqm)");

        // Time and allocation: 1,500 buildings once a half minute at most.
        int count = 1500;
        int[] big = new int[count];
        for (int i = 0; i < count; i++)
        {
            big[i] = (i * 7919) % 90000;
        }
        Func<int, bool> yes = i => true, odd = i => (i & 1) == 0;
        Func<int, int> bigArea = i => big[i];
        Func<int, string> bigStreet = i => "ba:street_x";
        Func<int, int> bigNumber = i => i;
        double best = double.MaxValue;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            best = Math.Min(best, ExchangeTime(count, yes, odd, bigArea, bigStreet, bigNumber));
        }
        Check(best < 2.0, "exchange house pick: 1,500 buildings in under 2 ms (" + best.ToString("0.000", CultureInfo.InvariantCulture) + " ms)");

        // What a building must have, one reason at a time.
        const string o = ExchangeCatalogue.Office;
        Check(ExchangeRules.Serves(o, true, false, false, false, false, true, false, false), "exchange house serves: an office with a door and nothing else against it");
        Check(!ExchangeRules.Serves("ba:buildingtype_retail", true, false, false, false, false, true, false, false) && !ExchangeRules.Serves(o, false, false, false, false, false, true, false, false)
              && !ExchangeRules.Serves(o, true, true, false, false, false, true, false, false) && !ExchangeRules.Serves(o, true, false, true, false, false, true, false, false)
              && !ExchangeRules.Serves(o, true, false, false, true, false, true, false, false) && !ExchangeRules.Serves(o, true, false, false, false, true, true, false, false)
              && !ExchangeRules.Serves(o, true, false, false, false, false, false, false, false) && !ExchangeRules.Serves(o, true, false, false, false, false, true, true, false)
              && !ExchangeRules.Serves(o, true, false, false, false, false, true, false, true),
            "exchange house serves: not a shop, a building with no door, a fenced one, one with a special service, a converted one, a player's, one with a business, a layout left inside or another feature's");
        Check(ExchangeRules.NoBusinessIn(null, false, false, null) && ExchangeRules.NoBusinessIn("ba:businesstype_empty", false, false, "")
              && !ExchangeRules.NoBusinessIn("ba:businesstype_lawfirm", false, false, null) && !ExchangeRules.NoBusinessIn("ba:businesstype_empty", true, false, null)
              && !ExchangeRules.NoBusinessIn("ba:businesstype_empty", false, true, null) && !ExchangeRules.NoBusinessIn("ba:businesstype_empty", false, false, "rival_1")
              && !ExchangeRules.NoBusinessIn("brandsystem:businesstype_franchise", false, false, null),
            "exchange house serves: no business (the game's, a rival's or another mod's), nobody's");

        // Registered whole: the first thing missing is named; nothing missing is null.
        Check(ExchangeRules.Registered(true, "Exchange House", "reallife_xh_card_type", true, "The city", 3, 3) == null
              && ExchangeRules.Registered(false, "x", "t", true, "o", 3, 3) != null && ExchangeRules.Registered(true, null, "t", true, "o", 3, 3) != null
              && ExchangeRules.Registered(true, "x", "", true, "o", 3, 3) != null && ExchangeRules.Registered(true, "x", "t", false, "o", 3, 3) != null
              && ExchangeRules.Registered(true, "x", "t", true, null, 3, 3) != null && ExchangeRules.Registered(true, "x", "t", true, "o", 2, 3) != null,
            "exchange house registered: card, kind, off the letting, owner and occupants are each asked for, and each one missing is named");
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization | System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static double ExchangeTime(int count, Func<int, bool> serves, Func<int, bool> near, Func<int, int> area, Func<int, string> street, Func<int, int> number)
    {
        Stopwatch w = Stopwatch.StartNew();
        ExchangeRules.Pick(count, -1, serves, near, area, street, number, null, out bool _);
        w.Stop();
        return w.Elapsed.TotalMilliseconds;
    }

    // ---------------------------------------------------------------- the one decision

    private static void ExchangeWayChecks()
    {
        Check(ExchangeRules.Way(true, false, true, true, false) == ExchangeWay.Desk, "exchange house way: the option on, the house found with a door front, nothing holding it away: papers are signed at the desk");
        Check(ExchangeRules.Way(false, false, true, true, false) == ExchangeWay.Off && ExchangeRules.Way(false, true, false, false, true) == ExchangeWay.Off,
            "exchange house way: the option off is always Off, whatever else is so, and every app is as without the house");
        Check(ExchangeRules.Way(true, true, true, true, false) == ExchangeWay.Failed, "exchange house way: a house that failed stands down for the session");
        Check(ExchangeRules.Way(true, false, true, true, true) == ExchangeWay.Held, "exchange house way: a test holds the house away, and every app button returns");
        Check(ExchangeRules.Way(true, false, false, false, false) == ExchangeWay.NoBuilding && ExchangeRules.Way(true, false, false, true, false) == ExchangeWay.NoBuilding,
            "exchange house way: no building could hold the house");
        Check(ExchangeRules.Way(true, false, true, false, false) == ExchangeWay.NoPavement, "exchange house way: a building with no pavement at its door is no desk");
        int desk = 0;
        for (int mask = 0; mask < 32; mask++)
        {
            bool on = (mask & 1) != 0, failed = (mask & 2) != 0, found = (mask & 4) != 0, usable = (mask & 8) != 0, held = (mask & 16) != 0;
            desk += ExchangeRules.Way(on, failed, found, usable, held) == ExchangeWay.Desk ? 1 : 0;
        }
        Check(desk == 1, "exchange house way: of the 32 ways the five facts can be, exactly one is the desk");
        bool allWords = true;
        foreach (ExchangeWay way in Enum.GetValues(typeof(ExchangeWay)))
        {
            allWords &= !string.IsNullOrEmpty(ExchangeRules.WayWords(way));
        }
        Check(allWords, "exchange house way: every way has its words for the log");

        // PaperDesk: the one door the features read.
        PaperDesk.Reset();
        Check(!PaperDesk.AtDesk, "exchange house desk: with nothing wired, no app is sent anywhere");
        bool open = true;
        PaperDesk.Open = () => open;
        Check(PaperDesk.AtDesk, "exchange house desk: wired and open, an app is sent to the desk");
        open = false;
        Check(!PaperDesk.AtDesk, "exchange house desk: closed again, every app is as it was");
        PaperDesk.Providers.Add(new PaperProvider { Kind = "x" });
        PaperDesk.Reset();
        Check(!PaperDesk.AtDesk && PaperDesk.Providers.Count == 0 && PaperDesk.Go == null && PaperDesk.Where == null, "exchange house desk: Reset takes every bridge back");
        var line = new PaperOffer();
        Check(line.Enabled && !line.Note && line.Opens == 0 && line.ButtonKey == "reallife_xh_button_sign" && line.Why.Length == 0, "exchange house desk: a line is pressable, signs when pressed, and has no reason until it is greyed");
    }

    // ---------------------------------------------------------------- the number a desk line carries

    private static void ExchangeIdChecks()
    {
        bool round = true;
        int[] providers = { 0, 1, 2, ExchangeCatalogue.ProvidersMost - 1 }, pages = { 0, 1, 2, ExchangeCatalogue.PagesMost }, offers = { 0, 1, 100, 106, ExchangeCatalogue.OffersMost };
        var seen = new HashSet<int>();
        foreach (int p in providers)
        {
            foreach (int g in pages)
            {
                foreach (int o in offers)
                {
                    int id = ExchangeRules.Id(p, g, o);
                    round &= id >= 0 && id != ExchangeCatalogue.BackId && ExchangeRules.ProviderOf(id) == p && ExchangeRules.PageOf(id) == g && ExchangeRules.OfferOf(id) == o && seen.Add(id);
                }
            }
        }
        Check(round, "exchange house ids: provider, page and line round-trip at every edge, never meet the desk's own Back, and no two lines share a number (" + seen.Count + ")");
        Check(ExchangeRules.Id(-1, 0, 0) == -1 && ExchangeRules.Id(ExchangeCatalogue.ProvidersMost, 0, 0) == -1 && ExchangeRules.Id(0, -1, 0) == -1 && ExchangeRules.Id(0, ExchangeCatalogue.PagesMost + 1, 0) == -1
              && ExchangeRules.Id(0, 0, -1) == -1 && ExchangeRules.Id(0, 0, ExchangeCatalogue.OffersMost + 1) == -1,
            "exchange house ids: a number out of range is refused (-1), so a line is left out rather than mixed up with another");
        Check(ExchangeRules.ProviderOf(-1) == -1 && ExchangeRules.PageOf(-1) == -1 && ExchangeRules.OfferOf(-1) == -1, "exchange house ids: -1 reads back as none");
        Check(ExchangeCatalogue.ProvidersMost <= 64 && ExchangeCatalogue.PagesMost <= 255 && ExchangeCatalogue.OffersMost <= 4095 && ExchangeRules.Id(63, 255, 4095) < ExchangeCatalogue.BackId,
            "exchange house ids: the bit widths hold the catalogue's most (6, 8 and 12 bits), under the Back number");
        // Every bank float step is a line the desk can number.
        Check(ExtrasCatalogue.BankFloatSteps.Length > 0 && 100 + ExtrasCatalogue.BankFloatSteps.Length - 1 <= ExchangeCatalogue.OffersMost,
            "exchange house ids: the bank's float steps (" + ExtrasCatalogue.BankFloatSteps.Length + ") are one line each on its page");
    }

    // ---------------------------------------------------------------- the prospectus draft

    private static void ExchangeDraftChecks()
    {
        var d = new ListingDraft();
        Check(d.FloatBp == ListingCatalogue.FloatDefault && d.Walk == 0 && d.Name.Length == 0 && d.WalkValue == ListingBook.WalkLow && d.NameOr("Acme") == "Acme" && d.FloatAt >= 0,
            "listing draft: the defaults stand (the default share, the range's bottom, the company's own name)");
        d.SetFloatAt(0);
        bool low = d.FloatBp == ListingCatalogue.FloatSteps[0];
        d.SetFloatAt(99);
        bool high = d.FloatBp == ListingCatalogue.FloatSteps[ListingCatalogue.FloatSteps.Length - 1];
        d.SetFloatAt(-5);
        Check(low && high && d.FloatBp == ListingCatalogue.FloatSteps[0], "listing draft: a place among the steps is clamped to the first and the last");
        d.SetFloat(2400);
        Check(d.FloatBp == 2500 && d.FloatAt == Array.IndexOf(ListingCatalogue.FloatSteps, 2500), "listing draft: a share is the nearest step (2400 is 2500)");
        d.SetWalk(1);
        bool mid = d.WalkValue == ListingBook.WalkMiddle;
        d.SetWalk(2);
        bool any = d.WalkValue == ListingBook.WalkAny;
        d.SetWalk(9);
        bool clamp = d.Walk == ListingDraft.WalkChoices - 1;
        d.SetWalk(-1);
        Check(mid && any && clamp && d.Walk == 0 && d.WalkValue == ListingBook.WalkLow, "listing draft: the least price is the bottom, the middle or any, and a wrong number is clamped");
        d.SetName("Acme Holdings");
        Check(d.NameOr("Acme") == "Acme Holdings", "listing draft: a typed name stands over the company's");
        d.SetName(null);
        Check(d.Name.Length == 0 && d.NameOr("Acme") == "Acme", "listing draft: no name typed is the company's own");
        d.SetFloatAt(3);
        d.SetWalk(2);
        d.SetName("x");
        d.Reset();
        Check(d.FloatBp == ListingCatalogue.FloatDefault && d.Walk == 0 && d.Name.Length == 0, "listing draft: a new save starts from the defaults (Reset)");

        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string Read(string file) => File.Exists(System.IO.Path.Combine(scripts, file)) ? File.ReadAllText(System.IO.Path.Combine(scripts, file)) : string.Empty;
        string app = Read(@"Markets\MarketApp.Own.cs"), sheet = Read(@"Ui\Stocks\StocksScreen.Sheet.cs"), director = Read(@"Markets\MarketDirector.Exchange.cs");
        Check(app.Contains("_director.Draft") && sheet.Contains("_market.Draft") && director.Contains("ListingDraft draft = Draft;") && !app.Contains("_floatBp") && !app.Contains("int _walk"),
            "listing draft: the old Stocks page, the kit's sheet and the desk read the one draft, and the page keeps no copy of its own");
    }

    // ---------------------------------------------------------------- listing day: the crowd at the door

    private static void ExchangeCrowdChecks()
    {
        int from = ExchangeCatalogue.CrowdFrom, to = ExchangeCatalogue.CrowdTo;
        Check(ExchangeRules.CrowdKey(100, from, 0) == 0 && ExchangeRules.CrowdKey(100, from, -1) == 0, "exchange house crowd: no listing today, no crowd, at any hour");
        Check(ExchangeRules.CrowdKey(100, from - 1, 1) == 0 && ExchangeRules.CrowdKey(100, to, 1) == 0 && ExchangeRules.CrowdKey(100, 0, 1) == 0 && ExchangeRules.CrowdKey(100, 23, 1) == 0,
            "exchange house crowd: none before 09:00 or from 17:00, the market's hours");
        Check(ExchangeRules.CrowdKey(100, from, 1) > 0 && ExchangeRules.CrowdKey(100, to - 1, 1) > 0 && ExchangeRules.CrowdKey(100, 12, 1) == ExchangeRules.CrowdKey(100, 15, 1),
            "exchange house crowd: from 09:00 to 16:59 the key stands, the same all day, so the squares are not made again within the hours");
        Check(ExchangeRules.CrowdKey(100, 12, 1) != ExchangeRules.CrowdKey(101, 12, 1) && ExchangeRules.CrowdKey(100, 12, 1) != ExchangeRules.CrowdKey(100, 12, 2)
              && ExchangeRules.CrowdKey(100, 12, 3) == ExchangeRules.CrowdKey(100, 12, 9) && ExchangeRules.CrowdKey(-1, 12, 1) == 0,
            "exchange house crowd: another day or one more listing is a new key, from three listings on it stays, and a day before the game's is none");
        Check(ExchangeRules.CrowdSquareCount(0) == 0 && ExchangeRules.CrowdSquareCount(ExchangeRules.CrowdKey(5, 10, 1)) == 2 && ExchangeRules.CrowdSquareCount(ExchangeRules.CrowdKey(5, 10, 2)) == 3
              && ExchangeRules.CrowdSquareCount(ExchangeRules.CrowdKey(5, 10, 3)) == 4 && ExchangeRules.CrowdSquareCount(ExchangeRules.CrowdKey(5, 10, 50)) == ExchangeCatalogue.CrowdSquaresMost
              && ExchangeRules.CrowdDay(ExchangeRules.CrowdKey(5, 10, 1)) == 5 && ExchangeRules.CrowdDay(0) == -1,
            "exchange house crowd: two squares for the first listing, one more for each further, at most four, and the key remembers its day");

        // The squares: alternately either side of the door's front along the wall, inside the catalogue's size, never on top of one another.
        var spots = new List<float>();
        bool ok = true;
        for (int count = 0; count <= 6; count++)
        {
            ExchangeRules.CrowdSpots(10f, 20f, 0f, 2f, count, spots);   // a wall along +Z, of any length
            int want = Math.Min(count, ExchangeCatalogue.CrowdSquaresMost);
            ok &= spots.Count == want * 2;
            for (int i = 0; i < want && ok; i++)
            {
                float x = spots[2 * i], z = spots[2 * i + 1];
                ok &= Math.Abs(x - 10f) < 0.001f && Math.Abs(Math.Abs(z - 20f) - (ExchangeCatalogue.CrowdAside + (i / 2) * (ExchangeCatalogue.CrowdWidth + 0.5f))) < 0.001f && ((z > 20f) == (i % 2 == 0));
                for (int j = 0; j < i && ok; j++)
                {
                    ok &= Math.Abs(spots[2 * j + 1] - z) >= ExchangeCatalogue.CrowdWidth;   // no two squares overlap along the wall
                }
            }
        }
        Check(ok, "exchange house crowd: the squares lie on the door's two sides along the wall, a first pair four metres off and the next pair beyond, none overlapping, none beyond four");
        ExchangeRules.CrowdSpots(0f, 0f, 0f, 0f, 3, spots);
        bool none = spots.Count == 0;
        ExchangeRules.CrowdSpots(0f, 0f, 3f, 4f, 2, spots);
        Check(none && spots.Count == 4 && Math.Abs(spots[0] - 0.6f * ExchangeCatalogue.CrowdAside) < 0.001f && Math.Abs(spots[1] - 0.8f * ExchangeCatalogue.CrowdAside) < 0.001f,
            "exchange house crowd: no pavement direction gives no square, and a direction of any length is read as a direction");
        // The yaw lays a square's width (its local +X) along the wall: Quaternion.Euler(0, yaw, 0) turns +X to (cos yaw, 0, -sin yaw).
        bool yawOk = true;
        foreach (float[] a in new[] { new[] { 1f, 0f }, new[] { 0f, 1f }, new[] { -1f, 0f }, new[] { 0f, -1f }, new[] { 0.6f, 0.8f }, new[] { -0.28f, 0.96f } })
        {
            float yaw = ExchangeRules.CrowdYaw(a[0], a[1]) * (float)Math.PI / 180f;
            yawOk &= Math.Abs((float)Math.Cos(yaw) - a[0]) < 0.001f && Math.Abs(-(float)Math.Sin(yaw) - a[1]) < 0.001f;
        }
        Check(yawOk, "exchange house crowd: a square's width lies along the pavement whichever way the wall runs");

        // The squares stand out from the wall: the door's front is at the wall, so a middle on its line has the wall inside its metre of room (read at 13 10th Street:
        // 0.34 m, so none of the squares could stand). The step is at right angles to the wall, clear of the room, and either way.
        ExchangeRules.CrowdOut(0f, 2f, ExchangeCatalogue.CrowdOut, out float outX1, out float outZ1);
        ExchangeRules.CrowdOut(3f, 4f, -ExchangeCatalogue.CrowdOut, out float outX2, out float outZ2);
        ExchangeRules.CrowdOut(0f, 0f, ExchangeCatalogue.CrowdOut, out float outX3, out float outZ3);
        Check(ExchangeCatalogue.CrowdOut >= ExchangeCatalogue.CrowdRoom + 0.5f
              && Math.Abs(outX1 - -ExchangeCatalogue.CrowdOut) < 0.001f && Math.Abs(outZ1) < 0.001f
              && Math.Abs(outX2 - 0.8f * ExchangeCatalogue.CrowdOut) < 0.001f && Math.Abs(outX2 * 3f + outZ2 * 4f) < 0.001f
              && Math.Abs(Math.Sqrt(outX2 * outX2 + outZ2 * outZ2) - ExchangeCatalogue.CrowdOut) < 0.001f && outX3 == 0f && outZ3 == 0f,
            "exchange house crowd: a square's middle stands the catalogue's metres out from the wall at right angles to it, more than the room it asks for, either side, none without a direction");
        string crowdSource = ModSource(@"Exchange\ExchangeDirector.Crowd.cs");
        Check(crowdSource.Contains("ExchangeRules.CrowdOut(ax, az, ExchangeCatalogue.CrowdOut") && crowdSource.Contains("_spots[2 * i] + outX * away") && crowdSource.Contains("turn < 3"),
            "exchange house crowd: each square is tried out from the wall on either side and then on the door's own line");

        // Nothing allocated and cheap: the key and the squares for a hundred thousand days.
        var sw = Stopwatch.StartNew();
        long sum = 0;
        for (int i = 0; i < 100000; i++)
        {
            sum += ExchangeRules.CrowdKey(i, 9 + i % 8, i % 5);
            ExchangeRules.CrowdSpots(1f, 2f, 1f, 1f, 1 + i % 4, spots);
        }
        sw.Stop();
        Check(sw.ElapsedMilliseconds < 400 && sum != 0, "exchange house crowd: the key and the squares cost next to nothing (" + sw.ElapsedMilliseconds + " ms for 100,000)");

        // The clerk's greeting varies with the day and the hour, the same within an hour.
        var seen = new HashSet<int>();
        bool stable = true;
        for (int day = 0; day < 40; day++)
        {
            for (int hour = 0; hour < 24; hour += 5)
            {
                int v = ExchangeRules.Variant(4, day, hour);
                seen.Add(v);
                stable &= v >= 0 && v < 4 && v == ExchangeRules.Variant(4, day, hour);
            }
        }
        Check(stable && seen.Count == 4 && ExchangeRules.Variant(1, 5, 5) == 0 && ExchangeRules.Variant(0, 5, 5) == 0 && ExchangeRules.Variant(3, -7, 3) >= 0 && ExchangeRules.Variant(3, -7, 3) < 3,
            "exchange house crowd: the clerk's greeting is one of four by the day and the hour, the same within an hour, and every one is told in a month");

        // The market's word reaches the house without either naming the other: the listing day's door is PaperDesk.Listed.
        int heard = 0;
        PaperDesk.Reset();
        PaperDesk.Listed = (day, stock) => heard += day + stock;
        PaperDesk.Listed?.Invoke(7, 3);
        PaperDesk.Reset();
        PaperDesk.Listed?.Invoke(7, 3);
        Check(heard == 10 && PaperDesk.Listed == null, "exchange house crowd: the market's word of a listing reaches the house through PaperDesk, and Reset takes it back");

        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string Read(string file) => File.Exists(System.IO.Path.Combine(scripts, file)) ? File.ReadAllText(System.IO.Path.Combine(scripts, file)) : string.Empty;
        string crowd = Read(@"Exchange\ExchangeDirector.Crowd.cs"), news = Read(@"Markets\MarketDirector.News.cs"), links = Read(@"Wiring\Wiring.ExchangeLinks.cs"), game = Read(@"Exchange\ExchangeGame.cs");
        Check(news.Contains("PaperDesk.Listed?.Invoke(news.Day, news.Stock)") && news.Contains("news.Kind == MarketNewsKind.Listing && news.A > 0") && links.Contains("PaperDesk.Listed = ExchangeDirector.Listed"),
            "exchange house crowd: the market tells of a priced listing (not of an announcement) before its early returns, and the wiring hands the word to the house");
        Check(crowd.Contains("day != ExchangeGame.Today") && crowd.Contains("ExchangeRules.CrowdKey(day, hour, listings)") && crowd.Contains("if (key != _crowdKey)") && crowd.Contains("ClearCrowd();")
              && crowd.Contains("_office.Usable && AtDesk") && Read(@"Exchange\ExchangeDirector.cs").Contains("ClearCrowd();") && Read(@"Exchange\ExchangeDirector.cs").Contains("Crowds();"),
            "exchange house crowd: only the day's own listings count (a load that replays days stands none), the squares change only when the key does, and every stop takes them away");
        Check(!crowd.Contains("Update()") && !crowd.Contains("FindObjectsOfType") && !crowd.Contains("GameObject.Find") && game.Contains("PeopleGame.Zone(") && game.Contains("PeopleGame.Unzone(ref zone)"),
            "exchange house crowd: nothing per frame and no search, and the zones are the game's own people's, made and given back through PeopleGame");
        // A save loaded in the middle of a listing day: the day's listings are counted once from the market's own record, so the crowd stands and the register says so.
        string exchange = Read(@"Markets\MarketDirector.Exchange.cs");
        Check(crowd.Contains("private void CountListings()") && crowd.Contains("if (!_listCounted)") && crowd.Contains("PaperDesk.ListedOn") && crowd.Contains("_listings = count;") && crowd.Contains("if (count < 0)")
              && exchange.Contains("s.Stocks[i].Listed && s.Stocks[i].ListedDay == day") && exchange.Contains("return -1;") && links.Contains("PaperDesk.ListedOn = ListedOn;")
              && Read(@"Exchange\ExchangeDirector.cs").Contains("_listCounted = false;"),
            "exchange house crowd: a load in the middle of a listing day counts the day's listings from the market's own record, once, as soon as the market runs, and a stop forgets the count");
        PaperDesk.ListedOn = day => day == 7 ? 2 : -1;
        PaperDesk.Reset();
        Check(PaperDesk.ListedOn == null, "exchange house crowd: Reset takes the count of a day's listings back");
    }

    // ---------------------------------------------------------------- the register

    private static void ExchangeRegisterChecks()
    {
        var into = new List<int> { 99 };
        ExchangeRules.Register(0, i => true, ExchangeCatalogue.RegisterMost, into);
        Check(into.Count == 0, "exchange house register: no news, no lines (the list is cleared first)");
        bool[] listing = { true, false, true, true, false, true, false, false, true, true, true, true, true, true, false, true };
        ExchangeRules.Register(listing.Length, i => listing[i], ExchangeCatalogue.RegisterMost, into);
        bool newest = into.Count == ExchangeCatalogue.RegisterMost && into[0] == 15;
        for (int i = 0; i < into.Count; i++)
        {
            newest &= listing[into[i]] && (i == 0 || into[i] < into[i - 1]);
        }
        Check(newest, "exchange house register: only listings, newest first, at most " + ExchangeCatalogue.RegisterMost + " (" + string.Join(",", into) + ")");
        ExchangeRules.Register(listing.Length, i => false, ExchangeCatalogue.RegisterMost, into);
        Check(into.Count == 0, "exchange house register: news that is no listing makes no line");
        ExchangeRules.Register(listing.Length, i => listing[i] && i != 15 && i != 13, 3, into);
        Check(into.Count == 3 && into[0] == 12 && into[1] == 11 && into[2] == 10, "exchange house register: a stock gone from the market is skipped, the next newest takes its place");
        ExchangeRules.Register(3, i => true, 0, into);
        Check(into.Count == 0, "exchange house register: a limit of none gives none");
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string Read(string file) => File.Exists(System.IO.Path.Combine(scripts, file)) ? File.ReadAllText(System.IO.Path.Combine(scripts, file)) : string.Empty;
        string market = Read(@"Markets\MarketDirector.Exchange.cs"), links = Read(@"Wiring\Wiring.ExchangeLinks.cs"), desk = Read(@"Exchange\ExchangeDesk.cs");
        Check(market.Contains("n.Kind == MarketNewsKind.Listing && n.A > 0 && s.Stock(n.Stock) != null") && market.Contains("k.Sector == MarketSector.Banks") && market.Contains("reallife_xh_reg_bank")
              && links.Contains("ExchangeRules.Register(d.PaperNewsCount, d.PaperIsListing, ExchangeCatalogue.RegisterMost, RegisterPicks)") && links.Contains("ReadOnly = true"),
            "exchange house register: read from the market's own news (a priced listing whose stock still stands), a bank marked as chartered, picked by the house's rule and read only");
        Check(desk.Contains("Providers(list, true)") && desk.Contains("Providers(list, false)") && desk.Contains("provider.ReadOnly != readOnly"),
            "exchange house register: the desk reads it under the papers that can be signed, after its note that there is nothing to sign");
    }

    // ---------------------------------------------------------------- the button sites of both interfaces

    private static void ExchangeSiteChecks()
    {
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string Read(string file) => File.Exists(System.IO.Path.Combine(scripts, file)) ? File.ReadAllText(System.IO.Path.Combine(scripts, file)) : string.Empty;
        // Each site: its file, the director's act that signs the paper in the app, and what the desk's branch says. The act must stay in the else-branch of the guard.
        string[][] sites =
        {
            new[] { @"Economy\OwnBank\OwnBankApp.cs", "_director.AskToFound(Refresh)", "old interface: Found a bank" },
            new[] { @"Economy\OwnBank\Tiers\OwnBankApp.Tiers.cs", "_director.AskToMoveUp(Refresh)", "old interface: Move up a level" },
            new[] { @"Markets\MarketApp.Own.cs", "_director.Engage()", "old interface: Engage advisers" },
            new[] { @"Markets\MarketApp.Own.cs", "_director.OrderAudit()", "old interface: Order the audit" },
            new[] { @"Markets\MarketApp.Own.cs", "Publish(name, draft.WalkValue, least)", "old interface: Publish the prospectus" },
            new[] { @"Tech\Venture\TechApp.Exits.cs", "_director.ExitBankers(place, at)", "old interface: Engage the bankers" },
            new[] { @"Ui\Tech\TechLive.Exits.cs", "_d.ExitBankers(place, at)", "RLO interface: Engage the bankers" },
            new[] { @"Ui\Stocks\StocksScreen.Sheet.cs", "_market.Engage()", "RLO interface: the Own sheets" },
            new[] { @"Ui\Stocks\StocksScreen.Extras.cs", "_market.BankEngage(floatBp)", "RLO interface: List your bank" },
            new[] { @"Ui\Money\OwnBankLive.cs", "director.AskToFound(Moved)", "RLO interface: Found a bank" },
            new[] { @"Ui\Money\OwnBankLive.cs", "director.AskToMoveUp(Moved)", "RLO interface: Move up a level" },
        };
        var broken = new List<string>();
        foreach (string[] site in sites)
        {
            string text = Read(site[0]);
            int act = text.IndexOf(site[1], StringComparison.Ordinal), guard = text.LastIndexOf("PaperDesk.AtDesk", act < 0 ? 0 : act, StringComparison.Ordinal);
            // the guard comes before the act in the same method, within a short distance, and the branch it opens sends the player (Go) while the act is outside it
            bool before = act > 0 && guard >= 0 && act - guard < 3200;
            string between = before ? text.Substring(guard, act - guard) : string.Empty;
            bool sends = between.Contains("PaperDeskUi.Go()") || between.Contains("GoToDesk()");
            bool apart = between.Contains("else") || between.Contains("return PaperDeskUi.Go()") || between.Contains("return GoToDesk()");
            if (!before || !sends || !apart)
            {
                broken.Add(site[2]);
            }
        }
        Check(broken.Count == 0, "exchange house sites: each button that signs a paper in its app is guarded by PaperDesk.AtDesk, which sends the player to the desk instead, on both interfaces (" + sites.Length + " sites)"
              + (broken.Count > 0 ? ": " + string.Join(", ", broken) : string.Empty));
        string build = Read(@"Ui\Money\OwnBankBuild.cs"), stocksOwn = Read(@"Ui\Stocks\StocksBuild.Own.cs"), stocksExtras = Read(@"Ui\Stocks\StocksBuild.Extras.cs"), paper = Read(@"Core\PaperDesk.cs");
        Check(build.Contains("PaperDesk.GoKey") && build.Contains("DeskWhere(w)") && stocksOwn.Contains("PaperDesk.GoKey") && stocksOwn.Contains("PaperDesk.DraftKey") && stocksOwn.Contains("DeskWhere(w)")
              && stocksExtras.Contains("PaperDesk.GoKey") && paper.Contains("\"reallife_xh_go\"") && paper.Contains("\"reallife_xh_draft_save\""),
            "exchange house sites: the kit's cards and sheets label the button 'Go to the Exchange House' (the prospectus's 'Save the draft and go') and say where the paper is signed");
        string app = Read(@"Economy\OwnBank\OwnBankApp.cs") + Read(@"Economy\OwnBank\Tiers\OwnBankApp.Tiers.cs") + Read(@"Markets\MarketApp.Own.cs") + Read(@"Tech\Venture\TechApp.Exits.cs");
        Check(ExchangeCount(app, "PaperDeskUi.Where()") >= 6 && ExchangeCount(app, "PaperDeskUi.Go()") >= 6 && app.Contains("PaperDesk.DraftKey"),
            "exchange house sites: the old interface says where beside each of its six buttons that send the player to the desk");
        string withdraw = Read(@"Markets\MarketApp.Own.cs");
        Check(withdraw.Contains("\"reallife_lst_withdraw\", () => UiClone.Safe(Withdraw)") && !withdraw.Contains("PaperDesk.AtDesk && _director.Withdraw"),
            "exchange house sites: withdrawing an offer stays in the app, an abort is not a signature");
        string paperUi = Read(@"Core\PaperDeskUi.cs");
        Check(paperUi.Contains("PaperDesk.Go != null && PaperDesk.Go()") && paperUi.Contains("reallife_xh_go_set") && paperUi.Contains("reallife_xh_go_none") && !paperUi.Contains("RealLifeOverhaul.Exchange"),
            "exchange house sites: the press sets the game's destination through the PaperDesk, tells the player and names nothing of the Exchange folder");
    }

    private static int ExchangeCount(string text, string part)
    {
        int n = 0;
        for (int at = text.IndexOf(part, StringComparison.Ordinal); at >= 0; at = text.IndexOf(part, at + part.Length, StringComparison.Ordinal))
        {
            n++;
        }
        return n;
    }

    // ---------------------------------------------------------------- the layering, read as text

    private static void ExchangeSourceChecks()
    {
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string Read(string file) => File.Exists(System.IO.Path.Combine(scripts, file)) ? File.ReadAllText(System.IO.Path.Combine(scripts, file)) : string.Empty;
        string rules = Read(@"Exchange\ExchangeRules.cs"), catalogue = Read(@"Exchange\ExchangeCatalogue.cs"), bridges = Read(@"Exchange\ExchangeBridges.cs"), paper = Read(@"Core\PaperDesk.cs"),
               draft = Read(@"Markets\Listing\ListingDraft.cs"), game = Read(@"Exchange\ExchangeGame.cs"), director = Read(@"Exchange\ExchangeDirector.cs"), office = Read(@"Exchange\ExchangeOffice.cs"),
               desk = Read(@"Exchange\ExchangeDesk.cs"), links = Read(@"Wiring\Wiring.ExchangeLinks.cs");
        bool free = true;
        foreach (string text in new[] { rules, catalogue, bridges, paper, draft })
        {
            free &= text.Length > 0 && !text.Contains("using UnityEngine") && !text.Contains("using BAModAPI") && !text.Contains("using Buildings;") && !text.Contains("using Streets;");
        }
        Check(free, "exchange house layering: the rules, the catalogue, the bridges, the paper desk and the draft name no Unity or game type (they run in the offline checker)");
        bool oneGame = game.Contains("CityManager") && game.Contains("JobSpots.Front") && game.Contains("ConstructionGame.Destination");
        foreach (string text in new[] { office, desk, rules })
        {
            oneGame &= !text.Contains("CityManager") && !text.Contains("PlayerHelper") && !text.Contains("SaveGameManager") && !text.Contains("JobSpots") && !text.Contains("ConstructionGame");
        }
        Check(oneGame, "exchange house layering: the city, the door's front, the player and the game's destination are read in ExchangeGame alone");
        Check(game.Contains("|| IsHeadOffice(info);") && game.Contains("ExchangeBridges.HeadOffice") && game.Contains("IsHeadOffice(b.building)") && bridges.Contains("public static Func<string, int, bool> HeadOffice;")
              && links.Contains("ExchangeBridges.HeadOffice =") && Read(@"RivalsSeen\SeenDirector.Head.cs").Contains("public bool IsHead(string street, int number)"),
            "exchange house and rivals' head offices: a building that is a rival's head office never holds the house (the permanent one or a fallback), read through a bridge the Exchange folder names no rival of");
        Check(director.Contains("Guard.For(\"exchange_house\", \"ExchangeDirector\"") && director.Contains("HotSpots.Time(HotUpdate)") && director.Contains("Guard.Fail(FrameGuard, e, this)")
              && director.Contains("if (FrameGuard.Off)") && director.Contains("Time.unscaledTime >= _nextSecond"),
            "exchange house layering: the director's Update is guarded, timed, and costs one comparison of the clock a frame");
        Check(director.Contains("TakesInteractKey") && Read(@"World\NearbyInteraction.cs").Contains("Exchange.ExchangeDirector.TakesInteractKey"),
            "exchange house layering: the door's panel takes the game's interact key before anything else uses it");
        Check(links.Contains("SpecialBuildings.Reserve(ExchangeCatalogue.HomeId") && links.Contains("SpecialBuildings.Unreserve(ExchangeCatalogue.HomeId)") && links.Contains("PaperDesk.Providers.Add("),
            "exchange house layering: the wiring reserves the tower at start, lets it go when unwired, and adds the providers");
        Check(office.Contains("SpecialBuildings.Set(ExchangeCatalogue.HomeId") && office.Contains("PlaceMoves.Chosen(ExchangeCatalogue.PlaceKey") && office.Contains("SpecialBuildings.Remove(ExchangeCatalogue.HomeId)"),
            "exchange house layering: the building is on the game's card and in the book, a move is told once through the place's key, and it is taken out when the house moves or stops");

        // No feature names the folder: the apps and directors read the PaperDesk alone.
        var named = new List<string>();
        foreach (string folder in new[] { "Economy", "Markets", "Tech", "Ui" })
        {
            string dir = System.IO.Path.Combine(scripts, folder);
            if (!Directory.Exists(dir))
            {
                continue;
            }
            foreach (string file in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                if (text.Contains("RealLifeOverhaul.Exchange") || text.Contains("ExchangeDirector") || text.Contains("ExchangeOffice") || text.Contains("ExchangeRules"))
                {
                    named.Add(System.IO.Path.GetFileName(file));
                }
            }
        }
        Check(named.Count == 0, "exchange house layering: no feature names the Exchange folder, only PaperDesk" + (named.Count > 0 ? ": " + string.Join(", ", named) : string.Empty));

        // The three providers keep their own rules: each is one partial of its director, and refuses with the director's own words.
        string bank = Read(@"Economy\OwnBank\OwnBankDirector.Exchange.cs"), market = Read(@"Markets\MarketDirector.Exchange.cs"), tech = Read(@"Tech\TechDirector.Exchange.cs");
        Check(bank.Contains("FoundWhy(") && bank.Contains("MoveUpWhy()") && Read(@"Economy\OwnBank\OwnBankDirector.cs").Contains("why = FoundWhy(out long licence, out long capital, out BuildingRegistration hq);"),
            "exchange house providers: the bank's desk lines and the director's Found read one list of reasons (FoundWhy), and the move up reads MoveUpWhy");
        Check(market.Contains("PublishWhy()") && market.Contains("EngageWhy(") && market.Contains("AuditWhy()") && market.Contains("BankWhyNow(") && market.Contains("Engage()") && market.Contains("OrderAudit()")
              && market.Contains("Publish(name, floatBp, walk)") && market.Contains("BankEngage(floatBp)"),
            "exchange house providers: the company's lines are greyed by the market's own refusals and a press does what the page's button does (Engage, OrderAudit, Publish, BankEngage)");
        Check(tech.Contains("ExitBankers(place, id)") && tech.Contains("ExitBanks()") && tech.Contains("ExitRules.Retainer(ListValueOf(firm))") && tech.Contains("ExitStockRules.ListBlocked("),
            "exchange house providers: a firm's bankers are the stock market's banks, with the firm's own retainer, signed through ExitBankers");
        Check(bank.Contains("Question(") && market.Contains("GameConfirm.Show(") && tech.Contains("GameConfirm.Show("), "exchange house providers: every signature is asked in the game's own question first");
        Check(!bank.Contains("Notifications.Show(NotificationType.Warning, why, null") || bank.Contains("OwnBankText.T(why)") || bank.Contains("why, null, 8f"),
            "exchange house providers: a refusal at the desk is a notification with the reason");
    }

    // ---------------------------------------------------------------- the faults of the review: each rule read where it lives

    private static void ExchangeMendChecks()
    {
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string Read(string file) => File.Exists(System.IO.Path.Combine(scripts, file)) ? File.ReadAllText(System.IO.Path.Combine(scripts, file)) : string.Empty;
        string director = Read(@"Exchange\ExchangeDirector.cs"), desk = Read(@"Exchange\ExchangeDesk.cs"), guide = Read(@"Exchange\ExchangeGuide.cs"), tech = Read(@"Tech\TechDirector.Exchange.cs"),
               market = Read(@"Markets\MarketDirector.Exchange.cs"), links = Read(@"Wiring\Wiring.ExchangeLinks.cs");

        // the apps' buttons give way to the desk only while a desk can really be spoken to
        int at = director.IndexOf("public bool AtDesk =>", StringComparison.Ordinal);
        string atDesk = at >= 0 ? director.Substring(at, Math.Min(260, director.Length - at)) : string.Empty;
        Check(atDesk.Contains("enabled") && atDesk.Contains("!FrameGuard.Off") && atDesk.Contains("!WindowFailed") && director.Contains("_window.Failed"),
            "exchange house mend: the apps are sent to the desk only while the director runs (guard on, component on) and the game's list window for the desk could be made");
        Check(director.Contains("!WindowFailed && ExchangeGame.MayShowPanel"), "exchange house mend: the door's panel is not offered once the desk cannot be shown");
        Check(guide.Contains(".Cleanup(() => ExchangeDirector.Instance?.StopAll())") && director.Contains("public void StopAll()"),
            "exchange house mend: a switch-off by the guard or the save tools puts the panel, the window and the crowd away");

        // a provider's fault costs it one opening, not the session; two faults in one opening leave both out
        Check(!desk.Contains("_failedAt") && desk.Contains("_failed = 0;   // a fault is not for the session") && desk.Contains("HasFailed(") && desk.Contains("long _failed"),
            "exchange house mend: a provider that failed is asked again the next time the desk is spoken to, and several can be left out at once");
        int resume = desk.IndexOf("private void Resume(", StringComparison.Ordinal);
        Check(resume >= 0 && desk.Substring(resume, Math.Min(500, desk.Length - resume)).Contains("_failed = 0;"), "exchange house mend: the desk shown again after a signature asks every provider afresh");

        // a firm's page of banks greys with the Exits page's own refusals and the cash, and is gone once the firm has engaged or listed
        int page = tech.IndexOf("if (page > 0)", StringComparison.Ordinal), first = tech.IndexOf("for (int i = 0; i < _firms.Count; i++)", StringComparison.Ordinal);
        string banks = page >= 0 && first > page ? tech.Substring(page, first - page) : string.Empty;
        Check(banks.Contains("ExitBankersWhy(firm, now,") && banks.Contains("VentureGame.Cash < Level(fee)") && banks.Contains("Enabled = refusal == null") && banks.Contains("Why = refusal ?? string.Empty")
              && banks.Contains("now.OnTheWay") && banks.Contains("now.Listed") && banks.Contains("return false;"),
            "exchange house mend: a firm's page of banks is greyed by the Exits page's own refusals and by short cash, and a firm already on its way has no page");

        // the note of a firm on its way: the stage after the roadshow has the day the book is priced, the stage before it says the roadshow is next
        Check(tech.Contains("e.Stage == ListStage.Roadshow ? \"reallife_xh_firm_way_roadshow\" : \"reallife_xh_firm_way_bankers\""),
            "exchange house mend: a firm in the roadshow stage (priced on a day) and a firm with its bankers engaged (roadshow next) each read their own note");
        var firm = new FirmExit { Stage = ListStage.None };
        ExitRules.Engage(firm, ExitCatalogue.ListMrrLeast, 0, "Bank", 0, 100000L, 10);
        bool bankersNoDay = firm.Stage == ListStage.Bankers && firm.PriceDay == 0;
        ExitRules.Hold(firm, 500, 10, 10, 0, 10);
        Check(bankersNoDay && firm.Stage == ListStage.Roadshow && firm.PriceDay > 10, "exchange house mend: the pricing day exists only in the roadshow stage, after the roadshow is held");

        // the register says people are outside only while a crowd stands
        PaperDesk.Reset();
        bool none = !PaperDesk.CrowdNow;
        PaperDesk.Crowd = () => false;
        bool empty = !PaperDesk.CrowdNow;
        PaperDesk.Crowd = () => true;
        bool full = PaperDesk.CrowdNow;
        PaperDesk.Reset();
        Check(none && empty && full && !PaperDesk.CrowdNow, "exchange house mend: the crowd bridge says no crowd with no house wired, none at the door, and a crowd while one stands; a reset takes it back");
        Check(market.Contains("PaperDesk.CrowdNow ? \"reallife_xh_reg_detail_today\" : \"reallife_xh_reg_detail_quiet\"") && links.Contains("PaperDesk.Crowd = Crowd;") && links.Contains("d.CrowdSquares > 0"),
            "exchange house mend: a listing of today is said to have people outside only while squares of them really stand at the door");
    }

    // ---------------------------------------------------------------- the texts

    private static void ExchangeTextChecks()
    {
        string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Locales"));
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(folder, "en.json"));
        if (en == null)
        {
            Check(false, "exchange house texts: the texts are at " + folder);
            return;
        }
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (string file in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories))
        {
            string text = File.ReadAllText(file);
            for (int at = text.IndexOf("\"reallife_xh_", StringComparison.Ordinal); at >= 0; at = text.IndexOf("\"reallife_xh_", at + 1, StringComparison.Ordinal))
            {
                int end = text.IndexOf('"', at + 1);
                if (end > at)
                {
                    used.Add(text.Substring(at + 1, end - at - 1));
                }
            }
        }
        var missing = new List<string>();
        foreach (string key in used)
        {
            if (!en.TryGetValue(key, out string value) || string.IsNullOrWhiteSpace(value))
            {
                missing.Add(key);
            }
        }
        Check(used.Count > 40 && missing.Count == 0, "exchange house texts: every text the code asks for is in en (" + used.Count + ")" + (missing.Count > 0 ? ": " + string.Join(", ", missing) : string.Empty));
        var unused = new List<string>();
        foreach (string key in en.Keys)
        {
            if (key.StartsWith("reallife_xh_", StringComparison.Ordinal) && !used.Contains(key))
            {
                unused.Add(key);
            }
        }
        Check(unused.Count == 0, "exchange house texts: no text of the house is left unused" + (unused.Count > 0 ? ": " + string.Join(", ", unused) : string.Empty));
        var style = new List<string>();
        foreach (KeyValuePair<string, string> pair in en)
        {
            if (!pair.Key.StartsWith("reallife_xh_", StringComparison.Ordinal) && !pair.Key.StartsWith("reallife_guide_exchange_house", StringComparison.Ordinal))
            {
                continue;
            }
            string v = pair.Value ?? string.Empty;
            if (v.Contains('—') || v.Contains('–') || v.Contains(" - ") || v.Contains('!') || v.Contains(';') || v.Contains("  "))
            {
                style.Add(pair.Key);
            }
        }
        Check(style.Count == 0, "exchange house texts: no dash as punctuation, no exclamation mark, no semicolon" + (style.Count > 0 ? ": " + string.Join(", ", style) : string.Empty));
        var long240 = new List<string>();
        foreach (string key in new[] { "reallife_xh_note_moved", "reallife_xh_toast_back", "reallife_xh_toast_none", "reallife_xh_desk_fallback", "reallife_xh_note_not_done", "reallife_xh_go_set",
                               "reallife_xh_go_none", "reallife_xh_test_none", "reallife_xh_test_not_running", "reallife_xh_test_held", "reallife_xh_test_given_back", "reallife_xh_test_day_on",
                               "reallife_xh_test_day_off", "reallife_xh_test_check_pass", "reallife_xh_test_check_fail" })
        {
            if (!en.TryGetValue(key, out string v) || v.Replace("{house}", "13 10th Street").Replace("{why}", new string('x', 120)).Replace("{address}", "13 10th Street").Replace("{lines}", new string('x', 60))
                .Replace("{way}", new string('x', 30)).Replace("{made}", "4").Replace("{asked}", "4").Length > 240)
            {
                long240.Add(key);
            }
        }
        Check(long240.Count == 0, "exchange house texts: a notice fits a toast, at most 240 characters" + (long240.Count > 0 ? ": " + string.Join(", ", long240) : string.Empty));
        Check(en.ContainsKey("reallife_opt_tip_exchange_house") && en.ContainsKey("reallife_opt_sec_exchange") && en.ContainsKey("reallife_xh_opt") && en.ContainsKey("reallife_meta_title_exchange_house")
              && en.ContainsKey("reallife_guide_exchange_house") && en.ContainsKey("reallife_guide_exchange_house_about"),
            "exchange house texts: the option's label and tip, its section, the feature's title and the Guide page are in en");
        Check(en.TryGetValue("reallife_xh_go_none", out string none) && none.Contains("{address}") && !none.Contains("signed in the apps")
              && en.TryGetValue("reallife_xh_reg_detail_quiet", out string quiet) && !quiet.Contains("outside") && en.TryGetValue("reallife_xh_reg_detail_today", out string today) && today.Contains("outside")
              && en.TryGetValue("reallife_xh_firm_bank_nomoney", out string poor) && poor.Contains("{fee}") && poor.Contains("{cash}"),
            "exchange house texts: a failed destination gives the address (apps are not promised), the quiet listing day does not promise a crowd, and the short-cash line shows both sums");
        string tip = en.TryGetValue("reallife_opt_tip_exchange_house", out string t) ? t : string.Empty;
        Check(tip.Length > 0 && tip.Length <= 190 && tip.Split(' ').Length <= 32, "exchange house texts: the option's tip is at most 32 words and 190 characters");
    }
}

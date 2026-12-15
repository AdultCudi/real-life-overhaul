using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;

// The cash machines at the banks' doors (Scripts/Economy/Pocket/Atm, flag --pocket with the rest of cash on you): the pure rules (which place is nearest, who stands at a machine,
// which bank charges, the pause of a passer-by, the retry gaps and the gate), a withdrawal with its fee booked or refused as one step, a thousand seeded visits that keep the
// wallet and the pocket honest, and what the sources promise (the one prop, the cull entry, the key arbiter, the walkers' entry, both interfaces' button, the guarded dialogue and the
// texts). Game-free: the wallet is a number of this file's.
internal static partial class Program
{
    private static void AtmChecks()
    {
        AtmNearest();
        AtmReach();
        AtmFee();
        AtmPause();
        AtmGate();
        AtmWall();
        AtmWithdrawals();
        AtmVisits();
        AtmSources();
        AtmTexts();
    }

    // ------------------------------------------------------------------------------------------------- the pure rules

    private static void AtmNearest()
    {
        float[] xs = { 10f, -3f, 40f, 3f }, zs = { 0f, 4f, 40f, 3f };
        bool[] standing = { true, true, true, false };
        Check(AtmRules.Nearest(xs, zs, null, 4, 0f, 0f, 0f) == 3, "atm: the nearest of the places is the one least far on the ground, whether or not a machine stands there");
        Check(AtmRules.Nearest(xs, zs, standing, 4, 0f, 0f, 0f) == 1, "atm: with only the standing ones, the nearest standing one");
        Check(AtmRules.Nearest(xs, zs, standing, 4, 0f, 0f, 4f) == -1 && AtmRules.Nearest(xs, zs, standing, 4, 0f, 0f, 5f) == 1, "atm: a cap leaves out what is further, and the edge itself counts");
        Check(AtmRules.Nearest(xs, zs, null, 0, 0f, 0f, 0f) == -1 && AtmRules.Nearest(new float[0], new float[0], null, 0, 5f, 5f, 100f) == -1, "atm: no place at all is none");
        Check(AtmRules.Nearest(new[] { 7f }, new[] { 7f }, null, 1, 7f, 7f, 0.5f) == 0, "atm: a place under the player's feet is found at any cap");
        float[] tx = { 5f, -5f }, tz = { 0f, 0f };
        Check(AtmRules.Nearest(tx, tz, null, 2, 0f, 0f, 0f) == 0, "atm: two places as far apart as the player give the first, the city's list order, every time");
    }

    // The search for a machine's place starts with a ray square to the bank's wall, so the place is the same in every game: the reader's data of the game's two banks
    // (Vantander Bank, 6 Second Avenue: the wall at +Z of the pavement, the edge normal (0,0,-1), along (1,0,0); Jensen Capital, 17 Fourth Avenue: the wall at -Z).
    private static void AtmWall()
    {
        float vantander = AtmRules.WallBearing(1f, 0f, -1f, 1.28f);   // the ray along (alongZ, -alongX) = -Z sees nothing, the opposite one the wall 1.28 m off
        float jensen = AtmRules.WallBearing(1f, 0f, 0.7f, -1f);
        float eastWall = AtmRules.WallBearing(0f, 1f, 0.6f, 14f);     // the pavement runs along Z, the wall is the nearer one east, the far side's across the street
        Check(Math.Abs(vantander - 0f) < 0.01f && Math.Abs(Math.Abs(jensen) - 180f) < 0.01f && Math.Abs(eastWall - 90f) < 0.01f,
            "atm: the first search ray turns square to the bank's wall (bearing 0 for a wall at +Z, 180 for one at -Z, 90 for one at +X), whichever way the edge's normal points");
        Check(float.IsNaN(AtmRules.WallBearing(1f, 0f, -1f, -1f)) && float.IsNaN(AtmRules.WallBearing(0f, 0f, 1f, 1f)),
            "atm: with no wall seen or no pavement direction the search starts at random as before");
        // The same bearing in both directions of the pavement's edge: the wall is found by its distance, not by the sign of a normal.
        bool same = true;
        for (int a = 0; a < 360; a += 15)
        {
            double r = a * Math.PI / 180.0;
            float ax = (float)Math.Cos(r), az = (float)Math.Sin(r);
            float wallX = az, wallZ = -ax;                         // one side of the pavement
            float b1 = AtmRules.WallBearing(ax, az, 1f, 9f), b2 = AtmRules.WallBearing(-ax, -az, 9f, 1f);
            double want = Math.Atan2(wallX, wallZ) * 180.0 / Math.PI;
            double d1 = Math.Abs(((b1 - want + 540.0) % 360.0) - 180.0), d2 = Math.Abs(((b2 - want + 540.0) % 360.0) - 180.0);
            same &= d1 < 0.05 && d2 < 0.05;
        }
        Check(same, "atm: whichever way the pavement's direction is turned, the first ray is the one that meets the nearer wall");
        string points = ModSource(@"Economy\Pocket\Atm\AtmPoints.cs"), spots = ModSource(@"CityLife\CitySpots.cs");
        // The places along the wall, nearest first: beside the door on the side the help-wanted board leaves, on the other side, then a step further each time. One group of people standing
        // outside all day takes one or two of them, not all: with the two nearest alone no machine came after a load beside the bank, whatever the player did.
        float[] spread = AtmCatalogue.Along;
        bool ordered = spread.Length >= 6 && spread[0] == AtmCatalogue.Aside && spread[1] == -AtmCatalogue.Aside;
        for (int i = 2; i < spread.Length; i++)
        {
            ordered &= Math.Abs(spread[i]) <= 8f && Math.Abs(spread[i]) - Math.Abs(spread[i - 2]) >= 2f * AtmCatalogue.HalfWidth && Math.Sign(spread[i]) == -Math.Sign(spread[i - 1]);
        }
        Check(ordered && points.Contains("for (int i = 0; i < AtmCatalogue.Along.Length; i++)") && points.Contains("along * AtmCatalogue.Along[i]"),
            "atm: the machine's place is looked for beside the door, on its other side, then further along the same wall, each a machine's width or more past the last and none over eight metres away");
        Check(points.Contains("CitySpots.WallBearing(beside, along)") && spots.Contains("float startAngle = float.NaN") && spots.Contains("float.IsNaN(startAngle) ? Random.value * 360f : startAngle"),
            "atm: the machine's search passes the wall's bearing to the shopfront search, which starts at random only without one");
    }

    private static void AtmReach()
    {
        Check(AtmRules.InReach(0f, 0f, 0f, AtmCatalogue.Reach) && AtmRules.InReach(1.4f, 0f, 0f, AtmCatalogue.Reach) && !AtmRules.InReach(1.5f, 0f, 0f, AtmCatalogue.Reach)
              && !AtmRules.InReach(1.1f, 0f, 1.1f, AtmCatalogue.Reach), "atm: the player stands at a machine within the reach on the ground and not at it or past it");
        Check(AtmRules.InReach(0.5f, 1.9f, 0f, AtmCatalogue.Reach) && AtmRules.InReach(0.5f, -1.9f, 0f, AtmCatalogue.Reach) && !AtmRules.InReach(0.5f, 2f, 0f, AtmCatalogue.Reach)
              && !AtmRules.InReach(0.5f, -2f, 0f, AtmCatalogue.Reach), "atm: a machine on another floor of the street (two metres up or down) is not at hand");
    }

    private static void AtmFee()
    {
        Check(!AtmRules.Foreign(false, false) && !AtmRules.Foreign(false, true) && !AtmRules.Foreign(true, true) && AtmRules.Foreign(true, false),
            "atm: only a bank that is not the house bank's charges, and none charges where no house bank is known");
        Check(AtmRules.Fee(true, 3) == 3 && AtmRules.Fee(false, 3) == 0 && AtmRules.Fee(true, 0) == 0 && AtmRules.Fee(true, -4) == 0, "atm: the fee is the figure at a foreign bank, nothing at the house bank, never negative");
        Check(PocketCatalogue.FeeForeign == 3 && PocketCatalogue.DayLimit == 500 && PocketCatalogue.Least == 10 && PocketCatalogue.QuickSmall == 50 && PocketCatalogue.QuickLarge == 200,
            "atm: the figures are the design's: a fee of 3, 500 a day, 10 the least, buttons of 50 and 200");
    }

    private static void AtmPause()
    {
        float low = 1f, high = 0f;
        int same = 0;
        for (int a = 0; a < 2000; a++)
        {
            float r = AtmRules.Roll(a, 7);
            low = Math.Min(low, r);
            high = Math.Max(high, r);
            same += r == AtmRules.Roll(a, 7) ? 1 : 0;
        }
        Check(low >= 0f && high < 1f && high - low > 0.9f && same == 2000, "atm: the roll is between 0 and 1, spread over the whole of it, and the same for the same two numbers every time");
        Check(AtmRules.Roll(1, 2) != AtmRules.Roll(2, 1) || AtmRules.Roll(1, 2) != AtmRules.Roll(1, 3), "atm: the roll differs with its numbers");
        Check(AtmRules.Wait(0f) == AtmCatalogue.WalkerMin && AtmRules.Wait(1f) == AtmCatalogue.WalkerMax && AtmRules.Wait(-3f) == AtmCatalogue.WalkerMin && AtmRules.Wait(9f) == AtmCatalogue.WalkerMax
              && AtmRules.Wait(0.5f) > AtmCatalogue.WalkerMin && AtmRules.Wait(0.5f) < AtmCatalogue.WalkerMax && AtmCatalogue.WalkerMin == 8f && AtmCatalogue.WalkerMax == 14f,
            "atm: a passer-by stands at a machine between 8 and 14 seconds, whatever the roll");
        Check(AtmRules.RetryAfter(0) == AtmCatalogue.RetryEvery && AtmRules.RetryAfter(AtmCatalogue.RetryFast - 1) == AtmCatalogue.RetryEvery && AtmRules.RetryAfter(AtmCatalogue.RetryFast) == AtmCatalogue.RetrySlow
              && AtmRules.RetryAfter(1000) == AtmCatalogue.RetrySlow, "atm: a blocked frontage is asked again quickly at first and slowly after six tries");
    }

    private static void AtmGate()
    {
        Check(AtmRules.Usable(false, 0, false, 0, 0) && AtmRules.Usable(true, 3, false, 0, 0) && !AtmRules.Usable(true, 0, false, 0, 0) && !AtmRules.Usable(false, 5, true, 0, 0)
              && !AtmRules.Usable(true, 5, true, 1, 0),
            "atm: the layer may run while the list is read and when banks stand, and not for a city with no bank or after a fault");
        // Banks in the list are not machines standing: with every bank asked six times and none standing there is no way to take cash out, so the layer stays off until one stands.
        Check(!AtmRules.GivenUp(AtmCatalogue.RetryFast - 1) && AtmRules.GivenUp(AtmCatalogue.RetryFast) && AtmRules.GivenUp(1000) && !AtmRules.GivenUp(0),
            "atm: a bank is given up on after its frontage was asked six times");
        Check(!AtmRules.Usable(true, 1, false, 0, 1) && !AtmRules.Usable(true, 4, false, 0, 4) && AtmRules.Usable(true, 4, false, 0, 3) && AtmRules.Usable(true, 4, false, 1, 4)
              && AtmRules.Usable(true, 1, false, 0, 0),
            "atm: with every bank given up on and no machine standing the layer is off, and it is on again as soon as one bank is not given up or one machine stands");
        string points = ModSource(@"Economy\Pocket\Atm\AtmPoints.cs");
        Check(points.Contains("AtmRules.Usable(_searched, _banks.Count, _failed, _placed, GivenUp)") && points.Contains("AtmRules.GivenUp(_fails[i])"),
            "atm: the points hand the gate their machines standing and the banks given up on");
        // The street's deal leaves the machine's entry out while no machine stands near (and with the option off none does), so no deal is spent on a refused site.
        string cityLife = ModSource(@"CityLife\CityLifeDirector.cs");
        string catalogue = ModSource(@"CityLife\CityCatalogue.cs");
        Check(cityLife.Contains("&& Suits(entry, origin))") && cityLife.Contains("|| !Suits(entry, origin))") && cityLife.Contains("entry.Suits == null || entry.Suits(origin)")
              && catalogue.Contains("Activity = new AtmActivity(), Suits = AtmActivity.Possible")
              && ModSource(@"CityLife\Activities\AtmActivity.cs").Contains("AtmCatalogue.WalkerWithin + CityLifeDirector.FarRing"),
            "atm: the street deals the machine's entry only while a machine stands within reach of the player");
    }

    // ------------------------------------------------------------------------------------------------- a withdrawal and its fee

    private static int _atmFees;
    private static bool _atmChargeFails;

    private static bool AtmCharge(long fee)
    {
        if (_atmChargeFails || _pocketMoney < fee)
        {
            return false;
        }
        _pocketMoney -= fee;
        _atmFees++;
        return true;
    }

    private static void AtmWithdrawals()
    {
        _atmChargeFails = false;
        _atmFees = 0;
        PocketStart(1000f);
        Pocket.Seed();
        long before = Pocket.Carried;
        Withdrawal ok = Pocket.Withdraw(100, 3, AtmCharge);
        Check(ok.Verdict == WithdrawVerdict.Ok && ok.Fee == 3 && Pocket.Carried == before + 100 && _pocketMoney == 997f && _atmFees == 1, "atm: a withdrawal with a fee is given, the pocket grows by the sum and the account pays the fee only");
        Check(Pocket.State.Moves.Count == 2 && Pocket.State.Moves[0].Kind == PocketMoveKind.Withdrawn && Pocket.State.Moves[0].Amount == 100 && Pocket.State.Moves[1].Kind == PocketMoveKind.Fee
              && Pocket.State.Moves[1].Amount == 3, "atm: the sum and the fee are two movements of the Accounts page");
        long pocket = Pocket.Carried;
        long taken = Pocket.State.Taken;
        int moves = Pocket.State.Moves.Count;
        _atmChargeFails = true;
        Withdrawal refused = Pocket.Withdraw(100, 3, AtmCharge);
        Check(refused.Verdict == WithdrawVerdict.Short && Pocket.Carried == pocket && Pocket.State.Taken == taken && Pocket.State.Moves.Count == moves && _pocketMoney == 997f,
            "atm: a fee the account cannot be charged refuses the request as short and changes nothing: not the pocket, the day's sum, the movements or the wallet");
        _atmChargeFails = false;
        Withdrawal none = Pocket.Withdraw(100, 3, null);
        Check(none.Verdict == WithdrawVerdict.Short && Pocket.Carried == pocket && Pocket.State.Moves.Count == moves, "atm: a fee with nobody to book it refuses too, so no machine gives cash for nothing");
        Withdrawal free = Pocket.Withdraw(50, 0, null);
        Check(free.Verdict == WithdrawVerdict.Ok && Pocket.Carried == pocket + 50 && _atmFees == 1, "atm: no fee, nobody asked to book one");
        PocketStop();
        PocketStart(105f);
        Pocket.Seed();   // the pocket takes 80 of the 105
        Withdrawal tight = Pocket.Withdraw(25, 3, AtmCharge);
        Check(tight.Verdict == WithdrawVerdict.Short, "atm: the fee must be in the account that is not already carried: 105 less the 80 on you cannot give 25 and a fee of 3");
        PocketStop();
    }

    // A thousand seeded visits: withdrawals at either kind of bank, put backs, typed sums, a new day now and then, the investors' part held back; every one keeps the books honest.
    private static void AtmVisits()
    {
        var rng = new Random(2026);
        int wrong = 0;
        string first = null;
        for (int run = 0; run < 1000; run++)
        {
            long floor = rng.Next(0, 4) == 0 ? rng.Next(0, 3000) : 0;
            PocketStart(rng.Next(0, 6000), floor);
            _atmChargeFails = false;
            Pocket.Seed();
            float money = _pocketMoney;
            long givenToday = 0;
            long feesPaid = 0;
            long expectPocket = Pocket.Carried;
            for (int step = 0; step < 14; step++)
            {
                if (rng.Next(0, 9) == 0)
                {
                    _pocketDay++;
                    givenToday = 0;
                }
                bool foreign = rng.Next(0, 2) == 0;
                long fee = AtmRules.Fee(foreign, PocketCatalogue.FeeForeign);
                if (rng.Next(0, 3) == 0)
                {
                    long ask = rng.Next(-5, 700);
                    long before = Pocket.Carried;
                    long put = Pocket.Deposit(ask);
                    long expectPut = ask <= 0 || before <= 0 ? 0 : Math.Min(ask, before);
                    expectPocket = before - expectPut;
                    if (put != expectPut || Pocket.Carried != expectPocket || _pocketMoney != money - feesPaid)
                    {
                        wrong++;
                        first = first ?? "run " + run + " put " + ask;
                    }
                    continue;
                }
                long asked = rng.Next(-5, 700);
                long have = Pocket.Carried;
                float walletBefore = _pocketMoney;
                Withdrawal w = Pocket.Withdraw(asked, fee, AtmCharge);
                if (w.Verdict == WithdrawVerdict.Ok)
                {
                    givenToday += asked;
                    feesPaid += fee;
                    expectPocket = have + asked;
                    bool good = Pocket.Carried == expectPocket && _pocketMoney == walletBefore - fee && givenToday <= PocketCatalogue.DayLimit && asked >= PocketCatalogue.Least
                                && Pocket.Carried <= Math.Max(0, (long)_pocketMoney - floor);
                    if (!good)
                    {
                        wrong++;
                        first = first ?? "run " + run + " withdraw " + asked + " fee " + fee;
                    }
                }
                else if (Pocket.Carried != have || _pocketMoney != walletBefore)
                {
                    wrong++;
                    first = first ?? "run " + run + " refused " + asked + " changed something";
                }
            }
            if (_pocketMoney != money - feesPaid)
            {
                wrong++;
                first = first ?? "run " + run + " wallet " + _pocketMoney + " not " + (money - feesPaid);
            }
            PocketStop();
        }
        Check(wrong == 0, "atm: over a thousand seeded visits a withdrawal changes the wallet by its fee alone, a put back changes it by nothing, a refusal changes nothing, the day's limit and the investors' part hold ("
                          + wrong + " wrong" + (first != null ? ", first: " + first : string.Empty) + ")");
        PocketStart(5000f);
        Pocket.Seed();
        long start = Pocket.Carried;
        float walletStart = _pocketMoney;
        bool same = true;
        for (int i = 0; i < 200; i++)
        {
            Withdrawal w = Pocket.Withdraw(10, 0, null);
            long put = Pocket.Deposit(10);
            same = same && w.Verdict == WithdrawVerdict.Ok && put == 10;
            _pocketDay++;
        }
        Check(same && Pocket.Carried == start && _pocketMoney == walletStart, "atm: two hundred days of taking ten and putting ten back leave the pocket and the wallet where they began");
        PocketStop();
    }

    // ------------------------------------------------------------------------------------------------- the sources

    private static void AtmSources()
    {
        string points = ModSource(@"Economy\Pocket\Atm\AtmPoints.cs");
        string machines = ModSource(@"Economy\Pocket\PocketDirector.Machines.cs");
        string dialog = ModSource(@"Economy\Pocket\Atm\AtmDialog.cs");
        string rules = ModSource(@"Economy\Pocket\Atm\AtmRules.cs");
        string game = ModSource(@"Economy\Pocket\PocketGame.cs");
        Check(points.Contains("ModCulling.Add(CullRules.Kind.Atm") && points.Contains("ModCulling.Remove(") && points.Contains("settings is BankSettings") && points.Contains("GameMembers.Fenced(")
              && points.Contains("GameDlc.Open(") && points.Contains("AtmCatalogue.PerTick") && points.Contains("_props.Stand(AtmCatalogue.PropId") && points.Contains("PropLibrary.Settled")
              && points.Contains("CullRules.Kind.Atm") && points.Contains("SolidFootprint") && points.Contains("BankTerms.House"),
            "atm: the machines are read from the city's list a few buildings a second, one to each bank, put up as a prop with a cull entry and a footprint, and charge by the house bank");
        // The game keeps two copies of each building's record, the scene's and its own list's, so the bank's terms are read where the house bank's are. Read off the scene's, no bank was ever the
        // player's own and every machine charged the fee.
        string terms = ModSource(@"Economy\Banking\Loans\BankTerms.cs");
        Check(points.Contains("_settings.Add(Listed(building.building) ?? settings)") && points.Contains("BuildingHelper.SpecialServiceBuildings.TryGetValue(own.Address, out Building listed)")
              && points.Contains("ReferenceEquals(house.Settings, _settings[bank])") && Regex.Matches(terms, "in BuildingHelper\\.SpecialServiceBuildings\\)").Count == 2 && terms.Contains("Settings = settings"),
            "atm: a machine's bank and the player's own are told apart by terms read from the one list, so the own bank's machine is free");
        Check(rules.Contains("public const string PropId = \"atm\";") && File.Exists(System.IO.Path.GetFullPath(System.IO.Path.Combine(BizScripts(), @"..\..\..\..\PropAssets\models\atm\atm.glb")))
              && File.Exists(System.IO.Path.GetFullPath(System.IO.Path.Combine(BizScripts(), @"..\..\..\..\PropAssets\models\atm\atm.json"))),
            "atm: the prop 'atm' is a model of the second bundle: its Blender export and its settings are in PropAssets/models/atm");
        Check(ModSource(@"Jobs\JobProps.cs").Contains("case \"atm\":") && ModSource(@"Performance\CullRules.cs").Contains("Atm,") && ModSource(@"Performance\CullRules.cs").Contains("Kind.Atm, \"Economy/Pocket/Atm/AtmPoints.cs\""),
            "atm: a plain shape stands in for the prop while the bundle lacks it, and the cull inventory names the machines and the file that makes them");
        // nothing a frame: no Update of its own, one second between looks, the panel written when its words change
        Check(!Regex.IsMatch(points, @"void\s+(Update|LateUpdate|FixedUpdate|OnGUI)\s*\(") && !Regex.IsMatch(machines, @"void\s+(Update|LateUpdate|FixedUpdate|OnGUI)\s*\(") && !points.Contains("Physics.")
              && !points.Contains("FindObjectsOfType") && !machines.Contains("FindObjectsOfType") && machines.Contains("if (bank != _panelBank || pocket != _panelPocket)"),
            "atm: the machines have no per-frame code: the panel is written when what it says changes, the street is asked a few places a second");
        Check(machines.Contains("_atmPanel.Buttons(\"reallife_atm_use\", _onUse, true, null, null, false)") && machines.Contains("_keyFrame = Time.frameCount") && machines.Contains("TakesInteractKey")
              && machines.Contains("PanelPlaces.Set(\"cash machine\"") && machines.Contains("UiOpen()") && machines.Contains("Pocket.Active && _atms.InReach"),
            "atm: the game's own panel offers the machine on the game's interact key, hides while a screen has the keys, and only while the layer is on");
        Check(ModSource(@"Jobs\JobDirector.cs").Contains("AtmKey != null && AtmKey()") && ModSource(@"Wiring\Wiring.PocketLinks.cs").Contains("JobDirector.AtmKey = Key")
              && ModSource(@"Wiring\Wiring.PocketLinks.cs").Contains("AtmActivity.Machine = Machine") && ModSource(@"Wiring\Wiring.PocketLinks.cs").Contains("AtmActivity.Machine = null")
              && ModSource(@"Wiring\Wiring.PocketLinks.cs").Contains("JobDirector.AtmKey = null"), "atm: the interact-key arbiter and the walkers' finder are set by the wiring and let go with it");
        string people = ModSource(@"CityLife\Activities\AtmActivity.cs");
        Check(ModSource(@"CityLife\CityCatalogue.cs").Contains("Id = \"atm\", Name = \"reallife_city_name_atm\"") && ModSource(@"CityLife\CityCatalogue.cs").Contains("Activity = new AtmActivity()")
              && people.Contains("AtmRules.Wait(AtmRules.Roll(") && people.Contains("finder == null") && !people.Contains("Random."), "atm: passers-by use the machines: an entry of the city's life, a seeded pause, refused where no machine stands");
        Check(dialog.Contains("Guard.Maker(") && dialog.Contains("Guard.Entry(") && dialog.Contains("Pocket.Withdraw(amount, fee, PocketGame.ChargeFee)") && dialog.Contains("TextBox.Ask(")
              && dialog.Contains("FinanceApp.Whole(text, out int amount)") && dialog.Contains("DialogController.current.ShowEntry(") && !dialog.Contains("SaveGameManager"),
            "atm: the dialogue is guarded, a typed sum goes through the game's text box and the one withdrawal with its fee, and the dialogue never reads the wallet itself");
        Check(game.Contains("BizBooks.Book(-fee, new TransactionInfo(FeeKey), null, null, false, false)") && game.Contains("\"reallife_transaction_atm_fee\"") && game.Contains("reallife_pocket_short_at"),
            "atm: the fee is booked through the one booking call, from the account, and a refused stall names the nearest bank");
        // every caller of a withdrawal with a fee books it, and the tests ask for none
        var callers = new List<string>();
        foreach (string path in Directory.EnumerateFiles(BizScripts(), "*.cs", SearchOption.AllDirectories))
        {
            string text = File.ReadAllText(path);
            foreach (Match m in Regex.Matches(text, @"Pocket\.Withdraw\(([^;]*)\);"))
            {
                string name = System.IO.Path.GetFileName(path);
                bool paid = m.Groups[1].Value.Contains("PocketGame.ChargeFee");
                bool free = m.Groups[1].Value.EndsWith(", 0L", StringComparison.Ordinal) || m.Groups[1].Value.EndsWith(", 0", StringComparison.Ordinal);
                if (!paid && !free)
                {
                    callers.Add(name + " (" + m.Groups[1].Value + ")");
                }
            }
        }
        Check(callers.Count == 0, "atm: every withdrawal in the sources books its fee or has none (" + string.Join(", ", callers) + ")");
        Check(ModSource(@"Ui\Money\BanksBuild.cs").Contains("MoneyAct.FindMachine") && ModSource(@"Ui\Money\BanksLive.Apply.cs").Contains("act == MoneyAct.FindMachine")
              && ModSource(@"Economy\Banking\BankApps\BankApp.cs").Contains("\"reallife_pocket_find\", () => PocketDirector.Instance?.ShowNearest()"),
            "atm: the button that marks the nearest machine is on the Banks page of both interfaces");
        Check(ModSource(@"Economy\Pocket\PocketDirector.Tests.cs").Contains("public void TestOpen()") && ModSource(@"Economy\Pocket\PocketDirector.Tests.cs").Contains("public void TestMark()")
              && ModSource(@"Economy\Pocket\PocketDirector.Tests.cs").Contains("public void TestMachines()") && ModSource(@"Core\RealLifeOverhaulMod.cs").Contains("\"reallife_pocket_test_open\"")
              && ModSource(@"Core\RealLifeOverhaulMod.cs").Contains("\"reallife_pocket_test_mark\"") && ModSource(@"Core\RealLifeOverhaulMod.cs").Contains("\"reallife_pocket_test_machines\"")
              && ModSource(@"Economy\Pocket\PocketGuide.cs").Contains("\"reallife_pocket_test_machines\""), "atm: the three tests of the machines are on the options page and in the feature list");
        // game-free and ungated files: the rules know no game, the machines' files name the wallet only through PocketGame
        Check(!rules.Contains("UnityEngine") && !rules.Contains("SaveGameManager") && !points.Contains("SaveGameManager") && !machines.Contains("SaveGameManager"),
            "atm: the rules are game-free and the machines read the wallet only through the pocket's own game file");
        Check(ModSource(@"Economy\Pocket\PocketDirector.cs").Contains("Machines();") && ModSource(@"Economy\Pocket\PocketDirector.cs").Contains("MachinesStop();") && ModSource(@"Economy\Pocket\PocketDirector.cs").Contains("MachinesGone();")
              && game.Contains("public static bool On => OptionOn && PocketDirector.MachinesOk;"),
            "atm: with the option off the machines come down, and a city with no bank leaves the layer off");
    }

    // ------------------------------------------------------------------------------------------------- the texts

    private static void AtmTexts()
    {
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        var keys = new List<string>();
        foreach (string k in en.Keys)
        {
            if (k.StartsWith("reallife_atm_", StringComparison.Ordinal) || k == "reallife_city_name_atm" || k == "reallife_transaction_atm_fee" || k == "reallife_transaction_atm_fee_label")
            {
                keys.Add(k);
            }
        }
        var needles = new List<string>();
        foreach (string k in keys)
        {
            needles.Add("\"" + k + "\"");
        }
        HashSet<string> found = PocketFound(needles);
        var unused = new List<string>();
        var bad = new List<string>();
        foreach (string k in keys)
        {
            if (!found.Contains("\"" + k + "\"") && k != "reallife_transaction_atm_fee_label")
            {
                unused.Add(k);
            }
            string v = en[k];
            if (v.Contains("!") || v.Contains(";") || v.Contains("—") || v.Contains("–") || v.Contains(" - ") || v.Length > 240)
            {
                bad.Add(k);
            }
        }
        Check(keys.Count >= 35 && unused.Count == 0, "atm: every text of the machines is read somewhere in the sources (" + keys.Count + " texts, unused: " + string.Join(", ", unused) + ")");
        Check(bad.Count == 0, "atm: its texts have no exclamation mark, semicolon or dash and none is over 240 characters (" + string.Join(", ", bad) + ")");
        // the lines that vary: four each, whole keys in the code, every one with the names the code fills
        var holes = new List<string>();
        foreach (string group in new[] { "hello", "taken", "put" })
        {
            for (int i = 0; i < 4; i++)
            {
                string k = "reallife_atm_" + group + "_" + i;
                if (!en.ContainsKey(k))
                {
                    holes.Add(k);
                    continue;
                }
                string need = group == "hello" ? "{bank}" : group == "taken" ? "{amount}" : "{amount}";
                if (!en[k].Contains(need) || (group != "hello" && !en[k].Contains("{pocket}")) || (group == "taken" && !en[k].Contains("{fee}")))
                {
                    holes.Add(k + " lacks its names");
                }
            }
        }
        Check(holes.Count == 0, "atm: each of the three lines that vary has four variants and each says what it must (" + string.Join(", ", holes) + ")");
        string dialog = ModSource(@"Economy\Pocket\Atm\AtmDialog.cs");
        var names = new HashSet<string>();
        foreach (string k in keys)
        {
            foreach (Match m in Regex.Matches(en[k], @"\{([a-z_]+)\}"))
            {
                names.Add(m.Groups[1].Value);
            }
        }
        var unfilled = new List<string>();
        foreach (string n in names)
        {
            if (!dialog.Contains("\"" + n + "\"") && !dialog.Contains(n + " =") && !dialog.Contains("{ " + n + " }") && !ModSource(@"Economy\Pocket\PocketDirector.Machines.cs").Contains("\"" + n + "\"")
                && !ModSource(@"Economy\Pocket\PocketDirector.Tests.cs").Contains("\"" + n + "\""))
            {
                unfilled.Add(n);
            }
        }
        Check(unfilled.Count == 0, "atm: every {name} of the machines' texts is a name the code fills (" + string.Join(", ", unfilled) + ")");
        Check(en.ContainsKey("reallife_transaction_atm_fee") && en.ContainsKey("reallife_transaction_atm_fee_label") && BizLines.Of("reallife_transaction_atm_fee") != BizLine.Unlisted
              && PocketKeys.Of("reallife_transaction_atm_fee") == PocketKind.None, "atm: the fee is a transaction of the mod with its label, no business's line, and it never moves the pocket");
        string guide = en["reallife_guide_economy_pocket"];
        string registered = ModSource(@"Economy\Pocket\PocketGuide.cs");
        var lacking = new List<string>();
        foreach (string f in new[] { "atm_limit", "atm_least", "atm_fee", "atm_small", "atm_large" })
        {
            if (!guide.Contains("{" + f + "}") || !registered.Contains(".Fact(\"" + f + "\""))
            {
                lacking.Add(f);
            }
        }
        Check(lacking.Count == 0 && guide.Contains("<b>Withdraw</b>") && guide.Contains("<b>Deposit</b>") && guide.Contains("<b>Show the nearest cash machine</b>"),
            "atm: the Guide page names the machines' figures and buttons, each filled from the code (" + string.Join(", ", lacking) + ")");
    }
}

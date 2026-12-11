using System;
using System.IO;
using IOPath = System.IO.Path;

// The cleaner's dirt lies only where the mop's click acts, and a floor left with a patch the mop will not take still finishes; the shelf stocker looks
// for its shelf at once and by the clock, never by a count of looks (Scripts/Jobs/DirtRules.cs, DirtReach.cs, JobDirt.cs, ShelfLookRules.cs, JobSites.cs).
internal static partial class Program
{
    private static void JobReach()
    {
        const int side = 12;
        var x = new int[side * side];
        var z = new int[side * side];
        for (int i = 0; i < x.Length; i++)
        {
            x[i] = i % side;
            z[i] = i / side;
        }
        // Cells nobody can mop: a pocket behind a rack (columns 4 and 5, rows 3 to 8) and the first row, which has no walking-mesh target.
        Func<int, bool> pocketed = cell => !(x[cell] >= 4 && x[cell] <= 5 && z[cell] >= 3 && z[cell] <= 8) && z[cell] != 0;
        int pockets = 0;
        for (int i = 0; i < x.Length; i++)
        {
            pockets += pocketed(i) ? 0 : 1;
        }
        bool onlyWorkable = true, repeatable = true, ordered = true, askedOnce = true;
        int differ = 0;
        for (int seed = 1; seed <= 40; seed++)
        {
            var into = new int[40];
            var asks = new int[x.Length];
            int n = RealLifeOverhaul.DirtRules.Pick(x, z, 40, 8, new Random(seed), cell => { asks[cell]++; return pocketed(cell); }, into, out int asked, out int refused);
            var again = new int[40];
            int m = RealLifeOverhaul.DirtRules.Pick(x, z, 40, 8, new Random(seed), pocketed, again, out _, out _);
            onlyWorkable &= n == 40;
            repeatable &= n == m;
            for (int k = 0; k < n; k++)
            {
                onlyWorkable &= pocketed(into[k]);
                repeatable &= into[k] == again[k];
                for (int j = 0; j < k; j++)
                {
                    ordered &= into[j] != into[k];   // a cell once
                }
            }
            for (int i = 0; i < asks.Length; i++)
            {
                askedOnce &= asks[i] <= 1;
            }
            askedOnce &= asked <= RealLifeOverhaul.DirtRules.MostTests && refused <= asked;
            var other = new int[40];
            RealLifeOverhaul.DirtRules.Pick(x, z, 40, 8, new Random(seed + 1000), pocketed, other, out _, out _);
            differ += into[0] != other[0] || into[1] != other[1] ? 1 : 0;
        }
        Check(onlyWorkable, "job reach: the dirt lies only on cells the mop's click can act on, in a floor with a rack's pocket and a row nobody can reach");
        Check(repeatable && ordered, "job reach: the same offer's seed picks the same cells in the same order, a cell once");
        Check(askedOnce, "job reach: each cell is asked about once at most, and no more cells are asked than the bound");
        Check(differ > 20, "job reach: another seed lies the dirt elsewhere (" + differ + " of 40 seeds differ)");
        Check(pockets > 0, "job reach: the test floor has cells out of reach");

        var plain = new int[30];
        int free = RealLifeOverhaul.DirtRules.Pick(x, z, 30, 6, new Random(5), null, plain, out int none, out int nothing);
        Check(free == 30 && none == 0 && nothing == 0, "job reach: a floor whose reach cannot be tested has its dirt anywhere, as before");

        // Too few cells that can be mopped: the pick says so, and the job uses its spills.
        var scant = new int[40];
        int few = RealLifeOverhaul.DirtRules.Pick(x, z, 40, 8, new Random(9), cell => cell < 5, scant, out _, out _);
        Check(few < RealLifeOverhaul.DirtRules.FewestCells, "job reach: a floor with fewer than eight cells to mop is not given dirt (" + few + " found)");

        // A big floor nobody can reach anywhere: bounded, the same, and nothing picked.
        var wide = 40;
        var bx = new int[wide * wide];
        var bz = new int[wide * wide];
        for (int i = 0; i < bx.Length; i++)
        {
            bx[i] = i % wide;
            bz[i] = i / wide;
        }
        int calls = 0;
        int lost = RealLifeOverhaul.DirtRules.Pick(bx, bz, 50, 10, new Random(3), cell => { calls++; return false; }, new int[50], out int bound, out _);
        Check(lost == 0 && calls == bound && calls <= RealLifeOverhaul.DirtRules.MostTests,
            "job reach: a floor of " + bx.Length + " cells nobody can mop costs at most " + RealLifeOverhaul.DirtRules.MostTests + " tests (" + calls + ")");

        // Only a small corner can be mopped: the dirt is all in it.
        var corner = new int[30];
        int inCorner = RealLifeOverhaul.DirtRules.Pick(x, z, 30, 6, new Random(11), cell => x[cell] < 6 && z[cell] < 6 && z[cell] > 0, corner, out _, out _);
        bool all = inCorner >= RealLifeOverhaul.DirtRules.FewestCells;
        for (int k = 0; k < inCorner; k++)
        {
            all &= x[corner[k]] < 6 && z[corner[k]] < 6 && z[corner[k]] > 0;
        }
        Check(all, "job reach: with only a corner of the floor in reach the dirt is all in the corner (" + inCorner + " cells)");

        // The floor counts as done at the game's 100, or nearly with a patch or two the mop would not take and no mopping going on.
        Check(RealLifeOverhaul.DirtRules.Finished(100f, 0, false) && RealLifeOverhaul.DirtRules.Finished(100f, 5, true),
            "job reach: a floor the game reads 100 is done");
        Check(RealLifeOverhaul.DirtRules.Finished(97f, 1, false) && RealLifeOverhaul.DirtRules.Finished(98f, 2, false)
              && !RealLifeOverhaul.DirtRules.Finished(98f, 3, false) && !RealLifeOverhaul.DirtRules.Finished(96f, 1, false)
              && !RealLifeOverhaul.DirtRules.Finished(98f, 1, true) && !RealLifeOverhaul.DirtRules.Finished(90f, 0, false),
            "job reach: a floor at 97 or more with a patch or two left and no mopping going on is done; less clean, more left or mid-mop is not");

        // Source: the job's pieces use the rules, and the game's own click test.
        string scripts = IOPath.GetFullPath(IOPath.Combine(AppContext.BaseDirectory, "../../../../../Assets/Mods/RealLifeOverhaul/Scripts"));
        string dirt = File.ReadAllText(IOPath.Combine(scripts, "Jobs/JobDirt.cs"));
        string reach = File.ReadAllText(IOPath.Combine(scripts, "Jobs/DirtReach.cs"));
        string cleaner = File.ReadAllText(IOPath.Combine(scripts, "Jobs/Kinds/CleanerJob.cs"));
        string lay = MemberText(dirt, "public bool Lay(");
        Check(InOrder(lay, "Plan(Mathf.Max(1, units), dice, Reach(manager, cells), out why)", "Discard();", "return false;", "Adopt();", "Spoil(Mathf.Max(1, units), dice);")
              && MemberText(dirt, "private bool Plan(").Contains("DirtRules.Pick(x, z, cells,") && MemberText(dirt, "private bool Plan(").Contains("reach.CanMop")
              && MemberText(dirt, "private bool Plan(").Contains("picked < DirtRules.FewestCells"),
            "job reach: the dirt is planned on the cells the mop can go to before the game's list is touched, and too few turn the job to its spills");
        string acts = MemberText(reach, "private bool Acts(");
        Check(acts.Contains("cell.GetClosestNavMeshTargetPosition(_from)") && acts.Contains("PlayerHelper.PlayerController.ExistsRoute(target)")
              && acts.Contains("Vector3.SqrMagnitude(target - _from) < Near") && reach.Contains("Near = 0.16f") && reach.Contains("isActiveAndEnabled")
              && MemberText(reach, "private static void Gather(").Contains("GetFloorsParents()"),
            "job reach: a cell is workable by the game's own click test: a navigation target not walled off, the player there or with a whole route to it");
        string floor = MemberText(cleaner, "private void FloorGame(float now)");
        Check(InOrder(floor, "bool done = FloorDone(cleaning);", "if (done && Ctx.Offer.RedoAt > 0 && !_redone)", "if (done)", "_dirt.Clean(1f);", "ReadClean();", "Conclude();")
              && MemberText(cleaner, "private bool FloorDone(").Contains("DirtRules.Finished(_clean, _dirt.Left, cleaning)")
              && MemberText(cleaner, "private void Conclude()").Contains("TotalShare >= 0.999f"),
            "job reach: the cleaner's floor finishes by the rule, takes what the mop left to nothing so the game reads 100, and the whole-work mark still needs the whole floor");

        // The shelf stocker: by the clock, not by a count of looks.
        Check(RealLifeOverhaul.ShelfLookRules.Gap(0f) == 0f && RealLifeOverhaul.ShelfLookRules.Gap(1.9f) == 0f && RealLifeOverhaul.ShelfLookRules.Gap(2f) == 1f
              && RealLifeOverhaul.ShelfLookRules.Gap(30f) == 1f && RealLifeOverhaul.ShelfLookRules.Apart(0.5f, 1.8f) == 1.8f && RealLifeOverhaul.ShelfLookRules.Apart(2f, 1.8f) == 0f
              && !RealLifeOverhaul.ShelfLookRules.GiveUp(11.9f) && RealLifeOverhaul.ShelfLookRules.GiveUp(12f),
            "stocker look: a look on every job tick for the first two seconds, one a second after, the shelf spacing dropped at two seconds, the round called off at twelve");
        // A shop whose walking mesh is ready only at some second: the old count (five looks, 4.6 s) called the job off for any later than that.
        foreach (float ready in new[] { 0f, 0.2f, 1.7f, 4.7f, 8f, 11f })
        {
            float t = 0f, nextLook = 0f;
            bool found = false, off = false;
            int looks = 0;
            for (; t < 40f && !found && !off; t += 0.2f)
            {
                if (t < nextLook)
                {
                    continue;
                }
                looks++;
                nextLook = t + RealLifeOverhaul.ShelfLookRules.Gap(t);
                found = t >= ready;
                off = !found && RealLifeOverhaul.ShelfLookRules.GiveUp(t);
            }
            Check(found && !off && looks <= 24, "stocker look: a shop whose walking mesh is ready at " + ready.ToString("0.0") + " s has its shelf at the first look after (" + looks + " looks)");
        }
        {
            float t = 0f, nextLook = 0f;
            bool off = false;
            int looks = 0;
            for (; t < 40f && !off; t += 0.2f)
            {
                if (t < nextLook)
                {
                    continue;
                }
                looks++;
                nextLook = t + RealLifeOverhaul.ShelfLookRules.Gap(t);
                off = RealLifeOverhaul.ShelfLookRules.GiveUp(t);
            }
            Check(off && t > 11.9f && looks <= 24, "stocker look: a shop with no shelf to walk to is called off after about twelve seconds and " + looks + " looks, not one a frame");
        }
        bool permutation = true, same = true, apartSeeds = true;
        var order = new int[64];
        var order2 = new int[64];
        for (int count = 0; count <= 40; count += 5)
        {
            int taken = RealLifeOverhaul.ShelfLookRules.Order(order, count, new Random(RealLifeOverhaul.ShelfLookRules.Seed(77, 2)));
            RealLifeOverhaul.ShelfLookRules.Order(order2, count, new Random(RealLifeOverhaul.ShelfLookRules.Seed(77, 2)));
            var seen = new bool[64];
            for (int i = 0; i < count; i++)
            {
                permutation &= order[i] >= 0 && order[i] < count && !seen[order[i]];
                seen[order[i]] = true;
                same &= order[i] == order2[i];
            }
            permutation &= taken == count;
        }
        for (int box = 0; box < 5; box++)
        {
            apartSeeds &= RealLifeOverhaul.ShelfLookRules.Seed(77, box) != RealLifeOverhaul.ShelfLookRules.Seed(77, box + 1);
        }
        Check(permutation && same && apartSeeds, "stocker look: each shelf is in the order once, an order the offer's seed fixes");
        // A shop with more shelves than a look tries: the looks that follow take the next lot, so every shelf is tried in the end, each once a round.
        bool covered = true, startsRight = RealLifeOverhaul.ShelfLookRules.Start(10, 3, 24) == 0 && RealLifeOverhaul.ShelfLookRules.Start(40, 0, 24) == 0
                       && RealLifeOverhaul.ShelfLookRules.Start(40, 1, 24) == 24 && RealLifeOverhaul.ShelfLookRules.Start(40, 2, 24) == 8
                       && RealLifeOverhaul.ShelfLookRules.Start(0, 5, 24) == 0;
        for (int shelves = 25; shelves <= 60; shelves += 7)
        {
            var tried = new bool[shelves];
            for (int look = 0; look < 3; look++)
            {
                int start = RealLifeOverhaul.ShelfLookRules.Start(shelves, look, 24);
                for (int i = 0; i < 24; i++)
                {
                    tried[(start + i) % shelves] = true;
                }
            }
            for (int i = 0; i < shelves; i++)
            {
                covered &= tried[i];
            }
        }
        Check(startsRight && covered, "stocker look: a look tries at most twenty-four shelves and the next look the next lot, so a shop of sixty shelves is covered in three");
        string stocker = File.ReadAllText(IOPath.Combine(scripts, "Jobs/Kinds/StockerJob.cs"));
        string sites = File.ReadAllText(IOPath.Combine(scripts, "Jobs/JobSites.cs"));
        string carry = MemberText(stocker, "protected override bool OnBegin(");
        Check(stocker.Contains("_nextTry = _lookFrom;") && !stocker.Contains("now + 0.6f") && !stocker.Contains("_nextTry = now + 1f;") && !stocker.Contains("++_tries >= 5")
              && InOrder(stocker, "_lookFrom = Time.unscaledTime;", "_nextTry = _lookFrom;", "ToShelf(true);") && carry.Contains("_seed = Ctx.Offer.Seed != 0u"),
            "stocker look: the first look is made as the player comes in, timed in real seconds from it, with the offer's seed");
        string spot = MemberText(sites, "public static bool ShelfSpot(");
        Check(spot.Contains("ShopFloor.ListShelves()") && spot.Contains("ShelfLookRules.Order(_shelfOrder, listed, dice)")
              && spot.Contains("ShelfLookRules.Start(placed, look, Attempts)") && !spot.Contains("RandomShelf(")
              && spot.Contains("tally.NoMesh++") && spot.Contains("tally.OtherStorey++") && spot.Contains("tally.Crowded++") && spot.Contains("tally.NoPath++"),
            "stocker look: a look tries each shelf once, at most twenty-four, and counts what each failed");
        string shelf = MemberText(stocker, "private void ToShelf(bool inside)");
        Check(InOrder(shelf, "float since = real - _lookFrom;", "ShelfLookRules.Gap(since)", "ShelfLookRules.Apart(since, ShelvesApart)", "_tries++;",
                  "Ctx.Logger?.Info(\"Jobs: stocker: no shelf of \"", "_tally.Describe()", "if (ShelfLookRules.GiveUp(since))", "Ctx.Say(\"reallife_job_stocker_no_shelf\", 8f);"),
            "stocker look: every failed look says which test failed in the log, and the round is called off by seconds");
        string floorText = File.ReadAllText(IOPath.Combine(scripts, "Crime/ShopFloor.cs"));
        Check(floorText.Contains("public static bool RandomShelf(out Vector3 standAt, out Vector3 shelf, out bool covered, out string itemName)"),
            "stocker look: the theft and incident scenes keep their random shelf");
    }
}

using System.Collections.Generic;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Population;

// A business of the player's that has not been opened, or is closed, gets no review and no follower from the city's pools (Scripts/Social/Flare/City):
// its visits never happened. The business's shut state is read from the game's registration into the population's table every day.
internal static partial class Program
{
    private static void FlareShutReviews()
    {
        // the same city twice, the busiest grocer of the first one shut before its day is worked: it is reviewed in the control and not in the shut run
        FlareResidentRig control = FlareShutRig(false, out int b0);
        FlareResidentRig shut = FlareShutRig(true, out int b1);
        Check(b0 >= 0 && b0 == b1 && control.C.ReviewCount[b0] + control.C.ReviewDue[b0] > 0,
            "flare shut business: the open business of the control city is reviewed (" + (b0 >= 0 ? control.C.ReviewCount[b0] + " reviews, " + control.C.ReviewDue[b0] + " visits carried" : "none found") + ")");
        Check(b1 >= 0 && shut.C.ReviewCount[b1] == 0 && shut.C.ReviewDue[b1] == 0 && shut.C.RatingCount[b1] == 0,
            "flare shut business: the same business shut gets no review, carries no visits towards one and has no rating");
        PopulationState s = shut.S;
        Check(b1 >= 0 && !FlareCityRules.Visited(s.Businesses, b1) && s.Businesses.Visits[b1] > 0 && FlareCityRules.Sells(s.Businesses, b1),
            "flare shut business: it still sells by the pools (its takings are the economy's own) and is only not visited for Flare");
        int rows = 0;
        for (int b = 0; b < s.Businesses.Count; b++)
        {
            rows += s.Businesses.Shut[b] ? 1 : 0;
        }
        Check(rows == 1, "flare shut business: only the one made shut is shut (" + rows + ")");
        Check(FlareCityRules.VisitFollows(shut.C, s, shut.Sim.Demand, b1, s.Day, 3) == 0, "flare shut business: no resident starts to follow it from visits");

        // the day's seed carries the game's state into the table, and a business seen again as open is reviewed again
        List<BusinessSeed> seeds = control.Seeds;
        int at = -1;
        for (int i = 0; i < seeds.Count && at < 0; i++)
        {
            at = control.S.BusinessOfKey(PopulationState.KeyOf(seeds[i].Street, seeds[i].Number)) is int row && row == b0 ? i : -1;
        }
        Check(at >= 0, "flare shut business: the busiest grocer has a seed to work with");
        if (at >= 0)
        {
            BusinessSeed seed = seeds[at];
            seed.Shut = true;
            seeds[at] = seed;
            LabourRules.Setup(control.S, seeds);
            Check(control.S.Businesses.Shut[b0], "flare shut business: a shut seed makes the table's row shut");
            seed.Shut = false;
            seeds[at] = seed;
            LabourRules.Setup(control.S, seeds);
            Check(!control.S.Businesses.Shut[b0], "flare shut business: the same seed read open the next day makes it visited again");
        }

        // a session guest's business closed is shut too: the same test, whoever owns it
        BusinessTable table = shut.S.Businesses;
        byte owned = table.Owner[b1];
        table.Owner[b1] = (byte)RealLifeOverhaul.Population.Owner.Guest;
        bool guestShut = table.Shut[b1] && !FlareCityRules.Visited(table, b1);
        table.Shut[b1] = false;
        bool guestOpen = FlareCityRules.Visited(table, b1);
        table.Owner[b1] = owned;
        table.Shut[b1] = true;
        Check(owned != (byte)RealLifeOverhaul.Population.Owner.Guest && guestShut && guestOpen, "flare shut business: a guest's business that is shut is not visited either, and is visited again once it is open");

        // the game side: the player's own business is read as shut by the game's closed state and the customer draw's own requirement test, a guest's by its synced closed state
        string game = ModSource(@"Population\PopulationGame.cs");
        string read = MemberText(game, "public static void ReadSeeds(");
        string shutTest = MemberText(game, "private static bool ShutToCustomers(");
        Check(read.Contains("Shut = owner == Owner.Player ? ShutToCustomers(reg) : owner == Owner.Guest && reg.temporarilyClosed") && shutTest.Contains("reg.temporarilyClosed") && shutTest.Contains("AreAllRequirementsMet(reg)"),
            "flare shut business: the seed's shut flag is the player's own business closed or with a requirement unmet, a session guest's business closed, read from the game's registration");
        string pass = ModSource(@"Social\Flare\City\FlareCityPass.cs"), rules = ModSource(@"Social\Flare\City\FlareCityRules.Reviews.cs");
        Check(MemberText(pass, "private void Visits(").Contains("FlareCityRules.Visited(s.Businesses, b)") && MemberText(rules, "public static int Reviews(").Contains("!Visited(bt, b)")
              && MemberText(rules, "public static int VisitFollows(").Contains("!Visited(s.Businesses, b)"),
            "flare shut business: the day's pass, the review rule and the follow rule all ask whether the business was visited");
    }

    private static FlareResidentRig FlareShutRig(bool shut, out int b0)
    {
        var rig = new FlareResidentRig();
        rig.Sim = PopulationMade(42, out rig.S, out rig.Seeds);
        rig.C = new FlareCityState();
        rig.Pass = new FlareCityPass();
        b0 = FlareResidentShop(rig.S, Spend.Groceries);
        if (b0 >= 0)
        {
            rig.S.Businesses.Shut[b0] = shut;
        }
        FlareResidentInputs(rig, 2000, (int)FlareTier.Local);
        rig.Pass.Begin(rig.C, rig.S, rig.Sim.Demand, rig.S.Day);
        rig.Pass.RunAll();
        return rig;
    }
}

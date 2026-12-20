using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using RealLifeOverhaul.Pets;
using RealLifeOverhaul.Ui;

// Pets (Scripts/Pets, run with --pets): the kinds and their models in the bundle, the needs (the same over any run of hours), what each act does and refuses, what an animal does
// next, a day, an illness and whole lives, the vet's bill and the policy, what is on offer, the home and its landlord, the show and its ring, the counter and the rivals, the
// people round the player, the save (old saves, a newer line, names that try to break a record, a culture with decimal commas), the joints and the walk against the modelling
// script's own table, the pages and every button, the sources and the texts. Every rule here is the shipped one, called as the director calls it. The time they do not live
// through, an age that stands still, the home that is theirs and what is had only once are in PetChecks.Time.cs.
internal static partial class Program
{
    private static void Pets()
    {
        PetKindChecks();
        PetNeedChecks();
        PetActChecks();
        PetWishChecks();
        PetLifeChecks();
        PetVetChecks();
        PetOfferChecks();
        PetHomeChecks();
        PetShowChecks();
        PetCounterChecks();
        PetPeopleChecks();
        PetStoreChecks();
        PetRigChecks();
        PetPoseChecks();
        PetWaitChecks();
        PetAgelessChecks();
        PetOwnHomeChecks();
        PetOnceChecks();
        PetThingsChecks();
        PetPageChecks();
        PetShownChecks();
        PetSourceChecks();
        PetTextChecks();
    }

    private static PetRecord PetOne(int kind, int a = 1, int b = 5)
    {
        return new PetRecord { Id = 1, Kind = kind, Name = "Pip", Born = 100, Adopted = 160, LifeDays = 700, TraitA = a, TraitB = b, LastCheck = 160, LastTouch = 160 };
    }

    // ---- the kinds and the bundle

    private static void PetKindChecks()
    {
        Check(PetCatalogue.Kinds.Length == PetCatalogue.KindCount && PetCatalogue.Kinds.Select(k => k.Id).Distinct().Count() == PetCatalogue.KindCount,
            "pets kinds: nine kinds, each with a name of its own");
        Check(PetCatalogue.Kinds.Count(k => k.Species == PetSpecies.Dog) == 3 && PetCatalogue.Kinds.Count(k => k.Species == PetSpecies.Cat) == 3
              && PetCatalogue.Kinds.Any(k => k.Species == PetSpecies.Hamster) && PetCatalogue.Kinds.Count(k => k.Species == PetSpecies.Bird) == 2,
                  "pets kinds: three dogs, three cats, a hamster and two birds");
        Check(PetCatalogue.Traits.Length == 8 && PetCatalogue.Traits.Select(t => t.Id).Distinct().Count() == 8, "pets kinds: eight traits");
        using JsonDocument contents = JsonDocument.Parse(File.ReadAllText(PropFile(@"contents\reallife_props_pets.json")).TrimStart('\uFEFF'));
        var props = new Dictionary<string, JsonElement>();
        foreach (JsonElement p in contents.RootElement.GetProperty("props").EnumerateArray())
        {
            props[p.GetProperty("id").GetString()] = p;
        }
        int triangles = contents.RootElement.GetProperty("triangles").GetInt32();
        Check(triangles > 20000 && triangles <= contents.RootElement.GetProperty("triangle_limit").GetInt32(), "pets bundle: its triangles stay within its limit (" + triangles + ")");
        foreach (PetKindDef k in PetCatalogue.Kinds)
        {
            PetRigDef rig = PetRig.Of(k.Rig);
            bool there = props.TryGetValue(k.Model, out JsonElement model);
            Check(rig != null && there && model.TryGetProperty("bones", out JsonElement bones) && bones.GetInt32() == PetRig.Names(rig).Length,
                "pets bundle: the " + k.Id + " has its model with the bones its joints are worked out for");
            Check(k.LifeMin > 0 && k.LifeMax > k.LifeMin && k.Food > 0 && k.Fun > 0 && k.VetFee > 0 && k.Speed > 0f && k.Shelter + k.Shop > 0, "pets kinds: the " + k.Id
                + "'s figures are whole");
        }
        // Every thing the code puts in the world is in the bundle, and the bundle holds nothing that is never put there.
        string code = string.Concat(Directory.GetFiles(System.IO.Path.GetDirectoryName(ModPath(@"Pets\PetDirector.cs")), "*.cs").Select(File.ReadAllText));
        var named = new SortedSet<string>(Regex.Matches(code, "\"(pet_[a-z_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Where(id => props.ContainsKey(id)
            || id.StartsWith("pet_dog", StringComparison.Ordinal)
            || id.StartsWith("pet_cat", StringComparison.Ordinal)), StringComparer.Ordinal);
        Check(named.SetEquals(props.Keys), "pets bundle: what the code puts in the world is what the bundle holds ("
            + string.Join(", ", props.Keys.Except(named).Concat(named.Except(props.Keys)).Take(5)) + ")");
        string shipped = System.IO.Path.GetFullPath(System.IO.Path.Combine(DesignLocales, @"..\Bundles\reallife_props_pets"));
        Check(File.Exists(shipped) && new FileInfo(shipped).Length == contents.RootElement.GetProperty("bytes").GetInt64()
              && Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(shipped))).Equals(contents.RootElement.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase),
            "pets bundle: the file that ships is the one its contents list was written for");
    }

    // ---- the needs

    private static void PetNeedChecks()
    {
        bool same = true;
        for (int n = 0; n < 600; n++)
        {
            int kind = n % PetCatalogue.KindCount, a = n % 8, b = (n / 8 + 1 + a) % 8;
            int from = 1000 + PetRules.Roll(5, n, 1, 0, 5000), whole = 1 + PetRules.Roll(5, n, 2, 0, 90);
            PetRecord once = PetOne(kind, a, b), steps = PetOne(kind, a, b);
            once.Toys = steps.Toys = n % 4;
            PetRules.Run(once, from, from + whole);
            for (int h = 0; h < whole;)
            {
                int step = Math.Min(whole - h, 1 + PetRules.Roll(5, n, 3 + h, 0, 9));
                PetRules.Run(steps, from + h, from + h + step);
                h += step;
            }
            same &= once.Food == steps.Food && once.Fun == steps.Fun && once.Coat == steps.Coat && once.Mess == steps.Mess;
        }
        Check(same, "pets needs: a run of hours gives the same in one go (a time skip) as hour by hour");
        foreach (PetKindDef d in PetCatalogue.Kinds)
        {
            PetRecord p = PetOne(Array.IndexOf(PetCatalogue.Kinds, d), 5, 7);
            int hungry = -1, starving = -1, dirty = -1;
            for (int h = 1; h <= 120; h++)
            {
                PetRules.Run(p, 4799 + h, 4800 + h);
                hungry = hungry < 0 && p.Food < PetCatalogue.HungryBelow ? h : hungry;
                starving = starving < 0 && p.Food < PetCatalogue.FoodStarving ? h : starving;
                dirty = dirty < 0 && p.Mess >= PetCatalogue.CleanBelow ? h : dirty;
            }
            Check(hungry >= 3 && hungry <= 12 && starving > 24 && starving < 96, "pets needs: the " + d.Id + " will take a meal after " + hungry
                + " hours, and one meal a day keeps it from starving (" + starving + " hours)");
            Check(dirty >= 10 && dirty <= 30, "pets needs: the " + d.Id + "'s place wants cleaning about once a day (" + dirty + " hours)");
        }
        PetRecord back = PetOne(0);
        PetRules.Run(back, 500, 480);
        Check(back.Food == 100 && back.Mess == 0, "pets needs: a clock that went back takes nothing");
        PetRecord dull = PetOne(0), toys = PetOne(0);
        toys.Toys = 3;
        PetRules.Run(dull, 0, 20);
        PetRules.Run(toys, 0, 20);
        Check(toys.Fun > dull.Fun && toys.Food == dull.Food, "pets needs: toys keep an animal amused for longer");
        PetRecord well = PetOne(0), bad = PetOne(0);
        bad.Food = bad.Fun = 0;
        bad.Mess = 100;
        bad.Health = 20;
        bad.Ill = (int)PetIllness.Serious;
        Check(PetRules.MoodTier(PetRules.Mood(well)) == 3 && PetRules.Mood(bad) == 0 && PetRules.MoodTier(0) == 0,
            "pets needs: a cared for animal is happy, a neglected and ill one miserable");
        Check(PetRules.Neglected(bad) && !PetRules.Neglected(well), "pets needs: hunger and filth are neglect");
    }

    // ---- what the player does

    private static void PetActChecks()
    {
        PetRecord dog = PetOne(PetCatalogue.Retriever);
        Check(PetRules.Do(dog, PetAct.Feed, 200, 4800, true) == PetResult.NotHungry, "pets care: a full animal is not fed");
        dog.Food = 40;
        Check(PetRules.Do(dog, PetAct.Feed, 200, 4800, false) == PetResult.NoFood && dog.Food == 40, "pets care: with an empty cupboard nothing is eaten");
        dog.Carer = 2;
        Check(PetRules.Do(dog, PetAct.Feed, 200, 4800, true) == PetResult.Done && dog.Food == PetCatalogue.FeedFills && dog.Bond > 0 && dog.Carer == 0 && dog.LastFed == 200,
            "pets care: a meal fills it, brings the two closer and is noted as the player's");
        dog.Fun = 50;
        int bond = dog.Bond;
        Check(PetRules.Do(dog, PetAct.Play, 200, 4800, false) == PetResult.Done && dog.Fun == 50 + PetCatalogue.PlayGives && dog.Bond > bond, "pets care: play amuses it");
        dog.Fun = 100;
        Check(PetRules.Do(dog, PetAct.Play, 200, 4800, false) == PetResult.NotBored, "pets care: an animal that has had its fun does not want more");
        dog.Coat = 30;
        Check(PetRules.Do(dog, PetAct.Groom, 200, 4800, false) == PetResult.Done && dog.Coat == 100 && dog.LastGroom == 200
            && PetRules.Do(dog, PetAct.Groom, 200, 4800, false) == PetResult.CoatFine,
            "pets care: grooming does the coat once, and a fine coat needs none");
        dog.Mess = 60;
        Check(PetRules.Do(dog, PetAct.Clean, 200, 4800, false) == PetResult.Done && dog.Mess == 0 && PetRules.Do(dog, PetAct.Clean, 200, 4800, false) == PetResult.NothingToClean,
            "pets care: a clean-up clears the mess");
        int sessions = 0;
        while (dog.Training < PetCatalogue.TrainMax && sessions < 60)
        {
            dog.Fun = dog.Food = 100;
            sessions += PetRules.Do(dog, PetAct.Train, 200, 4800, false) == PetResult.Done ? 1 : 100;
        }
        Check(sessions >= 12 && sessions <= 20, "pets care: a dog learns all its tricks in " + sessions + " lessons");
        dog.Fun = 5;
        Check(PetRules.Do(dog, PetAct.Train, 200, 4800, false) == PetResult.Tired, "pets care: a tired dog learns nothing");
        Check(PetRules.Do(PetOne(PetCatalogue.Tabby), PetAct.Train, 200, 4800, false) == PetResult.CannotTrain && PetRules.Trainable(PetCatalogue.Kind(PetCatalogue.Parrot))
              && !PetRules.Trainable(PetCatalogue.Kind(PetCatalogue.Budgie)), "pets care: dogs and the parrot learn tricks, a cat does not");
        PetRecord ill = PetOne(0);
        ill.Ill = (int)PetIllness.Serious;
        ill.Fun = 10;
        Check(PetRules.Do(ill, PetAct.Play, 200, 4800, false) == PetResult.Ill && PetRules.Do(ill, PetAct.Train, 200, 4800, false) == PetResult.Ill
            && PetRules.Do(ill, PetAct.Stroke, 200, 4800, false) == PetResult.Done,
            "pets care: a seriously ill animal is stroked and fed, not played with");
        // The panel's pages: every act an animal has is on one of the two, none twice on a page.
        bool all = true, twice = false;
        foreach (PetKindDef d in PetCatalogue.Kinds)
        {
            foreach (int mess in new[] { 0, 50 })
            {
                var seen = new List<PetAct>();
                for (int page = 0; page < 2; page++)
                {
                    var here = new List<PetAct>();
                    for (int slot = 0; slot < 3; slot++)
                    {
                        PetAct act = PetRules.Action(d, mess, page, slot);
                        twice |= act != PetAct.None && here.Contains(act);
                        here.Add(act);
                    }
                    seen.AddRange(here);
                }
                all &= seen.Contains(PetAct.Feed) && seen.Contains(PetAct.Play) && seen.Contains(PetAct.Clean) && (!PetRules.Groomable(d) || seen.Contains(PetAct.Groom))
                       && (!PetRules.Trainable(d) || seen.Contains(PetAct.Train)) && (!PetRules.Walkable(d) || seen.Contains(PetAct.Walk))
                           && (mess == 0 || PetRules.Action(d, mess, 0, 2) == PetAct.Clean);
            }
        }
        Check(all && !twice, "pets care: the panel's two pages hold every act of every kind, and a mess puts the clean-up on the first");
        // The walk.
        PetRecord walk = PetOne(0);
        walk.Fun = 20;
        walk.Mess = 60;
        PetRules.Walked(walk, PetCatalogue.WalkPart - 1, 200);
        Check(walk.Fun == 20 && walk.Walks == 0, "pets walk: a few steps are no walk");
        PetRules.Walked(walk, PetCatalogue.WalkMetres, 200);
        Check(walk.Fun == 20 + PetCatalogue.WalkFun && walk.Mess == 0 && walk.Walks == 1 && walk.Metres == PetCatalogue.WalkMetres && walk.LastWalk == 200
            && walk.Bond > 0, "pets walk: a whole walk gives its fun, its bond and a clean home");
        PetRecord half = PetOne(0);
        half.Fun = 20;
        PetRules.Walked(half, PetCatalogue.WalkMetres / 2, 200);
        Check(half.Fun > 20 && half.Fun < walk.Fun, "pets walk: half a walk gives half");
        // The game saved in the middle of a walk, at any metre of it: the walk gives what it gives in one piece.
        bool savedSame = true;
        foreach (int whole in new[] { PetCatalogue.WalkPart, 180, PetCatalogue.WalkMetres, 700 })
        {
            for (int at = 0; at <= whole; at += 7)
            {
                PetRecord one = PetOne(0), two = PetOne(0);
                one.Fun = two.Fun = 20;
                one.Mess = two.Mess = 90;
                one.Food = two.Food = 50;
                one.Health = two.Health = 60;
                PetRules.Walked(one, whole, 200);
                PetRules.Walked(two, at, 200);
                PetRules.Walked(two, whole, 200, at);
                savedSame &= one.Fun == two.Fun && Math.Abs(one.Mess - two.Mess) <= 1 && one.Food == two.Food && one.Health == two.Health && one.Bond == two.Bond
                             && one.Walks == 1 && two.Walks == 1 && one.Metres == whole && two.Metres == whole;
            }
        }
        Check(savedSame, "pets walk: a walk the game was saved in gives what it gives in one piece, with every metre on the record");
        // What the others of the home do keeps an animal well, and is neither the player's bond with it nor a walk of theirs.
        PetRecord fed = PetOne(0, 1, 5), led = PetOne(0);
        fed.Bond = led.Bond = 300;
        fed.Food = 30;
        led.Fun = 20;
        led.Mess = 60;
        Check(PetRules.Do(fed, PetAct.Feed, 200, 4800, true, 1) == PetResult.Done && fed.Food == PetCatalogue.FeedFills && fed.Carer == 1 && fed.LastTouch == 200 && fed.Bond == 300,
            "pets care: a meal from the partner fills it, is noted as theirs and builds no bond with the player");
        PetRules.Walked(led, PetCatalogue.WalkMetres, 200, 0, 2);
        Check(led.Fun == 20 + PetCatalogue.WalkFun && led.Mess == 0 && led.LastWalk == 200 && led.Bond == 300 && led.Walks == 0 && led.Metres == 0 && led.Carer == 0,
            "pets walk: a walk with the staff does a dog the same good, and is not among its walks with the player");
        for (int d = 201; d <= 230; d++)
        {
            fed.Food = 30;
            PetRules.Do(fed, PetAct.Feed, d, d * 24 + PetCatalogue.CarerFeedHour, true, 1);
            PetRules.Day(fed, d, 60, 9, true);
        }
        Check(fed.Bond == 300, "pets care: looked after by others for a month, the bond with the player neither grows nor fades");
        PetRecord glad = PetOne(0), small = PetOne(0), quiet = PetOne(0);
        glad.Fun = small.Fun = quiet.Fun = 40;
        PetRules.Company(glad, PetRules.HelpChild);
        PetRules.Company(small, PetRules.YoungChild | PetRules.HelpPartner);
        PetRules.Company(quiet, PetRules.HelpPartner | PetRules.HelpStaff | PetRules.HelpMate);
        Check(glad.Fun == 40 + PetCatalogue.ChildFun && small.Fun == glad.Fun && quiet.Fun == 40 && glad.Bond == 0 && small.Bond == 0,
            "pets care: a child at home, however small, is a little fun a day for an animal, and no bond of the player's");
        Check(PetRules.Welcome(PetRules.HelpPartner | PetRules.AnyChild, 0) == 1 && PetRules.Welcome(PetRules.YoungChild, 0) == 2 && PetRules.Welcome(PetRules.HelpChild, 0) == 2
              && PetRules.Welcome(PetRules.YoungChild | PetRules.HelpMate, PetRules.ToldKids) == 3 && PetRules.Welcome(PetRules.HelpMate, PetRules.ToldRoommates) == 0
              && PetRules.Welcome(PetRules.HelpStaff, 0) == 0,
            "pets care: the partner has a word about every animal that comes, the children, small ones too, and a roommate once each");
        int meetings = Enumerable.Range(0, 1000).Count(i => PetRules.Meet(3, 1, i, 0)), stops = Enumerable.Range(0, 1000).Count(i => PetRules.Stop(3, 1, i));
        Check(Math.Abs(meetings - PetCatalogue.MeetChance * 10) < 80 && stops > 600 && stops < 800, "pets walk: about " + meetings / 10
            + " of 100 chances are a meeting, and the dog stops at " + stops / 10 + " of 100 places");
        // The bond.
        PetRecord loyal = PetOne(0, 4, 0), shy = PetOne(0, 3, 6);
        Check(PetRules.Gain(loyal, 9) > PetRules.Gain(shy, 9) && PetRules.Gain(shy, 1) == 1 && PetRules.BondLevel(0) == 0 && PetRules.BondLevel(PetCatalogue.BondMax) == 4,
            "pets care: a loyal animal is won sooner than a shy one");
        PetRecord alone = PetOne(0, 1, 5);
        alone.Bond = 100;
        for (int d = 161; d <= 180; d++)
        {
            alone.Food = 80;
            PetRules.Day(alone, d, 60, 9, true);
        }
        Check(alone.Bond < 100 && alone.Bond > 40, "pets care: left alone for weeks it grows apart, slowly (" + alone.Bond + " of 100)");
    }

    // ---- what it does next, left to itself

    private static void PetWishChecks()
    {
        bool cage = true, night = true, hungry = true, ill = true;
        for (int hour = 0; hour < 24; hour++)
        {
            for (int roll = 0; roll < 1000; roll += 111)
            {
                cage &= PetRules.Wish(PetOne(PetCatalogue.Hamster), hour, true, roll) == PetWish.Stay && PetRules.Wish(PetOne(PetCatalogue.Parrot), hour, true, roll) == PetWish.Stay;
                night &= (hour >= 6 && hour < 22) || PetRules.Wish(PetOne(0), hour, true, roll) == PetWish.Rest;
                PetRecord empty = PetOne(0), sick = PetOne(0);
                empty.Food = 10;
                sick.Ill = (int)PetIllness.Serious;
                hungry &= PetRules.Wish(empty, hour, true, roll) == PetWish.Eat;
                ill &= PetRules.Wish(sick, hour, true, roll) == PetWish.Rest;
            }
        }
        Check(cage && night && hungry && ill, "pets at home: a caged animal stays, all sleep at night, a hungry one waits at its bowl and an ill one rests");
        int Comes(PetRecord p) => Enumerable.Range(0, 1000).Count(r => PetRules.Wish(p, 12, true, r) == PetWish.Come);
        PetRecord loyal = PetOne(0, 4, 2), lazy = PetOne(0, 6, 1), shy = PetOne(0, 3, 6), friend = PetOne(0, 4, 2);
        friend.Bond = PetCatalogue.BondMax;
        Check(Comes(loyal) > Comes(lazy) && Comes(friend) > Comes(loyal) && Comes(lazy) > 0, "pets at home: a loyal one comes to the player more than a lazy one, and a devoted one most ("
            + Comes(friend) + " of 1000 looks)");
        Check(PetRules.Wish(shy, 12, true, 1) == PetWish.Hide && PetRules.Wish(shy, 12, false, 999) != PetWish.Hide, "pets at home: a shy one keeps away from somebody it does not know yet");
        PetRecord toy = PetOne(0, 0, 5);
        toy.Toys = 1;
        toy.Fun = 40;
        Check(Enumerable.Range(0, 1000).Any(r => PetRules.Wish(toy, 12, false, r) == PetWish.Play)
            && !Enumerable.Range(0, 1000).Any(r => PetRules.Wish(PetOne(0, 0, 5), 12, false, r) == PetWish.Play),
            "pets at home: it plays by itself only with a toy");
    }

    // ---- a day, an illness and whole lives

    private static void PetLifeChecks()
    {
        const int year = 60;
        PetRecord one = PetOne(0), two = PetOne(0);
        bool same = true;
        for (int d = 161; d < 400; d++)
        {
            same &= PetRules.Day(one, d, year, 77, false) == PetRules.Day(two, d, year, 77, false);
        }
        Check(same && one.Health == two.Health && one.Ill == two.Ill, "pets life: a day is the same on every machine and after every load");
        int ended = 0, early = 0, warned = 0, illnesses = 0, lives = 0;
        for (int n = 0; n < 240; n++)
        {
            var save = new PetSave { Seed = 1000 + n * 7 };
            PetOffer offer = PetRules.Offer(save.Seed, false, n, 0, year);
            PetRecord p = PetRules.Arrive(save, offer, "Pip", 200, year);
            int tells = 0;
            for (int d = 201; d < 200 + 40 * year; d++)
            {
                p.Food = 80;
                p.Mess = 10;
                p.LastTouch = d;
                PetDay e = PetRules.Day(p, d, year, save.Seed, false);
                illnesses += (e & PetDay.FellIll) != 0 ? 1 : 0;
                tells += (e & PetDay.Warned) != 0 ? 1 : 0;
                if (PetRules.CheckDue(p, d, year) || (p.Ill != 0 && d - p.IllSince >= 1))
                {
                    PetRules.Treat(p, d, year);
                }
                if ((e & PetDay.Died) != 0)
                {
                    ended++;
                    early += PetRules.AgeDays(p, d) < p.LifeDays ? 1 : 0;
                    warned += tells == 2 ? 1 : 0;
                    break;
                }
            }
            lives++;
        }
        Check(ended == lives && early == 0, "pets life: an animal seen to lives its whole life and dies of age alone (" + ended + " of " + lives + ")");
        Check(warned >= lives * 9 / 10, "pets life: its age is told twice before the end (" + warned + " of " + lives + ")");
        Check(illnesses > lives && illnesses < lives * 20, "pets life: it falls ill now and then (" + (illnesses / (float)lives).ToString("0.0", CultureInfo.InvariantCulture)
            + " times in a life)");
        // An illness nobody sees to.
        PetRecord sick = PetOne(0);
        sick.Ill = (int)PetIllness.Mild;
        sick.IllSince = 200;
        int serious = -1, died = -1;
        for (int d = 201; d < 240 && died < 0; d++)
        {
            PetDay e = PetRules.Day(sick, d, year, 5, false);
            serious = (e & PetDay.TurnedSerious) != 0 ? d - 200 : serious;
            died = (e & PetDay.Died) != 0 ? d - 200 : died;
        }
        Check(serious == PetCatalogue.IllSeriousDays && died >= PetCatalogue.IllGraveDays, "pets life: an illness left alone grows serious after " + serious
            + " days and may end its life after " + died);
        PetRecord cured = PetOne(0);
        cured.Ill = (int)PetIllness.Serious;
        cured.IllSince = 190;
        cured.Health = 20;
        PetRules.Treat(cured, 200, year);
        Check(cured.Ill == 0 && cured.IllSince == 0 && cured.Health == 45 && PetRules.CheckIn(cured, 200, year) == year && cured.JabsUntil == 200 + year,
            "pets life: the vet cures it, and the next check is a year on");
        // Never grows old: the whole feature's option, and one animal's own.
        PetRecord ageless = PetOne(0), own = PetOne(0);
        own.Ageless = true;
        ageless.Ill = (int)PetIllness.Serious;
        ageless.IllSince = 160;
        bool kept = true;
        for (int d = 161; d < 3000; d++)
        {
            own.Food = 80;
            own.LastTouch = d;
            if (own.Ill != 0)
            {
                PetRules.Treat(own, d, year);
            }
            kept &= (PetRules.Day(ageless, d, year, 5, true) & PetDay.Died) == 0 && (PetRules.Day(own, d, year, 5, false) & (PetDay.Died | PetDay.Warned)) == 0;
        }
        Check(kept, "pets life: with the option nothing ends a life, and an animal set to stay as it is never grows old");
        Check(PetRules.Stage(PetOne(0), 110, year) == 0 && PetRules.Stage(PetOne(0), 300, year) == 1 && PetRules.Stage(PetOne(0), 700, year) == 2,
            "pets life: young, grown and old by its own life's length");
    }

    // ---- the vet and the policy

    private static void PetVetChecks()
    {
        const int year = 60;
        PetRecord p = PetOne(PetCatalogue.Retriever);
        p.JabsUntil = 300;
        PetRules.Bill(p, 200, out int check, out int jab, out int cure);
        Check(check == 70 && jab == 0 && cure == 0, "pets vet: a check costs the kind's fee");
        PetRules.Bill(p, 300, out check, out jab, out cure);
        Check(jab == 45, "pets vet: the jabs are on the bill when they are due");
        p.Ill = (int)PetIllness.Serious;
        PetRules.Bill(p, 200, out check, out jab, out cure);
        Check(check == 140 && cure == PetCatalogue.CureSerious, "pets vet: a serious illness costs more");
        Check(!PetRules.CheckDue(PetOne(0), 160 + year - 1, year) && PetRules.CheckDue(PetOne(0), 160 + year, year) && PetRules.CheckIn(PetOne(0), 160 + year - 1, year) == 1,
            "pets vet: the check is due a year after the last");
        // The policy: worked by hand. Basic: 60 of 100 over the first 40, the cure alone; full: 85 of 100 over the first 20, all of it.
        Check(PetRules.VetClaim(1, 140, 45, 160, 0, 100, 195, 200) == 72, "pets cover: basic pays 60% of the cure over its first 40: 72 of 160");
        Check(PetRules.VetClaim(2, 140, 45, 160, 0, 100, 195, 200) == 276, "pets cover: full pays 85% of the whole bill over its first 20: 276 of 345");
        Check(PetRules.VetClaim(1, 70, 45, 0, 0, 100, 0, 200) == 0 && PetRules.VetClaim(2, 70, 45, 0, 0, 100, 0, 200) == 80,
            "pets cover: the yearly check and the jabs are full cover's alone");
        Check(PetRules.VetClaim(2, 70, 0, 160, 0, 198, 197, 202) == 42 && PetRules.VetClaim(1, 70, 0, 160, 0, 198, 197, 202) == 0,
            "pets cover: an illness that began before the policy is not covered");
        Check(PetRules.VetClaim(2, 70, 0, 160, 0, 199, 201, 201) == 0 && PetRules.VetClaim(0, 70, 0, 160, 0, 0, 0, 200) == 0,
            "pets cover: nothing in its first days, nothing with no policy");
        Check(PetRules.VetClaim(1, 0, 0, 160, PetCatalogue.PlanCap[1] - 10, 100, 195, 200) == 10 && PetRules.VetClaim(1, 0, 0, 160, PetCatalogue.PlanCap[1] + 500, 100, 195, 200) == 0,
            "pets cover: never over the year's limit");
        bool within = true;
        for (int i = 0; i < 4000; i++)
        {
            int c = PetRules.Roll(1, i, 1, 0, 400), j = PetRules.Roll(1, i, 2, 0, 100), q = PetRules.Roll(1, i, 3, 0, 900), plan = 1 + i % 2;
            int pays = PetRules.VetClaim(plan, c, j, q, PetRules.Roll(1, i, 4, 0, 9000), 100, 190, 200);
            within &= pays >= 0 && pays <= c + j + q;
        }
        Check(within, "pets cover: never less than nothing, never more than the bill");
        Check(PetRules.Premium(1, 3, 1) == 12 * 2 + 18 && PetRules.Premium(2, 1, 0) == 24 && PetRules.Premium(0, 3, 0) == 0 && PetRules.Premium(3, 3, 0) == 0,
            "pets cover: the premium is per animal, an old one half as much again");
        // Over a life the full policy is no way to earn: with the illnesses of an ordinary life it pays back less than it takes and the bills cost. Each animal really ages, to
        // the day its span is over (the last one is counted out before it starts, so no rule can make the life an endless one), and every illness is cured on its day.
        long paidIn = 0, paidOut = 0, bills = 0;
        int whole = 0;
        for (int n = 0; n < 120; n++)
        {
            var save = new PetSave { Seed = 50 + n };
            PetRecord a = PetRules.Arrive(save, new PetOffer { Kind = n % 6, AgeDays = 70, Seed = n * 31 + 5, Price = 100 }, "Pip", 200, year);
            int yearPaid = 0, end = a.Born + a.LifeDays;
            bool alive = true;
            for (int d = 201; d < end && alive; d++)
            {
                a.Food = 80;
                a.LastTouch = d;
                alive = (PetRules.Day(a, d, year, save.Seed, false) & PetDay.Died) == 0;
                yearPaid = d % year == 0 ? 0 : yearPaid;
                paidIn += d % 5 == 0 ? PetRules.Premium(2, 1, PetRules.Senior(a, d) ? 1 : 0) : 0;   // a month of five days
                if (a.Ill != 0 || PetRules.CheckDue(a, d, year))
                {
                    PetRules.Bill(a, d, out int c, out int j, out int q);
                    int pays = PetRules.VetClaim(2, c, j, q, yearPaid, 190, a.IllSince, d);
                    yearPaid += pays;
                    paidOut += pays;
                    bills += c + j + q;
                    PetRules.Treat(a, d, year);
                }
            }
            whole += alive && PetRules.AgeDays(a, end) == a.LifeDays ? 1 : 0;
        }
        Check(whole == 120, "pets cover: each of those lives is lived to its last day, its old age with it (" + whole + " of 120)");
        Check(paidOut < paidIn && paidOut > paidIn / 12 && paidOut < bills, "pets cover: over whole lives it pays back " + paidOut + " of " + paidIn + " taken, on bills of " + bills);
    }

    // ---- what is on offer

    private static void PetOfferChecks()
    {
        const int year = 60;
        var shelter = new HashSet<int>();
        var shop = new HashSet<int>();
        bool good = true, same = true, room = true;
        for (int week = 0; week < 400; week++)
        {
            for (int slot = 0; slot < PetRules.OffersShop; slot++)
            {
                PetOffer a = PetRules.Offer(31, false, week, slot, year), b = PetRules.Offer(31, true, week, slot, year), again = PetRules.Offer(31, true, week, slot, year);
                same &= b.Kind == again.Kind && b.Seed == again.Seed && b.AgeDays == again.AgeDays && b.Male == again.Male;
                if (slot < PetRules.OffersShelter)
                {
                    shelter.Add(a.Kind);
                    good &= a.Price == PetCatalogue.Kind(a.Kind).Shelter && a.Price > 0 && a.AgeDays >= 20;
                }
                shop.Add(b.Kind);
                good &= b.Price == PetCatalogue.Kind(b.Kind).Shop && b.Price > 0 && b.AgeDays >= 20 && b.AgeDays < year;
                var s = new PetSave { Seed = 31 };
                PetRecord p = PetRules.Arrive(s, a, "  ", 500, year);
                room &= p.LifeDays - PetRules.AgeDays(p, 500) >= year && p.Name.Length > 0 && p.TraitA != p.TraitB && s.Pets.Count == 1 && s.NextId == p.Id + 1;
            }
        }
        Check(good && same, "pets offers: the same for the whole week on every machine, at their own prices, the shop's young");
        Check(shelter.Count == PetCatalogue.KindCount - 1 && !shelter.Contains(PetCatalogue.Parrot) && shop.Count == PetCatalogue.KindCount,
            "pets offers: every kind turns up in time, a parrot only in the shop");
        Check(room, "pets offers: an animal taken home has a year or more with the player, a name and two natures");
        var taken = new PetSave();
        PetRules.OfferTake(taken, false, 9, 1);
        PetRules.OfferTake(taken, true, 9, 2);
        Check(PetRules.OfferGone(taken, false, 9, 1) && PetRules.OfferGone(taken, true, 9, 2) && !PetRules.OfferGone(taken, true, 9, 1) && !PetRules.OfferGone(taken, false, 10, 1),
            "pets offers: one taken home is gone for the week");
        PetRules.OfferTake(taken, false, 10, 0);
        Check(!PetRules.OfferGone(taken, false, 10, 1) && PetRules.OfferGone(taken, false, 10, 0), "pets offers: a new week starts with none taken");
        Check(PetRules.Clean("  Mr. \t Pip\n ") == "Mr.  Pip" && PetRules.Clean(new string('x', 60)).Length == PetRules.NameMost && PetRules.Clean(null).Length == 0,
            "pets offers: a typed name is cleaned and kept short");
    }

    // ---- the home

    private static void PetHomeChecks()
    {
        Check(PetRules.Capacity(20) == 2 && PetRules.Capacity(0) == PetRules.Capacity(PetCatalogue.SqmUnknown) && PetRules.Capacity(5000) == PetCatalogue.UnitsMost
            && PetRules.Capacity(110) > PetRules.Capacity(30),
            "pets home: a studio holds a dog or two small animals, a large home more");
        int none = 0, dogs = 0;
        for (int i = 0; i < 4000; i++)
        {
            int l = PetRules.Landlord(i, "Elm Street", i % 90, false);
            none += l == 2 ? 1 : 0;
            dogs += l == 1 ? 1 : 0;
        }
        Check(Math.Abs(none / 40 - PetCatalogue.HomeNoneChance) <= 3 && Math.Abs(dogs / 40 - PetCatalogue.HomeNoDogsChance) <= 3 && PetRules.Landlord(5, "Elm Street", 3, true) == 0
              && PetRules.Landlord(5, "Elm Street", 3, false) == PetRules.Landlord(5, "Elm Street", 3, false), "pets home: some landlords allow no animal (" + none / 40
                  + " of 100), some no dog (" + dogs / 40 + "), an owned home has none");
        Check(PetRules.Allowed(1, PetSpecies.Cat) && !PetRules.Allowed(1, PetSpecies.Dog) && !PetRules.Allowed(2, PetSpecies.Hamster), "pets home: no dogs means no dogs alone");
        var s = new PetSave();
        Check(PetRules.CanTake(s, 0, 0, 90, true, false) == PetRefusal.Off && PetRules.CanTake(s, 0, 0, 90, false, true) == PetRefusal.Guest
            && PetRules.CanTake(s, 0, 1, 90, false, false) == PetRefusal.Landlord
              && PetRules.CanTake(s, 0, 0, 90, false, false) == PetRefusal.None, "pets home: refused while it is off, for a guest of a Going Public session and by the landlord");
        s.Pets.Add(PetOne(0));
        Check(PetRules.CanTake(s, 1, 0, 30, false, false) == PetRefusal.NoRoom, "pets home: a full home takes no more");
        for (int i = 0; i < 3; i++)
        {
            s.Pets.Add(PetOne(PetCatalogue.Hamster));
        }
        Check(PetRules.CanTake(s, PetCatalogue.Hamster, 0, 5000, false, false) == PetRefusal.Full, "pets home: four animals at the most");
        var first = new PetSave();
        PetRules.Extras(first, 0, false, 120f, out int kit, out int deposit);
        Check(kit == PetCatalogue.KitPrice[(int)PetSpecies.Dog] && deposit == 120 * PetCatalogue.DepositDays, "pets home: the first animal comes with its things and the landlord's deposit");
        first.Pets.Add(PetOne(0));
        PetRules.Extras(first, 1, false, 120f, out kit, out deposit);
        PetRules.Extras(first, PetCatalogue.Tabby, true, 120f, out int catKit, out int owned);
        Check(kit == 0 && deposit == 0 && catKit == PetCatalogue.KitPrice[(int)PetSpecies.Cat]
            && owned == 0, "pets home: the second dog needs no new things, a cat its own, and an owned home no deposit");
        Check(PetRules.LandlordFee(1, PetSpecies.Dog, 100f) == 100 * PetCatalogue.LandlordFeeDays && PetRules.LandlordFee(1, PetSpecies.Cat, 100f) == 0
            && PetRules.LandlordFee(0, PetSpecies.Dog, 100f) == 0, "pets home: a landlord charges only for an animal that is not allowed");
    }

    // ---- the show

    private static void PetShowChecks()
    {
        bool next = true;
        for (int d = 1; d < 400; d++)
        {
            int n = PetRules.NextShow(d);
            next &= n >= d && n - d < PetCatalogue.ShowEvery && PetRules.ShowOn(n) && Enumerable.Range(d, n - d).All(x => !PetRules.ShowOn(x));
        }
        Check(next, "pets show: the next show is the first on or after the day");
        int on = PetRules.NextShow(200), early = PetCatalogue.ShowHour - 1;
        Check(PetRules.ShowDay(on, early, 0) == on && PetRules.ShowDay(on, early, on) == on + PetCatalogue.ShowEvery && PetRules.ShowDay(on, PetCatalogue.ShowHour, 0) == on + PetCatalogue.ShowEvery
              && PetRules.ShowDay(on, early, on - PetCatalogue.ShowEvery) == on && PetRules.ShowDay(on - 1, early, 0) == on,
            "pets show: one entry a show: once a dog was judged the next that can be entered is the next show's, not today's again");
        PetRecord champion = PetOne(PetCatalogue.Shepherd), pet = PetOne(PetCatalogue.Terrier);
        champion.Training = 100;
        champion.Bond = 900;
        champion.Coat = 100;
        pet.Training = PetCatalogue.ShowTrainLeast;
        pet.Bond = 150;
        pet.Coat = 60;
        int won = 0, petWon = 0, petPlaced = 0, tycoon = 0;
        bool sane = true;
        for (int i = 0; i < 400; i++)
        {
            int day = PetCatalogue.ShowDayOfCycle + i * PetCatalogue.ShowEvery;
            champion.LastGroom = day;
            ShowResult a = PetRules.Show(champion, day, 40 + i, 7), b = PetRules.Show(pet, day, 40 + i, 7), alone = PetRules.Show(pet, day, 40 + i);
            won += a.Place == 1 ? 1 : 0;
            petWon += b.Place == 1 ? 1 : 0;
            petPlaced += b.Place <= 3 ? 1 : 0;
            tycoon += b.Winner >= 0 ? 1 : 0;
            sane &= b.Place >= 1 && b.Place <= PetCatalogue.ShowField + 1 && alone.Place <= b.Place && alone.Winner < 0 && b.Trophy == (b.Place == 1)
                    && b.Prize == (b.Place < PetCatalogue.ShowPrize.Length ? PetCatalogue.ShowPrize[b.Place] : 0) && a.Score > b.Score;
        }
        Check(sane, "pets show: the ring's places, prizes and trophies agree, and tycoons out of business have no dog in it");
        Check(won > 360 && petWon < 40 && petPlaced < 120 && tycoon > 60, "pets show: a trained, groomed and devoted dog wins (" + won + " of 400), one just ready to enter seldom ("
            + petWon + "), and the tycoons' dogs win their share (" + tycoon + ")");
        pet.Training--;
        Check(!PetRules.CanEnter(pet, 400, 60, out PetRefusalShow why) && why == PetRefusalShow.Untrained && !PetRules.CanEnter(PetOne(PetCatalogue.Ginger), 400, 60, out why)
            && why == PetRefusalShow.NotADog,
            "pets show: an untrained dog and a cat are told why they cannot enter");
        champion.Ill = 1;
        Check(!PetRules.CanEnter(champion, 400, 60, out why) && why == PetRefusalShow.Unwell, "pets show: nor an ill one");
        PetRecord puppy = PetOne(0);
        puppy.Training = 80;
        Check(!PetRules.CanEnter(puppy, 120, 60, out why) && why == PetRefusalShow.TooYoung && PetRules.CanEnter(puppy, 200, 60, out why), "pets show: nor a puppy");
    }

    // ---- the counter and the rivals

    private static void PetCounterChecks()
    {
        PetRules.Counter(0, 5000, 100, 0, 1, 10, out int goods, out int stock, out int groom, out int animals);
        Check(goods + stock + groom + animals == 0, "pets counter: none, nothing");
        PetRules.Counter(3, 0, 100, 0, 1, 10, out goods, out stock, out groom, out animals);
        Check(goods + stock + groom + animals == 0, "pets counter: a shop that was shut sells nothing at its counter either");
        long[] net = new long[4];
        bool rising = true, less = true;
        for (int day = 1; day <= 100; day++)
        {
            for (int level = 1; level <= 3; level++)
            {
                PetRules.Counter(level, 2000, 100, 0, 1, day, out goods, out stock, out groom, out animals);
                net[level] += goods + groom + animals - stock;
                rising &= (level >= PetCatalogue.CounterGroomLevel) == groom > 0 && (level >= PetCatalogue.CounterAnimalLevel) == animals > 0 && stock < goods;
                PetRules.Counter(level, 2000, 100, 2, 1, day, out int cutGoods, out int cutStock, out int cutGroom, out int cutAnimals);
                less &= cutGoods + cutGroom + cutAnimals < goods + groom + animals && cutStock <= stock;
            }
        }
        int[] payback = new int[4];
        long before = 0;
        for (int level = 1; level <= 3; level++)
        {
            payback[level] = (int)(PetCatalogue.CounterCost[level] * 100L / Math.Max(1, net[level] - before));
            before = net[level];
        }
        Check(rising && less && net[1] > 0 && net[2] > net[1] && net[3] > net[2],
            "pets counter: each level earns more, grooming from the second, animals at the third, and rivals who sell the same take their part");
        Check(payback.Skip(1).All(p => p >= 15 && p <= 120), "pets counter: in a shop that takes 2,000 a day its levels pay for themselves in " + string.Join(", ", payback.Skip(1))
            + " days");
        Check(PetRules.CounterShop("ba:businesstype_giftshop") && PetRules.CounterShop("businesstype_supermarket") && !PetRules.CounterShop("ba:businesstype_lawfirm")
            && !PetRules.CounterShop(null), "pets counter: it fits the shops it is for");
        bool two = true, range = true;
        for (int seed = 0; seed < 500; seed++)
        {
            two &= Enumerable.Range(0, 3).Count(t => PetRules.RivalSells(seed, t)) == 2 && !PetRules.RivalSells(seed, 3) && !PetRules.RivalSells(seed, -1);
            int love = PetRules.DistrictLove(seed, "Midtown");
            range &= love >= PetCatalogue.CounterLoveFrom && love <= PetCatalogue.CounterLoveTo && love == PetRules.DistrictLove(seed, "Midtown");
        }
        Check(two, "pets rivals: two of the three tycoons sell pet goods in every save");
        Check(range, "pets counter: a district's love of animals is its own for the whole save");
    }

    // ---- the people round the player

    private static void PetPeopleChecks()
    {
        Check(PetRules.Helper(15, 15) == 1 && PetRules.Helper(14, 15) == 2 && PetRules.Helper(12, 15) == 3 && PetRules.Helper(8, 15) == 4 && PetRules.Helper(15, 8) == 4
            && PetRules.Helper(1, 14) == 0 && PetRules.Helper(0, 15) == 0,
            "pets people: the partner sees to them first, then the staff, the roommate, a child, and only who is at home and allowed");
        int[] minds = new int[3];
        for (int i = 0; i < 3000; i++)
        {
            minds[PetRules.Attitude(8, i, PetSpecies.Dog) + 1]++;
        }
        Check(minds.All(m => m > 300) && minds[2] > minds[0], "pets people: most are glad of an animal, some mind (" + minds[0] / 30 + " of 100)");
        var s = new PetSave { Seed = 3, RemarkDay = 100 };
        PetRecord noisy = PetOne(0, 7, 0);
        s.Pets.Add(noisy);
        Check(PetRules.Remark(s, 100 + PetCatalogue.HomeReactionDays - 1) == 0, "pets people: the home does not remark every day");
        noisy.Mess = 90;
        Check(PetRules.Remark(s, 100 + PetCatalogue.HomeReactionDays) == 1, "pets people: a filthy place is remarked on");
        noisy.Mess = 0;
        Check(Enumerable.Range(200, 60).Any(d => PetRules.Remark(s, d) == 2), "pets people: and a noisy animal");
        int[] walkers = new int[PetCatalogue.KindCount];
        for (int i = 0; i < 900; i++)
        {
            walkers[PetRules.CityKind(i, i % 2)]++;
        }
        Check(walkers[0] > 150 && walkers[1] > 150 && walkers[2] > 100 && walkers.Skip(3).Sum() == 0, "pets city: the people's dogs are of all three kinds");
        int[] hits = new int[8];
        for (int i = 0; i < 8000; i++)
        {
            hits[PetRules.Roll(9, i, 3, i % 7, 8)]++;
        }
        Check(hits.All(h => h > 850 && h < 1150), "pets draws: a draw from the save's seed is even");
    }

    // ---- the save

    private static void PetStoreChecks()
    {
        var s = new PetSave
        {
            Seed = 12345, LastDay = 400, LastStamp = 9611, NextId = 9, Meals = 14, Due = 10, DueDay = 401, Plan = 2, PlanSince = 300, PlanDue = 405, PlanMissed = 1, PlanYear = 6,
                PlanPaid = 321, ShowDay = 412,
            ShowPet = 3, ShowLast = 392, ShowPlace = 2, Trophies = 1, CounterPlace = "Main Street~4", CounterLevel = 2, CounterDay = 399, CounterTotal = 48210, CounterGroomDay = 400,
                CounterGrooms = 2, Helpers = 5,
            Deposit = 360, Told = 49, RemarkDay = 390, Metres = 9120, Lost = 1, OfferWeek = 57, OfferTaken = 514, LandlordDay = 380, HomePlace = "Elm%20Street~31"
        };
        var p = new PetRecord
        {
            Id = 3, Kind = 2, Name = "Žofka|;^% 狗🐶", Male = true, Born = -20, Adopted = 150, LifeDays = 720, TraitA = 4, TraitB = 7, Food = 61, Fun = 52, Coat = 43, Mess = 34, Health = 75,
                Bond = 516, Training = 67,
            Ill = 1, IllSince = 398, LastCheck = 350, JabsUntil = 410, LastFed = 399, LastPlay = 398, LastGroom = 397, LastWalk = 396, LastTouch = 395, Walks = 31, Metres = 9001, Toys = 2,
                Ageless = true, Shows = 4,
            Wins = 2, Carer = 3, WarnedOld = 1, Ate = 9580, Stroked = 9591
        };
        s.Pets.Add(p);
        s.Pets.Add(new PetRecord { Id = 5, Kind = 8, Name = "Pip", TraitA = 0, TraitB = 1, LifeDays = 900 });
        s.Memories.Add(new PetMemory { Name = "Otto;", Kind = 1, Born = 5, Died = 320, Bond = 901, Wins = 3, Cause = 2 });
        s.Claims.Add(new PetClaim { Name = "Pip|", Day = 377, Bill = 300, Paid = 156 });
        string line = PetStore.Write(s);
        PetSave back = PetStore.Read(line, out int version);
        Check(version == PetStore.Version && back != null && PetStore.Write(back) == line, "pets save: a line read and written is the same line");
        bool every = true;
        string missed = string.Empty;
        foreach (System.Reflection.FieldInfo f in typeof(PetRecord).GetFields())
        {
            bool equal = Equals(f.GetValue(p), f.GetValue(back.Pets[0]));
            missed += equal ? string.Empty : " " + f.Name;
            every &= equal;
        }
        foreach (System.Reflection.FieldInfo f in typeof(PetSave).GetFields().Where(x => x.FieldType.IsValueType || x.FieldType == typeof(string)))
        {
            bool equal = Equals(f.GetValue(s), f.GetValue(back));
            missed += equal ? string.Empty : " " + f.Name;
            every &= equal;
        }
        Check(every && back.Memories.Count == 1 && back.Memories[0].Name == "Otto;" && back.Memories[0].Cause == 2 && back.Claims.Count == 1 && back.Claims[0].Paid == 156,
            "pets save: every field comes back, a name with the line's own signs too" + missed);
        string[] record = line.Substring(line.IndexOf("^p:", StringComparison.Ordinal) + 3).Split('^')[0].Split(';')[0].Split('|');
        Check(record.Length == PetStore.PetFields && Uri.UnescapeDataString(record[PetStore.NameAt]) == p.Name, "pets save: a pet's name is its 34th field");
        CultureInfo was = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            Check(PetStore.Write(PetStore.Read(line, out _)) == line, "pets save: the same under a culture with decimal commas");
            Thread.CurrentThread.CurrentCulture = new CultureInfo("ar-SA");
            Check(PetStore.Write(PetStore.Read(line, out _)) == line, "pets save: ...and one with other digits and signs");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = was;
        }
        // Old saves, newer ones and broken ones.
        const string first = "v=1^h:77|400|9610|4|9|0|0|17|380|900|0|120|7|57|0|0^p:3|0|1|200|260|750|0|4|80|70|90|10|100|300|40|0|0|380|440|400|399|398|397|400|5|900|1|0|0|0|0|0|9600|"
            + "Biscuit^i:1|390|405|0|6|60^s:0|0|392|0|4^c:0|0|0||0|0^k:398|100|36|Biscuit";
        PetSave early = PetStore.Read(first, out version);
        Check(version == 1 && early != null && early.Pets.Count == 1 && early.Pets[0].Name == "Biscuit" && early.Pets[0].Ate == 9600 && early.Pets[0].Stroked == 0
              && early.HomePlace.Length == 0 && PetStore.Write(early) == first.Replace("|Biscuit^i:", "|Biscuit|0^i:"),
            "pets save: a line of the first release is read whole, with no home kept and no stroke yet, and written with the new field after the name");
        Check(PetStore.Load(null, out _) == null && PetStore.Load(new Dictionary<string, string>(), out _) == null && PetStore.Read("", out _) == null
            && PetStore.Read("rubbish", out _) == null, "pets save: a save from before has no pets and no fault");
        string newer = line.Replace("v=1", "v=2") + "^z:of|a|later|version";
        int at = newer.IndexOf(';', newer.IndexOf("^p:", StringComparison.Ordinal));
        newer = newer.Substring(0, at) + "|77|more" + newer.Substring(at);
        PetSave later = PetStore.Read(newer, out version);
        Check(version == 2 && later.Pets.Count == 2 && later.Pets[0].Name == p.Name && later.Meals == 14, "pets save: a newer version's added fields and parts are passed over");
        PetSave cut = PetStore.Read(line.Substring(0, line.IndexOf("^m:", StringComparison.Ordinal) - 4), out _);
        Check(cut != null && cut.Pets.Count >= 1 && cut.Pets[0].Name == p.Name, "pets save: a line cut short keeps what is whole");
        PetSave wild = PetStore.Read("v=1^h:1|-5|x|0|99999|-3|1^p:7|99|1|0|0|5|88|88|900|-4|1|1|1|99999|999|9|0|0|0|0|0|0|0|0|0|0|9|0|0|0|9|9|0|Pip;7|"
            + "0|0|0|0|900|0|1|1|1|1|1|1|1|1|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0|Twin^i:9|0|0^c:7|1|5|^s:40|99", out _);
        PetRecord w = wild.Pets[0];
        Check(wild.Pets.Count == 1 && w.Kind == PetCatalogue.KindCount - 1 && w.Food == 100 && w.Fun == 0 && w.Bond == PetCatalogue.BondMax && w.Training == PetCatalogue.TrainMax
            && w.Ill == 2 && w.Toys == 3 && w.TraitA != w.TraitB
              && w.LifeDays == 30 && wild.Meals == PetCatalogue.MealsMost && wild.Due == 0 && wild.Plan == PetCatalogue.PlanFull && wild.NextId == 8 && wild.CounterLevel == 0
                  && wild.ShowPet == 0,
            "pets save: every figure is put inside its bounds, an id twice is one animal, a counter with no shop and a show with no dog are none");
        bool calm = true;
        for (int i = 0; i < line.Length; i++)
        {
            PetSave half = PetStore.Read(line.Substring(0, i), out _);
            PetSave odd = PetStore.Read(line.Substring(0, i) + "%^|;" + line.Substring(i), out _);
            calm &= (half == null || half.Pets.Count <= PetCatalogue.MostPets) && (odd == null || odd.Pets.Count <= PetCatalogue.MostPets);
        }
        Check(calm, "pets save: a line cut or spoilt anywhere is read without a fault");
        Check(line.Length < 900, "pets save: two pets with everything set take " + line.Length + " letters");
    }

    // ---- the joints, against the modelling script's own table

    private static string PetPy(string name) => File.ReadAllText(PropFile(@"scripts\" + name)).Replace("\r\n", "\n");

    private static string PetRigText()
    {
        string whole = PetPy("make_pets.py");
        int a = whole.IndexOf("# RIG-BEGIN", StringComparison.Ordinal), b = whole.IndexOf("# RIG-END", StringComparison.Ordinal);
        string block = whole.Substring(a, b - a);
        int open = block.IndexOf("\"\"\"", StringComparison.Ordinal) + 3;
        return block.Substring(open, block.LastIndexOf("\"\"\"", StringComparison.Ordinal) - open);
    }

    private static float[] PetFlat(JsonElement e)
    {
        var all = new List<float>();
        void Walk(JsonElement x)
        {
            if (x.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement y in x.EnumerateArray())
                {
                    Walk(y);
                }
            }
            else
            {
                all.Add(x.GetSingle());
            }
        }
        Walk(e);
        return all.ToArray();
    }

    private static void PetRigChecks()
    {
        using JsonDocument rigs = JsonDocument.Parse(PetRigText());
        Check(rigs.RootElement.EnumerateObject().Count() == PetRig.Rigs.Length, "pets joints: the models' table and the code's have the same animals");
        foreach (JsonProperty row in rigs.RootElement.EnumerateObject())
        {
            PetRigDef r = PetRig.Of(row.Name);
            if (r == null)
            {
                Check(false, "pets joints: the code has the " + row.Name);
                continue;
            }
            var mine = new Dictionary<string, float[]>
            {
                { "length", new[] { r.Length } }, { "neck", r.Neck }, { "head", r.Head }, { "tail", r.Tail }, { "tail2", r.Tail2 }, { "front", r.Front }, { "hind", r.Hind },
                    { "eat", r.Eat }, { "sit", r.Sit },
                { "drop", new[] { r.Drop } }, { "sit_front", r.SitFront }, { "sit_hind", r.SitHind }, { "lie_front", r.LieFront }, { "lie_hind", r.LieHind }, { "nod", r.Nod },
                    { "bow", new[] { r.Bow } },
                { "lift", new[] { r.Lift } }, { "tail_sit", r.TailSit }, { "tail_lie", r.TailLie }, { "tail_up", r.TailUp }, { "open", new[] { r.Open } }, { "joints", r.Joints }
            };
            string off = string.Empty;
            foreach (JsonProperty f in row.Value.EnumerateObject())
            {
                if (f.Name == "bones")
                {
                    off += f.Value.EnumerateArray().Select(x => x.GetString()).SequenceEqual(PetRig.Names(r)) ? string.Empty : " bones";
                    continue;
                }
                if (f.Name == "face")
                {
                    continue;   // where the previews look: nothing of the body's
                }
                float[] theirs = PetFlat(f.Value);
                bool equal = mine.TryGetValue(f.Name, out float[] own) && own != null && own.Length == theirs.Length && own.Zip(theirs, (x, y) => Math.Abs(x - y) < 0.00005f).All(x => x);
                off += equal ? string.Empty : " " + f.Name;
            }
            Check(off.Length == 0, "pets joints: the " + row.Name + "'s numbers are the ones its model was made with" + off);
            string[] names = PetRig.Names(r);
            bool ordered = true;
            for (int i = 0; i < names.Length; i++)
            {
                ordered &= PetRig.Parent(r, i) < i;
            }
            Check(ordered, "pets joints: the " + row.Name + "'s bones each hang from one before them");
        }
    }

    // The joint of a bone as it stands posed, in the side plane, from the turns the solver gave (as the game's bones add them up).
    private static void PetPosed(PetRigDef r, float[] turns, float y, float z, float[] py, float[] pz, float[] angle)
    {
        int count = PetRig.Names(r).Length;
        for (int i = 0; i < count; i++)
        {
            int up = PetRig.Parent(r, i);
            if (up < 0)
            {
                py[i] = y;
                pz[i] = z;
                angle[i] = turns[i];
                continue;
            }
            PetRig.Joint(r, i, out float _, out float ry, out float rz);
            PetRig.Joint(r, up, out float _, out float uy, out float uz);
            float dy = ry - uy, dz = rz - uz, sin = MathF.Sin(angle[up]), cos = MathF.Cos(angle[up]);
            py[i] = py[up] + dy * cos - dz * sin;
            pz[i] = pz[up] + dy * sin + dz * cos;
            angle[i] = angle[up] + turns[i];
        }
    }

    private static readonly float[] PetPlaces = { 0.06f, 0.56f, 0.50f, 0f };   // each leg's place in the stride, as PetRig has them

    private static void PetPoseChecks()
    {
        using JsonDocument table = JsonDocument.Parse(PetPy("pets_table.json"));
        string mark = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(PetRigText() + PetPy("pets_pose.py"))));
        Check(mark.Equals(table.RootElement.GetProperty("mark").GetString(), StringComparison.OrdinalIgnoreCase),
            "pets walk: pets_table.json was made from the joints and the pose script as they are (else: python PropAssets/scripts/pets_table.py)");
        var turns = new float[PetRig.Legs + 16];
        float worst = 0f;
        int rows = 0;
        foreach (JsonElement row in table.RootElement.GetProperty("rows").EnumerateArray())
        {
            PetRigDef r = PetRig.Of(row.GetProperty("rig").GetString());
            float[] how = PetFlat(row.GetProperty("how")), theirs = PetFlat(row.GetProperty("turns"));
            PetRig.Solve(r, how[0], how[1], how[2], how[3], how[4], how[5], how[6], turns, out float y, out float z);
            worst = Math.Max(worst, Math.Max(Math.Abs(y - row.GetProperty("y").GetSingle()), Math.Abs(z - row.GetProperty("z").GetSingle())));
            for (int i = 0; i < turns.Length; i++)
            {
                worst = Math.Max(worst, Math.Abs(turns[i] - theirs[i]));
            }
            rows++;
        }
        Check(rows >= 100 && worst < 0.002f, "pets walk: the game holds and moves an animal as the previews drew it (" + rows + " poses, "
            + worst.ToString("0.00000", CultureInfo.InvariantCulture) + " apart at most)");
        float[] py = new float[turns.Length], pz = new float[turns.Length], angle = new float[turns.Length], last = new float[turns.Length];
        foreach (PetRigDef r in PetRig.Rigs.Where(x => x.Bones == PetBones.FourLegs))
        {
            // From a stroll to a run beside the player: a paw that is down stays where it came down, at its own height, all the time the body goes on over it.
            float off0 = 0f, slide = 0f, low = 1f, jump = 0f, knee = -1f, quick = 0f;
            foreach (float speed in new[] { 0.3f, 0.7f, 1.2f, 1.7f, 2.5f, 4.2f })
            {
                float cycle = PetRig.Cycle(r, speed), duty = PetRig.Stance(r, speed) / cycle;
                quick = Math.Max(quick, speed / cycle);
                var held = new float[4];
                var first = new bool[] { true, true, true, true };
                const int steps = 480;
                for (int i = 0; i <= steps; i++)
                {
                    float phase = i / (float)steps;
                    PetRig.Solve(r, 0f, 0f, phase, 1f, speed, 0f, 0f, turns, out float y, out float z);
                    PetPosed(r, turns, y, z, py, pz, angle);
                    for (int leg = 0; leg < 4; leg++)
                    {
                        int at = PetRig.Legs + leg * 4;
                        float rest = leg < 2 ? r.Front[8] : r.Hind[8];
                        float place = (phase + PetPlaces[leg]) % 1f;
                        bool down = place < duty;
                        if (down)
                        {
                            float stands = py[at + 3] + cycle * phase;
                            off0 = Math.Max(off0, Math.Abs(pz[at + 3] - rest));
                            held[leg] = first[leg] ? stands : held[leg];
                            slide = Math.Max(slide, Math.Abs(stands - held[leg]));
                        }
                        first[leg] = !down;
                        low = Math.Min(low, Math.Min(pz[at + 1], pz[at + 2]));
                        knee = Math.Max(knee, pz[at + 1] - pz[at]);
                    }
                    for (int b = 0; b < turns.Length && i > 0; b++)
                    {
                        jump = Math.Max(jump, Math.Abs(turns[b] - last[b]));
                    }
                    Array.Copy(turns, last, turns.Length);
                }
            }
            Check(off0 < 0.001f && slide < 0.001f, "pets walk: the " + r.Id + "'s paws stand on the ground and do not slide, at a stroll and at a run ("
                + (off0 * 1000f).ToString("0.0", CultureInfo.InvariantCulture)
                + " mm off it, " + (slide * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " mm along it)");
            Check(low > 0.03f && knee < -0.02f && jump < 0.2f && quick < 6.5f, "pets walk: the " + r.Id
                + "'s knees and hocks stay off the ground and below its hips, nothing jumps in a stride and it takes "
                + quick.ToString("0.0", CultureInfo.InvariantCulture) + " strides a second at the most (" + (low * 1000f).ToString("0", CultureInfo.InvariantCulture) + " mm, "
                + (-knee * 1000f).ToString("0", CultureInfo.InvariantCulture) + " mm, " + jump.ToString("0.000", CultureInfo.InvariantCulture) + ")");
            // Down to sit and to lie, and up again, in even steps: the paws at their height, no joint through the floor, nothing that jumps.
            foreach (bool lies in new[] { false, true })
            {
                float under = 1f, off = 0f, most = 0f;
                for (int i = 0; i <= 120; i++)
                {
                    float share = i / 120f;
                    PetRig.Solve(r, lies ? 0f : share, lies ? share : 0f, 0f, 0f, 0f, 0f, 0f, turns, out float y, out float z);
                    PetPosed(r, turns, y, z, py, pz, angle);
                    for (int leg = 0; leg < 4; leg++)
                    {
                        int at = PetRig.Legs + leg * 4;
                        bool front = leg < 2;
                        float rest = front ? r.Front[8] : r.Hind[8], set = (lies ? front ? r.LieFront : r.LieHind : front ? r.SitFront : r.SitHind)[1];
                        off = Math.Max(off, Math.Abs(pz[at + 3] - (rest + (set - rest) * share)));
                        under = Math.Min(under, Math.Min(pz[at + 1], pz[at + 2]));
                    }
                    for (int b = 0; b < turns.Length && i > 0; b++)
                    {
                        most = Math.Max(most, Math.Abs(turns[b] - last[b]));
                    }
                    Array.Copy(turns, last, turns.Length);
                }
                Check(off < 0.005f && under > 0.005f && most < 0.12f, "pets walk: the " + r.Id + " goes down to " + (lies ? "lie" : "sit") + " with its paws on the ground ("
                    + (off * 1000f).ToString("0.0", CultureInfo.InvariantCulture)
                    + " mm, joints " + (under * 1000f).ToString("0", CultureInfo.InvariantCulture) + " mm up, " + most.ToString("0.000", CultureInfo.InvariantCulture) + " a step)");
            }
            Check(r.Eat[0] > 0.4f && r.Eat[0] <= 1f && r.Eat[1] > r.Head[0] * 0.9f && r.Eat[1] < r.Head[0] + r.Length * 0.35f, "pets walk: the " + r.Id
                + "'s nose comes to its bowl from where it is sent to stand");
        }
        // What an animal costs that is far off or out of view, held in the source: the sums themselves are measured below.
        string body = ModSource(@"Pets\PetBody.cs"), step = MemberText(body, "private void Step(Transform t, float dt, Vector3 flat, float pace, float height, bool readGround)");
        Check(body.Contains("_skin.updateWhenOffscreen = false;") && MemberText(body, "private void Band(Transform t)").Contains("_skin.forceRenderingOff = far;")
              && MemberText(body, "private void Posing(Transform t, float dt)").Contains("if (_skin == null || _far || (_posed && !_skin.isVisible))")
              && step.IndexOf("if (_far)", StringComparison.Ordinal) > 0 && step.IndexOf("if (_far)", StringComparison.Ordinal) < step.IndexOf("FloorAt(", StringComparison.Ordinal),
            "pets walk: an animal far from the player is not drawn, its bones rest and no floor is looked up; one out of view has its bones at rest");
        PetSolveCost(turns, out double micro, out long bytes);
        Check(bytes == 0, "pets walk: holding an animal allocates nothing (" + bytes + " bytes in 20,000 frames)");
        Check(micro < 20.0, "pets walk: a frame of a walking dog costs " + micro.ToString("0.00", CultureInfo.InvariantCulture) + " microseconds of sums");
        bool rock = true;
        PetRigDef hamster = PetRig.Of("hamster");
        for (int i = 0; i < 100; i++)
        {
            PetRig.Scurry(hamster, i / 100f, 1f, out float tilt, out float rise);
            rock &= Math.Abs(tilt) < 0.06f && rise >= 0f && rise < 0.004f && Math.Abs(PetRig.Foot(i % 4, i / 100f, 1f)) <= PetRig.FootSwing + 0.001f;
        }
        Check(rock && PetRig.Wag(3f, 0, true) == 0f && Enumerable.Range(0, 100).Max(i => PetRig.Wag(i * 0.1f, 3, true)) > Enumerable.Range(0, 100).Max(i => PetRig.Wag(i * 0.1f, 1, true)),
            "pets walk: a hamster's scurry is small, and a dog wags wider the happier it is");
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static void PetSolveCost(float[] turns, out double micro, out long bytes)
    {
        PetRigDef r = PetRig.Of("dog_shepherd");
        PetRig.Solve(r, 0f, 0f, 0f, 1f, 1f, 0f, 1f, turns, out float _, out float _);
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long started = Stopwatch.GetTimestamp();
        for (int i = 0; i < 20000; i++)
        {
            PetRig.Solve(r, 0f, 0f, i * 0.013f % 1f, 1f, 1.2f, 0f, 1f, turns, out float _, out float _);
        }
        micro = (Stopwatch.GetTimestamp() - started) * 1000000.0 / Stopwatch.Frequency / 20000.0;
        bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
    }

    // ---- the pages

    private static void PetPageChecks()
    {
        Check(UiScreens.All.Any(sc => sc.Id == "pets" && sc.Section == UiScreenSwitches.Ventures), "pets pages: the app has its own switch in Mod settings");
        foreach (string state in UiSamples.PetsStates)
        {
            var stub = new UiSamples.PetStub();
            VentModel m = UiSamples.Pets(ModEnglish(), state, null, stub);
            bool off = state == "off";
            Check(off ? m.Shape == VentShape.Off && m.OffBody.Length > 0 : m.Shape == VentShape.Page && m.Nav.Length == PetPages.Tabs && m.HeroFigures.Length == 3 && m.Left.Length >= 2
                && m.Right.Length >= 1,
                "pets pages: " + state + " builds as " + (off ? "the off page" : "a page of five tabs with its figures and blocks"));
            int primary = 0;
            foreach (VentBlock b in m.Left.Concat(m.Right))
            {
                foreach (UiActionModel a in b.Actions)
                {
                    primary += a.Kind == UiButtonKind.Primary ? 1 : 0;
                    int before = stub.Count;
                    Check(a.Disabled || (a.Arg >= 0 && a.Arg < m.Runs.Length && m.Runs[a.Arg]() && stub.Count == before + 1), "pets pages: " + state + ": the button '" + a.Label
                        + "' reaches its call (" + stub.Last + ")");
                }
                if ((b.Kind == VentBlockKind.Switch || b.Kind == VentBlockKind.Link) && !b.Disabled)
                {
                    int before = stub.Count;
                    Check(b.Run >= 0 && m.Runs[b.Run]() && stub.Count == before + 1, "pets pages: " + state + ": '" + b.Text + "' reaches its call (" + stub.Last + ")");
                }
            }
            Check(primary <= 1, "pets pages: " + state + " has one primary action at most (" + primary + ")");
        }
        var press = new UiSamples.PetStub();
        VentModel cat = UiSamples.Pets(ModEnglish(), "pets_old", null, press);
        VentBlock ageless = cat.Right.First(b => b.Kind == VentBlockKind.Switch);
        cat.Runs[ageless.Run]();
        Check(press.Last == "ageless" && press.A == 5 && press.On && cat.Right[0].Text == "Mochi", "pets pages: the animal picked is the one its switch is for");
        Check(cat.Right.Count(b => b.Kind == VentBlockKind.Meter) == 5 && cat.Left.Any(b => b.Kind == VentBlockKind.Items && b.Items.Length == 3)
            && cat.Left.Any(b => b.Kind == VentBlockKind.Items && b.Items.Any(i => i.Title == "Otto")),
            "pets pages: an animal has its five meters, the home its list and the remembered theirs");
        VentModel ill = UiSamples.Pets(ModEnglish(), "pets_ill", null, press);
        Check(ill.Right.Any(b => b.Kind == VentBlockKind.Note && b.Tone == UiRole.Warn) && ill.Nav[PetPages.TabVet].Count == "2",
            "pets pages: an illness is warned of, and the vet's tab counts who should go");
        VentModel care = UiSamples.Pets(ModEnglish(), "care", null, press);
        VentBlock child = care.Right.Where(b => b.Kind == VentBlockKind.Switch).ElementAt(3);
        care.Runs[child.Run]();
        Check(press.Last == "helper" && press.A == PetRules.HelpChild && press.On && child.Text == "Your children (in this home)", "pets pages: the children may be let feed them");
        VentModel rented = UiSamples.Pets(ModEnglish(), "care_rented", null, press);
        Check(rented.Right.Where(b => b.Kind == VentBlockKind.Switch).ElementAt(3).Text == "Your children (still too young)"
            && PetRules.Helper(PetRules.YoungChild, PetRules.HelpAll) == 0 && PetRules.Helper(PetRules.YoungChild | PetRules.HelpChild, PetRules.HelpAll) == 4,
            "pets pages: a child under school age is said to be too young, and sees to nothing");
        Check(rented.Left.First(b => b.Kind == VentBlockKind.Actions).Actions[0].Disabled && rented.Left.Any(b => b.Value == "Allows no dogs" && b.Tone == UiRole.Warn),
            "pets pages: one bag at a time is on its way, and a landlord who allows no dogs is in the warning's tone");
        VentModel cover = UiSamples.Pets(ModEnglish(), "vet_cover", null, press);
        UiActionModel[] plans = cover.Right.First(b => b.Kind == VentBlockKind.Actions).Actions;
        cover.Runs[plans[0].Arg]();
        bool ends = press.Last == "plan" && press.A == 0;
        cover.Runs[plans[1].Arg]();
        Check(plans.Length == 2 && ends && press.A == 1, "pets pages: a policy is ended or changed for the other");
        VentModel pick = UiSamples.Pets(ModEnglish(), "counter_pick", null, press);
        pick.Runs[pick.Left.First(b => b.Kind == VentBlockKind.Actions).Actions[0].Arg]();
        Check(press.Last == "counter" && press.Place == UiSamples.PetsShopTwo, "pets pages: the counter goes to the shop chosen");
        Check(UiSamples.Pets(ModEnglish(), "counter_three", null, press).Left.First(b => b.Kind == VentBlockKind.Actions).Actions.Length == 1,
            "pets pages: a counter at its last level is not built on");
        Check(UiSamples.Pets(ModEnglish(), "shows_none", null, press).Right.All(b => b.Kind != VentBlockKind.Items), "pets pages: with no dog there is none to show");
        string app = ModSource(@"Pets\PetApp.cs"), live = ModSource(@"Ui\Ventures\PetsLive.cs");
        bool same = true;
        string lacks = string.Empty;
        foreach (string call in new[] { "Ageless(", "Rename(", "Rehome(", "OrderBag(", "Helper(", "Guide(", "TakePlan(", "CounterSetUp(", "CounterClose(" })
        {
            bool both = app.Contains(call) && live.Contains("public void " + call);
            lacks += both ? string.Empty : " " + call + ")";
            same &= both;
        }
        Check(same, "pets pages: the app in the game's frame and the kit's page press the same calls" + lacks);
        Check(app.Contains("Meta.Guide.Point(box,"), "pets pages: the app in the game's frame ends on the game's own pointer to the Guide");
        string screens = ModSource(@"Ui\UiScreens.Ventures.cs");
        int at = screens.IndexOf("UiScreenDef(\"pets\"", StringComparison.Ordinal);
        int a0 = at >= 0 ? screens.IndexOf("// KEYS BEGIN", at, StringComparison.Ordinal) : -1, b0 = a0 >= 0 ? screens.IndexOf("// KEYS END", a0, StringComparison.Ordinal) : -1;
        var listed = new SortedSet<string>(StringComparer.Ordinal);
        if (b0 > a0)
        {
            foreach (Match k in Regex.Matches(screens.Substring(a0, b0 - a0), "\"(reallife_[a-z0-9_]+)\""))
            {
                listed.Add(k.Groups[1].Value);
            }
        }
        Dictionary<string, string> english = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        var written = new SortedSet<string>(StringComparer.Ordinal) { "reallife_ui_prompt_back", "reallife_ui_prompt_move", "reallife_ui_prompt_select" };
        foreach (Match k in Regex.Matches(ModSource(@"Ui\Ventures\PetPages.cs"), "\"(reallife_[a-z0-9_]+)\""))
        {
            string key = k.Groups[1].Value;
            if (!key.EndsWith('_'))
            {
                written.Add(key);
                continue;
            }
            foreach (string full in english.Keys.Where(x => x.StartsWith(key, StringComparison.Ordinal)))
            {
                written.Add(full);
            }
        }
        Check(listed.Count > 100 && listed.SetEquals(written), "pets pages: the screen names every label its pages write with, and no other (" + listed.Count + " listed, " + written.Count
            + " written; "
            + string.Join(", ", listed.Except(written).Concat(written.Except(listed)).Take(6)) + ")");
    }

    // ---- the sources

    private static void PetSourceChecks()
    {
        string folder = System.IO.Path.GetDirectoryName(ModPath(@"Pets\PetDirector.cs"));
        string[] files = Directory.GetFiles(folder, "*.cs");
        Check(files.Length >= 20, "pets sources: the feature's files are found (" + files.Length + ")");
        string all = string.Empty;
        foreach (string file in files.Concat(new[] { ModPath(@"Wiring\Wiring.PetLinks.cs"), ModPath(@"Ui\Ventures\PetPages.cs"), ModPath(@"Ui\Ventures\PetsLive.cs"),
            ModPath(@"CityLife\Activities\DogWalkActivity.cs") }))
        {
            string text = File.ReadAllText(file), name = System.IO.Path.GetFileName(file);
            all += text;
            Check(!text.Contains("GameManager.ChangeMoney") && !text.Contains("FindObject") && !text.Contains("LateUpdate") && (name == "PetBody.cs" || !text.Contains("void Update()")),
                "pets sources: " + name + " books no money outside the one call, searches no scene and has no per-frame code of its own");
            Check(!text.Contains("TODO") && !text.Contains("NotImplemented") && !text.Contains("HarmonyLib") && !text.Contains("DateTime.Now"), "pets sources: " + name
                + " has no stub, no patch of the game and no clock of the machine's");
            Check(name == "PetGame.cs" || !text.Contains("BizBooks.Book("), "pets sources: " + name + " moves money only through PetGame");
        }
        string body = ModSource(@"Pets\PetBody.cs"), dir = ModSource(@"Pets\PetDirector.cs"), walk = ModSource(@"Pets\PetDirector.Walk.cs"), home = ModSource(@"Pets\PetDirector.Home.cs");
        Check(body.Contains("updateWhenOffscreen = false") && body.Contains("SeenWithin = CullRules.NearBand") && body.Contains("_skin.isVisible") && body.Contains("forceRenderingOff")
            && body.Contains("HotSpots.Time(HotUpdate)")
              && body.Contains("FrameGuard"), "pets sources: a body out of view is not moved, one far away not drawn, and its frame is timed and guarded");
        string frame = MemberText(body, "private void Update()") + MemberText(body, "private void Pose(");
        Check(!frame.Contains("new ") || Regex.Matches(frame, @"new (Vector3|Quaternion)\(").Count == Regex.Matches(frame, @"\bnew ").Count,
            "pets sources: nothing is made in a body's frame but numbers");
        Check(PetCatalogue.WalkCityMost == 2 && walk.Contains("new PetBody[PetCatalogue.WalkCityMost]"), "pets sources: two of the city's dogs at the most, from a pool");
        Check(dir.Contains("StartCoroutine(Guard.Routine(Tick()))") && dir.Contains("WaitForSecondsRealtime(1f)") && dir.Contains("DaySpread.Shared.Add(this,")
            && dir.Contains("SaveHook.Keep(_onSave)"),
            "pets sources: one look a second, the day's work spread over frames, the line written in the game's own save");
        Check(dir.Contains("SaveLines.Unreadable(save.modData, PetStore.Key") && dir.Contains("SaveLines.IsKept(save.modData, PetStore.Key)"),
            "pets sources: a line that cannot be read is kept as it is");
        Check(CountOfText(all, "new System.Random()") == 2 + CountOfText(home, "new System.Random()") && !all.Contains("UnityEngine.Random.value"),
            "pets sources: the save's seed is drawn once, and where an animal goes at home is for the eye alone");
        string library = ModSource(@"Core\PropLibrary.cs"), cull = ModSource(@"Performance\CullRules.cs");
        Check(library.Contains("\"Bundles/reallife_props_pets\"") && cull.Contains("Pets/PetBody.cs"),
            "pets sources: the models' bundle is read with the others behind the loading screen, and the bodies are in the inventory of what is drawn");
        Check(home.Contains("PropLibrary.Has(") || body.Contains("PropLibrary.Has(") || body.Contains("PropLibrary.Mesh("),
            "pets sources: without the bundle an animal is a plain shape, never a fault");
        Check(ModSource(@"Meta\FeatureList.cs").Contains("Pets.PetGuide.Register()") && ModSource(@"Core\FeatureOwners.cs").Contains("\"RealLifeOverhaul.Pets\", \"pets\"")
            && ModSource(@"Meta\OptionsTree.cs").Contains("S(\"pets\")")
              && ModSource(@"Meta\FeatureCities.cs").Contains("new Line(\"pets\"") && ModSource(@"Core\Settings.cs").Contains("public static bool Pets = true;")
                  && ModSource(@"Core\Settings.cs").Contains("public static bool PetsAgeless;"),
            "pets sources: the feature has its options, its Guide page, its owner and its place in the cities list");
        Check(CountOfText(ModSource(@"Wiring\Wiring.cs"), "PetLinks") == 2 && ModSource(@"World\NearbyInteraction.cs").Contains("Pets.PetDirector.TakesInteractKey"),
            "pets sources: wired and unwired, and the interact key is shared");
        Check(ModSource(@"Pets\PetBridges.cs").Contains("Reset()"), "pets sources: its bridges go back to nothing");
    }

    // ---- the texts

    private static readonly string[] PetLanguages = { "en", "pt", "zh-cn" };

    private static void PetTextChecks()
    {
        Dictionary<string, string> english = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        var keys = new SortedSet<string>(StringComparer.Ordinal);
        string folder = System.IO.Path.GetDirectoryName(ModPath(@"Pets\PetDirector.cs"));
        var notices = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string file in Directory.GetFiles(folder, "*.cs").Concat(new[] { ModPath(@"Ui\Ventures\PetPages.cs"), ModPath(@"Ui\Ventures\PetsLive.cs"),
            ModPath(@"Wiring\Wiring.PetLinks.cs") }))
        {
            string text = File.ReadAllText(file);
            foreach (Match m in Regex.Matches(text, "\"(reallife_[a-z0-9_]+)\""))
            {
                string key = m.Groups[1].Value;
                if (!key.EndsWith('_'))
                {
                    keys.Add(key);
                }
            }
            foreach (Match m in Regex.Matches(text, @"PetText\.Say\(([^;]*?)\);", RegexOptions.Singleline))
            {
                foreach (Match k in Regex.Matches(m.Groups[1].Value, "\"(reallife_[a-z0-9_]+[a-z0-9])\""))
                {
                    notices.Add(k.Groups[1].Value);
                }
            }
        }
        void Each(string prefix, IEnumerable<string> ends)
        {
            foreach (string end in ends)
            {
                keys.Add(prefix + end);
            }
        }
        IEnumerable<string> Numbers(int n) => Enumerable.Range(0, n).Select(i => i.ToString(CultureInfo.InvariantCulture));
        Each("reallife_pet_kind_", PetCatalogue.Kinds.Select(k => k.Id));
        Each("reallife_pet_trait_", PetCatalogue.Traits.Select(t => t.Id));
        Each("reallife_pet_mood_", Numbers(4));
        Each("reallife_pet_bond_", Numbers(5));
        Each("reallife_pet_ill_", Numbers(3));
        Each("reallife_pet_plan_", Numbers(3));
        Each("reallife_pet_carer_", Numbers(5));
        Each("reallife_pet_cause_", Numbers(3));
        Each("reallife_pet_landlord_", Numbers(3));
        Each("reallife_pet_counter_level_", Numbers(4));
        Each("reallife_pet_show_why_", Numbers(5));
        var said = new List<string>();
        said.AddRange(Enum.GetValues(typeof(PetResult)).Cast<PetResult>().Where(r => r != PetResult.Done && r != PetResult.NoWalk).Select(r => "reallife_pet_result_"
            + r.ToString().ToLowerInvariant()));
        said.AddRange(Enum.GetValues(typeof(PetRefusal)).Cast<PetRefusal>().Where(r => r != PetRefusal.None).Select(r => "reallife_pet_no_" + r.ToString().ToLowerInvariant()));
        said.AddRange(Enum.GetValues(typeof(PetRefusalShow)).Cast<PetRefusalShow>().Where(r => r != PetRefusalShow.None && r != PetRefusalShow.NotADog).Select(r => "reallife_pet_show_no_"
            + r.ToString().ToLowerInvariant()));
        foreach (string k in said)
        {
            keys.Add(k);
            notices.Add(k);
        }
        foreach (string k in english.Keys.Where(k => k.StartsWith("reallife_transaction_pet_", StringComparison.Ordinal) || k.StartsWith("reallife_opt_tip_pets", StringComparison.Ordinal)))
        {
            keys.Add(k);
        }
        foreach (string k in keys.Where(k => k.StartsWith("reallife_transaction_pet_", StringComparison.Ordinal) && !k.EndsWith("_label", StringComparison.Ordinal)).ToArray())
        {
            keys.Add(k + "_label");
        }
        Check(keys.Count >= 380 && notices.Count >= 60, "pets texts: its keys and its notices are found (" + keys.Count + ", " + notices.Count + ")");
        string longest = new string('N', PetRules.NameMost);
        foreach (string code in PetLanguages)
        {
            Dictionary<string, string> words = LoadWords(System.IO.Path.Combine(DesignLocales, code + ".json"));
            foreach (string key in keys)
            {
                bool there = words.TryGetValue(key, out string value) && value.Length > 0 && english.ContainsKey(key);
                Check(there, "pets texts: " + key + " is in " + code + ".json");
                if (!there)
                {
                    continue;
                }
                Check(!value.Contains('!') && !value.Contains((char)0xFF01) && !value.Contains((char)0x2014) && !value.Contains((char)0x2013) && !value.Contains(" - "), "pets texts: " + key
                    + " has no exclamation mark or dash in " + code);
                string[] wanted = Regex.Matches(english[key], @"\{[a-z_0-9]+\}").Cast<Match>().Select(m => m.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
                string[] got = Regex.Matches(value, @"\{[a-z_0-9]+\}").Cast<Match>().Select(m => m.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
                Check(wanted.Distinct().SequenceEqual(got.Distinct()) && Regex.Matches(english[key], "<b>").Count == Regex.Matches(value, "<b>").Count, "pets texts: " + key
                    + " keeps its {names} and its tags in " + code);
            }
            foreach (string key in notices)
            {
                int length = words.TryGetValue(key, out string value) ? Regex.Replace(value, @"\{[a-z_0-9]+\}", m => m.Value == "{name}" ? longest : m.Value == "{kind}"
                    || m.Value == "{traits}" ? "Retriever and other" : "1,234,567").Length : 999;
                Check(length <= 240, "pets texts: the notice " + key + " is at most 240 characters with everything in it (" + length + ") in " + code);
            }
            Check(words.TryGetValue("reallife_pet_app", out string appName) && words.TryGetValue("reallife_pet_header", out string headName)
                && words.TryGetValue("reallife_meta_title_pets", out string guideName)
                  && appName == headName && appName == guideName, "pets texts: the app, its options and its Guide page have one name in " + code);
            // The Guide's page: its facts filled from the rules, none left over.
            string guide = ModSource(@"Pets\PetGuide.cs");
            string[] facts = Regex.Matches(guide, "\\.Fact\\(\"([a-z_]+)\"").Cast<Match>().Select(m => "{" + m.Groups[1].Value + "}").ToArray();
            string page = words.TryGetValue("reallife_guide_pets", out string g) ? g : string.Empty;
            string spare = string.Join(", ", facts.Where(x => !page.Contains(x)).Concat(Regex.Matches(page, @"\{pets_[a-z_]+\}").Cast<Match>().Select(m => m.Value).Where(x =>
                !facts.Contains(x))));
            Check(page.Length > 1500 && spare.Length == 0, "pets texts: the Guide page has every fact the rules fill, and no other, in " + code + " (" + spare + ")");
        }
        // The pages' own English is the locale's, so a preview and the game never differ.
        int same = 0;
        var differ = new List<string>();
        foreach (Match m in Regex.Matches(ModSource(@"Ui\Ventures\PetPages.cs"), "w\\.[TF]\\(\\s*\"(reallife_pet_[a-z0-9_]+)\",\\s*((?:\"(?:[^\"\\\\]|\\\\.)*\"\\s*(?:\\+\\s*)?)+)"))
        {
            if (m.Groups[1].Value.EndsWith('_'))
            {
                continue;
            }
            string text = string.Concat(Regex.Matches(m.Groups[2].Value, "\"((?:[^\"\\\\]|\\\\.)*)\"").Cast<Match>().Select(x => Regex.Unescape(x.Groups[1].Value)));
            bool equal = english.TryGetValue(m.Groups[1].Value, out string en) && en == text;
            same += equal ? 1 : 0;
            if (!equal)
            {
                differ.Add(m.Groups[1].Value);
            }
        }
        Check(same >= 95 && differ.Count == 0, "pets texts: every English text the pages carry is the locale's own (" + same + " the same; " + string.Join(", ", differ.Take(5)) + ")");
        VentWords blank = UiSamples.VentWordsOf(new UiWords((key, text) => text));
        VentWords real = UiSamples.VentWordsOf(ModEnglish());
        bool lists = true;
        for (int i = 0; i < 9; i++)
        {
            lists &= PetPages.KindName(blank, i) == PetPages.KindName(real, i) && PetPages.TraitName(blank, i) == PetPages.TraitName(real, i)
                && PetPages.MoodName(blank, i) == PetPages.MoodName(real, i)
                     && PetPages.BondName(blank, i) == PetPages.BondName(real, i) && PetPages.IllName(blank, i) == PetPages.IllName(real, i)
                         && PetPages.PlanName(blank, i) == PetPages.PlanName(real, i)
                     && PetPages.LevelName(blank, i) == PetPages.LevelName(real, i);
        }
        Check(lists, "pets texts: and so are the names of the kinds, the natures, the moods and the rest");
    }
}

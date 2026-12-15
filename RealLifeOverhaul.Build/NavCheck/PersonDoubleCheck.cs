using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using RealLifeOverhaul;

// Checks for the people the player knows drawn in the game's detailed character up close, compiled here as it ships:
//   Character/PersonDoubleRules.cs   from how far away, who gets one of the three bodies, what each covered frame does
//
// On models: every list of up to eight people against every state of three bodies; walks in and out and standing on the
// edge at four angles of the camera; turns past somebody; black screens of 1 to 60 frames with steps that take their
// time, a list that changes while the screen is black, and looks that change between screens.
// Over the sources: the work is done in the one step a frame behind a loading or black screen and nowhere else; nothing in
// the frame's work makes, looks up or searches for anything; the hair finish is taken up before the parts are kept off the
// picture; the casts' bodies are stamped as the casts themselves stamp them, and a fault there switches no cast off.
internal static partial class Program
{
    private const float FootAngle = 55f, GameAngle = 63f;   // degrees: the on-foot camera's own, and the game's

    private static void PersonDoubles()
    {
        PeopleAssigned();
        PeopleReach();
        PeopleBehind();
        PeopleScreens();
        PeopleSources();
        PeopleStamps();
    }

    // The first thing that went wrong in a run of many cases, and how often: one line of the checker, not a thousand.
    private sealed class PeopleFault
    {
        public string First;
        public int Times;

        public void Unless(bool ok, Func<string> what)
        {
            if (!ok)
            {
                First = First ?? what();
                Times++;
            }
        }

        public override string ToString()
        {
            return Times == 0 ? string.Empty : " (" + Times + " times, first: " + First + ")";
        }
    }

    // ---------------------------------------------------------------- who gets a body

    // Every list of up to eight people, each with a body there or not, and every state of none to three detailed bodies:
    // free, on somebody of the list, or on somebody nobody listed.
    private static void PeopleAssigned()
    {
        const int Nobody = 900;
        int most = PersonDoubleRules.Most, cases = 0;
        var bodies = new int[PersonDoubleRules.MostListed];
        var into = new int[PersonDoubleRules.MostListed];
        var on = new int[most];
        PeopleFault many = new PeopleFault(), twice = new PeopleFault(), kept = new PeopleFault(), without = new PeopleFault();
        PeopleFault robbed = new PeopleFault(), order = new PeopleFault(), left = new PeopleFault();
        for (int people = 0; people <= PersonDoubleRules.MostListed; people++)
        {
            for (int there = 0; there < 1 << people; there++)
            {
                for (int i = 0; i < people; i++)
                {
                    bodies[i] = (there & (1 << i)) != 0 ? 100 + i : 0;
                }
                for (int made = 0; made <= most; made++)
                {
                    // Each body's state is a digit: 0 free, 1 somebody's who is not listed, from 2 on the listed person's.
                    int states = 1;
                    for (int d = 0; d < made; d++)
                    {
                        states *= people + 2;
                    }
                    for (int state = 0; state < states; state++)
                    {
                        bool possible = true;
                        for (int d = 0, rest = state; d < made; d++, rest /= people + 2)
                        {
                            int digit = rest % (people + 2);
                            on[d] = digit == 0 ? 0 : digit == 1 ? Nobody + d : bodies[digit - 2];
                            possible &= digit < 2 || (on[d] != 0 && Array.IndexOf(on, on[d], 0, d) < 0);   // a body has one detailed one at most
                        }
                        if (!possible)
                        {
                            continue;
                        }
                        cases++;
                        PersonDoubleRules.Assign(bodies, people, on, made, into);
                        int n = people, m = made;
                        string Case() => n + " people with bodies " + string.Join(",", bodies) + ", detailed bodies on " + string.Join(",", on) + " of " + m + ", given " + string.Join(",", into);
                        int given = 0;
                        for (int i = 0; i < people; i++)
                        {
                            int one = into[i];
                            given += one >= 0 ? 1 : 0;
                            many.Unless(one >= -1 && one < made && (i < most || one < 0), Case);
                            without.Unless(bodies[i] != 0 || one < 0, Case);
                            for (int j = 0; j < i; j++)
                            {
                                twice.Unless(one < 0 || into[j] != one, Case);
                            }
                            int own = bodies[i] != 0 ? Array.IndexOf(on, bodies[i], 0, made) : -1;
                            kept.Unless(i >= most || own < 0 || one == own, Case);
                            left.Unless(i >= most || bodies[i] == 0 || one >= 0 || made < most, Case);   // with all three made, everybody served has one
                            if (one < 0 || one == own)
                            {
                                continue;
                            }
                            int loser = on[one] != 0 ? Array.IndexOf(bodies, on[one], 0, people) : -1;
                            robbed.Unless(loser < 0 || (loser > i && loser >= most && made == most), Case);
                            // A free one before one of somebody not listed, that before one of somebody listed, and the last listed first.
                            for (int d = 0; d < made; d++)
                            {
                                if (Array.IndexOf(into, d, 0, people) >= 0)
                                {
                                    continue;   // given to somebody
                                }
                                int whose = on[d] != 0 ? Array.IndexOf(bodies, on[d], 0, people) : -1;
                                int worth = on[d] == 0 ? 0 : whose < 0 ? 1 : 2, mine = on[one] == 0 ? 0 : loser < 0 ? 1 : 2;
                                order.Unless(worth > mine || (worth == mine && (worth < 2 || whose < loser)), Case);
                            }
                        }
                        many.Unless(given <= most, Case);
                    }
                }
            }
        }
        Check(cases > 90000, "detailed people: every list and every state of the bodies is gone through (" + cases + ")");
        Check(most == 3, "detailed people: three at most");
        Check(many.Times == 0, "detailed people: never more than three are drawn in detail, and only the first three listed" + many);
        Check(twice.Times == 0, "detailed people: no detailed body is given to two people" + twice);
        Check(without.Times == 0, "detailed people: nobody without a body of their own gets a detailed one" + without);
        Check(kept.Times == 0, "detailed people: whoever has one on their body keeps it" + kept);
        Check(robbed.Times == 0, "detailed people: nobody loses one to somebody listed after them, nor to anybody while another can be made" + robbed);
        Check(order.Times == 0, "detailed people: a free one is taken first, then one nobody listed has, then that of whoever is listed last" + order);
        Check(left.Times == 0, "detailed people: with all three made, each of the first three listed has one" + left);
    }

    // ---------------------------------------------------------------- from how far away

    private static void PeopleReach()
    {
        float nearFoot = PersonDoubleRules.Reach(PersonDoubleRules.NearShare, FootAngle), leaveFoot = PersonDoubleRules.Reach(PersonDoubleRules.LeaveShare, FootAngle);
        float nearGame = PersonDoubleRules.Reach(PersonDoubleRules.NearShare, GameAngle), leaveGame = PersonDoubleRules.Reach(PersonDoubleRules.LeaveShare, GameAngle);
        Check(Near(nearFoot, 18.7f, 0.06f) && Near(leaveFoot, 24.0f, 0.06f), "detailed people: from 18.7 m until 24.0 m at 55 degrees (" + nearFoot + ", " + leaveFoot + ")");
        Check(Near(nearGame, 15.9f, 0.06f) && Near(leaveGame, 20.4f, 0.06f), "detailed people: from 15.9 m until 20.4 m at 63 degrees (" + nearGame + ", " + leaveGame + ")");
        foreach (float angle in new[] { 25f, 49f, 55f, 63f })
        {
            float reachIn = PersonDoubleRules.Reach(PersonDoubleRules.NearShare, angle), reachOut = PersonDoubleRules.Reach(PersonDoubleRules.LeaveShare, angle);
            float share = PersonDoubleRules.Height / (2f * reachIn * (float)Math.Tan(angle * Math.PI / 360.0));
            Check(Near(share, PersonDoubleRules.NearShare, 1e-4f) && reachOut > reachIn + 2f, "detailed people: at " + angle
                  + " degrees somebody is that share of the picture's height at the distance, whatever its lines, and the two distances stand well apart");

            bool shown = false;
            int changes = 0;
            float inAt = 0f, outAt = 0f;
            for (int step = 0; step <= 2000; step++)
            {
                float distance = step <= 1000 ? 60f - step * 0.059f : 1f + (step - 1000) * 0.059f;   // 60 m to 1 m and back, 6 cm a frame
                bool now = PersonDoubleRules.Shown(shown, distance * distance, distance, reachIn, reachOut);
                if (now != shown)
                {
                    changes++;
                    inAt = now ? distance : inAt;
                    outAt = now ? outAt : distance;
                    shown = now;
                }
            }
            Check(changes == 2 && Near(inAt, reachIn, 0.07f) && Near(outAt, reachOut, 0.07f), "detailed people: a walk up to somebody and away again at " + angle
                  + " degrees changes their model once each way, at the two distances (" + changes + " changes, in at " + inAt + ", out at " + outAt + ")");

            foreach (float edge in new[] { reachIn, reachOut })
            {
                foreach (bool first in new[] { false, true })
                {
                    shown = first;
                    changes = 0;
                    for (int frame = 0; frame < 3600; frame++)
                    {
                        float distance = edge + 0.5f * (float)Math.Sin(frame * 0.07);
                        bool now = PersonDoubleRules.Shown(shown, distance * distance, distance, reachIn, reachOut);
                        changes += now != shown ? 1 : 0;
                        shown = now;
                    }
                    Check(changes <= 1, "detailed people: a minute of swaying by half a metre at " + edge.ToString("F1") + " m and " + angle
                          + " degrees changes their model once at most (" + changes + ")");
                }
            }
        }
    }

    // Walking backwards past somebody, and turning about them: out of the detailed model 1.5 m behind the camera, back from 0.5 m.
    private static void PeopleBehind()
    {
        float reachIn = PersonDoubleRules.Reach(PersonDoubleRules.NearShare, FootAngle), reachOut = PersonDoubleRules.Reach(PersonDoubleRules.LeaveShare, FootAngle);
        bool shown = true;
        int changes = 0;
        float hid = 0f, back = 0f;
        for (int step = 0; step <= 1000; step++)
        {
            float ahead = step <= 500 ? 2f - step * 0.01f : -3f + (step - 500) * 0.01f;   // from 2 m in front of the camera to 3 m behind it and back
            bool now = PersonDoubleRules.Shown(shown, 4f + ahead * ahead, ahead, reachIn, reachOut);
            if (now != shown)
            {
                changes++;
                hid = now ? hid : ahead;
                back = now ? ahead : back;
                shown = now;
            }
        }
        Check(changes == 2 && Near(hid, -1.5f, 0.02f) && Near(back, -0.5f, 0.02f),
            "detailed people: somebody is not drawn in detail from 1.5 m behind the camera, and is again from 0.5 m (" + changes + " changes, " + hid + ", " + back + ")");
        foreach (bool first in new[] { false, true })
        {
            shown = first;
            changes = 0;
            for (int frame = 0; frame < 3600; frame++)
            {
                float ahead = -1f + 0.45f * (float)Math.Sin(frame * 0.11);   // between the two edges for a minute
                bool now = PersonDoubleRules.Shown(shown, 4f + ahead * ahead, ahead, reachIn, reachOut);
                changes += now != shown ? 1 : 0;
                shown = now;
            }
            Check(changes == 0, "detailed people: nobody flickers between the two edges behind the camera (" + changes + ")");
        }
    }

    // ---------------------------------------------------------------- behind a black screen

    // Somebody of the model: the body they have (0: none yet), the look it wears, and from which frame of the black screen they are known.
    private sealed class KnownModel
    {
        public int Id;
        public int Body;
        public int Look = 1;
        public int FromFrame;   // (the wedding's people come out some frames in)
    }

    // A detailed body of the model: whose body it is on, and the look it was dressed in.
    private sealed class DoubleModel
    {
        public int Body;
        public int Look;
    }

    private sealed class ScreenModel
    {
        public readonly List<DoubleModel> Doubles = new List<DoubleModel>();
        public readonly List<string> Steps = new List<string>();   // what each covered frame of this screen did, for whom
        public double Spent;
        public double LastBegan;   // milliseconds spent when the last step began
        public bool WrongOrder, Beyond;

        // One covered frame, as PersonDoubles.StepOne has it: the list, the rules, one step that costs its time. False if there was nothing to do.
        public bool Frame(List<KnownModel> people, Func<double> takes, int nextBody)
        {
            int count = Math.Min(people.Count, PersonDoubleRules.MostListed);
            int[] bodies = new int[PersonDoubleRules.MostListed], given = new int[PersonDoubleRules.MostListed], on = new int[PersonDoubleRules.Most];
            var settled = new bool[PersonDoubleRules.MostListed];
            for (int i = 0; i < count; i++)
            {
                bodies[i] = people[i].Body;
            }
            for (int d = 0; d < Doubles.Count; d++)
            {
                on[d] = Doubles[d].Body;
            }
            PersonDoubleRules.Assign(bodies, count, on, Doubles.Count, given);
            for (int i = 0; i < count; i++)
            {
                settled[i] = given[i] >= 0 && Doubles[given[i]].Body == people[i].Body && Doubles[given[i]].Look == people[i].Look;
            }
            PersonStep step = PersonDoubleRules.Next(bodies, count, given, settled, Doubles.Count, Spent, PersonDoubleRules.MostBlackMs, out int who);
            if (step == PersonStep.None)
            {
                return false;
            }
            Beyond |= who < 0 || who >= PersonDoubleRules.Most;
            for (int i = 0; i < who; i++)
            {
                WrongOrder |= bodies[i] == 0 || given[i] < 0 || !settled[i];   // somebody listed earlier still needs something
            }
            LastBegan = Spent;
            Spent += takes();
            Steps.Add(step + " " + people[who].Id);
            if (step == PersonStep.Ready)
            {
                people[who].Body = nextBody;
            }
            else if (step == PersonStep.Make)
            {
                Doubles.Add(new DoubleModel());
            }
            else
            {
                Doubles[given[who]].Body = people[who].Body;
                Doubles[given[who]].Look = people[who].Look;
            }
            return true;
        }

        public bool InDetail(KnownModel person)
        {
            return person.Body != 0 && Doubles.Exists(d => d.Body == person.Body && d.Look == person.Look);
        }
    }

    private static void PeopleScreens()
    {
        PeopleFault order = new PeopleFault(), beyond = new PeopleFault(), over = new PeopleFault(), done = new PeopleFault(), amid = new PeopleFault();
        var dice = new Random(4711);
        int nextBody = 5000, screens = 0, amidSeen = 0;
        for (int round = 0; round < 400; round++)
        {
            var city = new ScreenModel();
            var known = new List<KnownModel>();
            int people = dice.Next(0, PersonDoubleRules.MostListed + 1), thisRound = round;
            for (int i = 0; i < people; i++)
            {
                known.Add(new KnownModel { Id = i + 1, Body = dice.Next(3) == 0 ? nextBody++ : 0 });
            }
            double slow = round % 4 == 0 ? 120.0 : 25.0;   // milliseconds a step may take: a slow computer among them
            Func<double> takes = () => 5.0 + dice.NextDouble() * slow;
            for (int door = 0; door < 6; door++)
            {
                screens++;
                city.Spent = 0.0;
                city.Steps.Clear();
                city.WrongOrder = city.Beyond = false;
                int frames = dice.Next(1, 61), thisDoor = door;
                foreach (KnownModel person in known)
                {
                    person.FromFrame = dice.Next(5) == 0 ? dice.Next(0, frames) : 0;
                    person.Look += dice.Next(6) == 0 ? 1 : 0;   // dressed as somebody else has since the last door
                }
                bool idle = false;
                for (int frame = 0; frame < frames; frame++)
                {
                    int thisFrame = frame;
                    List<KnownModel> now = known.FindAll(p => p.FromFrame <= thisFrame);   // asked on every covered frame
                    idle = !city.Frame(now, takes, nextBody++);
                    over.Unless(idle || city.LastBegan < 250.0, () => "a step begun at " + city.LastBegan + " ms");
                }
                order.Unless(!city.WrongOrder, () => "round " + thisRound + ", door " + thisDoor + ": " + string.Join(", ", city.Steps));
                beyond.Unless(!city.Beyond && city.Doubles.Count <= PersonDoubleRules.Most, () => "round " + thisRound + ", door " + thisDoor);
                if (!idle || city.Spent >= 250.0)
                {
                    continue;   // not enough frames or time: the next door
                }
                for (int i = 0; i < Math.Min(known.Count, PersonDoubleRules.Most); i++)
                {
                    KnownModel person = known[i];
                    amidSeen += person.FromFrame > 0 ? 1 : 0;
                    amid.Unless(city.InDetail(person), () => "round " + thisRound + ", door " + thisDoor + ", person " + person.Id + " known from frame " + person.FromFrame + " of " + frames);
                }
            }
            // Nothing more changes: whatever was left is done behind the doors that follow, however short each is.
            for (int door = 0; door < 40; door++)
            {
                city.Spent = 0.0;
                city.Frame(known, takes, nextBody++);
            }
            for (int i = 0; i < Math.Min(known.Count, PersonDoubleRules.Most); i++)
            {
                KnownModel person = known[i];
                done.Unless(city.InDetail(person), () => "round " + thisRound + ", person " + person.Id);
            }
        }
        Check(screens == 2400 && over.Times == 0, "detailed people: no step begins once a black screen has had its quarter of a second, over " + screens + " of them" + over);
        Check(order.Times == 0, "detailed people: the steps go to the first of the list who needs one" + order);
        Check(beyond.Times == 0, "detailed people: no step for anybody after the third, and no fourth body" + beyond);
        Check(amidSeen > 100 && amid.Times == 0,
            "detailed people: somebody who comes out while the screen is black is made ready behind that very screen while its time lasts (" + amidSeen + " seen)" + amid);
        Check(done.Times == 0, "detailed people: what one black screen had no time for is done behind the next ones" + done);
        Check(Near((float)PersonDoubleRules.MostBlackMs, 250f), "detailed people: a quarter of a second behind one black screen");

        // The wedding by itself: the partner is out, Mom only from the third frame, and both are in detail at the fade in.
        var day = new ScreenModel();
        KnownModel partner = new KnownModel { Id = 1, Body = 1 }, mother = new KnownModel { Id = 2, Body = 2, FromFrame = 3 };
        for (int frame = 0; frame < 12; frame++)
        {
            day.Frame(frame < mother.FromFrame ? new List<KnownModel> { partner } : new List<KnownModel> { partner, mother }, () => 30.0, 9);
        }
        Check(day.InDetail(partner) && day.InDetail(mother) && string.Join(", ", day.Steps) == "Make 1, Dress 1, Make 2, Dress 2",
            "detailed people: at the wedding the partner and then Mom, out three frames later, are ready behind the one black screen (" + string.Join(", ", day.Steps) + ")");
    }

    // ---------------------------------------------------------------- the sources

    private static void PeopleSources()
    {
        string scripts = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string one = Source(scripts, @"Character\PersonDouble.cs"), all = Source(scripts, @"Character\PersonDoubles.cs"), tests = Source(scripts, @"Character\PersonDoubles.Tests.cs");
        string together = one + all + tests;
        Check(one.Length > 0 && all.Length > 0 && tests.Length > 0, "detailed people: their sources are where the check looks");
        foreach (string never in new[] { "SuspendHair", "ResumeHair", "Manage(", "Looks.Hidden", "SceneFinds.Hidden", "ScenePrewarm.", "GraphicsGame", "GraphicsDirector", "FindPreview" })
        {
            Check(!together.Contains(never), "detailed people: never " + never);
        }

        // The work has one place: the step; and the step two callers, behind the game's black screen and behind the loading screen.
        string step = Body(all, "private bool StepOne("), stepped = Body(all, "private bool Step("), tick = Body(all, "private void Tick()");
        Check(Count(together, "PersonDouble.Make(") == 1 && Body(all, "private void MakeOne(").Contains("PersonDouble.Make(") && Count(together, "MakeOne(") == 2 && step.Contains("MakeOne("),
            "detailed people: a body is copied in the step only");
        Check(Count(all + tests, ".Dress(") == 1 && Body(all, "private void DressOne(").Contains(".Dress(") && Count(together, "DressOne(") == 2 && step.Contains("DressOne("),
            "detailed people: one is dressed in the step only");
        Check(Count(all, "CharacterBridges.Ready(") == 1 && Count(all, "ReadyOne(") == 2 && step.Contains("ReadyOne("), "detailed people: a simple body is made ahead in the step only");
        Check(Count(all, "StepOne(") == 2 && stepped.Contains("StepOne(") && Count(all, "Step(PersonDoubleRules.MostBlackMs)") == 1 && Count(all, "Step(double.MaxValue)") == 1
              && Body(all, "private void Covered()").Contains("Step(PersonDoubleRules.MostBlackMs)") && Body(all, "private bool LoadStep()").Contains("Step(double.MaxValue)"),
            "detailed people: the step is taken behind a black screen, with its limit, and behind the loading screen");
        Check(Regex.IsMatch(step, @"if \(ReadyOne\([^;{]*\)\)\s*\{\s*return true;") && Regex.IsMatch(step, @"MakeOne\(began\);\s*return true;")
              && Regex.IsMatch(step, @"DressOne\([^;]*\);\s*return true;"), "detailed people: whatever a step has built, the frame has had its work");
        int fading = tick.IndexOf("!UI.UiFader.isFading", StringComparison.Ordinal), black = tick.IndexOf("UI.Load.LoadScene.isLoading || !SceneFinds.Covered", StringComparison.Ordinal);
        int work = tick.IndexOf("Covered();", StringComparison.Ordinal);
        Check(fading >= 0 && black > fading && work > black && Count(all, " Covered();") == 1, "detailed people: in play one flag is asked, and the work waits for a screen that is wholly black");
        Check(Body(all, "private void Awake()").Contains("if (Settings.CharacterHighDetailPeople)") && Count(all, "LoadHold.Add(") == 1 && Count(all, "LoadStep") == 2,
            "detailed people: the loading screen is held for them only with the option on");
        int gathered = step.IndexOf("Gather();", StringComparison.Ordinal), assigned = step.IndexOf("PersonDoubleRules.Assign(", StringComparison.Ordinal);
        Check(gathered >= 0 && assigned > gathered && step.IndexOf("PersonDoubleRules.Next(", StringComparison.Ordinal) > assigned, "detailed people: the step goes by the rules checked here");
        Check(stepped.Contains("Random.State dice = Random.state;") && PeopleAfter(stepped, "finally", "Random.state = dice;"), "detailed people: the engine's dice are put back after every step");

        // A frame's work: nothing made, nothing looked up, nothing searched for, no string and no lambda.
        foreach ((string code, string member) in new[]
                 {
                     (one, "internal void Follow("), (one, "private void Draw("), (one, "private void Pose("), (one, "internal void PutAway("), (all, "private void Follow("),
                     (all, "private bool Eye("), (all, "private void Tick(")
                 })
        {
            string body = Body(code, member).Replace("SceneFinds.Covered", string.Empty);   // (a property's name, not a search)
            foreach (string never in new[] { "new ", "Find", "GetComponent", "=>", "\"", "foreach" })
            {
                Check(body.Length > 0 && !body.Contains(never), "detailed people: " + member + " has no " + never.Trim() + ", being asked every frame");
            }
        }
        string cares = Body(one, "internal void Follow(");
        Check(!cares.Contains("SetAppearance") && !cares.Contains("Dress("), "detailed people: nobody is dressed as they are followed");

        // The dress: the hair finish while the parts draw, the face asked of the kept looks first, its dice put back.
        string wear = Body(one, "private string Wear("), face = Body(one, "private void Face(");
        int finish = wear.IndexOf(".Other(", StringComparison.Ordinal), off = wear.IndexOf("forceRenderingOff = true", StringComparison.Ordinal);
        int dressed = wear.IndexOf(".SetAppearance(", StringComparison.Ordinal), on = wear.IndexOf("forceRenderingOff = false", StringComparison.Ordinal);
        Check(dressed >= 0 && finish > dressed && off > finish, "detailed people: the hair finish is taken up before the parts are kept off the picture (hair that is not drawn is not seen as hair)");
        Check(on >= 0 && dressed > on, "detailed people: the last person's parts may draw again before the next are dressed");
        int kept = face.IndexOf("PersonLooks.TryGet(seed", StringComparison.Ordinal), rolled = face.IndexOf(".RandomizeElements(", StringComparison.Ordinal);
        int cleared = face.IndexOf("ResetAllBlendShapes()", StringComparison.Ordinal), scratch = face.IndexOf("_look.data = _roll;", StringComparison.Ordinal);
        Check(kept >= 0 && scratch > kept && cleared > scratch && rolled > cleared && PeopleAfter(face, "finally", "Random.state = dice;"),
            "detailed people: the face is the contact picture's, rolled on a record nobody wears, and the engine's dice are put back");
        Check(Count(one, "new Color32(58, 38, 22, 255)") == 1, "detailed people: eyes without a kept colour are brown, and count as kept");
        string make = Body(one, "internal static PersonDouble Make(");
        Check(make.Contains("PlayerDouble.KeepOnDouble") && make.Contains("LayerHelper.HumanLayerIndex") && make.Contains("skipMeshMerging = true"),
            "detailed people: a copy is stripped as the player's is, on the layer of the city's people, and never merged");
        Check(all.Contains("CharacterTools.FindPortraitCharacter()") && all.Contains("IsCompleteHighSet("), "detailed people: copied from the contact pictures' character, if it is whole");

        // Off until it is chosen, and on this machine's picture only.
        Check(Source(scripts, @"Core\Settings.cs").Contains("public static bool CharacterHighDetailPeople = false;"), "detailed people: off until the player switches it on");
        foreach (string never in new[] { "PlayerPrefs", "modData", "GoingPublic" })
        {
            Check(!together.Contains(never), "detailed people: nothing saved or sent (" + never + ")");
        }
        Check(tests.Contains("!cardTimed ? GraphicsRules.NotJudged") && Count(tests, "_held = false;") >= 3,
            "detailed people: the cost test judges no time it was not given, and always lets the detailed model go on");
        Check(Regex.IsMatch(tests, @"!timed \|\| !cardTimed \? ""reallife_people_cost_untimed"" : unsure \? ""reallife_people_cost_unsure"" : ""reallife_people_cost_done""")
              && tests.Contains("bool unsure = mainVerdict == GraphicsRules.Unsure || cardVerdict == GraphicsRules.Unsure;"),
            "detailed people: the cost test's notice gives its figures only where both times were read and the pairs agree");
        Check(!Regex.IsMatch(together, @"Logger\??\.Info\(") && Body(all, "private static void Write(").Contains("Meta.Dev.Always(Logger, line);")
              && Count(all, " Write(\"Detailed people check (") == 5 && Count(tests, "Meta.Dev.Always(Logger, ") == 2,
            "detailed people: the first line of each kind is in every log, with the diagnostics off too (the logger alone would drop it)");

        // Who: only people the player has met, the family's two, the roommate.
        string links = Source(scripts, @"Wiring\Wiring.KnownPeopleLinks.cs");
        Check(links.Contains("who != null && who.Met") && links.Contains("plan != null && plan.Met") && links.Contains("KnownOut(0)") && links.Contains("KnownOut(2)")
              && Count(links, "KnownOut(") == 2, "detailed people: somebody from the social life only once met, the partner and Mom, never an officiant or a guest");
        Check(Source(scripts, @"Family\FamilyCast.cs").Contains("_known[slot] = look == FamilyLook.Partner || look == FamilyLook.PartnerFormal || look == FamilyLook.Mother;"),
            "detailed people: who a family slot holds is noted as they are put out");
    }

    // Whether the second text comes after the first in this code.
    private static bool PeopleAfter(string code, string first, string second)
    {
        int at = code.IndexOf(first, StringComparison.Ordinal);
        return at >= 0 && code.IndexOf(second, at, StringComparison.Ordinal) > at;
    }

    // A body made ahead is taken by the cast as it is: the same stamp, the roommate's record put right first, and a fault that ends nothing.
    private static void PeopleStamps()
    {
        string scripts = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string family = Source(scripts, @"Family\FamilyCast.cs"), social = Source(scripts, @"Social\SocialCast.cs"), mate = Source(scripts, @"Home\Roommates\RoommateCast.cs");
        string readyPartner = Body(family, "internal CityPerson ReadyPartner("), readyFriend = Body(social, "internal CityPerson Ready("), readyMate = Body(mate, "internal CityPerson Ready(");
        Check(family.Contains("case FamilyLook.Partner: return LookId(Partner.Seed, Partner.Female, false);") && family.Contains("private static long LookId(int seed, bool female, bool formal)")
              && readyPartner.Contains("long wanted = LookId(seed, female, false);") && readyPartner.Contains("_worn[0] = wanted;"),
            "detailed people: the partner made ahead has the stamp the family looks for, from what it was given");
        Check(Count(mate, "= LookId(who);") == 2 && readyMate.Contains("= LookId(who);") && readyMate.Contains("_worn = look;"),
            "detailed people: the roommate made ahead has the stamp the flat looks for");
        Check(readyFriend.Contains("_wears[slot] = who.Index;") && readyFriend.Contains("_wears[i] == keep"),
            "detailed people: a friend made ahead is known by their number, on a body nobody else on the list wears");
        Check(PeopleAfter(readyMate, "SocialCatalogue.FixedFor(who", "= LookId(who);"), "detailed people: the roommate's record is put right before their look is numbered");
        foreach ((string body, string whose) in new[] { (readyPartner, "the family's"), (readyFriend, "the social life's"), (readyMate, "the roommate's") })
        {
            Check(body.Length > 0 && !body.Contains("ailed = true"), "detailed people: a fault in making " + whose + " body ahead does not switch that cast off");
            Check(PeopleAfter(body, "BeginAhead()", "finally") && PeopleAfter(body, "finally", "EndAhead("), "detailed people: " + whose + " body goes back on its shelf whatever happens");
        }
        Check(PeopleAfter(Body(Source(scripts, @"CityLife\CityPerson.Ahead.cs"), "internal void BeginAhead()"), "navmeshAgent.enabled = false", "SetActive(true)"),
            "detailed people: a body on the shelf is switched on with its agent off");
    }
}

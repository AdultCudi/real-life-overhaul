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
// time, a list that changes while the screen is black, and looks that change between screens; a camera that draws behind
// the screens and one that does not, for the first draw of whoever is dressed.
// Over the sources: the work is done in the one step a frame behind a loading or black screen and nowhere else, and so is the
// first draw; nothing in the frame's work makes, looks up, searches for or switches on anything; the hair finish is taken up
// before the parts are kept off the picture, waited for only while it can come, and freed with the copy; a dressing that fails
// leaves nothing standing; the casts' bodies are stamped as the casts themselves stamp them, and a fault there switches no cast off.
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
        Check(Near(PersonDoubleRules.Reach(PersonDoubleRules.FirstShare, FootAngle), 3.4f, 0.06f), "detailed people: for the first draw they stand 3.4 m before the camera at 55 degrees");
        foreach (float angle in new[] { 25f, 49f, 55f, 63f })
        {
            float reachIn = PersonDoubleRules.Reach(PersonDoubleRules.NearShare, angle), reachOut = PersonDoubleRules.Reach(PersonDoubleRules.LeaveShare, angle);
            float stand = PersonDoubleRules.Reach(PersonDoubleRules.FirstShare, angle), seen = 2f * stand * (float)Math.Tan(angle * Math.PI / 360.0);
            Check(stand > 2f && stand < reachIn && seen > 3f, "detailed people: at " + angle + " degrees they stand nearer for the first draw than they are drawn from, "
                  + "with over 3 m of height in the picture, so that somebody tall is whole in it (" + stand + " m, " + seen + " m)");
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

    // A detailed body of the model: whose body it is on, the look it was dressed in, and whether a camera has drawn it since.
    private sealed class DoubleModel
    {
        public int Body;
        public int Look;
        public bool Ahead;   // it stands before the camera in this frame
        public bool Drawn;
    }

    private sealed class ScreenModel
    {
        public readonly List<DoubleModel> Doubles = new List<DoubleModel>();
        public readonly List<string> Steps = new List<string>();   // what each covered frame of this screen did, for whom
        public double Spent;
        public double LastBegan;   // milliseconds spent when the last step began
        public double Limit = PersonDoubleRules.MostBlackMs;
        public bool WrongOrder, Beyond;
        public bool Draws = true;   // the camera draws behind this screen
        public int Tries;           // frames in a row it drew nobody who stood before it
        public int Stood;           // frames of this screen in which somebody stood there

        public void Begin()
        {
            Spent = 0.0;
            Steps.Clear();
            WrongOrder = Beyond = false;
            Tries = Stood = 0;
        }

        // One covered frame, as PersonDoubles.Tick has it: whoever stood before the camera is taken back, a step is made, and whoever is
        // dressed and was never drawn stands there for this frame. False if no step was due.
        public bool Frame(List<KnownModel> people, Func<double> takes, int nextBody)
        {
            TakeBack();
            bool built = Work(people, takes, nextBody);
            if (PersonDoubleRules.FirstDue(Undrawn(), Tries))
            {
                Stood++;
                Doubles.ForEach(d => d.Ahead = d.Body != 0 && !d.Drawn);
            }
            return built;
        }

        // The start of every frame, and so of the first one in play after a screen too.
        public void TakeBack()
        {
            if (Doubles.Exists(d => d.Ahead))
            {
                Tries = PersonDoubleRules.Tries(Tries, Draws ? Doubles.FindAll(d => d.Ahead).Count : 0);
                Doubles.ForEach(d => d.Drawn |= d.Ahead && Draws);
                Doubles.ForEach(d => d.Ahead = false);
            }
        }

        public int Undrawn()
        {
            return Doubles.FindAll(d => d.Body != 0 && !d.Drawn).Count;
        }

        // The step, as PersonDoubles.StepOne has it: the list, the rules, one step that costs its time. False if there was nothing to do.
        private bool Work(List<KnownModel> people, Func<double> takes, int nextBody)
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
            PersonStep step = PersonDoubleRules.Next(bodies, count, given, settled, Doubles.Count, Spent, Limit, out int who);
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
                Doubles[given[who]].Drawn = false;
            }
            return true;
        }

        // Drawn in detail in play: dressed as they are now, and drawn once behind a screen.
        public bool InDetail(KnownModel person)
        {
            return person.Body != 0 && Doubles.Exists(d => d.Body == person.Body && d.Look == person.Look && d.Drawn && !d.Ahead);
        }
    }

    private static void PeopleScreens()
    {
        PeopleFault order = new PeopleFault(), beyond = new PeopleFault(), over = new PeopleFault(), done = new PeopleFault(), amid = new PeopleFault(), first = new PeopleFault();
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
                city.Begin();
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
                city.TakeBack();   // the first frame after it
                first.Unless(city.Undrawn() == 0 && city.Stood <= frames && !city.Doubles.Exists(d => d.Ahead),
                    () => "round " + thisRound + ", door " + thisDoor + ": " + city.Undrawn() + " of " + city.Doubles.Count);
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
                city.Begin();
                city.Frame(known, takes, nextBody++);
                city.TakeBack();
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
        Check(first.Times == 0, "detailed people: whoever is dressed behind a black screen is drawn for the first time behind that very screen, if only one frame of it is left" + first);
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
        PeopleFirstDraws();
    }

    // A camera that draws nothing behind a screen: nobody is in detail in play, the tries end, and the next screen it draws behind puts it right.
    // And the loading screen, which is held until the steps and the first draws are done: never for longer than the tries.
    private static void PeopleFirstDraws()
    {
        Check(PersonDoubleRules.MostTries == 5 && !PersonDoubleRules.FirstDue(0, 0) && PersonDoubleRules.FirstDue(1, 4) && !PersonDoubleRules.FirstDue(3, 5)
              && PersonDoubleRules.Tries(3, 0) == 4 && PersonDoubleRules.Tries(4, 1) == 0,
            "detailed people: five frames in a row that draw nobody end the tries of a screen, and one that draws somebody starts the count again");
        var blind = new ScreenModel { Draws = false };
        var two = new List<KnownModel> { new KnownModel { Id = 1, Body = 1 }, new KnownModel { Id = 2, Body = 2 } };
        for (int frame = 0; frame < 40; frame++)
        {
            blind.Frame(two, () => 30.0, 9);
        }
        blind.TakeBack();
        Check(string.Join(", ", blind.Steps) == "Make 1, Dress 1, Make 2, Dress 2" && blind.Stood == PersonDoubleRules.MostTries && !two.Exists(blind.InDetail),
            "detailed people: where no camera draws behind a screen nobody is drawn in detail in play, and it is tried five times (" + blind.Stood + ")");
        blind.Begin();
        blind.Draws = true;
        blind.Frame(two, () => 30.0, 9);
        blind.TakeBack();
        Check(blind.Steps.Count == 0 && blind.Stood == 1 && two.TrueForAll(blind.InDetail),
            "detailed people: ...and one covered frame of the next screen is enough for everybody, with nothing made again");

        foreach (bool draws in new[] { true, false })
        {
            for (int people = 0; people <= PersonDoubleRules.Most; people++)
            {
                var load = new ScreenModel { Limit = double.MaxValue, Draws = draws };
                var waiting = new List<KnownModel>();
                for (int i = 0; i < people; i++)
                {
                    waiting.Add(new KnownModel { Id = i + 1 });
                }
                int frames = 0, stood;
                bool built;
                do
                {
                    stood = load.Stood;
                    built = load.Frame(waiting, () => 30.0, 100 + frames++);
                }
                while ((built || load.Stood > stood) && frames < 1000);
                int steps = load.Steps.Count, most = steps + (draws || people == 0 ? 1 : PersonDoubleRules.MostTries);   // the last one finds nothing left to do
                Check(steps == people * 3 && frames <= most && waiting.TrueForAll(p => load.InDetail(p) == draws), "detailed people: the loading screen is held for " + people + " of them until "
                      + (draws ? "each has been drawn once" : "the tries are used up, where no camera draws there") + ", and no longer (" + steps + " steps, " + frames + " frames)");
            }
        }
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

        // The first draw: in the covered frame of the dressing, taken back as the next frame begins, and nobody in play before it.
        string draws = Body(all, "private void FirstDraws("), back = Body(all, "private void TakeBack(");
        string ahead = Body(one, "internal void StandAhead("), stepBack = Body(one, "internal bool StepBack(");
        int taken = tick.IndexOf("TakeBack();", StringComparison.Ordinal), followed = tick.IndexOf("Follow(on);", StringComparison.Ordinal);
        Check(taken >= 0 && followed > taken && followed < fading && Regex.IsMatch(tick, @"if \(_ahead\)\s*\{\s*TakeBack\(\);"),
            "detailed people: whoever stood before the camera is taken back before anything else of the next frame, whatever the screen does by then");
        Check(Count(all, " FirstDraws();") == 2 && Regex.IsMatch(tick, @"\sCovered\(\);\s*FirstDraws\(\);")
              && Regex.IsMatch(tick, @"if \(_screen && _loading && UI\.Load\.LoadScene\.isLoading\)\s*\{\s*FirstDraws\(\);\s*return;"),
            "detailed people: the first draw is asked for in the covered frame of the dressing and behind the loading screen while that is up, and nowhere else");
        Check(Regex.IsMatch(draws, @"^\{\s*if \(!PersonDoubleRules\.FirstDue\(Undrawn\(\), _tries\) \|\| !SceneFinds\.Black \|\| \(!_loading && !ScreenshotController\.uiIsVisible\)\)\s*\{\s*return;"),
            "detailed people: nobody stands before the camera but on a frame that is black, with the interface that makes it black on the screen");
        Check(Count(together, ".StandAhead(") == 1 && draws.Contains(".StandAhead(") && Count(together, ".StepBack(") == 1 && back.Contains(".StepBack("),
            "detailed people: ...and only there");
        Check(one.Contains("internal bool Out => _usable && !_undrawn && !_body.Lost") && Body(one, "internal bool Dress(").Contains("_usable = _undrawn = Why == null;")
              && Count(one, "_undrawn = ") == 3 && stepBack.Contains("_undrawn = !seen;") && stepBack.Contains(".isVisible"),
            "detailed people: after every dressing they stay in the simple model until a camera has drawn the detailed one behind a screen");
        Check(ahead.Contains("allowOcclusionWhenDynamic = false") && stepBack.Contains("allowOcclusionWhenDynamic = true") && stepBack.Contains("forceRenderingOff = true"),
            "detailed people: a wall does not leave the first draw out, and it is off the picture again after it");
        Check(Body(all, "private void ScreenOver(").Contains("blind ? \"FAIL"), "detailed people: a black screen behind which no camera draws is a FAIL in the log, as nobody would ever be in detail");

        // A frame's work: nothing made, nothing looked up, nothing searched for, no string, no lambda, and no object switched on or off (a body is a few hundred of them).
        foreach ((string code, string member) in new[]
                 {
                     (one, "internal void Follow("), (one, "private void Draw("), (one, "private void Pose("), (one, "internal void PutAway("), (all, "private void Follow("),
                     (all, "private bool Eye("), (all, "private void Tick("), (one, "internal void StandAhead("), (one, "internal bool StepBack("), (all, "private void FirstDraws("),
                     (all, "private void TakeBack("), (all, "private int Undrawn(")
                 })
        {
            string body = Body(code, member).Replace("SceneFinds.Covered", string.Empty).Replace("SceneFinds.Black", string.Empty);   // (a property's name, not a search)
            foreach (string never in new[] { "new ", "Find", "GetComponent", "=>", "\"", "foreach", "SetActive(" })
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
        int swept = wear.IndexOf("GetComponentsInChildren(false, SwitchedOn)", StringComparison.Ordinal);
        Check(swept > dressed && off > swept && PeopleAfter(wear, "GetComponentsInChildren(false, SwitchedOn)", "SwitchedOn[i].enabled = false;")
              && PeopleAfter(wear, "SwitchedOn[i].enabled = false;", "_parts.Add(part);"),
            "detailed people: whatever of the copy draws is one of its parts or switched off, as it stays switched on while it is not to be seen");
        PeopleLetGo(one, all, scripts);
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

    // Every way a copy ends: a dressing that fails or throws, letting go, destroying it with the hair finish's materials, and a hair finish
    // or a feature that has been switched off.
    private static void PeopleLetGo(string one, string all, string scripts)
    {
        string dress = Body(one, "internal bool Dress("), go = Body(one, "internal void LetGo("), destroy = Body(one, "internal void Destroy(");
        Check(Regex.IsMatch(dress, @"try\s*\{[^{}]*\bWear\([^{}]*\}\s*finally\s*\{\s*if \(!_usable\)\s*\{\s*_object\.SetActive\(false\);"),
            "detailed people: a dressing that fails or throws leaves nothing switched on");
        Check(Regex.IsMatch(go, @"if \(_object != null\)\s*\{\s*_object\.SetActive\(false\);") && !go.Contains("return"), "detailed people: one let go is switched off whatever state it is in");
        Check(Body(all, "private void StandDown(").Contains(".LetGo();") && Body(all, "private void DestroyAll(").Contains(".Destroy();") && destroy.Contains("LetGo();"),
            "detailed people: everybody is let go when this stands down, and before they are destroyed");

        string quality = Source(scripts, @"Character\CharacterQuality.cs"), hair = Source(scripts, @"Character\HairLook.cs");
        string ended = Body(quality, "internal void OtherGone("), forget = Body(hair, "public static void Forget(");
        string prune = Body(quality, "private void PruneOthers("), other = Body(quality, "internal void Other(");
        int told = destroy.IndexOf(".OtherGone(_look)", StringComparison.Ordinal), gone = destroy.IndexOf("Object.Destroy(_holder)", StringComparison.Ordinal);
        Check(told >= 0 && gone > told, "detailed people: the hair finish is told of a copy before the engine is (its renderers are gone only at the end of the frame)");
        Check(Regex.IsMatch(destroy, @"finally\s*\{\s*if \(_holder != null\)\s*\{\s*Object\.Destroy\(_holder\);"), "detailed people: a fault in giving one back leaves no copy behind");
        Check(ended.Contains("visualsUpdated -= ") && ended.Contains("_others.RemoveAt(i);") && ended.Contains("HairLook.Forget(character);") && forget.Contains(".IsChildOf(root)")
              && PeopleAfter(forget, ".IsChildOf(root)", "Drop(All[i]);") && PeopleAfter(forget, "Drop(All[i]);", "All.RemoveAt(i);"),
            "detailed people: the finished materials of every style a copy has worn go with it");
        Check(PeopleAfter(prune, "_others.RemoveAt(i);", "HairLook.Prune();"), "detailed people: the finished materials of anybody else who has gone are freed as they are noticed");

        Match settled = Regex.Match(quality, @"internal bool HairSettled => ([^;]*);");
        foreach (string way in new[] { "_hairOn", "_stopped", "!enabled", "!Settings.CharacterHair", "HairTests.FinishOff", "_hairFailed" })
        {
            Check(settled.Success && Array.IndexOf(settled.Groups[1].Value.Split(new[] { " || " }, StringSplitOptions.None), way) >= 0,
                "detailed people: the hair finish is not waited for once it is in or cannot come (" + way + ")");
        }
        Check(Regex.IsMatch(other, @"^\{\s*if \(character == null \|\| _stopped \|\|") && Regex.IsMatch(other, @"if \(_hairOn && _othersFound <= OthersLogged\)"),
            "detailed people: a hair finish that has stopped takes nobody on, and one that is off is not said to be on them");
        string covered = Body(all, "private void Covered("), load = Body(all, "private bool LoadStep(");
        Check(Body(all, "private static bool HairComing(").Contains("return quality == null ? loading : !quality.HairSettled;") && covered.Contains("if (HairComing(false) || ")
              && load.Contains("if (HairComing(true))") && Body(all, "public string Describe(").Contains("HairComing(false)"),
            "detailed people: a hair finish whose part never started is waited for behind the loading screen only, and the F9 report says when somebody waits");
        Check(Regex.IsMatch(load, @"^\{\s*try\s*\{\s*if \(FrameGuard\.Off \|\| !Settings\.CharacterHighDetailPeople \|\| _down\)\s*\{\s*return true;"),
            "detailed people: nothing is made behind the loading screen once the guard has switched the feature off");
        Check(load.Contains("return !Step(double.MaxValue) && !PersonDoubleRules.FirstDue(Undrawn(), _tries);") && Count(all, "Tries(_tries, ") == 2,
            "detailed people: the loading screen is held until everybody dressed is drawn once, or the tries are used up (no camera at all uses them up too)");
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

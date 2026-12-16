using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// docs/standards/performance.md, RLO-PERF-024: one-off work that a moment sets off (a black screen, getting into a car, a
// save) is spread a step a frame or done once, never all of it in the one frame. The owner's beta 6 log (28 Oct 2026) put
// the mod's own worst frames there: the car's handling and power worked out whole as the player got in (15.2 ms), every
// piece waiting for a black screen run in its first frame (13.3 ms; 45.3 ms in beta 4), and the district save's section
// built a formatter for every type of its records again at every save (53 ms of a save frame). Each piece of that work is
// listed with the words that show it is spread or done once, and the words that would show it went back.
internal static partial class Program
{
    // File under Scripts, the method (null: the whole file, its texts read too), words it must hold (all), words it must not hold (any), and why.
    private static readonly (string File, string Method, string[] Must, string[] Not, string Why)[] SpreadWork =
    {
        ("Core/SceneFinds.cs", "OnUpdate", new[] { "RunOne()", "Spread.Frame(" }, new[] { "Run()" },
            "behind a black screen the waiting pieces go one a frame, never all of them in its first frame"),
        ("Core/SceneFinds.cs", "RunOne", new[] { "TriedIn[i] = _blacks", "Call(Work[i]" }, new[] { "for (" },
            "one piece a call: the next not yet tried behind this black screen"),
        ("Seasons/SeasonGame.Coats.cs", "AtDoor", new[] { "DressSome(1)", "PutBack(1)", "ScenePrewarm.NextFrame()" }, new[] { "DressSome(DoorMost)", "PutBack(DoorMost)" },
            "a coat a frame behind the black screen: each is a mesh merge of 1 to 2 ms"),
        ("CityLife/CityPeople.Shelf.cs", "AtDoor", new[] { "ScenePrewarm.NextFrame()", "--_doorLeft" }, new[] { "made < WornAtDoor" },
            "a worn look a frame behind the black screen: each is a mesh merge"),
        ("People/ActorPool.Door.cs", "AtDoor", new[] { "ScenePrewarm.NextFrame()", "--_doorLeft" }, new[] { "made < WornAtDoor" },
            "the street pool's worn looks a frame behind the black screen: each is a mesh merge"),
        ("Core/RealLifeOverhaulMod.cs", null, new[] { "ScenePrewarm.AddLate(\"roads: the lane points put in a grid" }, new[] { "ScenePrewarm.Add(\"roads: the lane points put in a grid" },
            "the lane grid (3.8 ms) is made behind the loading screen, in the game's late call, not at the first black screen"),
        ("Driving/CarTuning.cs", "OnUpdate", new[] { "WorkSlice.Of(SliceMs", "Carry(ref slice" }, new[] { "WorkSlice.Whole", "_handling.Apply(" },
            "the car's sums go a slice of half a millisecond a frame from the frame the player gets in"),
        ("Driving/CarTuning.cs", "Carry", new[] { "slice.More(Heavy(_sums))", "_handling.Step()", "_solve.Step()" }, new string[0],
            "the handling's design and the search for the power a step at a time"),
        ("Driving/CarTuning.cs", null, new string[0], new[] { "CarModel.Solve(" },
            "the whole search for a car's power (24 drives of the model) is for the offline checks, never a frame of play"),
        ("Driving/CarHandling.cs", null, new[] { "_design.Begin(", "_design.Step()" }, new[] { "HandlingModel.Design(" },
            "the whole design of the handling is for the offline checks, never a frame of play"),
        ("Driving/CarHandling.cs", "Make", new[] { "Build(vehicle);" }, new[] { "LiftParts(", "PutOn(", "AddAndOnboardNewComponent(" },
            "the design made and the mod's own tyres and curves filled in a frame of their own, nothing of the car's touched: with the handling put on it was 4.20 ms"),
        ("Driving/CarHandling.cs", "Finish", new[] { "Make()" }, new[] { "Build(" },
            "the frame that puts the handling on finds it made, never builds it again"),
        ("Driving/CarTuning.cs", "OnUpdate", new[] { "_spread.Item((int)Sums.PutBack, began);" }, new string[0],
            "the last car's numbers are taken off in a frame of their own, before the next car's sums: with the first of them it was a frame of 2.19 ms"),
        ("Driving/CarTuning.cs", "Carry", new[] { "_handling.Make()", "_handling.Finish()" }, new string[0],
            "the handling made and the handling put on are a frame apart"),
        ("Core/GameUi/PhoneApps.cs", "Pump", new[] { "WorkSlice.Of(InstallQueue<PhoneApp>.SliceMs", "Waiting.Next(ref slice" }, new[] { "WorkSlice.Whole" },
            "the mod's apps go on the phone one a frame, never all of them in the frame it can first take them (77 ms in the beta 6 log)"),
        ("Core/GameUi/PhoneApps.cs", "Install", new[] { "app.Queue(menu)", "OnPhone(phone, menu, def.Id)" }, new[] { "Put()", "GetComponentsInChildren", "Instantiate(" },
            "an install joins the line; its buttons are made when its turn comes, and the phones are searched for names once"),
        ("Ui/Settings/GuideScreen.cs", "Look", new[] { "WorkSlice.Of(GuideSearch.SliceMs, 1)", "_search.Step(ref slice)" }, new[] { "WorkSlice.Whole", "Hit(" },
            "the Guide's search goes through its pages a slice a frame: after any app was opened each is filled again, 150 pages with 3,800 facts"),
        ("Ui/Settings/GuideScreen.cs", "Ensure", new[] { "_search.Begin(" }, new[] { "Hit(", "BodyOf(", "Step(" },
            "the layout of a letter typed only begins the search, never asks the pages itself"),
        ("Meta/Guide.cs", "Fact", new[] { "Named().TryGetValue(name" }, new[] { "Features.All", "Keys.PrefsId(" },
            "a fact is found by its name in one look-up, never by asking the keys and then feature after feature"),
        ("DistrictSave/DistrictSaveCodec.cs", "Write", new[] { "SerializationPolicy = Policy;" }, new[] { "new SaveGameSerializationPolicy" },
            "one serialization policy for the session, as the game keeps: a new one at every save makes Odin build every formatter again"),
        // The city side's own spikes (the own-spike scan, 28 Oct 2026; perf/city-spikes).
        ("Construction/ConstructionDirector.BareGround.cs", "BareGroundFrame", new[] { "WorkSlice.Of(BareSliceMs", "_bare.Step()" }, new[] { "BuildGroundRules.Audit(" },
            "the load's bare ground check goes a slice of a millisecond a frame (BareAudit): whole in one frame it was 143 and 181 ms"),
        ("Construction/ConstructionDirector.BareGround.cs", null, new string[0], new[] { "BuildGroundRules.Audit(", "while (_bare.Step())" },
            "the whole bare ground check in one go is for the offline checks, never a frame of play"),
        ("Construction/ConstructionDirector.Spaces.cs", "Space", new[] { "LotsFound().First(id)" }, new[] { "for (" },
            "a lot found by its id in one lookup (LotFinder), never a walk over every lot of the district for each column"),
        ("Construction/ConstructionDirector.Spaces.cs", "Before", new[] { "LotsFound().Ending(" }, new[] { "for (" },
            "the lot before one on its strip found in one lookup, never a walk over every lot"),
        ("Construction/ConstructionDirector.Spaces.cs", "After", new[] { "LotsFound().Starting(" }, new[] { "for (" },
            "the lot after one on its strip found in one lookup, never a walk over every lot"),
        ("Traffic/Solid/SolidStreets.cs", "Awake", new[] { "PrewarmStandIns" }, new string[0],
            "the sixteen stand-ins for people in the road are made behind the loading screen: made in the look that first needed one they were 37 ms"),
        ("Traffic/Solid/SolidGame.cs", "MakeNext", new[] { "break;" }, new string[0],
            "in play a stand-in not yet made is made one a look, never all of them at once"),
        ("Traffic/Drivers/CityDrivers.cs", "Awake", new[] { "PrewarmLines" }, new string[0],
            "the two hold lines for the player's car are made behind the loading screen: made in the look that first wanted one they were 9 ms"),
        ("Transport/BusZones.Pieces.cs", "Probe", new[] { "ProbeOne(hid)", "return;" }, new[] { "OnMesh(" },
            "the bus stops' pieces are asked about the walkable ground one a tick: a stop's pieces all fall due together"),
        ("Transport/TransitDirector.cs", "PrewarmDressings", new[] { "while (_spare.Count < AwayMost" }, new string[0],
            "a spare bus body for each bus that may drive off at once is built behind the loading screen, so none is built in a tick of play"),
        ("Tech/Sites/TechSites.cs", "Slow", new[] { "if (pickedBefore || !_hq.Picked)" }, new string[0],
            "the office count never runs in the tick the tech towers are first picked: the two whole-city passes were 12.1 ms in one frame"),
        ("Performance/Tweaks/FarDistricts.cs", "Survey", new[] { "WorkSlice.Of(SliceMs, SurveyLookEvery)" }, new string[0],
            "the far squares' survey looks at the clock every few renderers, so its slice holds"),
        ("Performance/Tweaks/FarDistricts.cs", "Refresh", new[] { "_moves.EnsureCapacity(" }, new string[0],
            "the survey's map of parents is given its room behind the screen, never rebuilt at each doubling in a tick of play"),
        // The city side's first runs (the owner's log of 2 Nov 2026, perf/city-cost): each job's code compiled behind the loading screen, the count spread.
        ("Core/LoadWarm.cs", "Compile", new[] { "WorkSlice.Whole", "WorkSlice.Of(SliceMs, 1)", "ScenePrewarm.NextFrame();" }, new string[0],
            "a job's code is compiled whole only behind the loading screen; behind a black screen in play a slice of a millisecond a frame"),
        ("Traffic/Drivers/CityDrivers.cs", "Awake", new[] { "LoadWarm.Add(", "typeof(DriverGame), typeof(DriverBrakes), typeof(DriverRules), typeof(TrafficTools)" }, new string[0],
            "the city drivers' look is compiled behind the loading screen: compiled in the first look it was 7.2 ms"),
        ("Traffic/Solid/SolidStreets.cs", "Awake", new[] { "LoadWarm.Add(", "typeof(SolidGame), typeof(SolidRules), typeof(SolidBrakes)" }, new string[0],
            "the traffic's look for people in the road is compiled behind the loading screen: compiled in the first look it was 6.9 ms"),
        ("Construction/ConstructionDirector.cs", "Awake", new[] { "BareGroundWarm();" }, new string[0],
            "the bare ground check's code and a column's facts are handed to the loading screen as the director wakes"),
        ("Construction/ConstructionDirector.BareGround.cs", "BareGroundWarm", new[] { "LoadWarm.Add(", "nameof(FactsOf)" }, new string[0],
            "a column's facts are compiled behind the loading screen: compiled in the check's first step they were 3.4 ms"),
        ("Tech/Sites/TechSites.cs", "Census", new[] { "StartCoroutine(Guard.Routine(Count()));" }, new[] { "OfficeCensus.Log(", ".Step(ref" },
            "the office count is begun in a later tick and goes on in a coroutine of its own, never whole in the tick"),
        ("Tech/Sites/TechSites.cs", "Count", new[] { "WorkSlice.Of(CensusSliceMs", "census.Step(ref slice", "yield return null;" }, new[] { "WorkSlice.Whole" },
            "the office count goes a slice of a millisecond a frame, a line a frame after: whole in one tick it was 8.5 ms"),
        ("Core/OfficeCensus.cs", null, new[] { "_count.Step()", "slice.More()" }, new[] { "public static void Log(", "OfficeCount.Whole(" },
            "the census counts a building a step while its slice allows, never the whole city in one call"),
        ("Performance/Tweaks/FarDistricts.cs", "Prewarm", new[] { "LoadWarm.Now(", "WarmMaps();" }, new string[0],
            "the far squares' survey's code and maps are made ready behind the loading screen: its first tick paid for them (3.9 ms)"),
        ("Performance/Tweaks/FarDistricts.cs", "Survey", new[] { "Moves(transform, layer)", "(_mapMask >> layer)" }, new[] { "renderer.gameObject.layer) & 1" },
            "a renderer's layer is read once, for the moving layers and the map both"),
        // The own-spikes scan's app and people leads (28 Oct 2026, perf/app-spikes).
        ("Social/Flare/FlareCityCamera.cs", "Take", new[] { "if (pass > 0)", "pass < Renders", "RenderOne(target)" }, new[] { "_camera.Render()", "i < Renders" },
            "a city photo's two renders go a frame each: both in one frame were 11 to 38 ms"),
        ("Social/Flare/FlareCityCamera.cs", "RenderOne", new[] { "_camera.Render();" }, new[] { "for (", "while (" },
            "one render a call"),
        ("Phone/Contacts/ContactPainter.cs", "OnUpdate", new[] { "_fetch = Ask(p);" }, new[] { "File.", "FileStream", "FileInfo" },
            "a contact's picture file is looked for and read on the worker, never in a frame (26 ms)"),
        ("Phone/Contacts/ContactPainter.cs", "Ask", new[] { "_io.ContinueWith(_ => Read(ask)" }, new[] { "File.", "FileStream", "FileInfo" },
            "the worker reads the file, behind any write or delete given it before"),
        ("Phone/Contacts/ContactPainter.cs", "Use", new string[0], new[] { "File.", "FileStream", "FileInfo" },
            "the main thread only puts the bytes the worker read into the texture"),
        ("Phone/Contacts/ContactPainter.cs", "PaintLogo", new string[0], new[] { "File.", "LogoHelper.GetLogoShapeTexture(", "ReadLogo(" },
            "a logo painted from the game's shape reads the shape's bytes the worker read"),
        ("Phone/Contacts/ContactPainter.cs", "PaintFace", new string[0], new[] { "File." },
            "a kept face is decoded from the bytes the worker read"),
        ("Phone/Contacts/ContactPainter.cs", "Drawn", new[] { "OnWorker(" }, new[] { "File.WriteAllBytes(file, p.Texture" },
            "a face drawn by the portrait camera is written to the cache on the worker"),
        ("Phone/Contacts/ContactPainter.cs", "KeepLogo", new[] { "OnWorker(" }, new string[0],
            "a painted logo is written to the cache on the worker"),
        ("Markets/MarketDirector.cs", "SaveTape", new[] { "tape.Changes != _tapeSaved", "tape.Lines()" }, new[] { "Whole()" },
            "the market's tape is written at a save only if it changed, from the lines it keeps, never made whole again on the main thread"),
        ("Markets/MarketDirector.cs", null, new string[0], new[] { "Tape.Whole()" },
            "the market's tape is never made whole on the main thread: its kept lines are handed to the writer"),
        ("Markets/MarketTape.cs", "Lines", new[] { "_secretLines.CopyTo(", "_envLines.CopyTo(", "_eventLines.CopyTo(" }, new[] { "AppendEnv(", "AppendSecret(", "AppendEvent(" },
            "the tape's lines as they were made: no day written again at a save"),
        ("Civic/CivicDirector.cs", null, new[] { "ScenePrewarm.Add(\"civic: its five people made\", PrewarmCast)" }, new string[0],
            "civic life's five people are made behind the loading screen, not a person every two seconds in play"),
        ("Events/EventDirector.cs", null, new[] { "ScenePrewarm.Add(\"events: the people of fires and street events made\", PrewarmPeople)" }, new string[0],
            "the eight people of fires and street events are made behind the loading screen, not a person every two seconds in play"),
        ("Travel/TravelDirector.cs", null, new[] { "ScenePrewarm.Add(\"travel: the hotel doorman made\", Hotels.PrewarmDoorman)" }, new string[0],
            "the hotel doorman is made behind the loading screen, not as a hotel's door first comes near"),
        ("People/ActorPool.cs", "Prewarm", new[] { "PropLibrary.Ready", "MakeUniformed()" }, new string[0],
            "the street pool's officers and paramedics are made behind the loading screen when their kit is read, not a look every five seconds in play"),
        ("Leisure/Activities/ChessGame.cs", "PutOut", new[] { "_pending = SetUp.OpponentTaken;" }, new[] { "People.Take(", "Watch(city", ".Work(" },
            "the chess table goes out alone, its opponent and its onlooker in the frames after it: all three in one frame were 3.2 ms"),
        ("Leisure/Activities/ChessGame.cs", "Step", new[] { "People.Take(", "Watch(city", "_pending = SetUp.OpponentSeated;", "_pending = SetUp.OnlookerTaken;", "SetUp.OnlookerWatching : SetUp.None" }, new string[0],
            "the opponent taken, then seated, the onlooker taken, then set watching, a frame each: an opponent taken and seated in one frame was 4.84 ms"),
        // The jobs' people who are somebody in particular (10 Dec 2026): up to 1.0.44 two looks could be merged in the frame they appeared.
        ("Jobs/CareerDirector.Boss.cs", "Presence", new[] { "onFoot && nearest != _noRoomAt && LooksReady(nearest)" }, new string[0],
            "a boss is put out only once their look, and the colleague's on a rota day, are on the shelf, put on there only while the player is on foot: "
            + "never for an office the player drives past, or is near while indoors or on a job"),
        ("Jobs/CareerDirector.Boss.cs", "LooksReady",
            new[] { "_cast.WearAhead(who.Seed, who.BossFemale, true, mate ? mateSeed : 0)", "_cast.WearAhead(mateSeed, mateFemale, false, who.Seed)" }, new string[0],
            "the boss's look and the colleague's are put on at the shelf a look at a time: put out as they came, the two were two mesh merges in one frame"),
        ("Jobs/Kinds/LeadJob.cs", "PutStaff", new[] { "Ctx.Cast.ReadyAs(seed, female, false)" }, new string[0],
            "each of a lead's team is put out only when their look is on the shelf or may be built: the two were two mesh merges in the shift's first frame"),
        ("Jobs/Kinds/LeadJob.cs", "NextStaff", new[] { "PutStaff(i);" }, new string[0],
            "whoever of the team waited for their look is put out on a later tick"),
        // The pedestrian signals (15 Dec 2026): some 900 small objects with Uptown's, and what each shows looked up, once a city.
        ("Traffic/Signals/PedSignals.cs", "Piece", new[] { "loading ? WorkSlice.Whole : WorkSlice.Of(SliceMs, 1)", "Spread();", "ScenePrewarm.NextFrame();" }, new string[0],
            "the figures are put on the signal poles whole only behind the loading screen; behind a door's black screen a slice of a millisecond a frame, the rest in the frames after"),
        ("Traffic/Signals/PedSignals.cs", "Step", new[] { "WorkSlice.Of(SliceMs, 1)" }, new[] { "WorkSlice.Whole" },
            "switched on in play, the figures go up a pole at a time in a slice of a millisecond a frame"),
        ("Character/PersonDoubles.cs", "Tick", new[] { "!UI.UiFader.isFading", "!SceneFinds.Covered" }, new[] { "Step(", "Hidden" },
            "a detailed body is copied and dressed behind a black screen at full strength, never in play, in a fade or behind a pause's menu: each takes tens of milliseconds"),
        ("Character/PersonDoubles.cs", "Covered", new[] { "_spread.TotalMs >= PersonDoubleRules.MostBlackMs", "Step(PersonDoubleRules.MostBlackMs);" }, new[] { "while (", "for (" },
            "one of them a frame, and a quarter of a second of them behind one black screen at most"),
        // What the engine does at a mesh's first draw (its skinning buffers, a shader nothing has used yet), and as a few hundred objects are switched on.
        ("Character/PersonDoubles.cs", "Tick", new[] { "TakeBack();", "FirstDraws();" }, new string[0],
            "a detailed body is drawn for the first time behind the screen it was dressed behind, and taken back as the next frame begins: else it is in play, as they come near"),
        ("Character/PersonDoubles.cs", "FirstDraws", new[] { "PersonDoubleRules.FirstDue(Undrawn(), _tries)", "!SceneFinds.Black" }, new[] { "Step(", "Dress" },
            "a first draw belongs on a frame that is black, and is tried on a few of them at most"),
        ("Character/PersonDouble.cs", "Follow", new[] { "PersonDoubleRules.Shown(" }, new[] { "SetActive(" },
            "a detailed body is a few hundred objects: it stays switched on from its dressing, and only its parts' flags change in play"),
        ("Character/PersonDouble.cs", "PutAway", new[] { "Draw(false);" }, new[] { "SetActive(" },
            "a detailed body is a few hundred objects: switched off as its person is hidden, it would be switched on again in play whenever the player turns back")
    };

    private static void SpreadChecks()
    {
        const string rule = "RLO-PERF-024";
        var files = new Dictionary<string, SourceFile>(StringComparer.Ordinal);
        foreach (SourceFile f in Scripts)
        {
            files[f.Rel] = f;
        }
        foreach ((string file, string method, string[] must, string[] not, string why) in SpreadWork)
        {
            string rel = ScriptsDir + "/" + file;
            Examine(rule, rel);
            if (!files.TryGetValue(rel, out SourceFile f))
            {
                Hit(rule, rel, 0, "the file is gone: put the list of spread work right (StandardCheck/SpreadChecks.cs)");
                continue;
            }
            string body = string.Join('\n', f.Bare);   // the whole file: comments blanked, the texts kept
            int line = 1;
            string where = "the file";
            if (method != null)
            {
                Match m = Regex.Match(f.CodeText, @"[\w>\]]\s+" + method + @"\s*\([^;{}]*\)\s*\{");
                if (!m.Success || !f.Block(m.Index, out int open, out int close))
                {
                    Hit(rule, rel, 0, method + " is gone: put the list of spread work right (StandardCheck/SpreadChecks.cs)");
                    continue;
                }
                line = f.LineAt(open);
                body = f.CodeText.Substring(open + 1, close - open - 1);
                where = method;
            }
            foreach (string word in must)
            {
                if (!body.Contains(word))
                {
                    Hit(rule, rel, line, where + " no longer holds \"" + word + "\": " + why);
                }
            }
            foreach (string word in not)
            {
                if (body.Contains(word))
                {
                    Hit(rule, rel, line, where + " holds \"" + word + "\", which does the work whole in one frame: " + why);
                }
            }
        }
    }
    // RLO-PERF-026: a camera drawn by hand (Camera.Render), the file it is in, and the coroutine that waits for the frame's end right before it. In the middle of a
    // frame the engine still holds animation graphs already thrown away, whose lists are freed: posed with one, a person who came into the camera's view damaged
    // the engine's memory, and the game closed (1.0.50, Dec 2026).
    private static readonly (string File, string Coroutine, string Draws)[] HandRenders =
    {
        ("Social/Flare/FlareCityCamera.cs", "Take", "RenderOne(target)"),
        ("Economy/Dealer/Floor/ShowroomPhotos.cs", "Photo", "Take(controller)")
    };

    private static void HandRenderChecks()
    {
        const string rule = "RLO-PERF-026";
        foreach (SourceFile f in Scripts)
        {
            Match drawn = Regex.Match(f.CodeText, @"[Cc]am(era)?\.Render\s*\(\s*\)");
            if (!drawn.Success)
            {
                continue;
            }
            Examine(rule, f.Rel);
            (string file, string coroutine, string draws) = Array.Find(HandRenders, h => ScriptsDir + "/" + h.File == f.Rel);
            if (file == null)
            {
                Hit(rule, f.Rel, f.LineAt(drawn.Index), "a camera is drawn by hand here: do it in a coroutine after FrameEnd.Wait, and list it (StandardCheck/SpreadChecks.cs, HandRenders)");
                continue;
            }
            Match m = Regex.Match(f.CodeText, @"IEnumerator\s+" + coroutine + @"\s*\([^;{}]*\)\s*\{");
            string body = m.Success && f.Block(m.Index, out int open, out int close) ? f.CodeText.Substring(open + 1, close - open - 1) : string.Empty;
            int wait = body.IndexOf("yield return FrameEnd.Wait;", StringComparison.Ordinal), draw = body.IndexOf(draws, StringComparison.Ordinal);
            if (wait < 0 || draw < wait || body.IndexOf("yield return", wait + 10, draw - wait - 10, StringComparison.Ordinal) >= 0)
            {
                Hit(rule, f.Rel, f.LineAt(drawn.Index), coroutine + " no longer waits for the frame's end right before it draws the camera by hand");
            }
        }
    }
}

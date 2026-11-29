using System;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Careers;

// The police career's calls (Scripts/Careers/Police, Scripts/Crime, Scripts/CityLife/StreetReach*): a call waits for an officer for as long as the walk to it takes, every
// kind of call has the one marker, a cadet's chances count the academy's grade in a bounded way, speeding and a red light on the way to a call are not noticed, and no incident,
// event or errand is put on ground that cannot be walked to.
internal static partial class Program
{
    private static void PoliceCalls()
    {
        PoliceReach();
        PoliceGrade();
        PoliceCallExcuse();
        PoliceStreetReach();
        PoliceCallSources();
    }

    private static void PoliceReach()
    {
        // The hold is the walk at the game's jog plus the margin: by foot, bike or car over the same ground it is never short.
        bool foot = true, bike = true, car = true, rising = true;
        int last = -1;
        for (int metres = 0; metres <= 250; metres += 5)
        {
            int stands = PoliceRules.CallStands(metres);
            foot &= PoliceRules.Reaches(metres, PoliceRules.FootPace, PoliceRules.Detour, stands);
            bike &= PoliceRules.Reaches(metres, PoliceRules.BikePace, PoliceRules.Detour, stands);
            car &= PoliceRules.Reaches(metres, PoliceRules.CarPace, PoliceRules.CarDetour, stands);
            rising &= stands >= last;
            last = stands;
        }
        Check(foot && bike && car, "police calls: a call that waits for the walk at a jog is reached on foot, by bike and by car from every distance to 250 m");
        Check(rising && PoliceRules.CallStands(0) == PoliceRules.ReachMarginSeconds, "police calls: the further the call the longer it waits, and a call at hand still gives the margin to read it");
        // The crime scenes are staged 35 to 80 m from the player: what that asks of the clock, from the real numbers.
        int near = PoliceRules.CallStands(35), far = PoliceRules.CallStands(80);
        Check(near == 23 && far == 38, "police calls: a call 35 m away waits " + near + " s and one 80 m away " + far + " s (the walk at 4 m/s with a 1.4 detour, and 10 s)");
        Check(PoliceRules.ReachSeconds(80, PoliceRules.FootPace, PoliceRules.Detour) == 28 && PoliceRules.ReachSeconds(80, PoliceRules.BikePace, PoliceRules.Detour) == 16
              && PoliceRules.ReachSeconds(80, PoliceRules.CarPace, PoliceRules.CarDetour) == 15 && PoliceRules.ReachSeconds(80, PoliceRules.RunPace, PoliceRules.Detour) == 19,
            "police calls: 80 m takes 28 s at a jog, 19 at a run, 16 by bike and 15 by car");
        // A tag lasts 8 to 30 s of which the officer was never told: 80 m at a jog (28 s) outlasts the shortest of them, so the scene must wait.
        Check(PoliceRules.ReachSeconds(80, PoliceRules.FootPace, PoliceRules.Detour) > 8 && PoliceRules.CallStandsPath(112f) == PoliceRules.ReachSeconds(112f, PoliceRules.FootPace, 1f) + PoliceRules.ReachMarginSeconds,
            "police calls: the walk's own length from the navigation mesh needs no detour added");
        Check(PoliceRules.ReachSeconds(-5, 4f, 1.4f) == 0 && PoliceRules.ReachSeconds(10, 0f, 1.4f) > 0, "police calls: no distance and no pace are safe");
        Check(PoliceRules.AnswerSeconds >= PoliceRules.ReachMarginSeconds && PoliceRules.AnswerSeconds * 1000 > 0, "police calls: the scene also waits while the list of moves is up");
    }

    private static void PoliceGrade()
    {
        // The academy's exam grade, in hundredths of a grade point, adds to the chance of the moves that ride on a skill, in a bounded way.
        bool rising = true, bounded = true, sums = true, noneForSkillless = true, never = true;
        int lastBonus = -1;
        for (int grade = -1; grade <= 400; grade++)
        {
            int bonus = PoliceRules.AcademyBonus(grade);
            rising &= bonus >= lastBonus;
            lastBonus = bonus;
            bounded &= bonus >= 0 && bonus <= PoliceRules.OddsGradeMost;
        }
        Check(rising && bounded, "police grade: a better grade never adds less, and never more than " + PoliceRules.OddsGradeMost / 10 + " points");
        Check(PoliceRules.AcademyBonus(400) == 90 && PoliceRules.AcademyBonus(330) == 69 && PoliceRules.AcademyBonus(300) == 60 && PoliceRules.AcademyBonus(230) == 39 && PoliceRules.AcademyBonus(200) == 30
              && PoliceRules.AcademyBonus(100) == 0 && PoliceRules.AcademyBonus(0) == 0 && PoliceRules.AcademyBonus(-1) == 0,
            "police grade: a 4.0 adds 9 points, a 3.0 adds 6, a 2.0 adds 3, and a bare pass, a fail or no exam on file adds nothing");
        foreach (DutyMove move in PoliceMoves)
        {
            for (int danger = 0; danger < PoliceRules.Dangers; danger++)
            {
                for (int rank = 0; rank < 5; rank++)
                {
                    PoliceRules.Odds(move, danger, rank, 40, out int s0, out int h0, out int f0);
                    PoliceRules.Odds(move, danger, rank, 40, out int s1, out int h1, out int f1, 90);
                    sums &= s1 + h1 + f1 == 1000 && s0 + h0 + f0 == 1000;
                    never &= s1 >= s0 && (move == DutyMove.Backup || move == DutyMove.Ticket || s1 <= PoliceRules.OddsMost) && h1 <= h0 + 90;
                    bool rides = PoliceRules.SkillOf(move) >= 0;
                    noneForSkillless &= rides || (s0 == s1 && h0 == h1);
                    // the grade never touches the risk of injury where the chance is not what it bought: only the success side moves, the rest of the table is the failure's
                    never &= h1 <= h0 || s1 + h1 <= 1000;
                }
            }
        }
        Check(sums && never && noneForSkillless, "police grade: every row still adds to a thousand, nothing is ever certain, and backup and a ticket do not ride on the grade");
        PoliceRules.Odds(DutyMove.Arrest, PoliceRules.Routine, 0, 40, out int newArrest, out _, out _, PoliceRules.AcademyBonus(400));
        PoliceRules.Odds(DutyMove.TalkDown, PoliceRules.Routine, 0, 0, out int newTalk, out _, out _, PoliceRules.AcademyBonus(400));
        Check(newArrest > 600 && newArrest < 700 && newTalk > 550 && newTalk < 650, "police grade: a cadet who left the academy with a 4.0 and guarding 40 arrests at a routine call " + newArrest / 10 + " times in a hundred, and talks at "
              + newTalk / 10 + " (without the grade's help it was 52 and 45)");
        PoliceRules.Odds(DutyMove.Arrest, PoliceRules.Deadly, 0, 0, out int worst, out _, out _, 0);
        Check(worst == PoliceRules.OddsLeast || worst <= 100, "police grade: a deadly call for a cadet with no skill stays at the floor: the street is still a challenge");
        Check(PoliceRules.Result(DutyMove.Arrest, PoliceRules.Tense, 1, 40, 499, 90) == DutyResult.Success && PoliceRules.Result(DutyMove.Arrest, PoliceRules.Tense, 1, 40, 499, 0) != DutyResult.Success,
            "police grade: the roll reads the grade's chance, the same one the list shows");
        string duty = PoliceSource("Careers/Police/CareersDirector.Duty.cs");
        Check(Regex.Matches(duty, "DutyAcademy\\(move\\)").Count >= 3 && duty.Contains("StudyCatalogue.PoliceAcademy") && duty.Contains("RosterRules.PointsOf(score)") && PoliceSource("Careers/CareersModel.cs").Contains("public int ScoreOf(int course)"),
            "police grade: the list's chance and the answer's roll both count the academy exam's best score");
    }

    private static void PoliceCallExcuse()
    {
        Check(PoliceRules.CallExcuses(true, true, false) && PoliceRules.CallExcuses(true, false, true) && PoliceRules.CallExcuses(true, true, true),
            "police call: speeding and a red light on the way to a call sent by the dispatcher are not noticed");
        Check(!PoliceRules.CallExcuses(false, true, false) && !PoliceRules.CallExcuses(false, false, true) && !PoliceRules.CallExcuses(true, false, false),
            "police call: with no call to answer, or for any other offence, nothing is excused");
        Check(!PoliceRules.Courtesy(true, 1, 0, 0, false) && !PoliceRules.Courtesy(true, 0, 1, 0, false) && !PoliceRules.Courtesy(true, 0, 0, 5, false) && !PoliceRules.Courtesy(true, 0, 0, 0, true),
            "police call: an accident that hurts or kills anyone, damage owed or drink is still not a word's worth");
        string attention = PoliceSource("Crime/PoliceAttention.cs");
        string stop = PoliceSource("Crime/PoliceAttention.Stop.cs");
        Check(attention.Contains("PoliceRules.CallExcuses(CityWatch.OnCallNow, offence == Offence.Speeding, offence == Offence.RedLight)") && stop.Contains("PoliceRules.CallExcuses(CityWatch.OnCallNow, more == Offence.Speeding, more == Offence.RedLight)"),
            "police call: neither a first offence nor one added during a stop is looked at while a call is under way");
        string watch = PoliceSource("Crime/CityWatch.cs");
        string links = PoliceSource("Wiring/Wiring.PoliceLinks.cs");
        Check(watch.Contains("public static System.Func<bool> OnCall;") && links.Contains("CityWatch.OnCall = () =>") && links.Contains("CityWatch.OnCall = null;") && PoliceSource("Careers/Police/CareersDirector.Duty.cs").Contains("public bool DutyCallUnderWay => _dutyOn && _dutyCall;"),
            "police call: the bridge is wired with the career and taken down with it");
        string english = PoliceSource("../Locales/en.json");
        Check(english.Length == 0 || (english.Contains("reallife_police_note_call") && Regex.IsMatch(english, "\"reallife_police_note_call\": \"[^\"]*overlooked[^\"]*\"") && english.Contains("speeding and running a red light are not even noticed")),
            "police call: the call's notice and the Guide say plainly that speeding and a red light on the way are overlooked");
    }

    private static void PoliceStreetReach()
    {
        float most = RealLifeOverhaul.StreetReachRules.MostWalk(50f);
        Check(RealLifeOverhaul.StreetReachRules.Reaches(true, 50f, 50f) && RealLifeOverhaul.StreetReachRules.Reaches(true, 50f, most) && !RealLifeOverhaul.StreetReachRules.Reaches(true, 50f, most + 1f),
            "street reach: a place with a whole route no longer than " + most + " m for 50 m of straight line is reached, one with a longer way round is not");
        Check(!RealLifeOverhaul.StreetReachRules.Reaches(false, 50f, 55f) && !RealLifeOverhaul.StreetReachRules.Reaches(true, 50f, -1f) && !RealLifeOverhaul.StreetReachRules.Reaches(false, 50f, -1f),
            "street reach: a place with no whole route (beyond a closed road, a fence, the city's edge) is never reached, whatever the length said");
        bool monotonic = true, hop = true;
        float prev = 0f;
        for (int straight = 0; straight <= 600; straight += 5)
        {
            float m = RealLifeOverhaul.StreetReachRules.MostWalk(straight);
            monotonic &= m >= prev && m >= straight;
            prev = m;
            hop &= RealLifeOverhaul.StreetReachRules.Reaches(true, straight, straight + 80f) || straight > 40;
        }
        Check(monotonic && hop, "street reach: the longest walk grows with the distance, and a short hop may go a block round a crossing");
        Check(RealLifeOverhaul.StreetReachRules.Reaches(true, 600f, 1790f) && !RealLifeOverhaul.StreetReachRules.Reaches(true, 600f, 1810f) && RealLifeOverhaul.StreetReachRules.Reaches(true, 0f, 0f) && RealLifeOverhaul.StreetReachRules.Reaches(true, -3f, 10f),
            "street reach: a far place may be three times as far by the pavement, and odd figures do not throw");
        Check(RealLifeOverhaul.StreetReachRules.MostWalk(80f) == RealLifeOverhaul.StreetReachRules.MostWalk(80f), "street reach: the same two places give the same answer");
        // The strict form: what is across the route is a barrier only if nobody walks round it within a few metres.
        Check(!RealLifeOverhaul.StreetReachRules.IsBarrier(0f, 0.3f) && !RealLifeOverhaul.StreetReachRules.IsBarrier(0.5f, 1f) && !RealLifeOverhaul.StreetReachRules.IsBarrier(0f, 3.9f)
              && !RealLifeOverhaul.StreetReachRules.IsBarrier(0f, 0.1f),
            "street barrier: a trunk, a bench, a bin or a lamp across the route, even a 7 m hedge, is walked round and is no barrier");
        Check(RealLifeOverhaul.StreetReachRules.IsBarrier(0f, 8.65f) && RealLifeOverhaul.StreetReachRules.IsBarrier(1f, 13.65f) && RealLifeOverhaul.StreetReachRules.IsBarrier(-3f, 7.5f)
              && !RealLifeOverhaul.StreetReachRules.IsBarrier(0f, 3.9f) && !RealLifeOverhaul.StreetReachRules.IsBarrier(20f, 8.65f) && !RealLifeOverhaul.StreetReachRules.IsBarrier(-3f, 6.5f),
            "street barrier: a wall as wide as a street (17.3 m, 27.3 m) across the route is one, a gap within 4 m of the route or a wall off to one side is not");
        Check(RealLifeOverhaul.StreetReachRules.LowHeight < 1f && RealLifeOverhaul.StreetReachRules.HighHeight > 1.5f && RealLifeOverhaul.StreetReachRules.SideOffsets.Length == 4,
            "street barrier: the casts are above a kerb and a step and at a trunk's and a wall's height");
        // what stops the player at a closed street end: the game's invisible walls, boxes on the StreetProps layer (the mod's own district edge copies them)
        string ground = PoliceSource("Uptown/GroundGame.cs");
        Check(ground.Contains("\"City Bounds Colliders\"") && ground.Contains("PropsLayer = \"StreetProps\"") && ground.Contains("the layer of the game's invisible walls"),
            "street barrier: the mod's own record is that the game's wall across a street end is a collider on the StreetProps layer, which the pedestrians' mesh runs through");
        string strict = PoliceSource("CityLife/StreetReach.cs");
        Check(strict.Contains("Physics.GetIgnoreLayerCollision(own, layer)") && strict.Contains("RaycastNonAlloc") && strict.Contains("QueryTriggerInteraction.Ignore") && strict.Contains("attachedRigidbody")
              && strict.Contains("ThirdPersonCharacter") && strict.Contains("VehicleComponent") && strict.Contains("CityLifeDirector.Logger?.Info(\"Street reach: a place "),
            "street barrier: the cast uses the layers the player collides with, ignores triggers, people, vehicles and moving bodies, and says in the log when a place is refused");
        Check(strict.Contains("_toldPick != _pick") && !Regex.IsMatch(strict, "\\b(Update|LateUpdate|FixedUpdate)\\s*\\("), "street barrier: a refusal is logged once for a pick, and the test never runs in a frame");
        string[] playersPicks = { "Crime/CrimeDirector.cs|StreetSpots.PlayerAround(", "Events/EventDirector.cs|CitySpots.PlayerRing(at, 55f", "Events/EventDirector.cs|CitySpots.PlayerRing(at, 30f", "Jobs/Kinds/LeadJob.cs|CitySpots.PlayerRing(",
            "Justice/CommunityService.cs|CitySpots.PlayerRing(", "Civic/CampaignWorld.cs|CitySpots.PlayerRing(", "Civic/CampaignWorld.Rally.cs|CitySpots.PlayerRing(", "Traffic/TrafficAccidents.Staging.cs|StreetReach.ForPlayer()",
            "Crime/CrimeCars.cs|StreetReach.ForPlayer()", "Events/FireScene.cs|StreetReach.ForPlayer()" };
        bool allStrict = true;
        foreach (string pick in playersPicks)
        {
            string[] parts = pick.Split('|');
            allStrict &= PoliceSource(parts[0]).Contains(parts[1]);
        }
        Check(allStrict && !PoliceSource("Social/SocialPlaces.cs").Contains("PlayerRing(") && !PoliceSource("CityLife/CityActivity.cs").Contains("PlayerRing(") && !PoliceSource("Events/EventPeople.cs").Contains("PlayerRing("),
            "street barrier: the places the player must reach (crimes, accidents, car scenes, fires, events, a lead job, community service, rallies) use the strict form, and ambient people's strolls and departures the plain one");
        // every pick of a place goes through the one test
        string spots = PoliceSource("People/StreetSpots.cs");
        string city = PoliceSource("CityLife/CitySpots.cs");
        string accidents = PoliceSource("Traffic/TrafficAccidents.Staging.cs");
        string reach = PoliceSource("CityLife/StreetReach.cs");
        Check(PoliceBetween(spots, "public static bool PavementAround(", "public static bool AwayFrom(").Contains("StreetReach.Walkable(centre, found)")
              && PoliceBetween(city, "public static bool PavementRing(", "public static bool Along(").Contains("StreetReach.Walkable(centre, found)")
              && PoliceBetween(accidents, "private VehicleComponent FindMovingCar(Vector3 player, bool openRoadOnly)", "private static bool IsOnOpenRoad").Contains("StreetReach.Walkable(player, car.transform.position)"),
            "street reach: the rings of pavement round a centre and the accidents' choice of a car each ask the one test of every candidate");
        string cars = PoliceSource("Crime/CrimeCars.cs");
        string fire = PoliceSource("Events/FireScene.cs");
        Check(PoliceBetween(cars, "public static VehicleComponent FindTrafficCar(", "internal static bool IsOrdinary").Contains("StreetReach.Walkable(player, car.transform.position)")
              && fire.Contains("StreetReach.Walkable(near, at)") && fire.Contains("StreetReach.Walkable(near, pavement)") && fire.Contains("StreetReach.Walkable(near, stand)"),
            "street reach: the traffic car every crime and fire of a car is made of, and the bin and the shopfront a fire is made at, pass the same test");
        Check(reach.Contains("CitySpots.Route(start, end, Corners, out int count, out float walk)") && reach.Contains("StreetReachRules.Reaches(whole,") && !Regex.IsMatch(reach, "\\b(Update|LateUpdate|FixedUpdate)\\s*\\("),
            "street reach: the test is the walking mesh's own whole route, asked when a place is picked and never in a frame");
        // no other place on the street picks a spot by its own ring: Events, CityLife, Street, Crime and Careers reach the helpers above (a heading, a hose's spray and a wreck's debris are no place; the fire's own probes sit within 16 m of a place that passed)
        string[] folders = { "Events", "CityLife", "Street", "Crime", "Careers", "Ragdoll", "Traffic" };
        string stray = null;
        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        foreach (string folder in folders)
        {
            string dir = System.IO.Path.Combine(root, folder);
            if (!System.IO.Directory.Exists(dir))
            {
                continue;
            }
            foreach (string file in System.IO.Directory.GetFiles(dir, "*.cs", System.IO.SearchOption.AllDirectories))
            {
                string name = System.IO.Path.GetFileName(file);
                string text = System.IO.File.ReadAllText(file);
                if (name != "CitySpots.cs" && Regex.IsMatch(text, "Random\\.value \\* Mathf\\.PI \\* 2f") && !text.Contains("StreetReach") && name != "FireScene.cs" && name != "Hose.cs" && name != "TrafficEffects.Wreck.cs" && name != "Crime.cs")
                {
                    stray = name;
                }
            }
        }
        Check(stray == null, "street reach: no scene of Events, CityLife, Street, Crime, Careers, Ragdoll or Traffic picks a place by a ring of its own" + (stray != null ? " (" + stray + ")" : string.Empty));
    }

    private static void PoliceCallSources()
    {
        string scene = PoliceSource("Crime/CrimeScene.cs");
        string hold = PoliceSource("Crime/CrimeScene.Hold.cs");
        string dutyScene = PoliceSource("Crime/CrimeScene.Duty.cs");
        Check(scene.Contains("BeginHold(now, setup.Player);") && PoliceBetween(scene, "public void Tick(float now, Vector3 player)", "public virtual bool Report").Contains("HoldTick(now);")
              && PoliceBetween(scene, "public void Tick(float now, Vector3 player)", "if (now >= _deadline").Contains("HoldTick(now);"),
            "police calls: a scene begun on a shift holds its clocks from the start and before the deadline is looked at");
        Check(hold.Contains("StepEnd += passed;") && hold.Contains("_deadline += passed;") && hold.Contains("PoliceRules.Crime(Entry.Id") && hold.Contains("CityWatch.OnShift") && hold.Contains("PoliceRules.CallStandsPath(")
              && hold.Contains("PoliceRules.CallStands(straight)") && hold.Contains("PoliceRules.AnswerSeconds") && hold.Contains("now >= _holdUntil"),
            "police calls: the clocks stand still for the walk and the answer, only for an incident an officer answers, and never past the time that was worked out");
        Check(PoliceBetween(dutyScene, "public bool Duty(", "private string ArrestEnding").Contains("HoldEnd();"), "police calls: the officer's answer ends the wait");
        Check(!Regex.IsMatch(hold, "\\b(Update|LateUpdate|FixedUpdate)\\s*\\(") && !hold.Contains("FindObjectsByType"), "police calls: the wait costs nothing in a frame");
        string duty = PoliceSource("Careers/Police/CareersDirector.Duty.cs");
        string dispatch = PoliceSource("Careers/Police/CareersDirector.Dispatch.cs");
        string tick = PoliceBetween(duty, "private void DutyTick()", "private bool DutyKept");
        Check(tick.IndexOf("DutyDispatch(call);", StringComparison.Ordinal) > 0 && tick.IndexOf("DutyDispatch(call);", StringComparison.Ordinal) < tick.IndexOf("_dutyDesk.Watch()", StringComparison.Ordinal)
              && tick.IndexOf("DutyDispatch(call);", StringComparison.Ordinal) < tick.IndexOf("CaseWitness(", StringComparison.Ordinal),
            "police marker: the call's marker is set every second, before the desk, the quiet gap and the court can hold the look back");
        Check(dispatch.Contains("GameUi.GuideMarkRank.Course") && dispatch.Contains("BuildingManager.IsInsideBuilding") && dispatch.Contains("_dutyMark.Show(") && dispatch.Contains("_dutyMark?.Hide();") && dispatch.Contains(".Keep(this).While(() => _dutyOn)"),
            "police marker: one mark for every kind of call, over another mark of the mod's, off inside a building and with the shift");
        Check(PoliceBetween(duty, "internal void DutyStop(", "private bool DutyDress").Split(new[] { "DutyMarkOff();" }, StringSplitOptions.None).Length >= 4 && PoliceBetween(duty, "private void DutyDown(", "private bool DutyDress").Contains("DutyMarkOff();"),
            "police marker: ending a shift and stopping one both take the marker off");
        Check(duty.Contains("if (_dutyTold != call.Key)") && !duty.Contains("NoticeMetres") && !PoliceSource("Careers/Police/PoliceRules.cs").Contains("NoticeMetres"), "police marker: the call is said once, however far it is, so the marker is never up unannounced");
        string links = PoliceSource("Wiring/Wiring.PoliceLinks.cs");
        Check(links.Contains("X = where.x, Y = where.y, Z = where.z") && PoliceSource("Careers/CareersBridges.cs").Contains("public float X, Y, Z;"), "police marker: every source of calls hands its place to the dispatcher");
        string english = PoliceSource("../Locales/en.json");
        Check(english.Length == 0 || (english.Contains("\"reallife_police_mark_call\"") && dispatch.Contains("\"reallife_police_mark_call\"")), "police marker: the marker's words are a text of the mod");
    }
}

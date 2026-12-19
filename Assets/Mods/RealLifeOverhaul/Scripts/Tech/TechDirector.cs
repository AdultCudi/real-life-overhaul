using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using BAModAPI;
using Streets;
using UI.Load;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The tech sector and the professions, a partial file and an option for each part. No frame cost: a one-second timer
    /// starts and stops the parts; the work runs on the game's hour and day. A fault switches it off for the session.
    /// </summary>
    public sealed partial class TechDirector : MonoBehaviour
    {
        public const string RolesAppId = "RealLifeOpenRoles";

        public static IModLogger Logger;
        public static TechDirector Instance { get; private set; }

        private Action _onSave, _onHour, _onDay, _hourSeen, _daySeen;
        private Action<Address> _onRegChange, _regChangeSeen;   // a building's record changed: a warehouse may have been taken
        private bool _broken;
        private TechNews _news;
        private GameInstance _newsOf;   // the save _news was read from

        private static GameInstance Save => SaveGameManager.Current;
        private static bool Verbose => Meta.Dev.Verbose;
        private static int Year => GameCalendar.DaysPerYear;

        private void Awake()
        {
            Instance = this;
            GameUi.GameSprites.Want(RolesGlyphs);   // asked for before the one look behind the loading screen (GameSprites.Prewarm)
            GameUi.GameSprites.Want(TechGlyphs);   // asked for before the one look behind the loading screen (GameSprites.Prewarm)
            TalentGame.Logger = Logger;
            HiringGame.Logger = Logger;
            FirmsGame.Logger = Logger;
            SeatGame.Logger = Logger;
            SeatShifts.Logger = Logger;
            MovesGame.Logger = Logger;
            _onSave = OnSave;
            _onHour = Guard.Wrap(OnHour);
            _onDay = Guard.Wrap(OnDay);
            _onRegChange = Guard.Wrap<Address>(OnRegistrationChange);
            _places = new PlaceDays(TechBridges.ComfortAt, TeamWeekOf, PullOfPlace);   // the team meeting's week, and a support company's week on the queue (Tech/Support)
            StartCoroutine(Guard.Routine(Tick()));
            // Its first load after a save compiled behind the loading screen (Core/LoadWarm): 45 to 52 ms in play at a session's first (1.0.50, Dec 2026).
            LoadWarm.Add("tech: its first load after the save compiled", new[] { typeof(TechNews) }, typeof(TechDirector), nameof(Slow), nameof(StartPeople), nameof(StartHiring),
                nameof(StartFirms), nameof(StartStudio), nameof(StartSector), nameof(StartResearch), nameof(StartVenture), nameof(StartInfra), nameof(StartMoney), nameof(StartPartners),
                nameof(StartDeploy), nameof(StartSupport), nameof(StartExits), nameof(StartGains), nameof(StartExitStock), nameof(StartFounding), nameof(StartRivalry));
        }

        private void OnDestroy()
        {
            SaveHook.Drop(_onSave);
            GlobalEvents.onNewHour -= _onHour;
            GlobalEvents.onNewDay -= _onDay;
            GlobalEvents.onBuildingRegistrationChange -= _onRegChange;
            try
            {
                StopParts(false, true);
                _interview?.Dispose();
                _pitch?.Dispose();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private IEnumerator Tick()
        {
            var wait = new WaitForSecondsRealtime(1f);
            while (true)
            {
                yield return wait;
                if (_broken)
                {
                    continue;
                }
                while (StartLine.Holds(StartSeats.Tech))
                {
                    yield return null;   // the first load after a save waits for a frame of its own
                }
                try
                {
                    Slow();
                }
                catch (Exception e)
                {
                    Fault("the timer", e);
                }
            }
        }

        private static readonly int HotTick = HotSpots.Slot("Tech: TechDirector.Tick");
        private void Slow()
        {
            using var hotSpot = HotSpots.Time(HotTick);
            if (Save == null || LoadScene.isLoading || !ModState.Loaded || Meta.SaveTools.Dormant)
            {
                return;
            }
            if (!ReferenceEquals(_newsOf, Save))
            {
                _news = TechNews.Load(Save.modData, TechNews.Key);
                _newsOf = Save;
            }
            StartCards.Keep();   // BizMan's start screen; a null test once it stands
            TechProfitRules.Set(Settings.TechProfitAi, Settings.TechProfitOther);   // the profit options, read where the money is made (two whole numbers, nothing to allocate)
            bool people = Settings.TechPeople;
            if (people && !_peopleOn)
            {
                StartPeople();
            }
            else if (!people && _peopleOn)
            {
                StopPeople(true, false);
            }
            bool jobs = Settings.TechJobs && _peopleOn;
            if (jobs && !_hiringOn)
            {
                StartHiring();
            }
            else if (!jobs && _hiringOn)
            {
                StopHiring(true);
            }
            bool sector = Settings.TechSector && _peopleOn;
            if (sector && !_firmsOn)
            {
                StartFirms();
            }
            else if (!sector && _firmsOn)
            {
                StopFirms(true, false);
            }
            bool studio = _firmsOn && StudioWanted;
            if (studio && !_studioOn)
            {
                StartStudio();
            }
            else if (!studio && _studioOn)
            {
                StopStudio(true);
            }
            bool markets = _firmsOn && SectorWanted;
            if (markets && !_sectorOn)
            {
                StartSector();
            }
            else if (!markets && _sectorOn)
            {
                StopSector(true);
            }
            bool research = Settings.TechResearch && _sectorOn;
            if (research && !_researchOn)
            {
                StartResearch();
            }
            else if (!research && _researchOn)
            {
                StopResearch(true);
            }
            bool startups = Settings.TechStartups && _firmsOn;
            if (startups && !_ventureOn)
            {
                StartVenture();
            }
            else if (!startups && _ventureOn)
            {
                StopVenture(true);
            }
            bool partners = Settings.TechPartners && _sectorOn;
            if (partners && !_partnersOn)
            {
                StartPartners();
            }
            else if (!partners && _partnersOn)
            {
                StopPartners(true);
            }
            bool deploy = Settings.TechDeploy && _firmsOn;
            if (deploy && !_deployOn)
            {
                StartDeploy();
            }
            else if (!deploy && _deployOn)
            {
                StopDeploy(true);
            }
            bool support = Settings.TechSupport && _firmsOn;
            if (support && !_supportOn)
            {
                StartSupport();
            }
            else if (!support && _supportOn)
            {
                StopSupport(true);
            }
            if (_crewsDue && _firmsOn)
            {
                Crews();   // the firms were just read from the save: a desk or a manager may ask for their crews before the Tech app opens or the next day comes
            }
            _interview?.Watch();
            _pitch?.Watch();
            if (_ventureOn)
            {
                KeepMoney();
                if (_exits != null)
                {
                    KeepAgreed();
                }
            }
            if (!_peopleOn)
            {
                return;
            }
            SaveHook.Keep(_onSave);
            EventHold.Keep(ref GlobalEvents.onNewHour, _onHour, ref _hourSeen);
            EventHold.Keep(ref GlobalEvents.onNewDay, _onDay, ref _daySeen);
            if (_rolesApp == null && !_rolesGaveUp)
            {
                InstallRoles();
            }
            if (_firmsOn && _techApp == null && !_techGaveUp)
            {
                InstallTech();
            }
            KeepRegistrationHandler();   // counted whatever the sector does (InCity), a warehouse's flagged
            if (_firmsOn)
            {
                KeepWarehouses();
                DeskSecond();   // a desk of the player's own firm to click, a stint at one watched
            }
        }

        private static readonly int HotOnHour = HotSpots.Slot("Tech: TechDirector.OnHour");
        private void OnHour()
        {
            using var hotSpot = HotSpots.Time(HotOnHour);
            if (_broken || Save == null)
            {
                return;
            }
            try
            {
                if (_peopleOn)
                {
                    MovesHour();
                    PeopleHour();
                }
            }
            catch (Exception e)
            {
                Fault("the hour", e);
            }
        }

        private static readonly int HotOnDay = HotSpots.Slot("Tech: TechDirector.OnDay");
        // The day's stages each under a name of their own (the midnight line of the session record names every part over a tenth of a millisecond).
        private static readonly int HotDayMoves = HotSpots.Slot("Tech: day, moves followed");
        private static readonly int HotDayHiring = HotSpots.Slot("Tech: day, the labour market");
        private static readonly int HotDayPeople = HotSpots.Slot("Tech: day, the professionals");
        private static readonly int HotDayFirms = HotSpots.Slot("Tech: day, firms and data centres");
        private static readonly int HotDayVenture = HotSpots.Slot("Tech: day, startups");
        private static readonly int HotDayApps = HotSpots.Slot("Tech: day, apps redrawn");
        private void OnDay()
        {
            using var hotSpot = HotSpots.Time(HotOnDay);
            if (_broken || Save == null)
            {
                return;
            }
            try
            {
                float started = Time.realtimeSinceStartup;
                if (_peopleOn)
                {
                    using var moves = HotSpots.Time(HotDayMoves);
                    FollowMoves();   // a move made since the last read is followed before the day is worked
                }
                if (_hiringOn)
                {
                    using var hiring = HotSpots.Time(HotDayHiring);   // before the professionals' day, which reads the market's shortages
                    HiringDay(Save.Day);
                }
                if (_peopleOn)
                {
                    using var people = HotSpots.Time(HotDayPeople);   // the game's employees' moods and absences, before its own daily run of them
                    PeopleDay(Save.Day);
                    ManagerDay(Save.Day);   // the firms' named managers run their firms, after the people's own day
                    AskedAfterManagers();   // the requests for a rise they left open are told to the player now
                }
                if (_firmsOn)
                {
                    using var firms = HotSpots.Time(HotDayFirms);   // takings and costs booked into yesterday's statement, before the game's tax reads it
                    FirmsDay(Save.Day);
                    InfraDay(Save.Day);
                }
                if (_deployOn)
                {
                    using var deploy = HotSpots.Time(HotDayDeploy);   // the products at work for clients, after the firms' day
                    DeployDay(Save.Day);
                }
                if (_ventureOn)
                {
                    using var venture = HotSpots.Time(HotDayVenture);   // a sale's money is paid out to the player
                    VentureDay(Save.Day);
                }
                using (HotSpots.Time(HotDayApps))
                {
                    Changed();
                }
                if (Verbose)
                {
                    Logger?.Info("Tech check (day " + Save.Day + "): " + ((Time.realtimeSinceStartup - started) * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms: PASS");
                }
            }
            catch (Exception e)
            {
                Fault("the day", e);
            }
        }

        private static readonly int HotSave = HotSpots.Slot("Tech: TechDirector.OnSave");
        private void OnSave()
        {
            using var hotSpot = HotSpots.Time(HotSave);
            try
            {
                if (Save == null)
                {
                    return;
                }
                if (Save.modData == null)
                {
                    Save.modData = new Dictionary<string, string>();
                }
                WritePeople(Save.modData);
                if (_hiringOn)
                {
                    WriteHiring(Save.modData);
                }
                if (_firmsOn)
                {
                    WriteFirms(Save.modData);
                    WriteInfra(Save.modData);
                }
                if (_studioOn)
                {
                    WriteStudio(Save.modData);
                }
                if (_sectorOn)
                {
                    WriteSector(Save.modData);
                }
                if (_partnersOn)
                {
                    WritePartners(Save.modData);
                }
                if (_deployOn)
                {
                    WriteDeploy(Save.modData);
                }
                if (_supportOn)
                {
                    WriteSupport(Save.modData);
                }
                if (_researchOn)
                {
                    WriteResearch(Save.modData);
                }
                if (_ventureOn)
                {
                    WriteVenture(Save.modData);
                }
                if (_news != null && ReferenceEquals(_newsOf, Save))
                {
                    if (_news.Stories.Count > 0)
                    {
                        Save.modData[TechNews.Key] = _news.Write();
                    }
                    else
                    {
                        Save.modData.Remove(TechNews.Key);
                    }
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>A story for tomorrow's paper (the City Ledger prints what happened the day before).</summary>
        internal void Story(string key, string aName, string a, string bName = "", string b = "")
        {
            if (_news != null && Save != null)
            {
                _news.Add(Save.Day + 1, key, aName, a, bName, b);
            }
        }

        /// <summary>The stories for the paper of a day: the same however often it is asked.</summary>
        public void Stories(int day, List<TechStory> into)
        {
            if (_news != null && !_broken)
            {
                _news.For(day, into);
            }
        }

        private void Fault(string where, Exception e)
        {
            _broken = true;
            Logger?.Error(e);
            try
            {
                StopParts(false, false);
            }
            catch (Exception second)
            {
                Logger?.Error(second);
            }
            Logger?.Warn("Tech: switched off for this session after an error in " + where + ". The game's own staff and businesses are not affected; the files are kept as they were last saved.");
        }

        /// <summary>A notification of the game's that opens the Open Roles app on a tab with a row picked.</summary>
        internal void Tell(NotificationType type, string key, Dictionary<string, string> data, int tab, string pick)
        {
            Notifications.Show(type, key, data, 10f, null, Guard.Wrap(() => OpenRoles(tab, pick)), true, false);
        }

        /// <summary>The open apps are written again.</summary>
        internal void Changed()
        {
            _rolesView?.Changed();
            RolesBadge();
            ChangedTech();
        }

        /// <summary>Stops every part, each before the one it needs; <paramref name="keep"/> saves its state first.</summary>
        private void StopParts(bool keep, bool unloading)
        {
            StopVenture(keep);
            StopFirms(keep, unloading);
            StopHiring(keep);
            StopPeople(keep, unloading);
        }

        /// <summary>For the save tools: every part stops, its state saved first; the timer starts each again if its option is on.</summary>
        public void StopAll()
        {
            try
            {
                StopParts(true, false);
            }
            catch (Exception e)
            {
                Fault("the save tools", e);
            }
        }

        /// <summary>For the save tools: the save's lines have been removed, and so is what was read from them.</summary>
        public void Forget()
        {
            try
            {
                StopParts(false, false);
            }
            catch (Exception e)
            {
                Fault("the save tools", e);
            }
            _talent = null;
            _hiring = null;
            _firmsFile = null;
            _studio = null;
            _sector = null;
            _partners = null;
            _deploy = null;
            _support = null;
            _research = null;
            _venture = null;
            _infra = null;
            _news = new TechNews();
        }
    }
}

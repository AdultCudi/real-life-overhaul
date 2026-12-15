using System;
using System.Collections;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Careers
{
    /// <summary>
    /// A freelance contract worked at a desk of the player's own office business, as a job's desk is worked (Careers/DeskGame's click, the walk, the game's work panel with its slider of
    /// hours, the seat, the stand-up): inside a business of theirs where a taken contract can be done, a free desk is a thing to click, and the click walks the player to it and offers
    /// the contract due first (OwnRules.WorkedBefore). A tech firm's own click carries the contract while it is up (TechBridges.ContractDesk) and asks which work they mean when the firm's
    /// own can be done too; with the tech sector off the contract is clicked here, as in any office. At home the computer's panel starts it (CareersDirector.OwnHome). The Career app starts
    /// a stint itself only where nothing at the place does (OwnPlaceRules.StartOf): a trade's at the client's, a home with no computer to click, an office no click leads to, the option off.
    /// Cost: one second's look inside a business of theirs (a loop over six contracts at most); the building's desks are read once a visit, and every ten seconds while none is free.
    /// </summary>
    public sealed partial class CareersDirector
    {
        private const float OwnDeskLookSeconds = 10f;   // real seconds between looks over the building's desks while none was free

        private readonly List<EmployeeStationController> _ownDesks = new List<EmployeeStationController>(16);
        private Action<EntityController> _onOwnDesk;
        private string _ownDeskInside;      // the business of the player's (its place key) they stand in, once a second; null outside
        private bool _ownDeskScanned;       // its desks were read this visit
        private float _ownDeskLookAt;
        private bool _ownDeskNone;          // in such a business with a contract to work here and no click leading to it (OwnPlaceRules.ClickFor)
        private bool _ownDeskOff;           // stood down for the session after a fault
        private ContractStint _ownStint;    // the stint offered or under way, from the panel's offer until it is over
        private int _ownHours = OwnRules.SittingHoursDefault;   // the hours last picked on the slider, kept while the game runs

        /// <summary>True while a freelance contract is started where the player sits down to it, not from the Career app: its switch on, working for oneself, the working life, no fault.</summary>
        internal bool OwnWay => Settings.CareersOwnDesk && OwnOn && _workOn && !_ownDeskOff;

        /// <summary>True while a free desk of an office business of the player's is clicked for a contract: <see cref="OwnWay"/> and the click in the game.</summary>
        internal bool OwnDeskWay => OwnWay && DeskGame.Clickable;

        /// <summary>Whole money a contract pays when it is delivered today, less for a late one (the sum ContractEnded pays).</summary>
        internal int ContractPays(Contract c) => Save != null ? Prices.At((int)System.Math.Min(int.MaxValue, OwnRules.Paid(c, Save.Day))) : 0;

        /// <summary>The slider moved to these hours: kept for the next stint, while the game runs.</summary>
        internal void OwnHoursChosen(int hours)
        {
            _ownHours = hours;
        }

        /// <summary>
        /// True where the Career app starts a taken contract's stint itself, as it starts a job's day only where no desk could be had (OwnPlaceRules.StartOf): a trade's at the client's, the
        /// desk way switched off, a home with no computer to click, and an office of the player's that no click leads to (no desk free, or another part's click holds the place).
        /// </summary>
        internal bool ContractFromApp(Contract c)
        {
            if (c == null || c.Stage != (int)ContractStep.Taken || OwnRules.Left(c) <= 0)
            {
                return false;
            }
            bool deskWork = OwnPlaceRules.AtDesk(c);   // a trade's (or a profession the game no longer knows) is worked at the client's, where the app starts it
            bool home = deskWork && CareersGame.AtHome();
            bool office = deskWork && !home && OwnOffice(c.Def, true) != null;
            bool computer = home && OwnComputerWay && HomeComputerHere();
            bool click = office && OwnDeskWay && !_ownDeskNone;
            return OwnPlaceRules.StartOf(OwnWay, !deskWork, home, computer, office, click) == ContractStart.App;
        }

        /// <summary>
        /// Show on map for a taken contract's work (<see cref="OwnPlaceRules.PlaceFor"/>), or for a trade's offer, which is the client's place: a trade's
        /// client, else the first office business of the player's it can be done in, else their home, where the computer's own button starts it. Null if
        /// done, else a reason key.
        /// </summary>
        internal string ShowContractPlace(int id)
        {
            Contract c = ContractOf(id);
            Profession p = c != null ? c.Def : null;
            bool trade = p != null && OwnRules.IsOnSite(p);
            if (c == null || p == null || (c.Stage != (int)ContractStep.Taken && !(trade && c.Stage == (int)ContractStep.Offered)))   // (a trade's offer says where its client is, too)
            {
                return "reallife_own_why_no_contract";
            }
            BuildingRegistration office = trade ? null : OwnOffice(p);
            BuildingRegistration home = trade || office != null ? null : CareersGame.Home();
            switch (OwnPlaceRules.PlaceFor(trade, office != null, home != null))
            {
                case ContractPlace.Client:
                    return ClientMarkOf(c) == ClientMark.Show ? ShowPlace(c.Client, c.Street, c.Number) : "reallife_own_client_gone";
                case ContractPlace.Office:
                    return ShowPlace(TalentGame.NameOf(office), office.StreetName, office.StreetNumber);
                case ContractPlace.Home:
                    return ShowPlace(CareersText.KeyName("reallife_own_place_home"), home.StreetName, home.StreetNumber);
                default:
                    return "reallife_own_why_no_office";
            }
        }

        private readonly Dictionary<int, bool> _clientStands = new Dictionary<int, bool>(8);   // contract id to whether its client's building stands, kept for ClientLookSeconds
        private float _clientStandsAt = -100f;
        private const float ClientLookSeconds = 2f;   // seconds a look at the city's buildings is kept: the card is built often, the buildings change on the game's day

        /// <summary>
        /// What a trade's card, offered or taken, says of the client's building (<see cref="OwnPlaceRules.ClientMarkOf"/>): its address and Show on map while the building stands, that it is gone
        /// when it does not. The city's buildings are read once for each contract in two seconds, never per card built.
        /// </summary>
        internal ClientMark ClientMarkOf(Contract c)
        {
            if (c == null)
            {
                return ClientMark.None;
            }
            bool trade = OwnRules.IsOnSite(c.Def);
            bool has = !string.IsNullOrEmpty(c.Street);
            return OwnPlaceRules.ClientMarkOf(trade, has, trade && has && ClientStands(c));
        }

        /// <summary>The client's building's address as the game writes it, for a card.</summary>
        internal static string ClientAddress(Contract c)
        {
            return WorkGame.Address(c.Street, c.Number);
        }

        // True while the city has the client's building, or cannot be told (nothing is claimed gone on a guess).
        private bool ClientStands(Contract c)
        {
            float now = Time.realtimeSinceStartup;
            if (now - _clientStandsAt >= ClientLookSeconds || now < _clientStandsAt)
            {
                _clientStands.Clear();
                _clientStandsAt = now;
            }
            if (!_clientStands.TryGetValue(c.Id, out bool stands))
            {
                stands = !WorkGame.PremisesAt(c.Street, c.Number, out Premises at) || at.Stands;
                _clientStands[c.Id] = stands;
            }
            return stands;
        }

        // Once a second while the working life runs: the business of the player's they stand in, a free desk of it to click for a contract of theirs, and a stint watched.
        private void OwnDeskSecond()
        {
            if (_ownDeskOff)
            {
                return;
            }
            try
            {
                BuildingRegistration reg = FirmsGame.InsideOwn();
                string place = reg != null ? TalentGame.Place(reg) : null;
                if (place != _ownDeskInside)
                {
                    _ownDeskInside = place;
                    _ownDesks.Clear();
                    _ownDeskScanned = false;
                }
                WatchOwnStint(reg, place);
                OfferOwnDesk(reg);
            }
            catch (Exception e)
            {
                if (!Guard.StandsDown(e, "own work at a desk"))
                {
                    Logger?.Error(e);
                    Logger?.Warn("Careers: own work at a desk is off for this session after the error above; the Career app starts a contract's work instead.");
                }
                _ownDeskOff = true;
                OwnDeskDown("the desks stood down");
            }
        }

        // The contract worked first at a desk of this business (OwnRules.WorkedBefore): one OwnPlaceRules.AtDesk takes, of a profession done in such an office. Null for none.
        private Contract NextContractHere(BuildingRegistration reg)
        {
            return reg != null ? FirstContract(reg) : null;
        }

        // The contract worked first (OwnRules.WorkedBefore) of those a desk or a computer takes (OwnPlaceRules.AtDesk); with an office business given, of those that fit it. Null for none.
        private Contract FirstContract(BuildingRegistration office)
        {
            WorkFile w = Work;
            Contract best = null;
            for (int i = 0; w != null && i < w.Contracts.Count; i++)
            {
                Contract c = w.Contracts[i];
                if (OwnPlaceRules.AtDesk(c) && (office == null || OfficeFits(c.Def, office)) && (best == null || OwnRules.WorkedBefore(c, best)))
                {
                    best = c;
                }
            }
            return best;
        }

        // The first desk of the building's (in the order of its items) that nobody sits at now, and is not the desk sessions' own, which their panel answers.
        private EmployeeStationController FreeOwnDesk(EmployeeStationController session)
        {
            for (int i = 0; i < _ownDesks.Count; i++)
            {
                if (FirmsGame.Free(_ownDesks[i]) && !ReferenceEquals(_ownDesks[i], session))
                {
                    return _ownDesks[i];
                }
            }
            return null;
        }

        // The building's desks read once a visit, and again at most every ten seconds while none is free: the free desk to click, or null.
        private EmployeeStationController FreeOwnDeskNow()
        {
            EmployeeStationController session = TechBridges.SessionDeskNow();
            EmployeeStationController free = FreeOwnDesk(session);
            if (free == null && (!_ownDeskScanned || Time.realtimeSinceStartup >= _ownDeskLookAt))
            {
                FirmsGame.Desks(_ownDesks);
                _ownDeskScanned = true;
                _ownDeskLookAt = Time.realtimeSinceStartup + OwnDeskLookSeconds;
                free = FreeOwnDesk(session);
            }
            return free;
        }

        // A free desk of a business of the player's is the one they may click for a contract, wherever a click leads to it (OwnPlaceRules.ClickFor): their own, or a tech firm's, which
        // carries it while it is up. Where none does (the tech sector off, no desk free, the one place held by the bank branch's counter) the Career app starts it; nothing to click
        // elsewhere, or while a stint is on.
        private void OfferOwnDesk(BuildingRegistration reg)
        {
            bool contract = reg != null && _ownStint == null && OwnDeskWay && NextContractHere(reg) != null;
            bool tech = contract && FirmsGame.KindOf(reg.businessTypeName) >= 0;
            bool techLive = tech && CareersBridges.FirmDeskNow();
            bool held = DeskGame.OtherClicked != null && !ReferenceEquals(DeskGame.OtherClicked, _onOwnDesk);
            EmployeeStationController free = contract && !techLive && !held ? FreeOwnDeskNow() : null;
            DeskClick click = OwnPlaceRules.ClickFor(contract, tech, techLive, free != null, held);
            _ownDeskNone = contract && click == DeskClick.None;
            if (click != DeskClick.Own)
            {
                ReleaseOwnClick();
                return;
            }
            if (_onOwnDesk == null)
            {
                _onOwnDesk = OwnDeskClicked;
            }
            DeskGame.OtherTarget = free;
            DeskGame.OtherClicked = _onOwnDesk;
        }

        // The click taken back, only where it is this part's own.
        private void ReleaseOwnClick()
        {
            if (_onOwnDesk != null && ReferenceEquals(DeskGame.OtherClicked, _onOwnDesk))
            {
                DeskGame.OtherTarget = null;
                DeskGame.OtherClicked = null;
            }
        }

        // A click on the free desk: the player walks to it and the game's work panel offers a stint of the contract worked first here.
        private void OwnDeskClicked(EntityController e)
        {
            ContractAtDesk(e as EmployeeStationController);
        }

        // The contract a free desk of the business the player stands in offers them (the one due first that fits it), or null where none can be worked: the way off, a stint on, a desk taken.
        private Contract ContractFor(EmployeeStationController desk, out BuildingRegistration reg)
        {
            reg = FirmsGame.InsideOwn();
            if (!_workOn || !OwnDeskWay || _ownStint != null || desk == null || reg == null || Save == null || !FirmsGame.Free(desk))
            {
                return null;
            }
            return NextContractHere(reg);
        }

        /// <summary>The client of the contract a free desk of the business the player stands in offers them, or null for none (the tech firm asks, to say which work the click may be for).</summary>
        internal string ContractClientAt(EmployeeStationController desk)
        {
            Contract c = ContractFor(desk, out _);
            return c != null ? c.Client : null;
        }

        /// <summary>
        /// A contract of the player's worked at this free desk of the business they stand in: true when the click was taken, the walk begun or the refusal said (a business shut for now, a tired
        /// player); false when no contract can be worked here, and the caller offers its own work (a tech firm's, through TechBridges.ContractDesk).
        /// </summary>
        internal bool ContractAtDesk(EmployeeStationController desk)
        {
            Contract c = ContractFor(desk, out BuildingRegistration reg);
            if (c == null)
            {
                return false;
            }
            if (FirmsGame.Shut(reg))
            {
                Notifications.Show(NotificationType.Warning, "reallife_tech_own_why_shut", null, 10f);   // closed for now (no power or internet): no work is done in it, a client's or the firm's
                return true;
            }
            if (Save.Energy <= 0f)
            {
                Notifications.ShowInsufficientEnergy();
                return true;
            }
            int id = c.Id;
            DeskGame.WalkTo(desk, () =>
            {
                try
                {
                    OpenOwnStint(id, desk);
                }
                catch (Exception ex)
                {
                    Logger?.Error(ex);
                }
            });
            return true;
        }

        // The player is at the desk: the game's work panel is offered with the contract's stint, or why not is said in a notice.
        private void OpenOwnStint(int id, EmployeeStationController desk)
        {
            Contract c = ContractOf(id);
            BuildingRegistration reg = FirmsGame.InsideOwn();
            if (c == null || reg == null || _ownStint != null || !FirmsGame.Free(desk) || c.Stage != (int)ContractStep.Taken || OwnRules.Left(c) <= 0)
            {
                return;
            }
            string why = OfferStint(c, desk, TalentGame.Place(reg));
            if (why != null)
            {
                CareersDirector.Say(NotificationType.Warning, why);
            }
        }

        // The game's work panel offered with a contract's stint, at a desk the player has walked to or where they stand with none. Null if offered, else the reason key.
        private string OfferStint(Contract c, EmployeeStationController desk, string place)
        {
            int left = OwnRules.Left(c);
            if (desk == null && !Settings.CareersOwnHours)
            {
                return Offer(ContractSitting(c, OwnRules.FixedMinutes(left)));   // the stint as it always was: three hours where the player stands
            }
            if (_broken || !isActiveAndEnabled)
            {
                return "reallife_study_test_off";   // switched off: ShiftSkip would call a stint off at Start, as it needs its host enabled
            }
            string busy = SeatBusy();
            if (busy != null)
            {
                return busy;
            }
            Sitting sitting = ContractSitting(c, left);
            var stint = new ContractStint(this, sitting, desk, place, new StintSlider(_ownHours, left, Settings.CareersOwnHours, OwnHoursChosen, ContractPays(c)));
            CloseApps();
            ShiftSkip skip = ShiftSkip.Offer(this, stint);
            if (skip == null)
            {
                return "reallife_study_why_game_busy";
            }
            stint.Skip = skip;
            stint.Offered();   // the panel's offer is done: what it tells the slider from here is the player's move, and the hours kept are theirs
            _skip = skip;
            Hold(sitting, skip);
            _ownStint = stint;
            return null;
        }

        /// <summary>Start on the game's work panel: the player sits at the desk (a seat the game would not give ends the stint at once) and the contract's sitting begins.</summary>
        internal void OwnStintStarted(ContractStint stint)
        {
            if (!ReferenceEquals(stint, _ownStint) || stint.Over)
            {
                stint.Skip?.Close();
                FinishOwnStint(stint, 0, false);
                return;
            }
            if (stint.Desk != null)
            {
                BuildingRegistration reg = FirmsGame.InsideOwn();
                if (reg == null || TalentGame.Place(reg) != stint.Place || !FirmsGame.Free(stint.Desk))
                {
                    stint.Skip?.Close();
                    FinishOwnStint(stint, 0, false);
                    return;
                }
                ReleaseOwnClick();
                stint.Begun = true;   // first: from here every end of the stint stands the player up (FinishOwnStint), whatever fails below
                if (!DeskGame.SitAt(stint.Desk))
                {
                    stint.Skip?.Close();   // the game would not seat them: given back free to walk and told why; the panel closes with nothing worked
                    FinishOwnStint(stint, 0, false);
                    return;
                }
            }
            stint.Started = true;
            stint.Sitting.SkipStarted();
            Logger?.Info("Careers: the player works contract " + stint.Sitting.Of + (stint.Desk != null ? " at a desk of their business" : " where they stand") + " from hour "
                         + (Save != null ? Save.Hour : 0) + " of day " + (Save != null ? Save.Day : 0) + " for " + stint.SkipMinutes + " minute(s).");
        }

        /// <summary>The panel's end of the stint, by the time up, Stop, or the skip and fast forward: settled once.</summary>
        internal void OwnStintEnded(ContractStint stint, int minutes, bool whole)
        {
            FinishOwnStint(stint, minutes, whole);
        }

        // While a stint is on: over if the panel let it go before it began or ended it unseen (what was worked counts), or, at a desk, if the player has left the business or the game
        // has seated its own employee there.
        private void WatchOwnStint(BuildingRegistration reg, string place)
        {
            ContractStint stint = _ownStint;
            if (stint == null)
            {
                return;
            }
            if (stint.Skip == null || !stint.Skip.Open)
            {
                FinishOwnStint(stint, stint.Worked, false);
                return;
            }
            if (stint.Desk != null && (reg == null || place != stint.Place || (stint.Begun && !FirmsGame.PlayerAt(stint.Desk))))
            {
                int minutes = stint.Worked;
                stint.Skip.Close();
                FinishOwnStint(stint, minutes, false);
            }
        }

        // The stint over, whichever way, once: the player stands up, the desk's own employee comes back, and the sitting is settled through its record (a stint that never began counts nothing).
        private void FinishOwnStint(ContractStint stint, int minutes, bool whole)
        {
            if (stint.Over)
            {
                return;
            }
            stint.Over = true;
            if (ReferenceEquals(_ownStint, stint))
            {
                _ownStint = null;
            }
            EmployeeStationController desk = stint.Desk;
            if (stint.Begun && desk != null)
            {
                DeskGame.StandFrom(desk);   // the desk let go only while the player is at it; the pose and the work hold always
                if (isActiveAndEnabled)
                {
                    StartCoroutine(Guard.Routine(OwnRestaffSoon(desk)));
                }
            }
            if (stint.Started)
            {
                stint.Sitting.SkipEnded(minutes, whole);
            }
            else
            {
                stint.Sitting.CalledOff();
            }
            if (Verbose)
            {
                Logger?.Info("Careers check (own desk): the stint on contract " + stint.Sitting.Of + " is over after " + minutes + " of " + stint.SkipMinutes + " minute(s), "
                             + (stint.Started ? "settled once through its sitting" : "never begun, nothing counted") + ": PASS");
            }
        }

        // A frame after the player stands up, as the game's WorkActivity waits before it seats the desk's own employee again.
        private IEnumerator OwnRestaffSoon(EmployeeStationController desk)
        {
            yield return null;
            try
            {
                DeskGame.Restaff(desk);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        // The stint at a desk called off and the click taken back: the working life stopping, or own work at a desk standing down after a fault.
        private void OwnDeskDown(string why)
        {
            ContractStint stint = _ownStint;
            bool held = stint != null || (_onOwnDesk != null && ReferenceEquals(DeskGame.OtherClicked, _onOwnDesk));
            if (stint != null)
            {
                stint.Skip?.Close();
                FinishOwnStint(stint, stint.Worked, false);
            }
            ReleaseOwnClick();
            _ownDeskInside = null;
            _ownDeskScanned = false;
            _ownDeskNone = false;
            _ownDesks.Clear();
            if (held && Verbose)
            {
                Logger?.Info("Careers: the desk for a contract let go (" + why + ").");
            }
        }
    }
}

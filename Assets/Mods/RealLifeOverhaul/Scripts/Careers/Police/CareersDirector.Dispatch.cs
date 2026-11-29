using UnityEngine;

namespace RealLifeOverhaul.Careers
{
    /// <summary>
    /// The dispatcher's call on a police shift: the one marker on the game's destination guider, for every kind of incident (a street crime, a road accident, a
    /// person lying in the road), and what it means for the officer while it stands. Each source keeps its own marker for the player who is no officer (the
    /// accident's by an option, the person in the road has none), so one that is switched off, hidden behind another mark of the mod's or never made left an
    /// officer with a call and nothing to follow. Cost: nothing per frame; once a second, from the patrol's timer, a few field reads and, when the call or its
    /// place changed, one call to the guider.
    /// </summary>
    public sealed partial class CareersDirector
    {
        /// <summary>
        /// Takes the call in: it is under way from the moment the dispatcher sends the officer until it is answered or gone, and its marker is up all that time. Out of
        /// sight inside a building, where the guider points at nothing the officer can walk to; back up when they come out.
        /// </summary>
        private void DutyDispatch(DutyCall call)
        {
            bool under = call.Present && !DutyKept(call.Key);
            _dutyCall = under;
            if (!under || BuildingManager.IsInsideBuilding)
            {
                _dutyMark?.Hide();
                return;
            }
            if (_dutyMark == null)
            {
                // A course rank: an officer's call takes the guider from a mark that is not a course (a bike, an outing, an earlier scene), which has it back after.
                _dutyMark = new GameUi.GuideMark("the police calls of a shift").Keep(this).While(() => _dutyOn).Ranked(GameUi.GuideMarkRank.Course);
            }
            if (_dutyMarkWords == null || _dutyMarkKey != call.Key)
            {
                _dutyMarkKey = call.Key;
                _dutyMarkWords = CareersText.T("reallife_police_mark_call", "kind", CareersText.T(PoliceRules.KindKeys[(int)call.Kind]), "danger", CareersText.T(PoliceRules.DangerKeys[call.Danger]));
            }
            _dutyMark.Show(new Vector3(call.X, call.Y, call.Z), _dutyMarkWords);
        }

        // The shift is over, or the call: the marker goes with it, and so does what the call excused.
        private void DutyMarkOff()
        {
            _dutyCall = false;
            _dutyMarkWords = null;
            _dutyMark?.Hide();
        }
    }
}

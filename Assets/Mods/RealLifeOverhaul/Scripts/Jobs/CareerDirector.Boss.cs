using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BAModAPI;
using Entities;
using Helpers;
using UI.Guiders;
using UI.Notification;
using UnityEngine;
using Vehicles.VehicleTypes;

namespace RealLifeOverhaul
{
    /// <summary>Careers: the boss and the colleague who stand by the office's board.</summary>
    public sealed partial class CareerDirector
    {
        private const float BossAppears = 75f;      // metres from a depot at which its boss is put out, if unseen
        private const float BossNotNearer = 22f;    // ...and never in view nearer than this
        private const float BossGoes = 100f;        // metres
        private const float BossReach = 2.4f;       // metres

        private StreetActor _boss;
        private int _bossOf = -1;
        private Vector3 _bossAt;
        private StreetActor _mate;         // on a rota day: whoever is on the same shift, waiting at the office
        private int _mateIndex;
        private bool _mateGreeted;
        private bool _greeted;
        private int _noRoomAt = -1;        // a depot whose boss could not be stood anywhere: not asked again this visit

        // The boss of the nearest depot stands by its board while the player is about; nobody is ever put down in view close by.
        private void Presence(Vector3 player, bool onFoot, JobBoards boards)
        {
            int nearest = -1;
            float best = BossGoes * BossGoes;
            for (int e = 0; e < _depot.Length; e++)
            {
                if (_depot[e] < 0 || !boards.Stands(_depot[e]))
                {
                    continue;   // no board, or one whose building is gone
                }
                float sqr = FlatSqr(boards.Front(_depot[e]) - player);
                if (sqr < best)
                {
                    best = sqr;
                    nearest = e;
                }
            }
            if (_boss != null && (nearest != _bossOf || !_boss.IsValid))
            {
                PutAway();
            }
            if (nearest != _noRoomAt)
            {
                _noRoomAt = -1;
            }
            if (nearest >= 0 && _boss == null && onFoot && nearest != _noRoomAt && LooksReady(nearest) && best < BossAppears * BossAppears)
            {
                PutBoss(nearest, boards, best);
            }

            // The colleague says hello when the player walks up: a wave at somebody who is there to be waved at.
            if (_mate != null && _mate.IsValid && !_mateGreeted && onFoot && nearest >= 0 && FlatSqr(_mate.Position - player) < 3.2f * 3.2f)
            {
                _mateGreeted = true;
                _mate.Face(player);
                _director.Animations.Play(_mate.Character, JobClip.Thank);
                Colleague(CareerCatalogue.All[nearest], _mateIndex);
            }

            // At the board, or beside the boss: the key speaks to the office.
            Near = -1;
            if (nearest >= 0 && onFoot)
            {
                bool atBoard = boards.Near == _depot[nearest];
                bool atBoss = _boss != null && _boss.IsValid && FlatSqr(_boss.Position - player) < BossReach * BossReach;
                if (atBoard || atBoss)
                {
                    Near = nearest;
                    if (_boss != null && _boss.IsValid && !_greeted)
                    {
                        _greeted = true;
                        _boss.Face(player);
                        _director.Animations.Play(_boss.Character, JobClip.Thank);   // a nod and a wave: there is somebody in front of them
                        CareerLinks.TellMet(CareerCatalogue.All[nearest], -1);
                    }
                }
            }
        }

        // The boss and, on the player's rota day, the colleague, in their looks on the shelf ahead of need from the depot's 100 m
        // on foot, a look at a time at the pace of People/Looks: put out as they came, the two were two mesh merges in one frame
        // (RLO-PERF-024). Never asked in a car, indoors or on a job: a look for a boss nobody walks up to is a merge for nothing.
        // True once both wear them; then a pass over the two a look.
        private bool LooksReady(int employer)
        {
            Employer who = CareerCatalogue.All[employer];
            bool mate = MateLook(employer, who, TimeHelper.CurrentDay, out _, out int mateSeed, out bool mateFemale);
            return _cast.WearAhead(who.Seed, who.BossFemale, true, mate ? mateSeed : 0)
                   && (!mate || _cast.WearAhead(mateSeed, mateFemale, false, who.Seed));
        }

        // The colleague who waits at the office on a day, with the same face every time: on the player's rota day only.
        private static bool MateLook(int employer, Employer who, int day, out int mate, out int seed, out bool female)
        {
            mate = 0;
            seed = 0;
            female = false;
            if (!CareerState.Employed || CareerState.EmployerIndex != employer || !CareerState.ShiftOpen(day))
            {
                return false;
            }
            mate = day % who.Colleagues.Length;
            seed = who.Seed + 11 * (mate + 1);
            female = (mate + who.Seed) % 2 == 0;
            return true;
        }

        private void PutBoss(int employer, JobBoards boards, float distanceSqr)
        {
            int board = _depot[employer];
            Vector3 outward = boards.Outward(board);
            Vector3 along = Vector3.Cross(Vector3.up, outward);
            Vector3 front = boards.Front(board);
            for (int side = -1; side <= 1; side += 2)
            {
                // A step and a half along the wall from the board, clear of it and of the door on its other side.
                if (!CitySpots.Stand(front + along * (side * 1.7f) - outward * 0.2f, 0.45f, out Vector3 spot))
                {
                    continue;
                }
                if (CitySpots.InView(spot) && distanceSqr < BossAppears * BossAppears * 0.36f && FlatSqr(spot - PlayerPosition()) < BossNotNearer * BossNotNearer * 4f)
                {
                    return;   // they would be seen appearing: wait until the player looks away or comes from further off
                }
                Employer who = CareerCatalogue.All[employer];
                StreetActor boss = _cast.Put(spot, false, who.Seed, who.BossFemale);
                if (boss == null)
                {
                    break;
                }
                boss.StandAt(spot, spot + outward);
                if (!boss.Work(employer % 2 == 0 ? "clipboard_write" : "arms_crossed"))
                {
                    boss.Work("arms_crossed");
                }
                _boss = boss;
                _bossOf = employer;
                _bossAt = spot;
                _greeted = false;
                PutMate(employer, who, front - along * (side * 1.9f) + outward * 0.5f, outward);
                _logger?.Info("Careers: " + who.Id + "'s boss is at the office (" + boards.Address(board) + ")" + (_mate != null ? ", and a colleague with them." : "."));
                return;
            }
            _noRoomAt = employer;
            _logger?.Info("Careers: no room to stand " + CareerCatalogue.All[employer].Id + "'s boss by the board; the board itself is the office.");
        }

        // On the player's rota day a colleague waits at the office too, across the board from the boss, with the same face every time.
        private void PutMate(int employer, Employer who, Vector3 place, Vector3 outward)
        {
            if (!MateLook(employer, who, TimeHelper.CurrentDay, out int mate, out int seed, out bool female)
                || !CitySpots.Stand(place, 0.45f, out Vector3 spot) || FlatSqr(spot - _bossAt) < 1.5f * 1.5f)
            {
                return;
            }
            StreetActor person = _cast.Put(spot, false, seed, female, false);
            if (person == null)
            {
                return;
            }
            person.StandAt(spot, spot + outward);
            person.Work("talk_b");   // listening, a nod, a look up the street: somebody waiting for the shift to start
            _mate = person;
            _mateIndex = mate;
            _mateGreeted = false;
        }

        private static Vector3 PlayerPosition()
        {
            PlayerController player = PlayerHelper.PlayerController;
            return player != null ? player.transform.position : Vector3.zero;
        }

        private void PutAway()
        {
            if (_boss != null)
            {
                _cast.Release(_boss);
                _boss = null;
            }
            if (_mate != null)
            {
                _cast.Release(_mate);
                _mate = null;
            }
            _bossOf = -1;
        }

        private static float FlatSqr(Vector3 offset)
        {
            return offset.x * offset.x + offset.z * offset.z;
        }
    }
}

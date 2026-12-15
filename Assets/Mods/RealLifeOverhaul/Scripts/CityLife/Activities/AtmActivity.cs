using RealLifeOverhaul.Economy;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Somebody at a cash machine: a passer-by walks in from out of view to the nearest machine of a bank, stands at it for a few seconds, and walks off; now and then a second
    /// waits a pace behind and steps up as the first leaves. The machine is found through a bridge (<see cref="Machine"/>, set by the wiring while Cash and ATMs is on), so with the option
    /// off or no machine standing near the entry refuses its site. The pause is a seeded roll of the hour and the place, so the same machine keeps the same pace on every machine of a
    /// Going Public session. COST: per tick of the city's life a few comparisons; nothing per frame.
    /// </summary>
    public sealed class AtmActivity : CityActivity
    {
        /// <summary>The nearest standing cash machine to a point within a distance: where its user stands and the way it faces. Set by Wiring/PocketLinks; null: none.</summary>
        public delegate bool MachineFinder(Vector3 from, float within, out Vector3 front, out Vector3 outward);

        public static MachineFinder Machine;

        /// <summary>
        /// Whether a machine stands near enough to the player for a site to find it: a site is up to <see cref="CityLifeDirector.FarRing"/> from the player and looks
        /// <see cref="AtmCatalogue.WalkerWithin"/> round itself. With Cash and ATMs off, or no machine up, nothing is dealt (so the street's deals are the game's own).
        /// </summary>
        public static bool Possible(Vector3 player)
        {
            MachineFinder finder = Machine;
            return finder != null && finder(player, AtmCatalogue.WalkerWithin + CityLifeDirector.FarRing, out _, out _);
        }

        private const float Patience = 70f;      // seconds a walk to the machine may take
        private const float SecondAfter = 4f;    // seconds into the first person's turn before somebody comes to wait behind
        private const string Clip = "queue_wait";

        private Vector3 _stand, _out, _queue;
        private bool _hasQueue;
        private CityPerson _user, _waiter;
        private bool _atMachine;                  // the user is standing at it
        private bool _waiterSettled;
        private bool _secondCame;
        private float _until, _giveUp, _secondAt;
        private int _seed;

        public override bool Find(CitySite site)
        {
            MachineFinder finder = Machine;
            if (finder == null || !finder(site.Anchor, AtmCatalogue.WalkerWithin, out Vector3 front, out Vector3 outward) || !CitySpots.Stand(front, 0.3f, out _stand))
            {
                site.Refusal = CityRefusal.NoWall;
                return false;
            }
            _out = outward;
            _hasQueue = CitySpots.Stand(_stand + outward * 0.9f, 0.3f, out _queue);
            _seed = (Mathf.RoundToInt(_stand.x * 10f) * 73856093) ^ (Mathf.RoundToInt(_stand.z * 10f) * 19349663) ^ site.Hour;
            Centre = _stand;
            return true;
        }

        public override bool Begin(CitySite site)
        {
            Start(site);
            if (!ClipLibrary.Has(Clip))
            {
                site.Refusal = CityRefusal.NoProp;
                return false;
            }
            _user = Arrive(site, CityLook.Civilian, _stand);
            if (_user == null)
            {
                End();
                return false;
            }
            _atMachine = false;
            _waiter = null;
            _waiterSettled = false;
            _secondCame = !_hasQueue;
            _giveUp = Time.time + Patience;
            return true;
        }

        public override bool Tick(float now)
        {
            TickDepartures();
            if (Cast.Count == 0)
            {
                return false;   // everyone has gone out of view and back in the pool: the visit is over
            }
            if (_user != null && _user.Lost)
            {
                _user = null;
                Over = true;
            }
            if (_waiter != null && _waiter.Lost)
            {
                _waiter = null;
                Over = true;
            }
            if (Over)
            {
                return CitySpots.InView(Centre);   // something went wrong: it ends as soon as nobody is looking
            }
            if (_user != null)
            {
                TickUser(now);
            }
            else if (_waiter != null)
            {
                _user = _waiter;   // the next in line steps up
                _waiter = null;
                _waiterSettled = false;
                _atMachine = false;
                _giveUp = now + Patience;
                _user.WalkTo(_stand);
            }
            else if (_secondCame)
            {
                return Cast.Count > 0;   // the last one is walking off
            }
            if (_waiter != null)
            {
                TickWaiter();
            }
            else if (!_secondCame && _user != null && _atMachine && now >= _secondAt)
            {
                _secondCame = true;
                _waiter = Arrive(null, CityLook.Civilian, _queue);
            }
            return true;
        }

        private void TickUser(float now)
        {
            if (!_atMachine)
            {
                if (now >= _giveUp)
                {
                    Depart(_user);   // never got there: away again
                    _user = null;
                }
                else if (_user.Arrived && _user.Near(_stand, 0.6f))
                {
                    _user.Stand();
                    _user.Face(_stand - _out);
                    _atMachine = _user.Work(Clip, Props, 0.3f);
                    _until = now + AtmRules.Wait(AtmRules.Roll(_seed, 1 + (_secondCame ? 1 : 0)));
                    _secondAt = now + SecondAfter;
                    if (!_atMachine)
                    {
                        _until = now + 1f;   // no clip to play: it still stands there for a moment
                        _atMachine = true;
                    }
                }
                else if (_user.Arrived)
                {
                    _user.WalkTo(_stand);   // stopped short: on again
                }
            }
            else if (now >= _until)
            {
                Depart(_user);
                _user = null;
                _atMachine = false;
            }
        }

        private void TickWaiter()
        {
            if (_waiterSettled || !_waiter.Arrived)
            {
                return;
            }
            _waiter.Stand();
            _waiter.Face(_stand);
            _waiter.Work(Clip, Props, 0.3f);
            _waiterSettled = true;
        }

        public override void End()
        {
            _user = null;
            _waiter = null;
            _atMachine = false;
            base.End();
        }
    }
}

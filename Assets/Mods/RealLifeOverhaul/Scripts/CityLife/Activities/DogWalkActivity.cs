using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Somebody out with their dog: they walk a loop of pavement, the first stretch toward where the player was (so the two are likely to pass), the dog on its lead beside
    /// them, and stand a few seconds now and then while it sniffs. The dog is the pets' (Scripts/Pets), handed over through the delegates below, which the wiring sets while
    /// Pets is on: with it off, or with every dog of the small pool out, the entry refuses its site. Met by the player out with a dog of their own, the walker stops and
    /// turns to them (<see cref="Greet"/>). COST: per tick of the city's life a few comparisons; one path a stretch; nothing per frame (the dog's body moves itself).
    /// </summary>
    public sealed class DogWalkActivity : CityActivity
    {
        /// <summary>The two entries' ids in the catalogue: at most two walkers are out at a time.</summary>
        public const string First = "dog_walker", Second = "dog_walker_two";

        /// <summary>Whether dog walkers are out at all. Set by Wiring/PetLinks; null: no.</summary>
        public static Func<bool> Allowed;

        /// <summary>A dog beside a walker (their body, the hand the lead is in): the dog's number, or -1 for none. Set by Wiring/PetLinks.</summary>
        public static Func<Transform, Transform, int> TakeDog;

        /// <summary>The dog goes back. Set by Wiring/PetLinks.</summary>
        public static Action<int> GiveDog;

        /// <summary>The dog's nose goes down while its walker stands, and up again. Set by Wiring/PetLinks.</summary>
        public static Action<int, bool> Sniff;

        private const int MaxStops = 4;
        private const int Dogs = 4;               // the most dogs the pets' pool could ever hold
        private const float Patience = 70f;       // seconds a stretch may take before the next is tried
        private const float PauseChance = 0.45f;  // of the stops, the share the dog is given time at

        private static readonly DogWalkActivity[] ByDog = new DogWalkActivity[Dogs];

        private readonly Vector3[] _loop = new Vector3[MaxStops];
        private Vector3 _start;
        private int _stops, _next, _dog = -1;
        private float _giveUp, _pauseUntil;

        public override bool Roams => true;

        /// <summary>Asked in the deal: nothing is dealt while the pets are off or their walkers are switched off.</summary>
        public static bool Possible(Vector3 player)
        {
            Func<bool> allowed = Allowed;
            return allowed != null && allowed();
        }

        /// <summary>The walker with this dog stops and turns to somebody for a moment (the player, met on a walk of their own).</summary>
        public static void Greet(int dog, Vector3 whom, float seconds)
        {
            DogWalkActivity walk = dog >= 0 && dog < Dogs ? ByDog[dog] : null;
            if (walk == null || walk.Cast.Count == 0 || walk.Cast[0].Lost)
            {
                return;
            }
            walk.Cast[0].Stand();
            walk.Cast[0].Face(whom);
            walk._pauseUntil = Time.time + seconds;
        }

        public override bool Find(CitySite site)
        {
            if (!Possible(site.Player))
            {
                site.Refusal = CityRefusal.NoProp;
                return false;
            }
            if (!CitySpots.Stand(site.Anchor, 0.6f, out _start))
            {
                return false;
            }
            _stops = 0;
            Vector3 from = _start;
            // Toward the player first: a pavement near where they are, if there is a way there on foot.
            if (!site.Test && CitySpots.Pavement(site.Player, 6f, out Vector3 near) && CitySpots.Flat(near - _start) > 8f * 8f && CitySpots.Reachable(_start, near))
            {
                _loop[_stops++] = near;
                from = near;
            }
            for (int i = _stops; i < MaxStops; i++)
            {
                if (!CitySpots.PavementRing(from, 16f, 30f, false, out Vector3 stop))
                {
                    break;
                }
                _loop[_stops++] = stop;
                from = stop;
            }
            Centre = _start;
            return _stops >= 2;
        }

        public override bool Begin(CitySite site)
        {
            Start(site);
            CityPerson walker = Add(CityLook.Civilian, _start, _loop[0]);
            if (walker == null)
            {
                return false;
            }
            Animator animator = walker.Character.animator;
            Transform hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            Func<Transform, Transform, int> take = TakeDog;
            _dog = take != null ? take(walker.Character.transform, hand) : -1;
            if (_dog < 0 || _dog >= Dogs)
            {
                _dog = -1;
                site.Refusal = CityRefusal.NoProp;
                End();
                return false;
            }
            ByDog[_dog] = this;
            _next = 0;
            _pauseUntil = 0f;
            WalkOn(Time.time);
            return true;
        }

        public override bool Tick(float now)
        {
            CityPerson walker = Cast[0];
            if (!Possible(Centre))
            {
                Over = true;   // the pets were switched off: this walk ends as soon as nobody is looking
            }
            if (!walker.Lost)
            {
                Centre = walker.Position;
                if (_pauseUntil > 0f)
                {
                    if (now >= _pauseUntil)
                    {
                        _pauseUntil = 0f;
                        Sniff?.Invoke(_dog, false);
                        WalkOn(now);
                    }
                }
                else if (walker.Arrived && Random.value < PauseChance)
                {
                    walker.Stand();
                    Sniff?.Invoke(_dog, true);
                    _pauseUntil = now + Random.Range(4f, 8f);
                }
                else if (walker.Arrived || now >= _giveUp)
                {
                    WalkOn(now);
                }
            }
            return Lasting();
        }

        private void WalkOn(float now)
        {
            Cast[0].WalkTo(_loop[_next]);
            _next = (_next + 1) % _stops;
            _giveUp = now + Patience;
        }

        public override void End()
        {
            if (_dog >= 0)
            {
                if (ReferenceEquals(ByDog[_dog], this))
                {
                    ByDog[_dog] = null;
                }
                GiveDog?.Invoke(_dog);
                _dog = -1;
            }
            _pauseUntil = 0f;
            base.End();
        }
    }
}

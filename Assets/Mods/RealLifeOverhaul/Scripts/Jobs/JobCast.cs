using System;
using System.Collections;
using BAModAPI;
using BigAmbitions.Characters;
using BigAmbitions.Characters.Appearance;
using BigAmbitions.SoundSystem;
using Character;
using Characters;
using Characters.EmojiSystem;
using Helpers;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The people a job puts on the street: two characters at most, the jobs' own, made on first need and reused. A person seen
    /// gets a new look while shelved (People/Looks), so the next fare has another face; a seeded one keeps theirs. Somebody in
    /// particular is asked after before they are put out (<see cref="ReadyAs"/>), or dressed on the shelf ahead of need
    /// (<see cref="WearAhead"/>), so their look is built at the pace of People/Looks and never two in one frame. Nothing runs by
    /// itself: the director calls <see cref="Cull"/> while somebody is out.
    /// </summary>
    public sealed class JobCast
    {
        public const int Size = 2;

        private const string CharacterPrefab = "Characters/HumanDefinitionLow";
        private const float HideDistance = 150f;   // metres from the camera beyond which nobody is drawn
        private const float HideBehind = 6f;   // metres behind the camera

        private static readonly AppearanceTag[] CasualWear = { AppearanceTag.Casual };

        private readonly StreetActor[] _people = new StreetActor[Size];
        private readonly bool[] _out = new bool[Size];
        private readonly bool[] _stale = new bool[Size];
        private readonly bool[] _fixed = new bool[Size];    // wearing a seeded look: rolled anew for whoever is put out next
        private readonly bool[] _seated = new bool[Size];   // riding in a car: off the street, still the same person and still held
        private readonly int[] _wears = new int[Size];      // the seed of each one's look (0: the game's random sequence)...
        private readonly int[] _wearsHow = new int[Size];   // ...and how it was rolled: bit 0 a woman, bit 1 formal wear
        private readonly MonoBehaviour _host;
        private readonly IModLogger _logger;
        private Coroutine _refresh;
        private bool _failed;

        public JobCast(MonoBehaviour host, IModLogger logger)
        {
            _host = host;
            _logger = logger;
        }

        /// <summary>Behind the loading screen: the people are made and shelved now, so none is made in play.</summary>
        public bool Prewarm(int people)
        {
            if (_failed || _host == null)
            {
                return true;
            }
            try
            {
                for (int i = 0; i < Size && i < people; i++)
                {
                    if (_people[i] == null || !_people[i].IsValid)
                    {
                        _people[i] = Create(_host.transform.position);
                        Shelve(_people[i]);
                        Wear(i, 0, false, false);
                    }
                }
            }
            catch (Exception e)
            {
                _logger?.Error(e);
            }
            return true;
        }

        // The look a slot's person wears now: rolled from a seed (and how), or 0 for one of the game's random sequence.
        private void Wear(int slot, int seed, bool female, bool formal)
        {
            _wears[slot] = seed;
            _wearsHow[slot] = seed == 0 ? 0 : (female ? 1 : 0) | (formal ? 2 : 0);
        }

        private bool Wears(int slot, int seed, bool female, bool formal)
        {
            return seed != 0 && _wears[slot] == seed && _wearsHow[slot] == ((female ? 1 : 0) | (formal ? 2 : 0));
        }

        public bool AnyOut => (_out[0] && !_seated[0]) || (_out[1] && !_seated[1]);

        /// <summary>Puts a person on a point already found on the navigation mesh. Null if both are out, the point cannot be stood on, or characters cannot be made.</summary>
        /// <param name="onRoad">May step onto the road surface (to reach a car door), not only pavements.</param>
        public StreetActor Put(Vector3 spot, bool onRoad)
        {
            return Put(spot, onRoad, 0, false, false);
        }

        /// <summary>The same for somebody who is the same person every time: a seed rolls their looks without using the game's random sequence.</summary>
        public StreetActor Put(Vector3 spot, bool onRoad, int seed, bool female, bool formal = true)
        {
            if (_failed)
            {
                return null;
            }
            int slot = !_out[0] ? 0 : !_out[1] ? 1 : -1;
            if (seed != 0 && slot == 0 && !_out[1] && !Wears(0, seed, female, formal) && Wears(1, seed, female, formal))
            {
                slot = 1;   // the one on the shelf already in this person's look: no merge for them
            }
            if (slot < 0)
            {
                return null;
            }
            try
            {
                StreetActor person = _people[slot];
                if (person == null || !person.IsValid)
                {
                    person = Create(spot, seed, female, formal);
                    _people[slot] = person;
                    Wear(slot, seed, female, formal);
                }
                else if (seed != 0 ? !Wears(slot, seed, female, formal) : _stale[slot] || _fixed[slot])
                {
                    // A seeded person still in their own look on the shelf is put out as they are.
                    person.Character.gameObject.SetActive(true);
                    Dress(person, seed, female, formal);
                    Wear(slot, seed, female, formal);
                }
                _stale[slot] = false;
                _fixed[slot] = seed != 0;
                person.Character.gameObject.SetActive(true);
                if (!person.Place(spot, onRoad))
                {
                    Shelve(person);
                    return null;
                }
                person.InUse = true;
                person.Lease++;
                _out[slot] = true;
                return person;
            }
            catch (Exception e)
            {
                _failed = true;
                _logger?.Error(e);
                _logger?.Warn("Jobs: characters could not be made (see the error above); jobs that need a person are off for this session.");
                return null;
            }
        }

        /// <summary>
        /// True if <paramref name="seed"/>'s person can be put out without a look built outside the pace of People/Looks: somebody
        /// on the shelf wears it, or a look may be built this frame. A pass over the two.
        /// </summary>
        public bool ReadyAs(int seed, bool female, bool formal)
        {
            for (int i = 0; i < Size; i++)
            {
                if (!_out[i] && _people[i] != null && _people[i].IsValid && Wears(i, seed, female, formal))
                {
                    return true;
                }
            }
            return Looks.Free;
        }

        /// <summary>
        /// Dresses somebody on the shelf in <paramref name="seed"/>'s look ahead of need, when nobody there wears it yet and People/Looks
        /// allows a look now, so the frame they are put out in builds none. Whoever wears <paramref name="keep"/>, a look also wanted
        /// soon (0 for none), is left as they are. True once somebody on the shelf wears it. A pass over the two, and a look at most.
        /// </summary>
        public bool WearAhead(int seed, bool female, bool formal, int keep)
        {
            if (_failed || _host == null || seed == 0)
            {
                return false;
            }
            int slot = -1;
            for (int i = 0; i < Size; i++)
            {
                if (_out[i])
                {
                    continue;
                }
                bool here = _people[i] != null && _people[i].IsValid;
                if (here && Wears(i, seed, female, formal))
                {
                    return true;
                }
                if (slot < 0 && (!here || keep == 0 || _wears[i] != keep))
                {
                    slot = i;
                }
            }
            if (slot < 0 || !Looks.Free)
            {
                return false;
            }
            try
            {
                StreetActor person = _people[slot];
                if (person == null || !person.IsValid)
                {
                    person = Create(_host.transform.position, seed, female, formal);   // made in the look: the one merge
                    _people[slot] = person;
                    Shelve(person);
                }
                else
                {
                    GameObject body = person.Character.gameObject;
                    body.SetActive(true);
                    try
                    {
                        Dress(person, seed, female, formal);
                    }
                    finally
                    {
                        body.SetActive(false);   // back on the shelf as found, whatever the dressing did
                    }
                }
                Wear(slot, seed, female, formal);
                _fixed[slot] = true;   // a seeded look: kept on the shelf for them, rolled anew for anybody else
                _stale[slot] = false;
                return true;
            }
            catch (Exception e)
            {
                _failed = true;
                _logger?.Error(e);
                _logger?.Warn("Jobs: characters could not be made (see the error above); jobs that need a person are off for this session.");
                return false;
            }
        }

        /// <summary>Someone gets into a car: off the street but still who they are and still held, until <see cref="Unseat"/> or <see cref="Release"/>.</summary>
        public void Seat(StreetActor person)
        {
            for (int i = 0; i < Size; i++)
            {
                if (person != null && _people[i] == person && _out[i] && !_seated[i])
                {
                    _seated[i] = true;
                    Shelve(person);
                }
            }
        }

        /// <summary>Out of the car again at a point on the navigation mesh. False, still seated, if they cannot stand there.</summary>
        public bool Unseat(StreetActor person, Vector3 spot, bool onRoad)
        {
            for (int i = 0; i < Size; i++)
            {
                if (person == null || _people[i] != person || !_out[i] || !_seated[i] || !person.IsValid)
                {
                    continue;
                }
                person.Character.gameObject.SetActive(true);
                if (!person.Place(spot, onRoad))
                {
                    person.Character.gameObject.SetActive(false);
                    return false;
                }
                _seated[i] = false;
                return true;
            }
            return false;
        }

        /// <summary>Takes a person off the street. Safe with null and with someone already taken in.</summary>
        public void Release(StreetActor person)
        {
            for (int i = 0; i < Size; i++)
            {
                if (person == null || _people[i] != person || !_out[i])
                {
                    continue;
                }
                _out[i] = false;
                _seated[i] = false;
                // A seeded person (a boss, a colleague) keeps their look for when they are put out again: a new one on the
                // shelf was a mesh merge in play, made again at need when they came back (the owner's session, 25 Oct 2026).
                _stale[i] = !_fixed[i];
                person.InUse = false;
                Shelve(person);
                if (_refresh == null && _host != null && _host.isActiveAndEnabled)
                {
                    _refresh = _host.StartCoroutine(Guard.Routine(Refresh()));
                }
            }
        }

        public void ReleaseAll()
        {
            for (int i = 0; i < Size; i++)
            {
                Release(_people[i]);
            }
        }

        /// <summary>Animation and rendering off for whoever is far away or behind the camera. A few comparisons.</summary>
        public void Cull()
        {
            Camera camera = GameManager.GetMainCamera();
            if (camera == null)
            {
                return;
            }
            Transform eye = camera.transform;
            for (int i = 0; i < Size; i++)
            {
                StreetActor person = _people[i];
                if (!_out[i] || _seated[i] || person == null || !person.IsValid)
                {
                    continue;
                }
                Vector3 offset = person.Position - eye.position;
                person.SetVisible(offset.sqrMagnitude < HideDistance * HideDistance && Vector3.Dot(offset, eye.forward) > -HideBehind);
            }
        }

        /// <summary>A small emoji over someone's head for a few seconds; skipped for people who are not being drawn.</summary>
        public void Emoji(StreetActor person, CharacterEmojiName emoji, float seconds)
        {
            if (person == null || !person.IsValid)
            {
                return;
            }
            Emoji(person.Character, emoji, seconds);
        }

        /// <summary>The same for any street character, such as one of the game's own pedestrians.</summary>
        public void Emoji(BaseHuman character, CharacterEmojiName emoji, float seconds)
        {
            try
            {
                if (character == null || (character is ThirdPersonCharacter full && !full.visible) || character.head == null || _host == null || !_host.isActiveAndEnabled
                    || GameManager.GetMainCamera() == null || CharacterEmojiSystem.GetCharacterEmojiByName(emoji) == null)
                {
                    return;
                }
                _host.StartCoroutine(CharacterEmojiSystem.ShowEmoji(character.head, emoji, false, seconds));
            }
            catch (Exception e)
            {
                _logger?.Error(e);
            }
        }

        /// <summary>The sound of someone getting into or out of a car; the game has no animation for either.</summary>
        public static void DoorSound(Vector3 position)
        {
            SfxManager sounds = InstanceBehavior<SfxManager>.Instance;
            if (sounds != null)
            {
                sounds.PlayAudio(SoundType.CarDoorOpenClose, position);
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < Size; i++)
            {
                StreetActor person = _people[i];
                _people[i] = null;
                _out[i] = false;
                _seated[i] = false;
                try
                {
                    if (person != null && person.IsValid)
                    {
                        person.InUse = false;
                        person.ResetForReuse();
                        UnityEngine.Object.Destroy(person.Character.gameObject);
                    }
                }
                catch (Exception e)
                {
                    _logger?.Error(e);
                }
            }
        }

        private StreetActor Create(Vector3 position, int seed = 0, bool female = false, bool formal = true)
        {
            using var piece = SessionWatch.Piece("people: a character being made");
            var character = PrefabHelper.CreatePrefab<ThirdPersonCharacter>(CharacterPrefab, position, Quaternion.identity, _host.transform);
            character.name = "RealLifeOverhaul Job Person";
            // Idle fidgets would play over what a job asks of them (waving, taking a parcel).
            var fidgets = character.GetComponentInChildren<BoredAnimations>(true);
            if (fidgets != null)
            {
                fidgets.pauseBoredAnimations = true;
            }
            // They go where their route takes them; left to physics a body is shoved about by whatever it brushes.
            if (character.characterRigidbody != null)
            {
                character.characterRigidbody.isKinematic = true;
            }
            var person = new StreetActor(character) { Look = ActorLook.Civilian };
            Dress(person, seed, female, formal);
            _logger?.Info("Jobs: a character was created for job scenes (two at most).");
            return person;
        }

        // Who they are is rolled anew: age, build, face, hair, casual clothes. One mesh merge.
        private static void Dress(StreetActor person)
        {
            AppearanceSetter appearance = person.Character.appearanceSetter;
            appearance.SetRandomAge();
            Gender gender = Random.value < 0.5f ? Gender.Male : Gender.Female;
            appearance.RandomizeElements(gender, SkinColorHelper.GetRandom(), CasualWear);
            Looks.Count("jobs: a character's look being built (a mesh merge)");
            appearance.UpdateVisuals();
            Looks.Done();
        }

        private static readonly AppearanceTag[] FormalWear = { AppearanceTag.Formal };

        // The same person every time: everything rolled from the seed, the game's own random sequence left as it was.
        private static void Dress(StreetActor person, int seed, bool female, bool formal)
        {
            if (seed == 0)
            {
                Dress(person);
                return;
            }
            AppearanceSetter appearance = person.Character.appearanceSetter;
            Random.State kept = Random.state;
            try
            {
                Random.InitState(seed);
                appearance.SetRandomAge();
                appearance.RandomizeElements(female ? Gender.Female : Gender.Male, SkinColorHelper.GetRandom(seed), formal ? FormalWear : CasualWear, seed);
            }
            finally
            {
                Random.state = kept;
            }
            Looks.Count("jobs: a character's look being built (a mesh merge)");
            appearance.UpdateVisuals();
            Looks.Done();
        }

        private void Shelve(StreetActor person)
        {
            try
            {
                if (person.IsValid)
                {
                    ActivityAnimators.Forget(person.Character.animator);   // a clip of the mod's still playing ends with them
                    person.ResetForReuse();
                    person.Character.gameObject.SetActive(false);
                }
            }
            catch (Exception e)
            {
                _logger?.Error(e);
            }
        }

        private const float RefreshAfter = 0.75f;   // seconds after leaving before a new look is thought of
        private static readonly int HotRefresh = HotSpots.Slot("Jobs: JobCast.Refresh");

        // A new look for whoever left the street, one at a time while shelved, when People/Looks allows (Looks.Free).
        private IEnumerator Refresh()
        {
            yield return new WaitForSeconds(RefreshAfter);
            while (true)
            {
                int slot = StaleSlot();
                if (slot < 0)
                {
                    break;
                }
                if (!Looks.Free)
                {
                    yield return null;   // a flag a frame while it waits its turn
                    continue;
                }
                using (HotSpots.Time(HotRefresh))
                {
                    StreetActor person = _people[slot];
                    try
                    {
                        GameObject body = person.Character.gameObject;
                        body.SetActive(true);
                        Dress(person);
                        Wear(slot, 0, false, false);
                        _fixed[slot] = false;   // a random look now: whoever is put out next wears it as it is
                        body.SetActive(false);
                    }
                    catch (Exception e)
                    {
                        _logger?.Error(e);
                    }
                    _stale[slot] = false;
                }
                yield return null;
            }
            _refresh = null;
        }

        // A person on the shelf who has been seen and wants a new look, or -1.
        private int StaleSlot()
        {
            for (int i = 0; i < Size; i++)
            {
                StreetActor person = _people[i];
                if (_stale[i] && !_out[i] && person != null && person.IsValid)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}

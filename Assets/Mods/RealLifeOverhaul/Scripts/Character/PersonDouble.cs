using System;
using System.Collections.Generic;
using System.Globalization;
using BigAmbitions.Characters;
using BigAmbitions.Characters.Appearance;
using Character;
using Helpers;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul
{
    /// <summary>
    /// One of the people the player knows in the game's detailed character: a copy of the contact pictures' character, dressed by
    /// the game's own code from a copy of their light body's data, posed every frame from that body's skeleton and drawn in its
    /// place while they are close and in view. The light body stays the person: it walks, holds things, is talked to and casts the
    /// shadow. Of its renderers only the merged mesh is kept off the picture meanwhile (forceRenderingOff), and only then.
    ///
    /// It is made as the player's own double is (PlayerDouble), whose bounds and skeleton helpers it uses. The pairing and the pose
    /// copy are written a second time here, as that figure is on for everybody and nothing that runs there was to change: what is
    /// put right in one belongs in the other too.
    ///
    /// Per frame: nobody out, three flags. Out: a distance and a dot product. Drawn: about forty bone rotations from array to array
    /// and the fingers. Nothing there allocates or looks anything up. <see cref="Make"/> and <see cref="Dress"/> take tens of
    /// milliseconds and are called behind a loading or black screen only, one a frame (PersonDoubles).
    ///
    /// What the engine does only when a mesh is first drawn (its skinning buffers, a shader nothing has used yet) and as a few hundred
    /// objects are switched on belongs there too. So one that is dressed stands before the camera for one covered frame
    /// (<see cref="StandAhead"/>), is never drawn in play before a camera has drawn it there (<see cref="Undrawn"/>), and stays switched on
    /// until it is let go: what puts it on the picture and off it in play is its parts' forceRenderingOff alone.
    /// </summary>
    internal sealed class PersonDouble
    {
        private const int SeeThrough = 2600;   // the render queue from which HDRP draws a material after the solid ones

        private static readonly AppearanceTag[] Casual = { AppearanceTag.Casual };

        // Dark brown, for eyes whose colour no look gives: the game's roll leaves them 0, 0, 0, which is black close up. (A look has a colour when its alpha is not 0.)
        private static readonly Color32 PlainEyes = new Color32(58, 38, 22, 255);

        private static readonly List<Material> Materials = new List<Material>(8);
        private static readonly List<Renderer> SwitchedOn = new List<Renderer>(PersonDoubleRules.MostRenderers);

        private readonly GameObject _holder;
        private readonly GameObject _object;
        private readonly Transform _root;
        private readonly AppearanceSetter _look;
        private readonly CharacterData _roll = new CharacterData();   // what a face is rolled on: never a record that is worn

        // Whose it is.
        private CityPerson _body;
        private ThirdPersonCharacter _character;
        private GameObject _lightObject;
        private Transform _lightRoot;
        private AppearanceSetter _light;
        private SkinnedMeshRenderer _merged;   // the mesh of the light look this was dressed from: with another one there their look has changed
        private bool _usable;
        private bool _undrawn;   // no camera has drawn it since it was dressed

        // What is drawn.
        private readonly List<SkinnedMeshRenderer> _parts = new List<SkinnedMeshRenderer>(PersonDoubleRules.MostRenderers);
        private Animator _animator;
        private AnimatorCullingMode _culling;
        private bool _ahead;   // it stands before the camera for its first draw, for this one covered frame
        private bool _near;    // they are out, close enough and not behind the camera
        private bool _drawn;   // it is on the picture in their light body's place

        // The pose copy.
        private Transform[] _from = Array.Empty<Transform>();
        private Transform[] _to = Array.Empty<Transform>();
        // Fingers the light hand does not have (middle, little) follow the one beside them that it does (index, ring).
        private Transform[] _fingerFrom = Array.Empty<Transform>();
        private Transform[] _fingerTo = Array.Empty<Transform>();
        private Quaternion[] _fingerOffset = Array.Empty<Quaternion>();
        private Transform _fromHips, _toHips, _fromArmature, _toArmature;
        private float _hipsScale = 1f;
        private Vector3 _appliedScale = Vector3.one;

        private PersonDouble(GameObject holder, GameObject copy)
        {
            _holder = holder;
            _object = copy;
            _root = copy.transform;
            _look = copy.GetComponent<AppearanceSetter>();
        }

        // ---------------------------------------------------------------- what the component asks

        /// <summary>The number of the light body this is tied to, 0 for none and once that body is gone.</summary>
        internal int BodyId => _body != null && _body.Valid ? _body.Character.GetInstanceID() : 0;

        /// <summary>Tied to this body and dressed as it is now, or found unfit for this very look: nothing to do for them.</summary>
        internal bool Settled(CityPerson body) => ReferenceEquals(_body, body) && ReferenceEquals(_light.lastMergedMeshRenderer, _merged);

        /// <summary>Their light body is out, shown, on its feet and in the look this was dressed from, and this has had its first draw behind a screen. With nobody out, three flags.</summary>
        internal bool Out => _usable && !_undrawn && !_body.Lost && _character.visible && ReferenceEquals(_light.lastMergedMeshRenderer, _merged) && _lightObject.activeInHierarchy;

        /// <summary>Dressed, and drawn by no camera since: until one has behind a screen (<see cref="StandAhead"/>) they stay in their light body.</summary>
        internal bool Undrawn => _usable && _undrawn;

        internal bool Drawn => _drawn;

        /// <summary>They are where they are drawn in detail, whether or not the cost test keeps them in their light body just now.</summary>
        internal bool Near => _near;

        /// <summary>Whose it is, and the look last put on, for the self-check lines and the F9 report.</summary>
        internal KnownCast Cast { get; private set; }
        internal string Missing { get; private set; }     // what they wear that the detailed set does not have, or null
        internal string Why { get; private set; }         // why they stay in their light body, or null
        internal int Renderers => _parts.Count;
        internal int Draws { get; private set; }
        internal int GlassDraws { get; private set; }     // those drawn after the solid ones: hair, brows, lashes
        internal int Triangles { get; private set; }
        internal int Bones => _from.Length;
        internal float Gap { get; private set; } = -1f;   // metres: the largest joint offset measured last, below 0 before any
        internal float MostGap { get; private set; }      // ...and what it may be for somebody of their size
        internal string GapBone { get; private set; } = string.Empty;

        // ---------------------------------------------------------------- making

        /// <summary>
        /// A copy of the contact pictures' character, inert and switched off, dressed as whoever was photographed last. Tens of
        /// milliseconds: behind a loading or black screen only.
        /// </summary>
        internal static PersonDouble Make(AppearanceSetter source, Transform parent)
        {
            // Copied into a parent that is switched off, so that none of the scripts on the copy wake before they are removed.
            var holder = new GameObject("RealLifeOverhaul Known Person");
            try
            {
                holder.SetActive(false);
                holder.transform.SetParent(parent, false);
                GameObject copy = Object.Instantiate(source.gameObject, holder.transform);
                copy.name = "RealLifeOverhaul Known Person";   // (no search for a detailed character to copy ever takes one of these)
                copy.transform.localPosition = Vector3.zero;
                copy.transform.localRotation = Quaternion.identity;
                copy.transform.localScale = Vector3.one;
                CharacterTools.Strip(copy, PlayerDouble.KeepOnDouble, false);
                foreach (Animator animator in copy.GetComponentsInChildren<Animator>(true))
                {
                    animator.enabled = false;   // kept only because the game's appearance code sets a value on it
                }
                foreach (BlendshapeWrapper shapes in copy.GetComponentsInChildren<BlendshapeWrapper>(true))
                {
                    shapes.enabled = false;   // its methods are used; its Start would only copy a look's values once more, in play
                }
                foreach (SkinnedMeshRenderer part in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    PlayerDouble.ClearShapes(part);   // whatever face was photographed last
                }
                var made = new PersonDouble(holder, copy);
                made._look.skipMeshMerging = true;
                made._look.meshCombiner = null;
                made._look.visualsUpdated = null;
                CharacterTools.SetLayer(made._root, LayerHelper.HumanLayerIndex);   // the layer of every pedestrian, and of the light mesh it stands in for
                copy.SetActive(false);
                holder.SetActive(true);
                return made;
            }
            catch (Exception)
            {
                Object.Destroy(holder);
                throw;
            }
        }

        // ---------------------------------------------------------------- dressing

        /// <summary>
        /// Ties it to somebody's light body and dresses it as that body is now, with the face of their contact picture. Tens of
        /// milliseconds: behind a loading or black screen only. True if it can stand in for them, switched on with its parts off the
        /// picture; if not, <see cref="Why"/> says why, it is switched off, and they stay in their light body until their look changes.
        /// </summary>
        internal bool Dress(KnownPerson person)
        {
            LetGo();
            Cast = person.Cast;
            _body = person.Body;
            _character = _body.Character;
            _lightObject = _character.gameObject;
            _lightRoot = _character.transform;
            _light = _character.appearanceSetter;
            _merged = _light.lastMergedMeshRenderer;
            _animator = _character.animator;
            Missing = null;
            Draws = GlassDraws = Triangles = 0;
            Gap = -1f;
            GapBone = string.Empty;
            try
            {
                Why = Wear(person.Seed != 0 ? person.Seed : 1);
                _usable = _undrawn = Why == null;
            }
            finally
            {
                if (!_usable)
                {
                    _object.SetActive(false);   // unfit, or left half dressed by a fault: nothing of it may stand on the picture
                }
            }
            return _usable;
        }

        // The look itself; null, or why it cannot stand in for them.
        private string Wear(int seed)
        {
            for (int i = 0; i < _parts.Count; i++)
            {
                _parts[i].forceRenderingOff = false;   // the last person's, kept off the picture until now: some of them may be worn again
            }
            _parts.Clear();
            SkinnedMeshRenderer lightHead = _light.HeadMesh;
            if (_merged == null || lightHead == null)
            {
                return "their own body has no mesh";
            }
            CharacterData worn = _light.data.Copy();   // the game's appearance code keeps the record it is given
            Face(worn, seed);
            _object.SetActive(true);

            // The game writes only the face and body shapes a look lists: what the last person left is cleared first.
            IReadOnlyList<SkinnedMeshRenderer> parts = _look.GetSelectedMeshRenderers();
            for (int i = 0; i < parts.Count; i++)
            {
                PlayerDouble.ClearShapes(parts[i]);
            }
            PlayerDouble.ClearShapes(_look.maleHeadMesh);
            PlayerDouble.ClearShapes(_look.femaleHeadMesh);
            _look.SetAppearance(worn);

            SkinnedMeshRenderer head = _look.HeadMesh;
            parts = _look.GetSelectedMeshRenderers();
            for (int i = 0; i < parts.Count; i++)
            {
                _parts.Add(parts[i]);
            }
            if (head == null || parts.Count == 0)
            {
                return "the detailed character came out empty";
            }
            _parts.Add(head);
            // Whatever else of it draws now is a part too, and what is not skinned is switched off (today's set has neither): the object stays
            // switched on while it is not to be seen.
            _look.GetComponentsInChildren(false, SwitchedOn);
            for (int i = 0; i < SwitchedOn.Count; i++)
            {
                if (!(SwitchedOn[i] is SkinnedMeshRenderer part))
                {
                    SwitchedOn[i].enabled = false;
                }
                else if (part.enabled && !_parts.Contains(part))
                {
                    _parts.Add(part);
                }
            }
            SwitchedOn.Clear();
            uint lit = lightHead.renderingLayerMask;   // lit as they are; their own shadow mesh stays the only thing casting a shadow
            for (int i = 0; i < _parts.Count; i++)
            {
                PlayerDouble.Finish(_parts[i], lit);
            }
            Count();
            Missing = MissingPieces();
            if (Missing != null)
            {
                return "the detailed set has no " + Missing;
            }

            // The hair finish is taken up while the parts still draw: hair that is kept off the picture is not seen as hair there, and the
            // finish would never come, without a word. Only then are the parts kept off it, until StandAhead and then Follow put them on.
            CharacterQuality.Instance?.Other(_look);
            CharacterTools.SharpenTextures(_look);
            for (int i = 0; i < _parts.Count; i++)
            {
                _parts[i].forceRenderingOff = true;
            }
            string apart = Pair(lightHead, head);
            if (apart != null)
            {
                return apart;
            }
            Pose();
            MeasureGap();
            MostGap = PlayerDouble.MaxBoneGap * Mathf.Max(0.1f, _lightRoot.lossyScale.y);
            return Gap <= MostGap ? null : "the two skeletons do not line up: '" + GapBone + "' is " + Gap.ToString("F2", CultureInfo.InvariantCulture) + " m away";
        }

        // The face on their contact picture, rolled from the seed on this detailed set as Phone/Contacts/PortraitTurn rolls it. Of that
        // roll only the face is taken: the light set has no such pieces, and everything else is what they are seen in. Somebody whose
        // look was kept from the street has no face of their own there either: at rest, as on their picture.
        private void Face(CharacterData worn, int seed)
        {
            if (!PersonLooks.TryGet(seed, out _))
            {
                // The game's own list of face shapes keeps the last face rolled here and passes on only what changes: back to nothing first.
                _roll.gender = worn.gender;
                _roll.elements.Clear();
                _roll.blendshapes.Clear();
                _look.data = _roll;
                _look.Blendshapes.ResetAllBlendShapes();
                Random.State dice = Random.state;
                Random.InitState(seed);
                try
                {
                    _look.RandomizeElements(worn.gender, SkinColorHelper.GetRandom(seed), Casual, seed);
                }
                finally
                {
                    Random.state = dice;
                }
                worn.elements.RemoveAll(IsFace);
                worn.elements.AddRange(_roll.elements.FindAll(IsFace));
                worn.blendshapes = new List<FacialBlendshape>(_roll.blendshapes);
            }
            // The game looks a shape's number up once a session for both sexes and keeps it, "not there" too: a name this head lacks would
            // take that shape from everybody, the player included.
            Mesh head = (worn.gender == Gender.Male ? _look.maleHeadMesh : _look.femaleHeadMesh).sharedMesh;
            worn.blendshapes.RemoveAll(shape => shape == null || string.IsNullOrEmpty(shape.name) || head.GetBlendShapeIndex(shape.name) < 0);
            if (worn.eyesColor.a == 0)
            {
                worn.eyesColor = PlainEyes;
            }
        }

        private static bool IsFace(AppearanceElementData piece)
        {
            return piece != null && (piece.type == AppearanceElementType.Head || piece.type == AppearanceElementType.Eyes || piece.type == AppearanceElementType.Mouth
                                     || piece.type == AppearanceElementType.Nose || piece.type == AppearanceElementType.Eyebrows);
        }

        // Every piece they are visibly wearing must be in the detailed set under the same id.
        private string MissingPieces()
        {
            string missing = null;
            List<AppearanceElementData> worn = _light.data.elements;
            for (int i = 0; i < worn.Count; i++)
            {
                AppearanceElementData piece = worn[i];
                if (piece != null && !string.IsNullOrEmpty(piece.variantId) && PlayerDouble.IsWornPiece(piece.type)
                    && PlayerDouble.HasVisibleVariant(_light, piece) && !PlayerDouble.HasVisibleVariant(_look, piece))
                {
                    missing = (missing == null ? string.Empty : missing + ", ") + piece.type + " '" + piece.variantId + "'";
                }
            }
            return missing;
        }

        // What this look comes to on the graphics card.
        private void Count()
        {
            int draws = 0, glass = 0;
            long corners = 0;
            for (int i = 0; i < _parts.Count; i++)
            {
                _parts[i].GetSharedMaterials(Materials);
                draws += Materials.Count;
                for (int k = 0; k < Materials.Count; k++)
                {
                    glass += Materials[k] != null && Materials[k].renderQueue >= SeeThrough ? 1 : 0;
                }
                Mesh mesh = _parts[i].sharedMesh;
                for (int k = 0; mesh != null && k < mesh.subMeshCount; k++)
                {
                    corners += mesh.GetIndexCount(k);
                }
            }
            Materials.Clear();
            Draws = draws;
            GlassDraws = glass;
            Triangles = (int)(corners / 3);
        }

        // ---------------------------------------------------------------- skeleton

        // Pairs the two skeletons by bone name, after every dressing (another sex is another skeleton). Null, or why they do not pair.
        private string Pair(SkinnedMeshRenderer lightHead, SkinnedMeshRenderer head)
        {
            Transform fromHips = PlayerDouble.FindHips(lightHead), toHips = PlayerDouble.FindHips(head);
            if (fromHips == null || toHips == null || fromHips.parent == null || toHips.parent == null)
            {
                return "a skeleton has no hips bone";
            }
            var byName = new Dictionary<string, Transform>(64);
            foreach (Transform bone in fromHips.GetComponentsInChildren<Transform>(true))
            {
                if (!byName.ContainsKey(bone.name))
                {
                    byName.Add(bone.name, bone);
                }
            }
            var from = new List<Transform>(64);
            var to = new List<Transform>(64);
            foreach (Transform bone in toHips.GetComponentsInChildren<Transform>(true))
            {
                if (byName.TryGetValue(bone.name, out Transform match))
                {
                    from.Add(match);
                    to.Add(bone);
                }
            }
            _from = from.ToArray();
            _to = to.ToArray();
            if (_from.Length < PlayerDouble.MinMatchedBones)
            {
                return "only " + _from.Length + " bones of the two skeletons have the same name";
            }
            _fromHips = fromHips;
            _toHips = toHips;
            _fromArmature = fromHips.parent;
            _toArmature = toHips.parent;
            PoseUnmatchedBones(head, byName);

            // The height of the hips is copied as a place, so it is put right for two skeletons of another scale or slightly other legs:
            // the feet would float or sink. Each is measured against its own character's root.
            float fromRoot = Mathf.Max(1e-5f, _lightRoot.lossyScale.y), toRoot = Mathf.Max(1e-5f, _root.lossyScale.y);
            float fromUnit = Mathf.Max(1e-5f, _fromArmature.lossyScale.y / fromRoot), toUnit = Mathf.Max(1e-5f, _toArmature.lossyScale.y / toRoot);
            float fromLeg = PlayerDouble.LegLength(fromHips) / fromRoot, toLeg = PlayerDouble.LegLength(toHips) / toRoot;
            bool alike = fromLeg > 0.1f && toLeg > 0.1f && Mathf.Abs(toLeg / fromLeg - 1f) <= PlayerDouble.MaxLegRatioOff;
            _hipsScale = fromUnit / toUnit * (alike ? toLeg / fromLeg : 1f);
            return null;
        }

        // The bones only the detailed skeleton has: the middle finger follows the index and the little finger the ring, each from its own
        // rest pose, and what has nothing to follow (jaw, eyes) is put at rest once. The whole account is PlayerDouble's.
        private void PoseUnmatchedBones(SkinnedMeshRenderer head, Dictionary<string, Transform> onLight)
        {
            _fingerFrom = Array.Empty<Transform>();
            _fingerTo = Array.Empty<Transform>();
            _fingerOffset = Array.Empty<Quaternion>();
            Mesh mesh = head.sharedMesh;
            Transform[] bones = head.bones;
            Matrix4x4[] rest = mesh != null ? mesh.bindposes : null;
            if (rest == null || rest.Length != bones.Length)
            {
                return;
            }
            var followFrom = new List<Transform>(12);
            var followTo = new List<Transform>(12);
            var followOffset = new List<Quaternion>(12);
            for (int i = 0; i < bones.Length; i++)
            {
                Transform bone = bones[i];
                int parent = bone == null || bone.parent == null || onLight.ContainsKey(bone.name) ? -1 : Array.IndexOf(bones, bone.parent);
                if (parent < 0)
                {
                    continue;
                }
                // A bind pose takes mesh space to bone space, so parent * inverse(child) is the child's rest pose in its parent.
                Quaternion restRotation = (rest[parent] * rest[i].inverse).rotation;
                string leaderName = PlayerDouble.Leader(bone.name);
                int leader = leaderName != null ? PlayerDouble.IndexOfBone(bones, leaderName) : -1;
                int leaderParent = leader >= 0 && bones[leader].parent != null ? Array.IndexOf(bones, bones[leader].parent) : -1;
                if (leaderParent >= 0 && onLight.TryGetValue(leaderName, out Transform driver))
                {
                    // follower = its rest * (what the leader has on top of the leader's rest)
                    Quaternion leaderRest = (rest[leaderParent] * rest[leader].inverse).rotation;
                    followFrom.Add(driver);
                    followTo.Add(bone);
                    followOffset.Add(restRotation * Quaternion.Inverse(leaderRest));
                }
                else
                {
                    bone.localRotation = restRotation * PlayerDouble.FingerCurl(bone.name);
                }
            }
            _fingerFrom = followFrom.ToArray();
            _fingerTo = followTo.ToArray();
            _fingerOffset = followOffset.ToArray();
        }

        // Every copied joint must sit where the light body's does: skeletons of another rest pose would twist, and this is where it shows.
        private void MeasureGap()
        {
            float worst = 0f;
            string bone = string.Empty;
            for (int i = 0; i < _from.Length; i++)
            {
                float gap = _from[i] != null && _to[i] != null ? Vector3.Distance(_from[i].position, _to[i].position) : 0f;
                if (gap > worst)
                {
                    worst = gap;
                    bone = _to[i].name;
                }
            }
            Gap = worst;
            GapBone = bone;
        }

        // ---------------------------------------------------------------- the first draw, behind a screen

        /// <summary>
        /// On the picture <paramref name="away"/> metres before the camera, for a frame that a screen covers whole. Its light body is left as
        /// it is. The next frame begins with <see cref="StepBack"/>, whatever the screen does by then.
        /// </summary>
        internal void StandAhead(Vector3 eye, Vector3 forward, float away)
        {
            _ahead = true;
            _root.position = eye + forward * away + Vector3.down * (PersonDoubleRules.Height * 0.5f * _root.localScale.y);
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_parts[i] != null)
                {
                    _parts[i].allowOcclusionWhenDynamic = false;   // a wall between the camera and there would leave it out
                    _parts[i].forceRenderingOff = false;
                }
            }
        }

        /// <summary>Off the picture again. True if a camera has drawn it there: from now on it may be drawn in play.</summary>
        internal bool StepBack()
        {
            if (!_ahead)
            {
                return false;
            }
            _ahead = false;
            bool seen = false;
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_parts[i] != null)
                {
                    seen |= _parts[i].isVisible;   // (what the engine drew in the frame before this one)
                    _parts[i].forceRenderingOff = true;
                    _parts[i].allowOcclusionWhenDynamic = true;
                }
            }
            _undrawn = !seen;
            return seen;
        }

        // ---------------------------------------------------------------- each frame, and giving back

        /// <summary>
        /// A frame of somebody who is out (<see cref="Out"/>), in LateUpdate, after the game has posed them: drawn in detail while near
        /// and not behind the camera, unless <paramref name="held"/> keeps them in their light body for the cost test.
        /// </summary>
        internal void Follow(Vector3 eye, Vector3 forward, float reachIn, float reachOut, bool held)
        {
            Vector3 offset = _lightRoot.position - eye;
            _near = PersonDoubleRules.Shown(_near, offset.sqrMagnitude, Vector3.Dot(offset, forward), reachIn, reachOut);
            bool draw = _near && !held;
            if (draw != _drawn)
            {
                Draw(draw);
            }
            if (draw)
            {
                Pose();
            }
        }

        // One of the two on the picture, never both and never neither: the pose is taken in the same frame.
        private void Draw(bool draw)
        {
            _drawn = draw;
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_parts[i] != null)
                {
                    _parts[i].forceRenderingOff = !draw;
                }
            }
            if (_merged != null)
            {
                _merged.forceRenderingOff = draw;   // still "enabled" as far as the game is concerned: its own show and hide keep working
            }
            if (_animator != null)
            {
                if (draw)
                {
                    _culling = _animator.cullingMode;
                }
                _animator.cullingMode = draw ? AnimatorCullingMode.AlwaysAnimate : _culling;   // with its mesh off the picture it would count as unseen, and stop
            }
        }

        // The pose of their light body: the whole cost of a frame of somebody drawn.
        private void Pose()
        {
            Vector3 scale = _lightRoot.lossyScale;
            if (scale != _appliedScale)
            {
                _appliedScale = scale;
                _root.localScale = scale;
            }
            _root.SetPositionAndRotation(_lightRoot.position, _lightRoot.rotation);
            _toArmature.SetPositionAndRotation(_fromArmature.position, _fromArmature.rotation);
            _toHips.localPosition = _fromHips.localPosition * _hipsScale;
            Transform[] from = _from, to = _to;
            for (int i = 0; i < from.Length; i++)
            {
                to[i].localRotation = from[i].localRotation;
            }
            Transform[] fingerFrom = _fingerFrom;
            for (int i = 0; i < fingerFrom.Length; i++)
            {
                _fingerTo[i].localRotation = _fingerOffset[i] * fingerFrom[i].localRotation;
            }
        }

        /// <summary>Their light body on the picture again and this one off it; nothing if it is so already.</summary>
        internal void PutAway()
        {
            _near = false;
            if (_drawn)
            {
                Draw(false);
            }
        }

        /// <summary>Theirs no longer, switched off whatever state it is in (half dressed too), and nothing of their body kept. Safe at any time.</summary>
        internal void LetGo()
        {
            PutAway();
            StepBack();
            if (_object != null)
            {
                _object.SetActive(false);
            }
            _usable = _undrawn = false;
            _body = null;
            _character = null;
            _lightObject = null;
            _lightRoot = null;
            _light = null;
            _merged = null;
            _animator = null;
            _from = _to = _fingerFrom = _fingerTo = Array.Empty<Transform>();
            _fingerOffset = Array.Empty<Quaternion>();
            _fromHips = _toHips = _fromArmature = _toArmature = null;
        }

        /// <summary>
        /// Let go and destroyed, whatever goes wrong before that, and its own materials with it: the game's appearance code frees those
        /// it made, the hair finish those of its own.
        /// </summary>
        internal void Destroy()
        {
            try
            {
                LetGo();
                CharacterQuality.Instance?.OtherGone(_look);   // before the engine is told: its renderers are gone only at the end of the frame
            }
            finally
            {
                if (_holder != null)
                {
                    Object.Destroy(_holder);
                }
            }
        }

        // ---------------------------------------------------------------- for the F9 report

        /// <summary>Whose it is in words, never by name.</summary>
        internal static string Role(KnownCast cast)
        {
            return cast == KnownCast.Partner ? "the partner" : cast == KnownCast.Mother ? "Mom" : cast == KnownCast.Social ? "a friend or date" : "the roommate";
        }

        /// <summary>One person for the F9 report: whose it is, whether it is drawn and why not, and what it comes to.</summary>
        internal string Describe(Vector3 eye)
        {
            if (_body == null || !_body.Valid)
            {
                return "made, nobody's now";
            }
            if (Drawn)
            {
                MeasureGap();
            }
            CultureInfo c = CultureInfo.InvariantCulture;
            string state = Drawn ? "DRAWN" : Why != null ? "not drawn, " + Why : Undrawn ? "not drawn, no camera has drawn it behind a screen yet: ready after the next black screen"
                : !_body.InUse ? "not drawn, they are not out" : Out ? "not drawn, too far away or behind the camera"
                : ReferenceEquals(_light.lastMergedMeshRenderer, _merged) ? "not drawn, their own body is not shown" : "not drawn, their look has changed: ready after the next black screen";
            return Role(Cast) + ": " + state + "; " + Renderers + " renderers, " + Draws + " draws (" + GlassDraws + " transparent), " + Triangles.ToString("N0", c) + " triangles, "
                   + Bones + " bones follow, largest joint offset " + Gap.ToString("F3", c) + " m at '" + GapBone + "', " + Vector3.Distance(eye, _lightRoot.position).ToString("F1", c)
                   + " m from the camera";
        }
    }
}

using System;
using System.Collections.Generic;
using RealLifeOverhaul.Uptown;
using UnityEngine;

namespace RealLifeOverhaul.Amenities
{
    /// <summary>
    /// The Game file of the amenities on empty land, the only one of their files that touches the scene: AmenityRules' plots laid from the game's own
    /// pieces, found by GamePieces as the parks', the street furniture's and the campus's are (the parks' own templates for the trees, bushes, bench,
    /// bin, lamp, fountain, statue and the pavement's material; the campus's for the half court, the hoop, the playground fence, its post and the
    /// climbing frame), every paving rectangle a flat quad of the game's pavement material. Everything is laid under one holder under the art's, made
    /// asleep and woken together, before the walking ground grows, so both walking meshes are grown round the trees, benches and fences. A plot
    /// whose essential pieces were not found is left out whole (a court with no fence would read as a mistake), a lone missing piece is left out
    /// with its name in the log. A piece that must give way is destroyed on the second's look (<see cref="Remove"/>); the walking meshes keep
    /// the cut it left until the next load, inside land that is somebody's now. COST: nothing after the load but a loop over the standing pieces
    /// when the second's look finds a lot claimed.
    /// </summary>
    internal static class AmenityGame
    {
        public const string HolderName = "RealLifeOverhaul Uptown amenities";   // under the art's holder: the ground's count of the game's colliders leaves it out

        private const float Reach = 40f;      // m from its fixed place a template must be: farther, and the game's scene has moved
        private const float Surface = ParksGame.PavingRise;   // the height flat pieces lie at over the ground: the court's plane, as the campus lays it

        // The campus's templates (Build 3682, the scene scan of 25 and 26 Oct 2026; Schools/SchoolsGame): drawn on their own, never in a static batch.
        private const int CourtRow = ParksGame.Pavement + 1;
        private const int HoopRow = CourtRow + 1;
        private const int FenceRow = CourtRow + 2;
        private const int PostRow = CourtRow + 3;
        private const int ClimbRow = CourtRow + 4;

        private static readonly PieceTemplate[] Templates = Rows();
        private static readonly GameObject[] Found = new GameObject[Templates.Length];

        private sealed class Stood
        {
            public AmenityPiece Piece;
            public GameObject Go;
            public Mesh Mesh;      // a paving's own mesh, destroyed with it
            public bool Gone;
        }

        private static GameObject _holder;   // the one holder of every piece, under the art's
        private static readonly List<Stood> All = new List<Stood>(AmenityRules.PiecesMost);
        private static readonly Dictionary<AmenityPiece, Stood> Of = new Dictionary<AmenityPiece, Stood>(AmenityRules.PiecesMost);   // a plot's piece to what stands for it
        private static readonly List<PlanBox> Rect = new List<PlanBox>(1);
        private static readonly int[] LaidByKind = new int[13];
        private static readonly int[] PlannedByKind = new int[13];
        private static readonly HashSet<string> Left = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>The pieces laid at this load, and those planned (a plot left out, or a template not found, is the difference).</summary>
        public static int Laid { get; private set; }
        public static int Planned { get; private set; }

        /// <summary>The pieces given way since this load's laying.</summary>
        public static int Removed { get; private set; }

        /// <summary>The plots laid, and the plots left out for want of an essential piece.</summary>
        public static int PlotsLaid { get; private set; }
        public static int PlotsLeft => Left.Count;

        /// <summary>The metres of paving laid, in squares.</summary>
        public static float Paved { get; private set; }

        /// <summary>The kinds whose template was not found at this load, in a word each, or null.</summary>
        public static string Missing { get; private set; }

        /// <summary>What was found and what was not at this load, for Player.log: "found: a, b; not found: c".</summary>
        public static string FoundWords { get; private set; }

        /// <summary>The pieces standing now.</summary>
        public static int Standing => Laid - Removed;

        /// <summary>The pieces of a kind laid at this load.</summary>
        public static int Count(AmenityPieceKind kind) => LaidByKind[(int)kind];

        /// <summary>The pieces of a kind the plots have, in every plot laid.</summary>
        public static int Plan(AmenityPieceKind kind) => PlannedByKind[(int)kind];

        private static PieceTemplate[] Rows()
        {
            PieceTemplate[] parks = ParksGame.TemplateRows;
            var rows = new PieceTemplate[ClimbRow + 1];
            Array.Copy(parks, rows, parks.Length);
            rows[CourtRow] = new PieceTemplate { Root = "BuildingBlocks", Name = "SM_BasketballCourt", X = -452.71f, Z = -326.32f, Y = Surface };
            rows[HoopRow] = new PieceTemplate { Root = "BuildingBlocks", Name = "Prefab_BasketballHoop", X = -454.67f, Z = -326.22f, Y = 1.15f };
            rows[FenceRow] = new PieceTemplate { Root = "Roads", Name = "Playground_Fence_Modular", X = -1600.71f, Z = -1168.75f, Y = 0f };
            rows[PostRow] = new PieceTemplate { Root = "Roads", Name = "Playground_Fence_ModularFinal", X = -1659.65f, Z = -1168.76f, Y = 0f };
            rows[ClimbRow] = new PieceTemplate { Root = "BuildingBlock(1,1)", Name = "Playground_Climbing", X = -1655.96f, Z = -1178.12f, Y = 0f, Within = Reach };
            return rows;
        }

        /// <summary>
        /// Lays every plot under <paramref name="art"/>, the copied modules' holder: the templates found, each plot's pieces copied, the paving cut,
        /// all made asleep and woken together. Returns the pieces laid.
        /// </summary>
        public static int Lay(Transform art)
        {
            Forget();
            if (art == null)
            {
                Missing = "the art's holder";
                return 0;
            }
            Missing = GamePieces.Find(Templates, Found);
            FoundWords = GamePieces.Words(Templates, Found);
            var holder = new GameObject(HolderName);
            holder.SetActive(false);
            holder.transform.SetParent(art, false);
            Material paving = ParksGame.PavingFrom(Found[ParksGame.Pavement]);
            IReadOnlyList<AmenityPlot> plots = AmenityRules.Plots;
            for (int p = 0; p < plots.Count; p++)
            {
                AmenityPlot plot = plots[p];
                if (!CanStand(plot))
                {
                    Left.Add(plot.Id);
                    continue;
                }
                PlotsLaid++;
                for (int i = 0; i < plot.Pieces.Count; i++)
                {
                    AmenityPiece piece = plot.Pieces[i];
                    PlannedByKind[(int)piece.Kind]++;
                    Planned++;
                    Stood stood = piece.Kind == AmenityPieceKind.Paving ? Pave(plot, piece, i, holder.transform, paving) : Copy(plot, piece, i, holder.transform);
                    if (stood == null)
                    {
                        continue;
                    }
                    All.Add(stood);
                    Of[piece] = stood;
                    LaidByKind[(int)piece.Kind]++;
                    Laid++;
                }
            }
            holder.SetActive(true);
            _holder = holder;
            Physics.SyncTransforms();   // the trees, benches and fences just woken stand where the ground is grown round them
            return Laid;
        }

        /// <summary>What was laid is forgotten (its pieces go with the art's holder): a new load begins.</summary>
        public static void Forget()
        {
            Laid = 0;
            Planned = 0;
            Removed = 0;
            PlotsLaid = 0;
            Paved = 0f;
            Missing = null;
            FoundWords = null;
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].Mesh != null)
                {
                    UnityEngine.Object.Destroy(All[i].Mesh);
                }
            }
            All.Clear();
            Of.Clear();
            _holder = null;
            Left.Clear();
            Array.Clear(LaidByKind, 0, LaidByKind.Length);
            Array.Clear(PlannedByKind, 0, PlannedByKind.Length);
            Array.Clear(Found, 0, Found.Length);
        }

        // A plot stands only with its essential pieces: a court has its half court, hoop and fence, a playground its frame and fence.
        private static bool CanStand(AmenityPlot plot)
        {
            switch (plot.Kind)
            {
                case AmenityKind.Court: return Found[CourtRow] != null && Found[HoopRow] != null && Found[FenceRow] != null && Found[PostRow] != null;
                case AmenityKind.Playground: return Found[ClimbRow] != null && Found[FenceRow] != null && Found[PostRow] != null;
                default: return true;
            }
        }

        private static int TemplateOf(AmenityPiece piece)
        {
            switch (piece.Kind)
            {
                case AmenityPieceKind.Tree: return ParksGame.Tree + piece.Variant % (ParksRules.TreeKinds + 1);
                case AmenityPieceKind.Bush: return ParksGame.Bush + piece.Variant % ParksRules.BushKinds;
                case AmenityPieceKind.Bench: return ParksGame.Bench;
                case AmenityPieceKind.Bin: return ParksGame.Bin;
                case AmenityPieceKind.Lamp: return ParksGame.Lamp;
                case AmenityPieceKind.Fountain: return ParksGame.Fountain;
                case AmenityPieceKind.Statue: return ParksGame.Statue;
                case AmenityPieceKind.Court: return CourtRow;
                case AmenityPieceKind.Hoop: return HoopRow;
                case AmenityPieceKind.Fence: return FenceRow;
                case AmenityPieceKind.Post: return PostRow;
                case AmenityPieceKind.Climb: return ClimbRow;
                default: return -1;
            }
        }

        // One piece copied from the game's, at its place on the ground; null where the template was not found.
        private static Stood Copy(AmenityPlot plot, AmenityPiece piece, int index, Transform parent)
        {
            int t = TemplateOf(piece);
            if (t < 0 || Found[t] == null)
            {
                return null;
            }
            float x = piece.X, z = piece.Z;
            if (piece.Kind == AmenityPieceKind.Fence)
            {
                // The game's module reaches back its whole length along its own -Z from where it stands: it stands at its far end, half a module on from its middle.
                double yaw = piece.Yaw * Math.PI / 180.0;
                x += (float)Math.Sin(yaw) * AmenityRules.FenceReach;
                z += (float)Math.Cos(yaw) * AmenityRules.FenceReach;
            }
            Vector3 at = new Vector3(x, UptownLots.GroundY + Templates[t].Y, z);
            GameObject copy = GamePieces.Stand(Found[t], parent, HolderName + " " + plot.Id + " " + piece.Kind + " " + index, at, piece.Yaw);
            if (piece.Kind == AmenityPieceKind.Court)
            {
                copy.transform.localScale = copy.transform.localScale * piece.Scale;   // the game's own scale, stretched evenly
            }
            else if (piece.Kind == AmenityPieceKind.Lamp)
            {
                ParksGame.Unlit(copy);
            }
            else if (piece.Kind == AmenityPieceKind.Fountain)
            {
                ParksGame.Basin(copy);
            }
            return new Stood { Piece = piece, Go = copy };
        }

        // A paving rectangle: one flat quad in the game's pavement material, the texture repeating by the ground's own x and z so two meet without a seam.
        private static Stood Pave(AmenityPlot plot, AmenityPiece piece, int index, Transform parent, Material material)
        {
            if (material == null)
            {
                return null;
            }
            Rect.Clear();
            Rect.Add(new PlanBox(piece.X - piece.HalfA, piece.Z - piece.HalfD, piece.X + piece.HalfA, piece.Z + piece.HalfD, LayoutPlans.GroundTop));
            string name = HolderName + " " + plot.Id + " paving " + index;
            Mesh mesh = ParksGame.PavingMesh(Rect, name, out float area);
            Paved += area;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = go.AddComponent<MeshRenderer>();
            shown.sharedMaterial = material;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Stood { Piece = piece, Go = go, Mesh = mesh };
        }

        /// <summary>
        /// Every piece with a lot claimed under it given way: destroyed (its paving's mesh with it), and counted. <paramref name="claimed"/> is indexed as
        /// <see cref="AmenityRules.AllLots"/>. Returns the pieces removed by this call.
        /// </summary>
        public static int Remove(IReadOnlyList<bool> claimed)
        {
            return Take(claimed);
        }

        /// <summary>Every piece still standing put away at once, the option switched off in play: nothing of the amenities is left to wall in land somebody buys. Returns how many went.</summary>
        public static int RemoveAll()
        {
            return Take(null);
        }

        // The pieces given way: those with a lot claimed under them, or every one standing when no claims are given.
        private static int Take(IReadOnlyList<bool> claimed)
        {
            int gone = 0;
            for (int i = 0; i < All.Count; i++)
            {
                Stood s = All[i];
                if (s.Gone || (claimed != null && !AmenityRules.Gone(s.Piece, claimed)))
                {
                    continue;
                }
                s.Gone = true;
                gone++;
                if (s.Go != null)
                {
                    UnityEngine.Object.Destroy(s.Go);
                    s.Go = null;
                }
                if (s.Mesh != null)
                {
                    UnityEngine.Object.Destroy(s.Mesh);
                    s.Mesh = null;
                }
            }
            Removed += gone;
            return gone;
        }

        /// <summary>True while the piece stands: laid at this load and not given way since.</summary>
        public static bool Stands(AmenityPiece piece) => Of.TryGetValue(piece, out Stood s) && !s.Gone && s.Go != null;

        // The rim of the game's hoop prefab in its own frame (y up, z the way it faces): the campus hangs its nets from the same point (Build 3682).
        private const float RimUp = 1.30f, RimOut = 0.54f;

        /// <summary>
        /// The hoops standing now: the middle of each rim in the world and the unit way it faces on the flat, into two lists in step. The rim is read from
        /// the standing prefab itself, so its height and place are the game's own whatever scale it is placed at. Returns how many.
        /// </summary>
        public static int Hoops(List<Vector3> rims, List<Vector3> facings)
        {
            int n = 0;
            for (int i = 0; i < All.Count; i++)
            {
                Stood s = All[i];
                if (s.Gone || s.Go == null || s.Piece.Kind != AmenityPieceKind.Hoop)
                {
                    continue;
                }
                Transform t = s.Go.transform;
                Vector3 face = t.forward;
                face.y = 0f;
                if (face.sqrMagnitude < 0.0001f)
                {
                    continue;
                }
                rims.Add(t.TransformPoint(0f, RimUp, RimOut));
                facings.Add(face.normalized);
                n++;
            }
            return n;
        }

        /// <summary>The pieces shown or put out of the picture all together (the frame cost test's two halves); false where nothing stands.</summary>
        public static bool Show(bool shown)
        {
            if (_holder == null)
            {
                return false;
            }
            _holder.SetActive(shown);
            return true;
        }

        /// <summary>The pieces still standing over a lot of the plan (for "What is this ground?" and the test).</summary>
        public static int StandingOn(string lot)
        {
            int at = AmenityRules.LotIndex(lot), n = 0;
            for (int i = 0; at >= 0 && i < All.Count; i++)
            {
                n += !All[i].Gone && Array.IndexOf(All[i].Piece.Lots, at) >= 0 ? 1 : 0;
            }
            return n;
        }

        /// <summary>The pieces standing of a plot (the test's reading).</summary>
        public static int StandingIn(AmenityPlot plot)
        {
            int n = 0;
            for (int i = 0; i < All.Count; i++)
            {
                n += !All[i].Gone && plot.Pieces.Contains(All[i].Piece) ? 1 : 0;
            }
            return n;
        }

        /// <summary>True when a standing piece has a lot claimed under it now: the amenity is walling in land somebody has (the test's failure).</summary>
        public static int WallingIn(IReadOnlyList<bool> claimed)
        {
            int n = 0;
            for (int i = 0; i < All.Count; i++)
            {
                n += !All[i].Gone && AmenityRules.Gone(All[i].Piece, claimed) ? 1 : 0;
            }
            return n;
        }
    }
}

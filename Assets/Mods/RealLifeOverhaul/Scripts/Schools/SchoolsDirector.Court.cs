using System.Collections.Generic;
using UnityEngine;

namespace RealLifeOverhaul.Schools
{
    /// <summary>
    /// Birchwood's court as Shoot hoops (Leisure) finds it: the two hoops of the campus's court standing now, each the middle of its rim and the way it
    /// faces on the flat, read from the copies the campus stood (the game's hoop prefab, so the rim is where the game's own is at the scale it stands at).
    /// Wiring/Wiring.CourtLinks hands them to Leisure with the amenities' hoops. Asked once a second while the player stands still, never per frame.
    /// </summary>
    public sealed partial class SchoolsDirector
    {
        // The campus names each piece it copies RootName + " " + its kind (SchoolsGame.Copy): the hoops are found by that very name, once, when the campus stands.
        private static readonly string HoopName = SchoolsGame.RootName + " " + CampusPieceKind.Hoop;

        private GameObject _hoopsOf;                                                // the piece root the list below was read from
        private readonly List<Transform> _hoops = new List<Transform>(2);          // its hoops, read once for each campus that stands

        // The hoops of the standing campus, found by name once for each root it stands under (reading a name makes a string, so never on a second's look).
        private void ReadHoops()
        {
            _hoops.Clear();
            _hoopsOf = _pieceRoot;
            Transform root = _pieceRoot != null ? _pieceRoot.transform : null;
            for (int i = 0; root != null && i < root.childCount; i++)
            {
                Transform piece = root.GetChild(i);
                if (piece != null && piece.name == HoopName)
                {
                    _hoops.Add(piece);
                }
            }
        }

        /// <summary>
        /// The campus's hoops standing now, into two lists in step: the middle of each rim and the unit way it faces on the flat. Nothing before the campus
        /// stands or with the schools off. Returns how many. The rim is where the campus hangs its net: SchoolGrounds.NetTop up and NetOut out, in the hoop's own frame.
        /// </summary>
        public static int StandingHoops(List<Vector3> rims, List<Vector3> facings)
        {
            SchoolsDirector director = Instance;
            if (director == null || !director._campusStood || director._pieceRoot == null || !Settings.Schools)
            {
                return 0;
            }
            if (!ReferenceEquals(director._hoopsOf, director._pieceRoot))
            {
                director.ReadHoops();
            }
            int n = 0;
            for (int i = 0; i < director._hoops.Count; i++)
            {
                Transform piece = director._hoops[i];
                if (piece == null || !piece.gameObject.activeInHierarchy)
                {
                    continue;
                }
                Vector3 face = piece.forward;
                face.y = 0f;
                if (face.sqrMagnitude < 0.0001f)
                {
                    continue;
                }
                rims.Add(piece.TransformPoint(0f, SchoolGrounds.NetTop, SchoolGrounds.NetOut));
                facings.Add(face.normalized);
                n++;
            }
            return n;
        }
    }
}

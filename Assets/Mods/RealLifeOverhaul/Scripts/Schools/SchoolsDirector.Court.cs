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
        // The rim of the game's hoop prefab in its own frame (y up, z the way it faces): the campus's net hangs from the same point (SchoolGrounds.NetTop, NetOut).
        private const string HoopName = "RealLifeOverhaul Schools campus Hoop";

        /// <summary>
        /// The campus's hoops standing now, into two lists in step: the middle of each rim and the unit way it faces on the flat. Nothing before the campus
        /// stands or with the schools off. Returns how many.
        /// </summary>
        public static int StandingHoops(List<Vector3> rims, List<Vector3> facings)
        {
            SchoolsDirector director = Instance;
            if (director == null || !director._campusStood || director._pieceRoot == null || !Settings.Schools)
            {
                return 0;
            }
            Transform root = director._pieceRoot.transform;
            int n = 0;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform piece = root.GetChild(i);
                if (piece == null || !piece.gameObject.activeInHierarchy || piece.name != HoopName)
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

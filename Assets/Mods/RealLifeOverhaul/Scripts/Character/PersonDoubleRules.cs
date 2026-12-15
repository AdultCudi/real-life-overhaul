using System;

namespace RealLifeOverhaul
{
    /// <summary>What one covered frame does for the people the player knows (<see cref="PersonDoubleRules.Next"/>).</summary>
    internal enum PersonStep
    {
        None,    // everybody has what they need, or this black screen's time is used up
        Ready,   // their light body is not there yet, or not known to be dressed as them
        Make,    // a detailed body has to be copied
        Dress    // a detailed body has to be dressed as their light body is now
    }

    /// <summary>
    /// The arithmetic of drawing the people the player knows with the game's detailed character (PersonDoubles): from how far
    /// away, who gets one of the three bodies, and what is done in which covered frame. No Unity, no dice and no clock (the
    /// time spent is a parameter), so the offline checker compiles this very file (NavCheck, PersonDoubleCheck.cs).
    ///
    /// Cost: one <see cref="Shown"/> a person a frame while somebody is out; everything else behind a black screen only.
    /// Nothing here allocates.
    /// </summary>
    internal static class PersonDoubleRules
    {
        /// <summary>
        /// Three detailed bodies at most: three people can be waiting for the player at once (the partner and the roommate at
        /// home, and the friend or date of the plan that is on). No scene puts more than two of them close together, so a
        /// fourth would cost memory and never be seen.
        /// </summary>
        public const int Most = 3;

        /// <summary>The most people of one list that are looked at: more than can be out or waiting at once (the partner, Mom, two friends, the roommate).</summary>
        public const int MostListed = 8;

        /// <summary>Metres: how tall somebody is taken to be for the distances below.</summary>
        public const float Height = 1.75f;

        /// <summary>
        /// Drawn in detail from this share of the picture's height: 18.7 m at the on-foot camera's own 55 degrees. Somebody is
        /// then 97 lines tall at 1080, and the finer hair and face are only just worth their cost.
        /// </summary>
        public const float NearShare = 0.09f;

        /// <summary>Back to the light body under this share: 24.0 m at 55 degrees, so nobody standing on the edge flickers.</summary>
        public const float LeaveShare = 0.07f;

        /// <summary>Metres behind the camera from which somebody is not drawn in detail, and those within which they are again: room for a turn.</summary>
        public const float HideBehind = 1.5f, ShowBehind = 0.5f;

        /// <summary>
        /// Milliseconds of this work one black screen may hold. A door is 0.4 s of fades with the interior's load between them: a
        /// quarter of a second more, once in a session, passes as part of it. What is left waits for the next black screen.
        /// </summary>
        public const double MostBlackMs = 250.0;

        /// <summary>
        /// Somebody just dressed stands before the camera for one covered frame, as far away as makes them this share of the picture's
        /// height: 3.4 m at 55 degrees, with all of them in the picture. What the engine does only when a mesh is first drawn is done there.
        /// </summary>
        public const float FirstShare = 0.5f;

        /// <summary>Frames in a row they stand there while no camera draws anybody. After those the next black screen tries again.</summary>
        public const int MostTries = 5;

        /// <summary>Milliseconds a frame the mod's own part of the drawing may take on average while somebody is out.</summary>
        public const double OwnBudgetMs = 0.1;

        /// <summary>Milliseconds a frame one person may add to the main thread and to the graphics card: three stay under a tenth of a 60 fps frame.</summary>
        public const float MainBudgetMs = 0.2f, CardBudgetMs = 0.5f;

        /// <summary>What one dressed person may come to: the heaviest look the game can roll is 14 renderers and 84,000 triangles.</summary>
        public const int MostRenderers = 16, MostTriangles = 100000;

        /// <summary>
        /// Metres at which somebody <see cref="Height"/> tall fills that share of the picture's height, for a camera of this angle
        /// (degrees, top to bottom). A share and not a distance: the game's own camera stands further off with another angle.
        /// </summary>
        public static float Reach(float share, float fovDegrees)
        {
            double half = Math.Min(170.0, Math.Max(1.0, fovDegrees)) * Math.PI / 360.0;
            return (float)(Height / (2.0 * share * Math.Tan(half)));
        }

        /// <summary>
        /// Whether somebody is drawn in detail now: near enough and not behind the camera, each with a margin for who
        /// <paramref name="was"/>. <paramref name="ahead"/> is metres in front of the camera, less than nothing behind it.
        /// </summary>
        public static bool Shown(bool was, float sqrDistance, float ahead, float reachIn, float reachOut)
        {
            return was ? ahead > -HideBehind && sqrDistance < reachOut * reachOut : ahead > -ShowBehind && sqrDistance < reachIn * reachIn;
        }

        /// <summary>
        /// Which detailed body each person of the list gets, into <paramref name="into"/> (-1: none yet). The likeliest are listed
        /// first and the first <see cref="Most"/> are served. Whoever has one on their body keeps it; else a free one; else one whose
        /// body nobody listed has; else, once all are made, that of whoever is listed last after those served. A body is its
        /// number, 0 for none.
        /// </summary>
        public static void Assign(int[] wantedBodies, int wanted, int[] doubleBodies, int made, int[] into)
        {
            int served = Math.Min(wanted, Most);
            for (int i = 0; i < wanted; i++)
            {
                into[i] = -1;
                if (i < served && wantedBodies[i] != 0)
                {
                    int own = IndexOf(doubleBodies, made, wantedBodies[i]);
                    into[i] = own >= 0 && !Given(into, i, own) ? own : -1;
                }
            }
            for (int i = 0; i < served; i++)
            {
                if (wantedBodies[i] == 0 || into[i] >= 0)
                {
                    continue;
                }
                int best = -1, rank = int.MaxValue;
                for (int d = 0; d < made; d++)
                {
                    if (Given(into, served, d))
                    {
                        continue;
                    }
                    int listed = doubleBodies[d] != 0 ? IndexOf(wantedBodies, wanted, doubleBodies[d]) : -1;
                    int worth = doubleBodies[d] == 0 ? 0 : listed < 0 ? 1 : made >= Most && listed >= served ? 2 + wanted - listed : int.MaxValue;
                    if (worth < rank)
                    {
                        best = d;
                        rank = worth;
                    }
                }
                into[i] = best;
            }
        }

        /// <summary>
        /// The one step of this covered frame and whose it is: the first person served who needs something gets their light body made
        /// ready, a detailed body made, or theirs dressed. None once everybody is served, and none once <paramref name="spentMs"/>
        /// reach <paramref name="mostMs"/>: what is left waits for the next black screen.
        /// </summary>
        public static PersonStep Next(int[] bodies, int people, int[] given, bool[] settled, int made, double spentMs, double mostMs, out int who)
        {
            who = -1;
            if (spentMs >= mostMs)
            {
                return PersonStep.None;
            }
            int served = Math.Min(people, Most);
            for (int i = 0; i < served; i++)
            {
                who = i;
                if (bodies[i] == 0)
                {
                    return PersonStep.Ready;
                }
                if (given[i] < 0)
                {
                    if (made < Most)
                    {
                        return PersonStep.Make;
                    }
                }
                else if (!settled[i])
                {
                    return PersonStep.Dress;
                }
            }
            who = -1;
            return PersonStep.None;
        }

        /// <summary>Whether this covered frame is worth a first draw: somebody dressed has been drawn by no camera, and this screen has a try left.</summary>
        public static bool FirstDue(int undrawn, int tries)
        {
            return undrawn > 0 && tries < MostTries;
        }

        /// <summary>The frames in a row that drew nobody, after one more in which <paramref name="seen"/> people were drawn for the first time.</summary>
        public static int Tries(int tries, int seen)
        {
            return seen > 0 ? 0 : tries + 1;
        }

        /// <summary>The verdict of a dressing: nothing worn is missing, the skeletons match, and what is drawn is within bounds.</summary>
        public static bool DressedRight(bool missing, int bones, int fewestBones, int renderers, int triangles)
        {
            return !missing && bones >= fewestBones && renderers <= MostRenderers && triangles <= MostTriangles;
        }

        private static int IndexOf(int[] list, int count, int number)
        {
            for (int i = 0; i < count; i++)
            {
                if (list[i] == number)
                {
                    return i;
                }
            }
            return -1;
        }

        private static bool Given(int[] into, int count, int one)
        {
            return IndexOf(into, count, one) >= 0;
        }
    }
}

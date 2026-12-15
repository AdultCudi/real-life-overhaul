using System;
using System.Collections.Generic;
using RealLifeOverhaul.Family;
using RealLifeOverhaul.Leisure;
using UnityEngine;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// Days out with the children (Family/Outings) with Leisure and the game's golf course: where golf, fishing and a landmark are done (FamilyBridges.Outings,
        /// from Leisure's landmarks), and Leisure's own endings, a line cast, a selfie at a landmark, a show watched, told to the armed day out. The two subscriptions
        /// are made once at Connect with delegates kept in fields, and taken off at Disconnect. Each fires when Leisure ends something, never per frame.
        /// </summary>
        public static class FamilyOutingLinks
        {
            private static Action<LeisureKind, int, bool> _finished;
            private static Action<string, int, float> _watched;

            internal static void Connect()
            {
                FamilyBridges.Outings = new LeisureForOutings();
                if (_finished == null)
                {
                    _finished = Finished;
                    _watched = Watched;
                    Activities.Finished += _finished;
                    Activities.Watched += _watched;
                }
            }

            internal static void Disconnect()
            {
                if (_finished != null)
                {
                    Activities.Finished -= _finished;
                    Activities.Watched -= _watched;
                    _finished = null;
                    _watched = null;
                }
                FamilyBridges.Outings = null;
            }

            private static void Finished(LeisureKind kind, int score, bool played)
            {
                try
                {
                    if (kind == LeisureKind.Fishing)
                    {
                        FamilyApi.OutingDone(OutingRules.Fish, score, played);
                    }
                    else if (kind == LeisureKind.Sightseeing)
                    {
                        FamilyApi.OutingDone(OutingRules.Sights, score, played);
                    }
                }
                catch (Exception e)
                {
                    Fault("FamilyOutingLinks.Finished", e);
                }
            }

            private static void Watched(string business, int stars, float minutes)
            {
                try
                {
                    if (minutes >= OutingRules.FilmMinutes)
                    {
                        FamilyApi.OutingDone(OutingRules.Film, stars, true);
                    }
                }
                catch (Exception e)
                {
                    Fault("FamilyOutingLinks.Watched", e);
                }
            }

            private sealed class LeisureForOutings : IOutingsBridge
            {
                // Landmarks that are no day out: the course is golf's own, the hospital and the pier are not a place to take a child to.
                private static readonly string[] NotSights = { "golf_course", "hospital", "casino_pier" };

                public int GolfFee => LeisureVenues.GolfFee;

                public bool Allowed(string kind)
                {
                    if (!Settings.Leisure)
                    {
                        return false;
                    }
                    switch (kind)
                    {
                        case OutingRules.Fish: return Settings.LeisureFishing;
                        case OutingRules.Sights: return Settings.LeisureSights;
                        case OutingRules.Film: return Settings.LeisureCinema;
                        default: return kind == OutingRules.Golf;
                    }
                }

                public bool Place(string kind, Vector3 from, int skip, out Vector3 at, out string nameKey)
                {
                    at = default;
                    nameKey = null;
                    try
                    {
                        LeisureVenues.EnsureLandmarks();   // the stations and the hospital too, so the pick is the same whether or not a street has been walked yet
                        List<Landmark> all = LeisureVenues.Landmarks;
                        if (all.Count == 0)
                        {
                            return false;
                        }
                        Landmark pick = null;
                        if (kind == OutingRules.Golf)
                        {
                            pick = Find(all, "golf_course");
                        }
                        else if (kind == OutingRules.Fish)
                        {
                            float best = float.MaxValue;
                            for (int i = 0; i < all.Count; i++)
                            {
                                float away = Flat(all[i].Position, from);
                                if (all[i].Waterside && away < best)
                                {
                                    best = away;
                                    pick = all[i];
                                }
                            }
                        }
                        else if (kind == OutingRules.Sights)
                        {
                            var ids = new string[all.Count];
                            var away = new float[all.Count];
                            for (int i = 0; i < all.Count; i++)
                            {
                                // A landmark the player has seen offers no selfie, so it is no day out: it is left out here.
                                ids[i] = LeisureState.HasSeen(all[i].Id) ? null : all[i].Id;
                                away[i] = Mathf.Sqrt(Flat(all[i].Position, from));
                            }
                            int index = OutingRules.PickLandmark(ids, away, NotSights, skip);
                            pick = index >= 0 ? all[index] : null;
                        }
                        if (pick == null)
                        {
                            return false;
                        }
                        at = pick.Position;
                        nameKey = pick.NameKey;
                        return true;
                    }
                    catch (Exception e)
                    {
                        Fault("FamilyOutingLinks.Place", e);
                        return false;
                    }
                }

                private static Landmark Find(List<Landmark> all, string id)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (all[i].Id == id)
                        {
                            return all[i];
                        }
                    }
                    return null;
                }

                private static float Flat(Vector3 a, Vector3 b)
                {
                    float x = a.x - b.x, z = a.z - b.z;
                    return x * x + z * z;
                }
            }
        }
    }
}

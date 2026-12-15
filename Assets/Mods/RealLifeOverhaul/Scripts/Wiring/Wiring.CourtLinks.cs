using System;
using System.Collections.Generic;
using RealLifeOverhaul.Amenities;
using RealLifeOverhaul.Leisure;
using RealLifeOverhaul.Schools;
using UnityEngine;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// Shoot hoops (Leisure/LeisureBridges) with the courts of the city:
        ///
        ///   HoopsNear   the hoops standing now within so many metres of a point: those of the courts on Uptown's empty land (Amenities'
        ///               AmenityDirector.StandingHoops, the pieces standing, so one given way with its land is not offered) and those of Birchwood
        ///               School's court (Schools' SchoolsDirector.StandingHoops), each as its rim's middle and the flat way it faces
        ///   CourtBusy   whether a school's fixture is being played on the court the point is on (Schools' SchoolsDirector.FixtureAtCourt, which answers
        ///               for Birchwood School's court and is false everywhere else and with school sport off): EconomyCheck's --hoops fails when it is
        ///               not joined, so the Guide's "stays off while a school match is on" cannot be left untrue
        ///
        /// Asked once a second while the player stands still out of doors, and on a press, never per frame; a fault is said once (<see cref="Fault"/>)
        /// and nothing is offered.
        /// </summary>
        public static class CourtLinks
        {
            private static readonly List<Vector3> Rims = new List<Vector3>(16);
            private static readonly List<Vector3> Faces = new List<Vector3>(16);

            internal static void Connect()
            {
                LeisureBridges.HoopsNear = HoopsNear;
                LeisureBridges.CourtBusy = SchoolsDirector.FixtureAtCourt;
            }

            internal static void Disconnect()
            {
                LeisureBridges.Reset();
                Rims.Clear();
                Faces.Clear();
            }

            private static int HoopsNear(Vector3 at, float within, List<CourtHoop> into)
            {
                try
                {
                    Rims.Clear();
                    Faces.Clear();
                    AmenityDirector.StandingHoops(Rims, Faces);
                    SchoolsDirector.StandingHoops(Rims, Faces);
                    float reach = within * within;
                    for (int i = 0; i < Rims.Count && i < Faces.Count; i++)
                    {
                        float dx = Rims[i].x - at.x, dz = Rims[i].z - at.z;
                        if (dx * dx + dz * dz <= reach)
                        {
                            into.Add(new CourtHoop { Rim = Rims[i], Facing = Faces[i] });
                        }
                    }
                    return into.Count;
                }
                catch (Exception e)
                {
                    Fault("CourtLinks.HoopsNear", e);
                    into.Clear();
                    return 0;
                }
            }
        }
    }
}

using System;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Fame;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Universities;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The universities (Universities/UniversityBridges) with the rest of the mod:
        ///
        ///   Students          the city's living students: the pool the universities share (Population)
        ///   TeachingPoints,   the player's Teaching and the degree they hold (Careers' study file); lecturing teaches Teaching, twice as fast as work does
        ///   Taught, Degree
        ///   Standing, Press   the district, customers, staff and integrity parts of Standing and the papers' notice (Fame), each by its own cause
        ///   Kinds             the three desk session kinds (founding it, the term board, graduation day) put into the sessions' registry while the universities run
        ///   UniversityTab     the Campus app's Universities tab (CareersBridges.UniversityTab), written by the universities' page
        ///   Chartered         an academy that holds a charter books the university's fees, never the academy's own (CareersBridges.Chartered)
        ///
        /// Asked on a day's pass, a page or a click, never per frame; a fault is said once (<see cref="Fault"/>) and the bridge's default answered.
        /// </summary>
        public static class UniversityLinks
        {
            internal static void Connect()
            {
                UniversityBridges.Students = Students;
                UniversityBridges.TeachingPoints = TeachingPoints;
                UniversityBridges.Taught = Taught;
                UniversityBridges.Degree = Degree;
                UniversityBridges.Standing = Standing;
                UniversityBridges.Press = Press;
                UniversityBridges.Kinds = Hold;
                CareersBridges.UniversityTab = UniversityPage.Write;
                CareersBridges.Chartered = UniversityDirector.Chartered;
            }

            internal static void Disconnect()
            {
                Hold(false);
                UniversityBridges.Reset();
                CareersBridges.UniversityTab = null;
                CareersBridges.Chartered = null;
            }

            private static int Students()
            {
                try
                {
                    return Population.CityPopulation.Students;
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Students", e);
                    return 0;
                }
            }

            private static StudyFile Study => CareersDirector.Instance != null ? CareersDirector.Instance.Study : null;

            private static int TeachingPoints()
            {
                StudyFile f = Study;
                return f != null ? StudyRules.Points(f, Skills.Teaching) : 0;
            }

            private static bool Degree()
            {
                StudyFile f = Study;
                return f != null && StudyRules.School(f) >= Tech.TalentCatalogue.Bachelor;
            }

            private static void Taught(int minutes)
            {
                try
                {
                    StudyFile f = Study;
                    int day = SaveGameManager.Current != null ? SaveGameManager.Current.Day : 0;
                    if (f != null && minutes > 0)
                    {
                        StudyRules.Learn(f, Skills.Teaching, StudyRules.WorkGain(f, Skills.Teaching, minutes, 2000), day);
                        StudyRules.Use(f, Skills.Teaching, day);
                    }
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Taught", e);
                }
            }

            // A part of Standing moved by a university's results: a fall in integrity is a scandal, the rest a university's own cause.
            private static void Standing(UniPart part, int points, string district)
            {
                try
                {
                    FameDirector fame = FameDirector.Instance;
                    if (fame == null || points == 0)
                    {
                        return;
                    }
                    switch (part)
                    {
                        case UniPart.Neighbourhood: fame.Moved(FamePart.Neighbourhood, FameCause.University, points, district); break;
                        case UniPart.Customers: fame.Moved(FamePart.Customers, FameCause.University, points); break;
                        case UniPart.Workers: fame.Moved(FamePart.Workers, FameCause.University, points); break;
                        default: fame.Moved(FamePart.Integrity, points < 0 ? FameCause.Scandal : FameCause.University, points); break;
                    }
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Standing", e);
                }
            }

            private static void Press(int tenths)
            {
                try
                {
                    FameDirector.Instance?.Publicised(tenths, FameCause.University);
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Press", e);
                }
            }

            // The three kinds of session listed while the universities run, taken out when they stop: no desk offers a charter nobody can give.
            private static void Hold(bool on)
            {
                try
                {
                    if (on)
                    {
                        SessionRegistry.Add(UniversityKinds.Charter(UniversityDirector.CharterBlocked, UniversityDirector.CharterApply, UniversityDirector.CharterPick));
                        SessionRegistry.Add(UniversityKinds.Term(UniversityDirector.TermBlocked, UniversityDirector.TermApply, UniversityDirector.TermPick));
                        SessionRegistry.Add(UniversityKinds.Graduation(UniversityDirector.GraduationBlocked, UniversityDirector.GraduationApply, UniversityDirector.GraduationPick));
                    }
                    else
                    {
                        SessionRegistry.Remove(UniversityRules.SessionCharter);
                        SessionRegistry.Remove(UniversityRules.SessionTerm);
                        SessionRegistry.Remove(UniversityRules.SessionGraduation);
                    }
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Hold", e);
                }
            }
        }
    }
}

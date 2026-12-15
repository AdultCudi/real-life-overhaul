using System;
using System.Collections.Generic;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Fame;
using RealLifeOverhaul.Schools;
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
        ///   Council           the council's money for universities: Civic's grants lever, as the schools read it; it moves Hudson City University's staff and grants
        ///   Feeder            the pupils of the schools the player owns (the schools'): they lift the intake of the player's universities
        ///   Standing, Press   the district, customers, staff and integrity parts of Standing and the papers' notice (Fame), each by its own cause
        ///   Kinds             the three desk session kinds (founding it, the term board, graduation day) put into the sessions' registry while the universities run
        ///   UniversityTab     the Campus app's Universities tab (CareersBridges.UniversityTab), written by the universities' page
        ///   Chartered         an academy that holds a charter books the university's fees, never the academy's own (CareersBridges.Chartered)
        ///   News.Extra        the morning's City Ledger: the league table on results day, a charter, an audit, a withdrawal; the schools' pieces are chained first
        ///
        /// Asked on a day's pass, a page or a click, never per frame; a fault is said once (<see cref="Fault"/>) and the bridge's default answered.
        /// </summary>
        public static class UniversityLinks
        {
            private static Action<int, List<NewsItem>> _paperBefore;
            private static readonly List<UniStory> Stories = new List<UniStory>(6);

            internal static void Connect()
            {
                UniversityBridges.Students = Students;
                UniversityBridges.TeachingPoints = TeachingPoints;
                UniversityBridges.Taught = Taught;
                UniversityBridges.Degree = Degree;
                UniversityBridges.Standing = Standing;
                UniversityBridges.Press = Press;
                UniversityBridges.Kinds = Hold;
                UniversityBridges.Council = () => CivicPolicy.Position(Lever.Grants);   // neutral while civic life is off
                UniversityBridges.Feeder = Feeder;
                CareersBridges.UniversityTab = UniversityPage.Write;
                CareersBridges.Chartered = UniversityDirector.Chartered;
                _paperBefore = News.Extra;
                News.Extra = Paper;
            }

            internal static void Disconnect()
            {
                Hold(false);
                UniversityBridges.Reset();
                CareersBridges.UniversityTab = null;
                CareersBridges.Chartered = null;
                News.Extra = _paperBefore;
                _paperBefore = null;
            }

            // The pupils of every school the player owns: the schools' own count, none when the player owns none or the schools are off.
            private static int Feeder()
            {
                try
                {
                    SchoolState schools = SchoolsDirector.Running ? SchoolsDirector.State : null;
                    int pupils = 0;
                    for (int i = 0; schools != null && i < schools.Files.Length; i++)
                    {
                        SchoolFile f = schools.Files[i];
                        pupils += f != null && f.Owner == SchoolOwner.Player ? Math.Max(0, f.Pupils) : 0;
                    }
                    return pupils;
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Feeder", e);
                    return 0;
                }
            }

            // The universities' news in the morning's City Ledger: a lead goes to the front page (so the Ledger's account on Flare posts it first), the rest after the others' pieces.
            private static void Paper(int day, List<NewsItem> into)
            {
                try
                {
                    _paperBefore?.Invoke(day, into);
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Paper (the pieces before)", e);
                }
                try
                {
                    UniversityDirector.Stories(day, Stories);
                    bool led = false;
                    for (int i = 0; i < Stories.Count; i++)
                    {
                        var item = new NewsItem { Key = Stories[i].Key, Data = Stories[i].Data };
                        if (Stories[i].Lead && !led && into.Count > 0)
                        {
                            into.Insert(1, item);   // after the masthead
                            led = true;
                        }
                        else
                        {
                            into.Add(item);
                        }
                    }
                    Stories.Clear();
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Paper", e);
                }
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
                try
                {
                    StudyFile f = Study;
                    return f != null ? StudyRules.Points(f, Skills.Teaching) : 0;
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.TeachingPoints", e);
                    return 0;
                }
            }

            private static bool Degree()
            {
                try
                {
                    StudyFile f = Study;
                    return f != null && StudyRules.School(f) >= Tech.TalentCatalogue.Bachelor;
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Degree", e);
                    return false;
                }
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

            // A part of Standing moved by a university's results: a fall in integrity is a scandal, the rest a university's own cause. Answers what Standing took.
            private static int Standing(UniPart part, int points, string district)
            {
                try
                {
                    FameDirector fame = FameDirector.Instance;
                    if (fame == null || points == 0)
                    {
                        return 0;
                    }
                    switch (part)
                    {
                        case UniPart.Neighbourhood: return fame.Moved(FamePart.Neighbourhood, FameCause.University, points, district);
                        case UniPart.Customers: return fame.Moved(FamePart.Customers, FameCause.University, points);
                        case UniPart.Workers: return fame.Moved(FamePart.Workers, FameCause.University, points);
                        default: return fame.Moved(FamePart.Integrity, points < 0 ? FameCause.Scandal : FameCause.University, points);
                    }
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Standing", e);
                    return 0;
                }
            }

            // What the papers made of it, in tenths: answers the tenths the press's figure took.
            private static int Press(int tenths)
            {
                try
                {
                    FameDirector fame = FameDirector.Instance;
                    return fame != null ? fame.Publicised(tenths, FameCause.University) : 0;
                }
                catch (Exception e)
                {
                    Fault("UniversityLinks.Press", e);
                    return 0;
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

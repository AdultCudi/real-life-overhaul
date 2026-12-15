using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Careers
{
    /// <summary>
    /// The Campus app's Universities tab: the player's academies and the university each can be chartered into, written by the universities' own page
    /// (Scripts/Universities) through <see cref="CareersBridges.UniversityTab"/>, so the app holds no rule of theirs.
    /// </summary>
    public sealed partial class CampusApp
    {
        public const int TabUniversities = 6;

        private TableSpec WriteUniversities(InfoBox box)
        {
            UniversityTabWriter writer = CareersBridges.UniversityTab;
            TableSpec table = writer != null ? writer(box, Row, _picked, Do) : null;
            if (table != null)
            {
                return table;
            }
            _picked = null;
            box.Title(CareersText.T("reallife_university_box_title"));
            box.Note(CareersText.T("reallife_university_why_off"));
            return CampusColumns.Off;
        }
    }
}

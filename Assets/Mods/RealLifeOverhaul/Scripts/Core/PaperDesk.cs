using System;
using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>
    /// One line of the Exchange House's desk as a feature words it: a name, the smaller line under it, the figure at its right, and
    /// the button. A greyed line carries its reason in words. Plain data; game-free.
    /// </summary>
    public sealed class PaperOffer
    {
        /// <summary>The feature's own number for it on its page (0 to 4095); the desk packs it with the provider and the page.</summary>
        public int Id;

        /// <summary>The page this line opens instead of signing (1 to 255), or 0 for a line that signs when pressed.</summary>
        public int Opens;

        public string Name = string.Empty;
        public string Detail = string.Empty;

        /// <summary>The sum or date at the line's right ("$150,000"); empty for none.</summary>
        public string Figure = string.Empty;

        /// <summary>Why the button is greyed, in words; empty while it can be pressed.</summary>
        public string Why = string.Empty;

        /// <summary>The locale key of the button's words.</summary>
        public string ButtonKey = "reallife_xh_button_sign";

        public bool Enabled = true;

        /// <summary>A line to read, with no button (a stage that is waiting on its day).</summary>
        public bool Note;
    }

    /// <summary>
    /// A feature's papers at the Exchange House: it fills a page of lines and signs one when the player presses it. The
    /// feature keeps every rule and every refusal (<see cref="Fill"/> greys what its own director would refuse, with that
    /// director's own words); the desk knows no rule. Game-free.
    /// </summary>
    public sealed class PaperProvider
    {
        /// <summary>A short name for the log and the checks ("bank", "company", "firms").</summary>
        public string Kind = string.Empty;

        /// <summary>The locale key of the heading over the provider's lines on the desk's first page.</summary>
        public string HeadingKey = string.Empty;

        /// <summary>The locale key of the line under the heading when the provider has nothing to offer now.</summary>
        public string NothingKey = string.Empty;

        /// <summary>True for papers that are only read (the register): the desk puts them under the lines that can be signed, after its "nothing to sign" note.</summary>
        public bool ReadOnly;

        /// <summary>Fills a page (0 is the first) with its lines; false when the page does not exist now. Called when the desk opens and after each signature.</summary>
        public Func<int, List<PaperOffer>, bool> Fill;

        /// <summary>
        /// Signs a line (its page and <see cref="PaperOffer.Id"/>): asks the questions the feature asks, does what its director does and, when it is
        /// over (done, refused or put off), calls <paramref name="again"/> so the desk shows the new state. A line that cannot be signed any more
        /// is told in a notice and answered with <paramref name="again"/> all the same.
        /// </summary>
        public Action<int, int, Action> Sign;
    }

    /// <summary>
    /// The one door the features read to know that papers are signed at the Exchange House: no feature names the Exchange folder.
    /// While <see cref="AtDesk"/> is true a button that would sign a paper in its app says where to go instead
    /// (<see cref="Go"/> sets the game's destination); while false every app is exactly as without the Exchange House. Set by
    /// Wiring/Wiring.ExchangeLinks when the house is connected, and put back when it is not. Costs nothing: three fields.
    /// </summary>
    public static class PaperDesk
    {
        /// <summary>The key of the button that sends the player to the house, in place of the one that would sign the paper in its app.</summary>
        public const string GoKey = "reallife_xh_go";

        /// <summary>The key of that button on the prospectus's page: the draft chosen there is kept as it changes, and the player is sent to the house to file it.</summary>
        public const string DraftKey = "reallife_xh_draft_save";

        /// <summary>True while a desk can be visited (the option is on, the building is found and has a door front, nothing holds it away).</summary>
        public static Func<bool> Open;

        /// <summary>Sets the game's destination at the Exchange House; false with no building.</summary>
        public static Func<bool> Go;

        /// <summary>The house's address as the game writes it, for the line that says where; empty with no building.</summary>
        public static Func<string> Where;

        /// <summary>
        /// Told by the market when a company comes to the market (its day and its stock's number): the house stands a crowd at its door that day.
        /// Set by Wiring/Wiring.ExchangeLinks; the market calls it with no thought of who listens.
        /// </summary>
        public static Action<int, int> Listed;

        /// <summary>
        /// The companies the market's own record says came to the market on a day (the stocks listed that day), or -1 while the market is not running: asked once after a load, so a save loaded
        /// in the middle of a listing day still has its crowd. Set by Wiring/Wiring.ExchangeLinks.
        /// </summary>
        public static Func<int, int> ListedOn;

        /// <summary>True while people stand outside the house's door now (a listing day's crowd, made); the register's line for a listing of today says so only then.</summary>
        public static Func<bool> Crowd;

        /// <summary>The providers whose papers are signed there, in the order of the desk's page.</summary>
        public static readonly List<PaperProvider> Providers = new List<PaperProvider>(4);

        /// <summary>True while a crowd stands at the house's door; false with no house wired.</summary>
        public static bool CrowdNow
        {
            get
            {
                Func<bool> crowd = Crowd;
                return crowd != null && crowd();
            }
        }

        public static bool AtDesk
        {
            get
            {
                Func<bool> open = Open;
                return open != null && open();
            }
        }

        /// <summary>Takes every bridge back, as when the mod is disconnected.</summary>
        public static void Reset()
        {
            Open = null;
            Go = null;
            Where = null;
            Listed = null;
            ListedOn = null;
            Crowd = null;
            Providers.Clear();
        }
    }
}

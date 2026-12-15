using System;

namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// The prospectus the player is writing, kept by the market's director so every place that shows it reads the same one: the old Stocks
    /// page, the RLO interface's sheet and the Exchange House's desk. The share of the company offered, the least price taken (0 the range's
    /// bottom, 1 its middle, 2 any price) and the name as typed (empty: the company's own). Session state, never saved: a load starts from the
    /// defaults. Game-free; nothing per frame.
    /// </summary>
    public sealed class ListingDraft
    {
        public const int WalkChoices = 3;

        /// <summary>Basis points of the company offered, one of <see cref="ListingCatalogue.FloatSteps"/>.</summary>
        public int FloatBp { get; private set; } = ListingCatalogue.FloatDefault;

        /// <summary>The least price taken: 0 the range's bottom, 1 its middle, 2 any price.</summary>
        public int Walk { get; private set; }

        /// <summary>The name as typed for the prospectus; empty for the company's own.</summary>
        public string Name { get; private set; } = string.Empty;

        /// <summary>The offer's place among the steps.</summary>
        public int FloatAt
        {
            get
            {
                int at = Array.IndexOf(ListingCatalogue.FloatSteps, FloatBp);
                return at < 0 ? 0 : at;
            }
        }

        /// <summary>The offer share by its place in the steps (clamped to them).</summary>
        public void SetFloatAt(int at)
        {
            FloatBp = ListingCatalogue.FloatSteps[Math.Max(0, Math.Min(ListingCatalogue.FloatSteps.Length - 1, at))];
        }

        /// <summary>The offer share by its basis points; the nearest step.</summary>
        public void SetFloat(int bp)
        {
            FloatBp = ListingBook.FloatStep(bp);
        }

        public void SetWalk(int walk)
        {
            Walk = Math.Max(0, Math.Min(WalkChoices - 1, walk));
        }

        public void SetName(string name)
        {
            Name = name ?? string.Empty;
        }

        /// <summary>What the book's least price is called for the prospectus (<see cref="ListingBook.Prospectus"/>'s walk).</summary>
        public int WalkValue => Walk == 0 ? ListingBook.WalkLow : Walk == 1 ? ListingBook.WalkMiddle : ListingBook.WalkAny;

        /// <summary>The name the prospectus carries: the typed one, else the company's.</summary>
        public string NameOr(string company) => string.IsNullOrEmpty(Name) ? company : Name;

        /// <summary>The draft as a new one: the defaults stand.</summary>
        public void Reset()
        {
            FloatBp = ListingCatalogue.FloatDefault;
            Walk = 0;
            Name = string.Empty;
        }
    }
}

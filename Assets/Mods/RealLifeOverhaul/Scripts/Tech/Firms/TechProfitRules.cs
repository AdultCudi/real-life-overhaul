using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the tech companies' takings are worth against the rules' figure, set by two options (the AI labs', every other tech company's): 50 to 400 per cent, 100 as the rules give it.
    /// Applied where the money is first made (a product's month, a licence deal, a game's sales, a contract's value, a deployment's value, what an outside client pays a support company, a
    /// startup's takings), so every page, forecast and valuation that reads those sums shows the figure that is true, and a rival's startup earns by the same factor as the player's firm. A
    /// studio's game is scaled in what its buyers paid, so its net is never above its gross; a data centre in the rent of its racks and the compute its cloud sells to the city. What the
    /// player's own businesses pay each other is a transfer, and left: the firms their own cloud and their own support company, and any business of the player's the firm that does its work
    /// or puts a product to work for it. A price a page or the Guide names for one customer is at the option too, so customers times the price is the month the firm is paid.
    /// A startup's revenue is kept as the rules grow it: what it takes in (its cash, its runway, the dividend a holding is paid, the revenue a page names) is that figure at the option
    /// (VentureRules.Takes), while what a stake costs or fetches is still worked out from the rules' own revenue, so the options do not move the price of companies. A deal keeps the
    /// value it was agreed at. The game-free rules read the two figures here; the director sets them from the options. Whole numbers only: at 100 per cent nothing is multiplied, so the
    /// default is exactly the figures without the option.
    /// </summary>
    public static class TechProfitRules
    {
        public const int Least = 50, Most = 400, Normal = 100;

        private static int _ai = Normal, _other = Normal;

        /// <summary>The per cent AI labs' takings stand at.</summary>
        public static int Ai => _ai;

        /// <summary>The per cent every other tech company's takings stand at.</summary>
        public static int Other => _other;

        /// <summary>Whether either figure is not the rules' own.</summary>
        public static bool Changed => _ai != Normal || _other != Normal;

        /// <summary>Sets the two figures (each held to 50 to 400).</summary>
        public static void Set(int ai, int other)
        {
            _ai = Math.Max(Least, Math.Min(Most, ai));
            _other = Math.Max(Least, Math.Min(Most, other));
        }

        /// <summary>The per cent a kind of product's takings stand at: a model (an AI lab's product) the AI labs' figure, any other kind the other companies'.</summary>
        public static int For(ProductKind kind) => kind == ProductKind.Model ? _ai : _other;

        /// <summary>The per cent a venture's startups stand at: AI startups the AI labs' figure, the rest the other companies'.</summary>
        public static int For(Venture sector) => sector == Venture.Ai ? _ai : _other;

        /// <summary>Cents scaled by a per cent, rounded down, never below 0 for a sum that is not.</summary>
        public static long Scale(long cents, int percent) => percent == Normal || cents <= 0 ? cents : cents * percent / 100;

        /// <summary>A product's takings (cents) at its kind's figure.</summary>
        public static long Of(ProductKind kind, long cents) => Scale(cents, For(kind));

        /// <summary>The takings of any tech company that is not an AI lab (contracts, games, deployments of a firm's own kind), cents.</summary>
        public static long OfOther(long cents) => Scale(cents, _other);

        /// <summary>A startup's monthly takings, cents, at its venture's figure.</summary>
        public static long Of(Venture sector, long cents) => Scale(cents, For(sector));
    }
}

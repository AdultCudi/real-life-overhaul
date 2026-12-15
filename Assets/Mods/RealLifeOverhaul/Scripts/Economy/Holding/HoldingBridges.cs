using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>One thing the group may buy, merge or do, listed on the Deals tab by the feature that owns it (<see cref="HoldingBridges.Targets"/>).</summary>
    public sealed class HoldingTarget
    {
        public int Kind;                // the draft kind it makes: a value from <see cref="HoldingCatalogue.ExtraKind"/> up, or one of <see cref="DraftKind"/>
        public string Key = string.Empty;       // what it is, for the owner to find again
        public string Name = string.Empty;
        public string Detail = string.Empty;    // one line: what it is
        public long Price;              // whole money at today's prices
        public string Where = string.Empty;     // the place to show on the map or to walk to, or empty
        public bool Blocked;            // it cannot be drafted now
        public string Why = string.Empty;
    }

    /// <summary>What the group asks of the rest of the mod, filled in by Wiring/HoldingLinks; each has a default, so the group works alone.</summary>
    public static class HoldingBridges
    {
        /// <summary>The staff of a business (by place) feel their mood move by points; returns how many were moved. Default: nobody.</summary>
        public static Func<string, int, int> Mood;

        /// <summary>True while the investors' board of one of the player's tech firms has a question open. Default: never.</summary>
        public static Func<bool> Question;

        /// <summary>True while a tax return of the player's is waiting late. Default: never.</summary>
        public static Func<bool> TaxLate;

        /// <summary>
        /// A feature outside the group adds the deals it offers: it appends <see cref="HoldingTarget"/> rows (made new, never kept). Several features may chain onto it; each calls
        /// the one before. Called when the Deals page is written, never a frame. Default: none.
        /// </summary>
        public static Action<List<HoldingTarget>> Targets;

        /// <summary>
        /// Drafts a deal a feature listed on the Deals page (a row of <see cref="Targets"/>): the feature makes the paper through <see cref="HoldingDirector.PutDraft"/> and returns true.
        /// Default: nothing is drafted.
        /// </summary>
        public static Func<HoldingTarget, bool> Draft;

        /// <summary>
        /// Signs a draft of a kind the group itself does not sign (a value from <see cref="HoldingCatalogue.ExtraKind"/> up, or the deals of the later stages), with a town hall held or not:
        /// returns the notice's key and its name and value pairs, or null to say it cannot be signed now. Called at the desk, after the group has checked its own rules (the seat, the
        /// strain, the cash). Default: null, so such a draft is refused.
        /// </summary>
        public static Func<HoldingDraft, bool, HoldingSigned> Sign;

        /// <summary>
        /// The price of a draft of such a kind now, whole money at today's prices, or -1 when what it is about is gone: the group compares it with the quote. Default: the quote stands.
        /// </summary>
        public static Func<HoldingDraft, long> Requote;

        /// <summary>
        /// True while one of the player's tech firms at a place has outside investors (a cap table with a venture firm or the public on it): such a firm is not merged.
        /// Default: never.
        /// </summary>
        public static Func<string, bool> Investors;

        /// <summary>True while a business at a place is one of the player's tech firms. Default: never.</summary>
        public static Func<string, bool> IsTech;

        /// <summary>True while the player's own cloud is open and sells to their firms: the hosting synergy has something to cheapen. Default: never.</summary>
        public static Func<bool> CloudUp;

        /// <summary>The group's desk sessions put into the sessions' registry (true) or taken out (false) as the group starts and stops. Default: nothing.</summary>
        public static Action<bool> Sessions;

        /// <summary>
        /// The business at a place has been let go by the player or by the group (sold, closed, moved over): a feature that holds records of it may drop them. Default: nothing.
        /// </summary>
        public static Action<string> Left;

        public static void Reset()
        {
            Mood = null;
            Question = null;
            TaxLate = null;
            Targets = null;
            Draft = null;
            Sign = null;
            Requote = null;
            Sessions = null;
            Left = null;
            Investors = null;
            IsTech = null;
            CloudUp = null;
        }
    }

    /// <summary>What signing a draft did: the notice that tells it, and the money it cost (whole money), for the log.</summary>
    public sealed class HoldingSigned
    {
        public string Key = string.Empty;
        public string[] Pairs = new string[0];
        public long Cost;
    }
}

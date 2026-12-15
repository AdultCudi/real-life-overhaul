using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What products at work for clients read from or do to the game: the player's own businesses as clients (their place, name, trade and yesterday's
    /// takings), a loss booked at one of them, and whether
    /// a rewritten promotion figure can reach it. The one place of this part that touches the game's types. COST: nothing per frame; one pass over the player's businesses on the game day.
    /// </summary>
    internal static class DeployGame
    {
        /// <summary>The bank statement line of money an own client loses to an incident the product did not stop (BizLines holds it as a running cost; its _label is the statement's row).</summary>
        public const string LossKey = "reallife_transaction_tech_deploy_loss";

        private static readonly List<KeyValuePair<string, string>> Found = new List<KeyValuePair<string, string>>(24);
        private static readonly List<string> Types = new List<string>(24);

        /// <summary>
        /// The player's own businesses a deal may be with, into <paramref name="into"/>: a business of the game that takes customers (its promotion figure can be written), not a tech firm's
        /// own line of work, of a trade a brief is written for, with what it took yesterday over a year. False when they could not be read (the deals are then left as they are).
        /// </summary>
        public static bool Own(List<DeployOwn> into)
        {
            into.Clear();
            try
            {
                FirmsGame.Clients(Found, Types);
                for (int i = 0; i < Found.Count && i < Types.Count; i++)
                {
                    BuildingRegistration reg = TalentGame.Find(Found[i].Key);
                    ClientTrade trade = ClientCatalogue.TradeOf(Types[i]);
                    if (reg == null || trade == ClientTrade.None || !OwnOk(reg))
                    {
                        continue;
                    }
                    into.Add(new DeployOwn { Place = Found[i].Key, Name = Found[i].Value, Trade = trade, Year = YearOf(reg) });
                }
                return true;
            }
            catch (Exception)
            {
                into.Clear();
                return false;
            }
        }

        /// <summary>
        /// True for a business of the player's that the game's promotion figure can reach: one of the game's own, rented, named, and of a type that generates
        /// revenue. Never another player's.
        /// </summary>
        public static bool OwnOk(BuildingRegistration reg) => reg != null && GoingPublic.Mine(reg) && BusinessGame.IsBusiness(reg);

        /// <summary>True when the place is still one of the player's businesses that can be a client: it stands, is theirs, and takes customers.</summary>
        public static bool Stands(string place)
        {
            try
            {
                List<BuildingRegistration> all = SaveGameManager.Current != null ? SaveGameManager.Current.BuildingRegistrations : null;
                return all == null || all.Count == 0 || OwnOk(TalentGame.Find(place));   // a save with no buildings read yet says nothing: no deal is ended for it
            }
            catch (Exception)
            {
                return true;   // not asked: a deal is never ended for a fault of ours
            }
        }

        /// <summary>What a business took yesterday over a money year, cents at the start's prices (zero with no statement yet).</summary>
        public static long YearOf(BuildingRegistration reg)
        {
            try
            {
                float sold = reg != null ? Economy.Books.SalesYesterday(reg.Address) : 0f;
                return sold > 0f ? (long)Math.Round(sold * 100f) * DeployCatalogue.YearDays * 1000 / Math.Max(1, Prices.Level) : 0L;
            }
            catch (Exception)
            {
                return 0L;
            }
        }

        /// <summary>
        /// Books money an own client lost to an incident its product did not stop, whole cents at today's prices, as a running cost at the business (the cost is deductible, as the firm's own are).
        /// False when the business is gone.
        /// </summary>
        public static bool Loss(string place, long cents, string through)
        {
            BuildingRegistration reg = cents > 0 ? TalentGame.Find(place) : null;
            if (reg == null)
            {
                return false;
            }
            FirmsGame.Cost(cents, LossKey, reg, through, null);
            return true;
        }
    }
}

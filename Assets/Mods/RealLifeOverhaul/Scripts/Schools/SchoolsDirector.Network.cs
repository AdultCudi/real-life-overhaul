using System;
using UI.Notification;

namespace RealLifeOverhaul.Schools
{
    /// <summary>
    /// The director's part for the player's network of schools: buying any school that is for sale and selling any they run (each
    /// after the game's own question box), a trust's offer, and the names the player gives their schools and their network. The
    /// rules are SchoolRules'; each method answers a locale key of why not, or null. A name is the player's own label: it is kept in
    /// the line, goes with the school out of their hands, and nothing of it is ever sent (the trusts' names are the catalogue's, so
    /// the NPC side has none). On a press or a day's pass, never a frame.
    /// </summary>
    public sealed partial class SchoolsDirector
    {
        /// <summary>The schools the player runs, in figures.</summary>
        public static SchoolRules.NetworkFigures Network() => SchoolRules.Figures(_state, SchoolOwner.Player);

        /// <summary>A sum at the start's prices as today's money, a loss as a negative sum.</summary>
        public static long SignedMoney(long startPrices) => Signed(startPrices);

        // ---------------------------------------------------------------- buying and selling

        /// <summary>
        /// The game's question before a school is bought: its price and what becomes of it; <paramref name="yes"/> runs on the confirm. Why not, or null when
        /// the question is up (nothing is paid until the confirm).
        /// </summary>
        public static string AskBuy(int id, Action yes)
        {
            string why = BuyWhy(id, out SchoolFile f);
            if (why != null || f == null)
            {
                return why;
            }
            string school = SchoolsGame.Name(id), price = SchoolsText.Money(SchoolsGame.Today(SchoolRules.Asking(f)));
            if (CouncilSale(f))
            {
                SchoolsGame.Confirm(SchoolsText.ConfirmBuyTitle, new { school }, SchoolsText.ConfirmBuyCouncilBody,
                    new { price, fee = SchoolsText.Money(SchoolsGame.Today(SchoolRules.ConvertFee)) }, yes, false);
            }
            else
            {
                SchoolsGame.Confirm(SchoolsText.ConfirmBuyTitle, new { school }, SchoolsText.ConfirmBuyBody, new { price, seller = SchoolsText.Owner(f.Owner) }, yes, false);
            }
            return null;
        }

        /// <summary>The game's question before a school is sold to the richest trust that can take it.</summary>
        public static string AskSell(int id, Action yes)
        {
            string why = SellWhy(id, out int buyer);
            if (why != null)
            {
                return why;
            }
            string school = SchoolsGame.Name(id), price = SchoolsText.Money(SchoolsGame.Today(SchoolRules.SalePrice(_state.Files[id])));
            SchoolsGame.Confirm(SchoolsText.ConfirmSellTitle, new { school }, SchoolsText.ConfirmSellBody, new { price, trust = SchoolsText.Trust(buyer) }, yes, true);
            return null;
        }

        // A council school that is not independent yet: the player or a trust who buys it makes it one.
        private static bool CouncilSale(SchoolFile f) => SchoolRules.Def(f.Id).Kind == SchoolKind.Council && f.Independent == 0;

        // Why a school cannot be bought now, and the school when it can (the file is null with a reason, and with null reason when it is the player's already).
        private static string BuyWhy(int id, out SchoolFile file)
        {
            file = null;
            string why = NotNow(id, false);
            if (why != null)
            {
                return why;
            }
            if (SchoolsGame.InSession)
            {
                return SchoolsText.NoticeSession;
            }
            SchoolFile f = _state.Files[id];
            if (f.Owner == SchoolOwner.Player)
            {
                return null;
            }
            if (!SchoolRules.ForSale(f, SchoolOwner.Player))
            {
                return SchoolsText.NoticeNotForSale;
            }
            file = f;
            return null;
        }

        /// <summary>A school bought from its owner at their asking price (the same a trust pays another); a council school becomes independent.</summary>
        public static string Buy(int id)
        {
            string why = BuyWhy(id, out SchoolFile f);
            if (why != null || f == null)
            {
                return why;
            }
            bool council = CouncilSale(f);
            long price = SchoolRules.Asking(f);
            if (!SchoolsGame.Pay(price, SchoolsText.TransactionBuy))
            {
                return null;   // the game's own notice said the player cannot pay
            }
            string school = SchoolsGame.Name(id);
            SchoolRules.Sell(_state, id, SchoolOwner.Player, price, SchoolsGame.Day);
            Written();
            if (council)
            {
                SchoolsGame.Tell(NotificationType.Success, SchoolsText.NoticeBoughtCouncil, "school", school, "fee", SchoolsText.Money(SchoolsGame.Today(f.Fee)),
                    "price", SchoolsText.Money(SchoolsGame.Today(price)));
            }
            else
            {
                SchoolsGame.Tell(NotificationType.Success, SchoolsText.NoticeBoughtSchool, "school", school, "price", SchoolsText.Money(SchoolsGame.Today(price)));
            }
            Logger?.Info("Schools: the player bought " + school + " for " + price + " at the start's prices" + (council ? ", and it became independent at a fee of " + f.Fee : string.Empty)
                         + "; the network is now " + Network().Schools + " school(s).");
            if (id == SchoolRules.CampusId)
            {
                Instance?.Traffic(true);
            }
            return null;
        }

        // Why a school cannot be sold now, and the trust that would buy it.
        private static string SellWhy(int id, out int buyer)
        {
            buyer = -1;
            string why = NotNow(id, true);
            if (why != null)
            {
                return why;
            }
            if (SchoolsGame.InSession)
            {
                return SchoolsText.NoticeSession;
            }
            buyer = SchoolRules.RichestTrust(_state, -1);
            return buyer < 0 ? SchoolsText.NoticeNoBuyer : null;
        }

        /// <summary>A school sold to the trusts at what they pay (the richest that can take it buys); its name goes with it.</summary>
        public static string Sell(int id)
        {
            string why = SellWhy(id, out int buyer);
            return why ?? SellTo(id, buyer, SchoolRules.SalePrice(_state.Files[id]));
        }

        private static string SellTo(int id, int trust, long price)
        {
            SchoolFile f = _state.Files[id];
            string school = SchoolsGame.Name(id);
            long week = f.Week;
            f.Week = 0;
            SchoolsGame.Book(week + price, SchoolsText.TransactionSell);
            SchoolRules.Sell(_state, id, trust, price, SchoolsGame.Day);
            Written();
            SchoolsGame.Tell(NotificationType.Success, SchoolsText.NoticeSoldSchool, "school", school, "trust", SchoolsText.Trust(trust), "price", SchoolsText.Money(SchoolsGame.Today(price)));
            Logger?.Info("Schools: the player sold " + school + " to trust " + trust + " for " + price + " at the start's prices; the network is now " + Network().Schools + " school(s).");
            if (id == SchoolRules.CampusId)
            {
                Instance?.CampusNamed();   // its own name comes back with the sale
                Instance?.Traffic(true);
            }
            return null;
        }

        // ---------------------------------------------------------------- names

        /// <summary>The game's text box for a school's name; the name is taken when it is typed. Why not, or null.</summary>
        public static string Rename(int id)
        {
            string why = NotNow(id, true);
            if (why != null)
            {
                return why;
            }
            return SchoolsGame.AskName(SchoolsText.NamePlaceholder, SchoolsGame.Name(id), typed => Named(id, typed)) ? null : SchoolsText.NoticeNoInput;
        }

        /// <summary>The game's text box for the name of the player's schools together. Why not, or null.</summary>
        public static string RenameNetwork()
        {
            if (!Running)
            {
                return SchoolsText.BoxOff;
            }
            return SchoolsGame.AskName(SchoolsText.NetPlaceholder, _state.NetName, NetworkNamed) ? null : SchoolsText.NoticeNoInput;
        }

        // A name typed for a school the player runs: cleaned, at least NameLeast characters, none another school has now (without regard to case); the
        // catalogue's own name typed back is the school's own name again.
        private static void Named(int id, string typed)
        {
            if (!Running || id < 0 || id >= SchoolRules.Count || _state.Files[id].Owner != SchoolOwner.Player)
            {
                return;
            }
            string clean = SchoolRules.CleanName(typed);
            switch (SchoolRules.CheckName(clean, id, SchoolsGame.Names()))
            {
                case SchoolRules.NameFault.Short:
                    SchoolsGame.Tell(NotificationType.Warning, SchoolsText.NoticeNameShort, "least", SchoolRules.NameLeast.ToString(Plain));
                    return;
                case SchoolRules.NameFault.Taken:
                    SchoolsGame.Tell(NotificationType.Warning, SchoolsText.NoticeNameTaken, "name", clean);
                    return;
            }
            string was = SchoolsGame.Name(id);
            if (string.Equals(was, clean, StringComparison.Ordinal))
            {
                return;
            }
            _state.Files[id].Name = string.Equals(clean, SchoolsGame.DefaultName(id), StringComparison.OrdinalIgnoreCase) ? string.Empty : clean;
            Written();
            if (id == SchoolRules.CampusId)
            {
                Instance?.CampusNamed();
            }
            SchoolsGame.Tell(NotificationType.Success, SchoolsText.NoticeNamed, "old", was, "name", SchoolsGame.Name(id));
            Logger?.Info("Schools: the player renamed '" + was + "' to '" + SchoolsGame.Name(id) + "'.");
        }

        // The name typed for the network: cleaned and at least NameLeast characters; the card's and BizMan's "Run by" line and the table read it at their next write.
        private static void NetworkNamed(string typed)
        {
            if (!Running)
            {
                return;
            }
            string clean = SchoolRules.CleanName(typed);
            if (clean.Length < SchoolRules.NameLeast)
            {
                SchoolsGame.Tell(NotificationType.Warning, SchoolsText.NoticeNameShort, "least", SchoolRules.NameLeast.ToString(Plain));
                return;
            }
            _state.NetName = clean;
            Written();
            SchoolsGame.Tell(NotificationType.Success, SchoolsText.NoticeNamedNet, "name", clean);
            Logger?.Info("Schools: the player named their network '" + clean + "'.");
        }
    }
}

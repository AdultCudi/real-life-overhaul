using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>The Group app's tables as data (GameUi.TableSpec); each keeps the player's last sort and filters until the game closes.</summary>
    internal static class HoldingTables
    {
        /// <summary>A list of facts, for the Overview tab: what, and how it stands.</summary>
        public static readonly TableSpec Lines = new TableSpec("Holding", "Lines")
            .Column("reallife_hold_col_what", 620f, TableSort.None, flexible: true)
            .Column("reallife_hold_col_value", 520f, TableSort.None, right: true);

        /// <summary>The group's businesses: a company's name, what it trades, its company, the pool, its month's takings, yesterday's result and how it stands.</summary>
        public static readonly TableSpec Companies = new TableSpec("Holding", "Companies")
            .Column("reallife_hold_col_business", 440f, TableSort.Text, flexible: true)
            .Column("reallife_hold_col_culture", 240f, TableSort.Text)
            .Column("reallife_hold_col_company", 300f, TableSort.Text)
            .Column("reallife_hold_col_pool", 260f, TableSort.Text)
            .Column("reallife_hold_col_takings", 240f, TableSort.Money, sums: true)
            .Column("reallife_hold_col_result", 220f, TableSort.Money, sums: true)
            .Column("reallife_hold_col_status", 260f, TableSort.Text, right: true)
            .Order(0, true)
            .Empty("reallife_hold_empty_companies");

        /// <summary>The companies a chosen company could merge with: its name, its kind, how far apart, the fee, and whether it may be.</summary>
        public static readonly TableSpec Partners = new TableSpec("Holding", "Partners")
            .Column("reallife_hold_col_company", 440f, TableSort.Text, flexible: true)
            .Column("reallife_hold_col_culture", 240f, TableSort.Text)
            .Column("reallife_hold_col_distance", 200f, TableSort.Number)
            .Column("reallife_hold_col_fee", 240f, TableSort.Money)
            .Column("reallife_hold_col_status", 300f, TableSort.Text, right: true)
            .Order(0, true)
            .Empty("reallife_hold_empty_partners");

        /// <summary>The Synergies tab: each synergy, what it does now and what it has saved.</summary>
        public static readonly TableSpec Synergies = new TableSpec("Holding", "Synergies")
            .Column("reallife_hold_col_synergy", 420f, TableSort.None, flexible: true)
            .Column("reallife_hold_col_now", 620f, TableSort.None)
            .Column("reallife_hold_col_saved", 320f, TableSort.None, right: true);

        /// <summary>The Deals tab: the paper in the tray and the deals other features list.</summary>
        public static readonly TableSpec Deals = new TableSpec("Holding", "Deals")
            .Column("reallife_hold_col_deal", 520f, TableSort.None, flexible: true)
            .Column("reallife_hold_col_detail", 520f, TableSort.None)
            .Column("reallife_hold_col_price", 240f, TableSort.None, right: true)
            .Empty("reallife_hold_empty_deals");

        /// <summary>The Boards tab while no talks stand: each pair of companies whose boards could talk, and whether they can now.</summary>
        public static readonly TableSpec Pairs = new TableSpec("Holding", "Pairs")
            .Column("reallife_board_col_pair", 760f, TableSort.None, flexible: true)
            .Column("reallife_hold_col_status", 380f, TableSort.None, right: true)
            .Empty("reallife_board_pairs_none");

        /// <summary>The Boards tab while talks stand: each body of owners, its share and its worth before and after, and what its answer counts for.</summary>
        public static readonly TableSpec Owners = new TableSpec("Holding", "Owners")
            .Column("reallife_board_col_owner", 360f, TableSort.None, flexible: true)
            .Column("reallife_board_col_share", 260f, TableSort.None)
            .Column("reallife_board_col_worth", 440f, TableSort.None)
            .Column("reallife_board_col_answer", 380f, TableSort.None, right: true);

        /// <summary>The log, newest first: the day and what happened.</summary>
        public static readonly TableSpec Log = new TableSpec("Holding", "Log")
            .Column("reallife_hold_col_day", 200f, TableSort.None)
            .Column("reallife_hold_col_event", 1100f, TableSort.None, flexible: true)
            .Empty("reallife_hold_empty_log");
    }
}

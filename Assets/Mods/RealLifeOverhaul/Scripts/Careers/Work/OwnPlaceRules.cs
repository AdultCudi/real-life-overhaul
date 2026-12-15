namespace RealLifeOverhaul.Careers
{
    /// <summary>Where a taken contract of desk work is started from at the place the player stands (<see cref="OwnPlaceRules.StartOf"/>).</summary>
    public enum ContractStart
    {
        Elsewhere = 0,   // nothing starts it here: the Career app says where to go
        App = 1,         // the Career app starts it, where nothing at the place does
        Desk = 2,        // a free desk of an office business of the player's is clicked
        Computer = 3     // the computer at home has the contract's button
    }

    /// <summary>The click that leads to a contract at a free desk of an office business of the player's (<see cref="OwnPlaceRules.ClickFor"/>).</summary>
    public enum DeskClick
    {
        None = 0,   // no click leads to it here
        Own = 1,    // Careers' own click on the free desk
        Tech = 2    // the tech firm's click, or the desk sessions' Work button, carries it
    }

    /// <summary>What a click on a free desk of the player's own tech firm does (<see cref="OwnPlaceRules.ChoiceAt"/>).</summary>
    public enum DeskChoice
    {
        Firm = 0,       // the firm's own work, or the reason it cannot be worked
        Contract = 1,   // the contract of the player's
        Ask = 2         // both can be worked: the player says which
    }

    /// <summary>Where Show on map leads for a taken contract's work (<see cref="OwnPlaceRules.PlaceFor"/>).</summary>
    public enum ContractPlace
    {
        None = 0,     // no place it can be worked is known: the page says what is missing
        Client = 1,   // a trade's: the client's building
        Office = 2,   // the first office business of the player's it can be done in
        Home = 3      // their home, where a freelancer with no office works it at the computer
    }

    /// <summary>What a taken contract's card says of the client's building, where the work is done there (<see cref="OwnPlaceRules.ClientMarkOf"/>).</summary>
    public enum ClientMark
    {
        None = 0,   // the work is not done at a client's building: the card says where to work it by other words
        Show = 1,   // the building stands: its address and a Show on map button
        Gone = 2    // the building is gone (demolished, or the contract holds no address): the card says so, with no button
    }

    /// <summary>
    /// Where a freelance contract's work is started, as rules with no game types (checked offline). A contract is worked where the player sits down to it, never
    /// from an app button while something at the place can be clicked: at the computer at home, or at a free desk of an office business of theirs. The Career app
    /// starts it only where nothing at the place does, so there is never a room in which a contract can be worked and nothing starts it. Cost: a few comparisons.
    /// </summary>
    public static class OwnPlaceRules
    {
        /// <summary>
        /// How a taken contract is started where the player stands. way: working for oneself starts contracts at the place (its switch on); trade: worked at the
        /// client's building, which has no desk of the player's; atHome and computer: they are in a home of theirs, whose computer has the contract's button;
        /// inOffice and click: they are inside an office business of theirs where it fits, and a click leads to it there.
        /// </summary>
        public static ContractStart StartOf(bool way, bool trade, bool atHome, bool computer, bool inOffice, bool click)
        {
            if (!way || trade)
            {
                return ContractStart.App;
            }
            if (atHome)
            {
                return computer ? ContractStart.Computer : ContractStart.App;
            }
            if (inOffice)
            {
                return click ? ContractStart.Desk : ContractStart.App;
            }
            return ContractStart.Elsewhere;
        }

        /// <summary>
        /// The click that leads to a contract inside an office business of the player's. contract: one can be worked here; tech and techLive: it is a tech firm,
        /// and its own click (or the desk sessions' Work button) is up, which carries the contract; free: a desk nobody sits at, other than the sessions';
        /// held: another part's click (the bank branch's counter) holds the one place a desk is clicked from. The tech firm's click carries the contract
        /// only while it is up: with the tech sector off, or its firms stood down, the contract is clicked as in any other office business.
        /// </summary>
        public static DeskClick ClickFor(bool contract, bool tech, bool techLive, bool free, bool held)
        {
            if (!contract)
            {
                return DeskClick.None;
            }
            if (tech && techLive)
            {
                return DeskClick.Tech;
            }
            return free && !held ? DeskClick.Own : DeskClick.None;
        }

        /// <summary>What a click on a free desk of the player's own tech firm does: contract is one Careers would have them work here, firm the firm's own work can be offered.</summary>
        public static DeskChoice ChoiceAt(bool contract, bool firm)
        {
            return contract ? (firm ? DeskChoice.Ask : DeskChoice.Contract) : DeskChoice.Firm;
        }

        /// <summary>
        /// The place Show on map leads to for a taken contract: a trade's client, else the first office business of the player's it fits, else their home (the computer's own button
        /// starts it there, so a freelancer with no office is led home), else none.
        /// </summary>
        public static ContractPlace PlaceFor(bool trade, bool office, bool home)
        {
            return trade ? ContractPlace.Client : office ? ContractPlace.Office : home ? ContractPlace.Home : ContractPlace.None;
        }

        /// <summary>
        /// What a taken contract's card says of the client's building. trade: the work is done there; hasAddress: the contract holds the building's street; stands: the city still
        /// has the building (a business that closed leaves it standing: the work is done by its door all the same).
        /// </summary>
        public static ClientMark ClientMarkOf(bool trade, bool hasAddress, bool stands)
        {
            return !trade ? ClientMark.None : hasAddress && stands ? ClientMark.Show : ClientMark.Gone;
        }

        public const int ClientTries = 16;   // clients looked at, at most, for one the player can walk to: a day's roll asks the street mesh for each, and the city has hundreds of employers

        /// <summary>
        /// The client of a trade's offered contract: the seed's pick (<paramref name="pick"/>, any number, taken round the <paramref name="count"/> employers) if the player can walk to its
        /// building, else the next round that they can, or -1 when none of <see cref="ClientTries"/> can be: no contract is offered that day, rather than one at a place behind a closed street
        /// end or the city's edge. The same pick and the same order on every machine, so the seed's stream is as it was where the first can be walked to.
        /// </summary>
        public static int ClientPick(int pick, int count, System.Func<int, bool> reachable)
        {
            if (count <= 0 || pick < 0 || reachable == null)
            {
                return -1;
            }
            int tries = count < ClientTries ? count : ClientTries;
            for (int i = 0; i < tries; i++)
            {
                int at = (pick % count + i) % count;
                if (reachable(at))
                {
                    return at;
                }
            }
            return -1;
        }

        /// <summary>
        /// True if a computer in the player's home carries the contract's button on its panel (and the working day's, and a class's): its chair stands by it and the game opens its panel
        /// for it, which it does only while nothing the computer needs is missing (CustomizableButtonsOverlay.ShouldShow). A home with no such computer has nothing to click for a
        /// contract, so <see cref="StartOf"/> leaves the Career app to start it.
        /// </summary>
        public static bool ComputerPanel(bool chair, bool opens)
        {
            return chair && opens;
        }

        /// <summary>True if a contract can be worked at a desk or a computer now: taken, with work left, of a profession the game knows, and desk work (a trade is done at the client's).</summary>
        public static bool AtDesk(Contract c)
        {
            if (c == null || c.Stage != (int)ContractStep.Taken || OwnRules.Left(c) <= 0)
            {
                return false;
            }
            Profession p = c.Def;
            return p != null && !OwnRules.IsOnSite(p);
        }
    }
}

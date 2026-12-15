namespace RealLifeOverhaul.Exchange
{
    /// <summary>
    /// The Exchange House's fixed facts: its permanent building, how near the door the player must stand, how often it is looked
    /// at, and the desk's window. Game-free; no figure of money lives here (every sum a desk shows is the feature's own).
    /// </summary>
    public static class ExchangeCatalogue
    {
        public const string HomeId = "exchange_house";                  // the book's id of the building, and its reservation
        public const string HomeStreet = "ba:street_tenthstreet";       // 13 10th Street, Lower Manhattan: the large office tower in the city's financial district
        public const int HomeNumber = 13;
        public const string HomeStreetName = "10th Street";             // the game's own name, for when its streets are not loaded
        public const string Preferred = "ba:neighborhood_lowermanhattan";   // where the house stands meanwhile, if the tower cannot serve
        public const string Office = "ba:buildingtype_office";
        public const string NoBusiness = "ba:businesstype_empty";
        public const string PlaceKey = "reallife:place_exchange";       // "street|number" of the house, so a move is told once

        public const float ReachAtDoor = 2.4f;     // metres from the door front the player may stand to speak to the desk (as City Utilities)
        public const float PanelUp = 1.4f;         // metres over the door front the game's panel stands
        public const int LookEverySeconds = 5;     // seconds between the looks at the building once it is found: a few reads
        public const int LookAgainSeconds = 30;    // seconds between searches while no building can hold the house: one walk over the city each
        public const int WaitForOthers = 30;       // seconds the choice waits for the utilities office, the courthouse and the police stations to choose theirs

        public const int CrowdFrom = 9;            // game hour the listing day's crowd comes to the door (the market's trading hours)
        public const int CrowdTo = 17;             // game hour it goes home
        public const int CrowdSquaresBase = 2;     // squares of pavement beside the door for the first listing of the day
        public const int CrowdSquaresMost = 4;     // and at most, one more for each further listing
        public const float CrowdWidth = 4.5f;      // m of a square along the front
        public const float CrowdDepth = 3.0f;      // m of a square across the pavement
        public const float CrowdAside = 4.0f;      // m from the door's front to the first square along the wall; the next pair a further step on
        public const float CrowdRoom = 1.0f;       // m of clear pavement a square's middle asks for (CitySpots.Stand)
        public const float CrowdOut = 1.7f;        // m a square's middle stands out from the door's wall: the front is at the wall, whose collider is inside the room (0.34 m at the tower)
        public const int RegisterMost = 8;         // lines of the register on the desk

        public const float DeskWidth = 1100f;      // the desk window's width in the HUD's units (the game's own list is 775)
        public const float DeskEntry = 120f;       // an entry's height; its lines under the name wrap
        public const float NoteHeight = 90f;       // a note's height
        public const float HeadingHeight = 70f;    // a provider's heading's height

        // an entry's number on the desk: the provider, the page and the feature's own number packed in one
        public const int ProvidersMost = 60;
        public const int PagesMost = 255;
        public const int OffersMost = 4095;
        public const int BackId = 0x7FFFFFFE;      // the desk's own "Back" on a page past the first
    }
}

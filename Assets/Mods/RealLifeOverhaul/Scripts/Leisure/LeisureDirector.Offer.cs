using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Leisure
{
    /// <summary>What can be played where the player stands, offered on the game's panel over the place.</summary>
    public sealed partial class LeisureDirector
    {
        private string _offerText;
        private string _offerFor;          // what the text was built for: a kind or a landmark
        private int _offerKeys = -1;
        private readonly System.Collections.Generic.List<CourtHoop> _hoops = new System.Collections.Generic.List<CourtHoop>(4);   // the hoops near the player, looked at once a second

        // The water test runs only while the player stands still by the water.
        private void Look(Vector3 position, Vector3 forward, bool indoors, BuildingManager manager, string business)
        {
            if (indoors)
            {
                if (Settings.ClothesShops && business == LeisureVenues.ClothingStore && _rack.Find(position, out Vector3 rack)
                    && LeisureReach.Within(CitySpots.Flat(rack - position), LeisureReach.RackOffered))
                {
                    SetOffer(LeisureKind.Rack, rack, "rack");
                }
                else if (Settings.LeisureNightOut && business == LeisureVenues.Nightclub
                         && LeisureVenues.Nearest(LeisureVenues.Bars, position, LeisureReach.BarOffered) is ItemController bar)
                {
                    SetOffer(LeisureKind.Drinks, bar.transform.position, "drinks");
                }
                else if (Settings.LeisureNightOut && business == LeisureVenues.Nightclub
                         && LeisureVenues.Nearest(LeisureVenues.DanceFloors, position, LeisureReach.DanceOffered) is ItemController floor)
                {
                    SetOffer(LeisureKind.Dance, floor.transform.position, "dance");
                }
                else
                {
                    SetOffer(LeisureKind.None, default, null);
                }
                return;
            }
            if (Settings.LeisureChess && _corner.Out && _corner.OpponentThere && LeisureReach.Within(CitySpots.Flat(_corner.Stool - position), LeisureReach.ChessOffered))
            {
                SetOffer(LeisureKind.Chess, _corner.Stool, "chess");
                return;
            }
            if (Settings.LeisureHoops && _stoodStill && Hoops.Nearest(position, _hoops, out CourtHoop hoop, out _)
                && !LeisureBridges.Busy(hoop.Rim))
            {
                SetOffer(LeisureKind.Hoops, hoop.Rim, "hoops");
                return;
            }
            if (Settings.LeisureFishing && _stoodStill && LeisureVenues.WatersideDistance(position) < LeisureReach.FishingLandmark
                && LeisureVenues.WaterAhead(position, forward, out Vector3 water, out _))
            {
                SetOffer(LeisureKind.Fishing, water, "fishing");
                return;
            }
            if (Settings.LeisureSights)
            {
                Landmark mark = LeisureVenues.LandmarkAt(position);
                if (mark != null && !LeisureState.HasSeen(mark.Id))
                {
                    SetOffer(LeisureKind.Sightseeing, position, mark.Id);
                    return;
                }
            }
            SetOffer(LeisureKind.None, default, null);
        }

        // The prompt's text is built only when the offer or the key's binding changes.
        private void SetOffer(LeisureKind kind, Vector3 place, string what)
        {
            _offer = kind;
            if (kind == LeisureKind.None)
            {
                if (_offerFor != null)
                {
                    _offerFor = null;
                    if (_activity == null)
                    {
                        _screen.HideOffer();
                    }
                }
                return;
            }
            if (what != _offerFor || _offerKeys != Keys.Version)
            {
                _offerFor = what;
                _offerKeys = Keys.Version;
                switch (kind)
                {
                    case LeisureKind.Chess: _offerText = JobText.T("reallife_leisure_offer_chess", "amount", JobText.Money(ChessGame.Stake)); break;
                    case LeisureKind.Fishing: _offerText = JobText.T("reallife_leisure_offer_fishing", "amount", JobText.Money(Fishing.Bait)); break;
                    case LeisureKind.Hoops: _offerText = JobText.T("reallife_leisure_offer_hoops", "throws", HoopsRules.Throws.ToString()); break;
                    case LeisureKind.Dance: _offerText = JobText.T("reallife_leisure_offer_dance"); break;
                    case LeisureKind.Drinks: _offerText = JobText.T("reallife_leisure_offer_drinks"); break;
                    case LeisureKind.Rack: _offerText = JobText.T("reallife_leisure_offer_rack"); break;
                    default:
                        Landmark mark = LeisureVenues.LandmarkAt(_lastPosition);
                        _offerText = JobText.T("reallife_leisure_offer_sights", "place", mark != null ? JobText.T(mark.NameKey) : string.Empty);
                        break;
                }
            }
            if (_activity == null)
            {
                _screen.Offer(_offerText, place, _lastPosition, kind == LeisureKind.Sightseeing);
            }
        }

        private void Accept()
        {
            LeisureKind kind = _offer;
            string refusal;
            bool begun = kind == LeisureKind.Rack ? ClothesScreen.OpenShop(out refusal) : StartActivity(kind, null, false, out refusal);
            if (!begun && refusal != null && !TellShort(kind, refusal))
            {
                Notifications.Show(NotificationType.Warning, refusal, null, 6f);
            }
        }

        // Chess and fishing refused for want of cash on the player (Cash and ATMs): the notice with the price and the nearest machine, as the coffee cart's, not a line with neither.
        private static bool TellShort(LeisureKind kind, string refusal)
        {
            if (refusal != "reallife_pocket_no_cash_on_you")
            {
                return false;
            }
            return kind == LeisureKind.Chess ? RealLifeOverhaul.Economy.Pocket.Tell(ChessGame.Stake, "reallife_transaction_chess_stake")
                : kind == LeisureKind.Fishing && RealLifeOverhaul.Economy.Pocket.Tell(Fishing.Bait, "reallife_transaction_fishing_bait");
        }
    }
}

using System;
using RealLifeOverhaul.Fame;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Parties;
using RealLifeOverhaul.Schemes;
using RealLifeOverhaul.Wealth;
using UI.Notification;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// Parties (Parties/PartyPayBridges) with Wealth, Standing, Flare and the schemes, for paying people to come, a hired crowd and a VIP table (the option wealth_party):
        ///
        ///   PayOn, PaidAnswer   Wealth's door is open (its option, the party option and a save read), and who takes a fee to come, by who they are
        ///   Exposed             word got out that a party's guests were paid: a notice, a point of customers' regard (Standing) and a few followers lost (Flare)
        ///   PartyHosted.Held    a lavish party, or one with a table, that went well: a contact who takes gifts has their next favour bought by it (the schemes' hosted door)
        ///
        /// Each reads the option on every call and answers "nothing" while it is off, so a switch on the options page takes effect at once; a fault is said once (<see cref="Fault"/>) and
        /// the default answered. Asked on a press, a booking or the end of a party, never per frame. Connected and put back by <see cref="PartyLinks"/>.
        /// </summary>
        public static class WealthPartyLinks
        {
            private static readonly Action<HostedParty> LavishHandler = Lavish;
            private const int NoticesMost = 3;   // favours told in a notice for one party: a party of many contacts does not bury the screen

            internal static void Connect()
            {
                PartyPayBridges.PayOn = PayOn;
                PartyPayBridges.PaidAnswer = PaidAnswer;
                PartyPayBridges.Exposed = Exposed;
                PartyHosted.Held += LavishHandler;
            }

            internal static void Disconnect()
            {
                PartyHosted.Held -= LavishHandler;
                PartyPayBridges.Exposed = null;
                PartyPayBridges.PaidAnswer = null;
                PartyPayBridges.PayOn = null;
            }

            private static bool PayOn()
            {
                try
                {
                    WealthDirector wealth = WealthDirector.Instance;
                    return PartyDirector.On && wealth != null && wealth.PartyOn;
                }
                catch (Exception e)
                {
                    Fault("WealthPartyLinks.PayOn", e);
                    return false;
                }
            }

            private static bool PaidAnswer(SocialPerson person, int partySeed, int party, int level)
            {
                try
                {
                    WealthDirector wealth = WealthDirector.Instance;
                    return wealth != null && wealth.PaidGuest(person, partySeed, party, level);
                }
                catch (Exception e)
                {
                    Fault("WealthPartyLinks.PaidAnswer", e);
                    return false;
                }
            }

            private static void Exposed(int extras)
            {
                try
                {
                    if (!PayOn())
                    {
                        return;
                    }
                    FameDirector.Instance?.PrivateScandal(1, 0);
                    FlareDirector.Instance?.Gossip(3, 0);
                    Say("word got out that the guests were paid, " + extras + " strangers hired: the player told, a point of customers' regard and three per mille of the followers lost");
                    WealthGame.Tell(NotificationType.Warning, "reallife_party_note_found", WealthGame.Data("count", extras.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                }
                catch (Exception e)
                {
                    Fault("WealthPartyLinks.Exposed", e);
                }
            }

            // One line with Developer diagnostics on, as the party's own self-checks write them.
            private static void Say(string line)
            {
                if (Meta.Dev.Verbose)
                {
                    PartyDirector.Logger?.Info("Parties check (" + line + "): PASS");
                }
            }

            // A party that went well and was lavish, or had a table: each friend who came and takes gifts (a contact of the player's networking) has their next favour bought by it.
            private static void Lavish(HostedParty party)
            {
                try
                {
                    if (!PayOn() || party.Quality < PartyCatalogue.GoodFrom || (party.Tier != PartyTier.Lavish && !party.Table) || party.Guests == null || !SocialState.Loaded)
                    {
                        return;
                    }
                    int told = 0;
                    for (int i = 0; i < party.Guests.Length; i++)
                    {
                        SocialPerson guest = SocialState.Get(party.Guests[i]);
                        if (guest != null && SchemeDirector.Hosted(guest.Index) && told++ < NoticesMost)
                        {
                            Say("the lavish door, party " + party.Id + " of quality " + party.Quality + ": " + guest.Name + "'s next favour is bought");
                            WealthGame.Tell(NotificationType.Info, "reallife_party_note_favour", WealthGame.Data("name", guest.Name));
                        }
                    }
                }
                catch (Exception e)
                {
                    Fault("WealthPartyLinks.Lavish", e);
                }
            }
        }
    }
}

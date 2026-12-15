using System;
using System.Collections.Generic;
using Buildings;
using Dialogs;
using Entities;
using Helpers;
using UI;
using UI.Notification;
using UI.Smartphone.Apps.Contacts;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// A shop's contact in the game's Contacts app, for the place card, the picked block of the map's filters and BizMan's head: whether the shop has one (PlaceContactRules),
    /// and the two presses, which open the app on the contact as the game's own notification does, or open it and start the call as the game's ContactsApp.OpenAndStartCall does.
    /// A shop whose building has a special service and no contact yet gets its business contact made by the game's own GetOrAddBusinessContact, on the press only, never while a
    /// card is built. Reads and presses on an event, nothing a frame. Contacts are per save and local: nothing is sent, and no clock or random is read.
    /// </summary>
    internal static class PlaceContactGame
    {
        private const string NoticeKey = "reallife_map_contact_none";

        // The last answer, kept while the same registration is asked about and the save has the same number of contacts (a contact made or deleted changes the answer),
        // so the dock's looks four times a second cost a comparison and not a pass over the contacts.
        private static BuildingRegistration _seen;
        private static int _seenContacts = -1;
        private static PlaceContactOffer _seenOffer;

        /// <summary>What the shop at this registration offers; None when it has no registration, the contacts or the phone are not there, or the game's piece is missing.</summary>
        public static PlaceContactOffer OfferFor(BuildingRegistration reg)
        {
            try
            {
                if (reg == null || GameContract.ContactsKit.Off || SaveGameManager.Current == null || SaveGameManager.Current.Contacts == null)
                {
                    return PlaceContactOffer.None;
                }
                int count = SaveGameManager.Current.Contacts.Count;
                if (ReferenceEquals(reg, _seen) && count == _seenContacts)
                {
                    return _seenOffer;
                }
                _seen = reg;
                _seenContacts = count;
                _seenOffer = Read(reg);
                return _seenOffer;
            }
            catch (Exception e)
            {
                UiDirector.Logger?.Error(e);
                return PlaceContactOffer.None;
            }
        }

        private static PlaceContactOffer Read(BuildingRegistration reg)
        {
            Building building = GameRegistrations.BuildingOf(reg);
            if (building == null)
            {
                return PlaceContactOffer.None;
            }
            Contact existing = Find(reg);
            return PlaceContactRules.Offer(building.SpecialService != null, existing != null, Callable(reg));
        }

        /// <summary>The shop's contact opened in the game's Contacts app; the notice and false where it cannot be.</summary>
        public static bool Open(BuildingRegistration reg) => Press(reg, false);

        /// <summary>The shop's contact opened and the call started, as the game's own call button does it.</summary>
        public static bool Call(BuildingRegistration reg) => Press(reg, true);

        private static bool Press(BuildingRegistration reg, bool call)
        {
            bool done = false;
            try
            {
                Contact contact = reg != null && !GameContract.ContactsKit.Off ? Made(reg) : null;
                UIs ui = InstanceBehavior<UIs>.Instance;
                if (contact != null && ui != null && ui.fullMenu != null)
                {
                    if (call)
                    {
                        ContactsApp.OpenAndStartCall(contact);
                    }
                    else
                    {
                        SaveGameManager.Current.PlayerDefaults.contactsLastName = contact.id;
                        SaveGameManager.Current.PlayerDefaults.contactsLastCategoryName = contact.category;
                        ui.fullMenu.ShowApp(AppName.Contacts);
                    }
                    done = true;
                }
            }
            catch (Exception e)
            {
                UiDirector.Logger?.Error(e);
            }
            if (!done)
            {
                Notifications.Show(NotificationType.Warning, NoticeKey, null, 8f);
            }
            return done;
        }

        // The save's contact at the shop's address, or the one the game makes for a building with a special service.
        private static Contact Made(BuildingRegistration reg)
        {
            Contact found = Find(reg);
            return found ?? reg.GetOrAddBusinessContact();
        }

        // The first contact of the save that stands at the registration's address; an employee's has none.
        private static Contact Find(BuildingRegistration reg)
        {
            Address at = reg.Address;
            List<Contact> all = SaveGameManager.Current.Contacts;
            for (int i = 0; at != null && all != null && i < all.Count; i++)
            {
                Contact c = all[i];
                if (c != null && c.HasAddressAssigned && !c.IsEmployeeContact && c.streetNumber == at.streetNumber && c.streetName == at.streetName)
                {
                    return c;
                }
            }
            return null;
        }

        // The game's own Contacts page shows its call button when the business type has a call dialog (or has no data).
        private static bool Callable(BuildingRegistration reg)
        {
            BusinessType data = BusinessTypeHelper.GetData(reg);
            return data == null || data.callDialogType != CallDialogType.NotImplemented;
        }
    }
}

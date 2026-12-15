using System;
using RealLifeOverhaul;

// Faults found in Scripts/Travel: going up to a hotel room was refused while the game was paused, because the room asked
// the life events' test for a quiet moment, which counts a paused clock as busy.
internal static partial class Program
{
    private static void TravelFixes()
    {
        string life = ModSource(@"Life\LifeEvents.cs");
        Check(life.Contains("public static bool IsSafeForEvent(bool pausedIsFine = false)") && life.Contains("&& (pausedIsFine || !uis.gameSpeed.Paused);"),
            "travel fix: the life events' quiet moment counts a paused clock as busy unless the caller says a pause is fine");
        string director = ModSource(@"Travel\TravelDirector.cs");
        Check(director.Contains("public bool CanSeclude(out TestRefusal why, bool pausedIsFine = false)")
              && director.Contains("!LifeEvents.IsSafeForEvent(pausedIsFine)"),
            "travel fix: being held in place passes the caller's word on a pause to the quiet moment");
        string stay = ModSource(@"Travel\HotelStay.cs");
        Check(MemberText(stay, "public bool EnterRoom(out TestRefusal why)").Contains("_director.CanSeclude(out why, pausedIsFine: true)"),
            "travel fix: going up to the room is allowed while the game is paused");
        Check(FixLineEverywhere("go up to your hotel room while the game is paused", "subir para o seu quarto de hotel com o jogo em pausa",
                                "游戏暂停时也能上楼回酒店房间", "auch bei pausiertem Spiel auf dein Hotelzimmer", "monter dans votre chambre d'hôtel pendant que le jeu est en pause",
                                "subir a tu habitación de hotel con el juego en pausa", "подняться в номер отеля, пока игра на паузе",
                                "naar je hotelkamer gaan terwijl het spel is gepauzeerd", "oyun duraklatılmışken artık otel odanıza çıkabilirsiniz"),
            "travel fix: What's new has the paused room's line, with its fix mark, in some row of every language");
        TravelBoards();
        TravelDeparture();
        TravelStamps();
    }

    // The loyalty card counted a stay's nights at checkout only, so a stay that was extended night by night showed no stamp however long it lasted. A night is stamped as
    // it begins, once: how many of the stay's nights are on the card is saved with the room.
    private static void TravelStamps()
    {
        string stay = ModSource(@"Travel\HotelStay.cs"), state = ModSource(@"Travel\TravelState.cs");
        string stamp = MemberText(stay, "private static void Stamp()"), hour = MemberText(stay, "public void HourTick()"), leave = MemberText(stay, "public string CheckOutNow(bool atDesk)");
        Check(stamp.Contains("int fresh = NightsBegun() - TravelState.Stamped;") && stamp.Contains("TravelState.Stamped += fresh;") && stamp.Contains("TravelState.Stamps += fresh;")
              && stamp.IndexOf("if (TravelState.Package)", StringComparison.Ordinal) > stamp.IndexOf("TravelState.NightsEver += fresh;", StringComparison.Ordinal)
              && stamp.IndexOf("if (TravelState.Package)", StringComparison.Ordinal) < stamp.IndexOf("TravelState.Stamps += fresh;", StringComparison.Ordinal),
            "travel fix: a hotel night goes on the loyalty card once, and a package's night only into the total");
        Check(hour.IndexOf("Stamp();", StringComparison.Ordinal) > 0 && hour.IndexOf("Stamp();", StringComparison.Ordinal) < hour.IndexOf("_sleeping", StringComparison.Ordinal),
            "travel fix: a night that has begun is stamped within the hour, asleep or not, and not only at checkout");
        Check(leave.Contains("Stamp();") && leave.IndexOf("Stamp();", StringComparison.Ordinal) < leave.IndexOf("TravelState.ClearRoom();", StringComparison.Ordinal)
              && !leave.Contains("TravelState.Stamps +="),
            "travel fix: checkout stamps what the hours have not, before the room is forgotten, and counts no night twice");
        Check(state.Contains("Put(text, \"stamped\", Stamped);") && state.Contains("Stamped = Int(data, \"stamped\");") && MemberText(state, "public static void ClearRoom()").Contains("Stamped = 0;"),
            "travel fix: the stay's stamped nights are saved, loaded and forgotten with the room");
    }

    // Faults found in Scripts/Travel's trips and rooms: a ticket's departure asked nothing again, the Hamptons weekend sold as a room with Hotels off, the grind
    // counted from a static of another save, the hotel's owner charged for extra nights, the beach walk's souvenirs never given away at checkout.
    private static void TravelDeparture()
    {
        string holidays = ModSource(@"Travel\Holidays.cs");
        string depart = MemberText(holidays, "public bool Depart(out string why, bool sure = false, bool atGate = false)");
        int refuse = depart.IndexOf("TravelBridges.Justice.MayLeaveTown(trip.Days", StringComparison.Ordinal);
        Check(depart.Contains("if (!Settings.Holidays)") && refuse > 0 && depart.Contains("if (!sure && !TravelBridges.Justice.MayLeaveTown(")
              && refuse < depart.IndexOf("DepartForHamptons(", StringComparison.Ordinal) && refuse < depart.IndexOf("_director.CanSeclude(", StringComparison.Ordinal),
            "travel fix: setting off asks again whether the player may leave town (unless the test says sure) and whether trips are on, before any room or seclusion");
        Check(holidays.Contains("public bool CottagesUsable => Settings.Hotels && _director.Hotels.ById(TravelCatalogue.HamptonsSlot) != null;")
              && depart.Contains("CottagesUsable ? _director.Hotels.ById(TravelCatalogue.HamptonsSlot) : null")
              && MemberText(holidays, "public int Price(Trip trip, int day, bool first, TravelCompanion? who, bool insured, bool coach)").Contains("trip.Kind == TripKind.Real && CottagesUsable")
              && MemberText(holidays, "public bool Buy(Trip trip,").Contains("trip.Kind == TripKind.Real && CottagesUsable && TravelBridges.Transport.CoachToHamptons"),
            "travel fix: with Hotels off the Hamptons weekend is the card trip, and no coach seat is sold for a room that cannot be used");
        Check(holidays.Contains("OwnsBusiness() || (JobState.Loaded && JobState.WorkedWithin(day, TravelCatalogue.WorkedDays))") && !holidays.Contains("JobDirector.LastJobId")
              && !holidays.Contains("JobState.ShiftsWorked()"),
            "travel fix: a day of work for the grind is a business or a shift worked today or the day before in this save, never a lifetime count nor a static another save left");
        TravelGrind();
        string room = ModSource(@"Travel\HotelStay.Room.cs");
        Check(MemberText(room, "private static int ExtensionRate(HotelSlot hotel, RoomType room)").Contains("if (HotelReception.Owned(hotel.Id))")
              && ModSource(@"Travel\HotelStay.cs").Contains("now = later = perNight = voucher = 0;   // the hotel's owner stays for nothing"),
            "travel fix: the hotel's owner is not charged for an extra night in their own hotel, as the booked nights are free");
        string stay = ModSource(@"Travel\HotelStay.cs");
        Check(MemberText(stay, "public string CheckOutNow(bool atDesk)").Contains("Holidays.GiveSouvenirs();")
              && ModSource(@"Travel\Holidays.Trip.cs").Contains("internal static void GiveSouvenirs()"),
            "travel fix: souvenirs found on the cottage beach walks are given away at checkout, not only when a card trip ends");
        Check(ModSource(@"Travel\TravelPhone.cs").Contains("!TravelState.Package && Settings.Holidays && !gated;"),
            "travel fix: the Trips page offers Go now only while trips are on");
    }

    // The grind counted every day once a single shift had ever been worked. A shift counts for the day it was worked and the day after; the day is saved with the
    // jobs, after the six numbers of the head, so a save from before it still loads and counts from the next shift.
    private static void TravelGrind()
    {
        var data = new System.Collections.Generic.Dictionary<string, string>();
        JobState.Load(data, 5);
        JobDef def = JobCatalogue.All[0];
        Check(!JobState.WorkedWithin(5, TravelCatalogue.WorkedDays) && JobState.LastShiftDay == 0, "grind: no shift worked yet is no day of work");
        JobState.ShiftEnded(def, false, 5);
        Check(JobState.ShiftsWorked() == 1 && JobState.LastShiftDay == 5 && JobState.WorkedWithin(5, TravelCatalogue.WorkedDays) && JobState.WorkedWithin(6, TravelCatalogue.WorkedDays)
              && !JobState.WorkedWithin(7, TravelCatalogue.WorkedDays) && !JobState.WorkedWithin(40, TravelCatalogue.WorkedDays),
            "grind: one shift on day 5 counts for days 5 and 6, and for no day after, though the lifetime count of shifts stays above 0");
        JobState.Save(data);
        JobState.Load(data, 40);
        Check(JobState.LastShiftDay == 5 && JobState.ShiftsWorked() == 1 && !JobState.WorkedWithin(40, TravelCatalogue.WorkedDays), "grind: the day of the last shift is kept by a save and a load");
        string line = data["reallife:jobs"];
        string[] parts = line.Split('|');
        string[] head = parts[1].Split(',');
        parts[1] = string.Join(",", head, 0, 6);   // the head as a build before it wrote it
        data["reallife:jobs"] = string.Join("|", parts);
        JobState.Load(data, 40);
        Check(head.Length == 7 && JobState.LastShiftDay == 0 && JobState.ShiftsWorked() == 1 && !SaveLines.IsKept(data, "reallife:jobs") && !JobState.WorkedWithin(40, TravelCatalogue.WorkedDays),
            "grind: a save from before the day was kept loads whole, with its shifts, and counts days of work again from the next shift");
        JobState.NewDay(40, out int _, out int _);   // the director moves the day on before any work is paid
        JobState.Worked(def, 3, 20);
        Check(JobState.WorkedWithin(40, TravelCatalogue.WorkedDays), "grind: paid work counts for the day it is done on");
        JobState.Reset();
    }

    // A player was sent to the Hamptons cottages and the map put them at a theatre: the board stood by the first of three anchors, which were a theatre,
    // a cinema and a furniture shop. Every anchor is a house of the slot's own district, and every other hotel has houses to be chosen from.
    private static void TravelBoards()
    {
        var city = new System.Collections.Generic.Dictionary<string, string[]>();
        foreach (string row in System.IO.File.ReadAllLines(PopulationFile))
        {
            string[] c = row.Split('|');
            if (c.Length > 5 && c[0] == "B")
            {
                city[c[1] + "|" + c[2]] = c;
            }
        }
        string wrong = string.Empty;
        int anchors = 0;
        foreach (RealLifeOverhaul.HotelSlot slot in RealLifeOverhaul.TravelCatalogue.Hotels)
        {
            if (slot.Anchors == null)
            {
                bool any = false;
                foreach (string[] c in city.Values)
                {
                    any |= c[3] == slot.Neighbourhood && c[4] == "ba:buildingtype_residential" && (slot.Sizes == null || slot.Sizes.IndexOf(c[5][c[5].Length - 1]) >= 0);
                }
                Check(any, "travel board: " + slot.Id + " has a house of its own district and sizes to be chosen from");
                continue;
            }
            foreach (string anchor in slot.Anchors)
            {
                anchors++;
                if (!city.TryGetValue(anchor, out string[] c) || c[3] != slot.Neighbourhood || c[4] != "ba:buildingtype_residential")
                {
                    wrong += " " + anchor + (c != null ? " (" + c[4] + ")" : " (not in the city)");
                }
            }
        }
        Check(anchors > 0 && wrong.Length == 0, "travel board: every anchor of the cottages' board is a house of their own district, never a shop or a theatre (wrong:" + wrong + ")");
        string hotels = ModSource(@"Travel\Hotels.cs");
        string anchor2 = MemberText(hotels, "private static CityBuildingController Anchor(");
        Check(anchor2.Contains("IsCottage(controller.building, slot)") && anchor2.Contains("!Mine(controller.building)")
              && MemberText(hotels, "public void Keep()").Contains("site.Slot.Anchors != null ? Anchor(city, site.Slot)"),
            "travel board: the board is put by a house nobody has bought, checked in the game's own data, and moves off one that is bought");
    }
}

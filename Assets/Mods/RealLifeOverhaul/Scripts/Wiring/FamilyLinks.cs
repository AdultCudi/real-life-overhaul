using System;
using System.Collections.Generic;
using Entities;
using RealLifeOverhaul.Law;
using FamilyApi = RealLifeOverhaul.Family.FamilyApi;
using FamilyBridges = RealLifeOverhaul.Family.FamilyBridges;
using FamilyEvent = RealLifeOverhaul.Family.FamilyEvent;
using FamilyHomeBridge = RealLifeOverhaul.Family.IHomeBridge;
using FamilyLawBridge = RealLifeOverhaul.Family.ILawBridge;
using FamilyPhone = RealLifeOverhaul.Family.FamilyPhone;
using SchoolRideRules = RealLifeOverhaul.Family.SchoolRideRules;
using FamilySocialBridge = RealLifeOverhaul.Family.ISocialBridge;
using PersonInfo = RealLifeOverhaul.Family.PersonInfo;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// Family life with the social life (the partner is one of its people), home life (care when ill, broken nights,
        /// the pantry, tidying) and the law (locked up, family life waits); an arrest is told from <see cref="Arrests"/>.
        /// Left at their defaults, the other side having nothing to answer with: FamilyBridges.Travel and Leisure (neither
        /// can be run for a named partner), television together and the health visit. Social's outings are planned with a
        /// venue and a time, so StartOuting answers false and Family runs its short evening.
        /// Mom's own call, whichever dialog her contact opens (PhoneContacts), offers the family dinner at hers on its day.
        /// </summary>
        public static class FamilyLinks
        {
            internal static void Connect()
            {
                FamilyBridges.Social = new SocialForFamily();
                FamilyBridges.Home = new HomeForFamily();
                FamilyBridges.Law = new LawForFamily();
                FamilyBridges.BusStopWithin = BusStopWithin;
                TalkAgeGame.Partner = PartnerAgeWords;
                SocialLinks.PartnerChanged = TellFamily;
                SocialPerson.FreeOf = (p, hour, weekend) => p != null && PeopleOn && p == SocialState.Partner ? FamilyApi.PartnerFree(hour, weekend) : null;
                SocialPhone.HasFamilyMatters = p => p != null && PeopleOn && p == SocialState.Partner && FamilyPhone.HasCallMatters;
                SocialPhone.FamilyMatters = FamilyPhone.CallMatters;
                SocialPhone.FamilyKeepsMoveIn = p => p != null && PeopleOn && p == SocialState.Partner && FamilyPhone.KeepsMoveIn;
                SocialPhone.FamilyMoveIn = MoveIn;
                HomeFridgeButton.FamilyShown = () => FamilyPhone.BoardShown;
                HomeFridgeButton.FamilyClicked = FamilyPhone.Board;
                PhoneContacts.MomsDinner = () => FamilyApi.MomsDinner;   // Mom's own call offers today's dinner at hers
                PhoneContacts.GoToMoms = FamilyApi.GoToMoms;
                // Giving's Help with money: a car for the partner, the family's own conversation.
                RealLifeOverhaul.Giving.GivingTalk.PartnerCarCan = p => p != null && PeopleOn && p == SocialState.Partner && RealLifeOverhaul.Family.PartnerCar.CanGift;
                RealLifeOverhaul.Giving.GivingTalk.PartnerCarOffer = RealLifeOverhaul.Family.PartnerCar.Offer;
            }

            internal static void Disconnect()
            {
                TalkAgeGame.Partner = null;
                SocialLinks.PartnerChanged = null;
                SocialPerson.FreeOf = null;
                SocialPhone.HasFamilyMatters = null;
                SocialPhone.FamilyMatters = null;
                SocialPhone.FamilyKeepsMoveIn = null;
                SocialPhone.FamilyMoveIn = null;
                HomeFridgeButton.FamilyShown = null;
                HomeFridgeButton.FamilyClicked = null;
                PhoneContacts.MomsDinner = null;
                PhoneContacts.GoToMoms = null;
                RealLifeOverhaul.Giving.GivingTalk.PartnerCarCan = null;
                RealLifeOverhaul.Giving.GivingTalk.PartnerCarOffer = null;
                FamilyBridges.Reset();
            }

            // Moving the partner in from People: family life's own move in (null if they did), and what they say if it could not be.
            private static string MoveIn()
            {
                try
                {
                    string why = FamilyPhone.MoveInFromPeople();
                    return why == null ? null : why == "reallife_family_no_room" ? "reallife_social_movein_room"
                        : why == "reallife_family_no_home" ? "reallife_social_movein_home" : "reallife_social_movein_no";
                }
                catch (Exception e)
                {
                    Fault("FamilyLinks.MoveIn", e);
                    return "reallife_social_movein_no";
                }
            }

            // The city's bus network for the school run: the metres from a place to the nearest stop within a distance, -1 for none,
            // SchoolRideRules.UnknownMetres while the stops are not laid out (a day's question, never per frame).
            private static float BusStopWithin(UnityEngine.Vector3 place, float metres)
            {
                try
                {
                    if (Settings.Buses && !TransitMap.Ready)
                    {
                        return SchoolRideRules.UnknownMetres;   // the stops are laid out in slices after a load: not an answer yet, so family life keeps none
                    }
                    TransitStop stop = Settings.Buses ? TransitMap.Nearest(place, metres) : null;
                    if (stop == null)
                    {
                        return -1f;
                    }
                    UnityEngine.Vector3 away = stop.Sign - place;
                    return UnityEngine.Mathf.Sqrt(away.x * away.x + away.z * away.z);
                }
                catch (Exception e)
                {
                    Fault("FamilyLinks.BusStopWithin", e);
                    return -1f;
                }
            }

            // Social lost its partner or has a new one.
            private static void TellFamily()
            {
                try
                {
                    FamilyApi.PartnerChanged();
                }
                catch (Exception e)
                {
                    Fault("FamilyLinks.PartnerChanged", e);
                }
            }

            private static bool PeopleOn => SocialState.Loaded && Settings.Social;

            // The partner's age as People shows it, for the header of a talk with them.
            private static string PartnerAgeWords()
            {
                try
                {
                    SocialPerson p = PeopleOn ? SocialState.Partner : null;
                    return p != null && p.Met ? SocialTalk.AgeWords(p) : null;
                }
                catch (Exception e)
                {
                    Fault("FamilyLinks.PartnerAgeWords", e);
                    return null;
                }
            }

            private static PersonInfo Info(SocialPerson p)
            {
                return new PersonInfo
                {
                    Id = p.Index.ToString(),
                    Name = p.Name,
                    LookSeed = p.Seed,
                    Female = p.Female,
                    Age = p.Age,
                    Affection = p.Affection,
                    Trust = p.Trust,
                    Stage = (int)p.Stage,
                    DaysTogether = Math.Max(0, TimeHelper.CurrentDay - p.StageDay),  // since the stage they are in began
                    LastContactDay = p.LastContactDay,
                    JobKey = SocialCatalogue.Jobs[Math.Max(0, Math.Min(p.Job, SocialCatalogue.Jobs.Length - 1))],
                    FreeFrom = p.FreeFrom,
                    FreeTo = p.FreeTo,
                    NightOwl = p.Has(SocialTrait.NightOwl),
                    Leaning = Family.PartnerWealthRules.LeaningOfTraits(p.Has(SocialTrait.Supportive), p.Has(SocialTrait.Envious)),
                    CareerFocused = SocialPassionRules.KeepsWorking(p),
                    Spend = Family.PartnerExpectRules.SpendOfTraits(p.Has(SocialTrait.Careful), p.Has(SocialTrait.Envious), p.Has(SocialTrait.Generous))
                };
            }

            private sealed class SocialForFamily : FamilySocialBridge
            {
                public bool Active => Settings.Social && SocialDirector.Instance != null;

                public bool Ready => SocialState.Loaded;

                public bool TryGetPartner(out PersonInfo partner)
                {
                    partner = default;
                    try
                    {
                        SocialPerson p = PeopleOn ? SocialState.Partner : null;
                        if (p == null || !p.Met)
                        {
                            return false;
                        }
                        partner = Info(p);
                        return true;
                    }
                    catch (Exception e)
                    {
                        Fault("FamilyLinks.TryGetPartner", e);
                        return false;
                    }
                }

                public void Changed(FamilyEvent what, float affection, float trust)
                {
                    try
                    {
                        SocialPerson p = PeopleOn ? SocialState.Partner : null;
                        if (p == null)
                        {
                            return;
                        }
                        if (what == FamilyEvent.Divorced)
                        {
                            // The family ended it: Social is told it is over without its own announcements.
                            SocialRules.Change(p, 0f, SocialLife.Kept(affection), SocialLife.Kept(trust));
                            p.Stage = SocialStage.Acquaintance;
                            p.StageDay = TimeHelper.CurrentDay;
                            p.MovedIn = false;
                            p.Dates = 0;
                            SocialLife.Remember(p, MemoryCode.BreakUp);
                            if (SocialState.Plan.Active && SocialState.Plan.Person == p.Index)
                            {
                                SocialState.Plan.Clear();
                            }
                            return;
                        }
                        if (what == FamilyEvent.MovedIn)
                        {
                            p.MovedIn = true;
                            SocialLife.Remember(p, MemoryCode.MovedIn);
                        }
                        else if (what == FamilyEvent.MovedOut)
                        {
                            p.MovedIn = false;
                        }
                        else if (what == FamilyEvent.SharedTime)
                        {
                            p.Shared++;
                        }
                        if (affection >= 0f && trust >= 0f)
                        {
                            SocialLife.Contacted(p);
                        }
                        SocialLife.Change(p, 0f, affection, trust);
                    }
                    catch (Exception e)
                    {
                        Fault("FamilyLinks.Changed", e);
                    }
                }

                public bool StartOuting(string kind, Action<bool> done) => false;

                public Entities.Contact PartnerContact
                {
                    get
                    {
                        try
                        {
                            SocialPerson p = PeopleOn ? SocialState.Partner : null;
                            return p != null && p.Met ? SocialPhone.ContactOf(p) : null;
                        }
                        catch (Exception e)
                        {
                            Fault("FamilyLinks.PartnerContact", e);
                            return null;
                        }
                    }
                }

                public bool PartnerJob(string jobKey)
                {
                    try
                    {
                        SocialPerson p = PeopleOn ? SocialState.Partner : null;
                        int job = Array.IndexOf(SocialCatalogue.Jobs, jobKey);
                        if (p == null || !p.Met || job < 0)
                        {
                            return false;
                        }
                        p.Job = job;   // saved with the person: People, the texts and Flare all read it
                        return true;
                    }
                    catch (Exception e)
                    {
                        Fault("FamilyLinks.PartnerJob", e);
                        return false;
                    }
                }

                public DialogEntry ChatInPerson(Func<DialogEntry> more, Action leave)
                {
                    try
                    {
                        SocialPerson p = PeopleOn ? SocialState.Partner : null;
                        return p != null ? SocialFaceChat.Start(p, more, leave) : null;
                    }
                    catch (Exception e)
                    {
                        Fault("FamilyLinks.ChatInPerson", e);
                        return null;
                    }
                }

                public int ClosePeople(List<PersonInfo> into, int most)
                {
                    int added = 0;
                    try
                    {
                        if (!PeopleOn)
                        {
                            return 0;
                        }
                        SocialPerson partner = SocialState.Partner;
                        for (int pass = 0; pass < 2; pass++)
                        {
                            // Family first, then the rest from the closest down.
                            for (int stage = (int)SocialStage.CloseFriend; stage >= (int)SocialStage.Friend; stage--)
                            {
                                for (int i = 0; i < SocialState.Count && added < most; i++)
                                {
                                    SocialPerson p = SocialState.Get(i);
                                    if (p != null && p.Met && p != partner && (int)p.Stage == stage && p.IsFamily == (pass == 0))
                                    {
                                        into.Add(Info(p));
                                        added++;
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Fault("FamilyLinks.ClosePeople", e);
                    }
                    return added;
                }
            }

            private sealed class HomeForFamily : FamilyHomeBridge
            {
                public bool CookTogether(string partner, Action<bool> done)
                {
                    try
                    {
                        return CookingTogether.Start(done);
                    }
                    catch (Exception e)
                    {
                        Fault("FamilyLinks.CookTogether", e);
                        return false;
                    }
                }

                public bool WatchTogether(string partner) => false;

                public bool HealthVisit(string reason) => false;

                private static readonly List<PantryItem> Pantry = new List<PantryItem>(16);

                public int FoodUnits
                {
                    get
                    {
                        try
                        {
                            if (!HomeState.Loaded || !Settings.HomeLife || !HomeTidy.AtHome())
                            {
                                return -1;
                            }
                            HomePlace.Scan(true);
                            if (HomePlace.Fridges.Count == 0)
                            {
                                return -1;   // no fridge: nothing to fill
                            }
                            HomePlace.ReadPantry(Pantry);
                            int units = Math.Max(0, HomeState.Leftovers);
                            for (int i = 0; i < Pantry.Count; i++)
                            {
                                units += Pantry[i].Amount;
                            }
                            return units;
                        }
                        catch (Exception e)
                        {
                            Fault("FamilyLinks.FoodUnits", e);
                            return -1;
                        }
                    }
                }

                public bool Tidied(float points)
                {
                    try
                    {
                        return Roommates.RoommateGame.Tidy(points);   // the game's own dirt off the floor, as a tidy roommate cleans
                    }
                    catch (Exception e)
                    {
                        Fault("FamilyLinks.Tidied", e);
                        return false;
                    }
                }

                public float Tidiness => HomeState.Loaded && Settings.HomeLife && Settings.HomeNeeds && HomeTidy.HasHome ? HomeState.Tidy : -1f;

                public float Hygiene => HomeState.Loaded && Settings.HomeLife && Settings.HomeNeeds ? HomeState.Hygiene : -1f;

                public float CarDirt
                {
                    get
                    {
                        float most = -1f;
                        try
                        {
                            // The player's own cars only: not another player's in a session, nor the one handed to the partner.
                            List<VehicleController> cars = Helpers.VehicleHelper.AllPlayerVehicles;
                            for (int i = 0; cars != null && i < cars.Count; i++)
                            {
                                VehicleInstance car = cars[i] != null && GoingPublic.MineVehicle(cars[i]) ? cars[i].vehicleInstance : null;
                                if (car != null && car.VehicleType != null && car.VehicleType.IsMotorVehicle && !Family.PartnerCar.Is(car))
                                {
                                    most = Math.Max(most, car.dirtiness);
                                }
                            }
                        }
                        catch (Exception e)
                        {
                            Fault("FamilyLinks.CarDirt", e);
                        }
                        return most;
                    }
                }

                public bool CareWhenSick(string partner)
                {
                    try
                    {
                        if (!HomeState.Loaded || !Settings.HomeLife || !HomeHealth.Ill)
                        {
                            return false;
                        }
                        HomeHealth.Shorten(8f * 60f);   // minutes: a night of being looked after, as the default takes off the old sickness
                        ModState.AddModifier(ModState.MoodUp);
                        return true;
                    }
                    catch (Exception e)
                    {
                        Fault("FamilyLinks.CareWhenSick", e);
                        return false;
                    }
                }

                public bool BrokenNight(int wakings)
                {
                    try
                    {
                        if (!HomeState.Loaded || !Settings.HomeLife || !Settings.HomeSleep)
                        {
                            return false;
                        }
                        HomeState.SleepDebt = HomeState.Clamp(HomeState.SleepDebt + 0.5f * Math.Max(0, wakings), 0f, HomeBalance.DebtMost);   // half an hour up, each time
                        return true;
                    }
                    catch (Exception e)
                    {
                        Fault("FamilyLinks.BrokenNight", e);
                        return false;
                    }
                }
            }

            private sealed class LawForFamily : FamilyLawBridge
            {
                public bool InCustody
                {
                    get
                    {
                        try
                        {
                            return Custody.Active || LawState.Custody.Active
                                   || (JusticeState.Loaded && (JusticeState.InPrison || JusticeState.JailHoursPending > 0));
                        }
                        catch (Exception e)
                        {
                            Fault("FamilyLinks.InCustody", e);
                            return false;
                        }
                    }
                }
            }
        }
    }
}

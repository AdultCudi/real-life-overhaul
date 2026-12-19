using System;
using System.Collections.Generic;
using RealLifeOverhaul.Family;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Household;
using RealLifeOverhaul.Insurance;
using RealLifeOverhaul.Pets;
using RealLifeOverhaul.Rivals;
using RealLifeOverhaul.Roommates;
using RealLifeOverhaul.Ui;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// Pets (Pets/PetBridges) with the rest of the mod:
        ///
        ///   AtHome                 who lives at the home and can feed and walk a pet: the partner who moved in, the household's staff, the roommate, a child of school age
        ///   PartnerName, MateName  their first names, for the lines about them
        ///   PartnerMinds           a partner who minds the animal is let down a little, by the family's own call
        ///   Moment                 a pet came home, a dog won the show, a pet's goodbye: a draft for the player's Flare account
        ///   RivalIn, RivalName     the rival tycoons in business: two of them sell pet goods, and each has a dog in the show's ring
        ///   OpenCover              the vet's desk opens the Insurance app on its page of the pets' cover
        ///   DogWalkActivity.*      the city's dog walkers take their dogs from the pets' small pool
        ///   RivalBridges.PetLine   the tycoons' line on their panel
        ///   InsuranceBridges.Pets,
        ///   TakePets, PetClaims    the pets' policy, shown and asked for in the Insurance app by the Pets feature's own calls
        ///
        /// Asked on a day's pass, a walker's start or a press, never per frame; a fault is said once (<see cref="Fault"/>) and the bridge's default answered.
        /// </summary>
        public static class PetLinks
        {
            private static readonly PetFacts Read = new PetFacts();

            internal static void Connect()
            {
                PetBridges.AtHome = AtHome;
                PetBridges.PartnerName = PartnerName;
                PetBridges.MateName = MateName;
                PetBridges.PartnerMinds = PartnerMinds;
                PetBridges.Moment = Moment;
                PetBridges.RivalIn = RivalIn;
                PetBridges.RivalName = RivalName;
                PetBridges.OpenCover = OpenCover;
                DogWalkActivity.Allowed = () => PetDirector.Instance != null && PetDirector.Instance.CityDogs;
                DogWalkActivity.TakeDog = (walker, hand) => PetDirector.Instance != null ? PetDirector.Instance.CityDogOut(walker, hand) : -1;
                DogWalkActivity.GiveDog = dog => PetDirector.Instance?.CityDogBack(dog);
                DogWalkActivity.Sniff = (dog, on) => PetDirector.Instance?.CityDogSniffs(dog, on);
                RivalBridges.PetLine = tycoon => PetDirector.Instance != null ? PetDirector.Instance.RivalLine(tycoon) : string.Empty;
                InsuranceBridges.Pets = Cover;
                InsuranceBridges.TakePets = TakePets;
                InsuranceBridges.PetClaims = Claims;
            }

            internal static void Disconnect()
            {
                PetBridges.Reset();
                DogWalkActivity.Allowed = null;
                DogWalkActivity.TakeDog = null;
                DogWalkActivity.GiveDog = null;
                DogWalkActivity.Sniff = null;
                RivalBridges.PetLine = null;
                InsuranceBridges.Pets = null;
                InsuranceBridges.TakePets = null;
                InsuranceBridges.PetClaims = null;
            }

            // Who of the home can see to a pet, as bits: a partner who lives in, staff at this address (a cleaner, a cook or a butler), a roommate of this home, a child of school age.
            internal static int AtHome(string street, int number)
            {
                try
                {
                    int who = FamilyApi.LivesTogether ? PetRules.HelpPartner : 0;
                    who |= FamilyApi.SchoolChildren > 0 ? PetRules.HelpChild : FamilyApi.Children > 0 ? PetRules.YoungChild : 0;
                    HouseholdDirector staff = HouseholdDirector.Instance;
                    if (staff != null && staff.Running && (staff.State.Has(StaffKind.Butler, street, number) || staff.State.Has(StaffKind.Cleaner, street, number)
                                                          || staff.State.Has(StaffKind.Cook, street, number)))
                    {
                        who |= PetRules.HelpStaff;
                    }
                    RoommateDirector mates = RoommateDirector.Instance;
                    if (mates != null && mates.Running && mates.State.Living && mates.State.HomeNumber == number
                        && string.Equals(mates.State.HomeStreet, street, StringComparison.Ordinal))
                    {
                        who |= PetRules.HelpMate;
                    }
                    return who;
                }
                catch (Exception e)
                {
                    Fault("PetLinks.AtHome", e);
                    return 0;
                }
            }

            internal static string PartnerName()
            {
                try
                {
                    return FamilyApi.PartnerName ?? string.Empty;
                }
                catch (Exception e)
                {
                    Fault("PetLinks.PartnerName", e);
                    return string.Empty;
                }
            }

            internal static string MateName()
            {
                try
                {
                    RoommateDirector mates = RoommateDirector.Instance;
                    return mates != null && mates.Running ? mates.MateName ?? string.Empty : string.Empty;
                }
                catch (Exception e)
                {
                    Fault("PetLinks.MateName", e);
                    return string.Empty;
                }
            }

            private static void PartnerMinds()
            {
                try
                {
                    FamilyApi.LetDown(1f, 2f);
                }
                catch (Exception e)
                {
                    Fault("PetLinks.PartnerMinds", e);
                }
            }

            // A pet's moment as a draft on the player's Flare account: Flare words the three kinds apart from a child's (FlareText.PetArg).
            private static void Moment(int kind, string name)
            {
                try
                {
                    if (kind >= 1 && kind <= 3)
                    {
                        FlareDirector.Instance?.Happened(FlareSource.Parent, -1, null, name, FlareText.PetArg + kind - 1);
                    }
                }
                catch (Exception e)
                {
                    Fault("PetLinks.Moment", e);
                }
            }

            // A tycoon in business; none in a Going Public session, where the rivals are the other players.
            internal static bool RivalIn(int index)
            {
                try
                {
                    RivalFile f = RivalDirector.Instance != null && !GoingPublic.InSession ? RivalDirector.Instance.File : null;
                    return f != null && index >= 0 && index < f.Tycoons.Length && f.Tycoons[index] != null && f.Tycoons[index].Active;
                }
                catch (Exception e)
                {
                    Fault("PetLinks.RivalIn", e);
                    return false;
                }
            }

            internal static string RivalName(int index)
            {
                try
                {
                    return index >= 0 && index < RivalCatalogue.TycoonCount ? RivalCatalogue.Tycoons[index].Name : string.Empty;
                }
                catch (Exception e)
                {
                    Fault("PetLinks.RivalName", e);
                    return string.Empty;
                }
            }

            private static bool OpenCover()
            {
                try
                {
                    InsuranceDirector d = InsuranceDirector.Instance;
                    return d != null && d.Running && InsuranceDirector.OpenApp(InsurePages.TabPets);
                }
                catch (Exception e)
                {
                    Fault("PetLinks.OpenCover", e);
                    return false;
                }
            }

            // The pets' policy for the Insurance app's page: the Pets feature's own figures, at today's prices.
            internal static bool Cover(PetCoverFact c)
            {
                try
                {
                    PetDirector d = PetDirector.Instance;
                    if (d == null || !d.Facts(Read))
                    {
                        return false;
                    }
                    c.Animals = Read.Pets.Count;
                    c.Plan = Math.Max(0, Math.Min(PetCoverFact.Plans, Read.Plan));
                    for (int i = 0; i < PetCoverFact.Plans; i++)
                    {
                        c.Names[i] = PetText.PlanName(i + 1);
                        c.Premium[i] = Read.Premium[i + 1];
                        c.Share[i] = Read.Share[i + 1] * 10;
                        c.Excess[i] = Read.Excess[i + 1];
                        c.YearCap[i] = Read.Cap[i + 1];
                    }
                    c.NextDue = Read.Plan != 0 ? Read.Day + Math.Max(0, Read.PlanDueIn) : 0;
                    c.Missed = Read.PlanMissed;
                    c.WaitUntil = Read.Plan != 0 && Read.PlanWaitLeft > 0 ? Read.Day + Read.PlanWaitLeft - 1 : 0;
                    c.PaidYear = Read.PlanPaid;
                    return true;
                }
                catch (Exception e)
                {
                    Fault("PetLinks.Cover", e);
                    return false;
                }
            }

            private static void TakePets(int plan)
            {
                try
                {
                    PetsLive.Instance.TakePlan(plan);
                }
                catch (Exception e)
                {
                    Fault("PetLinks.TakePets", e);
                }
            }

            // The vet's bills the policy answered, for the Insurance app's history: paid on the day, on the pets' own line.
            internal static void Claims(List<ClaimFact> into)
            {
                try
                {
                    PetDirector d = PetDirector.Instance;
                    if (d == null || into == null || !d.Facts(Read))
                    {
                        return;
                    }
                    string kind = PetText.T("reallife_ins_claim_vet");
                    for (int i = 0; i < Read.Claims.Count; i++)
                    {
                        PetClaimFact c = Read.Claims[i];
                        into.Add(new ClaimFact { Day = c.Day, Line = PetCoverFact.Line, Kind = 0, What = c.Name, Loss = c.Bill, Excess = 0, Payout = c.Paid, Id = -1, KindName = kind });
                    }
                }
                catch (Exception e)
                {
                    Fault("PetLinks.Claims", e);
                }
            }
        }
    }
}

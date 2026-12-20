using UI.Notification;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul.Family
{
    /// <summary>Children's part for the appointments, the birth or the arrival, the name, and the adoption's steps.</summary>
    internal static partial class Children
    {
        private static readonly string[] Girls = { "Lily", "Maya", "Zoe", "Ava", "Nina", "Ruby", "Iris", "Ella", "Sara", "Mila", "Anna", "Cora" };
        private static readonly string[] Boys = { "Leo", "Noah", "Sam", "Eli", "Max", "Theo", "Finn", "Luca", "Owen", "Jude", "Kai", "Ben" };
        private static int _nameTries;

        public static void Appointment(Errand errand)
        {
            FamilySave s = FamilyState.S;
            FamilyDirector director = FamilyDirector.Instance;
            bool scan = errand.Kind == Errands.Scan;
            if (scan && !FamilyTalk.Pay(FamilyBalance.ScanPrice, "reallife_transaction_family_clinic"))
            {
                return;
            }
            if (scan)
            {
                FamilyState.MoneyOut(FamilyBalance.ScanPrice, 4);
            }
            int which = errand.Number;
            s.Errands.Remove(errand);
            FamilyPlaces.Unguide();
            director.Pass(scan ? "reallife_family_passage_scan" : "reallife_family_passage_class", scan ? 1 : 2, null, () =>
            {
                if (FamilyBridges.Home != null)
                {
                    FamilyBridges.Home.HealthVisit(scan ? "reallife_family_errand_scan" : "reallife_family_errand_class");
                }
                HomeLife.Shared(4f);
                string key = !scan ? "reallife_family_class_done" : which >= 2 ? "reallife_family_scan_done_2" : "reallife_family_scan_done_1";
                if (scan && which < 2)
                {
                    FamilyState.Remember("reallife_family_memory_first_scan", Partner.Name);
                }
                FamilyText.Good(key, Args.Us);
            });
        }

        public static void AppointmentMissed(Errand errand)
        {
            FamilySave s = FamilyState.S;
            if (s.PCarrier == 1)
            {
                // The player's own: booked again for tomorrow, as the notice says (the birth drops it if it comes first).
                Errands.Add(errand.Kind, TimeHelper.CurrentDay + 1, errand.FromHour, errand.ToHour).Number = errand.Number;
                FamilyText.Toast(NotificationType.Info, "reallife_family_appointment_missed_me", Args.Us);
                return;
            }
            s.BrokenPromises++;
            FamilyState.Harmony(-4f);
            Partner.Tell(FamilyEvent.BrokenPromise, -3f, -3f);
            FamilyText.Message(FamilyPhone.PartnerContact, "reallife_family_appointment_missed", Args.Us);
        }

        public static void Checkup(Errand errand)
        {
            FamilySave s = FamilyState.S;
            FamilyDirector director = FamilyDirector.Instance;
            int price = Mathf.RoundToInt(FamilyBalance.CheckupPrice * Share);
            if (!FamilyTalk.Pay(price, "reallife_transaction_family_clinic"))
            {
                return;
            }
            FamilyState.MoneyOut(price, 4);
            ChildRecord c = Of(errand);
            s.Errands.Remove(errand);
            FamilyPlaces.Unguide();
            director.Pass("reallife_family_passage_checkup", 1, null, () =>
            {
                if (c == null)
                {
                    return;
                }
                if (FamilyBridges.Home != null)
                {
                    FamilyBridges.Home.HealthVisit("reallife_family_errand_checkup");
                }
                c.Closeness = Mathf.Min(100f, c.Closeness + 2f);
                FamilyText.Good("reallife_family_checkup_done", Args.Us.Kid(c.Name).With(FamilyText.Age(c.Age)));
            });
        }

        public static void CheckupMissed(Errand errand)
        {
            ChildRecord c = Of(errand);
            if (c == null)
            {
                return;
            }
            if (FamilyState.Together)
            {
                c.Closeness = Mathf.Max(0f, c.Closeness - 1f);
                FamilyText.Message(FamilyPhone.PartnerContact, "reallife_family_checkup_missed", Args.Us.Kid(c.Name));
            }
            else
            {
                Errands.Add(Errands.Checkup, TimeHelper.CurrentDay + 1, 9, 18, errand.Child);   // nobody else to take them: tomorrow, then
            }
        }

        // A birth, a home visit and the day an adopted child comes home stay on the list of errands until they are over, and what
        // one costs and brings is settled in that one moment. A save written in the hours they take (the game's own at 23:00, or
        // its timer's) so holds the whole of it or nothing of it, and one that is cut off half way can be gone to again.
        public static void Birth(Errand errand)
        {
            errand.Number = 1;   // the player is there: should the errand run out first, the birth goes on with them (BirthMissed)
            Deliver(errand);
        }

        private static void Deliver(Errand errand)
        {
            if (!FamilyState.S.Errands.Contains(errand))
            {
                return;   // the child came while this one waited for the player to be free
            }
            FamilyDirector director = FamilyDirector.Instance;
            FamilyPlaces.Unguide();
            Errands.Reset();   // shown again, with its marker, should the night be cut off
            director.Pass("reallife_family_passage_birth", 8, null, () =>
            {
                if (FamilyState.S.Errands.Contains(errand))
                {
                    Born(true);
                }
            });
        }

        // The clinic's bill and the child, with nothing between them.
        private static void Born(bool present)
        {
            int price = FamilyBalance.BirthPrice;
            FamilyTalk.Move(-price, "reallife_transaction_family_clinic");
            FamilyState.MoneyOut(price, 4);
            Arrive(false, 0f, present);
        }

        public static void BirthMissed(Errand errand)
        {
            if (FamilyState.S.PCarrier != 1 && errand.Number == 0)
            {
                Born(false);
                return;
            }
            // The player's own (an ambulance sees to it, wherever they are), or one they were there for when the game was saved.
            // It is still to come, so it is back on the list for the rest of the day, and begins once they are free.
            Errand again = Errands.Add(Errands.Birth, TimeHelper.CurrentDay, TimeHelper.CurrentHour, 24);
            again.Number = 1;
            again.Told = true;
            FamilyDirector.Instance.WhenFree(() => Deliver(again));
        }

        /// <summary>
        /// Finishes a step that a save was cut off in (<see cref="ChildYearRules.CutShort"/>), so that a family never waits for
        /// good for an errand its save does not have. Nothing is charged: such a save has the bill in it already. Run at a load
        /// and by the hour, as the children's option can be switched on later. COST: a comparison while no child is on the way,
        /// else three looks through a short list.
        /// </summary>
        public static void Mend()
        {
            if (!Settings.FamilyChildren || FamilyState.Process == ProcessKind.None)
            {
                return;
            }
            CutStep step = ChildYearRules.CutShort((int)FamilyState.Process, FamilyState.S.PStep, FamilyState.Together, FamilyState.FindErrand(Errands.Birth) != null,
                FamilyState.FindErrand(Errands.HomeVisit) != null, FamilyState.FindErrand(Errands.AdoptMeet) != null);
            if (step == CutStep.None)
            {
                return;
            }
            FamilyDirector.Logger?.Info("Family: a save was written half way through a child's coming (" + step + "); it is finished now, with nothing charged.");
            if (step == CutStep.Birth)
            {
                Arrive(false, 0f, true);
            }
            else if (step == CutStep.HomeVisit)
            {
                Visited();
            }
            else
            {
                Met();
            }
        }

        private static void Arrive(bool adopted, float age, bool present)
        {
            FamilySave s = FamilyState.S;
            if (s.Children.Count >= FamilyBalance.MaxChildren)
            {
                FamilyDirector.Logger?.Warn("Family: a " + (adopted ? "child to adopt" : "baby") + " came with every place taken (" + s.Children.Count
                    + " records); the process is ended with no child.");
                ClearProcess();
                return;
            }
            bool girl = Random.value < 0.5f;
            var child = new ChildRecord
            {
                Girl = girl, Name = PickName(girl), Age = age, Adopted = adopted, ArrivedDay = TimeHelper.CurrentDay,
                Closeness = present ? 65f : 55f, Birthdays = Mathf.FloorToInt(age), LastCheckup = age >= 0.25f ? age : -1f,
                LastPlay = age, LastEvening = age, LastDrawing = age, LastReport = age
            };
            for (int m = 0; m < Milestones.Length; m++)
            {
                if (Milestones[m].Age <= age)
                {
                    child.Seen |= Milestones[m].Bit;   // before they came: not ours to remember
                }
            }
            if (age >= FamilyBalance.SchoolFrom)
            {
                child.School = 1;
            }
            s.Children.Add(child);
            ClearProcess();
            s.NewParentUntil = TimeHelper.CurrentDay + 3;
            Args fill = Args.Us.Kid(child.Name);
            FamilyState.Remember(adopted ? "reallife_family_memory_adopted" : "reallife_family_memory_born", child.Name);
            FamilyModifiers.Add(FamilyModifiers.NewParent);
            FamilyState.Harmony(present ? 10f : -6f);
            Partner.Tell(FamilyEvent.ChildArrived, present ? 8f : -2f, present ? 6f : -4f);
            Relatives.MomGift(Prices.At(250), adopted ? "reallife_family_mom_adopted" : "reallife_family_mom_born", fill);
            Relatives.InLawsSay("reallife_family_inlaws_grandchild");
            FamilyDirector.Logger?.Info($"Family: a child arrived ({(adopted ? "adopted" : "born")}, present {present}); {s.Children.Count} in all.");
            if (!present)
            {
                if (FamilyState.Together)
                {
                    s.BrokenPromises++;
                }
                FamilyText.Message(FamilyPhone.PartnerContact, "reallife_family_birth_missed", fill);
                return;
            }
            _nameTries = 0;
            Naming(child, adopted && age >= 1f);
        }

        // A name, with second thoughts (eight at most); a child who already answers to theirs keeps it.
        private static void Naming(ChildRecord child, bool hasName)
        {
            FamilyDirector director = FamilyDirector.Instance;
            Args fill = Args.Us.Kid(child.Name);
            if (hasName)
            {
                Announce(child);
                director.WhenFree(() => FamilyText.Good("reallife_family_adopt_home", fill.With(FamilyText.Age(child.Age))));
                return;
            }
            director.Ask(child.Adopted ? "reallife_family_name_header_adopted" : "reallife_family_name_header", child.Girl ? "reallife_family_name_body_girl" : "reallife_family_name_body_boy", fill,
                "reallife_family_name_yes", "reallife_family_name_other",
                () =>
                {
                    Announce(child);
                    FamilyText.Good(child.Adopted ? "reallife_family_adopt_home" : "reallife_family_born", Args.Us.Kid(child.Name).With(FamilyText.Age(child.Age)));
                },
                () =>
                {
                    _nameTries++;
                    child.Name = PickName(child.Girl);
                    if (_nameTries >= 8)
                    {
                        Announce(child);
                        FamilyText.Good(child.Adopted ? "reallife_family_adopt_home" : "reallife_family_born", Args.Us.Kid(child.Name).With(FamilyText.Age(child.Age)));
                        return;
                    }
                    Naming(child, false);
                });
        }

        // The child's name is final: a moment of the player's to post about (a birth the player missed is not one).
        private static void Announce(ChildRecord child)
        {
            FamilyBridges.Moment?.Invoke(child.Adopted ? 2 : 1, child.Name);
        }

        private static string PickName(bool girl)
        {
            FamilySave s = FamilyState.S;
            string[] names = girl ? Girls : Boys;
            int start = Random.Range(0, names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[(start + i) % names.Length];
                bool used = name == s.PName;
                for (int c = 0; c < s.Children.Count && !used; c++)
                {
                    used = s.Children[c].Name == name;
                }
                if (!used)
                {
                    return name;
                }
            }
            return names[start];
        }

        private static void ClearProcess()
        {
            FamilySave s = FamilyState.S;
            s.PKind = 0;
            s.PStep = 0;
            s.PDueDay = 0;
            FamilyState.DropErrand(Errands.Scan);
            FamilyState.DropErrand(Errands.BirthClass);
            FamilyState.DropErrand(Errands.Birth);
            FamilyState.DropErrand(Errands.AdoptFile);
            FamilyState.DropErrand(Errands.HomeVisit);
            FamilyState.DropErrand(Errands.AdoptMeet);
        }

        public static void AdoptFile(Errand errand)
        {
            FamilySave s = FamilyState.S;
            if (!FamilyTalk.Pay(FamilyBalance.AdoptionFee, "reallife_transaction_family_adoption"))
            {
                return;
            }
            FamilyState.MoneyOut(FamilyBalance.AdoptionFee, 4);
            s.Errands.Remove(errand);
            Filed();
            FamilyText.Good("reallife_family_adopt_filed", Args.Us.On(FamilyText.When(FamilyState.FindErrand(Errands.HomeVisit).Day)));
        }

        private static void Filed()
        {
            FamilySave s = FamilyState.S;
            int day = TimeHelper.CurrentDay;
            int length = ChildYearRules.Span(FamilyBalance.AdoptionYears, DaysPerYear);
            s.PStep = 1;
            s.PStartDay = day;
            s.PDueDay = day + length;
            Errands.Add(Errands.HomeVisit, day + Mathf.Max(2, length / 3), 10, 19);
        }

        public static void HomeVisit(Errand errand)
        {
            FamilyDirector director = FamilyDirector.Instance;
            director.Pass("reallife_family_passage_home_visit", 1, null, () =>
            {
                if (FamilyState.S.Errands.Remove(errand))
                {
                    Visited();
                }
            });
        }

        private static void Visited()
        {
            FamilyState.S.PStep = 2;
            HomeLife.Shared(3f);
            FamilyText.Good("reallife_family_adopt_visit_done", Args.Us);
        }

        public static void HomeVisitMissed(Errand errand)
        {
            FamilySave s = FamilyState.S;
            int day = TimeHelper.CurrentDay + 2;
            s.PDueDay += 2;
            Errands.Add(Errands.HomeVisit, day, 10, 19);
            FamilyText.Message(FamilyPhone.FamilyContact, "reallife_family_adopt_visit_moved", Args.Us.On(FamilyText.When(day)));
        }

        public static void AdoptArrive(Errand errand)
        {
            FamilyDirector director = FamilyDirector.Instance;
            FamilyPlaces.Unguide();
            Errands.Reset();
            director.Pass("reallife_family_passage_adopt", 3, null, () =>
            {
                if (FamilyState.S.Errands.Contains(errand))
                {
                    Met();
                }
            });
        }

        // The child comes home, as old as was asked for.
        private static void Met()
        {
            int asked = FamilyState.S.PAdoptAge;
            Arrive(true, asked == 0 ? 0.3f : asked == 1 ? 2f : 6f, true);
        }

        public static void AdoptMeetMissed(Errand errand)
        {
            FamilySave s = FamilyState.S;
            int day = TimeHelper.CurrentDay + 1;
            s.PDueDay = day;
            Errands.Add(Errands.AdoptMeet, day, 9, 18);
            FamilyText.Message(FamilyPhone.FamilyContact, "reallife_family_adopt_meet_moved", Args.Us.On(FamilyText.When(day)));
        }
    }
}

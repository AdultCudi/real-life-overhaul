using System;
using System.Collections.Generic;
using Dialogs;
using Entities;
using Helpers;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Family
{
    /// <summary>
    /// Days out with a child, the offer: the Family contact's "take them out" line, the pages of what the child's age and the city allow (one kind at a time, "Something
    /// else" for the next), and arming the one chosen as an errand. COST: none per frame; the places are looked up when a page is built or a kind is chosen.
    /// </summary>
    internal static partial class Outings
    {
        // Where a kind of day out is done: a point (golf, fishing, a landmark) with its name's text key, or a building found by its kind (a cinema, a restaurant).
        private struct Spot
        {
            public string Name;
            public string Tag;
            public Vector3 At;
            public bool Positioned;
            public int Cost;
        }

        private static int _testKind;

        /// <summary>The Family contact's line: the child is old enough, at home, and no day out is armed yet.</summary>
        public static bool CanOffer(int child)
        {
            FamilySave s = FamilyState.S;
            if (!Settings.FamilyOutings || !Settings.FamilyChildren || child < 0 || child >= s.Children.Count || Armed() != null)
            {
                return false;
            }
            ChildRecord c = s.Children[child];
            return !c.Grown && !c.Away && OutingRules.AnyEligible(c.Age);
        }

        /// <summary>Where a kind is, or false. Golf, fishing and the sights are answered by Leisure (through the bridge), a film by the nearest cinema, a treat by the nearest restaurant.</summary>
        private static bool Resolve(string kind, int skip, out Spot spot)
        {
            spot = default;
            IOutingsBridge bridge = FamilyBridges.Outings;
            Vector3 from = PlayerHelper.GetCityPosition();
            if (kind == OutingRules.Golf || kind == OutingRules.Fish || kind == OutingRules.Sights)
            {
                if (bridge == null || !bridge.Allowed(kind) || !bridge.Place(kind, from, skip, out Vector3 at, out string tag) || string.IsNullOrEmpty(tag))
                {
                    return false;
                }
                spot.At = at;
                spot.Tag = tag;
                spot.Positioned = true;
                spot.Name = FamilyText.T(tag);
                spot.Cost = kind == OutingRules.Golf ? bridge.GolfFee : 0;
                return true;
            }
            if (kind == OutingRules.Film)
            {
                if (bridge == null || !bridge.Allowed(kind) || !FamilyPlaces.Nearest(FamilyPlaces.Cinema, from, out Venue cinema))
                {
                    return false;
                }
                spot.Name = cinema.Name;
                return true;
            }
            if (kind == OutingRules.Treat && FamilyPlaces.Nearest(FamilyPlaces.Restaurant, from, out Venue table))
            {
                spot.Name = table.Name;
                spot.Cost = FamilyBalance.OutingTreat;
                return true;
            }
            return false;
        }

        // The kinds this child's age allows and the city has a place for, in the offer's order.
        private static List<string> Pages(ChildRecord c)
        {
            var kinds = new List<string>(OutingRules.Kinds.Length);
            for (int i = 0; i < OutingRules.Kinds.Length; i++)
            {
                string kind = OutingRules.Kinds[i];
                if (OutingRules.Eligible(kind, c.Age) && Resolve(kind, 0, out _))
                {
                    kinds.Add(kind);
                }
            }
            return kinds;
        }

        /// <summary>One page of the offer: what the kind is, where, what it costs and what the player does; "Plan it" arms it, "Something else" shows the next.</summary>
        public static DialogEntry Offer(int child, int page)
        {
            FamilySave s = FamilyState.S;
            if (!Settings.FamilyOutings)
            {
                return FamilyTalk.Close("reallife_family_outing_off");
            }
            if (!CanOffer(child))
            {
                return FamilyTalk.Close("reallife_family_menu_nothing");
            }
            ChildRecord c = s.Children[child];
            Args kid = Args.Us.Kid(c.Name);
            List<string> kinds = Pages(c);
            if (kinds.Count == 0)
            {
                return FamilyTalk.Close("reallife_family_outing_nothing", kid);
            }
            int n = kinds.Count;
            int p = Math.Max(0, page);
            string kind = kinds[(c.Outings + p) % n];   // the first page moves on with each day out, so it is not always the same one
            int round = p / n;                          // a full turn of the pages later, the sights show the next landmark
            if (!Resolve(kind, round, out Spot spot))
            {
                return FamilyTalk.Close("reallife_family_outing_nothing", kid);
            }
            Args a = kid.At(spot.Name).Cost(spot.Cost);
            bool more = n > 1 || kind == OutingRules.Sights;
            Func<DialogEntry> other = more ? (Func<DialogEntry>)(() => Offer(child, p + 1)) : () => FamilyPhone.FamilyMenu(0);
            string otherKey = more ? "reallife_family_plan_other" : "reallife_family_menu_back";
            if (kind == OutingRules.Golf && !OutingsGame.HamptonsHouse())
            {
                return n > 1 ? FamilyTalk.Either(FamilyText.Say("reallife_family_outing_golf_house", a), "reallife_family_plan_other", () => Offer(child, p + 1),
                    "reallife_family_menu_back", () => FamilyPhone.FamilyMenu(0)) : FamilyTalk.Close("reallife_family_outing_golf_house", a);
            }
            DialogEntry offer = FamilyTalk.Either(FamilyText.Say(OfferKey(kind), a), "reallife_family_outing_go", () => Arm(child, kind, round), otherKey, other);
            return kind == OutingRules.Treat
                ? offer.Pays(DialogButton.Confirm, "reallife_ui_dialog_cost_on_the_day", "amount", FamilyText.Money(spot.Cost))   // paid at the door
                : offer;
        }

        private static DialogEntry Arm(int child, string kind, int round)
        {
            FamilySave s = FamilyState.S;
            if (!CanOffer(child))
            {
                return FamilyTalk.Close("reallife_family_menu_nothing");
            }
            ChildRecord c = s.Children[child];
            Args kid = Args.Us.Kid(c.Name);
            int today = TimeHelper.CurrentDay;
            OutingRules.Window(kind, TimeHelper.CurrentHour, out int offset, out int from, out int to);
            if (OutingRules.WindowAway(Children.AwayThisWeekend, today, offset))
            {
                return FamilyTalk.Close("reallife_family_outing_away", kid);   // the day itself, or the day the window opens on, is a weekend with the other parent
            }
            if (!Resolve(kind, round, out Spot spot))
            {
                return FamilyTalk.Close("reallife_family_outing_nothing", kid);
            }
            if (kind == OutingRules.Golf && !OutingsGame.HamptonsHouse())
            {
                return FamilyTalk.Close("reallife_family_outing_golf_house", kid.At(spot.Name).Cost(spot.Cost));
            }
            Errand e = Place(kind, child, today + offset, from, to, spot);
            FamilyDirector.Logger?.Info("Family: a day out is planned (" + kind + ") for " + c.Name + ".");
            if (Meta.Dev.Verbose)
            {
                FamilyDirector.Logger?.Info("Family check (outing): " + kind + " planned for " + c.Name + " at " + spot.Name + ", window day " + e.Day + " " + from + ":00 to " + to + ":00"
                    + (kind == OutingRules.Golf ? ", offered because a Hamptons house is held" : string.Empty) + ": PASS.");
            }
            return FamilyTalk.Close("reallife_family_outing_set", kid.At(spot.Name).With(Errands.PlannerTitle(e)).On(FamilyText.When(e.Day)).Count(to));
        }

        // The errand of a day out, with a place of its own when the kind has a point.
        private static Errand Place(string kind, int child, int day, int from, int to, Spot spot)
        {
            Errand e = Errands.Add(kind, day, from, to, child);
            if (spot.Positioned)
            {
                e.X = spot.At.x;
                e.Y = spot.At.y;
                e.Z = spot.At.z;
                e.Tag = spot.Tag;
            }
            return e;
        }

        /// <summary>The armed day out taken back, with the marker.</summary>
        public static DialogEntry CallOff(int child)
        {
            Errand e = Armed();
            ChildRecord c = e != null && e.Child == child ? Of(e) : null;
            if (c == null)
            {
                return FamilyTalk.Close("reallife_family_menu_nothing");
            }
            FamilyState.S.Errands.Remove(e);
            FamilyPlaces.Unguide();
            _golfMode = 0;
            _golfCounted = false;
            return FamilyTalk.Close("reallife_family_outing_off_done", Args.Us.Kid(c.Name));
        }

        /// <summary>What is armed, for the menu's line: "Golf with Mia". Empty with nothing armed.</summary>
        public static string Describe()
        {
            Errand e = Armed();
            return e == null ? string.Empty : Errands.PlannerTitle(e) ?? string.Empty;
        }

        /// <summary>The page's line about a child's days out; null for a child under three, one grown, or with the option off.</summary>
        public static string PageLine(ChildRecord c)
        {
            if (!Settings.FamilyOutings || c == null || c.Grown || c.Age < OutingRules.AgeLeast)
            {
                return null;
            }
            Args a = Args.Us.Kid(c.Name);
            if (c.Outings <= 0)
            {
                return FamilyText.T("reallife_family_page_outings_none", a);
            }
            int since = OutingRules.Since(c.LastOuting, TimeHelper.CurrentDay);
            a.N = c.Outings.ToString(System.Globalization.CultureInfo.InvariantCulture);
            a.Text = since < 0 ? string.Empty : since == 0 ? FamilyText.T("reallife_family_page_outings_today") : since == 1 ? FamilyText.T("reallife_family_page_outings_yesterday")
                : FamilyText.T("reallife_family_page_outings_ago", new Args { N = since.ToString(System.Globalization.CultureInfo.InvariantCulture) });
            return FamilyText.T(since < 0 ? "reallife_family_page_outings_count" : "reallife_family_page_outings", a);
        }

        private static string OfferKey(string kind)
        {
            switch (kind)
            {
                case OutingRules.Golf: return "reallife_family_outing_offer_golf";
                case OutingRules.Fish: return "reallife_family_outing_offer_fish";
                case OutingRules.Sights: return "reallife_family_outing_offer_sights";
                case OutingRules.Film: return "reallife_family_outing_offer_film";
                default: return "reallife_family_outing_offer_treat";
            }
        }

        // ---------------------------------------------------------------- the tests (FamilyDirector.OutingTests)

        /// <summary>The first child at home, whatever their age.</summary>
        internal static ChildRecord TestChild(out int index)
        {
            FamilySave s = FamilyState.S;
            for (int i = 0; i < s.Children.Count; i++)
            {
                if (!s.Children[i].Grown && !s.Children[i].Away)
                {
                    index = i;
                    return s.Children[i];
                }
            }
            index = -1;
            return null;
        }

        /// <summary>
        /// Arms the next kind in turn that the city has a place for, for the first child at home: ignoring the child's age, the Hamptons gate and the hour (it is
        /// open until midnight today). Returns the child and the errand, or null with no place for any kind.
        /// </summary>
        internal static Errand TestArm(int child, out string where)
        {
            where = null;
            Errand old = Armed();
            if (old != null)
            {
                FamilyState.S.Errands.Remove(old);
                FamilyPlaces.Unguide();
            }
            for (int tried = 0; tried < OutingRules.Kinds.Length; tried++)
            {
                string kind = OutingRules.Kinds[_testKind++ % OutingRules.Kinds.Length];
                if (!Resolve(kind, 0, out Spot spot))
                {
                    continue;
                }
                where = spot.Name;
                return Place(kind, child, TimeHelper.CurrentDay, TimeHelper.CurrentHour, 24, spot);
            }
            return null;
        }

        /// <summary>Finishes the armed day out as a played one: the credit, the memory and the notice, as if it had been done.</summary>
        internal static bool TestFinish()
        {
            Errand e = Armed();
            ChildRecord c = Of(e);
            if (c == null)
            {
                return false;
            }
            FamilyState.S.Errands.Remove(e);
            FamilyPlaces.Unguide();
            Finish(c, e.Kind, 2);
            return true;
        }
    }
}

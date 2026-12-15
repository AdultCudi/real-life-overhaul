using System.Globalization;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Parties
{
    /// <summary>
    /// Parties' and company events' entry in the mod's feature list: their option, their save line, their tests and the Guide
    /// page's figures, each {name} filled from the catalogue when the page opens. Called once when the list is built.
    /// </summary>
    public static class PartyGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Register()
        {
            Features.Add("parties", "reallife_meta_title_parties")
                .About("reallife_guide_parties_about").Help("reallife_guide_parties")
                .Owns(Settings.LivingPartiesId)
                .Data(PartyStore.Key)
                .Test("reallife_party_test_invite", "reallife_party_test_now", "reallife_party_test_round")
                .Cleanup(() => PartyDirector.Instance?.Release(), 0)
                .ResetData(() => PartyDirector.Instance?.Forget())
                .Fact("party_lead", () => Whole(PartyCatalogue.LeadHours))
                .Fact("party_ahead", () => Whole(PartyCatalogue.AheadDays))
                .Fact("party_early", () => Whole(PartyCatalogue.EarlyMinutes))
                .Fact("party_late", () => Whole(PartyCatalogue.LateMinutes))
                .Fact("party_missed", () => Whole(PartyCatalogue.MissedMinutes))
                .Fact("party_window", () => Whole(PartyCatalogue.WindowDays))
                .Fact("party_ceiling", () => Whole((int)PartyCatalogue.Ceiling))
                .Fact("party_refund_early", () => Whole(PartyCatalogue.RefundEarly) + "%")
                .Fact("party_refund_late", () => Whole(PartyCatalogue.RefundLate) + "%")
                .Fact("party_invite_gap", () => Whole(PartyCatalogue.InviteGapDays))
                .Fact("party_staff_window", () => Whole(PartyCatalogue.StaffWindowDays))
                .Fact("party_staff_mood", () => Whole((int)PartyCatalogue.CapMood))
                .Fact("party_staff_standing", () => Whole(PartyCatalogue.CapStanding))
                .Fact("party_staff_gap", () => Whole(PartyCatalogue.EventGapDays))
                .Fact("party_underpaid", () => Whole(PartyCatalogue.UnderpaidShare) + "%");
            AddPaid(Features.Add("parties_paid", "reallife_meta_title_parties_paid")
                .About("reallife_guide_party_paid_about").Help("reallife_guide_party_paid")
                .Owns(Settings.WealthPartyId)
                .Test("reallife_party_test_paid"));
        }

        // The page for paying people to come: its figures are the catalogue's, read when the page opens.
        private static void AddPaid(Feature feature)
        {
            feature
                .Fact("party_fee_small", () => Guide.Money(PartyCatalogue.PayFee[1]))
                .Fact("party_fee_well", () => Guide.Money(PartyCatalogue.PayFee[2]))
                .Fact("party_fee_lot", () => Guide.Money(PartyCatalogue.PayFee[3]))
                .Fact("party_table_fee", () => Guide.Money(PartyCatalogue.TableFee))
                .Fact("party_table_quality", () => Whole(PartyCatalogue.TableQuality))
                .Fact("party_extras_most", () => Whole(PartyCatalogue.ExtrasMost))
                .Fact("party_found_from", () => Whole(PartyCatalogue.FoundFrom))
                .Fact("party_found_chance", () => Whole(PartyCatalogue.FoundChance / 10) + "%")
                .Fact("party_adult_age", () => Whole(PartyCatalogue.PayAge))
                .Fact("party_good_from", () => Whole(PartyCatalogue.GoodFrom));
        }

        private static string Whole(int value) => value.ToString(Inv);
    }
}

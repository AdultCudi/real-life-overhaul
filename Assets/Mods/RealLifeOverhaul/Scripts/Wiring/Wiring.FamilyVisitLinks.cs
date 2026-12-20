using System;
using RealLifeOverhaul.Family;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// A day at the player's own office with the children, a desk session (Family/Outings.Office, OutingRules.OfficeId): click the owner's desk, choose what to show the
        /// children, sit the minutes with the game's own skip and fast forward, and every child at home of five or over grows closer. It is a quiet kind, so no manager
        /// holds it and no desk is marked or reminded of it. In the sessions' registry while family life and its days out run (FamilyBridges.OfficeVisit, told by the family
        /// director's tick), taken out when they stop. Nothing per frame: a click or a panel.
        /// </summary>
        public static class FamilyVisitLinks
        {
            // The offices of the other kinds, and the player's headquarters and law firms: where an owner's desk is a real one. The game's marketing and recruitment
            // agencies are special services (suitableBuildingType special, no allowplayercreation tag): the player can neither found nor rent one, so they are not listed.
            private static readonly string[] Offices =
            {
                TechTypes.SoftwareStudio, TechTypes.GameStudio, TechTypes.Consultancy, TechTypes.Security, TechTypes.AiLab, FirmsGame.WebAgency, FirmsGame.GraphicDesigner,
                "ba:businesstype_headquarters", "ba:businesstype_lawfirm", TechTypes.SupportCompany
            };

            private static SessionDef _kind;

            internal static void Connect()
            {
                _kind = Kind();
                FamilyBridges.OfficeVisit = Hold;
            }

            internal static void Disconnect()
            {
                Hold(false);
                FamilyBridges.OfficeVisit = null;
                _kind = null;
            }

            // Listed while days out run, taken out when they stop: no desk offers a day nobody can hold.
            private static void Hold(bool on)
            {
                try
                {
                    if (on && _kind != null)
                    {
                        if (SessionRegistry.Find(OutingRules.OfficeId) == null)
                        {
                            SessionRegistry.Add(_kind);
                        }
                    }
                    else
                    {
                        SessionRegistry.Remove(OutingRules.OfficeId);
                    }
                }
                catch (Exception e)
                {
                    Fault("FamilyVisitLinks.Hold", e);
                }
            }

            // a choice by its whole key (its trade-off is the key and "_trade"), and the minutes the way adds
            private static SessionChoice C(string key, int way) => new SessionChoice { NameKey = key, TradeKey = key + "_trade", Minutes = OutingRules.OfficeExtraMinutes(way) };

            internal static SessionDef Kind()
            {
                return new SessionDef
                {
                    Id = OutingRules.OfficeId,
                    TitleKey = "reallife_family_visit_title",
                    AboutKey = "reallife_family_visit_about",
                    Types = Offices,
                    EveryDays = 1,
                    Hour = 10,
                    BaseMinutes = OutingRules.OfficeBase,
                    Delegable = false,
                    OwnDesk = true,
                    DesksLeast = 1,
                    Quiet = true,
                    Steps = new[]
                    {
                        new SessionStep
                        {
                            TitleKey = "reallife_family_visit_step",
                            Choices = new[]
                            {
                                C("reallife_family_visit_round", OutingRules.OfficeRound), C("reallife_family_visit_lunch", OutingRules.OfficeLunch),
                                C("reallife_family_visit_desk", OutingRules.OfficeDesk)
                            }
                        }
                    },
                    Blocked = ask => FamilyApi.OfficeBlock(),
                    Refuses = (ask, choices) => FamilyApi.OfficeCannotPay(choices != null && choices.Length > 0 ? choices[0] : OutingRules.OfficeRound),
                    Pick = (ask, step) => OutingRules.OfficeRound,
                    Subject = ask => FamilyApi.OfficeNames(),
                    Apply = Apply
                };
            }

            private static SessionOutcome Apply(SessionAsk ask, int[] choices)
            {
                int way = choices != null && choices.Length > 0 ? choices[0] : OutingRules.OfficeRound;
                OfficeResult r = FamilyApi.OfficeDay(way, ask.Name, ask.Day);
                if (r.Credited <= 0 || string.IsNullOrEmpty(r.Key))
                {
                    return new SessionOutcome
                    {
                        Done = false,
                        Key = r.Refusal ?? "reallife_family_visit_off",
                        Pairs = r.Lunch > 0 ? new[] { "amount", FamilyText.Money(r.Lunch) } : null
                    };
                }
                return new SessionOutcome
                {
                    Done = true,
                    Key = r.Key,
                    Pairs = new[] { "children", r.Names, "business", ask.Name, "figures", r.Figures, "lunch", FamilyText.Money(r.Lunch) },
                    A = r.Credited,
                    B = 0,
                    Days = 0
                };
            }
        }
    }
}

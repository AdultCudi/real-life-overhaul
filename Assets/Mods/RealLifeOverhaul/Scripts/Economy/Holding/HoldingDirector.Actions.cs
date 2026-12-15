using System;
using Localizor;
using UI.Notification;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>What the Group app's buttons do: each is the director's own call, said in a notice, so a page can only reach what the rules allow.</summary>
    public sealed partial class HoldingDirector
    {
        /// <summary>Asks a subsidiary to switch into the pool or out of it; the switch is made at the next morning. Says so in a notice.</summary>
        public bool SetPool(string place, bool on)
        {
            if (!_running || _file == null || Save == null || !_file.Signed)
            {
                return false;
            }
            HoldingSub s = _file.Sub(place);
            string name = s != null && s.Name.Length > 0 ? s.Name : HoldingGame.AddressWords(place);
            if (HoldingGame.InSession)
            {
                HoldingGame.Tell(NotificationType.Warning, "reallife_hold_why_session", null);
                return false;
            }
            int day = Save.Day;
            bool was = s != null && s.Pending >= 0;
            PoolAnswer a = HoldingRules.RequestPool(_file, place, on, day);
            switch (a)
            {
                case PoolAnswer.Ok:
                    if (was)
                    {
                        HoldingGame.Tell(NotificationType.Info, "reallife_hold_note_pool_cancelled", HoldingGame.Data("name", name));
                    }
                    else
                    {
                        HoldingGame.Tell(NotificationType.Info, on ? "reallife_hold_note_pool_in" : "reallife_hold_note_pool_out",
                            HoldingGame.Data("name", name, "days", Num(HoldingCatalogue.PoolRestDays)));
                    }
                    Changed();
                    return true;
                case PoolAnswer.Rest:
                    HoldingGame.Tell(NotificationType.Warning, "reallife_hold_note_pool_rest", HoldingGame.Data("name", name, "days", Num(HoldingRules.RestLeft(s, day))));
                    return false;
                case PoolAnswer.Same:
                    HoldingGame.Tell(NotificationType.Info, on ? "reallife_hold_note_pool_already_in" : "reallife_hold_note_pool_already_out", HoldingGame.Data("name", name));
                    return false;
                case PoolAnswer.NotSeated:
                    HoldingGame.Tell(NotificationType.Warning, "reallife_hold_why_seat", null);
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>Sets the game's destination marker on the building at a place and says where it points.</summary>
        public bool GoTo(string place, string name)
        {
            bool set = !string.IsNullOrEmpty(place) && HoldingGame.Route(place);
            string words = string.IsNullOrEmpty(name) ? HoldingGame.AddressWords(place) : name;
            HoldingGame.Tell(set ? NotificationType.Info : NotificationType.Warning, set ? "reallife_hold_note_route" : "reallife_hold_note_no_route", HoldingGame.Data("name", words));
            return set;
        }

        /// <summary>The destination marker to the HQ where the paper is signed: the group's own, or the HQ the paper names, or the best one.</summary>
        public bool GoToHq()
        {
            if (!_running || Save == null)
            {
                return false;
            }
            ReadGame(Save.Day);
            string place = _file != null && _file.Signed && _file.State == GroupState.Seated ? _file.HqPlace : _file != null && _file.Draft.Any && HqAt(_file.Draft.Target) != null
                ? _file.Draft.Target : BestHq() != null ? BestHq().Place : null;
            if (place == null)
            {
                HoldingGame.Tell(NotificationType.Warning, "reallife_hold_note_no_hq", null);
                return false;
            }
            return GoTo(place, HqNameOf(place));
        }
    }

    /// <summary>The Group app's buttons for both interfaces: a question where the player could lose something, then the director's own call.</summary>
    public static class HoldingActions
    {
        public static void Draft()
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d == null)
            {
                return;
            }
            if (d.File != null && d.File.Draft.Any)
            {
                Ask("reallife_hold_confirm_draft_title", "reallife_hold_confirm_draft", new { what = HoldingView.DraftWhat(d.FactsOf(), HoldingText.Words) }, () => d.DraftIncorporate(out _), false);
                return;
            }
            d.DraftIncorporate(out _);
        }

        public static void Reseat()
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d != null)
            {
                d.DraftReseat(out _);
            }
        }

        public static void Discard()
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d != null && d.File != null && d.File.Draft.Any)
            {
                Ask("reallife_hold_confirm_discard_title", "reallife_hold_confirm_discard", new { what = HoldingView.DraftWhat(d.FactsOf(), HoldingText.Words) }, d.DiscardDraft, true);
            }
        }

        /// <summary>Drafts a deal another feature listed on the Deals page (asks first when a paper is in the tray already).</summary>
        public static void DraftTarget(HoldingTarget target)
        {
            HoldingDirector d = HoldingDirector.Instance;
            bool own = target != null && (target.Kind == (int)DraftKind.BuyBusiness || target.Kind == (int)DraftKind.BuyStartup);   // the group's own purchases: a rival's business, a startup
            if (d == null || target == null || (!own && HoldingBridges.Draft == null))
            {
                return;
            }
            Func<bool> make = own ? (Func<bool>)(() => d.DraftPurchase(target)) : () => HoldingBridges.Draft(target);
            if (d.File != null && d.File.Draft.Any)
            {
                Ask("reallife_hold_confirm_draft_title", "reallife_hold_confirm_draft", new { what = HoldingView.DraftWhat(d.FactsOf(), HoldingText.Words) }, () => make(), false);
                return;
            }
            make();
        }

        /// <summary>Changes how the purchase on the paper joins the group: kept apart, or merged straight into the next company or firm that can take it.</summary>
        public static void CycleJoin()
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d != null)
            {
                d.CycleJoin();
            }
        }

        /// <summary>Drafts the merger of two companies (asks first when a paper is in the tray).</summary>
        public static void DraftMerge(int a, int b)
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d == null)
            {
                return;
            }
            if (d.File != null && d.File.Draft.Any)
            {
                Ask("reallife_hold_confirm_draft_title", "reallife_hold_confirm_draft", new { what = HoldingView.DraftWhat(d.FactsOf(), HoldingText.Words) }, () => d.DraftMerge(a, b, out _), false);
                return;
            }
            d.DraftMerge(a, b, out _);
        }

        /// <summary>Drafts the demerger of a merged company (asks first when a paper is in the tray).</summary>
        public static void DraftDemerge(int entity)
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d == null)
            {
                return;
            }
            if (d.File != null && d.File.Draft.Any)
            {
                object what = new { what = HoldingView.DraftWhat(d.FactsOf(), HoldingText.Words) };
                Ask("reallife_hold_confirm_draft_title", "reallife_hold_confirm_draft", what, () => d.DraftDemerge(entity, out _), false);
                return;
            }
            d.DraftDemerge(entity, out _);
        }

        public static void Pool(string place, bool on)
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d != null)
            {
                d.SetPool(place, on);
            }
        }

        public static void Go(string place, string name)
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d != null)
            {
                d.GoTo(place, name);
            }
        }

        public static void GoHq()
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d != null)
            {
                d.GoToHq();
            }
        }

        private static void Ask(string titleKey, string bodyKey, object data, Action yes, bool negative)
        {
            GameConfirm.Show(titleKey.Localize(), bodyKey.Localize(data), Guard.Wrap(yes), null, null, null, false, negative);
        }
    }
}

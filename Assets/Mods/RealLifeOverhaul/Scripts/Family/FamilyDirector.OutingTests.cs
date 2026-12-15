using UI.Notification;

namespace RealLifeOverhaul.Family
{
    /// <summary>FamilyDirector's part for the options page's days out test buttons: each works when pressed or says why not in a notice.</summary>
    public sealed partial class FamilyDirector
    {
        /// <summary>Arms the next kind of day out in turn for the first child at home, ignoring age, the Hamptons gate and the hour: it is open until midnight.</summary>
        public void TestOuting()
        {
            if (!TestReady("Family day out", false, false))
            {
                return;
            }
            Guarded(() =>
            {
                if (!Settings.FamilyOutings)
                {
                    Refuse("Family day out", "reallife_family_outing_off");
                    return;
                }
                ChildRecord c = Outings.TestChild(out int index);
                if (c == null)
                {
                    Refuse("Family day out", "reallife_family_outing_no_child");
                    return;
                }
                Errand e = Outings.TestArm(index, out string where);
                if (e == null)
                {
                    Refuse("Family day out", "reallife_family_test_outing_noplace");
                    return;
                }
                FamilyText.Toast(NotificationType.Info, "reallife_family_test_outing_set", Args.Us.Kid(c.Name).With(Errands.PlannerTitle(e) ?? e.Kind).At(where));
            });
        }

        /// <summary>The armed day out is done now as a played one: the closeness, the memory, the Family page's count and the notice.</summary>
        public void TestOutingDone()
        {
            if (!TestReady("Family day out done", false, false))
            {
                return;
            }
            Guarded(() =>
            {
                if (!Settings.FamilyOutings)
                {
                    Refuse("Family day out done", "reallife_family_outing_off");
                    return;
                }
                if (!Outings.TestFinish())
                {
                    Refuse("Family day out done", "reallife_family_test_outing_none");
                }
            });
        }
    }
}

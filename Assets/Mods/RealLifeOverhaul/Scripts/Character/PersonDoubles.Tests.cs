using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Helpers;
using RealLifeOverhaul.Gfx;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Options, Tests: what each person drawn in detail costs on this computer, where the player stands. Seven windows of two
    /// seconds with everybody in the simple and in the detailed model in turn, so that a drift of the rest of the picture cancels
    /// out; the engine's own frame timing read in each (PerfSampler); one line in Player.log against the budgets of
    /// <see cref="PersonDoubleRules"/>, and a notice with the two figures. The sums are the picture tests' (GraphicsRules), whose
    /// own measurement changes the picture meanwhile: both at once end with pairs that disagree, which the line and the notice then say.
    ///
    /// Cost: nothing until the button is pressed; then a look four times a second, and the sampler, which allocates nothing.
    /// </summary>
    public sealed partial class PersonDoubles
    {
        private const string Test = "Detailed people";
        private const float ArmSeconds = 2f;      // seconds with no menu up before it begins
        private const float ArmMost = 90f;        // seconds it waits for that before it gives up
        private const float LookSeconds = 0.25f;  // seconds between two looks at whether it can go on
        private const float MostMove = 1f;        // metres the player may move before the picture is another one
        private const float NoticeSeconds = 10f;
        private const int Windows = GraphicsRules.CostPairs * 2 + 1;

        private PerfSampler _sampler;
        private Coroutine _measuring;

        /// <summary>Options, Tests: measures what each person drawn in detail here adds to a frame. A second press stops it.</summary>
        internal static void TestCost()
        {
            if (Instance == null)
            {
                TestRefusals.Tell(Logger, Test, TestRefusal.NotLoaded);
                return;
            }
            Instance.StartCost();
        }

        private void StartCost()
        {
            if (_measuring != null)
            {
                StopCoroutine(_measuring);
                EndCost("a second press", "reallife_people_cost_stopped");
            }
            else if (!Settings.CharacterHighDetailPeople || _down || _made == 0)
            {
                TestRefusals.TellKey(Logger, Test, "reallife_people_cost_nobody", Describe());
            }
            else
            {
                Notice("reallife_people_cost_armed", null);
                _measuring = StartCoroutine(Guard.Routine(MeasureCost()));
            }
        }

        private IEnumerator MeasureCost()
        {
            try
            {
                foreach (object step in CostSteps())
                {
                    yield return step;
                }
            }
            finally
            {
                // Its own end has been through EndCost; a fault ends here: everybody as the option has them, whatever happened.
                _held = false;
                _measuring = null;
                CloseSampler();
            }
        }

        private IEnumerable CostSteps()
        {
            var look = new WaitForSecondsRealtime(LookSeconds);
            var settle = new WaitForSecondsRealtime(GraphicsRules.CostSettleSeconds);
            // The button is on the options page: it begins once the game has run with no menu up for two seconds.
            for (float clear = 0f, waited = 0f; clear < ArmSeconds; waited += LookSeconds)
            {
                yield return look;
                clear = Obstacle() == null ? clear + LookSeconds : 0f;
                if (waited > ArmMost)
                {
                    EndCost("the menus stayed open", "reallife_people_cost_stopped");
                    yield break;
                }
            }
            int people = Near();
            if (people == 0)
            {
                EndCost("nobody is drawn in detail here; " + Describe(), "reallife_people_cost_nobody");
                yield break;
            }
            if (_sampler == null)
            {
                _sampler = gameObject.AddComponent<PerfSampler>();   // off outside a window: no cost a frame
            }
            float[] main = new float[Windows], render = new float[Windows], card = new float[Windows];
            bool timed = true, cardTimed = true;
            Vector3 stood = PlayerHelper.GetPosition();
            for (int w = 0; w < Windows; w++)
            {
                _held = (w & 1) == 0;   // the simple model, the detailed one, the simple one again...
                yield return settle;
                string stopped = Changed(people, stood);
                _sampler.Open();
                for (float t = 0f; t < GraphicsRules.CostWindowSeconds && stopped == null; t += LookSeconds)
                {
                    yield return look;
                    stopped = Changed(people, stood);
                }
                PerfWindow window = _sampler.Close();
                if (stopped != null)
                {
                    EndCost(stopped, "reallife_people_cost_stopped");
                    yield break;
                }
                main[w] = window.MainMs;
                render[w] = window.RenderMs;
                card[w] = window.GpuMs;
                timed &= window.TimedFrames > 0 && window.MainMs > 0f;
                cardTimed &= window.TimedFrames > 0 && window.GpuMs > 0f;
            }
            CostDone(people, main, render, card, timed, cardTimed);
        }

        // The line and the notice. What one person adds is what all of them add, shared among them.
        private void CostDone(int people, float[] main, float[] render, float[] card, bool timed, bool cardTimed)
        {
            _held = false;
            float ofMain = GraphicsRules.Added(main, GraphicsRules.CostPairs) / people, ofCard = GraphicsRules.Added(card, GraphicsRules.CostPairs) / people;
            int mainVerdict = !timed ? GraphicsRules.NotJudged
                : GraphicsRules.CostVerdict(ofMain, GraphicsRules.Spread(main, GraphicsRules.CostPairs) / people, PersonDoubleRules.MainBudgetMs);
            int cardVerdict = !cardTimed ? GraphicsRules.NotJudged
                : GraphicsRules.CostVerdict(ofCard, GraphicsRules.Spread(card, GraphicsRules.CostPairs) / people, PersonDoubleRules.CardBudgetMs);
            var line = new StringBuilder(360);
            line.Append("Detailed people check (cost): ").Append(people).Append(" drawn: a person ").Append(Figure(ofMain)).Append(" ms main thread (pairs");
            Pairs(line, main, people);
            line.Append("), ").Append(Figure(GraphicsRules.Added(render, GraphicsRules.CostPairs) / people)).Append(" render thread, ");
            if (cardTimed)
            {
                line.Append(Figure(ofCard)).Append(" graphics card (pairs");
                Pairs(line, card, people);
                line.Append("; its frame without them ").Append(card[0].ToString("0.00", CultureInfo.InvariantCulture)).Append(" ms)");
            }
            else
            {
                line.Append("no time from the engine for the graphics card");
            }
            line.Append(", budget ").Append(PersonDoubleRules.MainBudgetMs.ToString("0.00", CultureInfo.InvariantCulture)).Append(" main thread and ")
                .Append(PersonDoubleRules.CardBudgetMs.ToString("0.00", CultureInfo.InvariantCulture)).Append(" graphics card: ")
                .Append(mainVerdict == cardVerdict ? Word(mainVerdict) : "main thread " + Word(mainVerdict) + ", graphics card " + Word(cardVerdict)).Append('.');
            Meta.Dev.Always(Logger, line.ToString());
            var data = new Dictionary<string, string>(3)
            {
                { "count", people.ToString(CultureInfo.InvariantCulture) },
                { "main", Mathf.Max(0f, ofMain).ToString("0.00", CultureInfo.InvariantCulture) },
                { "card", Mathf.Max(0f, ofCard).ToString("0.00", CultureInfo.InvariantCulture) }
            };
            bool unsure = mainVerdict == GraphicsRules.Unsure || cardVerdict == GraphicsRules.Unsure;   // over the budget by less than the pairs disagree: the figures say nothing
            Notice(!timed || !cardTimed ? "reallife_people_cost_untimed" : unsure ? "reallife_people_cost_unsure" : "reallife_people_cost_done", data);
        }

        private static string Word(int verdict)
        {
            return verdict == GraphicsRules.Pass ? "PASS" : verdict == GraphicsRules.Fail ? "FAIL" : verdict == GraphicsRules.Unsure
                ? "NOT SHOWN (the pairs disagree by more than the difference: stand still and run it again, alone)" : "NOT JUDGED (the engine gave no time)";
        }

        private static string Figure(float ms)
        {
            return ms.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture);
        }

        private static void Pairs(StringBuilder line, float[] windows, int people)
        {
            for (int k = 0; k < GraphicsRules.CostPairs; k++)
            {
                line.Append(' ').Append(Figure((windows[k * 2 + 1] - (windows[k * 2] + windows[k * 2 + 2]) * 0.5f) / people));
            }
        }

        // How many stand near enough for the detailed model, whichever they are in now.
        private int Near()
        {
            int near = 0;
            for (int i = 0; i < _made; i++)
            {
                near += _doubles[i].Near ? 1 : 0;
            }
            return near;
        }

        // Why the measurement cannot go on, or null.
        private string Changed(int people, Vector3 stood)
        {
            return Obstacle() ?? (Near() != people ? "somebody came or left" : (PlayerHelper.GetPosition() - stood).sqrMagnitude > MostMove * MostMove ? "the player moved away" : null);
        }

        // A menu, a pause or another window in front would be measured instead of the people.
        private static string Obstacle()
        {
            return !Application.isFocused ? "the game is not the window in front" : Time.timeScale <= 0f ? "the game is paused" : ThirdPersonCamera.IsUiOpen() ? "a menu is open" : null;
        }

        private void EndCost(string why, string noticeKey)
        {
            _held = false;
            _measuring = null;
            CloseSampler();
            Meta.Dev.Always(Logger, "Detailed people check (cost): stopped (" + why + "); nothing was judged, and everybody is drawn as the option has them.");
            Notice(noticeKey, null);
        }

        private void CloseSampler()
        {
            if (_sampler != null && _sampler.IsOpen)
            {
                _sampler.Close();
            }
        }

        private static void Notice(string key, Dictionary<string, string> data)
        {
            Notifications.Show(NotificationType.Info, key, data, NoticeSeconds, null, null, true, false);
        }
    }
}

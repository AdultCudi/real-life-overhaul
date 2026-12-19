using System;
using System.Globalization;
using RealLifeOverhaul.Economy.Holding;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// Reads the Group pages from the director and carries every button to the call the old app's button makes (<see cref="HoldingActions"/>): the same refusals as notices, the same
    /// question boxes. A page is written when the director's revision moves or the player pressed something; nothing a frame.
    /// </summary>
    public sealed class HoldingLive : IVentSource, IHoldingActions
    {
        public static readonly HoldingLive Instance = new HoldingLive();
        public const string ScreenId = "holding";

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static int _wantTab = -1;
        private static string _wantPick;
        private readonly HoldingFacts _facts = new HoldingFacts();
        private readonly VentWords _words = new VentWords((key, english) => HoldingText.T(key), x => HoldingText.Money((long)x)).WithWhole(HoldingText.Money);
        private int _local;

        private HoldingLive()
        {
        }

        /// <summary>A notice asks for a tab: taken when the screen next opens or is next written.</summary>
        public static void Want(int tab, string pick)
        {
            _wantTab = tab;
            _wantPick = pick;
            Instance._local++;
        }

        /// <summary>A calendar or Planner entry names a place in the app as "tab:pick".</summary>
        public static void WantFrom(string want)
        {
            int colon = want != null ? want.IndexOf(':') : -1;
            string number = colon > 0 ? want.Substring(0, colon) : want;
            if (number != null && int.TryParse(number, NumberStyles.Integer, Inv, out int tab))
            {
                Want(tab, colon > 0 && colon + 1 < want.Length ? want.Substring(colon + 1) : null);
            }
        }

        public int Generation => (HoldingDirector.Instance != null ? HoldingDirector.Instance.Revision : 0) + _local;

        public void Opened(VentView view)
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d != null)
            {
                d.AppOpened();
            }
            TakeWant(view);
        }

        private static void TakeWant(VentView view)
        {
            if (_wantTab < 0)
            {
                return;
            }
            view.Tab = Math.Max(0, Math.Min(HoldingPages.TabLast, _wantTab));
            view.Pick = _wantPick;
            view.From = null;
            view.Page = 0;
            _wantTab = -1;
            _wantPick = null;
        }

        public bool Back(VentView view) => false;

        public void Fill(VentModel m, VentView v)
        {
            TakeWant(v);
            HoldingDirector d = HoldingDirector.Instance;
            _facts.PartnersFor = v.Tab == HoldingPages.TabCompanies ? HoldingPages.PartnerEntity(v, _facts) : 0;
            _facts.WantDeals = v.Tab == HoldingPages.TabDeals;
            _facts.WantBoards = v.Tab == HoldingPages.TabBoards;
            if (d == null || !d.Facts(_facts) || SaveGameManager.Current == null)
            {
                _facts.Ready = false;
                _facts.SubList.Clear();
                _facts.LogList.Clear();
                _facts.Targets.Clear();
                _facts.Partners.Clear();
                _facts.Synergies.Clear();
                _facts.Boards.Clear();
            }
            else if (v.Tab == HoldingPages.TabCompanies)
            {
                // the business whose partners are asked for is read from the facts of this very write (the first of a session, or after a notice that opened this tab, has none from a write before)
                int entity = HoldingPages.PartnerEntity(v, _facts);
                if (entity != _facts.PartnersFor)
                {
                    _facts.PartnersFor = entity;
                    d.Facts(_facts);
                }
            }
            HoldingPages.Fill(m, v, _facts, this, _words);
        }

        // ------------------------------------------------------------------------------------------------- the buttons

        public void Draft()
        {
            HoldingActions.Draft();
            _local++;
        }

        public void Reseat()
        {
            HoldingActions.Reseat();
            _local++;
        }

        public void Discard()
        {
            HoldingActions.Discard();
            _local++;
        }

        public void Pool(string place, bool on)
        {
            HoldingActions.Pool(place, on);
            _local++;
        }

        public void Go(string place, string name)
        {
            HoldingActions.Go(place, name);
        }

        public void GoHq()
        {
            HoldingActions.GoHq();
        }

        public void CycleJoin()
        {
            HoldingActions.CycleJoin();
            _local++;
        }

        public void DraftMerge(int a, int b)
        {
            HoldingActions.DraftMerge(a, b);
            _local++;
        }

        public void DraftDemerge(int entity)
        {
            HoldingActions.DraftDemerge(entity);
            _local++;
        }

        public void DraftTarget(HoldingTarget target)
        {
            HoldingActions.DraftTarget(target);
            _local++;
        }

        public void OpenTalks(int a, int b)
        {
            BoardActions.Open(a, b);
            _local++;
        }

        public void Board(int button)
        {
            BoardActions.Press(button);
            _local++;
        }
    }
}

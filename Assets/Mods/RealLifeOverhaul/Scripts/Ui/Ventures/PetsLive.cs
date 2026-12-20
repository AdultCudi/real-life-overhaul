using Localizor;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Pets;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// Reads the Pets pages from the director and carries every button to it: the same calls the app in the game's frame makes, the same notices. A page is written when the
    /// director's revision moves or the player pressed something; nothing a frame.
    /// </summary>
    public sealed class PetsLive : IVentSource, IPetActions
    {
        public static readonly PetsLive Instance = new PetsLive();
        public const string ScreenId = "pets";

        private readonly PetFacts _facts = new PetFacts();
        private readonly VentWords _words = new VentWords((key, english) => key.GetLocalization(), x => FinanceText.Money(x)).WithWhole(x => FinanceText.Money(x));
        private int _local;

        private PetsLive()
        {
        }

        public int Generation => (PetDirector.Instance != null ? PetDirector.Instance.Revision : 0) + _local;

        public void Opened(VentView view)
        {
            int want = PetDirector.TakeWantedTab();
            if (want >= 0)
            {
                view.Tab = want;
                view.Pick = null;
            }
        }

        public bool Back(VentView view) => false;

        public void Fill(VentModel m, VentView v)
        {
            PetDirector d = PetDirector.Instance;
            if (d == null || !d.Facts(_facts))
            {
                _facts.Ready = false;
            }
            PetPages.Fill(m, v, _facts, this, _words);
        }

        public void Ageless(int pet, bool on)
        {
            PetDirector.Instance?.SetAgeless(pet, on);
            _local++;
        }

        public void Rename(int pet)
        {
            PetDirector.Instance?.Rename(pet);
            _local++;
        }

        public void Rehome(int pet)
        {
            PetDirector.Instance?.Rehome(pet);
            _local++;
        }

        public void OrderBag()
        {
            PetDirector.Instance?.OrderBag();
            _local++;
        }

        public void Helper(int bit, bool on)
        {
            PetDirector.Instance?.SetHelper(bit, on);
            _local++;
        }

        public void Guide(int place)
        {
            PetDirector.Instance?.Guide(place);
            _local++;
        }

        public void TakePlan(int plan)
        {
            PetDirector.Instance?.TakePlan(plan);
            _local++;
        }

        public void CounterSetUp(string place)
        {
            PetDirector.Instance?.CounterSetUp(place);
            _local++;
        }

        public void CounterClose()
        {
            PetDirector.Instance?.CounterClose();
            _local++;
        }
    }
}

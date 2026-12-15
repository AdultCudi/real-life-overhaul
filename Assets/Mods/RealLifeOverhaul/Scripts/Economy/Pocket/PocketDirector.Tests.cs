using System.Collections.Generic;
using BAModAPI;
using Extensions;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    public sealed partial class PocketDirector
    {
        private const string TestName = "Cash on you";

        // The tests need the layer on and a pocket in play; each says why not in a notice.
        private bool TestReady()
        {
            if (SaveGameManager.Current == null || !ModState.Loaded)
            {
                TestRefusals.Tell(Logger, TestName, TestRefusal.NotLoaded);
                return false;
            }
            if (!PocketGame.On)
            {
                TestRefusals.Tell(Logger, TestName, TestRefusal.FeatureOff);
                return false;
            }
            if (!Pocket.Active || _failed)
            {
                TestRefusals.Tell(Logger, TestName, TestRefusal.NotLoaded);
                return false;
            }
            return true;
        }

        /// <summary>Options-page test: two hundred (at today's prices) from the account into the pocket, as a machine would give it, with the day's limit and the held money kept.</summary>
        public void TestFill()
        {
            if (!TestReady())
            {
                return;
            }
            long asked = Prices.At(PocketCatalogue.QuickLarge);
            Withdrawal w = Pocket.Withdraw(asked, 0L);
            if (w.Verdict != WithdrawVerdict.Ok)
            {
                PocketGame.Refused(w);
                Logger?.Info("Cash on you: test, " + asked + " was refused (" + w.Verdict + ").");
                return;
            }
            PocketGame.Show(NotificationType.Success, "reallife_pocket_test_filled", "pocket", w.Pocket, 8f);
        }

        /// <summary>Options-page test: everything on you goes back to the account.</summary>
        public void TestEmpty()
        {
            if (!TestReady())
            {
                return;
            }
            long put = Pocket.Deposit(Pocket.Carried);
            if (put <= 0L)
            {
                Notifications.Show(NotificationType.Warning, "reallife_pocket_no_cash", null, 8f);
                return;
            }
            PocketGame.Show(NotificationType.Success, "reallife_pocket_test_emptied", "amount", put, 8f);
        }

        /// <summary>Options-page test: a mugger's take of the pocket now, by the same function the scenes call.</summary>
        public void TestRob()
        {
            if (!TestReady())
            {
                return;
            }
            long before = Pocket.Carried;
            int taken = Crime.Rob(PlayerMuggingScene.Share, PlayerMuggingScene.Least, PlayerMuggingScene.Most, "reallife_transaction_mugging", carried: true);
            Logger?.Info("Cash on you: test, a mugger's take of " + before + " on you was " + taken + ", " + Pocket.Carried + " left on you.");
            if (taken <= 0)
            {
                Notifications.Show(NotificationType.Warning, "reallife_pocket_test_nothing", null, 8f);
            }
        }

        /// <summary>Options-page test: a cash machine's own dialogue, here and now, at the nearest bank (or the house bank's name where none is known).</summary>
        public void TestOpen()
        {
            if (!TestReady())
            {
                return;
            }
            string place = NearestBankName();
            bool foreign = false;
            if (place == null)
            {
                Lender house = BankTerms.House;
                place = house != null ? house.Name : null;
            }
            else if (_atms != null)
            {
                int bank = _atms.NearestBank(PlayerAt());
                foreign = bank >= 0 && _atms.Foreign(bank);
            }
            if (!AtmDialog.Open(place, foreign))
            {
                Notifications.Show(NotificationType.Warning, "reallife_pocket_test_open_busy", null, 8f);
            }
        }

        /// <summary>Options-page test: the mark on the nearest cash machine, as the Banks app's button puts it.</summary>
        public void TestMark()
        {
            if (!TestReady())
            {
                return;
            }
            ShowNearest();
        }

        /// <summary>Options-page test: the machines against the city's banks (read, standing, the layer's gate).</summary>
        public void TestMachines()
        {
            if (!TestReady())
            {
                return;
            }
            bool read = _atms != null && _atms.Searched;
            int banks = BanksFound, standing = MachinesStanding;
            bool ok = read && banks > 0 && standing >= 0 && standing <= banks && _machinesOk && !_atms.Failed;
            Logger?.Info("Pocket check (machines): the city's list " + (read ? "was read" : "is still being read") + ", " + banks + " bank(s), " + standing + " machine(s) standing, the layer "
                         + (_machinesOk ? "may run" : "is kept off") + ": " + (ok ? "PASS" : "FAIL (" + (read ? string.Empty : "the list is not read yet; ") + (banks > 0 ? string.Empty : "no bank; ")
                         + (_machinesOk ? string.Empty : "the gate is shut; ") + ")"));
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var data = new Dictionary<string, string>(2) { { "banks", banks.ToString(inv) }, { "machines", standing.ToString(inv) } };
            Notifications.Show(ok ? NotificationType.Success : NotificationType.Error, ok ? "reallife_pocket_test_machines_pass" : "reallife_pocket_test_machines_fail", data, 10f);
        }

        /// <summary>Options-page test: the pocket against the wallet, the investors' part and the day's limit.</summary>
        public void TestCheck()
        {
            if (!TestReady())
            {
                return;
            }
            PocketReadout r = Pocket.Read();
            long taken = PocketRules.TakenOn(_state.Day, _state.Taken, PocketGame.Day());
            long limit = Prices.At(PocketCatalogue.DayLimit);
            bool pocket = r.Pocket >= 0L && r.Pocket <= System.Math.Max(0L, r.Account - r.Held);
            bool free = r.Free == PocketRules.Free(r.Account, r.Held, r.Pocket) && r.Free + r.Pocket + r.Held >= System.Math.Min(r.Account, r.Held + r.Pocket);
            bool day = taken >= 0L && taken <= limit;
            bool ok = pocket && free && day;
            Logger?.Info("Pocket check (figures): " + r.Pocket + " on you, " + r.Free + " free in the account, " + r.Held + " held for investors, an account of " + r.Account
                         + "; taken today " + taken + " of " + limit + ": " + (ok ? "PASS" : "FAIL (" + (pocket ? string.Empty : "the pocket is over the account less the held money; ")
                         + (free ? string.Empty : "the free money does not add up; ") + (day ? string.Empty : "the day's sum is outside its limit") + ")"));
            var data = new Dictionary<string, string>(3)
            {
                { "pocket", ((float)r.Pocket).ToCurrencyFormat() }, { "free", ((float)r.Free).ToCurrencyFormat() }, { "held", ((float)r.Held).ToCurrencyFormat() }
            };
            Notifications.Show(ok ? NotificationType.Success : NotificationType.Error, ok ? "reallife_pocket_test_pass" : "reallife_pocket_test_fail", data, 10f);
        }
    }
}

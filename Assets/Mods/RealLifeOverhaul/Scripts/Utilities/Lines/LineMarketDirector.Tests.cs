using System;
using System.Text;
using UI.Notification;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>The line tenders' test entries (Options > Tests), each of which works when pressed or says why not in a notice, and writes one "Line market check" line when Developer
    /// diagnostics are on.</summary>
    public sealed partial class LineMarketDirector
    {
        /// <summary>
        /// Test: a hall puts a tender out now, on a district the company has open (the first hall with no open tender and no line running), and the headquarters is marked on the map. Says why
        /// not when the
        /// option is off, the company runs no network, no district is open or every hall is held.
        /// </summary>
        public void TestOpen()
        {
            if (_file == null || !On)
            {
                LineMarketGame.Tell(NotificationType.Warning, UtilitiesText.T("reallife_util_test_tender_off"), 8f);
                return;
            }
            int today = LineMarketGame.Today;
            OpenDistricts(today, _open);
            if (_open.Count == 0)
            {
                LineMarketGame.Tell(NotificationType.Warning, UtilitiesText.T("reallife_util_test_tender_none"), 8f);
                return;
            }
            for (int r = 0; r < _file.Halls.Length; r++)
            {
                LineHall h = _file.Halls[r];
                if (h.OpenId >= 0 || h.Holder >= 0 && h.HolderUntil > today)
                {
                    continue;
                }
                LineTender t = OpenTender(r, h, today, true);
                if (t == null)
                {
                    continue;
                }
                bool marked = LineMarketGame.GoToDesk(LineMarketGame.Headquarters());
                LineMarketGame.Tell(NotificationType.Info, UtilitiesText.T("reallife_util_test_tender_done", "buyer", LineMarketText.Buyer(r), "speed", LineMarketText.Size(t.Step),
                    "district", LineMarketText.District(t.District), "day", LineMarketText.Day(t.CloseDay)), 12f);
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Line market check (test tender): " + LineMarketText.Buyer(r) + " put a tender out on " + t.District + ", biddable by the company: "
                                 + (NextToBid() != null ? "PASS" : "FAIL (the desk would take none)") + (marked ? ", the headquarters is marked" : ", the headquarters could not be marked"));
                }
                _owner.Changed();
                return;
            }
            LineMarketGame.Tell(NotificationType.Warning, UtilitiesText.T("reallife_util_test_tender_none"), 8f);
        }

        /// <summary>Test: every open tender closes now and the buyers choose, by the same draw; the notice names each winner.</summary>
        public void TestClose()
        {
            if (_file == null || !On)
            {
                LineMarketGame.Tell(NotificationType.Warning, UtilitiesText.T("reallife_util_test_tender_off"), 8f);
                return;
            }
            int today = LineMarketGame.Today, count = 0;
            var winners = new StringBuilder(96);
            for (int r = 0; r < _file.Halls.Length; r++)
            {
                LineHall h = _file.Halls[r];
                LineTender t = h.OpenId >= 0 ? _file.Find(h.OpenId) : null;
                if (t == null)
                {
                    continue;
                }
                t.CloseDay = Math.Min(t.CloseDay, today);
                Resolve(t, today);
                winners.Append(count++ == 0 ? string.Empty : "; ").Append(LineMarketText.Buyer(r)).Append(": ").Append(LineMarketText.Bidder(t.Result.Winner));
            }
            if (count == 0)
            {
                LineMarketGame.Tell(NotificationType.Warning, UtilitiesText.T("reallife_util_test_tender_close_none"), 8f);
                return;
            }
            LineMarketGame.Tell(NotificationType.Info, UtilitiesText.T("reallife_util_test_tender_close_done", "count", LineMarketText.Whole(count), "winners", winners.ToString()), 14f);
            _file.Trim();
            _owner.Changed();
        }
    }
}

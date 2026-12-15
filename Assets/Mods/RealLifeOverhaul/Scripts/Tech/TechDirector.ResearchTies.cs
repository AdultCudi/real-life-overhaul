using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the labs share with the neighbouring features (the research design's 4.15): the group's pooled lab (what each lab earned on its own, kept for a day, so the holding company can
    /// give a lab a part of what the labs linked to it earn, and be told what it gave), and the partnerships' rule that a rival partnered with a firm does not learn from that firm's lab.
    /// The products' marks read the lab in Deploy. COST: nothing per frame; two small dictionaries written once a lab a day, nothing allocated once a place has been seen.
    /// </summary>
    public sealed partial class TechDirector
    {
        private int _labBaseDay = -1;
        private Dictionary<string, long> _labBaseNow = new Dictionary<string, long>(8), _labBaseBefore = new Dictionary<string, long>(8);

        // The day moves on: what the labs earned today becomes yesterday's, and today's starts empty. Asked from either side of the day, so the first lab's question sees the same day as the last's.
        private void RollLabBase(int day)
        {
            if (day == _labBaseDay)
            {
                return;
            }
            Dictionary<string, long> spare = _labBaseBefore;
            _labBaseBefore = _labBaseNow;
            _labBaseNow = spare;
            _labBaseNow.Clear();
            _labBaseDay = day;
        }

        /// <summary>
        /// What the lab of a firm earned yesterday with no pooling, thousandths of a research point (what the group's pooled lab reads); 0 for a firm with no lab, a day it earned nothing,
        /// or with research off.
        /// </summary>
        internal long LabIncomeOf(string place)
        {
            if (!_researchOn || Save == null || string.IsNullOrEmpty(place))
            {
                return 0;
            }
            RollLabBase(Save.Day);
            return _labBaseBefore.TryGetValue(place, out long milli) ? Math.Max(0L, milli) : 0L;
        }

        // After a lab's day: its own income with the pool left out is kept for tomorrow's questions, and what the pool gave is told to the group (the part of the day's points above that).
        private void ResearchTies(FirmPlace firm, LabFirm lab, in LabToday today, int day)
        {
            RollLabBase(day);
            long own = ResearchRules.IncomeMilli(today.Diverted, firm.Crew.Lab, firm.File.Kind, ResearchRules.ReviewFactor(lab, day), ResearchRules.HardFactor(lab, day), 0);
            _labBaseNow[firm.File.Place] = own;
            if (today.Milli > own)
            {
                TechBridges.LabPoolGaveAt(firm.File.Place, today.Milli - own);
            }
        }

        /// <summary>True while a rival product is partnered with the firm at a place, so that it does not learn from that firm's lab. False with the partnerships off.</summary>
        internal bool ResearchPartneredWith(RivalProduct rival, string place)
        {
            return _partnersOn && _partners != null && rival != null && PartnerRules.PartneredWith(_partners, place, rival.Company, rival.Startup);
        }
    }
}

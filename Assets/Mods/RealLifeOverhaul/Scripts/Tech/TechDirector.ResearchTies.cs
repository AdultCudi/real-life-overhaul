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

        // What the labs earned of their own, kept in the labs' file for the save (and read back from it when the part starts), so the pooled lab has yesterday's figures after a load.
        private void KeepLabBase()
        {
            _research.LabDay = Math.Max(0, _labBaseDay);
            for (int i = 0; i < _research.Labs.Count; i++)
            {
                LabFirm lab = _research.Labs[i];
                lab.LabOwn = _labBaseNow.TryGetValue(lab.Place, out long now) ? Math.Max(0L, now) : 0L;
                lab.LabOwnBefore = _labBaseBefore.TryGetValue(lab.Place, out long before) ? Math.Max(0L, before) : 0L;
            }
        }

        private void SeedLabBase()
        {
            _labBaseNow.Clear();
            _labBaseBefore.Clear();
            _labBaseDay = _research.LabDay > 0 ? _research.LabDay : -1;
            for (int i = 0; i < _research.Labs.Count; i++)
            {
                LabFirm lab = _research.Labs[i];
                if (lab.LabOwn > 0)
                {
                    _labBaseNow[lab.Place] = lab.LabOwn;
                }
                if (lab.LabOwnBefore > 0)
                {
                    _labBaseBefore[lab.Place] = lab.LabOwnBefore;
                }
            }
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

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The partnerships' one rule the research labs ask: who a rival's partner is. Game-free. COST: a pass over the deals (a handful) when a rival's lab learns, every thirtieth day.
    /// </summary>
    public static partial class PartnerRules
    {
        /// <summary>
        /// True while a deal of the firm at a place is running with the company or startup a rival's product belongs to: a listed company is told by its index, a startup by its id. Such a
        /// rival does not learn from that firm's lab (the research design's 4.6): it works beside it and copies nothing. A deal that has ended, or a rival that is not the partner, is not.
        /// </summary>
        public static bool PartneredWith(PartnerFile f, string place, int company, int startup)
        {
            if (f == null || string.IsNullOrEmpty(place))
            {
                return false;
            }
            for (int i = 0; i < f.Deals.Count; i++)
            {
                Partnership d = f.Deals[i];
                if (d.Place != place)
                {
                    continue;
                }
                if (company >= 0 ? d.Kind == PartnerKind.Company && d.Who == company : startup > 0 && d.Kind == PartnerKind.Startup && d.Who == startup)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

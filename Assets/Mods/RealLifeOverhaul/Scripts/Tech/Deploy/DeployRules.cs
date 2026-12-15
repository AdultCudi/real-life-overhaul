using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The rules of products at work for clients: the four marks a client rates a product by, what a brief asks of them, the result a deal reaches, what it is worth and the three ways of being
    /// paid. Whole numbers and seeded rolls only, so every machine decides the same. Game-free: EconomyCheck's TechDeployChecks hold it. COST: a few integer sums a deal a day.
    /// </summary>
    public static partial class DeployRules
    {
        // What happened to a deal, for the notices.
        public const int NoteOffered = 0, NoteRenewal = 1, NoteLapsed = 2, NoteCancelled = 3, NoteEnded = 4, NotePilotKept = 5, NotePilotLeft = 6, NotePaid = 7, NoteShort = 8, NoteWinding = 9;
        public const int NoteMonth = 10, NoteLost = 11;   // a month's end (its average result is the note's amount), and an offer that went to a rival

        private static int Clamp(int v, int least, int most) => v < least ? least : v > most ? most : v;

        // ---------------------------------------------------------------- the marks

        /// <summary>
        /// The four marks of a product, thousandths: its features against its market's going features (a model's are the generations trained), how sound it is for its bugs, the firm's
        /// security posture, and its price against the going price, each carrying what the product's lab has learned (<see cref="Product.Edge"/>: none with research off, so the marks are
        /// then as they were). Never stored.
        /// </summary>
        public static DeployMarks Marks(Product p, in Crew crew, int goingFeatures, int goingPrice)
        {
            return new DeployMarks
            {
                Accuracy = AccuracyWith(SectorRules.FeatureAppeal(p.Features, Math.Max(1, goingFeatures)), p.Edge),
                Reliability = ReliabilityWith(SectorRules.Soundness(p.Bugs, FirmsRules.Allowance(p)), p.Edge),
                Security = SecurityWith(Clamp(crew.Security, 0, 1000), p.Edge),
                Price = SectorRules.PriceAppeal(p.Tier, goingPrice)
            };
        }

        /// <summary>
        /// The Accuracy mark with what the lab learned: the features' appeal times one plus the lab's appeal, never past <see cref="DeployCatalogue.AccuracyMost"/>. No lab, the appeal as it was.
        /// </summary>
        public static int AccuracyWith(int appeal, in ResearchEffect edge)
        {
            long a = ResearchEffect.Scale((long)appeal, edge.Appeal);
            return (int)Math.Min(DeployCatalogue.AccuracyMost, a);
        }

        /// <summary>The Reliability mark with what the lab learned: a quarter of its outage cut added, at most <see cref="DeployCatalogue.EdgeReliabilityMost"/>, and never past 1000.</summary>
        public static int ReliabilityWith(int sound, in ResearchEffect edge)
        {
            int lift = Math.Min(DeployCatalogue.EdgeReliabilityMost, Math.Max(0, -edge.Outage) / 4);
            return Math.Min(1000, sound + lift);
        }

        /// <summary>
        /// The Security mark with what the lab learned: the breach cut closes that part of the gap to 1000, at most <see cref="DeployCatalogue.EdgeSecurityMost"/> thousandths of it.
        /// </summary>
        public static int SecurityWith(int security, in ResearchEffect edge)
        {
            int cut = Clamp(-edge.Breach, 0, DeployCatalogue.EdgeSecurityMost);
            return security + (1000 - security) * cut / 1000;
        }

        /// <summary>How well a mark meets a need, thousandths of it: a need of nothing is met whole, and no mark gets more than 1.4 times credit.</summary>
        public static int FitOf(int stat, int need) => need <= 0 ? 1000 : (int)Math.Min(DeployCatalogue.Fit, Math.Max(0L, stat) * 1000L / need);

        /// <summary>What a product gives a client with no drift and no shortfall, thousandths: the brief's weights on the four fits. 1000 when it meets every need exactly.</summary>
        public static int Perf0(in DeployMarks m, DeployBrief b)
        {
            long sum = 0;
            for (int k = 0; k < (int)DeployMark.Count; k++)
            {
                sum += (long)b.Weight(k) * FitOf(m.Of(k), b.Need[k]);
            }
            return (int)(sum / 1000);
        }

        /// <summary>True when every mark reaches the share of its need a client makes an offer at.</summary>
        public static bool Meets(in DeployMarks m, DeployBrief b) => Short(m, b) < 0;

        /// <summary>The mark that falls furthest short of its need (a DeployMark), or -1 when every mark reaches the offer line.</summary>
        public static int Short(in DeployMarks m, DeployBrief b)
        {
            int worst = -1, worstFit = DeployCatalogue.OfferFitLeast;
            for (int k = 0; k < (int)DeployMark.Count; k++)
            {
                int fit = FitOf(m.Of(k), b.Need[k]);
                if (fit < worstFit)
                {
                    worstFit = fit;
                    worst = k;
                }
            }
            return worst;
        }

        /// <summary>The least fit any mark has against a brief (thousandths): how near a product is to being offered.</summary>
        public static int Nearest(in DeployMarks m, DeployBrief b)
        {
            int least = DeployCatalogue.Fit;
            for (int k = 0; k < (int)DeployMark.Count; k++)
            {
                least = Math.Min(least, FitOf(m.Of(k), b.Need[k]));
            }
            return least;
        }

        /// <summary>Whether a product can be put to a client at all: on sale, a service, licence or model for businesses, with features enough and not off sale for a re-launch.</summary>
        public static bool Eligible(Product p, int day)
        {
            if (p == null || !p.Live || p.Features < DeployCatalogue.MinFeatures || SegmentRules.Moving(p, day))
            {
                return false;
            }
            return (DeployCatalogue.AllKinds & (1 << p.Kind)) != 0 && (p.Segment == (int)Segment.Business || p.Segment == (int)Segment.Enterprise);
        }

        /// <summary>The lane a firm's product serves, as a bit mask over <see cref="DeployLane"/>.</summary>
        public static int Lanes(Firm firm) => firm == null ? 0 : DeployCatalogue.Lanes(firm.K);

        // ---------------------------------------------------------------- money

        /// <summary>What a year of a deal is worth to a client of a class and size at the usual price and a result of 1000, cents.</summary>
        public static long BaseOf(DeployClass cls, int size)
        {
            switch (cls)
            {
                case DeployClass.Department: return DeployCatalogue.DepartmentValue;
                case DeployClass.Own: return DeployCatalogue.OwnValue;
                default: return DeployCatalogue.ListedBase[Clamp(size, 0, (int)DeploySize.Count - 1)];
            }
        }

        /// <summary>
        /// The year's value of a deal when it is offered, cents: its class's base, the price tier, what the marks give (from 0.8 of it up) and the
        /// brief's scale. Held within 0.6 to 1.4 of the base by tier alone.
        /// </summary>
        public static long ValueOf(DeployClass cls, int size, int tier, int perf0, DeployBrief b)
        {
            long v = BaseOf(cls, size) * FirmsCatalogue.PriceTiers[Clamp(tier, 0, 2)] / 1000;
            v = v * (DeployCatalogue.ValueFloor + Math.Max(0, perf0) / DeployCatalogue.ValueSlope) / 1000;
            return v * b.Scale / 1000;
        }

        /// <summary>The engineering points a day a deal takes before the firm's own products get theirs.</summary>
        public static int SupportOf(DeployClass cls, int size)
        {
            switch (cls)
            {
                case DeployClass.Department: return DeployCatalogue.SupportDepartment;
                case DeployClass.Own: return DeployCatalogue.SupportOwn;
                default: return DeployCatalogue.SupportListed[Clamp(size, 0, (int)DeploySize.Count - 1)];
            }
        }

        public static int SupportOf(Deployment d) => SupportOf(d.K, d.Size);

        /// <summary>The days after a bill that a client pays.</summary>
        public static int LagOf(DeployClass cls) => DeployCatalogue.Lag[Clamp((int)cls, 0, (int)DeployClass.Count - 1)];

        // ---------------------------------------------------------------- the result

        /// <summary>
        /// The thousandths of its result a product loses because it has stopped improving: nothing for 90 days after its last feature or the deal's
        /// start, then a little a day, a model faster.
        /// </summary>
        public static int Drift(Product p, Deployment d, int day)
        {
            int since = Math.Max(p != null ? p.LastRelease : 0, d.Start);
            int per = p != null && p.K == ProductKind.Model ? DeployCatalogue.DriftPerDayModel : DeployCatalogue.DriftPerDay;
            return Math.Min(DeployCatalogue.DriftMost, Math.Max(0, day - since - DeployCatalogue.DriftFree) * per);
        }

        /// <summary>The thousandths of its result a deal loses for the days the engineers did not give it its points.</summary>
        public static int ShortLoss(int shortDays) => Clamp(shortDays, 0, DeployCatalogue.ShortMost) * DeployCatalogue.ShortPenalty;

        /// <summary>The result of a day, thousandths: what the marks give, less the drift and the shortfall, held between 0 and 1300.</summary>
        public static int PerfOf(int perf0, int drift, int shortDays)
        {
            long v = (long)Math.Max(0, perf0) * (1000 - Clamp(drift, 0, 1000)) / 1000;
            v = v * (1000 - Clamp(ShortLoss(shortDays), 0, 1000)) / 1000;
            return (int)Math.Min(DeployCatalogue.PerfMost, Math.Max(0L, v));
        }

        /// <summary>What a result lifts the client by, thousandths of the covered base: the brief's most, in proportion to the result.</summary>
        public static int UpliftOf(DeployBrief b, int perf) => (int)((long)b.UpMax * Math.Max(0, perf) / 1000);

        /// <summary>The lift a good product (a result of 800) gives, thousandths: the figure a share of the gain is weighed against.</summary>
        public static int Typical(DeployBrief b) => Math.Max(1, b.UpMax * DeployCatalogue.GainTypical / 1000);

        // ---------------------------------------------------------------- how it is paid

        /// <summary>
        /// One month's bill at full pay, cents: a flat licence a twelfth of its share of the year, a fee for each use the year's twelfth with the client's volume (the city's cycle) and half the lift,
        /// a share of the gain in proportion to the lift against a good product's. An exclusive deal pays 30 per cent more. The pilot month's half is the caller's.
        /// </summary>
        public static long MonthPay(DeployForm form, long value, int uplift, DeployBrief b, bool exclusive, int cycle)
        {
            long month = Math.Max(0L, value) / DeployCatalogue.TermMonths;
            long pay;
            switch (form)
            {
                case DeployForm.Royalty:
                    pay = month * FirmsRules.CycleSpend[Clamp(cycle, 0, 3)] / 1000 * (1000 + Math.Max(0, uplift) / 2) / 1000;
                    break;
                case DeployForm.Share:
                    long ratio = Math.Min(DeployCatalogue.GainMost, Math.Max(0L, uplift) * 1000L / Typical(b));
                    pay = month * DeployCatalogue.GainShare / 1000 * ratio / 1000;
                    break;
                default:
                    pay = month * DeployCatalogue.FlatShare / 1000;
                    break;
            }
            return exclusive ? pay * (1000 + DeployCatalogue.ExclusiveMore) / 1000 : pay;
        }

        /// <summary>What a year of a deal pays at a result, cents, the figure the page shows beside each way of being paid.</summary>
        public static long YearPay(DeployForm form, long value, int perf, DeployBrief b, bool exclusive, int cycle) =>
            MonthPay(form, value, UpliftOf(b, perf), b, exclusive, cycle) * DeployCatalogue.TermMonths;

        /// <summary>The bill a deal's next month brings, cents, as it stands: the form's pay at the deal's lift, half in the pilot month.</summary>
        public static long NextBill(Deployment d, int cycle)
        {
            DeployBrief b = DeployCatalogue.BriefOf(d.Brief);
            if (b == null)
            {
                return 0;
            }
            long pay = MonthPay((DeployForm)Clamp(d.Form, 0, (int)DeployForm.Count - 1), d.Value, d.Uplift, b, d.Exclusive, cycle);
            return d.Pilot && d.Bills == 0 ? pay * DeployCatalogue.PilotShare / 1000 : pay;
        }

        /// <summary>What a bill that has come due pays today, cents: the sum owed once its day has come, else nothing. The deal records it as paid.</summary>
        public static long Due(Deployment d, int day)
        {
            if (d.Owed <= 0 || day < d.PayDay)
            {
                return 0;
            }
            long due = d.Owed;
            d.Paid += due;
            d.Owed = 0;
            return due;
        }
    }
}

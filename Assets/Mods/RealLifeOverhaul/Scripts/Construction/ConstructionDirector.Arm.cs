using System;
using UI.Notification;

namespace RealLifeOverhaul.Construction
{
    /// <summary>
    /// The director's part for giving the player's own projects and the contracts they have won to a firm of theirs (<see cref="AbsorbRules"/>,
    /// docs/features/construction.md, "Giving a contract to your own firm"): which projects can be given, the firm's quote at cost, its sites, the licence its
    /// floors reach and what a tender above the company's own licence asks. A firm builds as a hired builder does (its own crews, plant and materials, its pace,
    /// the three inspections it books itself) and is paid by the same stages, but at cost, with no penalty for lateness, and its handover counts as the company's
    /// own (ConstructionDirector.Projects, Handover). On a press, a tender's bid and its award, a working hour already on the programme's site and the handover;
    /// nothing per frame.
    /// </summary>
    public sealed partial class ConstructionDirector
    {
        /// <summary>The refusal for a building taller than the licence covers when one of the player's firms is licensed for it.</summary>
        public const string FloorsFirmKey = "reallife_ui_cons_answer_floors_firm";

        /// <summary>The refusal for a building taller than the licence covers when a firm of the player's is licensed for it but firms are out of play (the option off, a session).</summary>
        public const string FloorsFirmOffKey = "reallife_ui_cons_answer_floors_firm_off";

        /// <summary>The note on a tender above the company's licence that one of its firms is licensed for.</summary>
        public const string TenderFirmKey = "reallife_bld_tender_firm_note";

        /// <summary>
        /// True for a tender's contract, still to be started, that a firm of the player's can build: a public building, a client's rebuild or a refit (the city's own works
        /// are under way the moment they are won, and a landmark's works keep the landmarks' timetable).
        /// </summary>
        public static bool AssignKind(ProjectFile p)
        {
            return p != null && p.Kind == ProjectKind.Contract && p.Contractor < 0 && AssignSource(p.Source);
        }

        /// <summary>True for the sources of tender a firm can be given a win of.</summary>
        public static bool AssignSource(TenderSource source) => source == TenderSource.Public || source == TenderSource.Client || source == TenderSource.Refit;

        /// <summary>True when a builder (the city's, or a firm of the player's) can be put to a project now: one of the player's kind, or a contract while the player has a firm.</summary>
        public bool HireOn(ProjectFile p)
        {
            return HireKind(p) || (AssignKind(p) && FirmCount() > 0);
        }

        /// <summary>The sites a firm has going now: the buildings it is putting up (for the player, as a hired builder), a working site each.</summary>
        public int FirmBusy(int rival)
        {
            int n = 0;
            for (int i = 0; _state != null && i < _state.Projects.Count; i++)
            {
                ProjectFile p = _state.Projects[i];
                n += p.Hired && p.Contractor == rival && p.Stage == ProjectStage.Building ? 1 : 0;
            }
            return n;
        }

        /// <summary>What stands in the way of giving a project to one firm now, as a text key (its sites are full, its licence does not cover the floors); null when it can be given.</summary>
        public string ArmBlock(ProjectFile p, int rival)
        {
            if (!IsFirm(rival))
            {
                return null;
            }
            if (!LevelRules.Allows(RivalLevel(rival), p != null ? p.Storeys : 1))
            {
                return "reallife_ui_cons_answer_builder_floors";
            }
            return FirmBusy(rival) >= FirmSites(rival) ? "reallife_bld_answer_arm_busy" : null;
        }

        /// <summary>The first of the player's firms whose licence covers this many floors; -1 for none.</summary>
        public int FirmFor(int floors)
        {
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                if (IsFirm(r) && LevelRules.Allows(RivalLevel(r), floors))
                {
                    return r;
                }
            }
            return -1;
        }

        /// <summary>The floors the company can bid for: its own licence's, or the best of its firms' when that is more.</summary>
        public int FloorsReach()
        {
            int best = 0;
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                best = IsFirm(r) ? Math.Max(best, LevelRules.FloorsOf(RivalLevel(r))) : best;
            }
            return AbsorbRules.FloorsReach(FloorsLicensed, best);
        }

        /// <summary>
        /// True when a tender is for more floors than the company's licence covers but a firm of the player's is licensed for them (that firm's number in
        /// <paramref name="firm"/>): it may be bid for, and a win must be given to that firm.
        /// </summary>
        public bool TenderNeedsFirm(TenderFile t, out int firm)
        {
            firm = -1;
            if (t == null || !AssignSource(t.Source))
            {
                return false;
            }
            int floors = TenderFloors(t);
            if (floors <= FloorsLicensed)
            {
                return false;
            }
            firm = FirmFor(floors);
            return firm >= 0;
        }

        // True when a firm the player bought is licensed for this many floors but cannot be used now: buying rival builders is off, or a Going Public session runs.
        private bool FirmHeldOff(int floors)
        {
            for (int r = 0; _state != null && !AbsorbOn() && r < BuildCatalogue.RivalCount; r++)
            {
                if (_state.Rivals[r].Owner == AbsorbRules.Player && LevelRules.Allows(RivalLevel(r), floors))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True for any refusal of a building's floors: the licence's, the one that names a firm, or the one that says the firms are out of play.</summary>
        internal static bool IsFloorsKey(string key)
        {
            return string.Equals(key, FloorsKey, StringComparison.Ordinal) || string.Equals(key, FloorsFirmKey, StringComparison.Ordinal)
                   || string.Equals(key, FloorsFirmOffKey, StringComparison.Ordinal);
        }

        // The work a project asks of a builder: a tender's contract by its source, any other project as the quotes always read it.
        private static Speciality NeedFor(ProjectFile p)
        {
            return p.Kind == ProjectKind.Contract ? TenderRules.NeedOf(p.Source, p.CivicKind, p.Use) : CommissionRules.NeedOf(p.Kind, p.Use);
        }

        // A firm's bid for a project into its place among the quotes: its price at cost, the usual days of the site's hours.
        private void ArmBids(ProjectFile p, TenderBid[] into, int count, int days)
        {
            Speciality need = NeedFor(p);
            long value = CommissionRules.Value(p.Estimate);
            for (int r = 0; r < count; r++)
            {
                if (IsFirm(r))
                {
                    into[r] = AbsorbRules.ArmBid(r, p.Estimate, value, days, BuildCatalogue.RivalSpeciality[r] == need, _state.Rivals[r].Reputation);
                }
            }
        }

        /// <summary>A firm's contract's lateness in words for the log: it costs nothing.</summary>
        internal static string ArmWords(ProjectFile p)
        {
            return "firm " + p.Contractor + " at cost " + p.ContractorPrice.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", no penalty, its handover the company's own";
        }

        // The company's record from a handover of a firm's: a building finished, on time or late, and the standing a handover earns.
        private int ArmRecord(ProjectFile p, int quality, int day)
        {
            FirmFile firm = _state.Firm;
            firm.Finished++;
            int points = FirmRules.HandoverPoints(p.StartDay, p.DueDay, day, quality);
            firm.Reputation = FirmRules.Moved(firm.Reputation, points);
            if (day <= p.DueDay)
            {
                firm.OnTime++;
            }
            else
            {
                firm.Late++;
            }
            return points;
        }

        // The notice of a firm's site gone past its day: it costs nothing, and the client's day is the company's.
        private void ArmOverdue(ProjectFile p, int percent)
        {
            TellHire(NotificationType.Warning, "reallife_bld_notice_arm_overdue", p, 0L, null, p.DueDay, 0L, percent);
        }
    }
}

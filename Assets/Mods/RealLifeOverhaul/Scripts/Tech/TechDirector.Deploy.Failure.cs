using System;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// When a product at a client fails: the notices of an attack that got through, the client's call at the desk (the incident call session, or the deal's page with no desk), the suit a client
    /// brings through the courts and the firm's liability cover, and the two tests of it. The rules are <see cref="DeployRules"/>' (hacks, calls, claims); this part files what they decide.
    /// COST: nothing per frame; a click or the game day's pass over at most 64 deals.
    /// </summary>
    public sealed partial class TechDirector
    {
        private static readonly string[] CallDone = { "reallife_dep_call_done_site", "reallife_dep_call_done_team", "reallife_dep_call_done_wait" };
        private static readonly string[] CallSuit = { "reallife_dep_call_suit_site", "reallife_dep_call_suit_team", "reallife_dep_call_suit_wait" };

        private int _deployTestSuit, _deployTestDeal;   // the suit the claim test filed (to take back on the next press) and the deal it was for

        // ---------------------------------------------------------------- the notices

        private void DeployTellFailure(DeployNote n, Deployment d, string product, string firm, string row)
        {
            string client = d.ClientName;
            switch (n.Kind)
            {
                case DeployRules.NoteHack:
                    string key = d.K == DeployClass.Own ? "reallife_dep_note_hack_own" : !DeployRules.CallOpen(d, n.Day) ? "reallife_dep_note_hack_quiet"
                        : TechBridges.DesksNow() ? "reallife_dep_note_hack" : "reallife_dep_note_hack_here";
                    TellTech(NotificationType.Error, key, Data("client", client, "product", product, "loss", TechText.Cents(Level(n.Amount)), "firm", firm,
                        "day", d.CallBy.ToString(CultureInfo.InvariantCulture)), TabContracts, row);
                    break;
                case DeployRules.NoteContained:
                    if (Verbose || n.Amount > d.Value / DeployCatalogue.TermMonths)   // a small thing is for the diagnostics; a loss over a month's fee is told
                    {
                        TellTech(NotificationType.Warning, "reallife_dep_note_contained", Data("client", client, "product", product, "loss", TechText.Cents(Level(n.Amount))), TabContracts, row);
                    }
                    break;
                case DeployRules.NoteClaim:
                    if (DeployFileClaim(d, n.Amount, true, out long whole))
                    {
                        TellTech(NotificationType.Error, "reallife_dep_note_claim", Data("client", client, "product", product, "firm", firm, "amount", TechText.Whole(whole)), TabContracts, row);
                    }
                    break;
                case DeployRules.NoteCallMissed:
                    TellTech(NotificationType.Info, "reallife_dep_note_call_missed", Data("client", client, "product", product), TabContracts, row);
                    break;
            }
        }

        // ---------------------------------------------------------------- the claim

        /// <summary>
        /// A client's suit filed through the courts (the Legal file takes it from there: settle, contest with counsel or ignore it), and, when <paramref name="cover"/> is set, the firm's
        /// liability cover told of the loss. The sum is cents at the start's prices; <paramref name="whole"/> is what the court is asked, whole money at today's prices. False when no court takes it.
        /// </summary>
        private bool DeployFileClaim(Deployment d, long cents, bool cover, out long whole)
        {
            whole = Math.Max(0L, Level(cents) / 100);
            Product p = _firmsFile.ProductOf(d.ProductId);
            FirmPlace firm = FirmOf(d.Place);
            if (whole <= 0 || firm == null || TechBridges.ClientClaim == null)
            {
                return false;
            }
            int number = 0;
            try
            {
                number = TechBridges.ClientClaim(whole, firm.File.Name, d.ClientName, p != null ? p.Name : string.Empty);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            if (number <= 0)
            {
                return false;
            }
            d.Claim = number;
            d.Claims++;
            if (cover)
            {
                TechBridges.Claim?.Invoke(firm.Reg, (int)Math.Min(int.MaxValue, whole));   // the firm's liability cover opens its own claim for it
            }
            if (Verbose)
            {
                Logger?.Info("Tech check (deploy, day " + (Save != null ? Save.Day : 0) + "): " + d.ClientName + " sued " + firm.File.Name + " for " + TechText.Whole(whole) + " (suit " + number
                             + (cover ? ", the liability cover told" : ", a test") + "): PASS");
            }
            return true;
        }

        // ---------------------------------------------------------------- the incident call

        /// <summary>The incident the client has waited longest for a call about at a firm (the one the desk session is about), or null.</summary>
        internal Deployment DeployCallLead(string place)
        {
            Deployment lead = null;
            for (int i = 0; _deployOn && Save != null && i < _deploy.Deals.Count; i++)
            {
                Deployment d = _deploy.Deals[i];
                if (d.Place == place && DeployRules.CallOpen(d, Save.Day) && (lead == null || d.CallBy < lead.CallBy))
                {
                    lead = d;
                }
            }
            return lead;
        }

        /// <summary>
        /// Travel's door: how many incident calls waiting at the desk have their last day in a trip's days (<see cref="DeployRules.CallsFalling"/>).
        /// 0 when the call is answered from the deal's page, which a trip does not stop.
        /// </summary>
        internal int DeployCallsBetween(int fromDay, int days) => _deployOn && Save != null && TechBridges.DesksNow() ? DeployRules.CallsFalling(_deploy, Save.Day, fromDay, days) : 0;

        /// <summary>Why the incident call cannot be held at a firm now (a text key), or null when a client waits for one there.</summary>
        internal string DeployCallBlocked(string place) => DeployCallLead(place) != null ? null : "reallife_dep_call_why_none";

        /// <summary>What the call at a firm is about: the client and the product it was hacked through, or empty.</summary>
        internal string DeployCallSubject(string place)
        {
            Deployment d = DeployCallLead(place);
            Product p = d != null ? _firmsFile.ProductOf(d.ProductId) : null;
            return d == null ? string.Empty : TechText.Fill("reallife_dep_call_subject", "client", d.ClientName, "product", p != null ? p.Name : string.Empty);
        }

        /// <summary>The call held at the desk: how the firm answers (0 engineers on site, 1 the client's team rung, 2 waiting). The notice's key and pairs say what came of it.</summary>
        internal bool DeployCallSession(string place, int[] choices, out string key, out string[] pairs)
        {
            pairs = Array.Empty<string>();
            key = "reallife_dep_call_why_none";
            Deployment d = DeployCallLead(place);
            return d != null && DeployCall(d.Id, choices != null && choices.Length > 0 ? choices[0] : 0, out key, out pairs);
        }

        /// <summary>
        /// A client's call answered: the claim chance falls by what the answer relieves, the one roll is made, and a suit, if there is one, is filed. What the desk session does, and what the deal's
        /// page does with no desk. Returns whether the answer was taken.
        /// </summary>
        internal bool DeployCall(int id, int answer, out string key, out string[] pairs)
        {
            pairs = Array.Empty<string>();
            key = "reallife_dep_call_why_none";
            Deployment d = _deployOn ? _deploy.DealOf(id) : null;
            Product p = d != null ? _firmsFile.ProductOf(d.ProductId) : null;
            FirmPlace firm = d != null ? FirmOf(d.Place) : null;
            if (d == null || Save == null || !DeployRules.Answer(_deploy, d, answer, Save.Day, out long claim))
            {
                return false;
            }
            int at = TalentCatalogue.Clamp(answer, 0, CallDone.Length - 1);
            long whole = 0;
            bool filed = claim > 0 && DeployFileClaim(d, claim, true, out whole);
            key = filed ? CallSuit[at] : CallDone[at];
            pairs = new[] { "client", d.ClientName, "product", p != null ? p.Name : string.Empty, "firm", firm != null ? firm.File.Name : string.Empty, "amount", TechText.Whole(whole) };
            if (Verbose)
            {
                Logger?.Info("Tech check (deploy, day " + Save.Day + "): the call to " + d.ClientName + " was answered (" + at + ")" + (filed ? ", the client sued" : ", no suit") + ": PASS");
            }
            ChangedTech();
            return true;
        }

        // ---------------------------------------------------------------- the tests

        /// <summary>An attack gets through at the first deal at work, now: the loss, the client's call and everything that follows an incident.</summary>
        public void TestDeployHack()
        {
            if (!DeployTestReady())
            {
                return;
            }
            DeployInputsFor(Save.Day);
            for (int i = 0; i < _deploy.Deals.Count; i++)
            {
                Deployment d = _deploy.Deals[i];
                DeployBrief b = DeployCatalogue.BriefOf(d.Brief);
                if (!d.Running || b == null)
                {
                    continue;
                }
                DeployInput input = DeployInputOf(d.ProductId);
                long covered = DeployRules.CoveredYear(d.K, d.Size, d.Client, d.K == DeployClass.Own ? DeployOwnYear(d.ClientPlace) : 0);
                DeployRules.Force(_deploy, d, covered, input != null ? input.Firm : _firmsFile.FirmAt(d.Place), Save.Day, _deployNotes);
                for (int k = 0; k < _deployNotes.Count; k++)
                {
                    DeployEffect(_deployNotes[k]);
                    DeployTell(_deployNotes[k]);
                }
                _deployNotes.Clear();
                ChangedTech();
                return;
            }
            Notifications.Show(NotificationType.Warning, "reallife_dep_test_no_deal", Data(), 10f);
        }

        /// <summary>
        /// The first client that can sue (a listed company or a department, with a deal not wound down) files its suit now, through the courts and not the cover; pressed again, the suit is taken back
        /// unheard.
        /// </summary>
        public void TestDeployClaim()
        {
            if (!DeployTestReady())
            {
                return;
            }
            if (_deployTestSuit > 0)
            {
                Deployment was = _deploy.DealOf(_deployTestDeal);
                bool back = TechBridges.ClientWithdraw != null && TechBridges.ClientWithdraw(_deployTestSuit);
                if (back && was != null && was.Claims > 0)
                {
                    was.Claims--;
                }
                _deployTestSuit = 0;
                Notifications.Show(NotificationType.Info, back ? "reallife_dep_test_claim_back" : "reallife_dep_test_claim_gone", Data(), 10f);
                return;
            }
            for (int i = 0; i < _deploy.Deals.Count; i++)
            {
                Deployment d = _deploy.Deals[i];
                if (!d.Running || !DeployRules.CanSue(d))
                {
                    continue;
                }
                if (DeployFileClaim(d, DeployRules.ClaimSum(d, d.Loss), false, out long whole))
                {
                    _deployTestSuit = d.Claim;
                    _deployTestDeal = d.Id;
                    Notifications.Show(NotificationType.Success, "reallife_dep_test_claim_done", Data("client", d.ClientName, "amount", TechText.Whole(whole)), 10f);
                    ChangedTech();
                }
                else
                {
                    Notifications.ShowError("reallife_dep_test_claim_none");
                }
                return;
            }
            Notifications.Show(NotificationType.Warning, "reallife_dep_test_no_client", Data(), 10f);
        }
    }
}

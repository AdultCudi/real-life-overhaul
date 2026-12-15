using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The client meeting of products at work (a desk session, Wiring/DeployLinks): why it cannot be held at a firm, what it is about and what the choices at the table do. The same
    /// <see cref="DeploySign"/> answers an offer on its page when desk sessions are off. COST: nothing per frame; a click.
    /// </summary>
    public sealed partial class TechDirector
    {
        /// <summary>Why the client meeting cannot be held at a firm now (a text key), or null when an offer waits there.</summary>
        internal string DeployBlocked(string place) => DeployLead(place) != null ? null : "reallife_dep_desk_why_none";

        /// <summary>What the meeting at a firm is about: the client and what it wants, or empty.</summary>
        internal string DeploySubject(string place)
        {
            Deployment d = DeployLead(place);
            DeployBrief b = d != null ? DeployCatalogue.BriefOf(d.Brief) : null;
            return b == null ? string.Empty
                : TechText.Fill(DeployPlainOnly(d, b) ? "reallife_dep_desk_subject_plain" : "reallife_dep_desk_subject", "client", d.ClientName, "tag", TechText.T(b.TagKey));
        }

        /// <summary>
        /// The meeting held: how it opened (0 take the offer as it stands, 1 push for more, 2 pass), how the client pays (0 a flat licence, 1 a fee
        /// for each use, 2 a share of the gain) and the deal (0 plain, 1
        /// exclusive, 2 a pilot month first). The notice key and its pairs say what came of it.
        /// </summary>
        internal bool DeploySession(string place, int[] choices, out string key, out string[] pairs)
        {
            pairs = Array.Empty<string>();
            key = "reallife_dep_desk_why_none";
            Deployment d = DeployLead(place);
            if (d == null)
            {
                return false;
            }
            int open = choices != null && choices.Length > 0 ? choices[0] : 0, form = choices != null && choices.Length > 1 ? choices[1] : 0;
            int kind = choices != null && choices.Length > 2 ? choices[2] : 0;
            return DeploySign(d.Id, open, form, kind, out key, out pairs);
        }
    }
}

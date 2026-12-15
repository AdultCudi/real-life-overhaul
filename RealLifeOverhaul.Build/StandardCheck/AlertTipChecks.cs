using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// docs/standards/ui.md, RLO-UI-019: a number on an app's button always has its words. Every app of the mod that sets a badge
// (PhoneApp.SetBadge) also says, in the same folder, what the number is made of (PhoneApp.SetWhy), so that the card on the app's
// button never reads empty and a new app cannot put a number up with no explanation.
internal static partial class Program
{
    private static readonly Regex BadgeCall = new Regex(@"([A-Za-z_]\w*)\s*\.\s*SetBadge\s*\(", RegexOptions.Compiled);

    private static void AlertTipChecks()
    {
        foreach (SourceFile f in Scripts)
        {
            if (f.Rel.EndsWith("/Core/GameUi/PhoneApps.cs", StringComparison.Ordinal))
            {
                continue;   // where the two are defined
            }
            var receivers = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < f.Code.Length; i++)
            {
                foreach (Match m in BadgeCall.Matches(f.Code[i]))
                {
                    if (!receivers.ContainsKey(m.Groups[1].Value))
                    {
                        receivers[m.Groups[1].Value] = i + 1;
                    }
                }
            }
            foreach (KeyValuePair<string, int> badge in receivers)
            {
                Examine("RLO-UI-019", f.Rel + " " + badge.Key);
                var why = new Regex(@"\b" + Regex.Escape(badge.Key) + @"\s*\.\s*SetWhy\s*\(");
                bool said = false;
                string folder = f.Rel.Substring(0, f.Rel.LastIndexOf('/') + 1);
                foreach (SourceFile other in Scripts)
                {
                    said |= other.Rel.StartsWith(folder, StringComparison.Ordinal) && other.Rel.IndexOf('/', folder.Length) < 0 && why.IsMatch(other.CodeText);
                }
                if (!said)
                {
                    Hit("RLO-UI-019", f.Rel + " " + badge.Key, badge.Value, badge.Key + ".SetBadge has no " + badge.Key + ".SetWhy in its folder");
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// docs/standards/performance.md, RLO-PERF-004: no physics query in a frame method. The check of the frame methods reads
// only their own bodies, so a query in a helper a frame method calls is not seen there: such a helper keeps a pace of its
// own, and each is listed here with the words that show it and the words that would show it went back. Up to 1.0.44 the
// hit-and-run pursuit asked PursuitSight.Lost every frame, and Lost made a line test at every call, 60 to 144 a second.
internal static partial class Program
{
    // File under Scripts, the method, words it must hold (all), words it must not hold (any), and why.
    private static readonly (string File, string Method, string[] Must, string[] Not, string Why)[] PacedQueries =
    {
        ("Traffic/PursuitSight.cs", "Lost", new[] { "now >= _nextLook", "_nextLook = now + LookEvery;", "_blocked = Blocked(pursuer, quarry);" }, new[] { "&& Blocked(" },
            "a pursuit's line test of sight keeps its own pace, ten a second at most, however often it is asked: the hit-and-run pursuit asks every frame"),
        ("Traffic/PursuitSight.cs", "Reset", new[] { "_nextLook = 0f;", "_blocked = false;" }, new string[0],
            "a pursuit begins with a line test of its own, never the last pursuit's answer")
    };

    private static void PacedQueryChecks()
    {
        const string rule = "RLO-PERF-004";
        var files = new Dictionary<string, SourceFile>(StringComparer.Ordinal);
        foreach (SourceFile f in Scripts)
        {
            files[f.Rel] = f;
        }
        foreach ((string file, string method, string[] must, string[] not, string why) in PacedQueries)
        {
            string rel = ScriptsDir + "/" + file;
            Examine(rule, rel);
            if (!files.TryGetValue(rel, out SourceFile f))
            {
                Hit(rule, rel, 0, "the file is gone: put the list of paced queries right (StandardCheck/PacedQueryChecks.cs)");
                continue;
            }
            Match m = Regex.Match(f.CodeText, @"[\w>\]]\s+" + method + @"\s*\([^;{}]*\)\s*\{");
            if (!m.Success || !f.Block(m.Index, out int open, out int close))
            {
                Hit(rule, rel, 0, method + " is gone: put the list of paced queries right (StandardCheck/PacedQueryChecks.cs)");
                continue;
            }
            int line = f.LineAt(open);
            string body = f.CodeText.Substring(open + 1, close - open - 1);
            foreach (string word in must)
            {
                if (!body.Contains(word))
                {
                    Hit(rule, rel, line, method + " no longer holds \"" + word + "\": " + why);
                }
            }
            foreach (string word in not)
            {
                if (body.Contains(word))
                {
                    Hit(rule, rel, line, method + " holds \"" + word + "\", a query at every call: " + why);
                }
            }
        }
    }
}

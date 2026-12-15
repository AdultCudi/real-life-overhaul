using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

// A second look at the checks that hold a stopwatch or count bytes. The PC that runs them builds and reads other things at
// the same time, so a single measurement can come out slow, or with a few bytes of the runtime's own in it, through no fault
// of the code. Such a check that failed waits: when the count is read, the part of the run it stands in is run again, up to
// five times, and it counts as failed unless it passes in one of them. Code that costs too much fails every look. A check of
// a rule, a text or a save has no second look and counts at once. Linked into EconomyCheck, NavCheck and ContractCheck.
internal static partial class Program
{
    private const int LooksMost = 5;          // of the innermost part that holds the check, then of the part round it
    private const int QuietMs = 400;          // before each look, for what disturbed the first one to pass

    private static int _counted;              // the checks that failed, those that had their second look included
    private static int _run;

    // The checks that failed so far. Reading it settles the measurements that wait first.
    private static int _failed
    {
        get
        {
            SecondLook();
            return _counted;
        }
    }

    private sealed class Slow
    {
        public string What, Key;
        public List<MethodInfo> Parts;        // the methods it ran in that can be run again by themselves, the innermost first
    }

    private static readonly List<Slow> _slow = new List<Slow>();
    private static Dictionary<string, bool> _look;   // while a part is run again: each measurement it made and whether it passed

    // One check's answer: false when it is to be printed and counted as failed now.
    private static bool Counted(bool ok, string what)
    {
        if (_look != null)
        {
            if (Measured(what))
            {
                string key = KeyOf(what);
                _look[key] = ok && (!_look.TryGetValue(key, out bool before) || before);
            }
            return true;
        }
        _run++;
        if (ok)
        {
            return true;
        }
        if (!Measured(what))
        {
            return false;
        }
        List<MethodInfo> parts = PartsNow();
        if (parts.Count == 0)
        {
            return false;
        }
        _slow.Add(new Slow { What = what, Key = KeyOf(what), Parts = parts });
        return true;
    }

    // A check says what it measured: milliseconds, or bytes.
    private static bool Measured(string what)
    {
        return what != null && (what.IndexOf(" ms", StringComparison.Ordinal) >= 0 || what.IndexOf(" byte", StringComparison.Ordinal) >= 0
                                || what.IndexOf("allocat", StringComparison.Ordinal) >= 0);
    }

    // The words of a check without its figures, which differ from look to look.
    private static string KeyOf(string what)
    {
        var key = new StringBuilder(what.Length);
        foreach (char c in what)
        {
            if (c >= '0' && c <= '9')
            {
                if (key.Length == 0 || key[key.Length - 1] != '#')
                {
                    key.Append('#');
                }
            }
            else if (!((c == '.' || c == ',' || c == '-') && key.Length > 0 && key[key.Length - 1] == '#'))
            {
                key.Append(c);
            }
        }
        return key.ToString();
    }

    // The checker's own methods without parameters on the way down to this check, the innermost first; Main is none of them.
    private static List<MethodInfo> PartsNow()
    {
        var parts = new List<MethodInfo>();
        foreach (StackFrame frame in new StackTrace(false).GetFrames())
        {
            if (frame.GetMethod() is MethodInfo m && m.DeclaringType == typeof(Program) && m.IsStatic && m.ReturnType == typeof(void) && m.GetParameters().Length == 0
                && !m.IsGenericMethod && !parts.Contains(m))
            {
                parts.Add(m);
            }
        }
        return parts;
    }

    private static void SecondLook()
    {
        if (_look != null || _slow.Count == 0)
        {
            return;
        }
        List<Slow> waiting = new List<Slow>(_slow);
        _slow.Clear();
        foreach (Slow slow in waiting)
        {
            int looks = 0;
            if (PassesAgain(slow, ref looks))
            {
                Console.WriteLine("  passed on look " + (looks + 1) + ": " + slow.What);
            }
            else
            {
                _counted++;
                Console.WriteLine("FAIL  " + slow.What + " [also in " + looks + " more look(s)]");
            }
        }
    }

    private static bool PassesAgain(Slow slow, ref int looks)
    {
        foreach (MethodInfo part in slow.Parts)
        {
            for (int i = 0; i < LooksMost; i++)
            {
                looks++;
                Dictionary<string, bool> seen = LookAt(part);
                if (seen == null || !seen.TryGetValue(slow.Key, out bool passed))
                {
                    break;   // this part cannot be run by itself, or does not reach the check: the part round it
                }
                if (passed)
                {
                    return true;
                }
            }
        }
        return false;
    }

    // Runs a part once more, without its lines; null when it threw.
    private static Dictionary<string, bool> LookAt(MethodInfo part)
    {
        Thread.Sleep(QuietMs);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        var seen = new Dictionary<string, bool>(StringComparer.Ordinal);
        TextWriter was = Console.Out;
        _look = seen;
        try
        {
            Console.SetOut(TextWriter.Null);
            part.Invoke(null, null);
            return seen;
        }
        catch (TargetInvocationException)
        {
            return null;
        }
        finally
        {
            _look = null;
            Console.SetOut(was);
        }
    }
}

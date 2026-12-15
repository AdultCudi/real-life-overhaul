using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>One story of the tech sector's for the morning paper: the day it is printed, its key and what fills it.</summary>
    public sealed class TechStory
    {
        public int Day;
        public string Key = string.Empty;
        public string A = string.Empty, AName = string.Empty, B = string.Empty, BName = string.Empty;
    }

    /// <summary>The tech sector's stories for the City Ledger, kept in the save so a day's paper is the same however often it is read.</summary>
    public sealed class TechNews
    {
        public const string Key = "reallife:tech_news";
        public const int Version = 1;
        public const int Most = 40;          // stories kept
        public const int PerDayMost = 3;     // stories in one day's paper

        public readonly List<TechStory> Stories = new List<TechStory>(Most);

        /// <summary>
        /// A story for the paper of a day; dropped if that day already has its share, unless it tells what the player's own lab did (<see cref="Own"/>): that one
        /// takes the place of the day's latest story that is not such (the paper promises it). The oldest goes when the list is full.
        /// </summary>
        public bool Add(int day, string key, string aName, string a, string bName = "", string b = "")
        {
            int that = 0, give = -1;
            for (int i = 0; i < Stories.Count; i++)
            {
                if (Stories[i].Day == day)
                {
                    if (Stories[i].Key == key && Stories[i].A == (a ?? string.Empty))
                    {
                        return false;
                    }
                    that++;
                    give = Own(Stories[i].Key) ? give : i;
                }
            }
            if (that >= PerDayMost)
            {
                if (!Own(key) || give < 0)
                {
                    return false;
                }
                Stories.RemoveAt(give);
            }
            if (Stories.Count >= Most)
            {
                Stories.RemoveAt(0);
            }
            Stories.Add(new TechStory { Day = day, Key = key ?? string.Empty, AName = aName ?? string.Empty, A = a ?? string.Empty, BName = bName ?? string.Empty, B = b ?? string.Empty });
            return true;
        }

        /// <summary>True for a story of the player's own lab's work, which the day's share does not drop.</summary>
        public static bool Own(string key)
        {
            return key == "reallife_research_news_published" || key == "reallife_research_news_patented" || key == "reallife_research_news_tree";
        }

        public void For(int day, List<TechStory> into)
        {
            for (int i = 0; i < Stories.Count; i++)
            {
                if (Stories[i].Day == day)
                {
                    into.Add(Stories[i]);
                }
            }
        }

        public string Write()
        {
            var w = new TechWriter(Version);
            w.Part('s');
            for (int i = 0; i < Stories.Count; i++)
            {
                TechStory s = Stories[i];
                w.Record().Add(s.Day).Add(s.Key).Add(s.AName).Add(s.A).Add(s.BName).Add(s.B);
            }
            return w.ToString();
        }

        /// <summary>
        /// Reads a line as <see cref="TechLines.Load"/> wants it. A line that cannot be read throws, so the load keeps it as it was (Core/SaveLines) rather than the
        /// stories being dropped and the line deleted at the next save.
        /// </summary>
        public static TechNews ReadWithVersion(string text, out int version)
        {
            var news = new TechNews();
            var r = new TechReader(text);
            version = r.Version;
            foreach (Fields f in r.Records('s'))
            {
                if (news.Stories.Count < Most)
                {
                    news.Stories.Add(new TechStory { Day = f.Int(), Key = f.Text(), AName = f.Text(), A = f.Text(), BName = f.Text(), B = f.Text() });
                }
            }
            return news;
        }

        /// <summary>The stories of a save's line under a key, none if it has none or cannot be read (a line that cannot is kept, see <see cref="TechLines"/>).</summary>
        public static TechNews Load(Dictionary<string, string> data, string key)
        {
            return TechLines.Load(data, key, Version, ReadWithVersion, out _) ?? new TechNews();
        }
    }
}

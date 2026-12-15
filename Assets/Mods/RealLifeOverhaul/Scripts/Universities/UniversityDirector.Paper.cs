using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul.Schools;

namespace RealLifeOverhaul.Universities
{
    /// <summary>One piece of the City Ledger about the universities: its locale key, what fills it, and whether it leads the paper.</summary>
    public struct UniStory
    {
        public string Key;
        public Dictionary<string, string> Data;
        public bool Lead;   // the morning's front page: its first headline, which the City Ledger's account on Flare posts and the city's people answer
    }

    /// <summary>
    /// The director's part in words: the City Ledger's pieces of a morning from the news the universities kept for that day, worked out from the state alone, so the same
    /// morning gives the same paper however often it is asked: a charter given (the player's or a trust's), the league table on results day, where the player's own
    /// university finished, an audit that found grade inflation, a probation and a withdrawn charter. Where a line comes often it has several tellings, picked by a
    /// seeded roll of the day and the place. COST: nothing per frame; a pass over at most 24 pieces of news when the paper is written.
    /// </summary>
    public sealed partial class UniversityDirector
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>The morning's pieces about the universities (into the list, cleared): none while they rest.</summary>
        public static void Stories(int day, List<UniStory> into)
        {
            into.Clear();
            if (!Running)
            {
                return;
            }
            for (int i = 0; i < _state.News.Count; i++)
            {
                UniNews n = _state.News[i];
                if (n.Day == day)
                {
                    Story(n, into);
                }
            }
        }

        /// <summary>The name of a university by its place key: a league university's by the catalogue, the player's by its academy's name.</summary>
        public static string NameOf(string place)
        {
            int id = UniversityLeague.IdOf(place);
            return id >= 0 ? UniversityText.T(UniversityLeague.Def(id).Key) : NameOfPlace(place);
        }

        private static void Story(UniNews n, List<UniStory> into)
        {
            bool mine = UniversityLeague.IdOf(n.Place) < 0;
            string name = NameOf(n.Place);
            switch (n.Kind)
            {
                case UniversityLeague.NewsChartered:
                    into.Add(mine ? Piece(UniversityText.PaperChartered(n.Day, n.Place), true, "university", name, "district", DistrictOf(n.Place), "places", n.Value.ToString(Inv))
                        : Piece(UniversityText.PaperOpened, true, "university", name, "trust", SchoolsText.Owner(UniversityLeague.Def(UniversityLeague.IdOf(n.Place)).Owner),
                            "district", DistrictOf(n.Place), "places", n.Value.ToString(Inv)));
                    break;
                case UniversityLeague.NewsResults:
                    into.Add(Piece(UniversityText.PaperResults(n.Day), true, "first", name, "score", n.Value.ToString(Inv), "count", n.Count.ToString(Inv)));
                    break;
                case UniversityLeague.NewsOwn:
                    into.Add(Piece(UniversityText.PaperOwn(n.Day, n.Place, n.Other, n.Count), n.Other == 1, "university", name, "rank", n.Other.ToString(Inv), "count", n.Count.ToString(Inv),
                        "score", n.Value.ToString(Inv)));
                    break;
                case UniversityLeague.NewsAudit:
                    into.Add(Piece(UniversityText.PaperAudit(n.Day, n.Place, mine), mine, "university", name, "score", n.Value.ToString(Inv), "earned", n.Other.ToString(Inv)));
                    break;
                case UniversityLeague.NewsProbation:
                    into.Add(Piece(UniversityText.PaperProbation, false, "university", name, "score", n.Value.ToString(Inv)));
                    break;
                case UniversityLeague.NewsWithdrawn:
                    into.Add(Piece(UniversityText.PaperWithdrawn, mine, "university", name));
                    break;
            }
        }

        // The district a university stands in, in the player's words: a league university's by the catalogue, the player's by its academy (or none known).
        private static string DistrictOf(string place)
        {
            int id = UniversityLeague.IdOf(place);
            if (id >= 0)
            {
                return UniversityGame.District(UniversityLeague.Def(id).District);
            }
            UniAcademy a = AcademyOf(place);
            return a != null && a.District.Length > 0 ? UniversityGame.District(a.District) : UniversityText.T(UniversityText.PaperTheCity);
        }

        private static UniStory Piece(string key, bool lead, params string[] pairs)
        {
            var data = new Dictionary<string, string>(pairs.Length / 2);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                data[pairs[i]] = pairs[i + 1] ?? string.Empty;
            }
            return new UniStory { Key = key, Data = data, Lead = lead };
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Ledger;
using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// RLO Texts with the features whose messages it words: Flare, the phone's texts (TextsPhone), calls (TextsCalls),
        /// the city's talk (TextsCity) and the City Ledger's briefs, whose words are used only if they come before a piece
        /// of that edition is shown, so a page never changes in front of the player. Nothing per frame: a request is made
        /// when a feature makes its message.
        /// </summary>
        public static class TextsLinks
        {
            private const double LedgerSeconds = 120.0;   // real seconds an edition's briefs may take: written at dawn, read later

            private const double FirstAskWantedMs = 2.0;   // ms the session's first Flare request that goes to a model may take in its frame

            private static readonly HashSet<int> LedgerShown = new HashSet<int>();   // the editions (by day) a piece of which has been shown
            private static Action<NewsKind, UnityEngine.Vector3> _onNews;
            private static bool _cardsSaid, _firstAskSaid;   // the check lines, once a session each

            internal static void Connect()
            {
                FlareBridges.TextAsk = AskFlare;
                FlareBridges.TextKept = key => TextsDirector.Words.Store.Words(key, TextsDirector.Words.Language);   // data v6's words only in their own language
                FlareBridges.TextWants = (use, shared) => TextsDirector.Words.Wants(use, shared);
                FlareBridges.TextWhen = TextsGame.When;
                FlareBridges.TextSeconds = TextsGame.SecondsFor;
                FlareBridges.TextData = () => TextsDirector.Words.Data;
                FlareBridges.TextFriend = TextsPhone.FlareFriend;
                FlareBridges.TextListed = Listed;
                FlareBridges.TextReview = Review;
                FlareBridges.TextMove = (from, to) => TextsDirector.Words.Store.Move(from, to);
                FlareBridges.TextWritten = (intent, why) => TextsDirector.Words.CountWritten(intent, why);
                FlareBridges.TextWhyNot = use => TextsDirector.Words.WhyNotWanted(use, false);
                LedgerBridges.TextsEdition = Edition;
                LedgerBridges.TextsBody = Body;
                TextsDirector.StillThere = StillThere;
                TextCheck.Drawable = Ui.UiFonts.Draws;
                LedgerShown.Clear();
                News.ReportedAt -= _onNews ?? (_onNews = Heard);
                News.ReportedAt += _onNews;
                TextsPhone.Connect();
                TextsCalls.Connect();
                TextsCity.Connect();
                if (Settings.Texts)
                {
                    // A request's code compiled behind the loading screen (Core/LoadWarm) and the cards' table made there: the code the bridges
                    // above reach, which a feature's own walk cannot follow (CodeWarm reads calls, not a delegate's target). Flare's first look
                    // after a load asks for the words of what is due within half an hour; with its director's own code compiled ahead, that
                    // look's step ('the photos, comments and held words') was still 40.0 to 42.1 ms in six runs of 5 Dec 2026. Offline under
                    // the game's Mono the session's first request through the hub took some 200 ms after the director's warm alone, most of it
                    // TextIntents' type initialiser making the cards, and 0.5 to 1.4 ms after this one (some 0.02 ms each request after).
                    LoadWarm.Add("RLO Texts: a request's code compiled", new[] { typeof(TextsLinks), typeof(TextsHub), typeof(TextsMemory) });
                    ScenePrewarm.Add("RLO Texts: the cards' table made", MakeCards);
                }
            }

            // The cards of every intent, made once a session by TextIntents' type initialiser: behind the loading screen, not in the
            // frame of the session's first request. It makes data only; nothing of the game or the save is read.
            private static bool MakeCards()
            {
                long began = Stopwatch.GetTimestamp();
                RuntimeHelpers.RunClassConstructor(typeof(TextIntents).TypeHandle);
                if (Meta.Dev.Verbose && !_cardsSaid)
                {
                    _cardsSaid = true;
                    Logger?.Info("RLO Texts check (the cards' table): " + TextIntents.All.Count + " cards made in "
                                 + ((Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency).ToString("F1", CultureInfo.InvariantCulture)
                                 + " ms behind the loading screen, not in the frame of the session's first request.");
                }
                return true;
            }

            internal static void Disconnect()
            {
                FlareBridges.TextAsk = null;
                FlareBridges.TextKept = null;
                FlareBridges.TextWants = null;
                FlareBridges.TextWhen = null;
                FlareBridges.TextSeconds = null;
                FlareBridges.TextData = null;
                FlareBridges.TextFriend = null;
                FlareBridges.TextListed = null;
                FlareBridges.TextReview = null;
                FlareBridges.TextMove = null;
                FlareBridges.TextWritten = null;
                FlareBridges.TextWhyNot = null;
                LedgerBridges.TextsEdition = null;
                LedgerBridges.TextsBody = null;
                TextsDirector.StillThere = null;
                TextCheck.Drawable = null;
                if (_onNews != null)
                {
                    News.ReportedAt -= _onNews;
                }
                TextsPhone.Disconnect();
                TextsCalls.Disconnect();
                TextsCity.Disconnect();
            }

            // A Flare request: its person's memory on the card (a message's, never a post's), and what it was about remembered.
            private static bool AskFlare(TextRequest r)
            {
                try
                {
                    long began = _firstAskSaid ? 0L : Stopwatch.GetTimestamp();
                    SocialPerson friend = null;
                    if (r != null && r.Speaker != null && r.Speaker.Length > 1 && (r.Speaker[0] == 'f' || r.Speaker[0] == 'p')
                        && int.TryParse(r.Speaker.Substring(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int index) && SocialState.Loaded)
                    {
                        friend = SocialState.Get(index);
                    }
                    TextsMemory.Fill(r, friend);
                    bool asked = TextsDirector.Words.Ask(r, TextClock.Now);
                    TextsMemory.Spoke(r, "dm");
                    if (asked && !_firstAskSaid)
                    {
                        FirstAsk(r, began);
                    }
                    return asked;
                }
                catch (Exception e)
                {
                    Fault("RLO Texts, a Flare request", e);
                    return false;
                }
            }

            // The session's first Flare request that went to a model, timed whole in its frame: its memory, its card and its place in the
            // queue. Compiled and with the cards made behind the loading screen (Connect), it is a fraction of a millisecond.
            private static void FirstAsk(TextRequest r, long began)
            {
                _firstAskSaid = true;
                if (!Meta.Dev.Verbose)
                {
                    return;
                }
                CultureInfo c = CultureInfo.InvariantCulture;
                double ms = (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency;
                Logger?.Info("RLO Texts check (Flare's first request): " + r.Intent + " asked in " + ms.ToString("F2", c) + " ms with its memory, its card and its place in the queue (wanted under "
                             + FirstAskWantedMs.ToString("F0", c) + " ms in its frame): " + (ms <= FirstAskWantedMs ? "PASS" : "FAIL") + ".");
            }

            // The player's own crash, arrest or knock-down, for the people of their life to hear of.
            private static void Heard(NewsKind kind, UnityEngine.Vector3 where)
            {
                try
                {
                    switch (kind)
                    {
                        case NewsKind.PlayerCrash: TextsDirector.Heard("crash", SocialPlaces.StreetAt(where)); break;
                        case NewsKind.PlayerArrested: TextsDirector.Heard("arrest", null); break;
                        case NewsKind.PlayerKnocked: TextsDirector.Heard("knocked", SocialPlaces.StreetAt(where)); break;
                    }
                }
                catch (Exception e)
                {
                    Fault("RLO Texts, the player's events", e);
                }
            }

            // A review of the player's own business: the game's figures of it on the card; false for another's (the plain card).
            private static bool Review(string place, int stars, TextSlots slots)
            {
                try
                {
                    BuildingRegistration reg = FlareGame.Business(place);
                    if (reg == null || !TextsGame.Figures(reg, out int service, out int pricing, out int cleanliness, out int interior, out int crowd))
                    {
                        return false;
                    }
                    slots.Set("service", TextWords.Rating(service)).Set("prices", TextWords.Rating(pricing)).Set("cleanliness", TextWords.Rating(cleanliness))
                        .Set("interior", TextWords.Rating(interior)).Set("about", TextsCityRules.ReviewAbout(stars, service, pricing, cleanliness, interior));
                    if (crowd != 0)
                    {
                        slots.Set("crowd", crowd > 0 ? "busy" : "quiet");
                    }
                    return true;
                }
                catch (Exception e)
                {
                    Fault("RLO Texts, a review's figures", e);
                    return false;
                }
            }

            // The player's listed company's name (a rival's stake in it or bid for it names it); null while there is none.
            private static string Listed()
            {
                try
                {
                    Markets.Stock own = Markets.MarketDirector.Instance != null ? Markets.MarketDirector.Instance.MyCompany : null;
                    return own != null && !string.IsNullOrEmpty(own.Name) ? own.Name : null;
                }
                catch (Exception e)
                {
                    Fault("RLO Texts, the listed company's name", e);
                    return null;
                }
            }

            // A piece's words as the page draws it; drawing marks its edition shown, after which no new words are taken for it.
            private static string Body(LedgerPiece p)
            {
                try
                {
                    int day = LedgerDirector.Instance != null ? LedgerDirector.Instance.DayOf(p) : -1;
                    if (p == null || day < 0)
                    {
                        return null;
                    }
                    LedgerShown.Add(day);
                    return TextsDirector.Words.Store.Words(TextsMapRules.LedgerKey(day, p.Key, p.Data), TextsDirector.Words.Language);
                }
                catch (Exception e)
                {
                    Fault("RLO Texts, a City Ledger piece's words", e);
                    return null;
                }
            }

            // The City Ledger's economy briefs of an edition, asked as it is written.
            private static void Edition(LedgerEdition e)
            {
                try
                {
                    bool shared = GoingPublic.InSession;
                    if (e == null || !TextsDirector.Words.Wants(TextUse.Ledger, shared))
                    {
                        return;
                    }
                    int day = e.Day;
                    LedgerShown.Remove(day);   // written again: a new edition of the day
                    for (int i = 0; i < e.Pieces.Count; i++)
                    {
                        LedgerPiece p = e.Pieces[i];
                        string intent = p != null ? TextsMapRules.Ledger(p.Key) : null;
                        if (intent == null)
                        {
                            continue;
                        }
                        var r = new TextRequest
                        {
                            Use = TextUse.Ledger, Intent = intent, Key = TextsMapRules.LedgerKey(day, p.Key, p.Data), Speaker = "ledger", Priority = TextPriority.Background,
                            Seconds = LedgerSeconds, Keep = !shared, Shared = shared, Day = day, Done = words => { },
                            Wanted = () => !LedgerShown.Contains(day)   // once a piece of the edition is shown, its words stay as shown
                        };
                        r.Who.When = TextsGame.When();
                        string change = p.Value("change"), points = p.Value("points"), district = p.Value("district");
                        if (change != null)
                        {
                            r.Slots.Set("change", change);
                        }
                        if (points != null)
                        {
                            r.Slots.Set("points", points);
                        }
                        if (district != null)
                        {
                            r.Slots.Set("district", district);
                        }
                        TextsDirector.Words.Ask(r, TextClock.Now);
                    }
                }
                catch (Exception ex)
                {
                    Fault("RLO Texts, the City Ledger", ex);
                }
            }

            /// <summary>
            /// Whether the game still has what a kept text belongs to: a Flare post ("fp:id"), a reply ("fr:post:person"), a
            /// comment ("fc:post:slot:who"), an answer ("fa:reply"), a message ("fd:with:at") or an edition ("lp:day:hash").
            /// While Flare or the paper is not running, its texts are kept.
            /// </summary>
            public static bool StillThere(string key)
            {
                try
                {
                    if (key == null || key.Length < 4)
                    {
                        return false;
                    }
                    string[] f = key.Split(':');
                    switch (f[0])
                    {
                        case "fp":
                        case "fr":
                        case "fc":
                        case "fa":
                            FlareFile file = FlareDirector.Instance?.File;
                            return file == null || (f.Length >= 2 && int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) && file.Post(id) != null);
                        case "fd":
                            FlareFile dms = FlareDirector.Instance?.File;
                            if (dms == null)
                            {
                                return true;
                            }
                            int cut = key.LastIndexOf(':');
                            string with = key.Substring(3, Math.Max(0, cut - 3));
                            if (!long.TryParse(key.Substring(cut + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out long at))
                            {
                                return false;
                            }
                            for (int i = 0; i < dms.Net.Dms.Count; i++)
                            {
                                if (dms.Net.Dms[i].At == at && dms.Net.Dms[i].With == with)
                                {
                                    return true;
                                }
                            }
                            return false;
                        case "lp":
                            LedgerDirector ledger = LedgerDirector.Instance;
                            return ledger == null || ledger.State == null
                                   || (f.Length >= 2 && int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int day) && ledger.HasDay(day));
                        default:
                            return false;   // nothing else is kept
                    }
                }
                catch (Exception e)
                {
                    Fault("RLO Texts, letting kept texts go", e);
                    return true;
                }
            }
        }
    }
}

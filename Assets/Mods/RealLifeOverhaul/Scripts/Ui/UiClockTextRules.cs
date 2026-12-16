using System.Collections.Generic;
using System.Text;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The texts of the mod that hold a time of day typed into them ("between 9:00 and 17:00"), and the turning of those times into the 12 hour clock the game's
    /// options offer ("09:00 AM and 05:00 PM"). A text with a placeholder in place of its time needs none of this: the code writes that time itself (UiClock).
    /// Game-free, so the checks can run it on every language; <see cref="Twelve"/> is run once for each text when the option is turned on or the language changes
    /// (Meta/ClockTextsGame), never per frame.
    /// </summary>
    public static class UiClockTextRules
    {
        /// <summary>
        /// The keys of en.json whose text holds a typed time of day, apart from <see cref="LeftAlone"/>. A language that writes the time another way (17h, 17 Uhr
        /// without the colon, the Chinese hour mark) keeps its own form: only a colon time is turned. The check of the sources (UiSeamClockChecks) holds this list to en.json
        /// word for word, naming the keys that are missing or stale.
        /// </summary>
        public static readonly string[] Keys =
        {
            "reallife_ev_hm08", "reallife_ev_pt10", "reallife_news_none", "reallife_travel_desk_nights", "reallife_travel_desk_nights_long",
            "reallife_justice_test_date_set", "reallife_justice_test_date_warrant", "reallife_justice_counsel_date",
            "reallife_justice_counsel_warrant", "reallife_justice_toast_today", "reallife_justice_toast_last_hour", "reallife_text_justice_date",
            "reallife_text_justice_tomorrow", "reallife_text_justice_today", "reallife_text_justice_warrant", "reallife_justice_brief_warrant",
            "reallife_justice_brief_today", "reallife_justice_file_case_warrant", "reallife_justice_file_case_date",
            "reallife_justice_file_case_today", "reallife_justice_act_video_hint", "reallife_justice_refused_night", "reallife_guide_jobs",
            "reallife_civic_policy_permits_up_fx", "reallife_civic_policy_permits_down_fx", "reallife_civic_polls_open",
            "reallife_civic_polls_open_plain", "reallife_civic_volunteer_offer", "reallife_civic_volunteer_hours", "reallife_civic_vote_closed",
            "reallife_civic_topic_election_today", "reallife_civic_topic_election_today_voted", "reallife_civic_pending_head",
            "reallife_civic_site_quiet", "reallife_civic_complain_offer", "reallife_civic_complain_offer_strict", "reallife_civic_complaint_upheld",
            "reallife_family_plan_booked_agency", "reallife_family_plan_booked_self", "reallife_family_plan_booked_self_flowers",
            "reallife_family_adopt_filed", "reallife_family_adopt_visit_moved", "reallife_family_adopt_matched", "reallife_family_adopt_meet_moved",
            "reallife_family_checkup_due", "reallife_family_night_1", "reallife_family_school_play_invite", "reallife_family_parents_evening_invite",
            "reallife_family_birthday_venue_booked", "reallife_family_counselling_booked", "reallife_guide_careers", "reallife_justice_card_open",
            "reallife_guide_tech_sector", "reallife_civic_office_rally_hours", "reallife_civic_office_race_days", "reallife_mgr_undo_locked",
            "reallife_lmk_paper_opening", "reallife_bld_track_opening_today", "reallife_bld_notice_opening_eve", "reallife_guide_trips",
            "reallife_opt_tip_living_trips", "reallife_news_paper_quiet_body", "reallife_ui_bizops_today_not_yet", "reallife_ui_shop_night",
            "reallife_guide_rivals_seen", "reallife_seen_test_nobody", "reallife_guide_schools"
        };

        /// <summary>
        /// Texts with a colon figure that is not a time of day the player reads, and so are not turned: reallife_ev_wk11 tells of a clock stuck at 3:40 (the figures are the
        /// story), reallife_phonecam_aspect_916 is a picture's ratio (9:16), and reallife_guide_photos holds the ratios 16:9, 1:1 and 9:16 of the same page.
        /// </summary>
        public static readonly string[] LeftAlone = { "reallife_ev_wk11", "reallife_phonecam_aspect_916", "reallife_guide_photos" };

        /// <summary>
        /// A text with each typed time "h:mm" or "hh:mm" written as the game's 12 hour clock writes it (UiClockRules.Format): "9:00" as "09:00 AM", "17:00" as "05:00 PM",
        /// "24:00" (the end of a day) as "12:00 AM". Left as they are: a figure with another digit beside it or a colon or a point after it ("1:1:1", "12:345", "9:00.5"),
        /// a placeholder and its text, an hour past 24 and a minute past 59. The same text (not a copy) where it holds no time, with no allocation.
        /// </summary>
        public static string Twelve(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }
            StringBuilder made = null;
            int copied = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (!IsDigit(text[i]) || (i > 0 && (IsDigit(text[i - 1]) || text[i - 1] == ':' || text[i - 1] == '.' || text[i - 1] == '{')))
                {
                    continue;
                }
                int at = i, hour = text[at++] - '0';
                if (at < text.Length && IsDigit(text[at]))
                {
                    hour = hour * 10 + text[at++] - '0';
                }
                if (at + 2 >= text.Length || text[at] != ':' || !IsDigit(text[at + 1]) || !IsDigit(text[at + 2]))
                {
                    continue;
                }
                int minute = (text[at + 1] - '0') * 10 + text[at + 2] - '0', end = at + 3;
                bool more = end < text.Length && (IsDigit(text[end]) || text[end] == ':' || (text[end] == '.' && end + 1 < text.Length && IsDigit(text[end + 1])));
                if (more || hour > 24 || minute > 59 || (hour == 24 && minute != 0))
                {
                    i = end - 1;
                    continue;
                }
                made = made ?? new StringBuilder(text.Length + 16);
                made.Append(text, copied, i - copied).Append(UiClockRules.Format(hour, minute, true));
                copied = end;
                i = end - 1;
            }
            if (made == null)
            {
                return text;
            }
            return made.Append(text, copied, text.Length - copied).ToString();
        }

        /// <summary>A text as <see cref="Set"/> wrote it on the 12 hour clock, and as it was before.</summary>
        public readonly struct Written
        {
            public readonly string Before, Now;

            public Written(string before, string now)
            {
                Before = before;
                Now = now;
            }
        }

        /// <summary>
        /// The texts of <see cref="Keys"/> in every table written on the 12 hour clock (true) or put back as they were (false); <paramref name="kept"/> holds what was
        /// written over, by language and key, and is this method's alone. It can be asked again after any change of the game's options: a text that still reads as it
        /// was written here is this mod's and is never turned a second time, and one that does not has come with a table made anew and is the one to start from.
        /// Returns how many texts it turned or put back.
        /// </summary>
        public static int Set(Dictionary<string, Dictionary<string, string>> tables, Dictionary<(string, string), Written> kept, bool twelve)
        {
            int changed = 0;
            foreach (KeyValuePair<string, Dictionary<string, string>> language in tables)
            {
                Dictionary<string, string> table = language.Value;
                for (int k = 0; table != null && k < Keys.Length; k++)
                {
                    string key = Keys[k];
                    if (!table.TryGetValue(key, out string now))
                    {
                        continue;
                    }
                    (string, string) id = (language.Key, key);
                    bool ours = kept.TryGetValue(id, out Written written) && now == written.Now;
                    if (ours && twelve)
                    {
                        continue;   // already turned
                    }
                    if (ours)
                    {
                        table[key] = written.Before;
                        changed++;
                    }
                    kept.Remove(id);
                    string turned = twelve ? Twelve(now) : now;
                    if (turned != now)
                    {
                        kept[id] = new Written(now, turned);
                        table[key] = turned;
                        changed++;
                    }
                }
            }
            return changed;
        }

        private static bool IsDigit(char c) => c >= '0' && c <= '9';
    }
}

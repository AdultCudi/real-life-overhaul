using System;
using System.Collections.Generic;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Economy;

namespace RealLifeOverhaul.Ui
{
    internal sealed partial class CompanyLive
    {
        private const int CrewShown = 4, LogShown = 5;

        // Each kind of manager's decision has its own glyph (one glyph, one role).
        private static readonly UiIcon[] TaskIcons =
        {
            UiIcon.Coin, UiIcon.Handshake, UiIcon.Clock, UiIcon.ShieldCheck, UiIcon.Package, UiIcon.Tag, UiIcon.Calendar, UiIcon.People, UiIcon.Megaphone, UiIcon.Key, UiIcon.Star
        };

        private void ReadManagers(CompanyFacts f, CompanyDirector d, CompanyView v, Words w)
        {
            CompanyManagersFacts m = f.Managers;
            if (!d.ManagersOn || d.ManagerData == null)
            {
                m.PartOff = true;
                m.OffTitle = w.T("reallife_co_tab_managers", "Managers");
                m.OffBody = CompanyText.T("reallife_mgr_off");
                return;
            }
            m.Deep = f.Deep;
            if (v.Sub[CompanyView.Managers] != CompanyView.SubMain && ReadManagersSub(m, d, v, w))
            {
                return;
            }
            BuildTree(m, d, w);
            string pick = v.Pick[CompanyView.Managers] ?? string.Empty;
            bool known = false;
            for (int i = 0; i < m.TreeIds.Length; i++)
            {
                known |= m.TreeIds[i] == pick && m.Tree[i].Kind != UiOrgKind.Caption;
            }
            if (!known)
            {
                pick = FirstPickable(m);   // the first manager, else the owner: a page is always in view
                v.Pick[CompanyView.Managers] = pick;
            }
            m.Chosen = pick;
            m.Profile = ProfileOf(d, pick, w);
            m.TreeFoot = d.HierarchyOn ? w.T("reallife_co_open_policy", "Open the policy centre") : null;
            m.TreeTitle = w.T("reallife_co_who_decides", "Who decides what");
            m.Empty = w.T("reallife_co_mgr_none_body", "Pick a person in the tree to see what they decide, what they may spend and how they are doing.");
        }

        private static string FirstPickable(CompanyManagersFacts m)
        {
            for (int i = 0; i < m.Tree.Length; i++)
            {
                if (m.TreeIds[i].StartsWith("mgr:", StringComparison.Ordinal))
                {
                    return m.TreeIds[i];
                }
            }
            for (int i = 0; i < m.Tree.Length; i++)
            {
                if (m.Tree[i].Kind != UiOrgKind.Caption)
                {
                    return m.TreeIds[i];
                }
            }
            return string.Empty;
        }

        // ------------------------------------------------------------------------------------------------- the tree

        // Who decides what: the owner, the executives in their seats (Deep Mode), the managers of each place with their crew under them, and the posts nobody holds.
        private void BuildTree(CompanyManagersFacts m, CompanyDirector d, Words w)
        {
            var nodes = new List<UiOrgNode>(48);
            var ids = new List<string>(48);
            HierarchyState h = d.HierarchyOn ? d.HierarchyData : null;
            bool exec = h != null && h.Deep;
            string owner = CompanyGame.OwnerName() ?? w.T("reallife_hier_you", "You");
            nodes.Add(Caption(w.T("reallife_co_tree_owner", "Owner")));
            ids.Add("cap:owner");
            FaceSources.Player(owner);
            nodes.Add(new UiOrgNode
            {
                Kind = UiOrgKind.Person, Level = 0, Name = owner, Sub = w.F("reallife_co_tree_owner_sub", "Owner, all {count} businesses", "count", d.Shops.Count.ToString()),
                Hue = UiColour.HueOf(owner), Ring = UiRole.Ok, HasKids = false
            });
            ids.Add("own");
            ExecutiveFile coo = null;
            if (exec)
            {
                nodes.Add(Caption(w.T("reallife_co_tree_executive", "Executive")));
                ids.Add("cap:exec");
                foreach (ExecSeat seat in ExecutiveHiring.Seats)
                {
                    ExecutiveFile x = h.Executive(seat);
                    coo = seat == ExecSeat.Coo ? x : coo;
                    if (x == null)
                    {
                        nodes.Add(new UiOrgNode { Kind = UiOrgKind.Post, Level = 1, Name = CompanyDirector.SeatName(seat), Sub = w.T("reallife_mgr_empty_post", "Empty post"),
                            Right = w.T("reallife_co_tree_hire", "Appoint") });
                        ids.Add("seat:" + (int)seat);
                        continue;
                    }
                    int managersUnder = seat == ExecSeat.Coo ? CountManagers(d) : 0;
                    nodes.Add(new UiOrgNode
                    {
                        Kind = UiOrgKind.Person, Level = 1, Name = x.Name, Face = FaceKeyed(x.Name, x.Id), Sub = CompanyDirector.SeatName(seat), Hue = UiColour.HueOf(x.Name),
                        Ring = x.Seen ? UiRole.Ok : UiRole.Warn,
                        Right = seat == ExecSeat.Coo ? w.F("reallife_co_tree_managers", "{count} managers", "count", managersUnder.ToString()) : null, HasKids = seat == ExecSeat.Coo
                            && managersUnder > 0
                    });
                    ids.Add("exe:" + (int)seat);
                    if (seat == ExecSeat.Coo)
                    {
                        AddManagers(nodes, ids, d, w, 2);
                    }
                }
            }
            if (!exec || coo == null)
            {
                if (exec)
                {
                    // Without a chief operating officer the managers stand under the owner as without Deep Mode.
                    RemoveManagersAfterExecutives(nodes, ids);
                }
                AddManagers(nodes, ids, d, w, 1);
            }
            var posts = new List<string>(4);
            for (int i = 0; i < d.Managed.Count; i++)
            {
                if (d.Managed[i].Own == null)
                {
                    posts.Add(d.Managed[i].Place.Place);
                }
            }
            if (posts.Count > 0)
            {
                nodes.Add(Caption(w.T("reallife_co_tree_open_posts", "Open posts")));
                ids.Add("cap:posts");
                for (int i = 0; i < posts.Count; i++)
                {
                    ManagedPlace mp = d.ManagedAt(posts[i]);
                    nodes.Add(new UiOrgNode
                    {
                        Kind = UiOrgKind.Post, Level = 1, Name = mp.Place.Name, Sub = CompanyApp.PlaceKindName(mp.Kind) + ", "
                            + CompanyText.District(mp.District),
                        Right = w.T("reallife_co_tree_hire", "Appoint")
                    });
                    ids.Add("post:" + posts[i]);
                }
            }
            if (d.ManagerLeftOut > 0)
            {
                // As the old directory says it: a place past the most the company reads has no row and no open post here, so a player would look for it in vain.
                nodes.Add(Caption(CompanyText.T("reallife_mgr_left_out", "count", d.ManagerLeftOut.ToString(), "most", CompanyCatalogue.PlacesMost.ToString())));
                ids.Add("cap:left");
            }
            m.Tree = nodes.ToArray();
            m.TreeIds = ids.ToArray();
            TreeFilters(m, d, h);
        }

        // What the tree's two filters read, one entry for each row: the area of a place, a region or an open post by its name, and whether something at the place waits for the owner.
        // An area is the region a place is in (a district's own name unless the player made a region of it), the same name a region's own row gives, so that a region's row and
        // its places match one chip. The areas are those of every place the company has (the most it reads is CompanyCatalogue.PlacesMost), in order of first appearance.
        private static void TreeFilters(CompanyManagersFacts m, CompanyDirector d, HierarchyState h)
        {
            int n = m.TreeIds.Length;
            m.TreeDistricts = new string[n];
            m.TreeNeeds = new bool[n];
            var districts = new List<string>(8);
            for (int i = 0; i < n; i++)
            {
                string id = m.TreeIds[i];
                string where = null;
                if (id.StartsWith("mgr:", StringComparison.Ordinal) || id.StartsWith("post:", StringComparison.Ordinal))
                {
                    ManagedPlace mp = d.ManagedAt(id.Substring(id.IndexOf(':') + 1));
                    where = mp != null ? CompanyDirector.AreaName(d.AreaOf(mp)) : null;
                    m.TreeNeeds[i] = h != null && id[0] == 'm' && OpenAsksOf(h, id.Substring(4)) > 0;
                }
                else if (id.StartsWith("reg:", StringComparison.Ordinal))
                {
                    where = CompanyDirector.AreaName(id.Substring(4));
                    m.TreeNeeds[i] = false;
                }
                m.TreeDistricts[i] = where;
                if (where != null && !districts.Contains(where))
                {
                    districts.Add(where);
                }
            }
            m.Districts = districts.ToArray();
        }

        private static UiOrgNode Caption(string name) => new UiOrgNode { Kind = UiOrgKind.Caption, Name = name };

        // Every manager the company has: a place's, and a district's regional manager. The sidebar, the head line, the tree and the owner's page all say this number, so that none of them
        // counts the regional managers and the next does not.
        private static int CountManagers(CompanyDirector d)
        {
            int n = 0;
            for (int i = 0; i < d.Managed.Count; i++)
            {
                n += d.Managed[i].Own != null ? 1 : 0;
            }
            ManagerState ms = d.ManagerData;
            for (int i = 0; ms != null && i < ms.Managers.Count; i++)
            {
                n += ms.Managers[i].Region ? 1 : 0;
            }
            return n;
        }

        // Rows of the executives were added before the managers only when a COO stood; without one the managers go straight under the owner.
        private static void RemoveManagersAfterExecutives(List<UiOrgNode> nodes, List<string> ids)
        {
            for (int i = nodes.Count - 1; i >= 0; i--)
            {
                string id = ids[i];
                if (id.StartsWith("mgr:", StringComparison.Ordinal) || id.StartsWith("reg:", StringComparison.Ordinal) || id.StartsWith("crew:", StringComparison.Ordinal)
                    || id.StartsWith("more:", StringComparison.Ordinal))
                {
                    nodes.RemoveAt(i);
                    ids.RemoveAt(i);
                }
            }
        }

        // One regional post for each district that has a manager of a place to look over, as the old directory's regional group lists the districts: the regional manager in it
        // with the district and its places, or the empty post to appoint into. A district with no manager of a place yet has nobody for a regional manager to look over, so its
        // open posts are the place posts below. A regional manager is always shown, in a district the company no longer has places in too, so that nobody paid is hidden.
        // Both keep the id "reg:" + district.
        private void AddRegions(List<UiOrgNode> nodes, List<string> ids, CompanyDirector d, Words w, int level)
        {
            IReadOnlyList<string> areas = d.ManagerDistricts;
            for (int i = 0; i < areas.Count; i++)
            {
                ManagerFile r = d.RegionOf(areas[i]);
                if (r != null || HasPlaceManager(d, areas[i]))
                {
                    AddRegion(nodes, ids, d, w, level, areas[i], r);
                }
            }
            ManagerState ms = d.ManagerData;
            for (int i = 0; ms != null && i < ms.Managers.Count; i++)
            {
                ManagerFile r = ms.Managers[i];
                if (r.Region && !d.HasDistrict(r.Place))
                {
                    AddRegion(nodes, ids, d, w, level, r.Place, r);
                }
            }
        }

        private static bool HasPlaceManager(CompanyDirector d, string area)
        {
            for (int i = 0; i < d.Managed.Count; i++)
            {
                if (d.Managed[i].Own != null && d.Managed[i].Area == area)
                {
                    return true;
                }
            }
            return false;
        }

        private void AddRegion(List<UiOrgNode> nodes, List<string> ids, CompanyDirector d, Words w, int level, string area, ManagerFile r)
        {
            string district = CompanyDirector.AreaName(area);
            if (r == null)
            {
                nodes.Add(new UiOrgNode { Kind = UiOrgKind.Post, Level = level, Name = w.F("reallife_co_tree_region_post", "Regional manager, {district}", "district", district),
                    Sub = w.T("reallife_mgr_empty_post", "No manager"), Right = w.T("reallife_co_tree_hire", "Appoint") });
                ids.Add("reg:" + area);
                return;
            }
            int places = 0;
            for (int i = 0; i < d.Managed.Count; i++)
            {
                places += d.Managed[i].Area == area ? 1 : 0;
            }
            nodes.Add(new UiOrgNode
            {
                Kind = UiOrgKind.Person, Level = level, Name = r.Name, Face = FaceKeyed(r.Name, r.Id), Sub = w.F("reallife_co_tree_region", "Regional, {district}", "district", district),
                Hue = UiColour.HueOf(r.Name),
                Ring = CompanyDirector.Sick(r) ? UiRole.Warn : UiRole.Ok, Right = w.F("reallife_co_tree_places", "{count} places", "count", places.ToString())
            });
            ids.Add("reg:" + area);
        }

        // A manager for each place that has one, with up to a few of their crew under them.
        private void AddManagers(List<UiOrgNode> nodes, List<string> ids, CompanyDirector d, Words w, int level)
        {
            CompanyState s = d.State;
            AddRegions(nodes, ids, d, w, level);
            for (int i = 0; i < d.Managed.Count; i++)
            {
                ManagedPlace mp = d.Managed[i];
                if (mp.Own == null)
                {
                    continue;
                }
                ManagerFile own = mp.Own;
                int crew = 0;
                for (int k = 0; k < s.Staff.Count; k++)
                {
                    crew += s.Staff[k].Place == mp.Place.Place && s.Staff[k].Id != own.Id ? 1 : 0;
                }
                PostState post = d.PostOf(mp);
                nodes.Add(new UiOrgNode
                {
                    Kind = UiOrgKind.Person, Level = level, Name = own.Name, Face = FaceKeyed(own.Name, own.Id), Sub = mp.Place.Name, Hue = UiColour.HueOf(own.Name),
                    Ring = post == PostState.InPost ? UiRole.Ok : UiRole.Warn,
                    Right = w.F("reallife_co_tree_staff", "{count} staff", "count", (crew + 1).ToString()), HasKids = crew > 0   // the staff of the place, the manager among them, as its page counts
                });
                ids.Add("mgr:" + mp.Place.Place);
                int shown = 0;
                for (int k = 0; k < s.Staff.Count && shown < 3; k++)
                {
                    StaffFile p = s.Staff[k];
                    if (p.Place != mp.Place.Place || p.Id == own.Id)
                    {
                        continue;
                    }
                    nodes.Add(new UiOrgNode
                    {
                        Kind = UiOrgKind.Person, Level = level + 1, Name = p.Name, Face = FaceKeyed(p.Name, p.Id), Hue = UiColour.HueOf(p.Name), Ring = UiRole.None,
                        Right = CompanyGame.SkillName(p.Id)
                    });
                    ids.Add("crew:" + p.Id);
                    shown++;
                }
                if (crew > shown)
                {
                    nodes.Add(new UiOrgNode { Kind = UiOrgKind.More, Level = level + 1, Name = w.F("reallife_co_and_more", "and {count} more", "count", (crew - shown).ToString()) });
                    ids.Add("more:" + mp.Place.Place);
                }
            }
        }

        // ------------------------------------------------------------------------------------------------- a profile

        private CompanyProfile ProfileOf(CompanyDirector d, string id, Words w)
        {
            if (id.StartsWith("mgr:", StringComparison.Ordinal))
            {
                ManagedPlace mp = d.ManagedAt(id.Substring(4));
                return mp != null && mp.Own != null ? ManagerProfile(d, mp, w) : null;
            }
            if (id.StartsWith("exe:", StringComparison.Ordinal))
            {
                int seat;
                int.TryParse(id.Substring(4), out seat);
                ExecutiveFile x = d.HierarchyOn ? d.HierarchyData.Executive((ExecSeat)seat) : null;
                return x != null ? ExecutiveProfile(d, x, w) : null;
            }
            if (id.StartsWith("reg:", StringComparison.Ordinal))
            {
                string area = id.Substring(4);
                ManagerFile r = d.RegionOf(area);
                return r != null ? RegionProfile(d, r, w) : d.HasDistrict(area) ? RegionPostProfile(d, area, w) : null;
            }
            if (id.StartsWith("crew:", StringComparison.Ordinal))
            {
                StaffFile p = d.State.Employee(id.Substring(5));
                return p != null ? CrewProfile(d, p, w) : null;
            }
            if (id.StartsWith("post:", StringComparison.Ordinal))
            {
                ManagedPlace mp = d.ManagedAt(id.Substring(5));
                return mp != null ? PostProfile(d, mp, w) : null;
            }
            if (id.StartsWith("seat:", StringComparison.Ordinal))
            {
                int seat;
                int.TryParse(id.Substring(5), out seat);
                return SeatProfile(d, (ExecSeat)seat, w);
            }
            return OwnerProfile(d, w);
        }

        // The manager of a place, as the mockup has it: their facts, the question waiting, what they decide, their limits, how they do, their log and their crew.
        // A manager's count of decisions: "1 decision" has a text of its own.
        private static string Decisions(Words w, int n)
        {
            return n == 1 ? w.T("reallife_co_f_decisions_one", "1 decision") : w.F("reallife_co_f_decisions", "{count} decisions", "count", n.ToString());
        }

        private CompanyProfile ManagerProfile(CompanyDirector d, ManagedPlace mp, Words w)
        {
            ManagerFile m = mp.Own;
            string place = mp.Place.Place;
            PostState post = d.PostOf(mp);
            int asked = d.HierarchyOn ? OpenAsksOf(d.HierarchyData, place) : 0;
            var p = new CompanyProfile
            {
                Id = "mgr:" + place, Name = m.Name, Hue = UiColour.HueOf(m.Name), Ring = post == PostState.InPost ? UiRole.Ok : UiRole.Warn,
                Role = w.F("reallife_co_role_manager", "Manager, {place}", "place", mp.Place.Name),
                Status = CompanyText.T(post == PostState.InPost ? "reallife_mgr_in_post" : "reallife_mgr_off_sick"), StatusTone = post == PostState.InPost ? UiRole.Ok : UiRole.Warn
            };
            p.Face = FaceKeyed(m.Name, m.Id);
            p.FactLabels = new[] { w.T("reallife_co_f_manager_since", "Manager since"), w.T("reallife_co_f_wage", "Wage"), w.T("reallife_co_f_this_month", "This month"), w.T("reallife_co_f_asked",
                "Asked you") };
            p.FactValues = new[] { CompanyText.Day(m.From), w.PerHour(d.PayOf(m)), Decisions(w, m.Decided), asked.ToString() };
            // The question waiting for the owner, if there is one.
            if (asked > 0)
            {
                Escalation e = OwnerEscalationAt(d, place);
                if (e != null)
                {
                    p.WaitingText = asked == 1 ? w.T("reallife_co_one_waiting", "1 question waiting for you") : w.F("reallife_co_n_waiting", "{count} questions waiting for you", "count",
                        asked.ToString());
                    p.WaitingLine = CompanyApp.EscalationSays(d, e);
                    p.Waiting = Btn(w.T("reallife_co_answer", "Answer"), UiButtonKind.Primary, CompanyAct.Of(CompanyDo.Go, "card", e.Id), UiAction.Alt);
                }
            }
            // What they decide: a switch for every kind the place has.
            p.TasksTitle = w.F("reallife_co_decisions_owns", "Decisions {name} owns", "name", FirstName(m.Name));
            p.TasksHint = w.F("reallife_co_switch_hint", "Switch on = {name} decides", "name", FirstName(m.Name));
            int kinds = ManagerRules.Kinds(mp.Kind), blocked = d.ManagerBlocked(mp);
            var tasks = new List<CompanyTask>(ManagerTaskCount);
            for (int t = 0; t < (int)ManagerTask.Count; t++)
            {
                ManagerTask task = (ManagerTask)t;
                if (!ManagerRules.Has(kinds, task))
                {
                    continue;
                }
                bool on = ManagerRules.Has(m.Tasks, task);
                string wait = on && (blocked & (1 << t)) != 0 ? CompanyApp.TaskWaits(t) : null;
                tasks.Add(new CompanyTask
                {
                    Id = place + ":" + t, Icon = TaskIcons[Math.Min(t, TaskIcons.Length - 1)], Title = CompanyApp.TaskTitle(t), Line = wait ?? CompanyApp.TaskLine(m, task), On = on,
                    Who = on ? FirstName(m.Name) : w.T("reallife_hier_you", "You"), Act = CompanyAct.Of(CompanyDo.TaskSet, place, t, on ? 0 : 1)
                });
            }
            p.Tasks = tasks.ToArray();
            // Limits: the ones that matter for what is switched on; the rest are on the kind's own page.
            var limits = new List<CompanyLimit>(3);
            if (ManagerRules.Has(m.Tasks, ManagerTask.Raises) || ManagerRules.Has(m.Tasks, ManagerTask.Offers))
            {
                limits.Add(LimitOf(d, place, CompanyDirector.LimitWage, w));
            }
            if (ManagerRules.Has(m.Tasks, ManagerTask.Overtime) || ManagerRules.Has(m.Tasks, ManagerTask.Hiring))
            {
                limits.Add(LimitOf(d, place, CompanyDirector.LimitBudget, w));
            }
            p.Limits = limits.ToArray();
            p.LimitsTitle = w.T("reallife_co_limits_title", "Limits and where questions go");
            p.LimitsAll = Btn(w.T("reallife_co_all_limits", "All limits"), UiButtonKind.Quiet, CompanyAct.Of(CompanyDo.Go, "mgr:" + place, CompanyView.Managers, CompanyView.SubTask, 0));
            // Where a question they cannot decide goes: to you, or after a day to the executive of its area.
            if (d.HierarchyOn && d.HierarchyData.Deep)
            {
                ExecutiveFile any = d.HierarchyData.Executives.Count > 0 ? d.HierarchyData.Executives[0] : null;
                if (any != null)
                {
                    p.RouteTitle = w.F("reallife_co_route_title", "Questions {name} cannot decide go to", "name", FirstName(m.Name));
                    p.RouteSub = w.F("reallife_co_route_sub", "{name} picks up what you leave for a day", "name", any.Name);
                    p.RouteOptions = new[] { w.T("reallife_hier_you", "You"), any.Name };
                    p.RouteChosen = m.HandDown ? 1 : 0;
                    p.RouteActs = new[] { CompanyAct.Of(CompanyDo.TaskSet, place, -1, 0), CompanyAct.Of(CompanyDo.TaskSet, place, -1, 1) };
                }
            }
            // How they are doing, as grades; a grade with nothing behind it yet is left out, never shown as a zero.
            var labels = new List<string>(4);
            var values = new List<int>(4);
            int review = mp.Region != null && !CompanyDirector.Sick(mp.Region) ? mp.Region.Skill : 0;
            Grade(labels, values, w.T("reallife_co_g_judgement", "Judgement"), ManagerRules.Judgement(m.Skill, review, m.Decided, m.Mistakes));
            Grade(labels, values, w.T("reallife_co_g_speed", "Speed"), ManagerRules.Speed(m.Speeds));
            Grade(labels, values, w.T("reallife_co_g_thrift", "Thrift"), ManagerRules.Thrift(m.Spent, d.BudgetOf(m)));
            int count, standing = d.StandingAt(place, out count);
            Grade(labels, values, w.T("reallife_co_g_morale", "Crew morale"), ManagerRules.Morale(standing, count));
            p.GradesTitle = w.F("reallife_co_how_doing", "How {name} is doing", "name", FirstName(m.Name));
            p.GradeLabels = labels.ToArray();
            p.GradeValues = values.ToArray();
            // Their log: what they decided here, newest first.
            ManagerState ms = d.ManagerData;
            var log = new List<CompanyDone>(LogShown);
            int total = 0;
            for (int i = ms.Decisions.Count - 1; i >= 0; i--)
            {
                if (ms.Decisions[i].Place != place)
                {
                    continue;
                }
                total++;
                if (log.Count < LogShown)
                {
                    log.Add(DoneOf(ms.Decisions[i], d, w));
                }
            }
            p.LogTitle = w.T("reallife_co_log", "Log");
            p.Log = log.ToArray();
            p.LogAll = total > LogShown ? w.F("reallife_co_all_count", "All {count}", "count", total.ToString()) : null;
            p.LogOpen = CompanyAct.Of(CompanyDo.Go, "mgr:" + place, CompanyView.Managers, CompanyView.SubDecision);
            // Their crew.
            var crew = new List<CompanyItem>(CrewShown);
            int crewTotal = 0;
            CompanyState s = d.State;
            for (int i = 0; i < s.Staff.Count; i++)
            {
                StaffFile c = s.Staff[i];
                if (c.Place != place || c.Id == m.Id)
                {
                    continue;
                }
                crewTotal++;
                if (crew.Count < CrewShown)
                {
                    crew.Add(new CompanyItem
                    {
                        Title = c.Name, Sub = CompanyGame.SkillName(c.Id), Face = true, FaceName = FaceKeyed(c.Name, c.Id), Hue = UiColour.HueOf(c.Name),
                        Ring = StaffRules.StandsLow(c) ? UiRole.Danger : UiRole.Ok, Grade = c.Skill,
                        Figure = c.Skill.ToString(), FigureTone = UiRole.None, Press = true, Act = CompanyAct.Of(CompanyDo.Go, "emp:" + c.Id, CompanyView.Staff)
                    });
                }
            }
            p.CrewTitle = w.F("reallife_co_crew_title", "{name}'s crew", "name", FirstName(m.Name));
            p.CrewCount = crewTotal > 0 ? w.F("reallife_co_staff_count_n", "{count} staff", "count", crewTotal.ToString()) : null;
            p.Crew = crew.ToArray();
            p.CrewTotal = crewTotal;
            // What can be done with the post.
            var buttons = new List<CompanyButton>(2)
            {
                Btn(w.T("reallife_co_replace_or_stand", "Replace or stand down"), UiButtonKind.Secondary, CompanyAct.Of(CompanyDo.Go, "mgr:" + place, CompanyView.Managers, CompanyView.SubAppoint),
                    UiAction.Count, UiIcon.People)
            };
            if (d.HierarchyOn && d.HierarchyData.Deep)
            {
                buttons.Add(Btn(w.T("reallife_hier_open_dashboard", "Open the dashboard"), UiButtonKind.Secondary, CompanyAct.Of(CompanyDo.Go, "mgr:" + place, CompanyView.Managers,
                    CompanyView.SubDashboard), UiAction.Count, UiIcon.ChartPie));
            }
            p.Buttons = buttons.ToArray();
            return p;
        }

        private const int ManagerTaskCount = 11;

        private static void Grade(List<string> labels, List<int> values, string label, int value)
        {
            if (value >= 0)
            {
                labels.Add(label);
                values.Add(value);
            }
        }

        private static Escalation OwnerEscalationAt(CompanyDirector d, string place)
        {
            HierarchyState h = d.HierarchyData;
            for (int i = 0; i < h.Escalations.Count; i++)
            {
                Escalation e = h.Escalations[i];
                if (e.Open && e.Level >= EscalationRules.LevelOwner && e.Place == place)
                {
                    return e;
                }
            }
            return null;
        }

        // A limit as a stepper: its words, its value now and the step before and after.
        private CompanyLimit LimitOf(CompanyDirector d, string place, int limit, Words w)
        {
            ManagedPlace mp = d.ManagedAt(place);
            ManagerFile m = mp != null ? mp.Own : null;
            var l = new CompanyLimit();
            if (m == null)
            {
                return l;
            }
            int step, count;
            string title, sub;
            LimitState(d, m, limit, w, out step, out count, out title, out sub, out l.Value);
            l.Title = title;
            l.Sub = sub;
            l.CanLess = step > 0;
            l.CanMore = step < count - 1;
            l.Less = CompanyAct.Of(CompanyDo.LimitSet, place, limit, Math.Max(0, step - 1));
            l.More = CompanyAct.Of(CompanyDo.LimitSet, place, limit, Math.Min(count - 1, step + 1));
            l.Typed = CompanyAct.Of(CompanyDo.LimitSet, place, limit, step);
            return l;
        }

        // A limit's step, how many there are, its words and its value in words.
        private static void LimitState(CompanyDirector d, ManagerFile m, int limit, Words w, out int step, out int count, out string title, out string sub, out string value)
        {
            int index = d.Index;
            switch (limit)
            {
                case CompanyDirector.LimitWage:
                    step = m.WageBand; count = ManagerCatalogue.WageBands.Length; title = w.T("reallife_co_lim_raise", "Raise limit"); sub = w.T("reallife_co_lim_raise_sub",
                        "Of the going rate, above the pay now");
                    value = CompanyText.Share(ManagerCatalogue.WageBands[Math.Max(0, Math.Min(count - 1, step))]);
                    return;
                case CompanyDirector.LimitBudget:
                    step = m.Budget; count = ManagerCatalogue.Budgets.Length; title = w.T("reallife_co_lim_budget", "Spend limit"); sub = w.T("reallife_co_lim_budget_sub",
                        "A month, for overtime and hires");
                    value = CompanyText.Money(CompanyCatalogue.AtPrices(ManagerCatalogue.Budgets[Math.Max(0, Math.Min(count - 1, step))], index));
                    return;
                case CompanyDirector.LimitMarketing:
                    step = m.MarketingStep; count = ManagerCatalogue.MarketingSteps.Length; title = w.T("reallife_co_lim_marketing", "Marketing limit"); sub = w.T("reallife_co_lim_marketing_sub",
                        "A month, for campaigns");
                    value = CompanyText.Money(CompanyCatalogue.AtPrices(ManagerCatalogue.MarketingSteps[Math.Max(0, Math.Min(count - 1, step))], index));
                    return;
                case CompanyDirector.LimitLease:
                    step = m.LeaseStep; count = ManagerCatalogue.LeaseRises.Length; title = w.T("reallife_co_lim_lease", "Lease rise limit"); sub = w.T("reallife_co_lim_lease_sub",
                        "The most a renewal may raise the rent without asking you");
                    value = CompanyText.Share(ManagerCatalogue.LeaseRises[Math.Max(0, Math.Min(count - 1, step))]);
                    return;
                case CompanyDirector.LimitKeep:
                    step = Math.Max(0, m.Keep); count = ManagerCatalogue.KeepMost + 1; title = w.T("reallife_co_lim_keep", "Crew to keep"); sub = w.T("reallife_co_lim_keep_sub",
                        "Hiring keeps the place at this many");
                    value = CompanyText.T("reallife_mgr_limit_keep_value", "count", step.ToString());
                    return;
                case CompanyDirector.LimitStock:
                    step = m.StockDays; count = ManagerCatalogue.StockDays.Length; title = w.T("reallife_co_lim_stock", "Stock days"); sub = w.T("reallife_co_lim_stock_sub",
                        "Orders keep this many days of stock");
                    value = CompanyText.T("reallife_mgr_limit_stock_value", "days", ManagerCatalogue.StockDays[Math.Max(0, Math.Min(count - 1, step))].ToString());
                    return;
                case CompanyDirector.LimitPriceLow:
                    step = m.PriceLow; count = ManagerCatalogue.PriceLows.Length; title = w.T("reallife_co_lim_price_low", "Lowest price"); sub = w.T("reallife_co_lim_price_low_sub",
                        "Of the market price");
                    value = CompanyText.Share(ManagerCatalogue.PriceLows[Math.Max(0, Math.Min(count - 1, step))]);
                    return;
                case CompanyDirector.LimitPriceHigh:
                    step = m.PriceHigh; count = ManagerCatalogue.PriceHighs.Length; title = w.T("reallife_co_lim_price_high", "Highest price"); sub = w.T("reallife_co_lim_price_high_sub",
                        "Of the market price");
                    value = CompanyText.Share(ManagerCatalogue.PriceHighs[Math.Max(0, Math.Min(count - 1, step))]);
                    return;
                default:
                    step = 0; count = 1; title = string.Empty; sub = null; value = string.Empty;
                    return;
            }
        }

        private CompanyProfile OwnerProfile(CompanyDirector d, Words w)
        {
            string owner = CompanyGame.OwnerName() ?? w.T("reallife_hier_you", "You");
            HierarchyState h = d.HierarchyOn ? d.HierarchyData : null;
            int mine = 0;
            for (int i = 0; h != null && i < h.Escalations.Count; i++)
            {
                mine += h.Escalations[i].Open && h.Escalations[i].Level >= EscalationRules.LevelOwner ? 1 : 0;
            }
            int managers = CountManagers(d);
            var p = new CompanyProfile
            {
                Id = "own", Name = owner, Role = w.T("reallife_co_role_owner", "Owner"), Hue = UiColour.HueOf(owner), Ring = UiRole.Ok, Status = null,
                FactLabels = d.ManagerData.Managers.Count > 0 ? new[] { w.T("reallife_co_f_businesses", "Businesses"), w.T("reallife_co_f_managers", "Managers"), w.T("reallife_co_f_asked",
                    "Asked you") }
                    : new[] { w.T("reallife_co_f_businesses", "Businesses") },
                FactValues = d.ManagerData.Managers.Count > 0 ? new[] { d.Shops.Count.ToString(), d.ManagerData.Managers.Count.ToString(), mine.ToString() } : new[] { d.Shops.Count.ToString() }
            };
            FaceSources.Player(owner);
            // The left column: the questions waiting for you and your managers; the right: the month and the levels.
            var left = new List<CompanyBlock>(6);
            var waiting = new List<CompanyItem>(3);
            for (int i = h != null ? h.Escalations.Count - 1 : -1; i >= 0 && waiting.Count < 3; i--)
            {
                Escalation e = h.Escalations[i];
                if (!e.Open || e.Level < EscalationRules.LevelOwner)
                {
                    continue;
                }
                float hue;
                string asker = AskerOf(d, e, out hue, out string askerFace);
                waiting.Add(new CompanyItem
                { Grade = -1,
                    Title = AskTitle(e, w), FaceName = askerFace, Face = asker != null, Hue = hue, Ring = UiRole.Warn, Icon = UiIcon.Envelope, Sub = PlaceNameOf(d, e.Place),
                    Figure = CompanyText.T("reallife_mgr_row_day", "day", e.Day.ToString()), Press = true, Act = CompanyAct.Of(CompanyDo.Go, "card", e.Id)
                });
            }
            if (waiting.Count > 0)
            {
                left.Add(Sec(w.T("reallife_co_owner_waiting", "Waiting for you"), mine.ToString()));
                left.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = waiting.ToArray() });
            }
            var places = new List<CompanyItem>(CrewShown + 2);
            for (int i = 0; i < d.Managed.Count && places.Count < CrewShown + 2; i++)
            {
                ManagedPlace mp = d.Managed[i];
                if (mp.Own == null)
                {
                    continue;
                }
                int count, standing = d.StandingAt(mp.Place.Place, out count);
                places.Add(new CompanyItem
                {
                    Title = mp.Own.Name, Sub = mp.Place.Name, Face = true, FaceName = FaceKeyed(mp.Own.Name, mp.Own.Id), Hue = UiColour.HueOf(mp.Own.Name),
                    Ring = d.PostOf(mp) == PostState.InPost ? UiRole.Ok : UiRole.Warn,
                    Grade = count > 0 ? standing : -1, Figure = count > 0 ? standing.ToString() : null, Note = count > 0 ? w.T("reallife_co_crew_standing", "crew standing") : null, Press = true,
                    Act = CompanyAct.Of(CompanyDo.Go, "mgr:" + mp.Place.Place, CompanyView.Managers)
                });
            }
            // The district managers stand in the same list, so that it holds as many as it counts.
            ManagerState regions = d.ManagerData;
            for (int i = 0; regions != null && i < regions.Managers.Count && places.Count < CrewShown + 2; i++)
            {
                ManagerFile r = regions.Managers[i];
                if (!r.Region)
                {
                    continue;
                }
                int standing = d.StandingIn(r.Place);
                places.Add(new CompanyItem
                {
                    Title = r.Name, Sub = w.F("reallife_co_tree_region", "Regional, {district}", "district", CompanyDirector.AreaName(r.Place)), Face = true, FaceName = FaceKeyed(r.Name, r.Id),
                    Hue = UiColour.HueOf(r.Name),
                    Ring = CompanyDirector.Sick(r) ? UiRole.Warn : UiRole.Ok, Grade = standing > 0 ? standing : -1, Figure = standing > 0 ? standing.ToString() : null,
                    Note = standing > 0 ? w.T("reallife_co_crew_standing", "crew standing") : null, Press = true, Act = CompanyAct.Of(CompanyDo.Go, "reg:" + r.Place, CompanyView.Managers)
                });
            }
            if (places.Count > 0)
            {
                left.Add(Sec(w.T("reallife_mgr_sec_directory", "Your managers"), managers.ToString()));
                left.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = places.ToArray() });
            }
            var month = new List<CompanyBlock>(8);
            bool noManagers = false;
            int decided = 0, cost = 0;
            for (int i = 0; i < d.ManagerData.Managers.Count; i++)
            {
                decided += d.ManagerData.Managers[i].Decided;
                cost += d.MonthCostOf(d.ManagerData.Managers[i]);
            }
            month.Add(Sec(w.T("reallife_co_owner_month", "This month")));
            month.Add(Row(w.T("reallife_co_owner_decided", "Decisions made for you"), decided.ToString()));
            month.Add(Row(w.T("reallife_co_owner_cost", "Managers' allowances, a month"), CompanyText.Money(cost)));
            int executives = h != null ? d.ExecutivesMonthCost() : 0;
            if (executives > 0)
            {
                month.Add(Row(w.T("reallife_hier_exec_cost", "Executives a month"), CompanyText.Money(executives)));   // the old directory's second cost
            }
            if (left.Count == 0)
            {
                left.Add(Note(CompanyText.T("reallife_co_no_managers")));   // nothing to count for a company that has no manager: no month of zeros
                month.Clear();
                noManagers = true;
                // What a manager would decide, from the decisions the catalogue gives every kind of place: the owner sees what there is to hand over.
                var every = new List<CompanyItem>(ManagerTaskCount);
                var start = new ManagerFile();   // the steps a new manager starts at: the limit each kind of decision would have
                for (int t = 0; t < (int)ManagerTask.Count; t++)
                {
                    string line = CompanyApp.TaskLine(start, (ManagerTask)t);
                    every.Add(new CompanyItem { Grade = -1, Title = CompanyApp.TaskTitle(t), Sub = string.IsNullOrEmpty(line) ? null : line, Icon = TaskIcons[Math.Min(t, TaskIcons.Length - 1)] });
                }
                // The kinds stand in two columns, half and half, under the note and beside the levels: one long column left a third of the page empty.
                int half = (every.Count + 1) / 2;
                left.Add(Sec(w.T("reallife_co_hand_over", "What you can hand over"), every.Count.ToString()));
                left.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = every.GetRange(0, half).ToArray() });
                if (h != null)
                {
                    AddLevels(left, h, w);   // under the first five, where that column would end short
                }
                month.Add(Sec(w.T("reallife_co_hand_over_more", "And these too")));
                month.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = every.GetRange(half, every.Count - half).ToArray() });
                CompanyItem[] could = CouldManage(d, w, 5);
                if (could.Length > 0)
                {
                    month.Add(Sec(w.T("reallife_co_could_manage", "Who could take a post")));
                    month.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = could });
                }
            }
            var right = month;   // (the open posts are the tree's list at the left: said once, there)
            if (h != null && !noManagers)
            {
                AddLevels(right, h, w);
            }
            if (managers > 0)
            {
                AddStillYours(right, d, w);
            }
            left.Add(new CompanyBlock { Kind = CompanyBlockKind.Break });
            left.AddRange(right);
            p.More = left.ToArray();
            return p;
        }

        // The owner's levels: Deep Mode as a switch and, when it is on, the questions inbox, the policy centre and the templates.
        private static void AddLevels(List<CompanyBlock> blocks, HierarchyState h, Words w)
        {
            blocks.Add(Sec(w.T("reallife_co_owner_levels", "Levels")));
            blocks.Add(new CompanyBlock
            {
                Kind = CompanyBlockKind.Switch, Text = w.T("reallife_co_deep_mode", "Deep Mode"), Sub = w.T("reallife_co_deep_sub",
                    "The executives, regions, the policy centre and every question's inbox"),
                On = h.Deep, Value = w.T(h.Deep ? "reallife_co_on" : "reallife_co_off", h.Deep ? "On" : "Off"), Act = CompanyAct.Of(CompanyDo.DeepMode, null, h.Deep ? 0 : 1)
            });
            if (h.Deep)
            {
                blocks.Add(new CompanyBlock
                {
                    Kind = CompanyBlockKind.Items, Items = new[]
                    {
                        new CompanyItem { Grade = -1, Title = w.T("reallife_co_inbox", "Questions inbox"), Icon = UiIcon.Envelope,
                            Sub = w.T("reallife_co_level_inbox", "Every question your managers pass up"),
                            Figure = w.F("reallife_co_inbox_open", "{count} open", "count", OpenCount(h).ToString()), Press = true,
                            Act = CompanyAct.Of(CompanyDo.Go, null, CompanyView.Managers, CompanyView.SubInbox) },
                        new CompanyItem { Grade = -1, Title = w.T("reallife_co_policy_centre", "Policy centre"), Icon = UiIcon.Sliders,
                            Sub = w.T("reallife_co_level_policy", "Rules for the company, a region or a place"),
                            Press = true, Act = CompanyAct.Of(CompanyDo.Go, null, CompanyView.Managers, CompanyView.SubPolicy) },
                        new CompanyItem { Grade = -1, Title = w.T("reallife_co_templates", "Templates"), Sub = w.T("reallife_co_level_templates", "Sets of rules to put on a scope in one step"),
                            Icon = UiIcon.ClipboardText, Figure = (PolicyCatalogue.TemplateKeys.Length + h.Templates.Count).ToString(), Press = true,
                            Act = CompanyAct.Of(CompanyDo.Go, null, CompanyView.Managers, CompanyView.SubTemplates) }
                    }
                });
            }
        }

        // The questions open at the places of an area, newest first: who asks and what, so that a regional manager's page shows what is on their desk.
        private CompanyItem[] AreaAsks(CompanyDirector d, string area, Words w, int most)
        {
            HierarchyState hs = d.HierarchyOn ? d.HierarchyData : null;
            var items = new List<CompanyItem>(most);
            for (int i = hs != null ? hs.Escalations.Count - 1 : -1; i >= 0 && items.Count < most; i--)
            {
                Escalation e = hs.Escalations[i];
                ManagedPlace mp = e.Open && !string.IsNullOrEmpty(e.Place) ? d.ManagedAt(e.Place) : null;
                if (mp == null || mp.Area != area)
                {
                    continue;
                }
                float hue;
                string asker = AskerOf(d, e, out hue, out string askerFace);
                items.Add(new CompanyItem
                {
                    Grade = -1, Title = AskTitle(e, w), FaceName = askerFace, Face = asker != null, Hue = hue, Ring = UiRole.Warn, Icon = UiIcon.Envelope, Sub = PlaceNameOf(d, e.Place),
                    Figure = CompanyText.T("reallife_mgr_row_day", "day", e.Day.ToString()), Press = true, Act = CompanyAct.Of(CompanyDo.Go, "card", e.Id)
                });
            }
            return items.ToArray();
        }

        // The managers of a district's places with what each has spent of the month's budget, as grades with the sum and the budget under it.
        private CompanyItem[] BudgetRows(CompanyDirector d, string area, Words w)
        {
            var items = new List<CompanyItem>(CrewShown);
            for (int i = 0; i < d.Managed.Count && items.Count < 2 * CrewShown; i++)
            {
                ManagedPlace mp = d.Managed[i];
                if (mp.Area != area || mp.Own == null)
                {
                    continue;
                }
                ManagerFile m = mp.Own;
                int budget = d.BudgetOf(m);
                items.Add(new CompanyItem
                {
                    Title = m.Name, Sub = mp.Place.Name, Face = true, FaceName = FaceKeyed(m.Name, m.Id), Hue = UiColour.HueOf(m.Name),
                    Ring = d.PostOf(mp) == PostState.InPost ? UiRole.Ok : UiRole.Warn,
                    Grade = budget > 0 ? Math.Min(100, m.Spent * 100 / budget) : -1, Figure = CompanyText.Money(m.Spent),
                    Note = w.F("reallife_co_of_budget", "of {amount}", "amount", CompanyText.Money(budget)), Press = true,
                    Act = CompanyAct.Of(CompanyDo.Go, "mgr:" + mp.Place.Place, CompanyView.Managers)
                });
            }
            return items.ToArray();
        }

        // The people with the best standing across the businesses, the likeliest to be given a post: a company with no manager shows who the owner could start with.
        private CompanyItem[] CouldManage(CompanyDirector d, Words w, int most)
        {
            var all = new List<StaffFile>(d.State.Staff);
            all.Sort((a, b) => b.Standing.CompareTo(a.Standing));
            var items = new List<CompanyItem>(most);
            for (int i = 0; i < all.Count && items.Count < most; i++)
            {
                StaffFile p = all[i];
                items.Add(new CompanyItem
                {
                    Title = p.Name, Sub = CompanyGame.SkillName(p.Id) + ", " + PlaceNameOf(d, p.Place), Face = true, FaceName = FaceKeyed(p.Name, p.Id), Hue = UiColour.HueOf(p.Name),
                    Ring = UiRole.Ok, Grade = p.Standing,
                    Figure = p.Standing.ToString(), Press = true, Act = CompanyAct.Of(CompanyDo.Go, "emp:" + p.Id, CompanyView.Staff)
                });
            }
            return items.ToArray();
        }

        // The kinds of decision some place's manager does not hold yet, each with how many of the place managers do: what the owner can still hand over.
        private static void AddStillYours(List<CompanyBlock> blocks, CompanyDirector d, Words w)
        {
            int places = 0;
            for (int i = 0; i < d.ManagerData.Managers.Count; i++)
            {
                places += d.ManagerData.Managers[i].Region ? 0 : 1;
            }
            var rows = new List<CompanyItem>(ManagerTaskCount);
            var start = new ManagerFile();
            for (int t = 0; t < (int)ManagerTask.Count && places > 0; t++)
            {
                int held = 0;
                for (int i = 0; i < d.ManagerData.Managers.Count; i++)
                {
                    ManagerFile m = d.ManagerData.Managers[i];
                    held += !m.Region && ManagerRules.Has(m.Tasks, (ManagerTask)t) ? 1 : 0;
                }
                if (held < places)
                {
                    rows.Add(new CompanyItem
                    {
                        Grade = -1, Title = CompanyApp.TaskTitle(t), Sub = CompanyApp.TaskLine(start, (ManagerTask)t), Icon = TaskIcons[Math.Min(t, TaskIcons.Length - 1)],
                        Figure = w.F("reallife_co_held_by", "{count} of {total}", "count", held.ToString(), "total", places.ToString())
                    });
                }
            }
            if (rows.Count > 0)
            {
                blocks.Add(Sec(w.T("reallife_co_hand_over", "What you can hand over"), rows.Count.ToString()));
                blocks.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = rows.ToArray() });
            }
        }

        private static int OpenCount(HierarchyState h)
        {
            int n = 0;
            for (int i = 0; i < h.Escalations.Count; i++)
            {
                n += h.Escalations[i].Open ? 1 : 0;
            }
            return n;
        }

        private CompanyProfile ExecutiveProfile(CompanyDirector d, ExecutiveFile x, Words w)
        {
            ExecSeat seat = (ExecSeat)x.Area;
            var p = new CompanyProfile
            {
                Id = "exe:" + x.Area, Name = x.Name, Role = CompanyDirector.SeatName(seat), Hue = UiColour.HueOf(x.Name), Ring = x.Seen ? UiRole.Ok : UiRole.Warn,
                Status = CompanyText.T(x.Seen ? "reallife_mgr_in_post" : "reallife_hier_seat_waits"), StatusTone = x.Seen ? UiRole.Ok : UiRole.Warn,
                FactLabels = new[] { w.T("reallife_co_f_since", "Since"), w.T("reallife_co_f_allowance", "Allowance"), w.T("reallife_co_f_this_month", "This month"), w.T("reallife_co_f_open_area",
                    "Open in their area") },
                FactValues = new[] { CompanyText.Day(x.From), CompanyText.T("reallife_co_row_a_day", "amount", CompanyText.Money(CompanyDirector.AllowanceOf(x))), Decisions(w, x.Decided),
                    d.OpenOfSeat(seat).ToString() }
            };
            p.Face = FaceKeyed(x.Name, x.Id);
            var more = new List<CompanyBlock>(8);
            more.Add(Sec(w.T("reallife_hier_sec_area", "Their area")));
            more.Add(Note(CompanyText.T(PolicyCatalogue.Mod + "_hier_seat_what_" + seat.ToString().ToLowerInvariant())));
            more.Add(Row(CompanyText.T("reallife_hier_area_settled"), d.SettledSince(null, x.Name, d.Today - 7).ToString()));
            more.Add(Row(CompanyText.T("reallife_hier_last_month"), x.LastDecided.ToString()));
            d.ExecutiveDid(x, d.Today - 1, out int didSettled, out int didPassed);
            more.Add(Row(CompanyText.T("reallife_hier_exec_yesterday"), CompanyText.T("reallife_hier_exec_did", "settled", didSettled.ToString(), "passed", didPassed.ToString())));
            string idle = d.ExecutiveIdle(x, didSettled + didPassed);
            if (idle != null && x.Seen)
            {
                more.Add(Note(CompanyText.T(idle), UiRole.WarnText));
            }
            if (!x.Seen)
            {
                more.Add(Note(CompanyText.T("reallife_hier_seat_waits_line"), UiRole.WarnText));
            }
            p.More = more.ToArray();
            p.Buttons = new[]
            {
                Btn(w.T("reallife_mgr_replace", "Replace"), UiButtonKind.Secondary, CompanyAct.Of(CompanyDo.Go, "exe:" + x.Area, CompanyView.Managers, CompanyView.SubSeat), UiAction.Count,
                    UiIcon.People),
                Btn(w.T("reallife_mgr_stand_down", "Stand down"), UiButtonKind.Secondary, CompanyAct.Of(CompanyDo.SeatStandDown, null, x.Area), UiAction.Count, UiIcon.Close, true)
            };
            return p;
        }

        private CompanyProfile RegionProfile(CompanyDirector d, ManagerFile r, Words w)
        {
            string area = r.Place;
            bool sick = CompanyDirector.Sick(r);
            int places = 0;
            for (int i = 0; i < d.Managed.Count; i++)
            {
                places += d.Managed[i].Area == area ? 1 : 0;   // every place of the area, the one without a manager of its own too: the list under says the same
            }
            var p = new CompanyProfile
            {
                Id = "reg:" + area, Name = r.Name, Role = w.F("reallife_co_tree_region", "Regional, {district}", "district", CompanyDirector.AreaName(area)), Hue = UiColour.HueOf(r.Name),
                Ring = sick ? UiRole.Warn : UiRole.Ok, Status = CompanyText.T(sick ? "reallife_mgr_off_sick" : "reallife_mgr_in_post"), StatusTone = sick ? UiRole.Warn : UiRole.Ok,
                FactLabels = new[] { w.T("reallife_co_f_since", "Since"), w.T("reallife_co_f_places", "Places"), w.T("reallife_co_f_standing_in", "Standing in"), w.T("reallife_co_f_decisions_n",
                    "Decisions") },
                FactValues = new[] { CompanyText.Day(r.From), places.ToString(), d.StandingIn(area).ToString(), r.Decided.ToString() }
            };
            p.Face = FaceKeyed(r.Name, r.Id);
            // How they are doing: a grade with nothing behind it yet is left out, never shown as a zero.
            int placesAll, managed, gaps, standing, profit, score, pending;
            d.RegionFigures(area, out placesAll, out managed, out gaps, out standing, out profit, out score, out pending);
            var labels = new List<string>(4);
            var values = new List<int>(4);
            Grade(labels, values, w.T("reallife_co_g_judgement", "Judgement"), ManagerRules.Judgement(r.Skill, 0, r.Decided, r.Mistakes));
            Grade(labels, values, w.T("reallife_co_g_speed", "Speed"), ManagerRules.Speed(r.Speeds));
            Grade(labels, values, w.T("reallife_co_g_morale", "Crew morale"), standing > 0 ? ManagerRules.Morale(standing, 1) : -1);
            Grade(labels, values, w.T("reallife_hier_fig_score", "Score"), managed > 0 ? score : -1);
            p.GradesTitle = w.F("reallife_co_how_doing", "How {name} is doing", "name", FirstName(r.Name));
            p.GradeLabels = labels.ToArray();
            p.GradeValues = values.ToArray();
            var more = new List<CompanyBlock>(12);
            // Yesterday in the district, from the figures its dashboard reads: its profit, the places short of crew and the questions waiting.
            if (managed > 0)
            {
                more.Add(new CompanyBlock { Kind = CompanyBlockKind.Figures,
                    Options = new[] { w.T("reallife_hier_fig_profit", "Profit"), w.T("reallife_co_f_gaps", "Gaps"), w.T("reallife_co_f_pending", "Pending") },
                    Values = new[] { Signed(profit, w), gaps.ToString(), pending.ToString() } });
            }
            // Their places, each with its manager's portrait and how its crew stands.
            var rows = new List<CompanyItem>(8);
            int total = 0;
            for (int i = 0; i < d.Managed.Count; i++)
            {
                ManagedPlace mp = d.Managed[i];
                if (mp.Area != area)
                {
                    continue;
                }
                total++;
                if (rows.Count >= 2 * CrewShown)
                {
                    continue;
                }
                int count, at = d.StandingAt(mp.Place.Place, out count);
                var item = new CompanyItem
                {
                    Grade = count > 0 ? at : -1, Figure = count > 0 ? at.ToString() : null, Note = count > 0 ? w.T("reallife_co_crew_standing", "crew standing") : null, Press = true
                };
                if (mp.Own != null)
                {
                    item.Title = mp.Own.Name;
                    item.Sub = mp.Place.Name;
                    item.Face = true;
                    item.FaceName = FaceKeyed(mp.Own.Name, mp.Own.Id);
                    item.Hue = UiColour.HueOf(mp.Own.Name);
                    item.Ring = d.PostOf(mp) == PostState.InPost ? UiRole.Ok : UiRole.Warn;
                    item.Act = CompanyAct.Of(CompanyDo.Go, "mgr:" + mp.Place.Place, CompanyView.Managers);
                }
                else
                {
                    item.Title = mp.Place.Name;
                    item.Sub = CompanyText.T("reallife_mgr_empty_post");
                    item.Icon = UiIcon.Store;
                    item.Act = CompanyAct.Of(CompanyDo.Go, "post:" + mp.Place.Place, CompanyView.Managers);
                }
                rows.Add(item);
            }
            more.Add(Sec(w.T("reallife_mgr_region_their_places", "Their places"), total.ToString()));
            more.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = rows.ToArray() });
            // What each manager of the district has spent of the month's budget: the finance side of the same places.
            CompanyItem[] budgets = BudgetRows(d, area, w);
            if (budgets.Length > 0)
            {
                more.Add(Sec(w.T("reallife_hier_fig_budget", "Budget"), budgets.Length.ToString()));
                more.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = budgets });
            }
            // The questions open in their area, under the places they come from: what the regional manager has on the desk.
            CompanyItem[] asked = AreaAsks(d, area, w, 3);
            if (asked.Length > 0)
            {
                more.Add(Sec(w.T("reallife_co_asked_in_area", "Asked in their area"), asked.Length.ToString()));
                more.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = asked });
            }
            more.Add(new CompanyBlock { Kind = CompanyBlockKind.Break });
            more.Add(Sec(w.T("reallife_mgr_sec_manager", "Manager")));
            more.Add(Row(CompanyText.T("reallife_mgr_skill"), r.Skill.ToString()));
            more.Add(Row(w.T("reallife_mgr_skill_far", "Skill standing in for a place"), ManagerRules.FromAfar(r.Skill).ToString()));
            more.Add(Row(CompanyText.T("reallife_mgr_allowance"), CompanyText.T("reallife_co_row_a_day", "amount", CompanyText.Money(d.AllowanceOf(r)))));
            more.Add(Row(CompanyText.T("reallife_mgr_pay"), CompanyText.Wage(d.PayOf(r))));
            more.Add(Row(CompanyText.T("reallife_mgr_mistakes"), r.Mistakes.ToString()));
            // What they did, newest first, from the hierarchy's log.
            HierarchyState hs = d.HierarchyOn ? d.HierarchyData : null;
            var log = new List<CompanyDone>(LogShown);
            int did = 0;
            for (int i = hs != null ? hs.Entries.Count - 1 : -1; i >= 0; i--)
            {
                HierarchyEntry en = hs.Entries[i];
                if (en.Who != r.Name)
                {
                    continue;
                }
                did++;
                if (log.Count < LogShown)
                {
                    log.Add(new CompanyDone { When = CompanyText.T("reallife_mgr_row_day", "day", en.Day.ToString()), Text = CompanyApp.EntryWhat(en) + ": " + CompanyApp.EntryDetail(en) });
                }
            }
            if (log.Count > 0)
            {
                more.Add(Sec(w.T("reallife_co_log", "Log"), did.ToString()));
                more.Add(new CompanyBlock { Kind = CompanyBlockKind.Lines, Rows = log.ToArray() });
            }
            if (sick)
            {
                more.Add(Note(CompanyText.T("reallife_mgr_region_sick"), UiRole.WarnText));
            }
            more.Add(Note(CompanyText.T("reallife_mgr_region_what")));
            p.More = more.ToArray();
            var buttons = new List<CompanyButton>(2)
            {
                Btn(w.T("reallife_co_replace_or_stand", "Replace or stand down"), UiButtonKind.Secondary, CompanyAct.Of(CompanyDo.Go, "reg:" + area, CompanyView.Managers, CompanyView.SubAppoint),
                    UiAction.Count, UiIcon.People)
            };
            if (d.HierarchyOn)
            {
                buttons.Add(Btn(w.T("reallife_hier_open_dashboard", "Open the dashboard"), UiButtonKind.Secondary, CompanyAct.Of(CompanyDo.Go, "reg:" + area, CompanyView.Managers,
                    CompanyView.SubRegion), UiAction.Count, UiIcon.ChartPie));
            }
            p.Buttons = buttons.ToArray();
            return p;
        }

        // A district's regional post nobody holds: who at a headquarters could take it, what it costs and what it does, with the same Appoint as an open place post. The district's places are
        // listed as on a regional manager's own page, and the dashboard is a press away where the hierarchy runs.
        private CompanyProfile RegionPostProfile(CompanyDirector d, string area, Words w)
        {
            ManagerGame.Offices(d.ManagerPlaces, d.Index, _hands);
            var items = new List<CompanyItem>(_hands.Count);
            int best = 0, cheapest = int.MaxValue, least = int.MaxValue;
            var order = new List<int>(_hands.Count);
            for (int i = 0; i < _hands.Count; i++)
            {
                order.Add(i);
                best = Math.Max(best, _hands[i].Skill);
                least = Math.Min(least, _hands[i].Skill);
                cheapest = Math.Min(cheapest, _hands[i].Wage);
            }
            order.Sort((a, b) => _hands[b].Skill.CompareTo(_hands[a].Skill));
            for (int k = 0; k < order.Count && items.Count < 2 * CrewShown; k++)
            {
                ManagerHand h = _hands[order[k]];
                string holds = d.RegionHeldBy(h.Id);
                items.Add(new CompanyItem
                {
                    Title = h.Name, Sub = h.PlaceName, Face = true, FaceName = FaceKeyed(h.Name, h.Id), Hue = UiColour.HueOf(h.Name), Ring = UiRole.None, Grade = h.Skill,
                    Figure = CompanyText.Wage(h.Wage),
                    Note = holds != null ? CompanyText.T("reallife_mgr_row_region", "district", CompanyDirector.AreaName(holds)) : w.F("reallife_co_skill_n", "skill {n}", "n", h.Skill.ToString()),
                    Press = true, Act = CompanyAct.Of(CompanyDo.Go, "reg:" + area, CompanyView.Managers, CompanyView.SubAppoint, 0, "mc:" + h.Id)
                });
            }
            int places = 0;
            for (int i = 0; i < d.Managed.Count; i++)
            {
                places += d.Managed[i].Area == area ? 1 : 0;
            }
            string district = CompanyDirector.AreaName(area);
            var p = new CompanyProfile
            {
                Id = "reg:" + area, Name = w.F("reallife_co_tree_region_post", "Regional manager, {district}", "district", district), Role = w.F("reallife_co_tree_region", "Regional, {district}",
                    "district", district),
                Glyph = UiIcon.MapTrifold, GlyphTint = UiRole.Muted, Status = CompanyText.T("reallife_mgr_empty_post"), StatusTone = UiRole.Muted,
                FactLabels = new[] { w.T("reallife_co_f_places", "Places"), w.T("reallife_co_f_best_skill", "Best skill"), w.T("reallife_co_f_wage_ask", "Wages from") },
                FactValues = new[] { places.ToString(), _hands.Count > 0 ? best.ToString() : "-", _hands.Count > 0 ? CompanyText.Wage(cheapest) : "-" }
            };
            var more = new List<CompanyBlock>(10) { Sec(w.T("reallife_co_candidates", "Who could do it"), items.Count.ToString()) };
            if (items.Count > 0)
            {
                more.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = items.ToArray() });
            }
            else
            {
                more.Add(Note(CompanyText.T("reallife_mgr_row_no_office")));
            }
            more.Add(Sec(w.T("reallife_mgr_sec_post", "The post")));
            more.Add(Note(CompanyText.T("reallife_mgr_region_empty")));
            more.Add(Note(CompanyText.T("reallife_mgr_region_what")));
            more.Add(Row(w.T("reallife_mgr_row_district", "District"), district));
            more.Add(Row(w.T("reallife_co_f_places", "Places"), places.ToString()));
            if (_hands.Count > 0)
            {
                more.Add(Sec(w.T("reallife_co_post_cost", "What a manager here costs")));
                more.Add(Row(w.T("reallife_mgr_allowance", "Allowance"), w.F("reallife_co_allowance_range", "from {least} to {most} a day", "least",
                    CompanyText.Money(ManagerRules.Allowance(ManagerCatalogue.RoleRegion, least, d.Index)), "most",
                    CompanyText.Money(ManagerRules.Allowance(ManagerCatalogue.RoleRegion, best, d.Index)))));
            }
            p.More = more.ToArray();
            var buttons = new List<CompanyButton>(2)
            {
                Btn(w.T("reallife_mgr_appoint", "Appoint"), UiButtonKind.Primary, CompanyAct.Of(CompanyDo.Go, "reg:" + area, CompanyView.Managers, CompanyView.SubAppoint), UiAction.Alt, UiIcon.People)
            };
            if (d.HierarchyOn)
            {
                buttons.Add(Btn(w.T("reallife_hier_open_dashboard", "Open the dashboard"), UiButtonKind.Secondary, CompanyAct.Of(CompanyDo.Go, "reg:" + area, CompanyView.Managers,
                    CompanyView.SubRegion), UiAction.Count, UiIcon.ChartPie));
            }
            p.Buttons = buttons.ToArray();
            return p;
        }

        private CompanyProfile CrewProfile(CompanyDirector d, StaffFile c, Words w)
        {
            var p = new CompanyProfile
            {
                Id = "crew:" + c.Id, Name = c.Name, Role = CompanyGame.SkillName(c.Id) + ", " + d.ShopName(c.Place), Hue = UiColour.HueOf(c.Name), Ring = StaffRules.StandsLow(c) ? UiRole.Danger
                    : UiRole.Ok,
                FactLabels = new[] { w.T("reallife_co_f_paid", "Paid"), w.T("reallife_co_f_standing", "Standing"), w.T("reallife_co_f_mood", "Mood") },
                FactValues = new[] { CompanyText.Wage(c.Paid), c.Standing.ToString(), c.Mood.ToString() }
            };
            p.Face = FaceKeyed(c.Name, c.Id);
            p.Buttons = new[] { Btn(w.T("reallife_co_open_staff", "Open in Staff"), UiButtonKind.Primary, CompanyAct.Of(CompanyDo.Go, "emp:" + c.Id, CompanyView.Staff), UiAction.Alt, UiIcon.Next) };
            return p;
        }

        private CompanyProfile PostProfile(CompanyDirector d, ManagedPlace mp, Words w)
        {
            // Who could do it: the place's own staff, best first, as portrait rows that open the appointment with that person chosen.
            ManagerGame.StaffAt(mp.Place, d.Index, _hands);
            var items = new List<CompanyItem>(_hands.Count);
            int best = 0, cheapest = int.MaxValue;
            var order = new List<int>(_hands.Count);
            for (int i = 0; i < _hands.Count; i++)
            {
                order.Add(i);
                best = Math.Max(best, _hands[i].Skill);
                cheapest = Math.Min(cheapest, _hands[i].Wage);
            }
            order.Sort((a, b) => _hands[b].Skill.CompareTo(_hands[a].Skill));
            for (int k = 0; k < order.Count && items.Count < 2 * CrewShown; k++)
            {
                ManagerHand h = _hands[order[k]];
                items.Add(new CompanyItem
                {
                    Title = h.Name, Sub = CompanyGame.SkillName(h.Id), Face = true, FaceName = FaceKeyed(h.Name, h.Id), Hue = UiColour.HueOf(h.Name), Ring = UiRole.None, Grade = h.Skill,
                    Figure = CompanyText.Wage(h.Wage),
                    Note = w.F("reallife_co_skill_n", "skill {n}", "n", h.Skill.ToString()), Press = true,
                    Act = CompanyAct.Of(CompanyDo.Go, "post:" + mp.Place.Place, CompanyView.Managers, CompanyView.SubAppoint, 0, "mc:" + h.Id)
                });
            }
            var p = new CompanyProfile
            {
                Id = "post:" + mp.Place.Place, Name = w.F("reallife_co_tree_post", "Manager of {place}", "place", mp.Place.Name), Role = CompanyApp.PlaceKindName(mp.Kind) + ", "
                    + CompanyText.District(mp.District),
                Glyph = UiIcon.IdBadge, GlyphTint = UiRole.Muted, Status = CompanyText.T("reallife_mgr_empty_post"), StatusTone = UiRole.Muted,
                FactLabels = new[] { w.T("reallife_co_f_staff", "Staff"), w.T("reallife_co_f_best_skill", "Best skill"), w.T("reallife_co_f_wage_ask", "Wages from") },
                FactValues = new[] { _hands.Count.ToString(), _hands.Count > 0 ? best.ToString() : "-", _hands.Count > 0 ? CompanyText.Wage(cheapest) : "-" }
            };
            var more = new List<CompanyBlock>(8)
            {
                Sec(w.T("reallife_co_candidates", "Who could do it"), items.Count.ToString())
            };
            if (items.Count > 0)
            {
                more.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = items.ToArray() });
            }
            else
            {
                more.Add(Note(CompanyText.T("reallife_mgr_row_no_staff")));
            }
            more.Add(Sec(w.T("reallife_mgr_sec_post", "The post")));
            more.Add(Note(CompanyText.T("reallife_mgr_place_none")));
            more.Add(Row(w.T("reallife_mgr_row_place", "Place"), mp.Place.Name));
            more.Add(Row(w.T("reallife_mgr_row_district", "District"), CompanyText.District(mp.District)));
            int crewHere, standingHere = d.StandingAt(mp.Place.Place, out crewHere);
            if (crewHere > 0)
            {
                more.Add(Row(w.T("reallife_co_f_standing", "Standing"), standingHere.ToString()));
            }
            more.Add(new CompanyBlock { Kind = CompanyBlockKind.Break });
            if (_hands.Count > 0)
            {
                // What the post would cost a day on top of the person's wage, from the least skill to the best among the people there.
                int least = int.MaxValue;
                for (int i = 0; i < _hands.Count; i++)
                {
                    least = Math.Min(least, _hands[i].Skill);
                }
                more.Add(Sec(w.T("reallife_co_post_cost", "What a manager here costs")));
                more.Add(Row(w.T("reallife_mgr_allowance", "Allowance"), w.F("reallife_co_allowance_range", "from {least} to {most} a day", "least",
                    CompanyText.Money(ManagerRules.Allowance(ManagerCatalogue.RolePlace, least, d.Index)), "most",
                    CompanyText.Money(ManagerRules.Allowance(ManagerCatalogue.RolePlace, best, d.Index)))));
            }
            // How the place goes without one: yesterday's result, how its crew stands and the questions waiting there, which are the reasons to put somebody in the post.
            CompanyShop at = d.ShopAt(mp.Place.Place);
            int waitingHere = d.HierarchyOn ? OpenAsksOf(d.HierarchyData, mp.Place.Place) : 0;
            more.Add(Sec(w.T("reallife_co_post_state", "How it goes without one")));
            if (at != null && at.HasBooks)
            {
                more.Add(Row(w.T("reallife_co_f_takings", "Takings"), w.Money(at.Takings)));
                more.Add(Row(w.T("reallife_co_result_label", "Yesterday's result"), Signed(at.Profit, w), at.Profit >= 0 ? UiRole.OkText : UiRole.DangerText));
            }
            more.Add(Row(w.T("reallife_co_post_questions", "Questions waiting here"), waitingHere.ToString()));
            // What a manager of this kind of place would decide, each with its own glyph and what it does.
            int kinds = ManagerRules.Kinds(mp.Kind);
            var would = new List<CompanyItem>(ManagerTaskCount);
            for (int t = 0; t < (int)ManagerTask.Count; t++)
            {
                if (ManagerRules.Has(kinds, (ManagerTask)t))
                {
                    would.Add(new CompanyItem { Grade = -1, Title = CompanyApp.TaskTitle(t), Sub = CompanyApp.TaskWhat(t), Icon = TaskIcons[Math.Min(t, TaskIcons.Length - 1)] });
                }
            }
            if (would.Count > 0)
            {
                more.Add(Sec(w.T("reallife_mgr_sec_would", "What a manager here decides"), would.Count.ToString()));
                more.Add(new CompanyBlock { Kind = CompanyBlockKind.Items, Items = would.ToArray() });
            }
            p.More = more.ToArray();
            p.Buttons = new[]
            {
                Btn(w.T("reallife_mgr_appoint", "Appoint"), UiButtonKind.Primary, CompanyAct.Of(CompanyDo.Go, "post:" + mp.Place.Place, CompanyView.Managers, CompanyView.SubAppoint), UiAction.Alt,
                    UiIcon.People)
            };
            return p;
        }

        private CompanyProfile SeatProfile(CompanyDirector d, ExecSeat seat, Words w)
        {
            string name = CompanyDirector.SeatName(seat);
            var p = new CompanyProfile
            {
                Id = "seat:" + (int)seat, Name = name, Role = w.T("reallife_co_role_executive", "Executive seat"), Hue = UiColour.HueOf(name), Ring = UiRole.None, Glyph = UiIcon.IdBadge,
                GlyphTint = UiRole.Muted, Status = CompanyText.T("reallife_mgr_empty_post"), StatusTone = UiRole.Muted
            };
            p.More = new[]
            {
                Note(CompanyText.T(PolicyCatalogue.Mod + "_hier_seat_what_" + seat.ToString().ToLowerInvariant())),
                Buttons(Btn(w.T("reallife_mgr_appoint", "Appoint"), UiButtonKind.Primary, CompanyAct.Of(CompanyDo.Go, "seat:" + (int)seat, CompanyView.Managers, CompanyView.SubSeat), UiAction.Alt,
                    UiIcon.People))
            };
            return p;
        }
    }
}

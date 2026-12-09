using System.Collections.Generic;
using Entities;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The staff part. Nothing of the game's employee is written: no wage, satisfaction or sick day.</summary>
    public sealed partial class CompanyDirector
    {
        private readonly List<StaffFile> _fit = new List<StaffFile>(8);      // who a rival would want, this morning
        private readonly List<StaffFile> _leaving = new List<StaffFile>(2);
        private int[] _raisePay = new int[16], _sickPay = new int[16];        // by business, for the day's pass
        private int[] _sickHeads = new int[16];                               // by business, how many of them were off sick on the day that ended
        private int _lowTold = -1;      // the limit and strictness (limit * 10 + strictness) the player was last told are under the smallest request, this session

        /// <summary>The raise agreed for an employee on top of the game's wage, hundredths an hour; 0 for none or with the staff part off.</summary>
        public int RaiseOf(string id)
        {
            StaffFile f = On(CompanyPart.Staff) && _state != null && id != null ? _state.Employee(id) : null;
            return f != null ? f.Raise : 0;
        }

        /// <summary>The share of the pay, per cent, up to which a request for a raise is agreed by itself: the option, held to its ends. 0 is off.</summary>
        private static int AgreeLimit()
        {
            return CompanyCatalogue.Clamp(Settings.EconomyCompanyAgreeUpTo, 0, CompanyCatalogue.AgreeUpToMost);
        }

        /// <summary>The line a request agreed by itself writes with Developer diagnostics on: what was asked against the pay and the limit, and the standing it moved.</summary>
        private void AgreedLine(StaffFile f, int limit, int raise, int standing)
        {
            int paid = System.Math.Max(1, f.Paid - raise);
            Logger?.Info("Company check (staff, " + f.Name + "): the request for " + raise + " an hour more (hundredths) on " + paid + " is " + raise * 100L / paid
                         + "% of the pay, inside the limit of " + limit + "%, and nobody else answers it: agreed by itself, standing " + standing + " to " + f.Standing + ": PASS");
        }

        partial void StaffDay(int day)
        {
            CompanyState s = _state;
            int yesterday = day - 1, asked = 0;
            StaffFile firstAsked = null;
            int limit = AgreeLimit(), agreed = 0, agreedRaise = 0;   // the option that agrees a request by itself (0 is off), and what it did on this pass
            StaffFile firstAgreed = null;
            if (_raisePay.Length < _shops.Count)
            {
                _raisePay = new int[_shops.Count * 2];
                _sickPay = new int[_shops.Count * 2];
                _sickHeads = new int[_shops.Count * 2];
            }
            System.Array.Clear(_raisePay, 0, _raisePay.Length);
            System.Array.Clear(_sickPay, 0, _sickPay.Length);
            System.Array.Clear(_sickHeads, 0, _sickHeads.Length);
            _fit.Clear();
            _leaving.Clear();
            AvailabilityDay();
            for (int i = 0; i < s.Staff.Count; i++)
            {
                StaffFile f = s.Staff[i];
                int at = ShopIndex(f.Place);
                if (at < 0)
                {
                    continue;
                }
                if (f.Raise > 0 && f.Hours > 0)
                {
                    _raisePay[at] += StaffRules.Pay(f.Raise, f.Hours);
                }
                f.Hours = 0;
                if (StaffRules.GivesWay(f))
                {
                    GaveWay(f, day);   // the game's own rival offer to them opened overnight: theirs decides, not the company's
                }
                // The game picks the new day's absences after its day event, and this pass runs after that: f.Sick is today's, the day that ended was noted at midnight.
                if (f.SickEnded)
                {
                    f.SickEnded = false;
                    _sickPay[at] += StaffRules.SickPay(f, s.SickPolicy);
                    _sickHeads[at]++;
                    StaffRules.SickDay(f, s.SickPolicy);
                }
                int standing = f.Standing;
                StaffNote note = StaffRules.Day(f, _level, day, CompanyBridges.ComfortAt(f.Place));
                if (Verbose && note != StaffNote.None)
                {
                    Logger?.Info("Company check (staff, " + f.Name + "): the game's wage at today's prices " + f.Wage + ", agreed raise " + f.Raise
                                 + ", the going rate " + f.Going + " (hundredths an hour), " + StaffRules.Gap(f.Going, f.Paid) + " thousandths under it for "
                                 + f.UnderDays + " day(s), strictness " + _level + ", standing " + standing + " to " + f.Standing + ": " + note + ": PASS");
                }
                // A request waiting, today's or an older one the going rate has brought inside the limit, that nobody else answers: agreed here, as the player's Agree is.
                int standingNow = f.Standing, raise;
                bool agree = CompanyDay.AgreeByItself(this, f, limit, day, out raise);
                if (!agree && note == StaffNote.Asked && !Manages(f.Place, ManagerTask.Raises, f.Id))   // a manager answers it: nobody is asked
                {
                    asked++;
                    firstAsked = firstAsked ?? f;
                }
                else if (note == StaffNote.AskLapsed)
                {
                    Tell(NotificationType.Warning, "reallife_co_note_raise_lapsed", new Dictionary<string, string> { { "name", f.Name } },
                        TabStaff, "emp:" + f.Id);
                }
                if (agree)
                {
                    agreedRaise += raise;
                    agreed++;
                    firstAgreed = firstAgreed ?? f;
                    if (Verbose)
                    {
                        AgreedLine(f, limit, raise, standingNow);
                    }
                }
                if (StaffRules.OfferLapsed(f, day))
                {
                    StaffRules.OfferAnswer(f, false, day);
                    Tell(NotificationType.Warning, "reallife_co_note_offer_lapsed",
                        new Dictionary<string, string> { { "name", f.Name }, { "rival", f.Rival }, { "day", f.LeaveDay.ToString() } }, TabStaff, "emp:" + f.Id);
                }
                if (f.LeaveDay > 0 && day >= f.LeaveDay)
                {
                    _leaving.Add(f);
                }
                else if (StaffRules.Wanted(f, _level, day))
                {
                    _fit.Add(f);
                }
            }
            for (int i = 0; i < _shops.Count; i++)
            {
                CompanyShop shop = _shops[i];
                // Taken whatever the cash is, as the game takes its own wages.
                if (_raisePay[i] > 0)
                {
                    WagePaid(_raisePay[i], CompanyGame.RaiseKey, shop, yesterday, "the agreed raises of its staff for the hours the game counted on day " + yesterday);
                }
                if (_sickPay[i] > 0)
                {
                    WagePaid(_sickPay[i], CompanyGame.SickKey, shop, yesterday, _sickHeads[i] + " off sick on day " + yesterday + " by the game's own absences, policy "
                                                                           + s.SickPolicy + " (" + CompanyText.Share(CompanyCatalogue.SickShare[s.SickPolicy]) + " of a day's pay)");
                }
            }
            if (asked == 1)
            {
                Tell(NotificationType.Info, "reallife_co_note_raise_one",
                    new Dictionary<string, string> { { "name", firstAsked.Name }, { "business", ShopName(firstAsked.Place) } }, TabStaff, "emp:" + firstAsked.Id);
            }
            else if (asked > 1)
            {
                Tell(NotificationType.Info, "reallife_co_note_raise_many", new Dictionary<string, string> { { "count", asked.ToString() } }, TabStaff, null);
            }
            if (agreed > 0)
            {
                Logger?.Info("Company: " + agreed + " request(s) for a raise agreed by themselves on day " + day + ", each asking " + limit
                             + "% of the pay or less and answered by nobody else: " + agreedRaise + " more an hour in all (hundredths); no wage of the game's is changed.");
            }
            if (agreed == 1)
            {
                Tell(NotificationType.Success, "reallife_co_note_raise_auto_one", new Dictionary<string, string>
                {
                    { "name", firstAgreed.Name }, { "raise", CompanyText.Wage(agreedRaise) }, { "limit", CompanyText.Share(limit * 10) }, { "standing", firstAgreed.Standing.ToString() }
                }, TabStaff, "emp:" + firstAgreed.Id);
            }
            else if (agreed > 1)
            {
                Tell(NotificationType.Success, "reallife_co_note_raise_auto_many", new Dictionary<string, string>
                {
                    { "count", agreed.ToString() }, { "raise", CompanyText.Wage(agreedRaise) }, { "limit", CompanyText.Share(limit * 10) }
                }, TabStaff, null);
            }
            if (asked > 0 && StaffRules.AgreesNothing(limit, _level) && _lowTold != limit * 10 + _level)
            {
                _lowTold = limit * 10 + _level;   // a limit under every request there can be agrees nothing: said once for each limit at each strictness
                Tell(NotificationType.Info, "reallife_co_note_raise_auto_low", new Dictionary<string, string>
                {
                    { "limit", CompanyText.Share(limit * 10) }, { "least", CompanyText.Share(StaffRules.LimitLeast(_level) * 10) }
                }, TabStaff, null);
            }
            for (int i = 0; i < _leaving.Count; i++)
            {
                Leave(_leaving[i]);
            }
            _leaving.Clear();
            Approach(day);
            _fit.Clear();
            Recount();
            for (int i = 0; i < _shops.Count; i++)
            {
                ShopStaffDay(_shops[i], i, day);
            }
        }

        /// <summary>
        /// A rival's offer just made to somebody, matched at once as the player's Match it is (<see cref="StaffRules.OfferAnswer"/>), when "Match rivals' offers
        /// automatically" is on, the offer is within the limit of the option that agrees raises by itself, and no manager answers offers there. False where it
        /// is not, and the offer waits for its answer as before. The player is told of the night's matches together, never for each.
        /// </summary>
        private bool MatchRival(StaffFile f, int day)
        {
            int limit = RivalAnswerRules.OfferLimit(Settings.EconomyCompanyAgreeUpTo, CompanyCatalogue.AgreeUpToMost);
            if (!Settings.EconomyCompanyMatchRivals || f.PoachDay == 0 || StaffRules.GivesWay(f) || Manages(f.Place, ManagerTask.Offers, f.Id)
                || !RivalMatchRules.WithinOffer(f.Paid, f.PoachOffer, limit))
            {
                return false;
            }
            string rival = f.Rival;
            int offer = f.PoachOffer, before = f.Paid;
            StaffRules.OfferAnswer(f, true, day);
            RivalMatches.Matched(day, RivalMatchRules.Monthly(System.Math.Max(0, f.Paid - before), GameCalendar.MonthDays));
            Logger?.Info("Company: " + rival + "'s offer of " + offer + " an hour (hundredths) to " + f.Name + " matched by itself (limit " + limit + "%): agreed raise now " + f.Raise + ".");
            return true;
        }

        private void Approach(int day)
        {
            CompanyState s = _state;
            if (_fit.Count == 0 || day < s.PoachRest || !StaffRules.Approach(s.Seed, s.Age, _level, CompanyBridges.EsteemNow()))
            {
                return;
            }
            StaffFile f = _fit[StaffRules.Who(s.Seed, s.Age, _fit.Count)];
            CompanyShop shop = ShopAt(f.Place);
            string rival = shop != null && CompanyBridges.Rival != null ? CompanyBridges.Rival(shop.Reg) : null;
            StaffRules.Offer(f, CompanyStore.Clean(string.IsNullOrEmpty(rival) ? CompanyText.T("reallife_co_rival_default") : rival), day);
            s.PoachRest = day + CompanyCatalogue.PoachCompanyRestDays;
            if (MatchRival(f, day))
            {
                return;   // matched by itself, and told with the others of the night in one notice (RivalMatches)
            }
            if (!Manages(f.Place, ManagerTask.Offers, f.Id))
            {
                Tell(NotificationType.Warning, "reallife_co_note_offer", new Dictionary<string, string>
                {
                    { "name", f.Name }, { "rival", f.Rival }, { "wage", CompanyText.Wage(f.PoachOffer) }, { "days", CompanyCatalogue.PoachAnswerDays.ToString() }
                }, TabStaff, "emp:" + f.Id);
            }
            if (Verbose)
            {
                Logger?.Info("Company check (staff, a rival's offer): " + f.Name + " has skill " + f.Skill + " (from " + CompanyCatalogue.PoachSkill + "), is paid "
                             + f.Paid + " against a going rate of " + f.Going + ", one of " + _fit.Count + " who fit; " + f.Rival + " offers " + f.PoachOffer
                             + ", to be answered within " + CompanyCatalogue.PoachAnswerDays + " day(s): PASS");
            }
        }

        private void ShopStaffDay(CompanyShop shop, int at, int day)
        {
            ShopFile file = shop.File;
            if (StaffRules.OvertimeRuns(file, day - 1) && file.OvertimeCost > 0)
            {
                WagePaid(file.OvertimeCost, CompanyGame.OvertimeKey, shop, day - 1,
                    CompanyCatalogue.OvertimeHours + " extra hours each at time and a half on day " + (day - 1));
            }
            StaffRules.OvertimeDay(file, day);
            if (file.StrikeFrom > 0 && day >= file.StrikeEnd)
            {
                EndStrike(shop, StrikeAnswer.SitOut, day);
                Tell(NotificationType.Info, "reallife_co_note_strike_over", new Dictionary<string, string> { { "business", shop.Name } }, TabStaff, null);
            }
            else if (StaffRules.CanStrike(file, day) && StaffRules.StrikeDue(shop.Low, shop.Staff, _level)
                     && !(CompanyBridges.Dispute != null && CompanyBridges.Dispute(shop.Reg)))
            {
                StaffRules.Call(file, _level, day);
                Tell(NotificationType.Warning, "reallife_co_note_strike_called", new Dictionary<string, string>
                {
                    { "business", shop.Name }, { "low", shop.Low.ToString() }, { "count", shop.Staff.ToString() }, { "days", (file.StrikeEnd - file.StrikeFrom).ToString() }
                }, TabStaff, "strike:" + file.Place);
                if (Verbose)
                {
                    Logger?.Info("Company check (staff, a strike at " + shop.Name + "): " + shop.Low + " of " + shop.Staff + " stand at " + CompanyCatalogue.StrikeStanding
                                 + " or lower (" + CompanyText.Share(CompanyCatalogue.StrikeShare) + " needed), strictness " + _level + ": called for day "
                                 + file.StrikeFrom + ", back on day " + file.StrikeEnd + ": PASS");
                }
            }
            // After the strike's turn, so that no overtime is offered the morning one is called. Where the game keeps no
            // customer figure, extra hours would bring nobody.
            bool busy = (file.Pushing(day) || _cycle == CycleState.Boom) && Promoted(shop);
            if (shop.Staff > 0 && StaffRules.OvertimeOffered(file, busy, _state.Seed, _state.Age, at, day))
            {
                file.OvertimeAsk = day;
                if (!Manages(file.Place, ManagerTask.Overtime))
                {
                    Tell(NotificationType.Info, "reallife_co_note_overtime", new Dictionary<string, string>
                    {
                        { "business", shop.Name }, { "cost", CompanyText.Money(OvertimeCost(file.Place)) }, { "percent", CompanyCatalogue.OvertimeFootfall.ToString() },
                        { "days", CompanyCatalogue.OvertimeDays.ToString() }
                    }, TabStaff, "ot:" + file.Place);
                }
            }
        }

        // Each hour, the company's offers and notices give way to an offer of the game's that has opened since (its special
        // rivals' planned moves come at any hour). A strike morning: business pressure's own closure shuts the doors for
        // some hours and reopens them itself.
        partial void StaffHour(int day, int hour)
        {
            RivalMatches.Flush(day, hour);   // the night's matched offers, told once (also by the professionals' hour)
            GiveWayAll(day);
            if (hour != CompanyCatalogue.StrikeHour)
            {
                return;
            }
            for (int i = 0; i < _shops.Count; i++)
            {
                if (_shops[i].File.Striking(day))
                {
                    bool shut = CompanyBridges.Close != null && CompanyBridges.Close(_shops[i].Reg, CompanyCatalogue.StrikeClosedHours);
                    if (Verbose)
                    {
                        Logger?.Info("Company check (staff, a strike at " + _shops[i].Name + "): "
                                     + (shut ? "shut for " + CompanyCatalogue.StrikeClosedHours + " hours by business pressure's own closure, which reopens it"
                                         : "not shut (business pressure is off, or it was closed already)") + "; " + CompanyCatalogue.StrikeFootfall
                                     + "% of customers through its footfall figure: PASS");
                    }
                }
            }
        }

        // Relaxed has no strikes and no poaching: what is called or waiting is taken back.
        partial void StaffLevel()
        {
            if (_state == null || CompanyCatalogue.StrikeDays[_level] > 0)
            {
                return;
            }
            for (int i = 0; i < _state.Shops.Count; i++)
            {
                _state.Shops[i].StrikeFrom = _state.Shops[i].StrikeEnd = 0;
            }
            for (int i = 0; i < _state.Staff.Count; i++)
            {
                _state.Staff[i].PoachDay = _state.Staff[i].PoachOffer = 0;
            }
        }

        /// <summary>The player walked in: their staff's standing moves. Returns how many moved.</summary>
        public int Visited(string place, int points)
        {
            if (!On(CompanyPart.Staff) || _state == null || points == 0 || place == null)
            {
                return 0;
            }
            int moved = 0;
            for (int i = 0; i < _state.Staff.Count; i++)
            {
                StaffFile f = _state.Staff[i];
                if (f.Place == place)
                {
                    StaffRules.MoveStanding(f, points);
                    moved++;
                }
            }
            if (moved > 0)
            {
                Recount();
            }
            return moved;
        }

        private void WagePaid(int amount, string key, CompanyShop shop, int? day, string how)
        {
            Cost(amount, key, shop, shop.Name, CostKind.Wages, day, how, true);
        }

        // They go by the game's own resignation, once, and their file with them; with nothing to leave by, they stay.
        private void Leave(StaffFile f)
        {
            EmployeeInstance e = CompanyGame.Employee(f.Id);
            if (e == null || CompanyBridges.Leave == null || !CompanyBridges.Leave(e))
            {
                f.LeaveDay = 0;
                Logger?.Info("Company: " + f.Name + " was to leave today and stays: "
                             + (e == null ? "the game no longer has them." : CompanyBridges.Leave == null ? "there is nothing to have them leave by." : "they are not the player's to let go."));
                return;
            }
            _state.Staff.Remove(f);
            Tell(NotificationType.Warning, "reallife_co_note_left", new Dictionary<string, string> { { "name", f.Name }, { "business", ShopName(f.Place) } }, TabStaff, null);
            Logger?.Info("Company: " + f.Name + " has left " + ShopName(f.Place) + " for a rival by the game's own resignation; the agreed raise of " + f.Raise
                         + " went with them.");
        }

        // The company's offers, and the notices worked after them, whose employee the game's own rival offer has reached
        // since: each gives way at once. Once a game hour: a pass over the files, the game read only for the few with an
        // offer or a notice of the company's.
        private void GiveWayAll(int day)
        {
            bool any = false;
            for (int i = 0; i < _state.Staff.Count; i++)
            {
                StaffFile f = _state.Staff[i];
                if (f.PoachDay == 0 && f.LeaveDay == 0)
                {
                    continue;
                }
                CompanyGame.Offers(f);
                if (StaffRules.GivesWay(f))
                {
                    GaveWay(f, day);
                    any = true;
                }
            }
            if (any)
            {
                Changed();
            }
        }

        // One rival's offer to an employee at a time. The game's has come, and the mod cannot stop the game making it, so
        // the company's offer to them, or the notice they work after one, is called off as if never made: no buttons of the
        // company's are left to answer, and they leave, if they do, only by the game's offer. The player is told once.
        private void GaveWay(StaffFile f, int day)
        {
            string rival = f.Rival;
            bool notice = f.LeaveDay > 0;
            StaffRules.GiveWay(f, day);
            Tell(NotificationType.Warning, "reallife_staff_offer_gave_way", new Dictionary<string, string> { { "name", f.Name }, { "rival", rival } }, TabStaff,
                "emp:" + f.Id);
            Logger?.Info("Company: " + f.Name + " has the game's own rival offer in their messages, so " + (notice ? "their notice for " + rival + " is" : rival + "'s offer is")
                         + " called off on day " + day + ": one rival's offer to an employee at a time, and the game's decides.");
        }

        private void EndStrike(CompanyShop shop, StrikeAnswer how, int day)
        {
            List<StaffFile> staff = _state.Staff;
            for (int i = 0; i < staff.Count; i++)
            {
                if (staff[i].Place == shop.File.Place)
                {
                    StaffRules.After(staff[i], how);
                }
            }
            StaffRules.End(shop.File, day);
            Recount();
            if (Verbose)
            {
                Logger?.Info("Company check (staff, the strike at " + shop.Name + "): ended by " + how + " on day " + day + ", " + shop.Staff + " employee(s), "
                             + shop.Low + " still stand low, no new strike before day " + shop.File.StrikeRest + ": PASS");
            }
        }

        public int OvertimeCost(string place)
        {
            int cost = 0;
            for (int i = 0; _state != null && i < _state.Staff.Count; i++)
            {
                cost += _state.Staff[i].Place == place ? StaffRules.OvertimePay(_state.Staff[i]) : 0;
            }
            return cost;
        }

        /// <summary>What ending a strike costs: the payment in all, or a raise's hundredths an hour in all.</summary>
        public int StrikeCost(string place, StrikeAnswer how)
        {
            int cost = 0;
            for (int i = 0; _state != null && i < _state.Staff.Count; i++)
            {
                StaffFile f = _state.Staff[i];
                cost += f.Place != place ? 0 : how == StrikeAnswer.Payment ? StaffRules.StrikePayment(f) : StaffRules.StrikeRaise(f);
            }
            return cost;
        }

        /// <summary>A raise to the going rate nobody asked for: the request the rule makes, agreed.</summary>
        public void GiveRaise(string id)
        {
            StaffFile f = On(CompanyPart.Staff) ? _state.Employee(id) : null;
            if (f == null || !StaffRules.CanGive(f, Save.Day))
            {
                return;
            }
            f.AskDay = Save.Day;
            f.AskTo = f.Going;
            AnswerRaise(id, RaiseAnswer.Agree);
        }

        /// <summary>The bonus a place's staff are given in place of a raise: the starting sum scaled by the place's wage band, at today's prices.</summary>
        internal int BonusOf(string place)
        {
            return StaffRules.BonusFor(Rule(ManagedAt(place), PolicyField.PayBand), _index);
        }

        public void AnswerRaise(string id, RaiseAnswer answer)
        {
            StaffFile f = On(CompanyPart.Staff) ? _state.Employee(id) : null;
            if (f == null || f.AskDay == 0)
            {
                return;
            }
            int bonus = answer == RaiseAnswer.Bonus ? BonusOf(f.Place) : 0;
            if (bonus > 0 && !Cost(bonus, CompanyGame.BonusKey, ShopAt(f.Place), f.Name, CostKind.Wages, null,
                    "a one-off bonus in place of a raise, at today's prices (" + _index + ")"))
            {
                Notifications.ShowInsufficientMoney();
                return;
            }
            int raise = StaffRules.RaiseFor(f, answer), standing = f.Standing;
            StaffRules.Answer(f, answer, Save.Day);
            Logger?.Info("Company: " + f.Name + "'s request for " + f.Going + " an hour (hundredths) answered: " + answer + ". Agreed raise now " + f.Raise
                         + " (" + raise + " more" + (bonus > 0 ? ", a bonus of " + bonus + " paid" : string.Empty) + "), standing " + standing + " to " + f.Standing
                         + "; the game's wage of " + f.Wage + " is not changed.");
            Notify(answer == RaiseAnswer.Refuse ? NotificationType.Warning : NotificationType.Success,
                answer == RaiseAnswer.Agree ? "reallife_co_note_raise_agreed" : answer == RaiseAnswer.Less ? "reallife_co_note_raise_less"
                    : answer == RaiseAnswer.Bonus ? "reallife_co_note_raise_bonus" : "reallife_co_note_raise_refused",
                new Dictionary<string, string>
                {
                    { "name", f.Name }, { "raise", CompanyText.Wage(raise) }, { "standing", f.Standing.ToString() }, { "amount", CompanyText.Money(bonus) },
                    { "days", CompanyCatalogue.RaiseRestDays.ToString() }
                }, 8f);
            Recount();
            Changed();
        }

        /// <summary>How many raises are asked for, and what all of them add an hour, in hundredths.</summary>
        public int RaisesWaiting(out int perHour)
        {
            int waiting = 0;
            perHour = 0;
            for (int i = 0; _state != null && i < _state.Staff.Count; i++)
            {
                if (_state.Staff[i].AskDay > 0)
                {
                    waiting++;
                    perHour += StaffRules.RaiseFor(_state.Staff[i], RaiseAnswer.Agree);
                }
            }
            return waiting;
        }

        /// <summary>
        /// Every request for a raise waiting answered at once, as each one's own answer is: agree, offer less (half of what was asked) or refuse.
        /// A bonus is paid one by one, so it is not an answer for all.
        /// </summary>
        public void AnswerAllRaises(RaiseAnswer answer)
        {
            if (!On(CompanyPart.Staff))
            {
                return;
            }
            int raise;
            int count = StaffRules.AnswerAll(_state.Staff, answer, Save.Day, out raise);
            if (count == 0)
            {
                return;
            }
            Logger?.Info("Company: " + count + " request(s) for a raise answered together: " + answer + ", " + raise
                         + " more an hour in all (hundredths); no wage of the game's is changed.");
            Notify(answer == RaiseAnswer.Refuse ? NotificationType.Warning : NotificationType.Success,
                answer == RaiseAnswer.Refuse ? "reallife_co_note_raise_all_refused"
                    : answer == RaiseAnswer.Less ? "reallife_co_note_raise_all_less" : "reallife_co_note_raise_all_agreed",
                new Dictionary<string, string> { { "count", count.ToString() }, { "raise", CompanyText.Wage(raise) } }, 8f);
            Recount();
            Changed();
        }

        public void AnswerOffer(string id, bool match)
        {
            StaffFile f = On(CompanyPart.Staff) ? _state.Employee(id) : null;
            if (f == null || f.PoachDay == 0)
            {
                return;
            }
            CompanyGame.Offers(f);
            if (StaffRules.GivesWay(f))
            {
                GaveWay(f, Save.Day);   // the game's own offer came while this page was open: it is the one to answer
                Changed();
                return;
            }
            int offer = f.PoachOffer;
            StaffRules.OfferAnswer(f, match, Save.Day);
            Logger?.Info("Company: " + f.Rival + "'s offer of " + offer + " an hour (hundredths) to " + f.Name + " was "
                         + (match ? "matched: agreed raise now " + f.Raise : "not matched: they leave on day " + f.LeaveDay) + ".");
            Notify(match ? NotificationType.Success : NotificationType.Warning, match ? "reallife_co_note_offer_matched" : "reallife_co_note_offer_declined",
                new Dictionary<string, string> { { "name", f.Name }, { "rival", f.Rival }, { "wage", CompanyText.Wage(offer) }, { "day", f.LeaveDay.ToString() } },
                8f);
            Changed();
        }

        /// <summary>A strike settled by a raise for all or a payment; sat out, it simply runs its length.</summary>
        public void SettleStrike(string place, StrikeAnswer how)
        {
            CompanyShop shop = On(CompanyPart.Staff) ? ShopAt(place) : null;
            if (shop == null || shop.File.StrikeFrom == 0 || how == StrikeAnswer.SitOut)
            {
                return;
            }
            int cost = StrikeCost(place, how);
            if (how == StrikeAnswer.Payment && !Cost(cost, CompanyGame.StrikeKey, shop, shop.Name, CostKind.Wages, null,
                    CompanyCatalogue.StrikePayHours + " hours' pay to each of " + shop.Staff + " employee(s)"))
            {
                Notifications.ShowInsufficientMoney();
                return;
            }
            EndStrike(shop, how, Save.Day);
            Refoot(shop);
            Notify(NotificationType.Success, how == StrikeAnswer.Raise ? "reallife_co_note_strike_raise" : "reallife_co_note_strike_paid",
                new Dictionary<string, string> { { "business", shop.Name }, { "amount", how == StrikeAnswer.Raise ? CompanyText.Wage(cost) : CompanyText.Money(cost) } },
                9f);
            Changed();
        }

        public void AnswerOvertime(string place, bool agree)
        {
            CompanyShop shop = On(CompanyPart.Staff) ? ShopAt(place) : null;
            if (shop == null || shop.File.OvertimeAsk == 0)
            {
                return;
            }
            int cost = OvertimeCost(place);
            agree &= shop.File.StrikeFrom == 0;   // as the rule has it: no overtime while a strike is called or on
            StaffRules.OvertimeAnswer(shop.File, agree, cost, Save.Day);
            for (int i = 0; agree && i < _state.Staff.Count; i++)
            {
                if (_state.Staff[i].Place == place)
                {
                    StaffRules.MoveStanding(_state.Staff[i], CompanyCatalogue.OvertimeStanding);
                }
            }
            Logger?.Info("Company: overtime at " + shop.Name + " " + (agree ? "agreed: " + cost + " a day for " + CompanyCatalogue.OvertimeDays + " day(s), +"
                                                                               + CompanyCatalogue.OvertimeFootfall + "% of customers until day " + shop.File.OvertimeEnd
                                                                             : "refused") + ".");
            Refoot(shop);
            Recount();
            Changed();
        }

        public void SetSickPolicy(int policy)
        {
            if (!On(CompanyPart.Staff))
            {
                return;
            }
            _state.SickPolicy = CompanyCatalogue.Clamp(policy, 0, CompanyCatalogue.SickShare.Length - 1);
            Logger?.Info("Company: sick pay policy set to " + _state.SickPolicy + " (" + CompanyText.Share(CompanyCatalogue.SickShare[_state.SickPolicy])
                         + " of a day's pay).");
            Changed();
        }

        /// <summary>The businesses whose strike starts on a day, for the morning paper.</summary>
        public void StrikesFrom(int day, List<string> names)
        {
            for (int i = 0; On(CompanyPart.Staff) && i < _shops.Count; i++)
            {
                if (_shops[i].File.StrikeFrom == day)
                {
                    names.Add(_shops[i].Name);
                }
            }
        }

        partial void StaffAlerts(int day)
        {
            int asks = 0;
            for (int i = 0; i < _state.Staff.Count; i++)
            {
                StaffFile f = _state.Staff[i];
                asks += f.AskDay > 0 ? 1 : 0;
                if (f.PoachDay > 0)
                {
                    Alert(9, PlaceNumber(f.Id), f.PoachDay + CompanyCatalogue.PoachAnswerDays, CompanyText.T("reallife_co_plan_offer_title", "name", f.Name),
                        CompanyText.T("reallife_co_plan_offer_what", "rival", f.Rival, "wage", CompanyText.Wage(f.PoachOffer)), null,
                        CompanyText.T("reallife_co_plan_offer_missed"));
                }
            }
            if (asks > 0)
            {
                Alert(6, 0, day, CompanyText.T("reallife_co_plan_raise_title"), CompanyText.T("reallife_co_plan_raise_what", "count", asks.ToString()), null,
                    CompanyText.T("reallife_co_plan_raise_missed"));
            }
            for (int i = 0; i < _shops.Count; i++)
            {
                ShopFile file = _shops[i].File;
                if (file.StrikeCalled(day))
                {
                    Alert(7, PlaceNumber(file.Place), file.StrikeFrom, CompanyText.T("reallife_co_plan_strike_title", "business", _shops[i].Name),
                        CompanyText.T("reallife_co_plan_strike_what", "days", (file.StrikeEnd - file.StrikeFrom).ToString()), null,
                        CompanyText.T("reallife_co_plan_strike_missed"));
                }
                if (file.OvertimeAsk > 0)
                {
                    Alert(10, PlaceNumber(file.Place), file.OvertimeAsk + CompanyCatalogue.OvertimeAnswerDays,
                        CompanyText.T("reallife_co_plan_overtime_title", "business", _shops[i].Name), CompanyText.T("reallife_co_plan_overtime_what"),
                        CompanyText.T("reallife_planner_costs", "amount", CompanyText.Money(OvertimeCost(file.Place))), null);
                }
            }
        }
    }
}

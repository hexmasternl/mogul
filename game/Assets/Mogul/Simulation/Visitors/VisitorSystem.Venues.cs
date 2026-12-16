using System.Collections.Generic;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Venue visits (game-play-food-drink-catalogue-expansion design §3–§6): admission against the opening hours, the
    /// seats and the group's budget; payment on arrival booked as Food &amp; drink; the choice among open venues with
    /// free seats in walking reach, weighted by inverse distance (a restaurant first in the evening); the evening plan
    /// that grows with bars in reach; a day group's stop before driving off; and everyone out at closing time. Occupancy
    /// is counted from the visitors, so only the visitors' own venue fields are saved.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        public const byte StopEvening = 0;
        public const byte StopDay = 1;
        public const byte StopLunch = 2;
        public const byte StopParty = 3;

        [Mogul.Simulation.Saving.NotSaved("Counted from the visitors at the start of every venue step.")]
        private readonly Dictionary<int, int> _venueGuests = new Dictionary<int, int>();

        [Mogul.Simulation.Saving.NotSaved("A lookup over the world's venues, rebuilt every venue step.")]
        private readonly Dictionary<int, VisitorVenue> _venueById = new Dictionary<int, VisitorVenue>();

        [Mogul.Simulation.Saving.NotSaved("Venue ids the world has listed since the start or load; tells a removed venue from one never listed.")]
        private readonly HashSet<int> _venuesSeen = new HashSet<int>();

        /// <summary>The guests inside venue <paramref name="venueId"/> now (counted from the visitors, so it needs no saving).</summary>
        public int VenueGuests(int venueId)
        {
            var n = 0;
            foreach (var v in Registry.All)
            {
                if (v.State == VisitorState.InVenue && v.VenueId == venueId)
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>The most a guest of <paramref name="budget"/> spends on one visit (0 without a budget).</summary>
        public long SpendCap(VisitorBudget? budget)
        {
            if (!budget.HasValue)
            {
                return 0;
            }

            var caps = Tuning.VenueSpendCap;
            var i = (int)budget.Value;
            return caps != null && i >= 0 && i < caps.Length ? caps[i] : 0;
        }

        /// <summary>Whether <paramref name="venue"/> lets a new guest in at <paramref name="now"/> (hours only; a plain venue always does).</summary>
        public bool VenueAdmits(in VisitorVenue venue, long now)
        {
            if (!venue.HasDesign)
            {
                return true;
            }

            return VenueHours.Admits(venue.Design, HourOf(now), venue.Connected, IsSeasonDay(DayOf(now)), Tuning.LiftHours.OpenHour);
        }

        private void RefreshVenues(IVisitorWorld world)
        {
            _venueById.Clear();
            _venueGuests.Clear();
            foreach (var venue in world.Venues)
            {
                _venueById[venue.Id] = venue;
                _venuesSeen.Add(venue.Id);
            }

            foreach (var v in Registry.All)
            {
                if (v.State == VisitorState.InVenue && v.VenueId >= 0)
                {
                    _venueGuests.TryGetValue(v.VenueId, out var n);
                    _venueGuests[v.VenueId] = n + 1;
                }
            }
        }

        private int GuestsIn(int venueId) => _venueGuests.TryGetValue(venueId, out var n) ? n : 0;

        private bool HasSeat(in VisitorVenue venue) => GuestsIn(venue.Id) < venue.Seats;

        /// <summary>
        /// The venue to visit from <paramref name="from"/> at <paramref name="now"/>: among the venues that admit now, have
        /// a free seat, lie in walking reach (plain venues: any distance) and pass <paramref name="filter"/>, chosen with
        /// inverse-distance weights on the agent random stream. With <paramref name="restaurantFirst"/> only restaurants
        /// compete when one qualifies. Null when none qualifies.
        /// </summary>
        private VisitorVenue? ChooseVenue(IVisitorWorld world, float2 from, long now, bool restaurantFirst, System.Func<VisitorVenue, bool> filter,
            int exclude = -1)
        {
            var candidates = new List<(VisitorVenue Venue, float Weight)>();
            var anyRestaurant = false;
            foreach (var venue in world.Venues)
            {
                if (venue.Id == exclude || !VenueAdmits(venue, now) || !HasSeat(venue) || (filter != null && !filter(venue)))
                {
                    continue;
                }

                var d = math.distance(from, venue.Position);
                if (venue.HasDesign && d > Tuning.VenueReachM)
                {
                    continue;
                }

                candidates.Add((venue, 1f / math.max(d, 10f)));
                anyRestaurant |= venue.IsRestaurant;
            }

            if (restaurantFirst && anyRestaurant)
            {
                candidates.RemoveAll(c => !c.Venue.IsRestaurant);
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            var total = 0f;
            foreach (var c in candidates)
            {
                total += c.Weight;
            }

            var pick = _agentRandom.NextFloat(0f, total);
            foreach (var c in candidates)
            {
                pick -= c.Weight;
                if (pick <= 0f)
                {
                    return c.Venue;
                }
            }

            return candidates[candidates.Count - 1].Venue;
        }

        /// <summary>Valley venues (all kinds, or only bars and dancings) within reach of <paramref name="at"/>.</summary>
        private static int ValleyVenuesNear(IVisitorWorld world, float2 at, float reach, bool barsOnly)
        {
            var n = 0;
            foreach (var venue in world.Venues)
            {
                if (venue.IsValley && (!barsOnly || !venue.IsRestaurant) && math.distance(at, venue.Position) <= reach)
                {
                    n++;
                }
            }

            return n;
        }

        // --- the evening plan (design §5) -------------------------------------------------------------------------

        /// <summary>Draws a stay guest's evening: the chance and the number of stops grow with the valley bars near home.</summary>
        private void PlanEvening(IVisitorWorld world, VisitorGroup group, Visitor v, long now)
        {
            v.VenuesLeft = 0;
            if (world.Venues.Count == 0)
            {
                return;
            }

            var n = ValleyVenuesNear(world, HomePosition(world, group.HomeKind, group.HomeId), Tuning.VenueReachM, true);
            var chance = math.min(Tuning.EveningVenueChance + Tuning.EveningChancePerBar * n, Tuning.EveningChanceMax);
            if (_agentRandom.NextFloat() >= chance)
            {
                return;
            }

            var max = Tuning.EveningVenuesMax + math.min(n / 2, Tuning.EveningExtraStopsMax);
            v.VenuesLeft = _agentRandom.NextInt(Tuning.EveningVenuesMin, max + 1);
            var start = math.max((double)now, At(DayOf(now), VenueHours.ValleyOpens));
            var wait = start + _agentRandom.NextFloat(0f, 3600f);
            if (v.State == VisitorState.InAccommodation)
            {
                v.WaitUntil = wait; // a member still out (on the slopes, at a party) keeps their own clock and goes out when home
            }
        }

        /// <summary>Sends a stay guest at home to the next evening venue; ends the evening when none admits.</summary>
        private void GoToEveningVenue(IVisitorWorld world, Visitor v, long now)
        {
            if (HourOf(now) >= VenueHours.ValleyLastAdmission)
            {
                v.VenuesLeft = 0;
                return;
            }

            var venue = ChooseVenue(world, v.Position, now, v.VenueVisitsToday == 0, x => x.IsValley, v.VenueId);
            if (venue == null)
            {
                v.VenuesLeft = 0;
                return;
            }

            WalkToVenue(v, venue.Value, StopEvening);
        }

        // --- the day visitors' stop (design §5) -------------------------------------------------------------------

        /// <summary>
        /// When a day group is back at its lot after 16:30: with a chance that grows with the valley venues near the lot,
        /// it visits one venue first. True when it goes.
        /// </summary>
        private bool TryDayVenueStop(IVisitorWorld world, VisitorGroup group, long now)
        {
            var day = DayOf(now);
            if (group.VenueStopDay == day)
            {
                return false;
            }

            group.VenueStopDay = day;
            if (world.Venues.Count == 0 || HourOf(now) < VenueHours.ValleyOpens || HourOf(now) >= VenueHours.ValleyLastAdmission)
            {
                return false;
            }

            var lot = HomePosition(world, group.HomeKind, group.HomeId);
            RefreshVenues(world);
            var m = ValleyVenuesNear(world, lot, Tuning.VenueReachM, false);
            if (m == 0)
            {
                return false;
            }

            var chance = math.min(Tuning.DayStopChance + Tuning.DayStopChancePerVenue * m, Tuning.DayStopChanceMax);
            if (_agentRandom.NextFloat() >= chance)
            {
                return false;
            }

            var venue = ChooseVenue(world, lot, now, false, x => x.IsValley);
            if (venue == null)
            {
                return false;
            }

            foreach (var id in group.Members)
            {
                var v = Registry.Find(id);
                if (v.State == VisitorState.InAccommodation)
                {
                    v.VenuesLeft = 1;
                    WalkToVenue(v, venue.Value, StopDay);
                }
            }

            return true;
        }

        // --- walking, entering and leaving ----------------------------------------------------------------------

        private void WalkToVenue(Visitor v, in VisitorVenue venue, byte stop)
        {
            v.VenueId = venue.Id;
            v.VenueStop = stop;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToVenue;
            v.WalkTarget = venue.Position;
            v.Node = v.Edge = -1;
        }

        /// <summary>
        /// A visitor reached their venue: in when it admits, has a seat and the budget allows the spend (paid now, booked
        /// as Food &amp; drink); otherwise they try another venue in reach, or go home.
        /// </summary>
        private void ArriveAtVenue(IVisitorWorld world, Visitor v, long t)
        {
            if (_venueById.Count != world.Venues.Count)
            {
                RefreshVenues(world);
            }

            var group = Registry.FindGroup(v.GroupId);
            if (_venueById.TryGetValue(v.VenueId, out var venue) && TryEnter(world, v, group, venue, t))
            {
                return;
            }

            // Refused: another venue in reach, or home.
            if (v.VenueStop != StopLunch && v.VenueStop != StopParty)
            {
                var other = ChooseVenue(world, v.Position, t, false,
                    x => x.IsValley && x.SpendTaler <= SpendCap(group?.Budget), v.VenueId);
                if (other != null)
                {
                    WalkToVenue(v, other.Value, v.VenueStop);
                    return;
                }
            }

            if (v.VenueStop == StopLunch || v.VenueStop == StopParty)
            {
                LeaveMountainVenue(world, v, t);
                return;
            }

            v.VenuesLeft = 0;
            WalkHome(world, v);
        }

        private bool TryEnter(IVisitorWorld world, Visitor v, VisitorGroup group, in VisitorVenue venue, long t)
        {
            if (!VenueAdmits(venue, t) || !HasSeat(venue) || venue.SpendTaler > SpendCap(group?.Budget))
            {
                return false;
            }

            if (venue.SpendTaler > 0)
            {
                var structure = new StructureRef(StructureKind.Venue, venue.Id);
                world.Receive(venue.SpendTaler, FinanceCategory.FoodAndDrink, structure);
                Income.StartDay(DayOf(t));
                Income.Venue(structure, venue.SpendTaler);
                v.SpentToday += (int)venue.SpendTaler;
                v.SpentStay += (int)venue.SpendTaler;
            }

            _venueGuests[venue.Id] = GuestsIn(venue.Id) + 1;
            v.State = VisitorState.InVenue;
            v.VenueVisitsToday++;
            v.WaitUntil = VisitEnd(venue, v, t);
            return true;
        }

        /// <summary>When a visit that starts at <paramref name="t"/> ends: its drawn length, but never after the venue's visits end.</summary>
        private double VisitEnd(in VisitorVenue venue, Visitor v, long t)
        {
            float minutes;
            switch (v.VenueStop)
            {
                case StopDay:
                    minutes = _agentRandom.NextFloat(Tuning.DayStopMinMinutes, Tuning.DayStopMaxMinutes);
                    break;
                case StopLunch:
                    minutes = _agentRandom.NextFloat(Tuning.LunchMinMinutes, Tuning.LunchMaxMinutes);
                    break;
                case StopParty:
                    return PartyLeaveTime(t);
                default:
                    minutes = _agentRandom.NextFloat(Tuning.VenueMinMinutes, Tuning.VenueMaxMinutes);
                    break;
            }

            var end = t + minutes * 60.0;
            return venue.HasDesign ? math.min(end, At(DayOf(t), VenueHours.VisitsEnd(venue.Design))) : end;
        }

        /// <summary>
        /// Every step: guests whose visit is over, or whose venue closed or was removed, leave into their next routine step
        /// (another evening venue or home, the car, the slope).
        /// </summary>
        private void StepVenues(IVisitorWorld world, long now)
        {
            RefreshVenues(world);
            if (_venueGuests.Count == 0)
            {
                return;
            }

            var hour = HourOf(now);
            var season = IsSeasonDay(DayOf(now));
            List<Visitor> leaving = null;
            foreach (var v in Registry.All)
            {
                if (v.State != VisitorState.InVenue || v.VenueId < 0 || v.RetailId >= 0 || v.LessonPhase != LessonPhase.None
                    || v.SalesPhase != 0 || v.ToiletPhase != 0)
                {
                    continue;
                }

                // A venue the world has listed and no longer lists was removed: its guests leave now. One the world never
                // listed (a test seating a visitor) keeps the old rule: leave when the visit is over.
                var gone = !_venueById.TryGetValue(v.VenueId, out var venue) && _venuesSeen.Contains(v.VenueId);
                // Guests already inside finish their visit even if the venue lost its slope to the valley (design §6).
                var closed = !gone && venue.HasDesign && !VenueHours.IsOpen(venue.Design, hour, true, season, Tuning.LiftHours.OpenHour);
                if (gone || closed || v.WaitUntil <= now)
                {
                    (leaving ??= new List<Visitor>()).Add(v);
                }
            }

            if (leaving == null)
            {
                return;
            }

            foreach (var v in leaving)
            {
                LeaveVenue(world, v, now);
            }
        }

        private void LeaveVenue(IVisitorWorld world, Visitor v, long now)
        {
            OnVenueLeft(v, now);
            if (_venueGuests.TryGetValue(v.VenueId, out var n))
            {
                _venueGuests[v.VenueId] = n - 1;
            }

            switch (v.VenueStop)
            {
                case StopLunch:
                case StopParty:
                    LeaveMountainVenue(world, v, now);
                    return;
                case StopDay:
                    v.VenuesLeft = 0;
                    WalkHome(world, v);
                    return;
            }

            v.VenuesLeft = math.max(0, v.VenuesLeft - 1);
            if (v.VenuesLeft > 0 && HourOf(now) < VenueHours.ValleyLastAdmission)
            {
                var next = ChooseVenue(world, v.Position, now, false, x => x.IsValley, v.VenueId);
                if (next != null)
                {
                    WalkToVenue(v, next.Value, StopEvening);
                    return;
                }
            }

            v.VenuesLeft = 0;
            WalkHome(world, v);
        }
    }
}

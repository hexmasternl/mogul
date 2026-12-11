using Mogul.Simulation.Time;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>The daily generator (design §3, visitor-arrivals spec), run at 06:00 on the generator stream.</summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>The demand factor of a day: the season phase from the resort's opening day (0 while it is closed).</summary>
        public float PhaseOn(long day)
        {
            var date = GameCalendar.LocalDateTimeAt(At(day, 12.0)).Date;
            var opening = OpeningDate;
            return opening.HasValue && SeasonDemand.SeasonYearOf(date) == Opening.SeasonYear ? SeasonDemand.On(date, opening.Value, Tuning) : 0f;
        }

        /// <summary>
        /// One generation run. The 06:00 run draws the day's arrivals over the whole windows; a same-day run on opening
        /// (<paramref name="sameDay"/>, game-play-resort-opening design §3) draws stay-guest arrivals from
        /// <paramref name="time"/> to 20:00 and day visitors only before 10:00, from <paramref name="time"/>. While the
        /// first-week guarantee runs, a run that created no stay-guest group adds one (design §4).
        /// </summary>
        private void Generate(IVisitorWorld world, long time, bool sameDay = false)
        {
            var day = DayOf(time);
            var date = GameCalendar.LocalDateTimeAt(time).Date;
            if (!sameDay)
            {
                PlanMornings(day); // the guests already here, open or closed
                RecordOpening(time);
            }

            // Arrivals only while open, and at most one run a day (game-play-open-to-public design §3, §4).
            if (!OpenToPublic || LastGeneratedDay >= day)
            {
                return;
            }

            var phase = PhaseOn(day);
            if (phase <= 0f)
            {
                return;
            }

            MarkGenerated(day);
            TrySellSeasonPasses(world, day, date);

            // The new-resort boost raises the candidates only; the price check keeps the real reputation factor.
            var demand = phase * NewResortDemand.Factor(day, Tuning);

            var hour = (float)HourOf(time);
            var stayFrom = sameDay ? math.max(Tuning.StayArrivalFromHour, hour) : Tuning.StayArrivalFromHour;
            if (stayFrom >= Tuning.StayArrivalToHour)
            {
                return; // too late for arrivals today; the next 06:00 run brings them
            }

            var reputation = world.Reputation;
            var repFactor = world.ReputationFactor(reputation);
            var averageFactor = world.ReputationFactor(PriceRules.AverageReputation);
            var saturday = date.DayOfWeek == System.DayOfWeek.Saturday ? Tuning.SaturdayStayFactor : 1f;
            VisitorGroup first = null;
            var stayGroups = 0;

            // Stay guests, accommodation by accommodation in the world's (id) order.
            foreach (var home in world.Accommodations)
            {
                var free = FreeBeds(home, day, 1);
                if (free <= 0)
                {
                    continue;
                }

                var candidates = (int)math.floor(free * Tuning.ArrivalShare * demand * repFactor * saturday + _generatorRandom.NextFloat());
                for (var c = 0; c < candidates; c++)
                {
                    var group = StayCandidate(home, day, time, reputation, repFactor, averageFactor, stayFrom);
                    if (group != null)
                    {
                        first ??= group;
                        stayGroups++;
                    }
                }
            }

            // Day visitors: only with a ski loop and room on a parking lot, and on opening only before 10:00.
            var dayFrom = sameDay ? math.max(Tuning.DayArrivalFromHour, hour) : Tuning.DayArrivalFromHour;
            if (dayFrom < Tuning.DayArrivalToHour)
            {
                var group = DayVisitors(world, day, date, demand, repFactor, dayFrom);
                first ??= group;
            }

            // The first-week guarantee: one stay-guest group when the run made none.
            if (GuaranteeAppliesOn(day))
            {
                if (stayGroups == 0)
                {
                    VisitorHome? best = null;
                    var bestFree = 0;
                    foreach (var home in world.Accommodations)
                    {
                        var free = FreeBeds(home, day, 1);
                        if (free > bestFree || (free == bestFree && free > 0 && best.HasValue && home.Id < best.Value.Id))
                        {
                            best = home;
                            bestFree = free;
                        }
                    }

                    if (best.HasValue)
                    {
                        var group = StayCandidate(best.Value, day, time, reputation, repFactor, averageFactor, stayFrom);
                        if (group != null)
                        {
                            first = group; // the only stay group of the run comes before any day visitor
                        }
                    }
                }
            }

            Announce(world, first, time);
        }

        /// <summary>
        /// Draws one stay-guest candidate for <paramref name="home"/> (group size, stay, tolerance, arrival from
        /// <paramref name="arriveFrom"/> to 20:00) and books it when it fits and accepts the price; a refusal counts towards
        /// the price Warning. Returns the group, or null.
        /// </summary>
        private VisitorGroup StayCandidate(in VisitorHome home, long day, long time, float reputation, float repFactor, float averageFactor, float arriveFrom)
        {
            var size = GroupSize(ref _generatorRandom);
            var nights = StayLength(reputation, ref _generatorRandom);
            var tolerance = _generatorRandom.NextFloat(Money.ToleranceMin, Money.ToleranceMax);
            var arriveHour = _generatorRandom.NextFloat(arriveFrom, Tuning.StayArrivalToHour);
            size = math.min(size, FreeBeds(home, day, nights));
            if (size <= 0)
            {
                return null;
            }

            var price = Prices.PriceOf(home.Structure, home.NightlyValue);
            if (!PriceRules.Accepts(price, home.NightlyValue, repFactor, averageFactor, tolerance))
            {
                var warning = Refusals.Refused(home.Structure, day, price, home.Name, home.Position, time, _nextNotificationId, Tuning);
                if (warning != null)
                {
                    _nextNotificationId++;
                    Raise(warning);
                }

                return null;
            }

            var group = Registry.AddGroup(new VisitorGroup
            {
                Kind = VisitorKind.StayGuest,
                HomeKind = home.Kind,
                HomeId = home.Id,
                StayStartDay = day,
                StayDays = nights,
                ArriveAt = At(day, arriveHour),
                NightlyPriceTaler = price,
                Tolerance = tolerance,
            });
            for (var m = 0; m < size; m++)
            {
                Registry.AddMember(group, NewMember(ref _generatorRandom));
            }

            group.Budget = BudgetFor(home.Budgets, group.Id);
            InitIdentity(group);
            return group;
        }

        /// <summary>
        /// The budget of stay group <paramref name="groupId"/> booking a home with <paramref name="mix"/>
        /// (game-play-chalets-guesthouses-hostels design §5). The roll is a seeded hash of the group id rather than a draw
        /// from the generator stream, so the groups, stays and arrivals a seed generates stay exactly as before, the
        /// stream saves nothing new, and a group from an older save gets its budget the same way.
        /// </summary>
        public static Mogul.Simulation.Economy.ResortValue.VisitorBudget BudgetFor(Mogul.Simulation.Accommodation.Lodging.BudgetMix mix, int groupId)
        {
            var seed = math.hash(new uint2((uint)groupId, BudgetSalt));
            var random = new Unity.Mathematics.Random(seed == 0 ? 1u : seed);
            return mix.Pick(random.NextFloat());
        }

        private const uint BudgetSalt = 0x62756467; // "budg"

        /// <summary>Finishes a new group's members: a visitor travelling alone is a little more patient (visitor-mood design §1).</summary>
        private void InitIdentity(VisitorGroup group)
        {
            // The lesson each member wants (game-play-ski-school-lessons design §2), from their level and the group's budget.
            foreach (var id in group.Members)
            {
                var m = Registry.Find(id);
                m.Lesson = LessonTypes.Draw(m.Skill, group.Budget ?? Economy.ResortValue.VisitorBudget.Standard, m.AppearanceSeed, Tuning);
            }

            if (group.Members.Count == 1)
            {
                var v = Registry.Find(group.Members[0]);
                v.Patience = VisitorNames.WithSoloBonus(v.Patience);
            }
        }

        /// <summary>The day's day visitors, arriving from <paramref name="arriveFrom"/> to 10:00; returns the first group or null.</summary>
        private VisitorGroup DayVisitors(IVisitorWorld world, long day, System.DateTime date, float phase, float repFactor, float arriveFrom)
        {
            if (world.ParkingLots.Count == 0 || world.Network == null || !world.Network.HasSkiLoop)
            {
                return null;
            }

            // Season-pass holders take their parking spaces before the paying day visitors (lift-pass-types-periods design §4).
            var holders = SeasonHolders(world, day, date, arriveFrom);

            var capacity = 0;
            foreach (var lot in world.ParkingLots)
            {
                capacity += math.max(0, lot.Capacity - DayVisitorsAt(lot.Id, day));
            }

            VisitorGroup first = holders;
            var wanted =(int)math.round(Tuning.Catchment * phase * Tuning.WeekdayFactor(date.DayOfWeek) * repFactor);
            var remaining = math.min(capacity, wanted);
            while (remaining > 0)
            {
                var size = math.min(GroupSize(ref _generatorRandom), remaining);
                var arriveHour = _generatorRandom.NextFloat(arriveFrom, Tuning.DayArrivalToHour);
                var leaveHour = _generatorRandom.NextFloat(Tuning.DayLeaveFromHour, Tuning.DayLeaveToHour);
                VisitorHome? target = null;
                foreach (var lot in world.ParkingLots)
                {
                    var room = lot.Capacity - DayVisitorsAt(lot.Id, day);
                    if (room > 0)
                    {
                        target = lot;
                        size = math.min(size, room);
                        break;
                    }
                }

                if (target == null)
                {
                    break;
                }

                var group = Registry.AddGroup(new VisitorGroup
                {
                    Kind = VisitorKind.DayVisitor,
                    HomeKind = VisitorHomeKind.ParkingLot,
                    HomeId = target.Value.Id,
                    StayStartDay = day,
                    StayDays = 1,
                    ArriveAt = At(day, arriveHour),
                    LeaveAt = At(day, leaveHour),
                    Budget = Mogul.Simulation.Economy.ResortValue.VisitorBudget.Standard,
                });
                for (var m = 0; m < size; m++)
                {
                    Registry.AddMember(group, NewMember(ref _generatorRandom));
                }

                InitIdentity(group);

                first ??= group;
                remaining -= size;
            }

            return first;
        }

        /// <summary>Stay guests already here draw today's start time (lift opening to 11:00).</summary>
        private void PlanMornings(long day)
        {
            foreach (var group in Registry.Groups)
            {
                if (group.Kind != VisitorKind.StayGuest || !group.HasArrived || group.MorningPlannedDay == day || group.DepartureDay <= day)
                {
                    continue;
                }

                group.MorningPlannedDay = day;
                group.GoOutAt = At(day, _generatorRandom.NextFloat(Tuning.LiftOpenHour, Tuning.GoOutLatestHour));
            }
        }

        /// <summary>
        /// Development spawn (task 5.3): adds a group now, bypassing demand and prices, and returns it. It arrives at
        /// <paramref name="now"/> and pays as usual.
        /// </summary>
        public VisitorGroup Spawn(IVisitorWorld world, VisitorKind kind, in VisitorHome home, int size, int nights, long now)
        {
            var day = DayOf(now);
            var group = Registry.AddGroup(new VisitorGroup
            {
                Kind = kind,
                HomeKind = home.Kind,
                HomeId = home.Id,
                StayStartDay = day,
                StayDays = kind == VisitorKind.DayVisitor ? 1 : math.max(1, nights),
                ArriveAt = now,
                LeaveAt = kind == VisitorKind.DayVisitor ? At(day, Tuning.DayLeaveFromHour) : double.NaN,
                NightlyPriceTaler = kind == VisitorKind.StayGuest ? Prices.PriceOf(home.Structure, home.NightlyValue) : 0,
                Tolerance = 1f,
            });
            for (var m = 0; m < math.max(1, size); m++)
            {
                Registry.AddMember(group, NewMember(ref _generatorRandom));
            }

            group.Budget = kind == VisitorKind.StayGuest
                ? BudgetFor(home.Budgets, group.Id)
                : Mogul.Simulation.Economy.ResortValue.VisitorBudget.Standard;
            InitIdentity(group);

            _world = world; // going out on arrival sees the world's rentals, sales points and amenities
            SyncNetwork(world, now);
            UpdateGroups(world, now);
            return group;
        }
    }
}

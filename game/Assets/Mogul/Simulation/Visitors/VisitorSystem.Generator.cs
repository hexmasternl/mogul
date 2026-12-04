using Mogul.Simulation.Time;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>The daily generator (design §3, visitor-arrivals spec), run at 06:00 on the generator stream.</summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>The demand factor of a day: the season phase (0 outside the season).</summary>
        public float PhaseOn(long day) => SeasonDemand.On(GameCalendar.LocalDateTimeAt(At(day, 12.0)).Date, Tuning);

        private void Generate(IVisitorWorld world, long time)
        {
            var day = DayOf(time);
            var date = GameCalendar.LocalDateTimeAt(time).Date;
            PlanMornings(day);

            var phase = SeasonDemand.On(date, Tuning);
            if (phase <= 0f)
            {
                return;
            }

            var reputation = world.Reputation;
            var repFactor = world.ReputationFactor(reputation);
            var averageFactor = world.ReputationFactor(PriceRules.AverageReputation);
            var saturday = date.DayOfWeek == System.DayOfWeek.Saturday ? Tuning.SaturdayStayFactor : 1f;

            // Stay guests, accommodation by accommodation in the world's (id) order.
            foreach (var home in world.Accommodations)
            {
                var free = FreeBeds(home, day, 1);
                if (free <= 0)
                {
                    continue;
                }

                var candidates = (int)math.floor(free * Tuning.ArrivalShare * phase * repFactor * saturday + _generatorRandom.NextFloat());
                for (var c = 0; c < candidates; c++)
                {
                    var size = GroupSize(ref _generatorRandom);
                    var nights = StayLength(reputation, ref _generatorRandom);
                    var tolerance = _generatorRandom.NextFloat(Tuning.ToleranceMin, Tuning.ToleranceMax);
                    var arriveHour = _generatorRandom.NextFloat(Tuning.StayArrivalFromHour, Tuning.StayArrivalToHour);
                    size = math.min(size, FreeBeds(home, day, nights));
                    if (size <= 0)
                    {
                        continue;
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

                        continue;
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
                }
            }

            // Day visitors: only with a ski loop and room on a parking lot.
            if (world.ParkingLots.Count == 0 || world.Network == null || !world.Network.HasSkiLoop)
            {
                return;
            }

            var capacity = 0;
            foreach (var lot in world.ParkingLots)
            {
                capacity += math.max(0, lot.Capacity - DayVisitorsAt(lot.Id, day));
            }

            var wanted = (int)math.round(Tuning.Catchment * phase * Tuning.WeekdayFactor(date.DayOfWeek) * repFactor);
            var remaining = math.min(capacity, wanted);
            while (remaining > 0)
            {
                var size = math.min(GroupSize(ref _generatorRandom), remaining);
                var arriveHour = _generatorRandom.NextFloat(Tuning.DayArrivalFromHour, Tuning.DayArrivalToHour);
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
                });
                for (var m = 0; m < size; m++)
                {
                    Registry.AddMember(group, NewMember(ref _generatorRandom));
                }

                remaining -= size;
            }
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

            SyncNetwork(world, now);
            UpdateGroups(world, now);
            return group;
        }
    }
}

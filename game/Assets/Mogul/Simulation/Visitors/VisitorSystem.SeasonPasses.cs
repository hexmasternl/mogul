using System;
using Mogul.Simulation.Economy;

namespace Mogul.Simulation.Visitors
{
    /// <summary>The season pass sale to local skiers, once per season (game-play-lift-pass-types-periods design §4).</summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>This season's sale: season, day, number sold and price.</summary>
        public SeasonPasses SeasonPassState { get; private set; } = new SeasonPasses();

        /// <summary>The sale's numbers (base buyers, price ratios, holder visit rates); the balance file unless a test sets others.</summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game (balance.json), set from the session's balance; not player state.")]
        public SeasonPassBalance SeasonPassTuning { get; set; } = BalanceCatalogue.Shipped.SeasonPasses;

        /// <summary>Raised after the season pass sale (passes sold, Taler).</summary>
        public event Action<int, long> SeasonPassesSold;

        /// <summary>The season-pass holders of the season <paramref name="date"/> belongs to.</summary>
        public int SeasonPassHoldersOn(DateTime date) => SeasonPassState.HoldersIn(SeasonDemand.SeasonYearOf(date));

        /// <summary>Whether day visitors can come: a parking lot and a ski loop.</summary>
        private static bool DayVisitorsCanCome(IVisitorWorld world) =>
            world.ParkingLots.Count > 0 && world.Network != null && world.Network.HasSkiLoop;

        /// <summary>
        /// Runs this season's sale on the first arrivals run of an open season day, until 31 December, on which day
        /// visitors can come: base × reputation factor × price acceptance passes at the season price, booked as lift-pass
        /// income without a structure. Runs at most once per season.
        /// </summary>
        private void TrySellSeasonPasses(IVisitorWorld world, long day, DateTime date)
        {
            if (!(world is ISeasonPassWorld seasonWorld) || !seasonWorld.SellsSeasonPasses)
            {
                return;
            }

            if (date.Month != 11 && date.Month != 12)
            {
                return; // from 1 January it is too late for this season
            }

            var season = SeasonDemand.SeasonYearOf(date);
            if (SeasonPassState.SoldIn(season) || !DayVisitorsCanCome(world))
            {
                return;
            }

            var price = seasonWorld.SeasonPassPrice;
            var repFactor = world.ReputationFactor(world.Reputation); // the new-resort boost does not apply
            var sold = SeasonPassTuning.Buyers(repFactor, price, seasonWorld.StandardDayPassPrice);
            SeasonPassState = new SeasonPasses { SeasonYear = season, SaleDay = day, Sold = sold, PriceTaler = price };
            var total = (long)sold * price;
            Income.StartDay(day);
            if (total > 0)
            {
                world.Receive(total, Economy.Finance.FinanceCategory.LiftPasses);
                Income.LiftPass(total);
            }

            PassCounts.StartDay(day, season);
            PassCounts.Add(PassPrices.SeasonId, sold);
            SeasonPassesSold?.Invoke(sold, total);
        }

        /// <summary>How many holders come on <paramref name="date"/>: holders × the day's visit rate, rounded half up; none on the sale day.</summary>
        public int SeasonHoldersComingOn(long day, DateTime date)
        {
            var holders = SeasonPassHoldersOn(date);
            if (holders <= 0 || day <= SeasonPassState.SaleDay)
            {
                return 0;
            }

            return (int)Math.Floor(holders * (double)SeasonPassTuning.VisitRate(date.DayOfWeek) + 0.5 + 1e-6);
        }

        private const uint HolderSalt = 0x686f6c64; // "hold"

        /// <summary>
        /// Places today's season-pass holders as day-visitor groups at the parking lots before the paying day visitors
        /// (design §4), arriving from <paramref name="arriveFrom"/> to 10:00. They hold a pass until 30 April of the
        /// season, so they never join a pass line. They draw on their own seeded stream (day and salt), so the paying
        /// visitors a seed generates stay as they were and nothing new is saved. Returns the first group, or null.
        /// </summary>
        private VisitorGroup SeasonHolders(IVisitorWorld world, long day, DateTime date, float arriveFrom)
        {
            var remaining = SeasonHoldersComingOn(day, date);
            if (remaining <= 0)
            {
                return null;
            }

            var seed = Unity.Mathematics.math.hash(new Unity.Mathematics.uint2((uint)day, HolderSalt));
            var random = new Unity.Mathematics.Random(seed == 0 ? 1u : seed);
            var season = SeasonDemand.SeasonYearOf(date);
            var passUntil = day + (new DateTime(season + 1, 4, 30) - date.Date).Days;
            VisitorGroup first = null;
            while (remaining > 0)
            {
                var size = Math.Min(GroupSize(ref random), remaining);
                var arriveHour = random.NextFloat(arriveFrom, Tuning.DayArrivalToHour);
                var leaveHour = random.NextFloat(Tuning.DayLeaveFromHour, Tuning.DayLeaveToHour);
                VisitorHome? target = null;
                foreach (var lot in world.ParkingLots)
                {
                    var room = lot.Capacity - DayVisitorsAt(lot.Id, day);
                    if (room > 0)
                    {
                        target = lot;
                        size = Math.Min(size, room);
                        break;
                    }
                }

                if (target == null)
                {
                    break; // the lots are full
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
                    Budget = Economy.ResortValue.VisitorBudget.Standard,
                });
                for (var m = 0; m < size; m++)
                {
                    var member = NewMember(ref random);
                    member.IsSeasonHolder = true;
                    member.PassUntilDay = passUntil;
                    Registry.AddMember(group, member);
                }

                InitIdentity(group);
                first ??= group;
                remaining -= size;
            }

            return first;
        }

        private void ResetSeasonPasses() => SeasonPassState = new SeasonPasses();
    }
}

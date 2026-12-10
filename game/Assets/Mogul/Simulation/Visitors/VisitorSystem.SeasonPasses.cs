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

        private void ResetSeasonPasses() => SeasonPassState = new SeasonPasses();
    }
}

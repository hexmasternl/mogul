namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// Prices of roads, parking lots, bus stops and buses (game-play-parking-roads-shuttle design D3; balance file section
    /// <c>infrastructure</c>). Parking lots are priced per space, roads per metre; running costs are per game hour and
    /// are the snow clearing of the road, lot or stop.
    /// </summary>
    public sealed class InfrastructurePrices
    {
        public InfrastructurePrices(long roadPerMetreTaler, double roadRunningPerMetrePerHourTaler, long parkingPerSpaceTaler,
            double parkingRunningPerSpacePerHourTaler, long busStopTaler, double busStopRunningPerHourTaler, long busTaler,
            double busRunningPerHourTaler)
        {
            RoadPerMetreTaler = roadPerMetreTaler;
            RoadRunningPerMetrePerHourTaler = roadRunningPerMetrePerHourTaler;
            ParkingPerSpaceTaler = parkingPerSpaceTaler;
            ParkingRunningPerSpacePerHourTaler = parkingRunningPerSpacePerHourTaler;
            BusStopTaler = busStopTaler;
            BusStopRunningPerHourTaler = busStopRunningPerHourTaler;
            BusTaler = busTaler;
            BusRunningPerHourTaler = busRunningPerHourTaler;
        }

        /// <summary>The values a balance file without an <c>infrastructure</c> section gets (the shipped values).</summary>
        public static readonly InfrastructurePrices Default = new InfrastructurePrices(150, 0.02, 670, 0.135, 15000, 2.0, 120000, 30.0);

        public long RoadPerMetreTaler { get; }

        public double RoadRunningPerMetrePerHourTaler { get; }

        public long ParkingPerSpaceTaler { get; }

        public double ParkingRunningPerSpacePerHourTaler { get; }

        public long BusStopTaler { get; }

        public double BusStopRunningPerHourTaler { get; }

        public long BusTaler { get; }

        public double BusRunningPerHourTaler { get; }
    }
}

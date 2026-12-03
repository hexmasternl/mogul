namespace Mogul.Simulation.Views
{
    /// <summary>
    /// A read-only snapshot of the figures the HUD shows (game-player-hud design §3). The simulation fills it; the
    /// HUD polls <see cref="IResortStatusSource.Current"/> a few times a second, so reading it must not allocate.
    /// </summary>
    public readonly struct ResortStatus
    {
        public ResortStatus(long balanceTaler, float villageTemperatureC, float snowDepthTopCm, float snowDepthValleyCm,
            int visitorsInResort, int visitorsOnSlopes)
        {
            BalanceTaler = balanceTaler;
            VillageTemperatureC = villageTemperatureC;
            SnowDepthTopCm = snowDepthTopCm;
            SnowDepthValleyCm = snowDepthValleyCm;
            VisitorsInResort = visitorsInResort;
            VisitorsOnSlopes = visitorsOnSlopes;
        }

        /// <summary>The player's current balance in whole Taler; negative when overdrawn.</summary>
        public long BalanceTaler { get; }

        /// <summary>The air temperature at the map's village reference point, in °C.</summary>
        public float VillageTemperatureC { get; }

        /// <summary>
        /// The snow depth at the highest point of the ski area, in cm. Until lifts exist this is the map's top
        /// reference point.
        /// </summary>
        public float SnowDepthTopCm { get; }

        /// <summary>The snow depth at the village reference point, in cm.</summary>
        public float SnowDepthValleyCm { get; }

        /// <summary>Every visitor present in the resort, including those in their accommodation.</summary>
        public int VisitorsInResort { get; }

        /// <summary>
        /// Visitors whose activity (docs/visitors.md §2) is queueing for a lift, riding a lift or skiing. Always at
        /// most <see cref="VisitorsInResort"/>.
        /// </summary>
        public int VisitorsOnSlopes { get; }

        public ResortStatus WithBalance(long balanceTaler) =>
            new ResortStatus(balanceTaler, VillageTemperatureC, SnowDepthTopCm, SnowDepthValleyCm, VisitorsInResort, VisitorsOnSlopes);
    }
}

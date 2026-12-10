using System.Collections.Generic;
using Mogul.Simulation.Buildings;

namespace Mogul.Simulation.Session
{
    /// <summary>What ties roads, lots and the shuttle together (game-play-parking-roads-shuttle).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The footprints of every bus stop.</summary>
        public List<BuildingFootprint> StopFootprints() => new List<BuildingFootprint>();

        /// <summary>The hourly running cost of roads, bus stops and buses.</summary>
        public double InfrastructureRunningCostPerHourTaler(Mogul.Simulation.Economy.PriceList prices) => RoadRunningCostPerHourTaler(prices);

        /// <summary>Called whenever a road was added or the roads were reset.</summary>
        private void OnInfrastructureChanged()
        {
        }
    }
}

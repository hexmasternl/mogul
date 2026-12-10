using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>What ties roads, lots and the shuttle together (game-play-parking-roads-shuttle).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The footprints of every bus stop.</summary>
        public List<BuildingFootprint> StopFootprints() => System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(Shuttle.Stops, s => s.Footprint));

        /// <summary>The hourly running cost of roads, bus stops and buses.</summary>
        public double InfrastructureRunningCostPerHourTaler(Mogul.Simulation.Economy.PriceList prices) => RoadRunningCostPerHourTaler(prices) + Shuttle.RunningCostPerHourTaler(prices);

        /// <summary>Whether a lot's entrance is within 5 m of a road reachable from the map edge (design D4).</summary>
        public bool IsLotConnected(BuiltParkingLot lot) => lot != null && ParkingLots.IsConnected(lot.Id);

        /// <summary>Recomputes which lots are connected to the road network.</summary>
        public void UpdateLotConnections() =>
            ParkingLots.UpdateConnections(lot => Roads.IsReachable(lot.Entrance, InfrastructureTuning.LotConnectM));

        /// <summary>
        /// Lays a free straight road from a lot's entrance to the nearest reachable road point when it meets the road
        /// rules (design, migration plan); true when the lot is connected afterwards.
        /// </summary>
        public bool TryConnectLotForFree(BuiltParkingLot lot)
        {
            if (lot == null || IsLotConnected(lot))
            {
                return lot != null;
            }

            if (!Roads.Nearest(lot.RoadEnd, out var point, out _, out _, true))
            {
                return false;
            }

            var points = new[] { point, lot.RoadEnd };
            if (!CheckRoad(points).IsValid)
            {
                return false;
            }

            AddRoad(points);
            return IsLotConnected(lot);
        }

        /// <summary>The cars of day visitor groups (task 3.1).</summary>
        public CarSystem Cars { get; } = new CarSystem();

        /// <summary>Moves cars (and buses) from <paramref name="before"/> to <paramref name="now"/> game seconds.</summary>
        public void StepInfrastructure(long before, long now)
        {
            Cars.Step(Roads, ParkingLots, Visitors.Registry, before, now);
            Shuttle.Step(before, now, ShuttleRiders);
        }

        /// <summary>Called whenever a road was added or the roads were reset.</summary>
        private void OnInfrastructureChanged() => UpdateLotConnections();
    }
}

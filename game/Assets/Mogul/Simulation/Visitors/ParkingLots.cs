using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The parking lot (parking-lots spec, design §7): 40 × 25 m, valley only, at most 5° steep, 60 cars and 150 day
    /// visitors a day. It is placed through <see cref="ServiceBuildingPlacement"/> with its own steepness limit and no
    /// relief limit (the lot follows the ground).
    /// </summary>
    public static class ParkingLotDesign
    {
        public const string Id = "parking-lot";
        public const string Name = "Parking lot";
        public const float VisitorsPerCar = 2.5f;
        public const float MaxSteepnessDegrees = 5f;

        /// <summary>The size a lot starts at (game-play-parking-roads-shuttle design D3).</summary>
        public static readonly float2 FootprintM = new float2(40f, 25f);

        /// <summary>Spaces of a default lot.</summary>
        public static int Cars => SpacesOf(FootprintM);

        /// <summary>Day visitors a default lot takes per day.</summary>
        public static int VisitorCapacity => CapacityOf(Cars);

        /// <summary>Car spaces of a lot of <paramref name="sizeM"/>: 0.06 per m², rounded down.</summary>
        public static int SpacesOf(float2 sizeM) =>
            (int)math.floor(sizeM.x * sizeM.y * Mogul.Simulation.Infrastructure.InfrastructureTuning.SpacesPerSquareMetre + 1e-3f);

        /// <summary>Day visitors a day for <paramref name="spaces"/> spaces: 2.5 each, rounded down.</summary>
        public static int CapacityOf(int spaces) => (int)math.floor(spaces * VisitorsPerCar + 1e-3f);

        /// <summary>A size snapped to 5 m steps and clamped to 20–100 m a side.</summary>
        public static float2 ClampSize(float2 sizeM)
        {
            float Side(float v) => math.clamp(math.round(v / Mogul.Simulation.Infrastructure.InfrastructureTuning.LotSideStepM)
                                              * Mogul.Simulation.Infrastructure.InfrastructureTuning.LotSideStepM,
                Mogul.Simulation.Infrastructure.InfrastructureTuning.LotMinSideM, Mogul.Simulation.Infrastructure.InfrastructureTuning.LotMaxSideM);
            return new float2(Side(sizeM.x), Side(sizeM.y));
        }

        /// <summary>The design as a service-building design, for the shared placement check and preview.</summary>
        public static readonly ServiceBuildingDesign Design = DesignOf(FootprintM);

        /// <summary>The design at another size.</summary>
        public static ServiceBuildingDesign DesignOf(float2 sizeM) =>
            new ServiceBuildingDesign(Id, ServiceBuildingKind.ParkingLot, Name, sizeM, true, null);
    }

    /// <summary>A built parking lot.</summary>
    public sealed class BuiltParkingLot
    {
        public BuiltParkingLot(int id, float2 centre, float yawDegrees, float2? sizeM = null)
        {
            Id = id;
            Centre = centre;
            YawDegrees = yawDegrees;
            SizeM = sizeM ?? ParkingLotDesign.FootprintM;
        }

        public int Id { get; }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public float2 SizeM { get; }

        public int Spaces => ParkingLotDesign.SpacesOf(SizeM);

        public int Capacity => ParkingLotDesign.CapacityOf(Spaces);

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, SizeM);

        /// <summary>Where visitors appear and leave: the middle of the front edge (+Z in the lot's frame).</summary>
        public float2 Entrance => ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, new float2(0f, SizeM.y * 0.5f));

        /// <summary>Where a road meets the lot: 3 m out from the entrance.</summary>
        public float2 RoadEnd => ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, new float2(0f, SizeM.y * 0.5f + 3f));

        /// <summary>
        /// The centre of bay <paramref name="index"/>: bays fill in rows of 2.5 m wide spaces from the entrance side
        /// (design D5), so bay 0 is nearest the entrance.
        /// </summary>
        public float2 BayPosition(int index)
        {
            var perRow = math.max(1, (int)math.floor(SizeM.x / 2.5f));
            var rows = math.max(1, (Spaces + perRow - 1) / perRow);
            var row = index / perRow;
            var col = index % perRow;
            var x = -SizeM.x * 0.5f + (col + 0.5f) * SizeM.x / perRow;
            var y = SizeM.y * 0.5f - (row + 0.5f) * SizeM.y / rows;
            return ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, new float2(x, y));
        }
    }

    /// <summary>The parking lots of a game, in build order; a running-cost source at the price per space and hour.</summary>
    public sealed class ParkingLotRegistry : IRunningCostSource
    {
        private readonly List<BuiltParkingLot> _all = new List<BuiltParkingLot>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();
        private readonly HashSet<int> _connected = new HashSet<int>();
        private int _nextId = 1;

        /// <summary>Whether the lot's entrance is by a road reachable from the map edge (design D4; derived, not saved).</summary>
        public bool IsConnected(int lotId) => _connected.Contains(lotId);

        /// <summary>Recomputes every lot's road connection.</summary>
        public void UpdateConnections(System.Func<BuiltParkingLot, bool> connected)
        {
            _connected.Clear();
            foreach (var lot in _all)
            {
                if (connected(lot))
                {
                    _connected.Add(lot.Id);
                }
            }
        }

        /// <summary>Visitors the connected lots take per day (the day visitor cap).</summary>
        public int ConnectedCapacity
        {
            get
            {
                var sum = 0;
                foreach (var lot in _all)
                {
                    sum += _connected.Contains(lot.Id) ? lot.Capacity : 0;
                }

                return sum;
            }
        }

        public int TotalSpaces
        {
            get
            {
                var sum = 0;
                foreach (var lot in _all)
                {
                    sum += lot.Spaces;
                }

                return sum;
            }
        }

        internal int NextId
        {
            get => _nextId;
            set => _nextId = value;
        }

        public IReadOnlyList<BuiltParkingLot> All => _all;

        public IReadOnlyList<BuildingFootprint> Footprints => _footprints;

        public int Count => _all.Count;

        /// <summary>Visitors all lots take per day.</summary>
        public int TotalCapacity
        {
            get
            {
                var sum = 0;
                foreach (var lot in _all)
                {
                    sum += lot.Capacity;
                }

                return sum;
            }
        }

        public BuiltParkingLot Find(int id) => _all.Find(l => l.Id == id);

        internal BuiltParkingLot Add(float2 centre, float yawDegrees, float2? sizeM = null) => Restore(_nextId++, centre, yawDegrees, sizeM);

        internal BuiltParkingLot Restore(int id, float2 centre, float yawDegrees, float2? sizeM = null)
        {
            var lot = new BuiltParkingLot(id, centre, yawDegrees, sizeM);
            _all.Add(lot);
            _footprints.Add(lot.Footprint);
            _nextId = math.max(_nextId, id + 1);
            return lot;
        }

        internal void Clear()
        {
            _all.Clear();
            _footprints.Clear();
            _connected.Clear();
            _nextId = 1;
        }

        /// <summary>The snow clearing of every lot: its spaces at the running price per space and hour.</summary>
        public double RunningCostPerHourTaler(PriceList prices) => TotalSpaces * prices.Infrastructure.ParkingRunningPerSpacePerHourTaler;
    }

    public readonly struct BuildParkingLotResult
    {
        public BuildParkingLotResult(BuiltParkingLot lot, ServiceBuildingPlacementResult placement, Quote quote, Affordability affordability)
        {
            Lot = lot;
            Placement = placement;
            Quote = quote;
            Affordability = affordability;
        }

        public BuiltParkingLot Lot { get; }

        public ServiceBuildingPlacementResult Placement { get; }

        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Lot != null;
    }

    /// <summary>Builds a parking lot: checks the spot again, charges the build price (and clearing) and adds it.</summary>
    public sealed class BuildParkingLotCommand
    {
        public BuildParkingLotCommand(float2 centre, float yawDegrees, Quote shown = null, float2? sizeM = null)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            Shown = shown;
            SizeM = ParkingLotDesign.ClampSize(sizeM ?? ParkingLotDesign.FootprintM);
        }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public float2 SizeM { get; }

        public Quote Shown { get; }

        public BuildParkingLotResult Execute(GameSession session)
        {
            var placement = session.CheckParkingLot(Centre, YawDegrees, SizeM);
            if (!placement.IsValid)
            {
                return new BuildParkingLotResult(null, placement, null, default);
            }

            var quote = session.QuoteParkingLot(placement, SizeM);
            var paid = session.ChargeParkingLot(quote, Shown);
            return paid.IsOk
                ? new BuildParkingLotResult(session.AddParkingLot(Centre, YawDegrees, placement, SizeM), placement, quote, paid)
                : new BuildParkingLotResult(null, placement, quote, paid);
        }
    }
}

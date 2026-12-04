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
        public const int Cars = 60;
        public const float VisitorsPerCar = 2.5f;
        public const float MaxSteepnessDegrees = 5f;

        public static readonly float2 FootprintM = new float2(40f, 25f);

        /// <summary>Day visitors a lot takes per day.</summary>
        public static int VisitorCapacity => (int)(Cars * VisitorsPerCar);

        /// <summary>The design as a service-building design, for the shared placement check and preview.</summary>
        public static readonly ServiceBuildingDesign Design =
            new ServiceBuildingDesign(Id, ServiceBuildingKind.ParkingLot, Name, FootprintM, true, null);
    }

    /// <summary>A built parking lot.</summary>
    public sealed class BuiltParkingLot
    {
        public BuiltParkingLot(int id, float2 centre, float yawDegrees)
        {
            Id = id;
            Centre = centre;
            YawDegrees = yawDegrees;
        }

        public int Id { get; }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public int Capacity => ParkingLotDesign.VisitorCapacity;

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, ParkingLotDesign.FootprintM);

        /// <summary>Where visitors appear and leave: the middle of the front edge (+Z in the lot's frame).</summary>
        public float2 Entrance => ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, new float2(0f, ParkingLotDesign.FootprintM.y * 0.5f));
    }

    /// <summary>The parking lots of a game, in build order; a running-cost source at the price list's hourly cost.</summary>
    public sealed class ParkingLotRegistry : IRunningCostSource
    {
        private readonly List<BuiltParkingLot> _all = new List<BuiltParkingLot>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();
        private int _nextId = 1;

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

        internal BuiltParkingLot Add(float2 centre, float yawDegrees) => Restore(_nextId++, centre, yawDegrees);

        internal BuiltParkingLot Restore(int id, float2 centre, float yawDegrees)
        {
            var lot = new BuiltParkingLot(id, centre, yawDegrees);
            _all.Add(lot);
            _footprints.Add(lot.Footprint);
            _nextId = math.max(_nextId, id + 1);
            return lot;
        }

        internal void Clear()
        {
            _all.Clear();
            _footprints.Clear();
            _nextId = 1;
        }

        public double RunningCostPerHourTaler(PriceList prices) =>
            prices.TryGetBuilding(ParkingLotDesign.Id, out var p) ? (double)p.RunningPerHourTaler * _all.Count : 0.0;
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
        public BuildParkingLotCommand(float2 centre, float yawDegrees, Quote shown = null)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            Shown = shown;
        }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public Quote Shown { get; }

        public BuildParkingLotResult Execute(GameSession session)
        {
            var placement = session.CheckParkingLot(Centre, YawDegrees);
            if (!placement.IsValid)
            {
                return new BuildParkingLotResult(null, placement, null, default);
            }

            var quote = session.QuoteParkingLot(placement);
            var paid = session.ChargeParkingLot(quote, Shown);
            return paid.IsOk
                ? new BuildParkingLotResult(session.AddParkingLot(Centre, YawDegrees, placement), placement, quote, paid)
                : new BuildParkingLotResult(null, placement, quote, paid);
        }
    }
}

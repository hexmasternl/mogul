using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// A parking lot type (game-play-parking-lot-upgrade design D1): its id, name, side range and default size. Both types
    /// share spaces per m², visitors per space, placement, view and simulation; they differ in range and price.
    /// </summary>
    public sealed class ParkingLotType
    {
        public ParkingLotType(string id, string name, float minSideM, float maxSideM, float2 defaultSizeM)
        {
            Id = id;
            Name = name;
            MinSideM = minSideM;
            MaxSideM = maxSideM;
            DefaultSizeM = defaultSizeM;
        }

        public string Id { get; }

        public string Name { get; }

        public float MinSideM { get; }

        public float MaxSideM { get; }

        /// <summary>The size a new lot of this type starts at.</summary>
        public float2 DefaultSizeM { get; }

        /// <summary>Spaces of a lot of this type at its default size.</summary>
        public int DefaultSpaces => ParkingLotDesign.SpacesOf(DefaultSizeM);

        /// <summary>Day visitors a day of a default lot of this type.</summary>
        public int DefaultCapacity => ParkingLotDesign.CapacityOf(DefaultSpaces);

        /// <summary>A size snapped to 5 m steps and clamped to this type's side range.</summary>
        public float2 ClampSize(float2 sizeM)
        {
            float Side(float v) => math.clamp(math.round(v / Mogul.Simulation.Infrastructure.InfrastructureTuning.LotSideStepM)
                                              * Mogul.Simulation.Infrastructure.InfrastructureTuning.LotSideStepM, MinSideM, MaxSideM);
            return new float2(Side(sizeM.x), Side(sizeM.y));
        }

        /// <summary>The type at its default size as a service-building design, for the shared placement check and preview.</summary>
        public ServiceBuildingDesign Design => DesignOf(DefaultSizeM);

        /// <summary>The type at another size.</summary>
        public ServiceBuildingDesign DesignOf(float2 sizeM) => new ServiceBuildingDesign(Id, ServiceBuildingKind.ParkingLot, Name, sizeM, true, null);
    }

    /// <summary>The two parking lot types (game-play-parking-lot-upgrade design D1).</summary>
    public static class ParkingLotTypes
    {
        /// <summary>Parking lot: 20–60 m a side, 40 × 25 m (60 spaces) by default.</summary>
        public static readonly ParkingLotType Small = new ParkingLotType("parking-lot", "Parking lot", 20f, 60f, new float2(40f, 25f));

        /// <summary>Large parking lot: 50–150 m a side, 80 × 50 m (240 spaces) by default.</summary>
        public static readonly ParkingLotType Large = new ParkingLotType("parking-lot-large", "Large parking lot", 50f, 150f, new float2(80f, 50f));

        public static readonly IReadOnlyList<ParkingLotType> All = new[] { Small, Large };

        /// <summary>The type with <paramref name="id"/>, or null.</summary>
        public static ParkingLotType Find(string id)
        {
            foreach (var t in All)
            {
                if (t.Id == id)
                {
                    return t;
                }
            }

            return null;
        }

        /// <summary>Whether <paramref name="id"/> is a parking lot type.</summary>
        public static bool IsLot(string id) => Find(id) != null;

        /// <summary>The type of <paramref name="id"/>, the Parking lot for null or unknown ids.</summary>
        public static ParkingLotType OrSmall(string id) => Find(id) ?? Small;

        /// <summary>The type a lot from a save before lot types gets (design D9): Large when a side is over 60 m.</summary>
        public static ParkingLotType ForOlderLot(float2 sizeM) => math.max(sizeM.x, sizeM.y) > Small.MaxSideM + 1e-3f ? Large : Small;
    }

    /// <summary>
    /// The parking lot rules both types share (parking-lots spec, design §7): valley only, at most 5° steep, 0.06 spaces
    /// per m² and 2.5 day visitors a day per space. Lots are placed through <see cref="ServiceBuildingPlacement"/> with
    /// their own steepness limit and no relief limit. <see cref="Id"/>, <see cref="Name"/> and <see cref="FootprintM"/>
    /// are those of the (small) Parking lot.
    /// </summary>
    public static class ParkingLotDesign
    {
        public const string Id = "parking-lot";
        public const string Name = "Parking lot";
        public const float VisitorsPerCar = 2.5f;
        public const float MaxSteepnessDegrees = 5f;

        /// <summary>The size a Parking lot starts at.</summary>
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

        /// <summary>A size snapped to 5 m steps and clamped to the range of <paramref name="typeId"/> (the Parking lot by default).</summary>
        public static float2 ClampSize(float2 sizeM, string typeId = null) => ParkingLotTypes.OrSmall(typeId).ClampSize(sizeM);

        /// <summary>The Parking lot as a service-building design.</summary>
        public static ServiceBuildingDesign Design => ParkingLotTypes.Small.Design;

        /// <summary>A lot of <paramref name="typeId"/> (the Parking lot by default) at another size.</summary>
        public static ServiceBuildingDesign DesignOf(float2 sizeM, string typeId = null) => ParkingLotTypes.OrSmall(typeId).DesignOf(sizeM);

        /// <summary>The end of the entry road of a lot at <paramref name="centre"/> (game-play-parking-lot-upgrade D2).</summary>
        public static float2 EntryRoadEndOf(float2 centre, float yawDegrees, float2 sizeM) =>
            ServiceBuildingPlacement.ToWorld(centre, yawDegrees, new float2(0f, sizeM.y * 0.5f + Mogul.Simulation.Infrastructure.InfrastructureTuning.LotEntryRoadM));

        /// <summary>The bay layout of a lot of <paramref name="sizeM"/> (game-play-parked-car-bays D1).</summary>
        public static BayLayout LayoutOf(float2 sizeM) => new BayLayout(sizeM);

        /// <summary>
        /// The one bay layout the drawn bays and the car bays share (game-play-parked-car-bays D1), in the lot's own frame
        /// (+Z is the front edge with the entrance): rows of <see cref="PerRow"/> bays across local X, <see cref="Rows"/>
        /// rows spread evenly over local Z, bay 0 at the front left. Each bay is a cell of <see cref="CellX"/> by
        /// <see cref="CellZ"/>; its marked part is <see cref="BayDepth"/> deep, centred in the cell.
        /// </summary>
        public readonly struct BayLayout
        {
            /// <summary>The width of a space a row is divided by (m).</summary>
            public const float SpaceWidthM = 2.5f;

            /// <summary>The deepest a marked bay gets (m).</summary>
            public const float MaxBayDepthM = 5f;

            public BayLayout(float2 sizeM)
            {
                SizeM = sizeM;
                Spaces = SpacesOf(sizeM);
                PerRow = math.max(1, (int)math.floor(sizeM.x / SpaceWidthM));
                Rows = math.max(1, (Spaces + PerRow - 1) / PerRow);
                CellX = sizeM.x / PerRow;
                CellZ = sizeM.y / Rows;
                BayDepth = math.min(MaxBayDepthM, CellZ * 0.8f);
            }

            public float2 SizeM { get; }

            /// <summary>The number of bays (the lot's spaces).</summary>
            public int Spaces { get; }

            public int PerRow { get; }

            public int Rows { get; }

            /// <summary>The width of a bay's cell across the row (m).</summary>
            public float CellX { get; }

            /// <summary>The depth of a row's cell (m).</summary>
            public float CellZ { get; }

            /// <summary>The depth of the marked bay (and its side lines), at most 5 m and 80 % of the cell.</summary>
            public float BayDepth { get; }

            public int RowOf(int index) => index / PerRow;

            public int ColumnOf(int index) => index % PerRow;

            /// <summary>The local Z of the front boundary of <paramref name="row"/>'s cells (row 0: the lot's front edge).</summary>
            public float RowFrontZ(int row) => SizeM.y * 0.5f - row * CellZ;

            /// <summary>The local X of the centre of column <paramref name="column"/>.</summary>
            public float ColumnX(int column) => -SizeM.x * 0.5f + (column + 0.5f) * CellX;

            /// <summary>The centre of bay <paramref name="index"/> in the lot's frame.</summary>
            public float2 BayCentre(int index) => new float2(ColumnX(ColumnOf(index)), RowFrontZ(RowOf(index)) - CellZ * 0.5f);
        }

        /// <summary>The entry road's rectangle of a lot at <paramref name="centre"/>: road wide, 8 m out of the front edge.</summary>
        public static BuildingFootprint EntryRoadFootprintOf(float2 centre, float yawDegrees, float2 sizeM)
        {
            var length = Mogul.Simulation.Infrastructure.InfrastructureTuning.LotEntryRoadM;
            var mid = ServiceBuildingPlacement.ToWorld(centre, yawDegrees, new float2(0f, sizeM.y * 0.5f + length * 0.5f));
            return new BuildingFootprint(mid, yawDegrees, new float2(Mogul.Simulation.Infrastructure.RoadNetwork.Width, length));
        }
    }

    /// <summary>A built parking lot.</summary>
    public sealed class BuiltParkingLot
    {
        public BuiltParkingLot(int id, float2 centre, float yawDegrees, float2? sizeM = null, string typeId = null)
        {
            Id = id;
            Centre = centre;
            YawDegrees = yawDegrees;
            Type = ParkingLotTypes.OrSmall(typeId);
            SizeM = sizeM ?? Type.DefaultSizeM;
        }

        public int Id { get; }

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        public float2 SizeM { get; }

        /// <summary>The lot type (game-play-parking-lot-upgrade design D1).</summary>
        public ParkingLotType Type { get; }

        public string TypeId => Type.Id;

        public int Spaces => ParkingLotDesign.SpacesOf(SizeM);

        public int Capacity => ParkingLotDesign.CapacityOf(Spaces);

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, SizeM);

        /// <summary>Puts the building at a new spot, keeping its id and state (game-play-demolish-move-structures design §8).</summary>
        internal void MoveTo(float2 centre, float yawDegrees, float floorAltitude)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
        }

        /// <summary>The lot as a finance structure (its parking fee income; game-play-parking-lot-upgrade D7).</summary>
        public Mogul.Simulation.Structures.StructureRef Structure => new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ParkingLot, Id);

        /// <summary>Where visitors appear and leave: the middle of the front edge (+Z in the lot's frame).</summary>
        public float2 Entrance => ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, new float2(0f, SizeM.y * 0.5f));

        /// <summary>
        /// The end of the lot's 8 m entry road (game-play-parking-lot-upgrade D2): the point that must lie within
        /// <see cref="Mogul.Simulation.Infrastructure.InfrastructureTuning.LotConnectM"/> of a reachable road, and where
        /// cars leave the road network for the lot.
        /// </summary>
        public float2 EntryRoadEnd => ParkingLotDesign.EntryRoadEndOf(Centre, YawDegrees, SizeM);

        /// <summary>The foot of the ramp: on the entry road, 4 m out from the front edge; the ramp climbs from here to the surface.</summary>
        public float2 RampFoot => ServiceBuildingPlacement.ToWorld(Centre, YawDegrees,
            new float2(0f, SizeM.y * 0.5f + Mogul.Simulation.Infrastructure.InfrastructureTuning.LotRampM));

        /// <summary>The entry road's rectangle (6 m wide, 8 m long).</summary>
        public BuildingFootprint EntryRoadFootprint => ParkingLotDesign.EntryRoadFootprintOf(Centre, YawDegrees, SizeM);

        /// <summary>The lot's bay layout (game-play-parked-car-bays D1), shared with the drawn bays.</summary>
        public ParkingLotDesign.BayLayout Layout => ParkingLotDesign.LayoutOf(SizeM);

        /// <summary>
        /// The centre of bay <paramref name="index"/>: bays fill in rows of 2.5 m wide spaces from the entrance side
        /// (design D5), so bay 0 is nearest the entrance.
        /// </summary>
        public float2 BayPosition(int index) => ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, Layout.BayCentre(index));

        /// <summary>
        /// The way from the entrance to bay <paramref name="bay"/> in straight legs parallel to the lot's edges
        /// (game-play-parked-car-bays D3): the entrance, along the centre line to the row's front line (not for row 0),
        /// along that line to the bay's column, then straight into the bay along −Z. For bay −1 (no bay) just the entrance.
        /// </summary>
        public List<float2> InLotRoute(int bay)
        {
            var route = new List<float2> { Entrance };
            if (bay < 0)
            {
                return route;
            }

            var layout = Layout;
            var front = layout.RowFrontZ(layout.RowOf(bay));
            var centre = layout.BayCentre(bay);
            var last = new float2(0f, SizeM.y * 0.5f);
            foreach (var local in new[] { new float2(0f, front), new float2(centre.x, front), centre })
            {
                if (math.distance(local, last) > 0.05f)
                {
                    route.Add(ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, local));
                    last = local;
                }
            }

            return route;
        }

        /// <summary>
        /// The way a parked car faces (game-play-parked-car-bays D2): nose-in, along the lot's own −Z (towards its back
        /// edge), turned with the lot. The same for every bay.
        /// </summary>
        public float2 BayFacing =>
            math.normalize(ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, new float2(0f, -1f)) - ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, float2.zero));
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

        /// <summary>Removes the entry with id <paramref name="id"/> and its footprint (game-play-demolish-move-structures design §6); its id is not given out again.</summary>
        internal bool Remove(int id)
        {
            var i = _all.FindIndex(x => x.Id == id);
            if (i < 0)
            {
                return false;
            }

            _all.RemoveAt(i);
            _footprints.RemoveAt(i);
            return true;
        }

        /// <summary>Moves entry <paramref name="id"/> to a new spot and updates its footprint, keeping its id and state (design §8).</summary>
        internal bool Relocate(int id, float2 centre, float yawDegrees, float floorAltitude)
        {
            var i = _all.FindIndex(x => x.Id == id);
            if (i < 0)
            {
                return false;
            }

            _all[i].MoveTo(centre, yawDegrees, floorAltitude);
            _footprints[i] = _all[i].Footprint;
            return true;
        }

        public BuiltParkingLot Find(int id) => _all.Find(l => l.Id == id);

        internal BuiltParkingLot Add(float2 centre, float yawDegrees, float2? sizeM = null, string typeId = null) =>
            Restore(_nextId++, centre, yawDegrees, sizeM, typeId);

        internal BuiltParkingLot Restore(int id, float2 centre, float yawDegrees, float2? sizeM = null, string typeId = null)
        {
            var lot = new BuiltParkingLot(id, centre, yawDegrees, sizeM, typeId);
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

        /// <summary>The snow clearing of every lot: its spaces at its type's running price per space and hour.</summary>
        public double RunningCostPerHourTaler(PriceList prices)
        {
            var sum = 0.0;
            foreach (var lot in _all)
            {
                sum += lot.Spaces * prices.Parking.Type(lot.TypeId).RunningPerSpacePerHourTaler;
            }

            return sum;
        }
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
        public BuildParkingLotCommand(float2 centre, float yawDegrees, Quote shown = null, float2? sizeM = null, string typeId = null)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            Shown = shown;
            Type = ParkingLotTypes.OrSmall(typeId);
            SizeM = Type.ClampSize(sizeM ?? Type.DefaultSizeM);
        }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public float2 SizeM { get; }

        /// <summary>The lot type (game-play-parking-lot-upgrade design D1).</summary>
        public ParkingLotType Type { get; }

        public string TypeId => Type.Id;

        public Quote Shown { get; }

        public BuildParkingLotResult Execute(GameSession session)
        {
            var placement = session.CheckParkingLot(Centre, YawDegrees, SizeM, Type.Id);
            if (!placement.IsValid)
            {
                return new BuildParkingLotResult(null, placement, null, default);
            }

            var quote = session.QuoteParkingLot(placement, SizeM, Type.Id);
            var paid = session.ChargeParkingLot(quote, Shown);
            return paid.IsOk
                ? new BuildParkingLotResult(session.AddParkingLot(Centre, YawDegrees, placement, SizeM, Type.Id), placement, quote, paid)
                : new BuildParkingLotResult(null, placement, quote, paid);
        }
    }
}

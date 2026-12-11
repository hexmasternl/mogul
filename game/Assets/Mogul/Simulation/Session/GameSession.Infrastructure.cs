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

        /// <summary>Whether the end of a lot's entry road is within 5 m of a road reachable from the map edge (design D4).</summary>
        public bool IsLotConnected(BuiltParkingLot lot) => lot != null && ParkingLots.IsConnected(lot.Id);

        /// <summary>Recomputes which lots are connected to the road network.</summary>
        public void UpdateLotConnections() =>
            ParkingLots.UpdateConnections(lot => Roads.IsReachable(lot.EntryRoadEnd, InfrastructureTuning.LotConnectM));

        /// <summary>
        /// Lays a free straight road from the end of a lot's entry road to the nearest reachable road point when it meets the road
        /// rules (design, migration plan); true when the lot is connected afterwards.
        /// </summary>
        public bool TryConnectLotForFree(BuiltParkingLot lot)
        {
            if (lot == null || IsLotConnected(lot))
            {
                return lot != null;
            }

            if (!Roads.Nearest(lot.EntryRoadEnd, out var point, out _, out _, true))
            {
                return false;
            }

            var points = new[] { point, lot.EntryRoadEnd };
            if (!CheckRoad(points).IsValid)
            {
                return false;
            }

            AddRoad(points);
            return IsLotConnected(lot);
        }

        /// <summary>The cars of day visitor groups (task 3.1).</summary>
        public CarSystem Cars
        {
            get
            {
                if (_cars == null)
                {
                    _cars = new CarSystem();
                    _cars.DroveThrough += OnDroveThrough;
                    _cars.Parked += OnCarParked;
                    _cars.Fees = ParkingFees;
                    _cars.LiftCount = () => Lifts.Count;
                }

                return _cars;
            }
        }

        [Mogul.Simulation.Saving.NotSaved("Saved by hand in the infrastructure snapshot (cars).")]
        private CarSystem _cars;

        /// <summary>The resort's parking fee and today's fee drive-ons (game-play-parking-lot-upgrade D4).</summary>
        public ParkingFees ParkingFees => _parkingFees ??= new ParkingFees(Balance.Parking);

        [Mogul.Simulation.Saving.NotSaved("Saved by hand in the infrastructure snapshot.")]
        private ParkingFees _parkingFees;

        /// <summary>Sets the parking fee (limited to the balance file's limits) and returns the fee set.</summary>
        public int SetParkingFee(int taler) => ParkingFees.SetFee(taler);

        /// <summary>Cars that drove on at <paramref name="lotId"/> because of the fee today (game day of the calendar).</summary>
        public int FeeDriveOnsToday(int lotId) => ParkingFees.DriveOnsAt(lotId, Mogul.Simulation.Visitors.VisitorSystem.DayOf(Calendar.GameSeconds));

        /// <summary>Cars that drove on because of the fee today, resort-wide.</summary>
        public int ResortFeeDriveOnsToday => ParkingFees.ResortDriveOns(Mogul.Simulation.Visitors.VisitorSystem.DayOf(Calendar.GameSeconds));

        /// <summary>A car reached its bay: it pays the parking fee once, booked as Parking income with the lot (D7).</summary>
        private void OnCarParked(Car car)
        {
            var fee = ParkingFees.FeeTaler;
            var lot = ParkingLots.Find(car.LotId);
            if (fee <= 0 || lot == null)
            {
                return;
            }

            Ledger.Receive(fee, Mogul.Simulation.Economy.Finance.FinanceCategory.Parking, lot.Structure);
        }

        /// <summary>A car found no lot with room: its group is turned away (game-play-main-road-cars D4).</summary>
        private void OnDroveThrough(DriveThrough through)
        {
            var now = Calendar.GameSeconds;
            Visitors.TurnAway(through.Group.Id, now);
            if (through.Reason == DriveThroughReason.Fee)
            {
                OnFeeDriveOn(through.FullLot, now);
                return;
            }

            if (!ParkingWarnings.TryRaise(through.Reason, Mogul.Simulation.Visitors.VisitorSystem.DayOf(now)))
            {
                return;
            }

            if (through.Reason == DriveThroughReason.NoLot)
            {
                Visitors.RaiseFor(Mogul.Simulation.Views.NotificationSeverity.Warning, ParkingWarnings.NoLotTitle,
                    ParkingWarnings.NoLotMessage(ParkingLots.Count), now, MainRoadPointNear(StartAreaCentre()));
            }
            else
            {
                Visitors.RaiseFor(Mogul.Simulation.Views.NotificationSeverity.Warning, ParkingWarnings.FullTitle,
                    ParkingWarnings.FullMessage, now, through.FullLot?.Centre);
            }
        }

        /// <summary>A car drove on because of the parking fee: it counts for the lot and the resort today (D6).</summary>
        private void OnFeeDriveOn(BuiltParkingLot lot, long now)
        {
            var day = Mogul.Simulation.Visitors.VisitorSystem.DayOf(now);
            ParkingFees.CountDriveOn(lot?.Id ?? -1, day);
            if (!ParkingWarnings.TryRaiseTooExpensive(ParkingFees.ResortDriveOns(day), ParkingFees.Balance, day))
            {
                return;
            }

            var top = ParkingLots.Find(ParkingFees.TopLot(day)) ?? lot;
            Visitors.RaiseFor(Mogul.Simulation.Views.NotificationSeverity.Warning, ParkingWarnings.TooExpensiveTitle,
                ParkingWarnings.TooExpensiveMessage(ParkingFees.FeeTaler), now, top?.Centre, ParkingWarnings.SetParkingFeeLabel,
                Mogul.Simulation.Views.NotificationActions.OpenParkingFee);
        }

        /// <summary>The parking warnings raised today (game-play-main-road-cars D6).</summary>
        [field: Mogul.Simulation.Saving.NotSaved("Saved by hand in the infrastructure snapshot.")]
        public ParkingWarnings ParkingWarnings { get; } = new ParkingWarnings();

        /// <summary>The centre of the start area (the main road's midpoint without a play area).</summary>
        public float2 StartAreaCentre()
        {
            var area = PlayArea ?? Mogul.Simulation.Viewing.PlayArea.Current;
            var start = area?.Definition.Get(area.Definition.StartAreaId);
            if (start != null && start.Outline.Length > 0)
            {
                var sum = float2.zero;
                foreach (var p in start.Outline)
                {
                    sum += p;
                }

                return sum / start.Outline.Length;
            }

            var main = Roads.MainRoad;
            return main == null ? float2.zero : RoadNetwork.PointAlong(main.Points, RoadNetwork.LengthOf(main.Points) * 0.5f);
        }

        /// <summary>
        /// The main road point inside the play area nearest <paramref name="near"/> (sampled every 5 m), or the nearest
        /// main road point at all when none lies inside (Show me for "No parking lot", Show road; design D6, D7).
        /// </summary>
        public float2 MainRoadPointNear(float2 near)
        {
            var main = Roads.MainRoad;
            if (main == null)
            {
                return near;
            }

            var inside = InPlayArea;
            var best = main.Points[0];
            var bestDistance = float.MaxValue;
            var bestInside = false;
            for (var i = 1; i < main.Points.Count; i++)
            {
                var a = main.Points[i - 1];
                var b = main.Points[i];
                var steps = math.max(1, (int)math.ceil(math.distance(a, b) / 5f));
                for (var s = 0; s <= steps; s++)
                {
                    var p = math.lerp(a, b, s / (float)steps);
                    var isInside = inside(p);
                    var d = math.distance(p, near);
                    if ((isInside && !bestInside) || (isInside == bestInside && d < bestDistance))
                    {
                        best = p;
                        bestDistance = d;
                        bestInside = isInside;
                    }
                }
            }

            return best;
        }

        /// <summary>The id of the parking lot whose footprint holds <paramref name="p"/> (0 when none; task 6.4).</summary>
        public int ParkingLotAt(float2 p)
        {
            foreach (var lot in ParkingLots.All)
            {
                if (lot.Footprint.Contains(p))
                {
                    return lot.Id;
                }
            }

            return 0;
        }

        /// <summary>The day visitors who came by car to lot <paramref name="lotId"/> today (the groups of today that live there).</summary>
        public int ParkingLotVisitorsToday(int lotId)
        {
            var n = 0;
            foreach (var group in Visitors.Registry.Groups)
            {
                if (group != null && group.HomeKind == VisitorHomeKind.ParkingLot && group.HomeId == lotId && group.HasArrived)
                {
                    n += group.Members.Count;
                }
            }

            return n;
        }

        /// <summary>Moves cars (and buses) from <paramref name="before"/> to <paramref name="now"/> game seconds.</summary>
        public void StepInfrastructure(long before, long now)
        {
            if (_unconnectedOnLoad.Count > 0)
            {
                RaiseUnconnectedLotWarnings(); // an older save's lots without a road (task 7.2)
            }

            Cars.Step(Roads, ParkingLots, Visitors.Registry, before, now);
            Shuttle.Step(before, now, ShuttleRiders);
        }

        /// <summary>
        /// The Lift access item of the Services checklist (design D8): 100 × (beds and parking spaces near a lift) ÷ (all
        /// beds and spaces), where near is within 300 m of a lift base, or within 150 m of a stop on a line that also stops
        /// within 150 m of a lift base. Null (left out) with no beds and no spaces.
        /// </summary>
        public float? LiftAccessPercent()
        {
            var bases = new List<float2>();
            foreach (var end in LiftEnds())
            {
                bases.Add(end.Entrance);
            }

            var lines = new List<IReadOnlyList<float2>>();
            foreach (var line in Shuttle.Lines)
            {
                var stops = new List<float2>();
                foreach (var id in line.StopIds)
                {
                    var stop = Shuttle.FindStop(id);
                    if (stop != null)
                    {
                        stops.Add(stop.Centre);
                    }
                }

                lines.Add(stops);
            }

            var homes = new List<(float2, int)>();
            foreach (var a in Apartments.All)
            {
                homes.Add((a.Centre, a.Design.MaxGuests));
            }

            foreach (var l in Lodging.All)
            {
                homes.Add((l.Centre, l.Design.Guests));
            }

            foreach (var h in Hotels.All)
            {
                if (h.Position.HasValue)
                {
                    homes.Add((h.Position.Value, h.MaxGuests));
                }
            }

            foreach (var lot in ParkingLots.All)
            {
                homes.Add((lot.Centre, lot.Spaces));
            }

            return LiftAccess.Percent(bases, lines, homes);
        }

        /// <summary>Called whenever a road was added or the roads were reset.</summary>
        private void OnInfrastructureChanged() => UpdateLotConnections();
    }
}

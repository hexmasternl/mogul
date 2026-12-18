using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>Saving roads, stops, lines and cars (format 35, game-play-parking-roads-shuttle tasks 7.1 and 7.2).</summary>
    public sealed partial class GameSession
    {
        private static RiderSnapshot Rider(in ShuttleRider r) => new RiderSnapshot { Visitor = r.Visitor, FromStop = r.FromStop, ToStop = r.ToStop };

        private InfrastructureSnapshot CaptureInfrastructure()
        {
            var s = new InfrastructureSnapshot
            {
                NextRoadId = Roads.NextId, NextStopId = Shuttle.NextStopId, NextLineId = Shuttle.NextLineId, MainRoad = true,
                NoLotWarningDay = ParkingWarnings.LastNoLotDay, FullWarningDay = ParkingWarnings.LastFullDay,
                TooExpensiveWarningDay = ParkingWarnings.LastTooExpensiveDay, ParkingFeeTaler = ParkingFees.FeeTaler,
                FeeDriveOnsDay = ParkingFees.DriveOnsDay, FeeDriveOns = ParkingFees.ResortDriveOnsToday,
                LotFeeDriveOns = ParkingFees.LotDriveOns.OrderBy(p => p.Key).Select(p => new LotFeeDriveOnsSnapshot { Lot = p.Key, Count = p.Value }).ToList(),
                LegacyStub = Roads.Roads.Any(r => r.Fixed && r.Id == RoadNetwork.LegacyStubId),
            };
            foreach (var r in Roads.Roads)
            {
                if (!r.Fixed)
                {
                    s.Roads.Add(new RoadSnapshot { Id = r.Id, Points = r.Points.Select(V).ToList() });
                }
            }

            foreach (var stop in Shuttle.Stops)
            {
                s.Stops.Add(new BusStopSnapshot { Id = stop.Id, Centre = V(stop.Centre), YawDegrees = stop.YawDegrees, RoadPoint = V(stop.RoadPoint) });
            }

            foreach (var line in Shuttle.Lines)
            {
                var ls = new ShuttleLineSnapshot { Id = line.Id, Stops = line.StopIds.ToList(), PassengersToday = line.PassengersToday };
                ls.Waiting.AddRange(line.Waiting.Select(w => Rider(w)));
                foreach (var bus in line.Buses)
                {
                    var bs = new BusSnapshot { Along = bus.Along, DwellLeft = bus.DwellLeft, StopIndex = bus.StopIndex, Phase = (int)bus.Phase };
                    bs.Riders.AddRange(bus.Riders.Select(r => Rider(r)));
                    ls.Buses.Add(bs);
                }

                s.Lines.Add(ls);
            }

            foreach (var car in Cars.Cars)
            {
                s.Cars.Add(new CarSnapshot
                {
                    Group = car.GroupId, Lot = car.LotId, Bay = car.Bay, State = (int)car.State, Along = car.Along, Model = (int)car.Model,
                    Colour = car.Colour, EntryEnd = car.EntryEnd, ExitEnd = car.ExitEnd,
                });
            }

            return s;
        }

        public const string UnconnectedLotTitle = "A parking lot has no road";
        public const string UnconnectedLotMessage = "This parking lot could not be joined to the road network. Draw a road to its entrance, or visitors will not park here.";

        [NotSaved("Raised once at the first step after loading a save from before format 35 (task 7.2).")]
        private readonly List<int> _unconnectedOnLoad = new List<int>();

        /// <summary>The lots an older save could not connect, until their warnings are raised at the next step.</summary>
        public IReadOnlyList<int> UnconnectedOnLoad => _unconnectedOnLoad;

        /// <summary>
        /// An older save (task 7.2): lots keep 40 × 25 m; each lot the valley road does not reach gets a free straight road to
        /// the nearest reachable road point when the road rules allow it, else one Warning with Show me; day visitors
        /// already at a lot get a car parked in a bay.
        /// </summary>
        private void MigrateInfrastructure()
        {
            _unconnectedOnLoad.Clear();
            UpdateLotConnections();
            foreach (var lot in ParkingLots.All)
            {
                if (!TryConnectLotForFree(lot))
                {
                    _unconnectedOnLoad.Add(lot.Id);
                }
            }

            UpdateLotConnections();
            foreach (var group in Visitors.Registry.Groups)
            {
                if (group == null || group.Kind != Mogul.Simulation.Visitors.VisitorKind.DayVisitor
                    || group.HomeKind != Mogul.Simulation.Visitors.VisitorHomeKind.ParkingLot || !group.HasArrived || Cars.OfGroup(group.Id) != null)
                {
                    continue;
                }

                var lot = ParkingLots.Find(group.HomeId);
                if (lot != null)
                {
                    Cars.Park(Roads, lot, group.Id, group.Members.Count);
                }
            }
        }

        /// <summary>Raises the warnings of lots an older save could not connect (once, when the HUD listens).</summary>
        private void RaiseUnconnectedLotWarnings()
        {
            foreach (var id in _unconnectedOnLoad)
            {
                var lot = ParkingLots.Find(id);
                if (lot != null && !IsLotConnected(lot))
                {
                    Visitors.RaiseFor(Mogul.Simulation.Views.NotificationSeverity.Warning, UnconnectedLotTitle, UnconnectedLotMessage, Calendar.GameSeconds, lot.Centre);
                }
            }

            _unconnectedOnLoad.Clear();
        }

        /// <summary>
        /// An older save's valley road stub (game-play-main-road-cars design D3): kept as a fixed, free connector, extended
        /// straight from its top point to the nearest main road point, when <paramref name="keep"/> or when a player road
        /// point or a lot entrance lies on it; otherwise dropped. True when it was laid.
        /// </summary>
        private bool LayLegacyStubWhenUsed(bool keep)
        {
            var stub = InfrastructureTuning.LegacyValleyRoad;
            var onStub = RoadNetwork.Width * 0.5f + RoadNetwork.SnapM;

            bool OnStub(float2 p, float within)
            {
                for (var i = 1; i < stub.Length; i++)
                {
                    if (math.distance(p, RoadNetwork.ClosestOnSegment(stub[i - 1], stub[i], p)) <= within)
                    {
                        return true;
                    }
                }

                return false;
            }

            keep = keep
                   || Roads.Roads.Any(r => !r.Fixed && r.Points.Any(p => OnStub(p, onStub)))
                   || ParkingLots.All.Any(l => OnStub(l.Entrance, InfrastructureTuning.LotConnectM) || OnStub(l.EntryRoadEnd, onStub));
            var main = Roads.MainRoad;
            if (!keep || main == null)
            {
                return false;
            }

            var top = stub[stub.Length - 1];
            var join = top;
            var best = float.MaxValue;
            for (var i = 1; i < main.Points.Count; i++)
            {
                var q = RoadNetwork.ClosestOnSegment(main.Points[i - 1], main.Points[i], top);
                var d = math.distance(q, top);
                if (d < best)
                {
                    best = d;
                    join = q;
                }
            }

            var points = stub.ToList();
            if (best > 1e-3f)
            {
                points.Add(join);
            }

            Roads.Restore(RoadNetwork.LegacyStubId, points, true);
            return true;
        }

        private void RestoreInfrastructure(InfrastructureSnapshot s)
        {
            var main = Roads.MainRoad?.Points.ToArray() ?? InfrastructureTuning.MainRoad;
            Roads.Clear();
            Roads.SetFixed(main);
            Shuttle.Clear();
            ParkingWarnings.Clear();
            if (s != null)
            {
                ParkingWarnings.LastNoLotDay = s.NoLotWarningDay;
                ParkingWarnings.LastFullDay = s.FullWarningDay;
                ParkingWarnings.LastTooExpensiveDay = s.TooExpensiveWarningDay;
                // format 37 (game-play-parking-lot-upgrade 6.1): an older save has no fee (-1) and gets the default one
                ParkingFees.Restore(s.ParkingFeeTaler < 0 ? ParkingFees.Balance.DefaultFeeTaler : s.ParkingFeeTaler, s.FeeDriveOnsDay, s.FeeDriveOns,
                    (s.LotFeeDriveOns ?? new List<LotFeeDriveOnsSnapshot>()).Select(l => new KeyValuePair<int, int>(l.Lot, l.Count)));
            }
            else
            {
                ParkingFees.Clear();
            }

            Cars.Clear();
            if (s == null)
            {
                MigrateInfrastructure(); // a save from before format 35 (task 7.2)
                return;
            }

            foreach (var r in s.Roads ?? new List<RoadSnapshot>())
            {
                Roads.Restore(r.Id, r.Points.Select(F).ToList());
            }

            Roads.NextId = math.max(Roads.NextId, s.NextRoadId);

            // A save from before the main road (no MainRoad marker) keeps the old stub when something was joined to it;
            // later saves keep it exactly when they saved it (design D3).
            if (s.LegacyStub || !s.MainRoad)
            {
                LayLegacyStubWhenUsed(s.LegacyStub);
            }
            foreach (var stop in s.Stops ?? new List<BusStopSnapshot>())
            {
                var roadPoint = stop.RoadPoint != null ? F(stop.RoadPoint) : float2.zero;
                if (stop.RoadPoint == null && Roads.Nearest(F(stop.Centre), out var nearest, out _, out _))
                {
                    roadPoint = nearest;
                }

                Shuttle.RestoreStop(stop.Id, F(stop.Centre), stop.YawDegrees, roadPoint);
            }

            foreach (var ls in s.Lines ?? new List<ShuttleLineSnapshot>())
            {
                var line = Shuttle.CreateLine(Roads, ls.Stops, Calendar.GameSeconds, ls.Id);
                if (line == null)
                {
                    continue; // its road is gone: the line cannot run (never in a save this game wrote)
                }

                line.PassengersToday = ls.PassengersToday;
                foreach (var w in ls.Waiting ?? new List<RiderSnapshot>())
                {
                    line.Waiting.Add(new ShuttleRider(w.Visitor, w.FromStop, w.ToStop));
                }

                foreach (var bs in ls.Buses ?? new List<BusSnapshot>())
                {
                    var bus = new Bus { Along = bs.Along, DwellLeft = bs.DwellLeft, StopIndex = bs.StopIndex, Phase = (BusPhase)bs.Phase };
                    foreach (var r in bs.Riders ?? new List<RiderSnapshot>())
                    {
                        bus.Riders.Add(new ShuttleRider(r.Visitor, r.FromStop, r.ToStop));
                    }

                    line.Buses.Add(bus);
                }
            }

            Shuttle.NextStopId = math.max(Shuttle.NextStopId, s.NextStopId);
            Shuttle.NextLineId = math.max(Shuttle.NextLineId, s.NextLineId);
            foreach (var c in s.Cars ?? new List<CarSnapshot>())
            {
                var lot = ParkingLots.Find(c.Lot);
                var state = (CarState)c.State;
                if (lot == null && state != CarState.DrivingThrough)
                {
                    continue;
                }

                // An older save (game-play-main-road-cars D5): a model that fits the group, a palette colour and an exit end
                // are drawn for the car; it entered at the west end.
                var draw = new CarDraw(c.Group, Visitors.Registry.FindGroup(c.Group)?.Members.Count ?? 4);
                var model = c.Model >= 0 ? (CarModel)c.Model : draw.Model;
                var colour = c.Colour >= 0 ? c.Colour : draw.Colour;
                var exit = c.ExitEnd >= 0 ? c.ExitEnd : draw.ExitEnd;
                Cars.Restore(Roads, lot, c.Group, c.Bay, state, c.Along, model, colour, c.EntryEnd, exit);
            }

            UpdateLotConnections();
        }
    }
}

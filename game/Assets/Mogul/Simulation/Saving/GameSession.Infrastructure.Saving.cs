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
            var s = new InfrastructureSnapshot { NextRoadId = Roads.NextId, NextStopId = Shuttle.NextStopId, NextLineId = Shuttle.NextLineId };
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
                s.Cars.Add(new CarSnapshot { Group = car.GroupId, Lot = car.LotId, Bay = car.Bay, State = (int)car.State, Along = car.Along });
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
                    Cars.Park(Roads, lot, group.Id);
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

        private void RestoreInfrastructure(InfrastructureSnapshot s)
        {
            var valley = Roads.Roads.FirstOrDefault(r => r.Fixed)?.Points.ToArray() ?? InfrastructureTuning.ValleyRoad;
            Roads.Clear();
            Roads.SetFixed(valley);
            Shuttle.Clear();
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
                if (lot != null)
                {
                    Cars.Restore(Roads, lot, c.Group, c.Bay, (CarState)c.State, c.Along);
                }
            }

            UpdateLotConnections();
        }
    }
}

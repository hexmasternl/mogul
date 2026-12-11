using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Unity.Mathematics;

namespace Mogul.Simulation.Infrastructure
{
    /// <summary>A bus stop: a 12 × 4 m stop with a shelter beside a road (shuttle-bus spec).</summary>
    public sealed class BusStop
    {
        public BusStop(int id, float2 centre, float yawDegrees, float2 roadPoint)
        {
            Id = id;
            Centre = centre;
            YawDegrees = yawDegrees;
            RoadPoint = roadPoint;
        }

        public int Id { get; }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        /// <summary>Where buses stop: the road point nearest the stop.</summary>
        public float2 RoadPoint { get; }

        public string Name => "Bus stop " + Id;

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, InfrastructureTuning.StopSizeM);
    }

    public enum BusPhase
    {
        InService = 0,

        /// <summary>After 18:30: driving on to the next stop, where everyone gets off.</summary>
        Finishing = 1,

        /// <summary>Empty, driving back to the line's first stop.</summary>
        Returning = 2,

        /// <summary>At the first stop until 07:30.</summary>
        Waiting = 3,
    }

    /// <summary>A visitor waiting for or riding a line, from one stop to another.</summary>
    public readonly struct ShuttleRider
    {
        public ShuttleRider(int visitor, int fromStop, int toStop)
        {
            Visitor = visitor;
            FromStop = fromStop;
            ToStop = toStop;
        }

        public int Visitor { get; }

        public int FromStop { get; }

        public int ToStop { get; }
    }

    public sealed class Bus
    {
        /// <summary>Metres along the line's loop (0 is the first stop).</summary>
        public float Along;

        public float DwellLeft;

        /// <summary>The stop the bus stands at or last left (index into the line's stops).</summary>
        public int StopIndex;

        public BusPhase Phase;

        public readonly List<ShuttleRider> Riders = new List<ShuttleRider>();
    }

    /// <summary>A shuttle line (design D7): its stops in order, the looped road route through them and its buses.</summary>
    public sealed class ShuttleLine
    {
        public int Id;
        public readonly List<int> StopIds = new List<int>();

        /// <summary>The loop polyline from the first stop through every stop and back to the first.</summary>
        public List<float2> Loop = new List<float2>();

        /// <summary>Metres along the loop of each stop (the first is 0).</summary>
        public float[] StopOffsets = Array.Empty<float>();

        public float LoopLength;
        public readonly List<Bus> Buses = new List<Bus>();
        public readonly List<ShuttleRider> Waiting = new List<ShuttleRider>();
        public int PassengersToday;

        public string Name => "Shuttle line " + Id;

        /// <summary>One round of the loop: driving plus a dwell at every stop (s).</summary>
        public float LoopSeconds => LoopLength / InfrastructureTuning.BusSpeed + StopIds.Count * InfrastructureTuning.BusDwellSeconds;

        /// <summary>Seconds between buses at a stop.</summary>
        public float Headway => LoopSeconds / math.max(1, Buses.Count);

        public int IndexOf(int stopId) => StopIds.IndexOf(stopId);

        /// <summary>
        /// The expected time from stop <paramref name="i"/> to stop <paramref name="j"/> (design D6): the ride along the
        /// loop, 30 s per stop in between and half the headway as the wait.
        /// </summary>
        public float RideSeconds(int i, int j)
        {
            var d = StopOffsets[j] - StopOffsets[i];
            if (d <= 0f)
            {
                d += LoopLength;
            }

            var between = (j - i + StopIds.Count) % StopIds.Count - 1;
            return d / InfrastructureTuning.BusSpeed + math.max(0, between) * InfrastructureTuning.BusDwellSeconds + Headway * 0.5f;
        }

        public float2 PointAt(float along) => RoadNetwork.PointAlong(Loop, ((along % LoopLength) + LoopLength) % LoopLength);
    }

    /// <summary>What the visitor simulation does when visitors get on and off buses.</summary>
    public interface IShuttleRiders
    {
        /// <summary>The visitor got on; false when they no longer wait (gone home): the bus leaves them out.</summary>
        bool BoardedBus(int visitorId);

        /// <summary>The visitor got off at <paramref name="stopId"/> and walks on from there.</summary>
        void LeftBus(int visitorId, int stopId);
    }

    /// <summary>
    /// Bus stops, shuttle lines and their buses (game-play-parking-roads-shuttle tasks 4.1–4.3, design D7): buses drive
    /// their loop at 30 km/h, stop 30 s at every stop and seat 40, from 07:30 to 18:30 game time. Stepped on game time
    /// and split exactly at stops and at the service times, so every game speed gives the same result.
    /// </summary>
    public sealed class ShuttleSystem
    {
        private readonly List<BusStop> _stops = new List<BusStop>();
        private readonly List<ShuttleLine> _lines = new List<ShuttleLine>();

        public IReadOnlyList<BusStop> Stops => _stops;

        public IReadOnlyList<ShuttleLine> Lines => _lines;

        public int NextStopId { get; set; } = 1;

        public int NextLineId { get; set; } = 1;

        /// <summary>Raised after a stop or line was added, changed or removed.</summary>
        public event Action Changed;

        public int BusCount
        {
            get
            {
                var n = 0;
                foreach (var l in _lines)
                {
                    n += l.Buses.Count;
                }

                return n;
            }
        }

        public BusStop FindStop(int id) => _stops.Find(s => s.Id == id);

        public ShuttleLine FindLine(int id) => _lines.Find(l => l.Id == id);

        public void Clear()
        {
            _stops.Clear();
            _lines.Clear();
            NextStopId = NextLineId = 1;
            Changed?.Invoke();
        }

        public BusStop AddStop(float2 centre, float yawDegrees, float2 roadPoint) => RestoreStop(NextStopId, centre, yawDegrees, roadPoint);

        public BusStop RestoreStop(int id, float2 centre, float yawDegrees, float2 roadPoint)
        {
            var stop = new BusStop(id, centre, yawDegrees, roadPoint);
            _stops.Add(stop);
            NextStopId = math.max(NextStopId, id + 1);
            Changed?.Invoke();
            return stop;
        }

        /// <summary>The lines that serve a stop.</summary>
        public List<ShuttleLine> LinesAt(int stopId) => _lines.FindAll(l => l.StopIds.Contains(stopId));

        /// <summary>Visitors waiting at a stop, over all lines.</summary>
        public int WaitingAt(int stopId)
        {
            var n = 0;
            foreach (var l in _lines)
            {
                foreach (var w in l.Waiting)
                {
                    n += w.FromStop == stopId ? 1 : 0;
                }
            }

            return n;
        }

        /// <summary>Whether a road joins stop <paramref name="a"/> to stop <paramref name="b"/>.</summary>
        public static bool Joined(RoadNetwork roads, BusStop a, BusStop b) => a != null && b != null && roads.Route(a.RoadPoint, b.RoadPoint) != null;

        /// <summary>Builds a line's loop through its stops; false when a leg has no road.</summary>
        public static bool BuildLoop(RoadNetwork roads, IReadOnlyList<BusStop> stops, ShuttleLine line)
        {
            var loop = new List<float2>();
            var offsets = new float[stops.Count];
            for (var i = 0; i < stops.Count; i++)
            {
                var a = stops[i];
                var b = stops[(i + 1) % stops.Count];
                var leg = roads.Route(a.RoadPoint, b.RoadPoint);
                if (leg == null)
                {
                    return false;
                }

                offsets[i] = RoadNetwork.LengthOf(loop) + (loop.Count > 0 ? math.distance(loop[loop.Count - 1], leg[0]) : 0f);
                loop.AddRange(leg);
            }

            loop.Add(stops[0].RoadPoint);
            line.Loop = loop;
            line.StopOffsets = offsets;
            line.LoopLength = math.max(1f, RoadNetwork.LengthOf(loop));
            return true;
        }

        /// <summary>Creates a line through <paramref name="stopIds"/> with one bus (null when the stops are not joined).</summary>
        public ShuttleLine CreateLine(RoadNetwork roads, IReadOnlyList<int> stopIds, long now, int id = -1)
        {
            if (stopIds == null || stopIds.Count < 2)
            {
                return null;
            }

            var stops = new List<BusStop>();
            foreach (var s in stopIds)
            {
                var stop = FindStop(s);
                if (stop == null)
                {
                    return null;
                }

                stops.Add(stop);
            }

            var line = new ShuttleLine { Id = id > 0 ? id : NextLineId };
            line.StopIds.AddRange(stopIds);
            if (!BuildLoop(roads, stops, line))
            {
                return null;
            }

            NextLineId = math.max(NextLineId, line.Id + 1);
            _lines.Add(line);
            if (id <= 0)
            {
                line.Buses.Add(new Bus());
                Respace(line, InService(now));
            }

            Changed?.Invoke();
            return line;
        }

        /// <summary>Adds a bus (up to 4) and spaces the buses evenly again.</summary>
        public bool AddBus(ShuttleLine line, long now)
        {
            if (line == null || line.Buses.Count >= InfrastructureTuning.MaxBusesPerLine)
            {
                return false;
            }

            line.Buses.Add(new Bus());
            Respace(line, InService(now));
            Changed?.Invoke();
            return true;
        }

        /// <summary>Removes the last bus (never the only one); its riders get off at its next stop.</summary>
        public bool RemoveBus(ShuttleLine line, long now, IShuttleRiders riders)
        {
            if (line == null || line.Buses.Count <= 1)
            {
                return false;
            }

            var bus = line.Buses[line.Buses.Count - 1];
            DropAll(line, bus, NextStopOf(line, bus), riders);
            line.Buses.RemoveAt(line.Buses.Count - 1);
            Respace(line, InService(now));
            Changed?.Invoke();
            return true;
        }

        /// <summary>Deletes a line: riders get off at their bus's next stop, waiting visitors walk on; the stops stay.</summary>
        public bool DeleteLine(ShuttleLine line, IShuttleRiders riders)
        {
            if (line == null || !_lines.Remove(line))
            {
                return false;
            }

            foreach (var bus in line.Buses)
            {
                DropAll(line, bus, NextStopOf(line, bus), riders);
            }

            foreach (var w in line.Waiting)
            {
                riders?.LeftBus(w.Visitor, w.FromStop);
            }

            line.Waiting.Clear();
            Changed?.Invoke();
            return true;
        }

        /// <summary>A visitor queues at <paramref name="fromStop"/> for <paramref name="line"/> to <paramref name="toStop"/>.</summary>
        public bool Wait(int visitorId, int lineId, int fromStop, int toStop)
        {
            var line = FindLine(lineId);
            if (line == null || line.IndexOf(fromStop) < 0 || line.IndexOf(toStop) < 0)
            {
                return false;
            }

            line.Waiting.Add(new ShuttleRider(visitorId, fromStop, toStop));
            return true;
        }

        /// <summary>Whether a visitor is waiting for or riding any line.</summary>
        public bool Carries(int visitorId)
        {
            foreach (var l in _lines)
            {
                if (l.Waiting.Exists(r => r.Visitor == visitorId))
                {
                    return true;
                }

                foreach (var b in l.Buses)
                {
                    if (b.Riders.Exists(r => r.Visitor == visitorId))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>The running cost of stops and buses per game hour.</summary>
        public double RunningCostPerHourTaler(Mogul.Simulation.Economy.PriceList prices) =>
            _stops.Count * prices.Infrastructure.BusStopRunningPerHourTaler + BusCount * prices.Infrastructure.BusRunningPerHourTaler;

        public static bool InService(long now)
        {
            var hour = Mogul.Simulation.Visitors.VisitorSystem.HourOf(now);
            return hour >= InfrastructureTuning.ServiceStartHour && hour < InfrastructureTuning.ServiceEndHour;
        }

        /// <summary>Spaces the buses evenly along the loop, in service or waiting at the first stop.</summary>
        public static void Respace(ShuttleLine line, bool inService)
        {
            for (var i = 0; i < line.Buses.Count; i++)
            {
                var bus = line.Buses[i];
                bus.DwellLeft = 0f;
                bus.Phase = inService ? BusPhase.InService : BusPhase.Waiting;
                bus.Along = inService ? i * line.LoopLength / line.Buses.Count : 0f;
                bus.StopIndex = 0;
                for (var s = 0; s < line.StopOffsets.Length; s++)
                {
                    if (line.StopOffsets[s] <= bus.Along + 1e-3f)
                    {
                        bus.StopIndex = s;
                    }
                }
            }
        }

        private static int NextStopOf(ShuttleLine line, Bus bus) => line.StopIds[(bus.StopIndex + 1) % line.StopIds.Count];

        private static void DropAll(ShuttleLine line, Bus bus, int stopId, IShuttleRiders riders)
        {
            foreach (var r in bus.Riders)
            {
                riders?.LeftBus(r.Visitor, stopId);
            }

            bus.Riders.Clear();
        }

        /// <summary>Runs the buses from <paramref name="before"/> to <paramref name="now"/> (game seconds).</summary>
        public void Step(long before, long now, IShuttleRiders riders)
        {
            if (now <= before || _lines.Count == 0)
            {
                return;
            }

            // Split the interval at the service start and end of every day it spans.
            var t = before;
            for (var day = Mogul.Simulation.Visitors.VisitorSystem.DayOf(before); t < now; day++)
            {
                var start = Mogul.Simulation.Visitors.VisitorSystem.At(day, InfrastructureTuning.ServiceStartHour);
                var end = Mogul.Simulation.Visitors.VisitorSystem.At(day, InfrastructureTuning.ServiceEndHour);
                foreach (var mark in new[] { start, end, Mogul.Simulation.Visitors.VisitorSystem.At(day + 1, 0.0) })
                {
                    if (mark <= t)
                    {
                        continue;
                    }

                    var until = math.min(mark, now);
                    Run(until - t, riders);
                    t = until;
                    if (t == start)
                    {
                        foreach (var line in _lines)
                        {
                            line.PassengersToday = 0;
                            Respace(line, true);
                        }
                    }
                    else if (t == end)
                    {
                        foreach (var line in _lines)
                        {
                            foreach (var bus in line.Buses)
                            {
                                if (bus.Phase == BusPhase.InService)
                                {
                                    bus.Phase = BusPhase.Finishing;
                                    bus.DwellLeft = 0f;
                                }
                            }
                        }
                    }

                    if (t >= now)
                    {
                        break;
                    }
                }
            }
        }

        private void Run(long seconds, IShuttleRiders riders)
        {
            foreach (var line in _lines)
            {
                foreach (var bus in line.Buses)
                {
                    StepBus(line, bus, seconds, riders);
                }
            }
        }

        private static void StepBus(ShuttleLine line, Bus bus, float t, IShuttleRiders riders)
        {
            var guard = 0;
            while (t > 1e-4f && bus.Phase != BusPhase.Waiting && guard++ < 10_000)
            {
                if (bus.DwellLeft > 0f)
                {
                    var d = math.min(bus.DwellLeft, t);
                    bus.DwellLeft -= d;
                    t -= d;
                    continue;
                }

                var next = (bus.StopIndex + 1) % line.StopIds.Count;
                var target = next == 0 ? line.LoopLength : line.StopOffsets[next];
                var time = math.max(0f, target - bus.Along) / InfrastructureTuning.BusSpeed;
                if (time > t)
                {
                    bus.Along += t * InfrastructureTuning.BusSpeed;
                    return;
                }

                t -= time;
                bus.Along = next == 0 ? 0f : target;
                bus.StopIndex = next;
                Arrive(line, bus, riders);
            }
        }

        private static void Arrive(ShuttleLine line, Bus bus, IShuttleRiders riders)
        {
            var stopId = line.StopIds[bus.StopIndex];
            switch (bus.Phase)
            {
                case BusPhase.InService:
                {
                    for (var i = bus.Riders.Count - 1; i >= 0; i--)
                    {
                        if (bus.Riders[i].ToStop == stopId)
                        {
                            var r = bus.Riders[i];
                            bus.Riders.RemoveAt(i);
                            riders?.LeftBus(r.Visitor, stopId);
                        }
                    }

                    for (var i = 0; i < line.Waiting.Count && bus.Riders.Count < InfrastructureTuning.BusSeats;)
                    {
                        var w = line.Waiting[i];
                        if (w.FromStop != stopId)
                        {
                            i++;
                            continue;
                        }

                        line.Waiting.RemoveAt(i);
                        if (riders == null || riders.BoardedBus(w.Visitor))
                        {
                            bus.Riders.Add(w);
                            line.PassengersToday++;
                        }
                    }

                    bus.DwellLeft = InfrastructureTuning.BusDwellSeconds;
                    break;
                }

                case BusPhase.Finishing:
                    DropAll(line, bus, stopId, riders);
                    bus.Phase = bus.StopIndex == 0 ? BusPhase.Waiting : BusPhase.Returning;
                    break;

                case BusPhase.Returning:
                    if (bus.StopIndex == 0)
                    {
                        bus.Phase = BusPhase.Waiting;
                    }

                    break;
            }
        }
    }
}

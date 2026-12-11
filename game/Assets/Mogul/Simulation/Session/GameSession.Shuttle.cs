using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Infrastructure;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    public enum BusStopIssue
    {
        None,
        NotByRoad,
        SpaceTaken,
        OnSlope,
        OutsidePlayArea,
    }

    public static class BusStopIssueText
    {
        public const string NoRoadBetween = "No road between these stops";

        public static string Format(BusStopIssue issue) => issue switch
        {
            BusStopIssue.NotByRoad => "Must stand by a road",
            BusStopIssue.SpaceTaken => "Something is in the way",
            BusStopIssue.OnSlope => "A slope is in the way",
            BusStopIssue.OutsidePlayArea => "Outside the play area",
            _ => string.Empty,
        };
    }

    /// <summary>A bus stop preview snapped beside the nearest road.</summary>
    public readonly struct BusStopPlan
    {
        public BusStopPlan(float2 centre, float yawDegrees, float2 roadPoint, BusStopIssue issue)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            RoadPoint = roadPoint;
            Issue = issue;
        }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public float2 RoadPoint { get; }

        public BusStopIssue Issue { get; }

        public bool IsValid => Issue == BusStopIssue.None;

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, InfrastructureTuning.StopSizeM);
    }

    /// <summary>Bus stops, shuttle lines and buses (game-play-parking-roads-shuttle tasks 4.1–4.3).</summary>
    public sealed partial class GameSession
    {
        [Mogul.Simulation.Saving.NotSaved("Saved by hand in Infrastructure: stops, lines, buses and riders (format 35).")]
        private ShuttleSystem _shuttle;

        /// <summary>The bus stops and shuttle lines.</summary>
        public ShuttleSystem Shuttle => _shuttle ??= new ShuttleSystem();

        /// <summary>
        /// Snaps a stop preview beside the road nearest <paramref name="at"/> (long side along the road, on the side of
        /// <paramref name="at"/>) and checks it.
        /// </summary>
        public BusStopPlan CheckBusStop(float2 at)
        {
            if (!Roads.Nearest(at, out var point, out var edgeIndex, out var distance) || distance > InfrastructureTuning.StopRoadM)
            {
                return new BusStopPlan(at, 0f, point, BusStopIssue.NotByRoad);
            }

            var edge = Roads.Edges[edgeIndex];
            var dir = math.normalizesafe(Roads.Nodes[edge.B].Position - Roads.Nodes[edge.A].Position, new float2(0f, 1f));
            var normal = new float2(-dir.y, dir.x);
            if (math.dot(at - point, normal) < 0f)
            {
                normal = -normal;
            }

            var centre = point + normal * (RoadNetwork.Width * 0.5f + InfrastructureTuning.StopSizeM.y * 0.5f + 0.5f);
            var yaw = math.degrees(math.atan2(-dir.y, dir.x)); // local X (12 m) along the road
            var plan = new BusStopPlan(centre, yaw, point, BusStopIssue.None);
            var footprint = plan.Footprint;
            if (!InPlayArea4(footprint))
            {
                return new BusStopPlan(centre, yaw, point, BusStopIssue.OutsidePlayArea);
            }

            if (footprint.OverlapsAny(BuildingFootprints()) || footprint.OverlapsAny(StopFootprints()) || footprint.OverlapsAny(RoadFootprints())
                || LiftInTheWay(footprint))
            {
                return new BusStopPlan(centre, yaw, point, BusStopIssue.SpaceTaken);
            }

            return OnSlope(footprint) ? new BusStopPlan(centre, yaw, point, BusStopIssue.OnSlope) : plan;
        }

        private bool LiftInTheWay(in BuildingFootprint footprint)
        {
            foreach (var rect in Lifts.Occupied)
            {
                var yaw = math.degrees(math.atan2(rect.AxisZ.x, rect.AxisZ.y));
                if (footprint.Overlaps(new BuildingFootprint(rect.Centre, yaw, new float2(rect.HalfWidth * 2f, rect.HalfLength * 2f))))
                {
                    return true;
                }
            }

            return false;
        }

        public Quote QuoteBusStop() =>
            Prices.Rounding.RoundQuote(new[] { new QuotePart(QuotePartKind.Building, Prices.Infrastructure.BusStopTaler) }, 0, 0);

        public Quote QuoteBus() =>
            Prices.Rounding.RoundQuote(new[] { new QuotePart(QuotePartKind.Building, Prices.Infrastructure.BusTaler) }, 0, 0);

        internal Affordability ChargeInfrastructure(Quote fresh, Quote shown, string itemId = null) => ChargeBuild(fresh, shown, itemId);

        /// <summary>Raised after a bus stop was built.</summary>
        public event Action<BusStop> BusStopBuilt;

        internal BusStop AddBusStop(in BusStopPlan plan)
        {
            var stop = Shuttle.AddStop(plan.Centre, plan.YawDegrees, plan.RoadPoint);
            BusStopBuilt?.Invoke(stop);
            return stop;
        }

        /// <summary>Why <paramref name="next"/> cannot follow <paramref name="previous"/> on a line (null when it can).</summary>
        public string CheckLineStop(int previous, int next)
        {
            var a = Shuttle.FindStop(previous);
            var b = Shuttle.FindStop(next);
            if (a == null || b == null || previous == next)
            {
                return "Pick another stop";
            }

            return ShuttleSystem.Joined(Roads, a, b) ? null : BusStopIssueText.NoRoadBetween;
        }

        /// <summary>The visitor simulation as the riders of the buses.</summary>
        public IShuttleRiders ShuttleRiders => Visitors;

        /// <summary>Removes the last bus of a line (never the only one); its riders get off at its next stop (task 6.4).</summary>
        public bool RemoveBus(int lineId) => Shuttle.RemoveBus(Shuttle.FindLine(lineId), Calendar.GameSeconds, ShuttleRiders);

        /// <summary>Deletes a line; the stops stay, riders get off and waiting visitors walk on (task 6.4).</summary>
        public bool DeleteShuttleLine(int lineId) => Shuttle.DeleteLine(Shuttle.FindLine(lineId), ShuttleRiders);

        /// <summary>The id of the bus stop whose footprint holds <paramref name="p"/> (0 when none).</summary>
        public int BusStopAt(float2 p)
        {
            foreach (var stop in Shuttle.Stops)
            {
                if (stop.Footprint.Contains(p))
                {
                    return stop.Id;
                }
            }

            return 0;
        }
    }

    public readonly struct BuildBusStopResult
    {
        public BuildBusStopResult(BusStop stop, BusStopPlan plan, Quote quote, Affordability affordability)
        {
            Stop = stop;
            Plan = plan;
            Quote = quote;
            Affordability = affordability;
        }

        public BusStop Stop { get; }

        public BusStopPlan Plan { get; }

        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Stop != null;
    }

    /// <summary>Builds a bus stop beside the road nearest the point: checks, charges and adds it.</summary>
    public sealed class BuildBusStopCommand
    {
        public BuildBusStopCommand(float2 at, Quote shown = null)
        {
            At = at;
            Shown = shown;
        }

        public float2 At { get; }

        public Quote Shown { get; }

        public BuildBusStopResult Execute(GameSession session)
        {
            var plan = session.CheckBusStop(At);
            if (!plan.IsValid)
            {
                return new BuildBusStopResult(null, plan, null, default);
            }

            var quote = session.QuoteBusStop();
            var paid = session.ChargeInfrastructure(quote, Shown, InfrastructureItems.BusStop);
            return paid.IsOk
                ? new BuildBusStopResult(session.AddBusStop(plan), plan, quote, paid)
                : new BuildBusStopResult(null, plan, quote, paid);
        }
    }

    public readonly struct ShuttleLineResult
    {
        public ShuttleLineResult(ShuttleLine line, string issue, Quote quote, Affordability affordability)
        {
            Line = line;
            Issue = issue;
            Quote = quote;
            Affordability = affordability;
        }

        public ShuttleLine Line { get; }

        /// <summary>Why no line was made ("No road between these stops"), or null.</summary>
        public string Issue { get; }

        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Line != null;
    }

    /// <summary>Creates a shuttle line through the stops in order, with one bus whose price is charged.</summary>
    public sealed class CreateShuttleLineCommand
    {
        public CreateShuttleLineCommand(IReadOnlyList<int> stopIds, Quote shown = null)
        {
            StopIds = new List<int>(stopIds ?? throw new ArgumentNullException(nameof(stopIds)));
            Shown = shown;
        }

        public IReadOnlyList<int> StopIds { get; }

        public Quote Shown { get; }

        public ShuttleLineResult Execute(GameSession session)
        {
            if (StopIds.Count < 2)
            {
                return new ShuttleLineResult(null, "Pick at least two stops", null, default);
            }

            for (var i = 0; i < StopIds.Count; i++)
            {
                var issue = session.CheckLineStop(StopIds[i], StopIds[(i + 1) % StopIds.Count]);
                if (issue != null)
                {
                    return new ShuttleLineResult(null, issue, null, default);
                }
            }

            var quote = session.QuoteBus();
            var paid = session.ChargeInfrastructure(quote, Shown, InfrastructureItems.ShuttleLine);
            if (!paid.IsOk)
            {
                return new ShuttleLineResult(null, null, quote, paid);
            }

            var line = session.Shuttle.CreateLine(session.Roads, StopIds, session.Calendar.GameSeconds);
            return new ShuttleLineResult(line, line == null ? BusStopIssueText.NoRoadBetween : null, quote, paid);
        }
    }

    /// <summary>Buys one more bus for a line (up to 4), charged at the bus price.</summary>
    public sealed class AddBusCommand
    {
        public AddBusCommand(int lineId, Quote shown = null)
        {
            LineId = lineId;
            Shown = shown;
        }

        public int LineId { get; }

        public Quote Shown { get; }

        public Affordability Execute(GameSession session)
        {
            var line = session.Shuttle.FindLine(LineId);
            if (line == null || line.Buses.Count >= InfrastructureTuning.MaxBusesPerLine)
            {
                return new Affordability(AffordabilityKind.Locked, 0, session.BalanceTaler);
            }

            var quote = session.QuoteBus();
            var paid = session.ChargeInfrastructure(quote, Shown);
            if (paid.IsOk)
            {
                session.Shuttle.AddBus(line, session.Calendar.GameSeconds);
            }

            return paid;
        }
    }
}

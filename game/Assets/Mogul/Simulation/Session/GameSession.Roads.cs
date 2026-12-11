using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Infrastructure;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>Why a road point or segment cannot be built (roads spec "Road placement rules").</summary>
    public enum RoadIssue
    {
        None,
        StartOffRoad,
        TooShort,
        TooSteep,
        OffValley,
        OutsidePlayArea,
        BuildingInTheWay,
        LotInTheWay,
        StopInTheWay,
        LiftInTheWay,
        SlopeInTheWay,
    }

    /// <summary>The reason texts of <see cref="RoadIssue"/>.</summary>
    public static class RoadIssueText
    {
        public static string Format(RoadIssue issue) => issue switch
        {
            RoadIssue.StartOffRoad => "Start on a road",
            RoadIssue.TooShort => "Too short",
            RoadIssue.TooSteep => "Too steep",
            RoadIssue.OffValley => "Roads stay in the valley",
            RoadIssue.OutsidePlayArea => "Outside the play area",
            RoadIssue.BuildingInTheWay => "A building is in the way",
            RoadIssue.LotInTheWay => "A parking lot is in the way",
            RoadIssue.StopInTheWay => "A bus stop is in the way",
            RoadIssue.LiftInTheWay => "A lift is in the way",
            RoadIssue.SlopeInTheWay => "A slope is in the way",
            _ => string.Empty,
        };
    }

    /// <summary>A road preview checked segment by segment.</summary>
    public sealed class RoadPlan
    {
        public RoadPlan(IReadOnlyList<float2> points, RoadIssue[] segmentIssues, RoadIssue startIssue, float lengthM)
        {
            Points = points;
            SegmentIssues = segmentIssues;
            StartIssue = startIssue;
            LengthM = lengthM;
        }

        public IReadOnlyList<float2> Points { get; }

        /// <summary>One issue per segment (segment i runs from point i to point i + 1).</summary>
        public RoadIssue[] SegmentIssues { get; }

        public RoadIssue StartIssue { get; }

        public float LengthM { get; }

        public RoadIssue FirstIssue
        {
            get
            {
                if (StartIssue != RoadIssue.None)
                {
                    return StartIssue;
                }

                if (Points.Count < 2)
                {
                    return RoadIssue.TooShort;
                }

                foreach (var i in SegmentIssues)
                {
                    if (i != RoadIssue.None)
                    {
                        return i;
                    }
                }

                return RoadIssue.None;
            }
        }

        public bool IsValid => FirstIssue == RoadIssue.None;
    }

    /// <summary>Roads (game-play-parking-roads-shuttle tasks 1.2–1.4).</summary>
    public sealed partial class GameSession
    {
        [Mogul.Simulation.Saving.NotSaved("Saved by hand: player roads only, the valley road is laid again on load.")]
        private RoadNetwork _roads;

        /// <summary>The road network: the valley road and every built road.</summary>
        public RoadNetwork Roads
        {
            get
            {
                if (_roads == null)
                {
                    _roads = new RoadNetwork();
                    _roads.SetFixed(InfrastructureTuning.ValleyRoad);
                    _roads.Changed += OnInfrastructureChanged;
                }

                return _roads;
            }
        }

        /// <summary>Raised after a road was built.</summary>
        public event Action<Road> RoadBuilt;

        /// <summary>Lays the valley road along other points (tests and tools whose map is not the base map).</summary>
        public void LayValleyRoad(IReadOnlyList<float2> points) => Roads.SetFixed(points);

        /// <summary>Whether a road may start at <paramref name="p"/> (on an existing road).</summary>
        public RoadIssue CheckRoadStart(float2 p) => Roads.IsOnRoad(p) ? RoadIssue.None : RoadIssue.StartOffRoad;

        /// <summary>Checks a road preview: its start and each segment against the placement rules.</summary>
        public RoadPlan CheckRoad(IReadOnlyList<float2> points)
        {
            if (points == null || points.Count == 0)
            {
                return new RoadPlan(Array.Empty<float2>(), Array.Empty<RoadIssue>(), RoadIssue.TooShort, 0f);
            }

            var issues = new RoadIssue[math.max(0, points.Count - 1)];
            var length = 0f;
            for (var i = 0; i < issues.Length; i++)
            {
                issues[i] = CheckRoadSegment(points[i], points[i + 1]);
                length += math.distance(points[i], points[i + 1]);
            }

            return new RoadPlan(points, issues, CheckRoadStart(points[0]), length);
        }

        /// <summary>One segment against the road rules (valley, play area, 7°, nothing in the way).</summary>
        public RoadIssue CheckRoadSegment(float2 a, float2 b)
        {
            var len = math.distance(a, b);
            if (len < 1f)
            {
                return RoadIssue.TooShort;
            }

            var steps = math.max(1, (int)math.ceil(len / 3f));
            var maxRise = math.tan(math.radians(InfrastructureTuning.MaxRoadSteepnessDegrees));
            var inPlay = InPlayArea;
            var prevH = 0f;
            for (var s = 0; s <= steps; s++)
            {
                var p = math.lerp(a, b, s / (float)steps);
                if (Regions != null && Regions.Classify(p.x, p.y) != Mogul.Simulation.Terrain.Generation.MapRegion.Valley)
                {
                    return RoadIssue.OffValley;
                }

                if (!inPlay(p))
                {
                    return RoadIssue.OutsidePlayArea;
                }

                if (Field != null)
                {
                    var h = Field.AltitudeAt(p.x, p.y);
                    if (s > 0 && math.abs(h - prevH) > maxRise * (len / steps) + 1e-3f)
                    {
                        return RoadIssue.TooSteep;
                    }

                    prevH = h;
                }
            }

            var footprint = SegmentFootprint(a, b);
            foreach (var lot in ParkingLots.Footprints)
            {
                if (footprint.Overlaps(lot))
                {
                    return RoadIssue.LotInTheWay;
                }
            }

            var buildings = BuildingFootprints();
            foreach (var f in buildings)
            {
                if (footprint.Overlaps(f))
                {
                    return RoadIssue.BuildingInTheWay;
                }
            }

            foreach (var stop in StopFootprints())
            {
                if (footprint.Overlaps(stop))
                {
                    return RoadIssue.StopInTheWay;
                }
            }

            foreach (var rect in Lifts.Occupied)
            {
                var yaw = math.degrees(math.atan2(rect.AxisZ.x, rect.AxisZ.y));
                if (footprint.Overlaps(new BuildingFootprint(rect.Centre, yaw, new float2(rect.HalfWidth * 2f, rect.HalfLength * 2f))))
                {
                    return RoadIssue.LiftInTheWay;
                }
            }

            return OnSlope(footprint) ? RoadIssue.SlopeInTheWay : RoadIssue.None;
        }

        /// <summary>The 6 m wide rectangle of a road segment.</summary>
        public static BuildingFootprint SegmentFootprint(float2 a, float2 b)
        {
            var d = b - a;
            return new BuildingFootprint((a + b) * 0.5f, math.degrees(math.atan2(d.x, d.y)), new float2(RoadNetwork.Width, math.length(d)));
        }

        /// <summary>The footprints of every road segment (lots and stops keep off them).</summary>
        public List<BuildingFootprint> RoadFootprints()
        {
            var all = new List<BuildingFootprint>();
            foreach (var e in Roads.Edges)
            {
                all.Add(SegmentFootprint(Roads.Nodes[e.A].Position, Roads.Nodes[e.B].Position));
            }

            return all;
        }

        /// <summary>The price of a road of <paramref name="lengthM"/> metres (whole metres at the price per metre).</summary>
        public Quote QuoteRoad(float lengthM) =>
            Prices.Rounding.RoundQuote(new[] { new QuotePart(QuotePartKind.Building, PriceList.WholeMetres(lengthM) * Prices.Infrastructure.RoadPerMetreTaler) }, 0, 0);

        internal Affordability ChargeRoad(Quote fresh, Quote shown) => ChargeBuild(fresh, shown, InfrastructureItems.Road);

        internal Road AddRoad(IReadOnlyList<float2> points)
        {
            var road = Roads.Add(points);
            RoadBuilt?.Invoke(road);
            return road;
        }

        /// <summary>The hourly snow clearing of the player's roads (the valley road is free).</summary>
        public double RoadRunningCostPerHourTaler(PriceList prices) => Roads.TotalPlayerLength * prices.Infrastructure.RoadRunningPerMetrePerHourTaler;
    }

    public readonly struct BuildRoadResult
    {
        public BuildRoadResult(Road road, RoadPlan plan, Quote quote, Affordability affordability)
        {
            Road = road;
            Plan = plan;
            Quote = quote;
            Affordability = affordability;
        }

        public Road Road { get; }

        public RoadPlan Plan { get; }

        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Road != null;
    }

    /// <summary>Builds a road: checks it again, charges its price per metre and adds it to the network.</summary>
    public sealed class BuildRoadCommand
    {
        public BuildRoadCommand(IReadOnlyList<float2> points, Quote shown = null)
        {
            Points = new List<float2>(points ?? throw new ArgumentNullException(nameof(points)));
            Shown = shown;
        }

        public IReadOnlyList<float2> Points { get; }

        public Quote Shown { get; }

        public BuildRoadResult Execute(GameSession session)
        {
            var plan = session.CheckRoad(Points);
            if (!plan.IsValid)
            {
                return new BuildRoadResult(null, plan, null, default);
            }

            var quote = session.QuoteRoad(plan.LengthM);
            var paid = session.ChargeRoad(quote, Shown);
            return paid.IsOk
                ? new BuildRoadResult(session.AddRoad(Points), plan, quote, paid)
                : new BuildRoadResult(null, plan, quote, paid);
        }
    }
}

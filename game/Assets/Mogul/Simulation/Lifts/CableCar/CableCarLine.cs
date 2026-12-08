using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.CableCar
{
    /// <summary>The fixed sizes of a cable car line (cable-car-line, cable car design §3–§4).</summary>
    public static class CableCarLayout
    {
        /// <summary>Distance between the two tracks (m); each cabin keeps its own, one each side of the line centre.</summary>
        public const float TrackSpacing = 12f;

        /// <summary>Offset of each track from the line centre (m).</summary>
        public const float TrackOffset = TrackSpacing * 0.5f;

        /// <summary>The track rope sags by this share of a span's horizontal length at mid-span.</summary>
        public const float SagFraction = 0.04f;

        /// <summary>From the cabin floor up to the carriage on the track rope (m).</summary>
        public const float Hanger = 6f;

        /// <summary>Height of the station platform (and so of the cabin floor in a station) above the station ground (m).</summary>
        public const float PlatformHeight = 1f;

        /// <summary>Base station footprint: 30 m along the line, 18 m across; the platform end stands 8 m in from its front.</summary>
        public const float BaseLength = 30f;
        public const float BaseWidth = 18f;
        public const float BaseAhead = 8f;

        /// <summary>Top station footprint: 24 m along the line, 16 m across; the platform end stands 6 m in from its front.</summary>
        public const float TopLength = 24f;
        public const float TopWidth = 16f;
        public const float TopAhead = 6f;

        /// <summary>A tower's footprint, 10 × 10 m.</summary>
        public const float TowerFootprint = 10f;

        /// <summary>Towers stand at least this far from a station and from each other (m).</summary>
        public const float MinTowerSpacing = 100f;

        /// <summary>The station approaches: the first and last 60 m of the line, 8 m beyond each track (m).</summary>
        public const float ApproachLength = 60f;
        public const float ApproachSide = 8f;

        /// <summary>Least height of the cabin bottom above the ground, and above tree crowns, outside the approaches (m).</summary>
        public const float GroundClearance = 15f;
        public const float TreeClearance = 5f;

        /// <summary>
        /// Crown height used for every tree (m): the map's tree data has no crown heights, so the check uses the tallest
        /// tree model's height (proposal "Tree heights").
        /// </summary>
        public const float TreeCrownHeight = 25f;

        /// <summary>A cabin bottom must pass at least this far above another lift's cable (m).</summary>
        public const float CrossingClearance = 15f;

        /// <summary>The steepest gradient is measured over this much of the cabin path (m, horizontal).</summary>
        public const float GradientBaseline = 10f;

        /// <summary>Most the path may change direction over a tower (degrees).</summary>
        public const float MaxBendDeg = 25f;

        /// <summary>The top station must stand at least this much higher than the base (m).</summary>
        public const float MinRise = 5f;

        /// <summary>Station and tower ground limits: steepness (degrees) and height variation across the footprint (m).</summary>
        public const float BaseMaxSteepnessDeg = 10f;
        public const float BaseMaxHeightRange = 2f;
        public const float TopMaxSteepnessDeg = 45f;
        public const float TopMaxHeightRange = 25f;
        public const float TowerMaxSteepnessDeg = 45f;

        /// <summary>Diameter of the haul-rope bullwheel in the base station (m).</summary>
        public const float BullwheelDiameter = 4f;
    }

    /// <summary>A cable car tower: its distance along the line from the base platform and its height to the saddle.</summary>
    public readonly struct CableCarTower : IEquatable<CableCarTower>
    {
        public CableCarTower(float along, int height)
        {
            Along = along;
            Height = height;
        }

        /// <summary>Horizontal distance from the base platform end (m).</summary>
        public float Along { get; }

        /// <summary>Ground to saddle (m), 15–60 m in 5 m steps.</summary>
        public int Height { get; }

        public bool Equals(CableCarTower other) => Along.Equals(other.Along) && Height == other.Height;

        public override bool Equals(object obj) => obj is CableCarTower t && Equals(t);

        public override int GetHashCode() => HashCode.Combine(Along, Height);

        public override string ToString() => $"tower at {Along:0} m, {Height} m";
    }

    /// <summary>
    /// A cable car line (cable-car-line, cable-car-operation "Runs on a given line"): a straight line seen from above
    /// from the base platform end to the top platform end, with 0–3 towers between them. The frame's +Z runs along the
    /// line; the cabins' tracks run <see cref="CableCarLayout.TrackOffset"/> m either side of it.
    /// </summary>
    public sealed class CableCarLine
    {
        public CableCarLine(string typeId, float2 basePlatform, float2 topPlatform, IReadOnlyList<CableCarTower> towers)
        {
            if (!CableCarCatalogue.TryGet(typeId, out _))
            {
                throw new ArgumentException($"Unknown cable car type '{typeId}'.", nameof(typeId));
            }

            TypeId = typeId;
            Base = basePlatform;
            Top = topPlatform;
            Frame = new LineFrame(basePlatform, topPlatform);
            var list = new List<CableCarTower>(towers ?? Array.Empty<CableCarTower>());
            list.Sort((a, b) => a.Along.CompareTo(b.Along));
            if (list.Count > CableCarCatalogue.MaxTowers)
            {
                throw new ArgumentException($"A cable car has at most {CableCarCatalogue.MaxTowers} towers.", nameof(towers));
            }

            foreach (var t in list)
            {
                if (t.Along <= 0f || t.Along >= Frame.HorizontalLength)
                {
                    throw new ArgumentException($"Tower at {t.Along} m is not between the stations.", nameof(towers));
                }
            }

            Towers = list;
        }

        public string TypeId { get; }

        public CableCarType Type => CableCarCatalogue.Get(TypeId);

        /// <summary>The base platform end on the map: where a cabin stops in the base station.</summary>
        public float2 Base { get; }

        /// <summary>The top platform end on the map.</summary>
        public float2 Top { get; }

        public LineFrame Frame { get; }

        public float HorizontalLength => Frame.HorizontalLength;

        /// <summary>Towers in order from the base.</summary>
        public IReadOnlyList<CableCarTower> Towers { get; }

        /// <summary>The track of cabin <paramref name="cabin"/> (0 left, 1 right looking uphill): −1 or +1.</summary>
        public static float TrackSide(int cabin) => cabin == 0 ? -1f : 1f;

        /// <summary>Map point of track <paramref name="side"/> (−1, 0 centre, +1) at <paramref name="along"/>.</summary>
        public float2 TrackPoint(float side, float along) => Frame.ToMap(new float2(side * CableCarLayout.TrackOffset, along));

        /// <summary>Where riders join the queue, behind the base station, and leave, beyond the top station (lift ends).</summary>
        public float2 Entrance => Base - Frame.Forward * (CableCarLayout.BaseLength - CableCarLayout.BaseAhead + LiftEnds.EntranceBehindBase);

        public float2 Exit => Top + Frame.Forward * (CableCarLayout.TopLength - CableCarLayout.TopAhead + LiftEnds.ExitBeyondTop);

        /// <summary>The base station's footprint (30 × 18 m), its front <see cref="CableCarLayout.BaseAhead"/> m beyond the platform end.</summary>
        public static OrientedRect BaseFootprint(in LineFrame frame) =>
            OrientedRect.FromFrame(frame, CableCarLayout.BaseAhead - CableCarLayout.BaseLength, CableCarLayout.BaseAhead,
                -CableCarLayout.BaseWidth * 0.5f, CableCarLayout.BaseWidth * 0.5f);

        /// <summary>The top station's footprint (24 × 16 m) at the end of a line of <paramref name="length"/> m.</summary>
        public static OrientedRect TopFootprint(in LineFrame frame, float length) =>
            OrientedRect.FromFrame(frame, length - CableCarLayout.TopAhead, length - CableCarLayout.TopAhead + CableCarLayout.TopLength,
                -CableCarLayout.TopWidth * 0.5f, CableCarLayout.TopWidth * 0.5f);

        /// <summary>A tower's 10 × 10 m footprint on the line centre.</summary>
        public static OrientedRect TowerFootprint(in LineFrame frame, float along)
        {
            const float h = CableCarLayout.TowerFootprint * 0.5f;
            return OrientedRect.FromFrame(frame, along - h, along + h, -h, h);
        }

        /// <summary>The station approach at the base (first 60 m) or the top (last 60 m), 8 m beyond each track.</summary>
        public static OrientedRect Approach(in LineFrame frame, float length, bool top)
        {
            const float half = CableCarLayout.TrackOffset + CableCarLayout.ApproachSide;
            return top
                ? OrientedRect.FromFrame(frame, length - CableCarLayout.ApproachLength, length, -half, half)
                : OrientedRect.FromFrame(frame, 0f, CableCarLayout.ApproachLength, -half, half);
        }
    }

    /// <summary>The sagging track rope of one span (cable car design §3): the chord minus a parabola 4 % of the span deep.</summary>
    public static class CableCarSpan
    {
        /// <summary>Rope altitude at <paramref name="t"/> ∈ [0, 1] of a span from saddle <paramref name="a"/> to <paramref name="b"/>.</summary>
        public static float Rope(float a, float b, float span, float t) => a + (b - a) * t - CableCarLayout.SagFraction * 4f * span * t * (1f - t);

        /// <summary>Rope slope (rise per metre) at <paramref name="t"/> of the span.</summary>
        public static float Slope(float a, float b, float span, float t) =>
            (b - a) / math.max(span, 1e-3f) - CableCarLayout.SagFraction * 4f * (1f - 2f * t);

        /// <summary>
        /// How much the path changes direction over a support between a span arriving from <paramref name="a"/> and one
        /// leaving to <paramref name="c"/> (degrees, positive where the rope bends down over the saddle).
        /// </summary>
        public static float Bend(float a, float spanIn, float b, float spanOut, float c) =>
            math.degrees(math.atan(Slope(a, b, spanIn, 1f)) - math.atan(Slope(b, c, spanOut, 0f)));
    }

    /// <summary>
    /// The cabin path of a built cable car line (cable car design §3): station and tower saddles, the sagging rope
    /// between them and the cabin floor <see cref="CableCarLayout.Hanger"/> m below the rope, measured by arc length from
    /// the base platform. Both tracks share the vertical profile; the cabin floor meets the platforms exactly.
    /// </summary>
    public sealed class CableCarPath
    {
        private const float TableStep = 1f;
        private readonly double[] _arc;
        private readonly float _tableStep;

        private CableCarPath(CableCarLine line, (float Along, float Saddle)[] supports, float[] towerGround, float baseGround, float topGround, float topExitAltitude)
        {
            Line = line;
            Supports = supports;
            TowerGround = towerGround;
            BaseGroundAltitude = baseGround;
            TopGroundAltitude = topGround;
            TopExitAltitude = topExitAltitude;
            var lh = line.HorizontalLength;
            var n = math.max(1, (int)math.ceil(lh / TableStep));
            _tableStep = lh / n;
            _arc = new double[n + 1];
            var previous = FloorAt(0f);
            for (var i = 1; i <= n; i++)
            {
                var h = FloorAt(i * _tableStep);
                _arc[i] = _arc[i - 1] + math.sqrt((double)_tableStep * _tableStep + (double)(h - previous) * (h - previous));
                previous = h;
            }

            Length = _arc[n];
        }

        public static CableCarPath Build(CableCarLine line, HeightField field) => Build(line, field.AltitudeAt);

        public static CableCarPath Build(CableCarLine line, ITowTerrain terrain) => Build(line, terrain.AltitudeAt);

        /// <summary>Builds the path of <paramref name="line"/> on the ground <paramref name="altitude"/>(x, z).</summary>
        public static CableCarPath Build(CableCarLine line, Func<float, float, float> altitude)
        {
            var baseGround = altitude(line.Base.x, line.Base.y);
            var topGround = altitude(line.Top.x, line.Top.y);
            var exit = line.Exit;
            var supports = new (float, float)[line.Towers.Count + 2];
            var towerGround = new float[line.Towers.Count];
            supports[0] = (0f, baseGround + CableCarLayout.PlatformHeight + CableCarLayout.Hanger);
            for (var i = 0; i < line.Towers.Count; i++)
            {
                var t = line.Towers[i];
                var p = line.Frame.ToMap(new float2(0f, t.Along));
                towerGround[i] = altitude(p.x, p.y);
                supports[i + 1] = (t.Along, towerGround[i] + t.Height);
            }

            supports[supports.Length - 1] = (line.HorizontalLength, topGround + CableCarLayout.PlatformHeight + CableCarLayout.Hanger);
            return new CableCarPath(line, supports, towerGround, baseGround, topGround, altitude(exit.x, exit.y));
        }

        public CableCarLine Line { get; }

        public CableCarType Type => Line.Type;

        /// <summary>Saddles in order: base station, towers, top station (distance along, rope altitude).</summary>
        public IReadOnlyList<(float Along, float Saddle)> Supports { get; }

        /// <summary>Ground altitude under each tower.</summary>
        public IReadOnlyList<float> TowerGround { get; }

        public float BaseGroundAltitude { get; }

        public float TopGroundAltitude { get; }

        /// <summary>Ground altitude at the top station's exit (the summit rule reads it).</summary>
        public float TopExitAltitude { get; }

        public float BasePlatformAltitude => BaseGroundAltitude + CableCarLayout.PlatformHeight;

        public float TopPlatformAltitude => TopGroundAltitude + CableCarLayout.PlatformHeight;

        /// <summary>Length of the cabin path from platform to platform (m).</summary>
        public double Length { get; }

        /// <summary>Track rope altitude at horizontal distance <paramref name="along"/>.</summary>
        public float RopeAt(float along)
        {
            var s = Supports;
            along = math.clamp(along, 0f, Line.HorizontalLength);
            for (var k = 0; k < s.Count - 1; k++)
            {
                if (along <= s[k + 1].Along || k == s.Count - 2)
                {
                    var span = s[k + 1].Along - s[k].Along;
                    var t = span > 0f ? (along - s[k].Along) / span : 0f;
                    return CableCarSpan.Rope(s[k].Saddle, s[k + 1].Saddle, span, t);
                }
            }

            return s[s.Count - 1].Saddle;
        }

        /// <summary>Cabin floor altitude at horizontal distance <paramref name="along"/>.</summary>
        public float FloorAt(float along) => RopeAt(along) - CableCarLayout.Hanger;

        /// <summary>Horizontal distance along the line of the point <paramref name="s"/> metres along the cabin path.</summary>
        public float AlongAt(double s)
        {
            if (s <= 0.0)
            {
                return 0f;
            }

            if (s >= Length)
            {
                return Line.HorizontalLength;
            }

            var lo = 0;
            var hi = _arc.Length - 1;
            while (hi - lo > 1)
            {
                var mid = (lo + hi) >> 1;
                if (_arc[mid] <= s)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }

            var f = (s - _arc[lo]) / math.max(_arc[hi] - _arc[lo], 1e-9);
            return (float)((lo + f) * _tableStep);
        }

        /// <summary>Cabin path length from the base platform to horizontal distance <paramref name="along"/>.</summary>
        public double ArcAt(float along)
        {
            var x = math.clamp(along, 0f, Line.HorizontalLength) / _tableStep;
            var i = math.min((int)x, _arc.Length - 2);
            return _arc[i] + (_arc[i + 1] - _arc[i]) * (x - i);
        }

        /// <summary>Map position (x, altitude, z) of a cabin floor <paramref name="s"/> m along the path on track <paramref name="side"/>.</summary>
        public float3 Position(double s, float side)
        {
            var along = AlongAt(s);
            var p = Line.TrackPoint(side, along);
            return new float3(p.x, FloorAt(along), p.y);
        }

        /// <summary>Steepest gradient of the cabin path over <see cref="CableCarLayout.GradientBaseline"/> m (degrees).</summary>
        public float SteepestGradientDeg()
        {
            var steepest = 0f;
            const float w = CableCarLayout.GradientBaseline;
            for (var a = 0f; a + w <= Line.HorizontalLength + 1e-3f; a += 1f)
            {
                steepest = math.max(steepest, math.degrees(math.atan(math.abs(FloorAt(a + w) - FloorAt(a)) / w)));
            }

            return steepest;
        }

        /// <summary>Longest horizontal distance between two neighbouring supports (m).</summary>
        public float LongestSpan()
        {
            var longest = 0f;
            for (var k = 0; k < Supports.Count - 1; k++)
            {
                longest = math.max(longest, Supports[k + 1].Along - Supports[k].Along);
            }

            return longest;
        }

        /// <summary>The line's figures at <paramref name="speed"/> m/s.</summary>
        public CableCarFigures Figures(float speed) =>
            new CableCarFigures(Type, (float)Length, Line.HorizontalLength, TopPlatformAltitude - BasePlatformAltitude, SteepestGradientDeg(),
                Line.Towers.Count, LongestSpan(), TopExitAltitude, speed);
    }
}

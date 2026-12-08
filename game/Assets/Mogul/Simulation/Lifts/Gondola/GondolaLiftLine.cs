using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Gondola
{
    /// <summary>
    /// A gondola line (gondola design §2, gondola-operation "Runs on a given line"): the shared
    /// <see cref="CableLiftLine"/> with towers of 8–40 m and an optional mid-station on the straight line. Towers must
    /// stand clear of the two terminals and of the mid-station hall.
    /// </summary>
    public sealed class GondolaLiftLine : CableLiftLine
    {
        public GondolaLiftLine(string typeId, float2 baseGround, float2 topGround, IReadOnlyList<ChairTower> towers, float midStationAlong = float.NaN)
            : base(typeId, baseGround, topGround, towers, GondolaLiftCatalogue.MinTowerHeight, GondolaLiftCatalogue.MaxTowerHeight)
        {
            MidStationAlong = midStationAlong;
        }

        public GondolaLiftType Type => GondolaLiftCatalogue.Get(TypeId);

        /// <summary>Horizontal distance of the mid-station centre from the base wheel (m); NaN without one.</summary>
        public float MidStationAlong { get; }

        public bool HasMidStation => !float.IsNaN(MidStationAlong);

        /// <summary>2, or 3 with a mid-station.</summary>
        public int StationCount => HasMidStation ? 3 : 2;

        /// <summary>The mid-station's ground point on the map (its centre), or the base ground without one.</summary>
        public float2 MidStationGround => HasMidStation ? Frame.ToMap(new float2(0f, MidStationAlong)) : BaseGround;

        /// <summary>Ground point of station <paramref name="station"/> (0 base, then mid-station, last the top).</summary>
        public float2 StationGround(int station) =>
            station == 0 ? BaseGround : station == StationCount - 1 ? TopGround : MidStationGround;

        /// <summary>Distance along the line of station <paramref name="station"/>.</summary>
        public float StationAlong(int station) =>
            station == 0 ? 0f : station == StationCount - 1 ? HorizontalLength : MidStationAlong;

        protected override bool IsKnownType(out string error)
        {
            error = GondolaLiftCatalogue.TryGet(TypeId, out _) ? null : $"Unknown gondola type '{TypeId}'.";
            return error == null;
        }

        protected override bool CheckLine(out string error)
        {
            const float clear = GondolaTrackLayout.TerminalLength + 1f;
            const float midClear = GondolaTrackLayout.MidHalfLength + 1f;
            if (HorizontalLength < 2f * clear)
            {
                error = "The line is shorter than its two stations.";
                return false;
            }

            if (HasMidStation && (MidStationAlong < clear + midClear || MidStationAlong > HorizontalLength - clear - midClear))
            {
                error = "The mid-station is too close to an end station.";
                return false;
            }

            foreach (var tower in Towers)
            {
                if (tower.DistanceAlong < clear || tower.DistanceAlong > HorizontalLength - clear
                    || (HasMidStation && math.abs(tower.DistanceAlong - MidStationAlong) < midClear))
                {
                    error = $"The tower at {tower.DistanceAlong:0} m stands in a station.";
                    return false;
                }
            }

            error = null;
            return true;
        }
    }

    /// <summary>The fixed lengths of a gondola's station track (gondola design §2).</summary>
    public static class GondolaTrackLayout
    {
        /// <summary>Unloading zone, and separately boarding zone, at station speed (m).</summary>
        public const float SlowZone = 8f;

        /// <summary>Slow-down or speed-up ramp: 6 m/s to 0.3 m/s at 1.0 m/s² needs about 18 m.</summary>
        public const float RampLength = 18f;

        /// <summary>Wheel tangent to the detach/attach point of a terminal (m).</summary>
        public const float TerminalLength = SlowZone + RampLength;

        /// <summary>Half the mid-station rail: unloading or boarding zone and a ramp (m).</summary>
        public const float MidHalfLength = SlowZone + RampLength;

        /// <summary>Where riders get off after the start of an unloading zone, and board before the end of a boarding zone (m).</summary>
        public const float StationMark = 2f;

        /// <summary>Doors open this far into a slow stretch and close this far before its end (m).</summary>
        public const float DoorMargin = 0.5f;
    }

    /// <summary>
    /// The cable of a gondola line (gondola design §2): a <see cref="CableLoopPath"/> through both bullwheels at
    /// <see cref="GondolaLiftCatalogue.StationCableHeight"/> above their ground, level through each terminal to the
    /// detach point 26 m out, level through the mid-station hall, and over every tower with 1.5 % sag per span. One loop
    /// through the mid-station: the drive at the base, the return at the top.
    /// </summary>
    public sealed class GondolaCablePath
    {
        public const float SagFraction = 0.015f;

        private readonly int[] _towerSupport;

        private GondolaCablePath(GondolaLiftLine line, CableLoopPath loop, (float Along, float Altitude)[] supports, float[] towerGround, int[] towerSupport,
            (double, double)[] stations, float midGround)
        {
            Line = line;
            Type = line.Type;
            Loop = loop;
            Supports = supports;
            TowerGround = towerGround;
            _towerSupport = towerSupport;
            TrackStations = stations;
            MidGroundAltitude = midGround;
            var bad = new List<int>();
            for (var i = 0; i < line.Towers.Count; i++)
            {
                var bend = CableLiftLine.Bend(supports, towerSupport[i], SagFraction);
                var head = line.Towers[i].Head;
                if ((head == ChairTowerHead.Support && bend > 1e-4f) || (head == ChairTowerHead.Compression && bend < -1e-4f))
                {
                    bad.Add(i);
                }
            }

            HeadMismatches = bad.ToArray();
        }

        public GondolaLiftLine Line { get; }

        public GondolaLiftType Type { get; }

        public CableLoopPath Loop { get; }

        /// <summary>(distance along, cable altitude): base wheel, base exit, towers and mid-station entry/exit in order, top entry, top wheel.</summary>
        public IReadOnlyList<(float Along, float Altitude)> Supports { get; }

        public IReadOnlyList<float> TowerGround { get; }

        public IReadOnlyList<int> HeadMismatches { get; }

        /// <summary>The slow stretch of every station segment in loop order for the station track (base first, wrapping).</summary>
        public IReadOnlyList<(double SlowStart, double SlowEnd)> TrackStations { get; }

        public float Radius => Type.Gauge * 0.5f;

        public float BaseGroundAltitude => Supports[0].Altitude - GondolaLiftCatalogue.StationCableHeight;

        public float TopGroundAltitude => Supports[Supports.Count - 1].Altitude - GondolaLiftCatalogue.StationCableHeight;

        /// <summary>Ground altitude at the mid-station (NaN without one).</summary>
        public float MidGroundAltitude { get; }

        /// <summary>Index of tower <paramref name="tower"/> in <see cref="Supports"/>.</summary>
        public int SupportOfTower(int tower) => _towerSupport[tower];

        public static GondolaCablePath Build(GondolaLiftLine line, HeightField terrain)
        {
            if (!line.IsWellFormed(out var error))
            {
                throw new ArgumentException(error, nameof(line));
            }

            const float terminal = GondolaTrackLayout.TerminalLength;
            const float half = GondolaTrackLayout.MidHalfLength;
            const float height = GondolaLiftCatalogue.StationCableHeight;
            var radius = line.Type.Gauge * 0.5f;
            var core = line.Supports(terrain, height, out var ground);
            var supports = new List<(float Along, float Altitude)> { core[0], (terminal, core[0].Altitude) };
            var flat = new List<bool> { true };
            var towerSupport = new int[line.Towers.Count];
            var midGround = float.NaN;
            var midDone = !line.HasMidStation;
            for (var i = 0; i < line.Towers.Count; i++)
            {
                if (!midDone && line.Towers[i].DistanceAlong > line.MidStationAlong)
                {
                    AddMid();
                }

                flat.Add(false);
                towerSupport[i] = supports.Count;
                supports.Add(core[i + 1]);
            }

            if (!midDone)
            {
                AddMid();
            }

            var top = core[core.Length - 1];
            flat.Add(false);
            supports.Add((top.Along - terminal, top.Altitude));
            flat.Add(true);
            supports.Add(top);

            var sag = new float[supports.Count - 1];
            for (var i = 0; i < sag.Length; i++)
            {
                sag[i] = flat[i] ? 0f : SagFraction;
            }

            var builder = new CableLoopBuilder(line.Frame);
            builder.Side(radius, supports, true, SagFraction, sag);
            builder.EndUpSide();
            builder.HalfWheel(top.Along, top.Altitude, radius, 0f);
            builder.EndTopWheel();
            builder.Side(-radius, supports, false, SagFraction, sag);
            builder.EndDownSide();
            builder.HalfWheel(0f, core[0].Altitude, radius, math.PI);
            var loop = builder.Build();

            const double slow = GondolaTrackLayout.SlowZone;
            var stations = new List<(double, double)> { (loop.DownEnd - slow, slow) };
            if (line.HasMidStation)
            {
                var frame = line.Frame;
                var mid = line.MidStationAlong;
                stations.Add((ArcAt(loop, frame, mid - slow, true), ArcAt(loop, frame, mid + slow, true)));
                stations.Add((loop.UpEnd - slow, loop.TopWheelEnd + slow));
                stations.Add((ArcAt(loop, frame, mid + slow, false), ArcAt(loop, frame, mid - slow, false)));
            }
            else
            {
                stations.Add((loop.UpEnd - slow, loop.TopWheelEnd + slow));
            }

            return new GondolaCablePath(line, loop, supports.ToArray(), ground, towerSupport, stations.ToArray(), midGround);

            void AddMid()
            {
                midDone = true;
                var at = line.MidStationGround;
                midGround = terrain.AltitudeAt(at.x, at.y);
                var altitude = midGround + height;
                flat.Add(false);
                supports.Add((line.MidStationAlong - half, altitude));
                flat.Add(true);
                supports.Add((line.MidStationAlong + half, altitude));
            }
        }

        /// <summary>
        /// The loop arc length where the up side (<paramref name="up"/>) or the down side passes the distance
        /// <paramref name="along"/> on the line: a binary search over the samples of that side, then a lerp.
        /// </summary>
        public static double ArcAt(CableLoopPath loop, LineFrame frame, double along, bool up)
        {
            int lo = 0, hi = loop.SampleCount - 1;
            // Find the sample range of the side.
            int first = -1, last = -1;
            for (var i = 0; i < loop.SampleCount; i++)
            {
                var s = loop.ArcLengthAt(i);
                var inSide = up ? s <= loop.UpEnd : s >= loop.TopWheelEnd && s <= loop.DownEnd;
                if (inSide)
                {
                    if (first < 0)
                    {
                        first = i;
                    }

                    last = i;
                }
            }

            lo = first;
            hi = last;
            double Along(int i)
            {
                var p = loop.SampleAt(i);
                var a = frame.ToLocal(new float2(p.x, p.z)).y;
                return up ? a : -a;
            }

            var target = up ? along : -along;
            while (hi - lo > 1)
            {
                var m = (lo + hi) / 2;
                if (Along(m) < target)
                {
                    lo = m;
                }
                else
                {
                    hi = m;
                }
            }

            var a0 = Along(lo);
            var a1 = Along(hi);
            var t = a1 - a0 > 1e-9 ? math.clamp((target - a0) / (a1 - a0), 0.0, 1.0) : 0.0;
            return loop.ArcLengthAt(lo) + (loop.ArcLengthAt(hi) - loop.ArcLengthAt(lo)) * t;
        }
    }
}

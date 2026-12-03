using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Chair
{
    /// <summary>How a tower head holds the cable (chair-lift-models): resting on the sheaves, or held down under them.</summary>
    public enum ChairTowerHead : byte
    {
        Support,
        Compression,
    }

    /// <summary>One tower on a chairlift line: horizontal distance from the base wheel, ground-to-cable height, head.</summary>
    public readonly struct ChairTower
    {
        public const int MinHeight = 6;
        public const int MaxHeight = 20;

        public ChairTower(float distanceAlong, int height, ChairTowerHead head = ChairTowerHead.Support)
        {
            DistanceAlong = distanceAlong;
            Height = height;
            Head = head;
        }

        public float DistanceAlong { get; }

        /// <summary>Ground to cable (m), 6–20 in whole metres.</summary>
        public int Height { get; }

        public ChairTowerHead Head { get; }
    }

    /// <summary>
    /// A chairlift line as the later line solver will produce it (design §3): the type, the base and top station
    /// ground points on the map (the bullwheel axes) and the towers between them. Same line frame as tow lifts:
    /// +Z up the line, the up cable at x = +gauge/2.
    /// </summary>
    public sealed class ChairLiftLine
    {
        public ChairLiftLine(string typeId, float2 baseGround, float2 topGround, IReadOnlyList<ChairTower> towers)
        {
            TypeId = typeId;
            BaseGround = baseGround;
            TopGround = topGround;
            Towers = towers ?? Array.Empty<ChairTower>();
        }

        public string TypeId { get; }

        public ChairLiftType Type => ChairLiftCatalogue.Get(TypeId);

        public float2 BaseGround { get; }

        public float2 TopGround { get; }

        /// <summary>Towers in order up the line.</summary>
        public IReadOnlyList<ChairTower> Towers { get; }

        public LineFrame Frame => new LineFrame(BaseGround, TopGround);

        public float HorizontalLength => math.distance(BaseGround, TopGround);

        /// <summary>Whether the line can be built into a cable path: a known type, towers 6–20 m inside the line, in order.</summary>
        public bool IsWellFormed(out string error)
        {
            if (!ChairLiftCatalogue.TryGet(TypeId, out _))
            {
                error = $"Unknown chairlift type '{TypeId}'.";
                return false;
            }

            if (HorizontalLength < 1f)
            {
                error = "The stations are on the same spot.";
                return false;
            }

            var previous = 0f;
            for (var i = 0; i < Towers.Count; i++)
            {
                var tower = Towers[i];
                if (tower.Height < ChairTower.MinHeight || tower.Height > ChairTower.MaxHeight)
                {
                    error = $"Tower {i + 1} is {tower.Height} m; towers are {ChairTower.MinHeight}–{ChairTower.MaxHeight} m.";
                    return false;
                }

                if (tower.DistanceAlong <= previous || tower.DistanceAlong >= HorizontalLength)
                {
                    error = $"Tower {i + 1} at {tower.DistanceAlong} m is not between its neighbours.";
                    return false;
                }

                previous = tower.DistanceAlong;
            }

            error = null;
            return true;
        }
    }

    /// <summary>
    /// The cable of a chairlift line (design §3): a <see cref="CableLoopPath"/> through the station wheels at
    /// <see cref="ChairLiftCatalogue.StationCableHeight"/> above their ground and every tower's sheaves at its
    /// height, with 1.5% sag per span, plus the load line (3 m past the base wheel) and the unload point (4 m before
    /// the top wheel) and a debug list of towers whose head does not suit the bend of the cable there.
    /// </summary>
    public sealed class ChairCablePath
    {
        public const float SagFraction = 0.015f;
        public const float LoadLineAfterWheel = 3f;
        public const float UnloadBeforeWheel = 4f;

        private ChairCablePath(ChairLiftLine line, ChairLiftType type, CableLoopPath loop, (float Along, float Altitude)[] supports,
            float[] towerGround, int[] badHeads)
        {
            Line = line;
            Type = type;
            Loop = loop;
            Supports = supports;
            TowerGround = towerGround;
            HeadMismatches = badHeads;
        }

        public ChairLiftLine Line { get; }

        public ChairLiftType Type { get; }

        public CableLoopPath Loop { get; }

        /// <summary>(distance along, cable altitude) of the base wheel, every tower and the top wheel.</summary>
        public IReadOnlyList<(float Along, float Altitude)> Supports { get; }

        /// <summary>Ground altitude at each tower.</summary>
        public IReadOnlyList<float> TowerGround { get; }

        /// <summary>Towers (indices) with a support head where the cable bends upward or a compression head where it bends down.</summary>
        public IReadOnlyList<int> HeadMismatches { get; }

        public float Radius => Type.Gauge * 0.5f;

        public float BaseGroundAltitude => Supports[0].Altitude - ChairLiftCatalogue.StationCableHeight;

        public float TopGroundAltitude => Supports[Supports.Count - 1].Altitude - ChairLiftCatalogue.StationCableHeight;

        /// <summary>Arc length of the load line on the up side.</summary>
        public double LoadLine => LoadLineAfterWheel;

        /// <summary>Arc length of the unloading point at the top edge of the ramp.</summary>
        public double UnloadPoint => Loop.UpEnd - UnloadBeforeWheel;

        /// <summary>Builds the cable path; refuses a line that is not well formed.</summary>
        public static ChairCablePath Build(ChairLiftLine line, HeightField terrain)
        {
            if (!line.IsWellFormed(out var error))
            {
                throw new ArgumentException(error, nameof(line));
            }

            var type = line.Type;
            var frame = line.Frame;
            var length = line.HorizontalLength;
            var supports = new (float Along, float Altitude)[line.Towers.Count + 2];
            var ground = new float[line.Towers.Count];
            supports[0] = (0f, terrain.AltitudeAt(line.BaseGround.x, line.BaseGround.y) + ChairLiftCatalogue.StationCableHeight);
            for (var i = 0; i < line.Towers.Count; i++)
            {
                var tower = line.Towers[i];
                var at = frame.ToMap(new float2(0f, tower.DistanceAlong));
                ground[i] = terrain.AltitudeAt(at.x, at.y);
                supports[i + 1] = (tower.DistanceAlong, ground[i] + tower.Height);
            }

            supports[supports.Length - 1] = (length, terrain.AltitudeAt(line.TopGround.x, line.TopGround.y) + ChairLiftCatalogue.StationCableHeight);
            var loop = CableLoopBuilder.Loop(frame, supports, type.Gauge * 0.5f, SagFraction);

            var bad = new List<int>();
            for (var i = 0; i < line.Towers.Count; i++)
            {
                var bend = Bend(supports, i + 1);
                var head = line.Towers[i].Head;
                if ((head == ChairTowerHead.Support && bend > 1e-4f) || (head == ChairTowerHead.Compression && bend < -1e-4f))
                {
                    bad.Add(i);
                }
            }

            return new ChairCablePath(line, type, loop, supports, ground, bad.ToArray());
        }

        /// <summary>
        /// Change of cable slope over support <paramref name="k"/>: the outgoing span's slope at its start minus the
        /// incoming span's slope at its end, sag included. Positive is an upward bend (the cable would lift off a support head).
        /// </summary>
        public static float Bend(IReadOnlyList<(float Along, float Altitude)> supports, int k)
        {
            var (da, ca) = supports[k - 1];
            var (db, cb) = supports[k];
            var (dc, cc) = supports[k + 1];
            var incoming = (cb - ca) / (db - da) + 4f * SagFraction;
            var outgoing = (cc - cb) / (dc - db) - 4f * SagFraction;
            return outgoing - incoming;
        }

        /// <summary>Cable altitude on the up side at horizontal distance <paramref name="along"/>.</summary>
        public float CableAltitudeAt(float along)
        {
            for (var i = 0; i < Supports.Count - 1; i++)
            {
                var (da, ca) = Supports[i];
                var (db, cb) = Supports[i + 1];
                if (along <= db || i == Supports.Count - 2)
                {
                    var span = db - da;
                    var t = math.saturate((along - da) / span);
                    return ca + (cb - ca) * t - SagFraction * 4f * span * t * (1f - t);
                }
            }

            return Supports[0].Altitude;
        }
    }

    /// <summary>The derived figures of a chairlift line (chair-lift-catalogue "Derived line figures").</summary>
    public readonly struct ChairLineFigures
    {
        public ChairLineFigures(ChairCablePath path, float speed)
        {
            var supports = path.Supports;
            var rise = supports[supports.Count - 1].Altitude - supports[0].Altitude;
            var horizontal = path.Line.HorizontalLength;
            Length = math.sqrt(horizontal * horizontal + rise * rise);
            Rise = rise;
            AverageGradientDeg = math.degrees(math.atan2(rise, horizontal));
            var steepest = 0f;
            for (var i = 0; i < supports.Count - 1; i++)
            {
                var span = supports[i + 1].Along - supports[i].Along;
                var slope = math.abs(supports[i + 1].Altitude - supports[i].Altitude) / span + 4f * ChairCablePath.SagFraction;
                steepest = math.max(steepest, math.degrees(math.atan(slope)));
            }

            SteepestGradientDeg = steepest;
            Towers = path.Line.Towers.Count;
            var ring = new CarrierRing(path.Loop.Length, path.Type.NominalSpacing);
            Chairs = ring.Count;
            Capacity = ChairLiftFigures.Capacity(path.Type, speed, (float)ring.Spacing);
            RideTimeSeconds = ChairLiftFigures.RideTimeSeconds(Length, speed);
        }

        /// <summary>Between the bullwheel centres, along the slope (m).</summary>
        public float Length { get; }

        public float Rise { get; }

        public float AverageGradientDeg { get; }

        /// <summary>Steepest cable slope over any span, sag included.</summary>
        public float SteepestGradientDeg { get; }

        public int Towers { get; }

        public int Chairs { get; }

        public float Capacity { get; }

        public float RideTimeSeconds { get; }
    }
}

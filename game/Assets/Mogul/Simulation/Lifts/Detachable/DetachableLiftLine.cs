using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Detachable
{
    /// <summary>
    /// A detachable chairlift line (design §3): the shared <see cref="CableLiftLine"/> with towers of 6–25 m, which
    /// must stand clear of the two terminals (beyond <see cref="DetachableTrack.TerminalLength"/> from each wheel).
    /// </summary>
    public sealed class DetachableLiftLine : CableLiftLine
    {
        public DetachableLiftLine(string typeId, float2 baseGround, float2 topGround, IReadOnlyList<ChairTower> towers)
            : base(typeId, baseGround, topGround, towers, DetachableLiftCatalogue.MinTowerHeight, DetachableLiftCatalogue.MaxTowerHeight)
        {
        }

        public DetachableLiftType Type => DetachableLiftCatalogue.Get(TypeId);

        protected override bool IsKnownType(out string error)
        {
            error = DetachableLiftCatalogue.TryGet(TypeId, out _) ? null : $"Unknown detachable chairlift type '{TypeId}'.";
            return error == null;
        }

        protected override bool CheckLine(out string error)
        {
            const float clear = DetachableTrack.TerminalLength + 1f;
            if (HorizontalLength < 2f * clear)
            {
                error = "The line is shorter than its two terminals.";
                return false;
            }

            foreach (var tower in Towers)
            {
                if (tower.DistanceAlong < clear || tower.DistanceAlong > HorizontalLength - clear)
                {
                    error = $"The tower at {tower.DistanceAlong:0} m stands in a terminal.";
                    return false;
                }
            }

            error = null;
            return true;
        }
    }

    /// <summary>
    /// The cable of a detachable line (design §2–3): a <see cref="CableLoopPath"/> through both bullwheels at
    /// <see cref="DetachableLiftCatalogue.StationCableHeight"/> above their ground, level through each terminal to the
    /// attach/detach point 16 m out (a terminal sheave there), then over every tower with 1.5% sag per span.
    /// Supports are base wheel, base terminal exit, the towers, top terminal entry, top wheel.
    /// </summary>
    public sealed class DetachableCablePath
    {
        public const float SagFraction = 0.015f;

        /// <summary>Index of the first tower in <see cref="Supports"/>.</summary>
        public const int FirstTower = 2;

        private DetachableCablePath(DetachableLiftLine line, CableLoopPath loop, (float Along, float Altitude)[] supports, float[] towerGround, int[] badHeads)
        {
            Line = line;
            Type = line.Type;
            Loop = loop;
            Supports = supports;
            TowerGround = towerGround;
            HeadMismatches = badHeads;
        }

        public DetachableLiftLine Line { get; }

        public DetachableLiftType Type { get; }

        public CableLoopPath Loop { get; }

        /// <summary>(distance along, cable altitude): base wheel, base terminal exit, every tower, top terminal entry, top wheel.</summary>
        public IReadOnlyList<(float Along, float Altitude)> Supports { get; }

        public IReadOnlyList<float> TowerGround { get; }

        /// <summary>Towers whose head does not suit the bend of the cable over them.</summary>
        public IReadOnlyList<int> HeadMismatches { get; }

        public float Radius => Type.Gauge * 0.5f;

        public float BaseGroundAltitude => Supports[0].Altitude - DetachableLiftCatalogue.StationCableHeight;

        public float TopGroundAltitude => Supports[Supports.Count - 1].Altitude - DetachableLiftCatalogue.StationCableHeight;

        public static DetachableCablePath Build(DetachableLiftLine line, HeightField terrain)
        {
            if (!line.IsWellFormed(out var error))
            {
                throw new ArgumentException(error, nameof(line));
            }

            var radius = line.Type.Gauge * 0.5f;
            var core = line.Supports(terrain, DetachableLiftCatalogue.StationCableHeight, out var ground);
            var supports = new (float Along, float Altitude)[core.Length + 2];
            supports[0] = core[0];
            supports[1] = (DetachableTrack.TerminalLength, core[0].Altitude);
            for (var i = 1; i < core.Length - 1; i++)
            {
                supports[i + 1] = core[i];
            }

            var top = core[core.Length - 1];
            supports[supports.Length - 2] = (top.Along - DetachableTrack.TerminalLength, top.Altitude);
            supports[supports.Length - 1] = top;

            // Level, taut terminals; the line spans sag.
            var sag = new float[supports.Length - 1];
            for (var i = 0; i < sag.Length; i++)
            {
                sag[i] = i == 0 || i == sag.Length - 1 ? 0f : SagFraction;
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
            return new DetachableCablePath(line, loop, supports, ground, line.HeadMismatches(supports, SagFraction, FirstTower));
        }
    }
}

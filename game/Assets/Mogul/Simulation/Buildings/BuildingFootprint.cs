using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Unity.Mathematics;

namespace Mogul.Simulation.Buildings
{
    /// <summary>
    /// A built building's footprint on the map: centre, yaw (clockwise from above) and size (width along the local X,
    /// depth along the local Z). Shared by apartments and service buildings so each overlap check sees both
    /// (game-play-build-service-buildings design §3).
    /// </summary>
    public readonly struct BuildingFootprint
    {
        /// <summary>Footprints that overlap by no more than this (metres) only touch.</summary>
        public const float TouchToleranceM = 0.01f;

        public BuildingFootprint(float2 centre, float yawDegrees, float2 sizeM)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            SizeM = sizeM;
        }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public float2 SizeM { get; }

        /// <summary>Separating-axis test on the two rotated rectangles (4 axes); touching edges do not overlap.</summary>
        public bool Overlaps(in BuildingFootprint other)
        {
            math.sincos(math.radians(YawDegrees), out var sa, out var ca);
            math.sincos(math.radians(other.YawDegrees), out var sb, out var cb);
            // Local X and Z axes in world space (see ApartmentPlacement.ToWorld).
            var ax = new float2(ca, -sa);
            var az = new float2(sa, ca);
            var bx = new float2(cb, -sb);
            var bz = new float2(sb, cb);
            var ha = SizeM * 0.5f;
            var hb = other.SizeM * 0.5f;
            var d = other.Centre - Centre;
            return Overlap(ax, d, ha, hb, ax, az, bx, bz) && Overlap(az, d, ha, hb, ax, az, bx, bz)
                && Overlap(bx, d, ha, hb, ax, az, bx, bz) && Overlap(bz, d, ha, hb, ax, az, bx, bz);
        }

        private static bool Overlap(float2 axis, float2 d, float2 ha, float2 hb, float2 ax, float2 az, float2 bx, float2 bz)
        {
            var ra = ha.x * math.abs(math.dot(ax, axis)) + ha.y * math.abs(math.dot(az, axis));
            var rb = hb.x * math.abs(math.dot(bx, axis)) + hb.y * math.abs(math.dot(bz, axis));
            return math.abs(math.dot(d, axis)) < ra + rb - TouchToleranceM;
        }

        /// <summary>True when the footprint overlaps any of <paramref name="others"/> (null: none).</summary>
        public bool OverlapsAny(IReadOnlyList<BuildingFootprint> others)
        {
            if (others == null)
            {
                return false;
            }

            for (var i = 0; i < others.Count; i++)
            {
                if (Overlaps(others[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when a map point lies inside the rectangle (edges included).</summary>
        public bool Contains(float2 point)
        {
            math.sincos(math.radians(YawDegrees), out var s, out var c);
            var d = point - Centre;
            var half = SizeM * 0.5f;
            return math.abs(d.x * c - d.y * s) <= half.x && math.abs(d.x * s + d.y * c) <= half.y;
        }

        /// <summary>The axis-aligned box around the rectangle, for grid queries.</summary>
        public void Bounds(out float2 min, out float2 max)
        {
            math.sincos(math.radians(YawDegrees), out var s, out var c);
            var half = SizeM * 0.5f;
            var extent = new float2(half.x * math.abs(c) + half.y * math.abs(s), half.x * math.abs(s) + half.y * math.abs(c));
            min = Centre - extent;
            max = Centre + extent;
        }

        /// <summary>The trees (ascending indices) whose trunk points lie inside the footprint, skipping <paramref name="removedTrees"/>.</summary>
        public int[] TreesInside(TreeGridIndex trees, ICollection<int> removedTrees = null)
        {
            if (trees == null || trees.Count == 0)
            {
                return Array.Empty<int>();
            }

            Bounds(out var min, out var max);
            var candidates = new List<int>();
            trees.Query(min, max, candidates);
            var inside = new List<int>();
            foreach (var i in candidates)
            {
                if ((removedTrees == null || !removedTrees.Contains(i)) && Contains(trees.Position(i)))
                {
                    inside.Add(i);
                }
            }

            inside.Sort();
            return inside.ToArray();
        }
    }
}

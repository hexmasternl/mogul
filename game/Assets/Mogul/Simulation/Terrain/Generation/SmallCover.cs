using System;
using System.Collections.Generic;
using System.IO;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>The small-cover models (art/blender/nature/small_cover.py), in prefab order.</summary>
    public enum SmallCoverKind : byte
    {
        ShrubPine = 0,
        ShrubJuniper = 1,
        ShrubRose = 2,
        LogA = 3,
        LogB = 4,
    }

    /// <summary>
    /// One shrub or fallen log (game-art-detail-nature design D5): decoration bound to a host tree or rock, never a
    /// terrain tree instance, never an obstacle, never saved. The host is stored by its map position, which is how the
    /// renderer matches removed cover (it already matches cleared trees and rocks by world position).
    /// </summary>
    public struct SmallCoverPlacement
    {
        public SmallCoverKind Kind;
        public float2 Position;
        public float Scale;
        public float RotationDegrees;
        public float2 Host;
        public bool HostIsRock;

        public bool IsShrub => Kind <= SmallCoverKind.ShrubRose;
    }

    /// <summary>The committed small-cover list (<c>SmallCover.bytes</c> next to <c>BaseHeights.bytes</c>).</summary>
    public static class SmallCoverCodec
    {
        private const uint Magic = 0x3143534D; // "MSC1"

        public static byte[] Write(IReadOnlyList<SmallCoverPlacement> items)
        {
            using var stream = new MemoryStream(8 + items.Count * 26);
            using var w = new BinaryWriter(stream);
            w.Write(Magic);
            w.Write(items.Count);
            foreach (var item in items)
            {
                w.Write((byte)item.Kind);
                w.Write(item.HostIsRock ? (byte)1 : (byte)0);
                w.Write(item.Position.x);
                w.Write(item.Position.y);
                w.Write(item.Scale);
                w.Write(item.RotationDegrees);
                w.Write(item.Host.x);
                w.Write(item.Host.y);
            }

            w.Flush();
            return stream.ToArray();
        }

        public static List<SmallCoverPlacement> Read(byte[] bytes)
        {
            var items = new List<SmallCoverPlacement>();
            if (bytes == null || bytes.Length < 8)
            {
                return items;
            }

            using var r = new BinaryReader(new MemoryStream(bytes));
            if (r.ReadUInt32() != Magic)
            {
                throw new InvalidDataException("not a small-cover list");
            }

            var count = r.ReadInt32();
            for (var i = 0; i < count; i++)
            {
                items.Add(new SmallCoverPlacement
                {
                    Kind = (SmallCoverKind)r.ReadByte(),
                    HostIsRock = r.ReadByte() != 0,
                    Position = new float2(r.ReadSingle(), r.ReadSingle()),
                    Scale = r.ReadSingle(),
                    RotationDegrees = r.ReadSingle(),
                    Host = new float2(r.ReadSingle(), r.ReadSingle()),
                });
            }

            return items;
        }
    }

    /// <summary>
    /// Which small cover is hidden (design D5), derived from the saved state, never saved itself: an item is hidden
    /// when its host was removed, or when any removed tree or rock lies within <see cref="ClearedRadius"/> of it.
    /// Built ground (slopes, buildings, lift corridors, flattened areas) always removes the cover inside it, so cover
    /// standing in or at the edge of built ground goes with it. Recomputed on load and on each removal, never per frame.
    /// </summary>
    public static class SmallCoverVisibility
    {
        /// <summary>A removed host matches within this distance (positions round-trip through the terrain tiles).</summary>
        public const float HostMatch = 0.25f;

        /// <summary>Small cover this close to any removed cover object goes with it.</summary>
        public const float ClearedRadius = 4f;

        public static bool[] Hidden(IReadOnlyList<SmallCoverPlacement> items, IEnumerable<float2> removedCover)
        {
            var hidden = new bool[items.Count];
            var removed = new PointGrid(8f);
            var any = false;
            foreach (var p in removedCover)
            {
                removed.Add(p);
                any = true;
            }

            if (!any)
            {
                return hidden;
            }

            for (var i = 0; i < items.Count; i++)
            {
                hidden[i] = removed.AnyWithin(items[i].Host, HostMatch) || removed.AnyWithin(items[i].Position, ClearedRadius);
            }

            return hidden;
        }
    }
}

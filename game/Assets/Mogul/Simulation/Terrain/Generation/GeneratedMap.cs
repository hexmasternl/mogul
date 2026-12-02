using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>Everything the generator produces, before the editor writes it to assets.</summary>
    public sealed class GeneratedMap
    {
        public GeneratedMap(BaseMapSettings settings, HeightField heights)
        {
            Settings = settings;
            Heights = heights;
            Regions = new MapRegions(settings);
            CliffMask = new float[heights.Heights.Length];
            RoadFootprint = new float[heights.Heights.Length];
            CorridorFootprint = new float[heights.Heights.Length];
        }

        public BaseMapSettings Settings { get; }

        public HeightField Heights { get; }

        public MapRegions Regions { get; }

        /// <summary>Per height sample, 0–1: how strongly rock bands were cut here.</summary>
        public float[] CliffMask { get; }

        /// <summary>Centre line of the easy corridor from the apron up to the treeline (world X/Z).</summary>
        public List<float2> Corridor { get; } = new List<float2>();

        /// <summary>The service road (first), its branch, and the walking paths.</summary>
        public List<TerrainTrack> Tracks { get; } = new List<TerrainTrack>();

        public List<ShackPlacement> Shacks { get; } = new List<ShackPlacement>();

        /// <summary>Places a walking path ends at that is not a shack: lookouts on the upper mountain.</summary>
        public List<float2> Viewpoints { get; } = new List<float2>();

        /// <summary>Per height sample, 0–1: how much the road (and its branch) shaped the ground here.</summary>
        public float[] RoadFootprint { get; }

        public float[] CorridorFootprint { get; }

        /// <summary>Per height sample: fall-line steepness in degrees over 30 m (pass 11).</summary>
        public float[] Steepness { get; private set; }

        /// <summary>
        /// Per height sample, four layer weights summing to 255 (pass 12): <see cref="SplatSnow"/>,
        /// <see cref="SplatRock"/>, <see cref="SplatMeadow"/>, <see cref="SplatPacked"/>.
        /// </summary>
        public byte[] Splat { get; private set; }

        public const int SplatSnow = 0;
        public const int SplatRock = 1;
        public const int SplatMeadow = 2;
        public const int SplatPacked = 3;

        public List<TreePlacement> Trees { get; } = new List<TreePlacement>();

        public List<RockPlacement> Rocks { get; } = new List<RockPlacement>();

        internal void SetSteepness(float[] steepness) => Steepness = steepness;

        internal void SetSplat(byte[] splat) => Splat = splat;

        /// <summary>Bilinear steepness from the grid; falls back to measuring the height field before pass 11.</summary>
        public float SteepnessAt(float x, float z)
        {
            if (Steepness == null)
            {
                return Heights.SteepnessAt(x, z);
            }

            var spacing = Heights.Spacing;
            var fx = math.clamp(x / spacing, 0f, Heights.SizeX - 1.0001f);
            var fz = math.clamp(z / spacing, 0f, Heights.SizeZ - 1.0001f);
            var x0 = (int)fx;
            var z0 = (int)fz;
            var tx = fx - x0;
            var tz = fz - z0;
            var i = z0 * Heights.SizeX + x0;
            var a = math.lerp(Steepness[i], Steepness[i + 1], tx);
            var b = math.lerp(Steepness[i + Heights.SizeX], Steepness[i + Heights.SizeX + 1], tx);
            return math.lerp(a, b, tz);
        }

        /// <summary>Messages from passes that could not fully meet their goal; the audit decides if it matters.</summary>
        public List<string> Warnings { get; } = new List<string>();

        /// <summary>Measurements from the passes, shown in the generator report.</summary>
        public List<string> Notes { get; } = new List<string>();
    }
}

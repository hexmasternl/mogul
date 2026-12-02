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
        }

        public BaseMapSettings Settings { get; }

        public HeightField Heights { get; }

        public MapRegions Regions { get; }

        /// <summary>Per height sample, 0–1: how strongly rock bands were cut here.</summary>
        public float[] CliffMask { get; }

        /// <summary>Centre line of the easy corridor from the apron up to the treeline (world X/Z).</summary>
        public List<float2> Corridor { get; } = new List<float2>();

        /// <summary>Messages from passes that could not fully meet their goal; the audit decides if it matters.</summary>
        public List<string> Warnings { get; } = new List<string>();

        /// <summary>Measurements from the passes, shown in the generator report.</summary>
        public List<string> Notes { get; } = new List<string>();
    }
}

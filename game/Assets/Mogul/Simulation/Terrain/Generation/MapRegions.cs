using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    public enum MapRegion : byte
    {
        Mountain = 0,
        Valley = 1,
        Apron = 2,
    }

    /// <summary>
    /// Where the valley floor, the apron and the mountain are. A pure function of the settings, so
    /// the committed map can be classified again later without storing a region raster.
    /// </summary>
    public sealed class MapRegions : IMapRegions
    {
        private readonly BaseMapSettings _settings;
        private readonly float _edgeNoiseOffset;

        public MapRegions(BaseMapSettings settings)
        {
            _settings = settings;
            var rng = TerrainNoise.Rng(settings.Seed, 101);
            _edgeNoiseOffset = rng.NextFloat(-5000f, 5000f);
        }

        /// <summary>Z of the line where the valley floor ends and the apron begins.</summary>
        public float ValleyEdgeZ(float x) =>
            _settings.ValleyDepth + _settings.ValleyEdgeWobble *
            noise.snoise(new float2(x / _settings.ValleyEdgeWavelength + _edgeNoiseOffset, 0.37f));

        /// <summary>Metres uphill from the valley edge (negative inside the valley).</summary>
        public float DistanceAboveValleyEdge(float x, float z) => z - ValleyEdgeZ(x);

        public bool InsideSideMargins(float x) =>
            x >= _settings.EdgeMargin && x <= _settings.MapSize - _settings.EdgeMargin;

        /// <summary>Distance to the nearest east or west edge of the valley/apron strip (negative outside it).</summary>
        public float DistanceInsideSideMargins(float x) =>
            math.min(x - _settings.EdgeMargin, _settings.MapSize - _settings.EdgeMargin - x);

        public MapRegion Classify(float x, float z)
        {
            if (!InsideSideMargins(x))
            {
                return MapRegion.Mountain;
            }

            var above = DistanceAboveValleyEdge(x, z);
            if (above < 0f)
            {
                return MapRegion.Valley;
            }

            return above < _settings.ApronDepth ? MapRegion.Apron : MapRegion.Mountain;
        }
    }
}

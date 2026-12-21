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

        /// <summary>The altitude profile of the map these regions belong to (from its settings).</summary>
        public MapProfile Profile => _settings.Profile;

        public MapRegions(BaseMapSettings settings)
        {
            _settings = settings;
            var rng = TerrainNoise.Rng(settings.Seed, 101);
            _edgeNoiseOffset = rng.NextFloat(-5000f, 5000f);
        }

        /// <summary>
        /// Z of the line where the valley floor ends and the apron begins, with the foot shift applied; the shift
        /// never takes the edge south of <c>FootValleyEdgeMinZ</c>, which keeps a valley-floor strip for the main road.
        /// </summary>
        public float ValleyEdgeZ(float x)
        {
            var unshifted = BaseValleyEdgeZ(x);
            return math.max(unshifted - FootShift(x), math.min(unshifted, _settings.FootValleyEdgeMinZ));
        }

        /// <summary>
        /// The valley edge before the foot reshaping moved it: the line the mountain is shaped from, so the
        /// upper mountain does not change with the foot settings.
        /// </summary>
        public float BaseValleyEdgeZ(float x) =>
            _settings.ValleyDepth + _settings.ValleyEdgeWobble *
            noise.snoise(new float2(x / _settings.ValleyEdgeWavelength + _edgeNoiseOffset, 0.37f));

        /// <summary>How far south the valley edge moves at <paramref name="x"/>: full across the band, eased out over its side blend.</summary>
        public float FootShift(float x) => _settings.FootValleyShift * FootWeight(x);

        /// <summary>1 across the foot band's width, easing to 0 over the side blend outside it.</summary>
        public float FootWeight(float x)
        {
            var blend = math.max(1e-3f, _settings.FootSideBlend);
            return math.smoothstep(_settings.FootMinX - blend, _settings.FootMinX, x) *
                   (1f - math.smoothstep(_settings.FootMaxX, _settings.FootMaxX + blend, x));
        }

        /// <summary>Metres uphill from the valley edge (negative inside the valley).</summary>
        public float DistanceAboveValleyEdge(float x, float z) => z - ValleyEdgeZ(x);

        /// <summary>Metres uphill from the unshifted valley edge (<see cref="BaseValleyEdgeZ"/>).</summary>
        public float DistanceAboveBaseValleyEdge(float x, float z) => z - BaseValleyEdgeZ(x);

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

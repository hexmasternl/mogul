using Mogul.Simulation.Grooming;
using UnityEngine;

namespace Mogul.Presentation.Slopes
{
    /// <summary>
    /// The slope surface looks as textures on the slope material (groomer-visuals): corduroy stripes across the
    /// strip's width and mogul bumps that are larger and denser at each level. Made in code once, tiled by the
    /// strip's UVs (u across 0–1, v along in metres); no geometry changes. Packed snow uses no texture.
    /// </summary>
    public static class SlopeSurfaceTextures
    {
        public static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        public static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        /// <summary>Corduroy stripe width (metres) and the mogul bump spacing per level (metres).</summary>
        public const float StripeM = 0.5f;
        public static readonly float[] BumpSpacingM = { 0f, 5f, 3.8f, 3.2f };

        private static Texture2D _corduroy;
        private static readonly Texture2D[] Moguls = new Texture2D[4];

        /// <summary>The texture of a look; null for packed snow.</summary>
        public static Texture2D TextureOf(SlopeSurface surface) => surface switch
        {
            SlopeSurface.Corduroy => _corduroy != null ? _corduroy : _corduroy = MakeCorduroy(),
            SlopeSurface.Moguls1 => Mogul(1),
            SlopeSurface.Moguls2 => Mogul(2),
            SlopeSurface.Moguls3 => Mogul(3),
            _ => null,
        };

        /// <summary>The tiling (x across, y along) for a strip of <paramref name="widthM"/> metres.</summary>
        public static Vector4 TilingOf(SlopeSurface surface, float widthM)
        {
            if (surface == SlopeSurface.Corduroy)
            {
                var stripes = Mathf.Max(1f, Mathf.Round(widthM / (StripeM * 2f)));
                return new Vector4(stripes, 1f / 8f, 0f, 0f);
            }

            var level = surface - SlopeSurface.Corduroy;
            if (level < 1 || level > 3)
            {
                return new Vector4(1f, 1f, 0f, 0f);
            }

            var spacing = BumpSpacingM[level];
            return new Vector4(Mathf.Max(1f, widthM / spacing), 1f / spacing, 0f, 0f);
        }

        /// <summary>How strong a mogul level's bump shading is (0 for none); grows with the level.</summary>
        public static float BumpContrast(int level) => level <= 0 ? 0f : 0.1f + 0.07f * level;

        private static Texture2D Mogul(int level)
        {
            if (Moguls[level] == null)
            {
                Moguls[level] = MakeMoguls(level);
            }

            return Moguls[level];
        }

        private static Texture2D MakeCorduroy()
        {
            const int size = 32;
            var tex = new Texture2D(size, 4, TextureFormat.RGBA32, false) { name = "Slope corduroy", wrapMode = TextureWrapMode.Repeat };
            for (var x = 0; x < size; x++)
            {
                var shade = 0.88f + 0.12f * Mathf.Cos(x / (float)size * 2f * Mathf.PI);
                for (var y = 0; y < 4; y++)
                {
                    tex.SetPixel(x, y, new Color(shade, shade, Mathf.Min(1f, shade + 0.02f), 1f));
                }
            }

            tex.Apply(false, true);
            return tex;
        }

        /// <summary>One bump per tile, lit from one side, offset per row so the pattern does not look like a grid.</summary>
        private static Texture2D MakeMoguls(int level)
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Slope moguls " + level, wrapMode = TextureWrapMode.Repeat };
            var contrast = BumpContrast(level);
            var radius = 0.32f + 0.05f * level;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = x / (float)size - 0.5f;
                    var v = y / (float)size - 0.5f;
                    var d = Mathf.Sqrt(u * u + v * v) / radius;
                    var height = d < 1f ? Mathf.Cos(d * Mathf.PI * 0.5f) : 0f;
                    var lit = height * (u - v) * 2f; // light from the upper left
                    var shade = Mathf.Clamp01(0.95f + lit * contrast * 2f - (d < 1f ? 0f : contrast * 0.3f));
                    tex.SetPixel(x, y, new Color(shade, shade, Mathf.Min(1f, shade + 0.03f), 1f));
                }
            }

            tex.Apply(false, true);
            return tex;
        }
    }
}

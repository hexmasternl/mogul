using UnityEngine;

namespace Mogul.Presentation.Weather
{
    /// <summary>
    /// The shader globals the snow formula reads (design §9, <c>MogulSnow.hlsl</c>). The base map loader sets the
    /// mask, its bounds and the colours; the snow presenter sets the new-snow depth.
    /// </summary>
    public static class SnowGlobals
    {
        public static readonly int NewSnowCm = Shader.PropertyToID("_MogulNewSnowCm");
        public static readonly int Mask = Shader.PropertyToID("_MogulSnowMask");
        public static readonly int MaskBounds = Shader.PropertyToID("_MogulSnowMaskBounds");
        public static readonly int Colour = Shader.PropertyToID("_MogulSnowColour");
        public static readonly int ShadeColour = Shader.PropertyToID("_MogulSnowShadeColour");

        /// <summary>Design token <c>snow</c> (day).</summary>
        public static readonly Color SnowColour = new Color32(0xff, 0xff, 0xff, 0xff);

        /// <summary>Design token <c>sky</c> (day): the tint of snow in shade.</summary>
        public static readonly Color ShadeColourToken = new Color32(0x9c, 0xc8, 0xee, 0xff);

        /// <summary>The snow mask covers the square from (x, z) = (0, 0) to (size, size) in world metres.</summary>
        public static void SetMask(Texture mask, float size)
        {
            Shader.SetGlobalTexture(Mask, mask);
            Shader.SetGlobalVector(MaskBounds, new Vector4(0f, 0f, size, size));
            Shader.SetGlobalVector(Colour, SnowColour);
            Shader.SetGlobalVector(ShadeColour, ShadeColourToken);
        }

        public static void SetNewSnow(float centimetres) => Shader.SetGlobalFloat(NewSnowCm, Mathf.Max(0f, centimetres));

        public static float NewSnow => Shader.GetGlobalFloat(NewSnowCm);
    }
}

using Mogul.Simulation.Lighting;
using UnityEngine;

namespace Mogul.Presentation.Lighting
{
    /// <summary>
    /// The shader globals of MogulNightLights.hlsl (game-play-building-night-lights design D4) and how the rule's
    /// tuning maps onto them: clock hours become hours since noon, minutes become hours.
    /// </summary>
    public static class NightLightGlobals
    {
        public static readonly int Sun = Shader.PropertyToID("_MogulNightSun");
        public static readonly int TuningA = Shader.PropertyToID("_MogulNightTuningA");
        public static readonly int TuningB = Shader.PropertyToID("_MogulNightTuningB");
        public static readonly int TuningC = Shader.PropertyToID("_MogulNightTuningC");
        public static readonly int TuningD = Shader.PropertyToID("_MogulNightTuningD");
        public static readonly int Colour = Shader.PropertyToID("_MogulNightColour");

        /// <summary>The sun vector: elevation (deg), hours since noon, 1 = lights driven.</summary>
        public static Vector4 SunVector(float sunElevationDeg, float hoursSinceNoon) => new Vector4(sunElevationDeg, hoursSinceNoon, 1f, 0f);

        public static void TuningVectors(in NightLightTuning t, float intensity, float impostorIntensity,
            out Vector4 a, out Vector4 b, out Vector4 c, out Vector4 d)
        {
            var dropStart = NightLightRules.HoursSinceNoon(t.ShareDropStartHour);
            var dropEnd = NightLightRules.HoursSinceNoon(t.ShareDropEndHour % 24f);
            if (dropEnd <= dropStart)
            {
                dropEnd += 24f;
            }

            a = new Vector4(t.BandTopDeg, t.BandBottomDeg, t.WindowSpreadDeg, t.FadeDeg);
            b = new Vector4(t.EveningShare, t.NightShare, dropStart, dropEnd);
            c = new Vector4(NightLightRules.HoursSinceNoon(t.MountainCloseHour), NightLightRules.HoursSinceNoon(t.ValleyCloseHour),
                NightLightRules.HoursSinceNoon(t.DancingCloseHour), t.StaggerMinutes / 60f);
            d = new Vector4(t.CloseFadeMinutes / 60f, NightLightRules.ShareEdge, intensity, impostorIntensity);
        }

        /// <summary>Pushes the tuning and colour as shader globals.</summary>
        public static void PushTuning(in NightLightTuning t, Color colour, float intensity, float impostorIntensity)
        {
            TuningVectors(t, intensity, impostorIntensity, out var a, out var b, out var c, out var d);
            Shader.SetGlobalVector(TuningA, a);
            Shader.SetGlobalVector(TuningB, b);
            Shader.SetGlobalVector(TuningC, c);
            Shader.SetGlobalVector(TuningD, d);
            Shader.SetGlobalColor(Colour, colour.linear);
        }

        /// <summary>Lights off everywhere: no presenter drives them (galleries, thumbnails, the editor).</summary>
        public static void Clear() => Shader.SetGlobalVector(Sun, Vector4.zero);
    }
}

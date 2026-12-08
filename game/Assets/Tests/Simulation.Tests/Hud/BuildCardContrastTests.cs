using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Hud
{
    /// <summary>
    /// The overlay band stays legible on any picture (game-ui-build-cards task 3.4, build-cards "Legible on a bright
    /// picture"): <c>dusk</c> at 85 % composited over pure white and pure black, with <c>snow</c> text, reaches 4.5:1 in
    /// the Day and Night themes.
    /// </summary>
    public sealed class BuildCardContrastTests
    {
        private const float Alpha = 0.85f;

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : throw new System.ArgumentException(hex);

        private static double Channel(double c) => c <= 0.03928 ? c / 12.92 : System.Math.Pow((c + 0.055) / 1.055, 2.4);

        private static double Luminance(Color c) => 0.2126 * Channel(c.r) + 0.7152 * Channel(c.g) + 0.0722 * Channel(c.b);

        private static double Contrast(Color a, Color b)
        {
            var la = Luminance(a);
            var lb = Luminance(b);
            return (System.Math.Max(la, lb) + 0.05) / (System.Math.Min(la, lb) + 0.05);
        }

        [TestCase("#13345c", "Day")]
        [TestCase("#1d4778", "Night")]
        public void SnowOnDuskAt85Percent_IsAtLeast4p5To1_OverWhiteAndBlack(string dusk, string theme)
        {
            var snow = Hex("#ffffff");
            foreach (var behind in new[] { Color.white, Color.black })
            {
                var band = Color.Lerp(behind, Hex(dusk), Alpha);
                Assert.GreaterOrEqual(Contrast(snow, band), 4.5, $"{theme} over {behind}");
            }
        }

        [Test]
        public void TheOverlayUsesTheDayDuskAt85Percent()
        {
            var uss = System.IO.File.ReadAllText("Assets/Mogul/UI/Build/Build.uss");
            StringAssert.Contains("background-color: var(--color-card-overlay)", uss);
            var tokens = System.IO.File.ReadAllText("Assets/Mogul/UI/Tokens/mogul-tokens.uss");
            StringAssert.Contains("--color-card-overlay: rgba(19, 52, 92, 0.85);", tokens, "#13345c at 85 % by day");
            StringAssert.Contains("--color-card-overlay: rgba(29, 71, 120, 0.85);", tokens, "#1d4778 at 85 % at night");
        }
    }
}

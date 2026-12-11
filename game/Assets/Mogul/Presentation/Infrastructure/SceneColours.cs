using UnityEngine;

namespace Mogul.Presentation.Infrastructure
{
    /// <summary>
    /// The 3D scene colours of roads and cars (game-play-main-road-cars D5, D7), mirrored from design-system/tokens.json
    /// groups "scene" and "car" (Day values; the scene's lighting does the night). DesignTokenTests keeps them in step.
    /// </summary>
    public static class SceneColours
    {
        public const string RoadSurfaceHex = "#3b4048";
        public const string RoadBankHex = "#eef3f8";
        public const string RoadPostHex = "#e07a1f";

        /// <summary>The car palette, in the order of the "car" token group (index = <c>Car.Colour</c>).</summary>
        public static readonly string[] CarHex = { "#b8342b", "#e8ecf0", "#9aa4ae", "#22272d", "#26497c", "#2f6b45", "#d9a92f", "#cf6526" };

        public static Color RoadSurface => Parse(RoadSurfaceHex);

        public static Color RoadBank => Parse(RoadBankHex);

        public static Color RoadPost => Parse(RoadPostHex);

        public static Color Car(int index) => Parse(CarHex[Mathf.Clamp(index, 0, CarHex.Length - 1)]);

        private static Color Parse(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}

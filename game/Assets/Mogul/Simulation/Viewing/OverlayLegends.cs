using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>
    /// The design tokens the overlays take their colours from (map-overlays spec "Overlays follow the theme"), Day and
    /// Night, as in <c>UI/Tokens/mogul-tokens.uss</c> (a test keeps the two in step). RGB in 0–1, opacity 1.
    /// </summary>
    public static class OverlayTokens
    {
        public static float4 Hex(uint rgb) => new float4(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f, 1f);

        /// <summary>Token name to (Day, Night) value.</summary>
        public static readonly IReadOnlyDictionary<string, (uint Day, uint Night)> Values = new Dictionary<string, (uint, uint)>
        {
            ["piste-green"] = (0x2f9e44, 0x3fb757),
            ["piste-blue"] = (0x1c6fd6, 0x3d8bf0),
            ["piste-red"] = (0xd0342c, 0xef4a40),
            ["piste-black"] = (0x14181d, 0x05070a),
            ["invalid"] = (0xc42b1c, 0xff6b5b),
            ["sky"] = (0x9cc8ee, 0x2c5d8f),
            ["brand"] = (0x1f5fa8, 0x5aa2e6),
            ["snow"] = (0xffffff, 0xffffff),
            ["ember"] = (0xe07a1f, 0xf08c32),
            ["ink-muted"] = (0x3d5a7a, 0xa9c0da),
            ["valid"] = (0x23863a, 0x4cc265),
            ["gold"] = (0xf5b942, 0xf5b942),
            ["ink"] = (0x0d2a4a, 0xe4eefa),
            ["road"] = (0x2b3644, 0x4f5d70),
            ["service-road"] = (0xb86e12, 0xe0962a),
            ["overlay-dim"] = (0x0d2a4a, 0x03080f),
        };

        public static float4 Day(string token, float opacity) => WithOpacity(Hex(Values[token].Day), opacity);

        public static float4 Night(string token, float opacity) => WithOpacity(Hex(Values[token].Night), opacity);

        private static float4 WithOpacity(float4 c, float opacity) => new float4(c.xyz, opacity);

        /// <summary>A band coloured by one token at one tint opacity in both themes.</summary>
        public static OverlayBand Band(string label, string range, string token, string icon, float opacity, bool hatch = false, float swatch = 1f) =>
            new OverlayBand(label, range, token, icon, Day(token, opacity), Night(token, opacity), hatch, swatch);
    }

    /// <summary>The legends of the five built-in overlays (map-overlays spec "Legend"); class k of a tint is band k − 1.</summary>
    public static class OverlayLegends
    {
        public const float TintOpacity = 0.35f;

        // Piste marks (circle, square, diamond, double diamond) tell the colours apart without colour.
        public const string MarkCircle = "overlay-mark--circle";
        public const string MarkSquare = "overlay-mark--square";
        public const string MarkDiamond = "overlay-mark--diamond";
        public const string MarkDoubleDiamond = "overlay-mark--double-diamond";

        /// <summary>Level marks: one to four bars.</summary>
        public static string MarkLevel(int level) => "overlay-mark--level-" + level;

        public const string IconWarning = "hud-icon--warning";
        public const string IconUrgent = "hud-icon--urgent";
        public const string IconInfo = "hud-icon--info";
        public const string IconLock = "hud-icon--lock";
        public const string IconDismiss = "hud-icon--dismiss";

        public static readonly IReadOnlyList<OverlayBand> Steepness = new[]
        {
            OverlayTokens.Band("Green", "up to 12°", "piste-green", MarkCircle, TintOpacity),
            OverlayTokens.Band("Blue", "12–20°", "piste-blue", MarkSquare, TintOpacity),
            OverlayTokens.Band("Red", "20–28°", "piste-red", MarkDiamond, TintOpacity),
            OverlayTokens.Band("Black", "28–38°", "piste-black", MarkDoubleDiamond, 0.45f),
            OverlayTokens.Band("Too steep", "over 38°", "invalid", IconWarning, 0.4f, hatch: true),
        };

        public static readonly IReadOnlyList<OverlayBand> SnowDepth = new[]
        {
            OverlayTokens.Band("Thin", "under 30 cm", "invalid", IconWarning, TintOpacity),
            OverlayTokens.Band("Fair", "30–60 cm", "sky", MarkLevel(1), 0.3f, swatch: 0.55f),
            OverlayTokens.Band("Good", "60–100 cm", "sky", MarkLevel(2), 0.5f),
            OverlayTokens.Band("Deep", "100–150 cm", "brand", MarkLevel(3), 0.35f, swatch: 0.7f),
            OverlayTokens.Band("Very deep", "150 cm or more", "brand", MarkLevel(4), 0.55f),
        };

        public static readonly IReadOnlyList<OverlayBand> GuestDensity = new[]
        {
            OverlayTokens.Band("Empty", "0", "ember", MarkLevel(0), 0f, swatch: 0.1f),
            OverlayTokens.Band("Quiet", "1–2", "ember", MarkLevel(1), 0.2f, swatch: 0.3f),
            OverlayTokens.Band("Busy", "3–5", "ember", MarkLevel(2), 0.35f, swatch: 0.55f),
            OverlayTokens.Band("Crowded", "6–10", "ember", MarkLevel(3), 0.5f, swatch: 0.8f),
            OverlayTokens.Band("Packed", "11 or more", "invalid", MarkLevel(4), 0.6f),
        };

        public static readonly IReadOnlyList<OverlayBand> QueueTimes = new[]
        {
            OverlayTokens.Band("Short", "under 5 min", "valid", IconInfo, 0f),
            OverlayTokens.Band("Long", "5–9 min", "gold", IconInfo, 0f),
            OverlayTokens.Band("Very long", "10–19 min", "ember", IconWarning, 0f),
            OverlayTokens.Band("Too long", "20 min or more", "invalid", IconUrgent, 0f),
            OverlayTokens.Band("Stopped", string.Empty, "ink-muted", IconDismiss, 0f),
        };

        public static readonly IReadOnlyList<OverlayBand> LockedAreas = new[]
        {
            OverlayTokens.Band("Locked", "not yours yet", "ink-muted", IconLock, 0.45f, hatch: true),
            OverlayTokens.Band("For sale", "tap its name to buy", "ember", IconLock, 0.4f, hatch: true),
        };

        public const string IconRoad = "hud-icon--road";
        public const string IconServiceRoad = "hud-icon--service-road";

        /// <summary>How strongly the roads overlay dims every cell that is not a road (game-ui-roads-overlay design §2).</summary>
        public const float RoadsDimOpacity = 0.25f;

        /// <summary>The Roads legend (game-ui-roads-overlay design §2): the two bands the player reads; the dimming is not listed.</summary>
        public static readonly IReadOnlyList<OverlayBand> Roads = new[]
        {
            OverlayTokens.Band("Road", "Drivable, 6 m", "road", IconRoad, 0.85f),
            OverlayTokens.Band("Service road", "Groomers only", "service-road", IconServiceRoad, 0.6f, hatch: true),
        };

        /// <summary>
        /// The roads overlay's tint palette: class 1 Dimmed (<c>overlay-dim</c>), class 2 Road, class 3 Service road. The
        /// renderer reads class k from entry k − 1, so the dim entry comes first and the legend's bands follow.
        /// </summary>
        public static readonly IReadOnlyList<OverlayBand> RoadsPalette = new[]
        {
            OverlayTokens.Band("Dimmed", string.Empty, "overlay-dim", MarkLevel(0), RoadsDimOpacity),
            Roads[0],
            Roads[1],
        };
    }
}

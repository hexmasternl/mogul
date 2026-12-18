using System;

namespace Mogul.Simulation.Lighting
{
    /// <summary>
    /// Which night-light rule a building follows (building-night-lights spec). Packed into the low byte of the
    /// renderer user value; 0 (None) is what every renderer without a value reads, so it must stay unlit.
    /// </summary>
    public enum NightLightClass
    {
        None = 0,
        Accommodation = 1,
        ValleyVenue = 2,
        ValleyDancing = 3,
        MountainVenue = 4,
    }

    /// <summary>
    /// The tuning values of the night-light rule (game-play-building-night-lights design D1/D4). Hours are clock
    /// hours (0–24); <see cref="Default"/> holds the spec values. Mirrored by the globals of MogulNightLights.hlsl.
    /// </summary>
    [Serializable]
    public struct NightLightTuning
    {
        /// <summary>The highest switch-on sun elevation of a building (degrees).</summary>
        public float BandTopDeg;

        /// <summary>The lowest switch-on sun elevation of a building (degrees).</summary>
        public float BandBottomDeg;

        /// <summary>An accommodation window's own offset from its building's switch-on elevation, ± degrees.</summary>
        public float WindowSpreadDeg;

        /// <summary>A window fades in and out over this much sun elevation (degrees).</summary>
        public float FadeDeg;

        /// <summary>The accommodation lit share until <see cref="ShareDropStartHour"/>.</summary>
        public float EveningShare;

        /// <summary>The accommodation lit share from <see cref="ShareDropEndHour"/> until the lights go out.</summary>
        public float NightShare;

        public float ShareDropStartHour;
        public float ShareDropEndHour;

        public float MountainCloseHour;
        public float ValleyCloseHour;
        public float DancingCloseHour;

        /// <summary>A venue goes dark at its closing time plus a seeded 0..this many minutes …</summary>
        public float StaggerMinutes;

        /// <summary>… fading out over this many minutes, so all are dark by closing + stagger + fade.</summary>
        public float CloseFadeMinutes;

        public static NightLightTuning Default => new NightLightTuning
        {
            BandTopDeg = NightLightRules.BandTopDeg,
            BandBottomDeg = NightLightRules.BandBottomDeg,
            WindowSpreadDeg = NightLightRules.WindowSpreadDeg,
            FadeDeg = NightLightRules.FadeDeg,
            EveningShare = NightLightRules.EveningShare,
            NightShare = NightLightRules.NightShare,
            ShareDropStartHour = NightLightRules.ShareDropStartHour,
            ShareDropEndHour = NightLightRules.ShareDropEndHour,
            MountainCloseHour = NightLightRules.MountainCloseHour,
            ValleyCloseHour = NightLightRules.ValleyCloseHour,
            DancingCloseHour = NightLightRules.DancingCloseHour,
            StaggerMinutes = NightLightRules.StaggerMinutes,
            CloseFadeMinutes = NightLightRules.CloseFadeMinutes,
        };
    }

    /// <summary>
    /// The night-light rule (game-play-building-night-lights design D1): a window's light level 0..1 from the
    /// building's light class and seed, the window's seed, the sun elevation and the clock. Pure and deterministic;
    /// MogulNightLights.hlsl evaluates the same formula on the GPU (keep the two in step, NightLightShaderParityTests).
    /// Times are hours since noon (12:00 = 0, 03:00 = 15), so closing after midnight needs no wrap-around.
    /// </summary>
    public static class NightLightRules
    {
        public const float BandTopDeg = 0f;
        public const float BandBottomDeg = -5f;
        public const float WindowSpreadDeg = 1f;
        public const float FadeDeg = 0.5f;
        public const float EveningShare = 0.7f;
        public const float NightShare = 0.2f;
        public const float ShareDropStartHour = 23f;
        public const float ShareDropEndHour = 24f;
        public const float MountainCloseHour = 19f;
        public const float ValleyCloseHour = 23f;
        public const float DancingCloseHour = 3f;
        public const float StaggerMinutes = 25f;
        public const float CloseFadeMinutes = 5f;

        /// <summary>The soft edge of the accommodation share, so a share change fades instead of snapping.</summary>
        public const float ShareEdge = 0.02f;

        /// <summary>Bits of the building seed in the renderer user value (above the class byte).</summary>
        public const int SeedBits = 24;

        private const uint SeedMask = (1u << SeedBits) - 1u;

        /// <summary>The light class of a food and drink design: mountain designs, valley dancings, other valley venues.</summary>
        public static NightLightClass ClassOf(Services.FoodAndDrink.VenueDesign design) =>
            design.PlacementClass == Services.FoodAndDrink.VenuePlacementClass.Mountain ? NightLightClass.MountainVenue
            : design.Kind == Services.FoodAndDrink.VenueKind.Dancing ? NightLightClass.ValleyDancing
            : NightLightClass.ValleyVenue;

        /// <summary>A clock hour (0–24) as hours since noon (0–24): 12:00 → 0, 23:00 → 11, 03:00 → 15.</summary>
        public static float HoursSinceNoon(double clockHours)
        {
            var h = (clockHours - 12.0) % 24.0;
            return (float)(h < 0 ? h + 24.0 : h);
        }

        /// <summary>Hours since noon of a local date and time.</summary>
        public static float HoursSinceNoon(DateTime local) => HoursSinceNoon(local.TimeOfDay.TotalHours);

        /// <summary>The building seed (24 bits) from a building family and its stable id; survives save and load.</summary>
        public static uint BuildingSeed(int family, long stableId) =>
            Pcg(unchecked((uint)stableId * 2654435761u ^ (uint)(stableId >> 32) ^ (uint)family * 40503u)) & SeedMask;

        /// <summary>The renderer user value: seed in the upper 24 bits, class in the low byte.</summary>
        public static uint Pack(NightLightClass lightClass, uint buildingSeed) => ((buildingSeed & SeedMask) << 8) | (uint)lightClass;

        public static NightLightClass ClassOf(uint userValue) => (NightLightClass)(userValue & 0xFFu);

        public static uint SeedOf(uint userValue) => userValue >> 8;

        /// <summary>The PCG hash also used by MogulNightLights.hlsl.</summary>
        public static uint Pcg(uint v)
        {
            unchecked
            {
                var state = v * 747796405u + 2891336453u;
                var word = ((state >> (int)((state >> 28) + 4u)) ^ state) * 277803737u;
                return (word >> 22) ^ word;
            }
        }

        /// <summary>A hash in [0, 1).</summary>
        public static float Hash01(uint v) => (Pcg(v) & 0xFFFFFFu) / 16777216f;

        /// <summary>A window seed in (0, 1] (UV2.x of glazing) as an integer key.</summary>
        public static uint WindowKey(float windowSeed) => (uint)Math.Round(windowSeed * 65536f);

        /// <summary>The building's own switch-on sun elevation, in the band (degrees).</summary>
        public static float BuildingSwitchElevation(uint buildingSeed, in NightLightTuning t) =>
            Lerp(t.BandTopDeg, t.BandBottomDeg, Hash01(buildingSeed));

        /// <summary>
        /// A window's switch-on elevation: the building's, plus ±spread for accommodation windows, clamped to the band.
        /// </summary>
        public static float WindowSwitchElevation(NightLightClass lightClass, uint buildingSeed, float windowSeed, in NightLightTuning t)
        {
            var e = BuildingSwitchElevation(buildingSeed, t);
            if (lightClass != NightLightClass.Accommodation)
            {
                return e;
            }

            var offset = (Hash01(WindowKey(windowSeed) ^ 0x5bd1e995u) * 2f - 1f) * t.WindowSpreadDeg;
            return Clamp(e + offset, t.BandBottomDeg, t.BandTopDeg);
        }

        /// <summary>0 in daylight, 1 once the sun is half a degree (the fade) below the switch-on elevation.</summary>
        public static float Darkness(float switchElevationDeg, float sunElevationDeg, in NightLightTuning t) =>
            Saturate((switchElevationDeg - sunElevationDeg) / Math.Max(t.FadeDeg, 1e-4f));

        /// <summary>The accommodation lit share at a time (hours since noon): 0.7, falling to 0.2 between 23:00 and 00:00.</summary>
        public static float Share(float hoursSinceNoon, in NightLightTuning t)
        {
            var start = HoursSinceNoon(t.ShareDropStartHour);
            var end = HoursSinceNoon(t.ShareDropEndHour % 24f);
            if (end <= start)
            {
                end += 24f;
            }

            var k = Saturate((hoursSinceNoon - start) / Math.Max(end - start, 1e-4f));
            return Lerp(t.EveningShare, t.NightShare, k);
        }

        /// <summary>The closing time of a venue class in hours since noon; +inf for classes that never close.</summary>
        public static float CloseHoursSinceNoon(NightLightClass lightClass, in NightLightTuning t) => lightClass switch
        {
            NightLightClass.MountainVenue => HoursSinceNoon(t.MountainCloseHour),
            NightLightClass.ValleyVenue => HoursSinceNoon(t.ValleyCloseHour),
            NightLightClass.ValleyDancing => HoursSinceNoon(t.DancingCloseHour),
            _ => float.PositiveInfinity,
        };

        /// <summary>1 while a venue is open, 0 once it has closed (its seeded stagger, then the close fade).</summary>
        public static float Open(NightLightClass lightClass, uint buildingSeed, float hoursSinceNoon, in NightLightTuning t)
        {
            if (lightClass == NightLightClass.Accommodation || lightClass == NightLightClass.None)
            {
                return 1f;
            }

            var close = CloseHoursSinceNoon(lightClass, t) + Hash01(buildingSeed ^ 0x9e3779b9u) * t.StaggerMinutes / 60f;
            return 1f - Saturate((hoursSinceNoon - close) / Math.Max(t.CloseFadeMinutes / 60f, 1e-4f));
        }

        /// <summary>Whether a window is in its building's lit share (with a soft edge).</summary>
        public static float InShare(uint buildingSeed, float windowSeed, float share)
        {
            var h = Hash01(unchecked(WindowKey(windowSeed) * 31u + buildingSeed));
            return Saturate((share - h) / ShareEdge);
        }

        /// <summary>
        /// A window's light level 0..1. <paramref name="windowSeed"/> is UV2.x of the glazing (0 = not glazing).
        /// </summary>
        public static float Level(NightLightClass lightClass, uint buildingSeed, float windowSeed, float sunElevationDeg,
            float hoursSinceNoon, in NightLightTuning t)
        {
            if (lightClass == NightLightClass.None || windowSeed <= 0f)
            {
                return 0f;
            }

            var level = Darkness(WindowSwitchElevation(lightClass, buildingSeed, windowSeed, t), sunElevationDeg, t);
            if (lightClass == NightLightClass.Accommodation)
            {
                return level * InShare(buildingSeed, windowSeed, Share(hoursSinceNoon, t));
            }

            return level * Open(lightClass, buildingSeed, hoursSinceNoon, t);
        }

        public static float Level(NightLightClass lightClass, uint buildingSeed, float windowSeed, float sunElevationDeg, float hoursSinceNoon) =>
            Level(lightClass, buildingSeed, windowSeed, sunElevationDeg, hoursSinceNoon, NightLightTuning.Default);

        /// <summary>
        /// The building's expected lit share without the per-window term (impostors, design D5): darkness at the
        /// building's switch-on elevation × open factor × accommodation share.
        /// </summary>
        public static float ExpectedShare(NightLightClass lightClass, uint buildingSeed, float sunElevationDeg, float hoursSinceNoon,
            in NightLightTuning t)
        {
            if (lightClass == NightLightClass.None)
            {
                return 0f;
            }

            var d = Darkness(BuildingSwitchElevation(buildingSeed, t), sunElevationDeg, t);
            return lightClass == NightLightClass.Accommodation
                ? d * Share(hoursSinceNoon, t)
                : d * Open(lightClass, buildingSeed, hoursSinceNoon, t);
        }

        private static float Saturate(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        private static float Lerp(float a, float b, float k) => a + (b - a) * k;
    }
}

using Unity.Mathematics;

namespace Mogul.Simulation.Snow
{
    /// <summary>
    /// The one snow-coverage formula (design §9), shared with <c>MogulSnow.hlsl</c>. Values in 0–1; a
    /// point shows snow where its coverage is above <see cref="ShownThreshold"/>.
    /// </summary>
    public static class SnowCoverage
    {
        /// <summary>Standing share of the valley floor under snow, before any new snow.</summary>
        public const float ValleyBase = 0.45f;

        /// <summary>The mountain starts fully snowed in (apart from rock).</summary>
        public const float MountainBase = 1f;

        /// <summary>Standing snow on shack roofs (<c>_BaseSnow</c>).</summary>
        public const float ShackBaseSnow = 0.5f;

        /// <summary>New snow that fully covers the ground.</summary>
        public const float GroundFullCm = 10f;

        /// <summary>New snow that fully covers roofs.</summary>
        public const float ObjectFullCm = 5f;

        /// <summary>Half-width of the soft edge around patches.</summary>
        public const float Edge = 0.05f;

        /// <summary>Bare limit with no new snow: ground this steep or steeper shows rock at the start.</summary>
        public const float RockBareStart = 40f;

        /// <summary>Bare limit once <see cref="GroundFullCm"/> of new snow has fallen.</summary>
        public const float RockBareLimit = 55.5f;

        /// <summary>Width of the soft edge below the bare limit, in degrees.</summary>
        public const float RockEdge = 1f;

        /// <summary>The standing bare limit (no new snow).</summary>
        public const float RockSteepness = RockBareStart;

        /// <summary>Steepness encoded as 0 in the mask's B channel.</summary>
        public const float SteepnessEncodeMin = 30f;

        /// <summary>Steepness encoded as 1 in the mask's B channel.</summary>
        public const float SteepnessEncodeMax = 70f;

        public const float ShownThreshold = 0.5f;

        /// <summary>Standing base for ground: valley value where <paramref name="valleyWeight"/> is 1, mountain value where it is 0 (the apron is in between).</summary>
        public static float GroundBase(float valleyWeight) => math.lerp(MountainBase, ValleyBase, math.saturate(valleyWeight));

        /// <summary>c(p): how far the cover has come, from the standing base to full at 10 cm.</summary>
        public static float GroundLevel(float groundBase, float newSnowCm) =>
            math.saturate(groundBase + (1f - groundBase) * math.max(0f, newSnowCm) / GroundFullCm);

        /// <summary>The bare limit: 40° with no new snow, rising to 55.5° over <see cref="GroundFullCm"/> of new snow.</summary>
        public static float RockLimit(float newSnowCm) =>
            math.lerp(RockBareStart, RockBareLimit, math.saturate(math.max(0f, newSnowCm) / GroundFullCm));

        /// <summary>1 on ground steeper than the bare limit for this much new snow, with a 1° soft edge below it.</summary>
        public static float Rock(float steepnessDegrees, float newSnowCm)
        {
            var limit = RockLimit(newSnowCm);
            return math.smoothstep(limit - RockEdge, limit, steepnessDegrees);
        }

        /// <summary>The mask's B channel: steepness mapped linearly from 30°–70° to 0–1 (clamped).</summary>
        public static float EncodeSteepness(float steepnessDegrees) =>
            math.saturate((steepnessDegrees - SteepnessEncodeMin) / (SteepnessEncodeMax - SteepnessEncodeMin));

        /// <summary>The inverse of <see cref="EncodeSteepness"/>.</summary>
        public static float DecodeSteepness(float encoded) =>
            SteepnessEncodeMin + math.saturate(encoded) * (SteepnessEncodeMax - SteepnessEncodeMin);

        /// <summary>
        /// Ground coverage. <paramref name="susceptibility"/> is evenly spread noise in 0–1 (histogram-equalised
        /// over the valley), so the share of ground showing snow follows the level.
        /// </summary>
        public static float Ground(float groundBase, float susceptibility, float steepnessDegrees, float newSnowCm)
        {
            var s = Remap(susceptibility);
            var c = GroundLevel(groundBase, newSnowCm);
            return math.smoothstep(s - Edge, s + Edge, c) * (1f - Rock(steepnessDegrees, newSnowCm));
        }

        /// <summary>Upward-facing surfaces: 0 on walls and undersides, 1 on roofs flatter than about 40°.</summary>
        public static float Roof(float normalY) => math.smoothstep(0.55f, 0.75f, normalY);

        /// <summary>c_obj: from the object's standing snow to full at 5 cm.</summary>
        public static float ObjectLevel(float baseSnow, float newSnowCm) =>
            math.saturate(baseSnow + (1f - baseSnow) * math.max(0f, newSnowCm) / ObjectFullCm);

        /// <summary>Object coverage; <paramref name="noise"/> is world-space noise in 0–1.</summary>
        public static float Object(float normalY, float baseSnow, float noise, float newSnowCm)
        {
            var n = Remap(noise);
            return Roof(normalY) * math.smoothstep(n - Edge, n + Edge, ObjectLevel(baseSnow, newSnowCm));
        }

        /// <summary>
        /// Object coverage in the FIXED snow mode (<c>_SNOWMODE_FIXED</c>): the material's coverage replaces the
        /// level from new snow, so 0 is bare, 0.35 patchy and 1 fully white on upward faces.
        /// </summary>
        public static float ObjectFixed(float normalY, float fixedCoverage, float noise)
        {
            var n = Remap(noise);
            return Roof(normalY) * math.smoothstep(n - Edge, n + Edge, math.saturate(fixedCoverage));
        }

        public static bool Shown(float coverage) => coverage > ShownThreshold;

        /// <summary>Keeps thresholds inside [e, 1 − e], so a level of 1 covers everything fully.</summary>
        private static float Remap(float noise) => Edge + math.saturate(noise) * (1f - 2f * Edge);
    }
}

// The night-light rule (game-play-building-night-lights design D1), shared by Mogul/Palette and the building impostors.
// Mirrors Mogul.Simulation.Lighting.NightLightRules; keep the two in step (NightLightShaderParityTests compares them).
// The building's light class and seed come from the renderer user value (class in the low byte, seed above it); a
// renderer without a value reads 0 = class None and stays unlit. Without the NightLightPresenter (galleries,
// thumbnails, the editor) _MogulNightSun.z is 0 and nothing lights up.
#ifndef MOGUL_NIGHT_LIGHTS_INCLUDED
#define MOGUL_NIGHT_LIGHTS_INCLUDED

// Globals, set by NightLightPresenter. Times are hours since noon (12:00 = 0, 03:00 = 15).
float4 _MogulNightSun;       // x = sun elevation (deg), y = hours since noon, z = 1 when the presenter runs
float4 _MogulNightTuningA;   // band top, band bottom, window spread (deg), fade (deg)
float4 _MogulNightTuningB;   // evening share, night share, share drop start, share drop end (hours since noon)
float4 _MogulNightTuningC;   // mountain, valley, dancing closing (hours since noon), stagger (hours)
float4 _MogulNightTuningD;   // close fade (hours), share edge, window intensity, impostor intensity
float4 _MogulNightColour;    // design token `gold`
float _MogulNightMaskBake;   // 1 while BuildingImpostorBaker renders the window mask: glazing red, the rest black

#define MOGUL_NIGHT_CLASS_NONE 0u
#define MOGUL_NIGHT_CLASS_ACCOMMODATION 1u
#define MOGUL_NIGHT_CLASS_VALLEY_VENUE 2u
#define MOGUL_NIGHT_CLASS_VALLEY_DANCING 3u
#define MOGUL_NIGHT_CLASS_MOUNTAIN_VENUE 4u

uint MogulPcg(uint v)
{
    uint state = v * 747796405u + 2891336453u;
    uint word = ((state >> ((state >> 28u) + 4u)) ^ state) * 277803737u;
    return (word >> 22u) ^ word;
}

float MogulHash01(uint v)
{
    return (MogulPcg(v) & 0xFFFFFFu) / 16777216.0;
}

float MogulNightBuildingElevation(uint buildingSeed)
{
    return lerp(_MogulNightTuningA.x, _MogulNightTuningA.y, MogulHash01(buildingSeed));
}

float MogulNightDarkness(float switchElevation, float sunElevation)
{
    return saturate((switchElevation - sunElevation) / max(_MogulNightTuningA.w, 1e-4));
}

float MogulNightShare(float hoursSinceNoon)
{
    float k = saturate((hoursSinceNoon - _MogulNightTuningB.z) / max(_MogulNightTuningB.w - _MogulNightTuningB.z, 1e-4));
    return lerp(_MogulNightTuningB.x, _MogulNightTuningB.y, k);
}

float MogulNightOpen(uint lightClass, uint buildingSeed, float hoursSinceNoon)
{
    float close = lightClass == MOGUL_NIGHT_CLASS_MOUNTAIN_VENUE ? _MogulNightTuningC.x
        : lightClass == MOGUL_NIGHT_CLASS_VALLEY_VENUE ? _MogulNightTuningC.y
        : _MogulNightTuningC.z;
    close += MogulHash01(buildingSeed ^ 0x9e3779b9u) * _MogulNightTuningC.w;
    return 1.0 - saturate((hoursSinceNoon - close) / max(_MogulNightTuningD.x, 1e-4));
}

bool MogulNightClassLit(uint lightClass)
{
    return _MogulNightSun.z > 0.5 && lightClass != MOGUL_NIGHT_CLASS_NONE && lightClass <= MOGUL_NIGHT_CLASS_MOUNTAIN_VENUE;
}

// A window's light level 0..1 (NightLightRules.Level). windowSeed: UV2.x of the glazing, 0 elsewhere.
float MogulNightLevelAt(uint lightClass, uint buildingSeed, float windowSeed, float sunElevation, float hoursSinceNoon)
{
    if (!MogulNightClassLit(lightClass) || windowSeed <= 0.0)
    {
        return 0.0;
    }

    float e = MogulNightBuildingElevation(buildingSeed);
    uint windowKey = (uint)round(windowSeed * 65536.0);
    if (lightClass == MOGUL_NIGHT_CLASS_ACCOMMODATION)
    {
        e = clamp(e + (MogulHash01(windowKey ^ 0x5bd1e995u) * 2.0 - 1.0) * _MogulNightTuningA.z, _MogulNightTuningA.y, _MogulNightTuningA.x);
        float d = MogulNightDarkness(e, sunElevation);
        float h = MogulHash01(windowKey * 31u + buildingSeed);
        return d * saturate((MogulNightShare(hoursSinceNoon) - h) / max(_MogulNightTuningD.y, 1e-4));
    }

    return MogulNightDarkness(e, sunElevation) * MogulNightOpen(lightClass, buildingSeed, hoursSinceNoon);
}

// The building's expected lit share without the per-window term (NightLightRules.ExpectedShare; impostors, design D5).
float MogulNightExpectedShareAt(uint lightClass, uint buildingSeed, float sunElevation, float hoursSinceNoon)
{
    if (!MogulNightClassLit(lightClass))
    {
        return 0.0;
    }

    float d = MogulNightDarkness(MogulNightBuildingElevation(buildingSeed), sunElevation);
    return lightClass == MOGUL_NIGHT_CLASS_ACCOMMODATION
        ? d * MogulNightShare(hoursSinceNoon)
        : d * MogulNightOpen(lightClass, buildingSeed, hoursSinceNoon);
}

// The emission of a window of the current renderer (class and seed from the renderer user value).
float3 MogulNightEmission(uint userValue, float windowSeed)
{
    float level = MogulNightLevelAt(userValue & 0xFFu, userValue >> 8, windowSeed, _MogulNightSun.x, _MogulNightSun.y);
    return _MogulNightColour.rgb * (level * _MogulNightTuningD.z);
}

#endif

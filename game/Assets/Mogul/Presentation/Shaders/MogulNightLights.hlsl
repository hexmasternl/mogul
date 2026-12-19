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
float _MogulNightMaskBake;   // 1 while BuildingImpostorBaker renders the window mask: windows red, the rest black
// game-art-detail-night-look D2-D5, set by NightLightPresenter with the tuning:
float4 _MogulNightWarm;      // rgb: warm window colour (about 2,700 K), linear
float4 _MogulNightNeutral;   // rgb: neutral window colour (about 3,500 K), linear
float4 _MogulNightParts;     // x entrance / neon intensity, y pool strength, z pool fade start (m), w pool fade end (m)

#define MOGUL_NIGHT_CLASS_NONE 0u
#define MOGUL_NIGHT_CLASS_ACCOMMODATION 1u
#define MOGUL_NIGHT_CLASS_VALLEY_VENUE 2u
#define MOGUL_NIGHT_CLASS_VALLEY_DANCING 3u
#define MOGUL_NIGHT_CLASS_MOUNTAIN_VENUE 4u

// Night part kinds in NightLight.y (game-art-detail-night-look D1): kind + 0.5 + warmth lean.
#define MOGUL_NIGHT_PART_NONE 0u
#define MOGUL_NIGHT_PART_WINDOW 1u
#define MOGUL_NIGHT_PART_ENTRANCE 2u
#define MOGUL_NIGHT_PART_POOL 3u
#define MOGUL_NIGHT_PART_NEON 4u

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

// --- night parts (game-art-detail-night-look D1-D5; NightLightRules.Decode, PartLevel, WarmthT, Brightness) -------

// The part kind and warmth lean of a NightLight (seed, code) pair. The old writer left (seed, 0) on glazing: a seed
// with code 0 is a window with no lean, so unconverted exports keep lighting.
void MogulNightDecode(float2 night, out uint kind, out float lean)
{
    kind = MOGUL_NIGHT_PART_NONE;
    lean = 0.0;
    if (night.x <= 0.0)
    {
        return;
    }

    kind = (uint)floor(max(night.y, 0.0));
    lean = frac(night.y) - 0.5;
    if (kind == MOGUL_NIGHT_PART_NONE)
    {
        kind = MOGUL_NIGHT_PART_WINDOW;
        lean = 0.0;
    }
    else if (kind > MOGUL_NIGHT_PART_NEON)
    {
        kind = MOGUL_NIGHT_PART_NONE;
    }
}

// 0 = the warm colour, 1 = the neutral colour: a seeded 0..0.7 plus the model's lean.
float MogulNightWarmthT(float seed, float lean)
{
    return saturate(MogulHash01((uint)round(seed * 65536.0) ^ 0x27d4eb2fu) * 0.7 + lean);
}

// A window's own brightness, 0.8..1.
float MogulNightBrightness(float seed)
{
    return lerp(0.8, 1.0, MogulHash01((uint)round(seed * 65536.0) ^ 0x165667b1u));
}

// The interior atlas cell 0..7 (row 0 rooms, row 1 busy; the dance floor, cell 7, only on dancings).
uint MogulNightInteriorCell(uint lightClass, float seed)
{
    uint h = MogulPcg((uint)round(seed * 65536.0) ^ 0x7feb352du);
    return lightClass == MOGUL_NIGHT_CLASS_ACCOMMODATION ? h % 4u
        : lightClass == MOGUL_NIGHT_CLASS_VALLEY_DANCING ? 4u + h % 4u
        : 4u + h % 3u;
}

// Entrance and facade lights and their pools (D4): accommodation from its first window on, all night; venues with
// their windows until closing.
float MogulNightEntranceLevelAt(uint lightClass, uint buildingSeed, float sunElevation, float hoursSinceNoon)
{
    if (!MogulNightClassLit(lightClass))
    {
        return 0.0;
    }

    float e = MogulNightBuildingElevation(buildingSeed);
    if (lightClass == MOGUL_NIGHT_CLASS_ACCOMMODATION)
    {
        return MogulNightDarkness(clamp(e + _MogulNightTuningA.z, _MogulNightTuningA.y, _MogulNightTuningA.x), sunElevation);
    }

    return MogulNightDarkness(e, sunElevation) * MogulNightOpen(lightClass, buildingSeed, hoursSinceNoon);
}

// The level of any night part 0..1: windows by the window rule, entrances and pools by the entrance rule, neon only
// on valley dancings.
float MogulNightPartLevelAt(uint kind, uint lightClass, uint buildingSeed, float seed, float sunElevation, float hoursSinceNoon)
{
    if (kind == MOGUL_NIGHT_PART_WINDOW)
    {
        return MogulNightLevelAt(lightClass, buildingSeed, seed, sunElevation, hoursSinceNoon);
    }

    if (kind == MOGUL_NIGHT_PART_NEON && lightClass != MOGUL_NIGHT_CLASS_VALLEY_DANCING)
    {
        return 0.0;
    }

    return kind == MOGUL_NIGHT_PART_NONE ? 0.0 : MogulNightEntranceLevelAt(lightClass, buildingSeed, sunElevation, hoursSinceNoon);
}

// 1 on the window faces the impostor mask bake keeps (D7: windows only, no lanterns, pools or neon).
float MogulNightMaskOf(float2 night)
{
    uint kind;
    float lean;
    MogulNightDecode(night, kind, lean);
    return kind == MOGUL_NIGHT_PART_WINDOW ? 1.0 : 0.0;
}

#if !defined(MOGUL_NIGHT_RULES_ONLY)
// Light pools exist only while lit (D5, D7): otherwise their vertices collapse to one point, so an unlit pool never
// shows its disc (by day, in previews, thumbnails and the gallery, beyond the fade band). Every pass of the shader
// applies it, so depth and colour agree. `originWS` is the renderer's origin: one decision for the whole disc.
float4 MogulNightPoolCollapse(float4 positionCS, float2 night, uint userValue, float3 originWS)
{
    uint kind;
    float lean;
    MogulNightDecode(night, kind, lean);
    if (kind != MOGUL_NIGHT_PART_POOL)
    {
        return positionCS;
    }

    float level = MogulNightEntranceLevelAt(userValue & 0xFFu, userValue >> 8, _MogulNightSun.x, _MogulNightSun.y);
    bool near = distance(originWS, _WorldSpaceCameraPos) < _MogulNightParts.w + 10.0;
    return level > 0.0 && near ? positionCS : float4(0.0, 0.0, 0.0, 1.0);
}

// The interior sheet (D2): 4 x 2 cells, bound globally by NightLightPresenter.
TEXTURE2D(_MogulInteriorAtlas);
SAMPLER(sampler_MogulInteriorAtlas);

// The emission of a night part of the current renderer. `night` = NightLight (seed, code), `pane` = NightPane,
// `albedo` the surface colour (neon glows in its own swatch). `interior` adds the room/busy cell and the pane falloff
// (converted models); without it a window glows flat, as on unconverted models.
float3 MogulNightPartEmission(uint userValue, float2 night, float2 pane, float3 albedo, float3 positionWS, bool interior)
{
    float2 atlasPx = pane * float2(128.0, 256.0);
    float2 dx = ddx(atlasPx), dy = ddy(atlasPx);
    float lod = clamp(0.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1e-8)), 0.0, 4.0);

    uint kind;
    float lean;
    MogulNightDecode(night, kind, lean);
    uint lightClass = userValue & 0xFFu;
    float level = MogulNightPartLevelAt(kind, lightClass, userValue >> 8, night.x, _MogulNightSun.x, _MogulNightSun.y);
    if (level <= 0.0)
    {
        return 0.0;
    }

    float3 warm = lerp(_MogulNightWarm.rgb, _MogulNightNeutral.rgb, MogulNightWarmthT(night.x, lean));
    float2 d = (pane - 0.5) * 2.0;
    if (kind == MOGUL_NIGHT_PART_WINDOW)
    {
        float3 c = warm * (MogulNightBrightness(night.x) * level * _MogulNightTuningD.z);
        if (interior)
        {
            c *= lerp(0.55, 1.0, 1.0 - saturate(dot(d, d) * 0.5));
        #if !defined(_MOGUL_DETAIL_LOW)
            uint cell = MogulNightInteriorCell(lightClass, night.x);
            float2 uv = (float2(cell % 4u, 1u - cell / 4u) + clamp(pane, 0.04, 0.96)) * float2(0.25, 0.5);
            // The sheet's cells average about 0.7: x 1.3 keeps a lit window about as bright as the flat glow.
            c *= SAMPLE_TEXTURE2D_LOD(_MogulInteriorAtlas, sampler_MogulInteriorAtlas, uv, lod).rgb * 1.3;
        #endif
        }

        return c;
    }

    if (kind == MOGUL_NIGHT_PART_NEON)
    {
        return albedo * (level * _MogulNightParts.x);
    }

    if (kind == MOGUL_NIGHT_PART_POOL)
    {
        float k = 1.0 - saturate(dot(d, d));
        float fade = 1.0 - saturate((distance(positionWS, _WorldSpaceCameraPos) - _MogulNightParts.z)
            / max(_MogulNightParts.w - _MogulNightParts.z, 1e-3));
        return warm * (level * _MogulNightParts.y * k * k * fade);
    }

    return warm * (level * _MogulNightParts.x);
}
#endif

#endif
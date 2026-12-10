// The one snow-coverage formula (design §9), shared by Mogul/Terrain and Mogul/SnowLit.
// Mirrors Mogul.Simulation.Snow.SnowCoverage; keep the two in step (a play-mode test compares them).
#ifndef MOGUL_SNOW_INCLUDED
#define MOGUL_SNOW_INCLUDED

// Globals, set by the snow presenter.
float _MogulNewSnowCm;            // new snow since the start of the game, in cm
float4 _MogulSnowMaskBounds;      // xy = world X/Z of the mask's corner, zw = its size in metres
float4 _MogulSnowColour;          // design token `snow`, alpha 1 when set
float4 _MogulSnowShadeColour;     // design token `sky`, alpha 1 when set
TEXTURE2D(_MogulSnowMask);        // R = susceptibility, G = standing base cover, B = steepness (30°–70° → 0–1)
SAMPLER(sampler_MogulSnowMask);

#define MOGUL_SNOW_EDGE 0.05
#define MOGUL_GROUND_FULL_CM 10.0
#define MOGUL_OBJECT_FULL_CM 5.0
#define MOGUL_ROCK_BARE_START 40.0
#define MOGUL_ROCK_BARE_LIMIT 55.5
#define MOGUL_ROCK_EDGE 1.0
#define MOGUL_STEEPNESS_MIN 30.0
#define MOGUL_STEEPNESS_MAX 70.0

float MogulSnowRemap(float noise)
{
    return MOGUL_SNOW_EDGE + saturate(noise) * (1.0 - 2.0 * MOGUL_SNOW_EDGE);
}

float MogulGroundLevel(float groundBase, float newSnowCm)
{
    return saturate(groundBase + (1.0 - groundBase) * max(0.0, newSnowCm) / MOGUL_GROUND_FULL_CM);
}

// The mask's B channel back to degrees (SnowCoverage.DecodeSteepness).
float MogulDecodeSteepness(float encoded)
{
    return MOGUL_STEEPNESS_MIN + saturate(encoded) * (MOGUL_STEEPNESS_MAX - MOGUL_STEEPNESS_MIN);
}

// 1 on ground steeper than the bare limit, which rises from 40° to 55.5° over 10 cm of new snow (SnowCoverage.Rock).
float MogulRock(float steepness, float newSnowCm)
{
    float limit = lerp(MOGUL_ROCK_BARE_START, MOGUL_ROCK_BARE_LIMIT, saturate(max(0.0, newSnowCm) / MOGUL_GROUND_FULL_CM));
    return smoothstep(limit - MOGUL_ROCK_EDGE, limit, steepness);
}

// steepnessEncoded: the mask's B channel.
float MogulGroundCoverage(float groundBase, float susceptibility, float steepnessEncoded, float newSnowCm)
{
    float s = MogulSnowRemap(susceptibility);
    float c = MogulGroundLevel(groundBase, newSnowCm);
    return smoothstep(s - MOGUL_SNOW_EDGE, s + MOGUL_SNOW_EDGE, c) * (1.0 - MogulRock(MogulDecodeSteepness(steepnessEncoded), newSnowCm));
}

float MogulRoof(float normalY)
{
    return smoothstep(0.55, 0.75, normalY);
}

float MogulObjectLevel(float baseSnow, float newSnowCm)
{
    return saturate(baseSnow + (1.0 - baseSnow) * max(0.0, newSnowCm) / MOGUL_OBJECT_FULL_CM);
}

float MogulObjectCoverage(float normalY, float baseSnow, float noise, float newSnowCm)
{
    float n = MogulSnowRemap(noise);
    return MogulRoof(normalY) * smoothstep(n - MOGUL_SNOW_EDGE, n + MOGUL_SNOW_EDGE, MogulObjectLevel(baseSnow, newSnowCm));
}

// Snow albedo: token `snow` in sunlight towards token `sky` in shade and on north faces (+Z is north).
float3 MogulSnowAlbedo(float3 normalWS)
{
    float3 snow = _MogulSnowColour.a > 0.0 ? _MogulSnowColour.rgb : float3(1.0, 1.0, 1.0);
    float3 shade = _MogulSnowShadeColour.a > 0.0 ? _MogulSnowShadeColour.rgb : float3(0.612, 0.784, 0.933);
    float3 n = normalize(normalWS);
#if defined(SHADERGRAPH_PREVIEW)
    float3 l = normalize(float3(0.5, 0.7, -0.5));
#else
    float3 l = normalize(_MainLightPosition.xyz);
#endif
    float sun = saturate(dot(n, l));
    float north = saturate(n.z);
    float t = saturate((1.0 - sun) * 0.75 + north * 0.35);
    return lerp(snow, shade, t);
}

// The mask at a world position; without a mask the whole map counts as snowed-in mountain.
float4 MogulSnowMaskAt(float3 positionWS)
{
    if (_MogulSnowMaskBounds.z <= 0.0)
    {
        return float4(0.5, 1.0, 0.0, 0.0);
    }

    float2 uv = (positionWS.xz - _MogulSnowMaskBounds.xy) / _MogulSnowMaskBounds.zw;
    return SAMPLE_TEXTURE2D(_MogulSnowMask, sampler_MogulSnowMask, uv);
}

// --- Map overlay tint (game-ui-map-overlays design §2) ------------------------------------------------------------
// Globals, set by TerrainOverlayRenderer. With _MogulOverlayOn at 0 (no tint overlay on) the terrain pays one uniform compare.
float _MogulOverlayOn;
float4 _MogulOverlayBounds;       // xy = world X/Z of the grid's corner, zw = its size in metres
float4 _MogulOverlayCells;        // xy = cells along X and Z, zw = 1 / cells
float4 _MogulOverlayPalette[8];   // per class: rgb and opacity; class 0 is never tinted
float4 _MogulOverlayStyle[8];     // per class: x = 1 for hatched
float4 _MogulOverlayOutline;      // the line where two classes meet (token `ink`)
TEXTURE2D(_MogulOverlayClasses);  // R8: class index / 255 per cell

#define MOGUL_OVERLAY_HATCH_PERIOD 6.0
#define MOGUL_OVERLAY_EDGE 0.1

int MogulOverlayClassAt(int2 cell)
{
    cell = clamp(cell, int2(0, 0), (int2)_MogulOverlayCells.xy - 1);
    return (int)round(LOAD_TEXTURE2D(_MogulOverlayClasses, cell).r * 255.0);
}

// Mirrors TerrainOverlayRenderer.TintAt (plus the class-edge line).
float3 MogulOverlayTint(float3 color, float3 positionWS)
{
    if (_MogulOverlayOn < 0.5)
    {
        return color;
    }

    float2 cellF = (positionWS.xz - _MogulOverlayBounds.xy) / max(_MogulOverlayBounds.zw, 1e-3) * _MogulOverlayCells.xy;
    int2 cell = (int2)floor(cellF);
    if (cell.x < 0 || cell.y < 0 || cell.x >= (int)_MogulOverlayCells.x || cell.y >= (int)_MogulOverlayCells.y)
    {
        return color;
    }

    int k = clamp(MogulOverlayClassAt(cell), 0, 7);
    float2 f = frac(cellF);
    bool edge = (f.x < MOGUL_OVERLAY_EDGE && MogulOverlayClassAt(cell + int2(-1, 0)) != k)
        || (f.x > 1.0 - MOGUL_OVERLAY_EDGE && MogulOverlayClassAt(cell + int2(1, 0)) != k)
        || (f.y < MOGUL_OVERLAY_EDGE && MogulOverlayClassAt(cell + int2(0, -1)) != k)
        || (f.y > 1.0 - MOGUL_OVERLAY_EDGE && MogulOverlayClassAt(cell + int2(0, 1)) != k);
    if (k > 0)
    {
        float4 tint = _MogulOverlayPalette[k];
        float a = tint.a;
        if (_MogulOverlayStyle[k].x > 0.5)
        {
            float s = frac((positionWS.x + positionWS.z) / MOGUL_OVERLAY_HATCH_PERIOD);
            a = s < 0.35 ? min(1.0, a * 2.2) : a * 0.6;
        }

        color = lerp(color, tint.rgb, a);
    }

    if (edge)
    {
        color = lerp(color, _MogulOverlayOutline.rgb, 0.6);
    }

    return color;
}

// Shader Graph entry point for the terrain: snow cover, then the map overlay tint on top.
void MogulTerrainSnow_float(float3 BaseColor, float3 PositionWS, float3 NormalWS, out float3 Color, out float Coverage)
{
    float4 mask = MogulSnowMaskAt(PositionWS);
    Coverage = MogulGroundCoverage(mask.g, mask.r, mask.b, _MogulNewSnowCm);
    Color = MogulOverlayTint(lerp(BaseColor, MogulSnowAlbedo(NormalWS), Coverage), PositionWS);
}

void MogulTerrainSnow_half(half3 BaseColor, half3 PositionWS, half3 NormalWS, out half3 Color, out half Coverage)
{
    float3 c;
    float cov;
    MogulTerrainSnow_float(BaseColor, PositionWS, NormalWS, c, cov);
    Color = c;
    Coverage = cov;
}

// Evenly spread noise in 0–1, constant over world cells of 1/3 m, so roofs fill in small patches and
// the covered share follows SnowCoverage exactly.
float MogulObjectNoise(float3 positionWS)
{
    int3 cell = (int3)floor(positionWS * 3.0);
    uint h = (uint)cell.x * 73856093u ^ (uint)cell.y * 19349663u ^ (uint)cell.z * 83492791u;
    uint state = h * 747796405u + 2891336453u;
    uint word = ((state >> ((state >> 28u) + 4u)) ^ state) * 277803737u;
    word = (word >> 22u) ^ word;
    return (word & 0xFFFFFFu) / 16777216.0;
}

// Shader Graph entry point for Mogul/SnowLit: roofs and other upward faces collect snow, walls never do.
// _SNOWMODE_FIXED (material keyword) switches from the global formula to FixedCoverage (the _FixedCoverage
// property; apartment design §4): the material sets the level itself and the global new snow is ignored.
// Mirrors SnowCoverage.ObjectFixed (SnowLitFixedModeTests compares them).
void MogulObjectSnow_float(float3 BaseColor, float3 PositionWS, float3 NormalWS, float BaseSnow, float FixedCoverage, out float3 Color, out float Coverage)
{
    float3 n = normalize(NormalWS);
#if defined(_SNOWMODE_FIXED)
    float threshold = MogulSnowRemap(MogulObjectNoise(PositionWS));
    Coverage = MogulRoof(n.y) * smoothstep(threshold - MOGUL_SNOW_EDGE, threshold + MOGUL_SNOW_EDGE, saturate(FixedCoverage));
#else
    Coverage = MogulObjectCoverage(n.y, BaseSnow, MogulObjectNoise(PositionWS), _MogulNewSnowCm);
#endif
    Color = lerp(BaseColor, MogulSnowAlbedo(n), Coverage);
}

void MogulObjectSnow_half(half3 BaseColor, half3 PositionWS, half3 NormalWS, half BaseSnow, half FixedCoverage, out half3 Color, out half Coverage)
{
    float3 c;
    float cov;
    MogulObjectSnow_float(BaseColor, PositionWS, NormalWS, BaseSnow, FixedCoverage, c, cov);
    Color = c;
    Coverage = cov;
}

#endif

// The detail surface of converted models (game-art-detail-foundation design D1-D5), shared by Mogul/PaletteDetail
// and Mogul/SnowLitDetail. A converted model carries:
//   UV0 (TEXCOORD0)  palette swatch centre
//   UV1 (TEXCOORD1)  `Detail` planar coordinates in metres along the face normal's dominant axis
//   UV2 (TEXCOORD2)  `NightLight`: x = part seed (0 = not lit), y = night kind + 0.5 + warmth lean
//   UV3 (TEXCOORD3)  `NightPane`: u, v 0..1 across the pane or light-pool disc (game-art-detail-night-look D1)
//   COLOR            R = baked AO with weathering, G = detail kind index / 255
// The kind picks the slice of the detail texture arrays (tint in R, smoothness in G; tangent-space normal) and its
// tile size. Include after Core.hlsl.
#ifndef MOGUL_DETAIL_INCLUDED
#define MOGUL_DETAIL_INCLUDED

TEXTURE2D_ARRAY(_DetailMap);
SAMPLER(sampler_DetailMap);
TEXTURE2D_ARRAY(_DetailNormalMap);
SAMPLER(sampler_DetailNormalMap);

#define MOGUL_DETAIL_SLICES 16
#define MOGUL_DETAIL_KIND_SNOW 9

// The kind table (DetailKinds.json / DetailKinds.asset): x = 1 / tile u (m), y = 1 / tile v (m), z = smoothness,
// w = metallic. Keep in step with the table; DetailShaderParityTests compares the two. Every slice holds a kind;
// slice 14 (`needles`) carries an alpha cutout in the tint map's A (game-art-detail-nature D3).
static const float4 MogulDetailKinds[MOGUL_DETAIL_SLICES] =
{
    float4(1.0 / 2.0,  1.0 / 2.0,  0.2,  0.0), // 0  plain
    float4(1.0 / 1.92, 1.0 / 1.92, 0.25, 0.0), // 1  planks_h
    float4(1.0 / 2.0,  1.0 / 2.0,  0.25, 0.0), // 2  planks_v
    float4(1.0 / 1.1,  1.0 / 1.1,  0.4,  0.0), // 3  louvre
    float4(1.0 / 1.0,  1.0 / 1.0,  0.08, 0.0), // 4  plaster
    float4(1.0 / 2.0,  1.0 / 2.08, 0.3,  0.0), // 5  shingle
    float4(1.0 / 1.0,  1.0 / 1.0,  0.2,  0.0), // 6  logends
    float4(1.0 / 2.0,  1.0 / 2.0,  0.55, 0.5), // 7  metal
    float4(1.0 / 2.6,  1.0 / 2.6,  0.92, 0.0), // 8  glass
    float4(1.0 / 5.0,  1.0 / 5.0,  0.45, 0.0), // 9  snow
    float4(1.0 / 0.5,  1.0 / 0.5,  0.15, 0.0), // 10 fabric
    float4(1.0 / 2.0,  1.0 / 2.0,  0.1,  0.0), // 11 concrete
    float4(1.0 / 0.4,  1.0 / 0.6,  0.45, 0.3), // 12 ladder
    float4(1.0 / 2.0,  1.0 / 2.0,  0.15, 0.0), // 13 asphalt
    float4(1.0 / 0.6,  1.0 / 0.6,  0.25, 0.0), // 14 needles
    float4(1.0 / 2.0,  1.0 / 2.0,  0.15, 0.0), // 15 strata
};

// Snow by AO (design D5, look-and-feel §8.3): linear shade blue in the folds to snow white on top, by AO^1.6.
#define MOGUL_DETAIL_SNOW_SHADE float3(0.42, 0.6, 0.86)
#define MOGUL_DETAIL_SNOW_WHITE float3(0.96, 0.975, 1.0)

// The kind index from the vertex colour's G; an index the table does not hold reads as `plain` (0).
float MogulDetailKind(float colourG)
{
    float kind = round(saturate(colourG) * 255.0);
    return kind < MOGUL_DETAIL_SLICES ? kind : 0.0;
}

// The directions in which the `Detail` u and v grow on a face, in Unity object space (design D4.4), from the
// object-space normal. The rule is mogul_blender.detail_uv in Blender's frame (Z up, front towards -Y); the FBX
// export and import map Blender (x, y, z) to Unity (x, z, y). DetailTestScene (C#) mirrors this; DetailSamplePlayTests checks it
// against the imported mesh.
void MogulDetailAxes(float3 normalOS, out float3 uAxisOS, out float3 vAxisOS)
{
    float3 nb = normalOS.xzy;
    float3 a = abs(nb);
    float3 ub, vb;
    if (a.z >= a.x && a.z >= a.y)
    {
        if (a.x < 1e-3 && a.y < 1e-3)
        {
            ub = float3(1, 0, 0);
            vb = float3(0, 1, 0);
        }
        else if (a.y >= a.x)
        {
            ub = float3(1, 0, 0);
            vb = float3(0, nb.y >= 0.0 ? -1.0 : 1.0, 0);
        }
        else
        {
            ub = float3(0, 1, 0);
            vb = float3(nb.x >= 0.0 ? -1.0 : 1.0, 0, 0);
        }
    }
    else if (a.y >= a.x)
    {
        ub = float3(1, 0, 0);
        vb = float3(0, 0, 1);
    }
    else
    {
        ub = float3(0, 1, 0);
        vb = float3(0, 0, 1);
    }

    uAxisOS = ub.xzy;
    vAxisOS = vb.xzy;
}

struct MogulDetailSurface
{
    float3 albedo;      // palette x tint x AO (snow: the AO-driven snow colour x tint)
    half smoothness;
    half metallic;
    float3 normalWS;    // with the detail normal (the geometric normal on the Low tier)
};

// paletteColour: the palette sample x base colour. detailUv: UV1 in metres. ao, kind: from the vertex colour.
// tangentWS / bitangentWS: the world directions of MogulDetailAxes (any length).
MogulDetailSurface MogulDetailSurfaceAt(float3 paletteColour, float2 detailUv, float ao, float kind, float3 normalWS,
    float3 tangentWS, float3 bitangentWS)
{
    MogulDetailSurface s;
    uint k = (uint)kind;
    float4 entry = MogulDetailKinds[k];
    float2 uv = detailUv * entry.xy;
    half4 detail = SAMPLE_TEXTURE2D_ARRAY(_DetailMap, sampler_DetailMap, uv, k);
    float3 n = normalize(normalWS);

    float3 base = k == MOGUL_DETAIL_KIND_SNOW
        ? lerp(MOGUL_DETAIL_SNOW_SHADE, MOGUL_DETAIL_SNOW_WHITE, pow(saturate(ao), 1.6))
        : paletteColour * ao;
    s.albedo = base * detail.r;
    s.metallic = entry.w;
#if defined(_MOGUL_DETAIL_LOW)
    s.smoothness = entry.z;
    s.normalWS = n;
#else
    s.smoothness = detail.g;
    half3 nts = UnpackNormal(SAMPLE_TEXTURE2D_ARRAY(_DetailNormalMap, sampler_DetailNormalMap, uv, k));
    float3 t = tangentWS - n * dot(n, tangentWS);
    float3 b = bitangentWS - n * dot(n, bitangentWS);
    t *= rsqrt(max(dot(t, t), 1e-8));
    b *= rsqrt(max(dot(b, b), 1e-8));
    s.normalWS = normalize(t * nts.x + b * nts.y + n * nts.z);
#endif
    return s;
}

#endif

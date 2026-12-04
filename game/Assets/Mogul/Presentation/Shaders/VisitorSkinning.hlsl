// Visitor bone-texture skinning (assets-visitor-characters design §3, §6; docs/engine.md §7 "Visitor rendering").
// Shared by the Mogul/Visitor shader, the visitor cull compute pass and the skinning check compute shader, so the
// play-mode test validates exactly the maths the vertex shader runs.
#ifndef MOGUL_VISITOR_SKINNING_INCLUDED
#define MOGUL_VISITOR_SKINNING_INCLUDED

#define VISITOR_FPS 30.0
#define VISITOR_TEXELS_PER_BONE 2

// Must match Mogul.Presentation.Visitors.VisitorGpuInstance (64 bytes).
struct VisitorInstance
{
    float3 position;   // character-space origin (between the feet) in world space
    float yaw;         // radians about +Y
    float scale;       // uniform height scale
    uint character;    // index into VisitorCharacterSet.Characters
    uint clipA;        // clip table index, already for this visitor's proportion
    float timeA;       // seconds into clip A
    uint clipB;
    float timeB;
    float blend;       // weight of clip B (0 = clip A only, 1 = clip B only)
    uint coloursLo;    // jacket | trousers << 8 | headwear << 16 | accent << 24
    uint coloursHi;    // equipment | skin << 8 | hair << 16
    uint flags;        // bit 0: mirrored in character-space X (VisitorGpuInstance.FlagMirror)
    uint pad1;
    uint pad2;
};

Texture2D<float4> _VisitorBones;            // RGBAHalf, 2 texels per bone per row
StructuredBuffer<uint2> _VisitorClips;      // per clip: start row, frame count

uint VisitorClipRow(uint clip, float time)
{
    uint2 c = _VisitorClips[clip];
    int frame = (int)floor(max(time, 0.0) * VISITOR_FPS);
    return c.x + ((uint)frame % max(c.y, 1u));
}

float3 VisitorRotate(float4 q, float3 v)
{
    float3 t = 2.0 * cross(q.xyz, v);
    return v + q.w * t + cross(q.xyz, t);
}

// One bone's skin transform, blended between the rows of clip A and clip B.
void VisitorBone(uint bone, uint rowA, uint rowB, float blend, out float4 q, out float4 ts)
{
    uint x = bone * VISITOR_TEXELS_PER_BONE;
    float4 qB = _VisitorBones.Load(int3(x, rowB, 0));
    float4 tB = _VisitorBones.Load(int3(x + 1, rowB, 0));
    if (blend < 1.0)
    {
        float4 qA = _VisitorBones.Load(int3(x, rowA, 0));
        float4 tA = _VisitorBones.Load(int3(x + 1, rowA, 0));
        qB = lerp(dot(qA, qB) < 0.0 ? -qA : qA, qB, blend);
        tB = lerp(tA, tB, blend);
    }
    q = normalize(qB);
    ts = tB;
}

// Skins a raw FBX mesh-space vertex into character space with up to `influences` (1, 2 or 4) weights. Unity stores
// a vertex's weights sorted largest first, so dropping the tail and renormalising keeps the dominant bones.
void VisitorSkin(VisitorInstance inst, float3 position, float3 normal, uint4 indices, float4 weights, uint influences,
    out float3 skinnedPosition, out float3 skinnedNormal)
{
    uint rowA = VisitorClipRow(inst.clipA, inst.timeA);
    uint rowB = VisitorClipRow(inst.clipB, inst.timeB);
    float blend = saturate(inst.blend);

    float4 w = weights;
    if (influences < 4) w.zw = 0.0;
    if (influences < 2) w.y = 0.0;
    float total = w.x + w.y + w.z + w.w;
    w = total > 1e-5 ? w / total : float4(1.0, 0.0, 0.0, 0.0);

    skinnedPosition = 0.0;
    skinnedNormal = 0.0;
    [unroll]
    for (uint i = 0; i < 4; i++)
    {
        if (w[i] > 0.0)
        {
            float4 q;
            float4 ts;
            VisitorBone(indices[i], rowA, rowB, blend, q, ts);
            skinnedPosition += w[i] * (ts.w * VisitorRotate(q, position) + ts.xyz);
            skinnedNormal += w[i] * VisitorRotate(q, normal);
        }
    }
}

// Character space to world space: optional mirror in X (the other T-bar place), uniform height scale, yaw about +Y, then the instance position.
float3 VisitorToWorld(VisitorInstance inst, float3 p)
{
    float s, c;
    sincos(inst.yaw, s, c);
    if (inst.flags & 1u) p.x = -p.x;
    p *= inst.scale;
    return inst.position + float3(c * p.x + s * p.z, p.y, -s * p.x + c * p.z);
}

float3 VisitorDirToWorld(VisitorInstance inst, float3 d)
{
    float s, c;
    sincos(inst.yaw, s, c);
    if (inst.flags & 1u) d.x = -d.x;
    return float3(c * d.x + s * d.z, d.y, -s * d.x + c * d.z);
}

// Palette swatch index of a colour region 0-6 (VisitorAppearance.PackedColours order).
uint VisitorSwatch(VisitorInstance inst, uint region)
{
    uint word = region < 4 ? inst.coloursLo : inst.coloursHi;
    return (word >> ((region & 3u) * 8u)) & 0xFFu;
}

// MogulPalette.png: 8 x 8 swatches, index = row * 8 + column, row 0 at the bottom.
float2 VisitorSwatchUV(uint swatch)
{
    return (float2(swatch % 8u, swatch / 8u) + 0.5) / 8.0;
}

#endif

// A small URP lit path shared by the hand-written Mogul lit shaders (slope snow, slope markers): the same
// UniversalFragmentPBR lighting (main light with received shadows, additional lights, ambient SH, fog) the Shader
// Graph Lit target uses, so these surfaces darken with the daylight cycle exactly like the terrain.
// Include after Core.hlsl; pulls in Lighting.hlsl.
#ifndef MOGUL_SIMPLE_LIT_INCLUDED
#define MOGUL_SIMPLE_LIT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// MogulLit plus self-emission (night lights): added before fog like the URP Lit emission.
half4 MogulLitEmissive(float3 albedo, half smoothness, float3 emission, float3 positionWS, float4 positionCS, float3 normalWS, half fogFactor)
{
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.positionCS = positionCS;
    inputData.normalWS = normalize(normalWS);
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(positionWS);
    inputData.shadowCoord = TransformWorldToShadowCoord(positionWS);
    inputData.fogCoord = fogFactor;
    inputData.bakedGI = SampleSH(inputData.normalWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    inputData.shadowMask = half4(1, 1, 1, 1);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = albedo;
    surface.metallic = 0;
    surface.specular = half3(0, 0, 0);
    surface.smoothness = smoothness;
    surface.occlusion = 1;
    surface.alpha = 1;
    surface.normalTS = half3(0, 0, 1);
    surface.emission = emission;

    half4 color = UniversalFragmentPBR(inputData, surface);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = 1;
    return color;
}

// The full surface of the detail shaders (game-art-detail-foundation D4): metallic and a per-pixel normal (already
// in world space, the detail normal map applied); the vertex AO is multiplied into the albedo by the caller.
half4 MogulLitSurface(float3 albedo, half metallic, half smoothness, float3 emission, float3 positionWS, float4 positionCS,
    float3 normalWS, half fogFactor)
{
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.positionCS = positionCS;
    inputData.normalWS = normalize(normalWS);
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(positionWS);
    inputData.shadowCoord = TransformWorldToShadowCoord(positionWS);
    inputData.fogCoord = fogFactor;
    inputData.bakedGI = SampleSH(inputData.normalWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    inputData.shadowMask = half4(1, 1, 1, 1);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = albedo;
    surface.metallic = metallic;
    surface.specular = half3(0, 0, 0);
    surface.smoothness = smoothness;
    surface.occlusion = 1;
    surface.alpha = 1;
    surface.normalTS = half3(0, 0, 1);
    surface.emission = emission;

    half4 color = UniversalFragmentPBR(inputData, surface);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = 1;
    return color;
}

half4 MogulLit(float3 albedo, half smoothness, float3 positionWS, float4 positionCS, float3 normalWS, half fogFactor)
{
    return MogulLitEmissive(albedo, smoothness, float3(0, 0, 0), positionWS, positionCS, normalWS, fogFactor);
}

#endif

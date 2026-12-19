// The detail variant of the snow-collecting roof material (BuildingRoofDetail_<level>.mat, game-art-detail-foundation
// design D4): the Mogul/SnowLit behaviour (MogulSnow.hlsl object coverage, the FIXED snow mode of the building roof
// levels, smoothness 0.5 under the snow) on a base colour that carries the detail of MogulDetail.hlsl: palette x detail
// tint x vertex AO, with the detail normal and smoothness where the snow leaves the roof bare. Snow coverage uses the
// geometric normal, so shingle relief never makes the cover patchy.
//
// Nature (game-art-detail-nature design D2, D6): MogulNatureDetail.mat enables _MOGUL_ALPHA_CLIP (cutoff 0.5 on the
// detail tint map's A, both faces drawn with the back face's normal flipped, the clip in every pass, shadows
// included) and the shrub sink: vertices with vertex colour B = 1 sink by min(new snow / 30 cm, 1) x _ShrubSinkHeight,
// so shrubs poke through thin snow and are gone at 30 cm. MogulRockDetail.mat is this shader with no standing snow
// and no clip. Buildings leave both off and pay nothing (vertex colour B is 0 on every other model).
Shader "Mogul/SnowLitDetail"
{
    Properties
    {
        [MainTexture] _BaseMap ("Palette", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _BaseSnow ("Base Snow", Range(0, 1)) = 0
        _FixedCoverage ("Fixed Coverage", Range(0, 1)) = 0
        [Toggle(_SNOWMODE_FIXED)] _SNOWMODE_FIXED ("Fixed snow mode", Float) = 0
        [Toggle(_MOGUL_ALPHA_CLIP)] _AlphaClip ("Alpha clip (nature cards)", Float) = 0
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _ShrubSinkHeight ("Shrub sink at 30 cm new snow (m)", Float) = 2
        [NoScaleOffset] _DetailMap ("Detail (tint R, smoothness G, alpha A)", 2DArray) = "" {}
        [NoScaleOffset] _DetailNormalMap ("Detail normal", 2DArray) = "" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BaseSnow;
            half _FixedCoverage;
            half _Cutoff;
            float _ShrubSinkHeight;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        #include "MogulSnow.hlsl"
        #include "MogulDetail.hlsl"

        // New snow at which a shrub has sunk by its full height (design D6).
        #define MOGUL_SHRUB_GONE_CM 30.0

        // The object-space position after the shrub sink (vertex colour B marks shrub vertices).
        float3 MogulNatureSink(float3 positionOS, float shrub)
        {
            float sink = saturate(_MogulNewSnowCm / MOGUL_SHRUB_GONE_CM) * _ShrubSinkHeight * saturate(shrub);
            return positionOS - float3(0.0, sink, 0.0);
        }

        // Discards the texels of the kind's cell whose alpha is under the cutoff (nature cards only).
        void MogulNatureClip(float2 detailUv, float kind)
        {
        #if defined(_MOGUL_ALPHA_CLIP)
            uint k = (uint)kind;
            half alpha = SAMPLE_TEXTURE2D_ARRAY(_DetailMap, sampler_DetailMap, detailUv * MogulDetailKinds[k].xy, k).a;
            clip(alpha - _Cutoff);
        #endif
        }

        struct DepthAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 colour : COLOR;
            float2 detailUv : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct DepthVaryings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float2 detailUv : TEXCOORD1;
            nointerpolation float kind : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        DepthVaryings DepthVertex(DepthAttributes input)
        {
            DepthVaryings output = (DepthVaryings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.positionCS = TransformObjectToHClip(MogulNatureSink(input.positionOS.xyz, input.colour.b));
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.detailUv = input.detailUv;
            output.kind = MogulDetailKind(input.colour.g);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma require 2darray
            #pragma vertex RoofVertex
            #pragma fragment RoofFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ _MOGUL_DETAIL_LOW
            #pragma shader_feature_local_fragment _SNOWMODE_FIXED
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _MOGUL_ALPHA_CLIP
            #pragma instancing_options renderinglayer

            #include "MogulSimpleLit.hlsl"
            #include "MogulNightLights.hlsl"
            #include "MogulSnow.hlsl"
            #include "MogulDetail.hlsl"
            #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            // The smoothness of Mogul/SnowLit (its graph's constant), used under the snow.
            #define MOGUL_ROOF_SNOW_SMOOTHNESS 0.5

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 colour : COLOR;
                float2 uv : TEXCOORD0;
                float2 detailUv : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;                  // xy palette, zw detail (m)
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half3 tangentWS : TEXCOORD3;
                half3 bitangentWS : TEXCOORD4;
                half2 fogAo : TEXCOORD5;                // x fog, y AO
                nointerpolation float kind : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings RoofVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(MogulNatureSink(input.positionOS.xyz, input.colour.b));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 uAxis, vAxis;
                MogulDetailAxes(input.normalOS, uAxis, vAxis);
                output.tangentWS = TransformObjectToWorldDir(uAxis, false);
                output.bitangentWS = TransformObjectToWorldDir(vAxis, false);
                output.uv = float4(TRANSFORM_TEX(input.uv, _BaseMap), input.detailUv);
                output.fogAo = half2(ComputeFogFactor(output.positionCS.z), input.colour.r);
                output.kind = MogulDetailKind(input.colour.g);
                return output;
            }

            half4 RoofFragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                MogulNatureClip(input.uv.zw, input.kind);
            #if defined(_MOGUL_ALPHA_CLIP)
                input.normalWS = IS_FRONT_VFACE(face, input.normalWS, -input.normalWS);
            #endif
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(input.positionCS);
            #endif
                if (_MogulNightMaskBake > 0.5)
                {
                    return half4(0.0, 0.0, 0.0, 1.0);
                }

                float3 palette = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy).rgb * _BaseColor.rgb;
                MogulDetailSurface s = MogulDetailSurfaceAt(palette, input.uv.zw, input.fogAo.y, input.kind,
                    input.normalWS, input.tangentWS, input.bitangentWS);
                float3 geometric = normalize(input.normalWS);
                float3 colour;
                float coverage;
                MogulObjectSnow_float(s.albedo, input.positionWS, geometric, _BaseSnow, _FixedCoverage, colour, coverage);
                float3 normalWS = normalize(lerp(s.normalWS, geometric, coverage));
                half smoothness = lerp(s.smoothness, MOGUL_ROOF_SNOW_SMOOTHNESS, coverage);
                half metallic = lerp(s.metallic, 0.0, coverage);
                return MogulLitSurface(colour, metallic, smoothness, float3(0, 0, 0), input.positionWS, input.positionCS,
                    normalWS, input.fogAo.x);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull [_Cull]
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _MOGUL_ALPHA_CLIP
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            float3 _LightDirection;
            float3 _LightPosition;

            DepthVaryings ShadowVertex(DepthAttributes input)
            {
                DepthVaryings output = (DepthVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 positionWS = TransformObjectToWorld(MogulNatureSink(input.positionOS.xyz, input.colour.b));
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS)));
                output.normalWS = normalWS;
                output.detailUv = input.detailUv;
                output.kind = MogulDetailKind(input.colour.g);
                return output;
            }

            half4 ShadowFragment(DepthVaryings input) : SV_Target
            {
                MogulNatureClip(input.detailUv, input.kind);
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(input.positionCS);
            #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull [_Cull]
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _MOGUL_ALPHA_CLIP
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            half DepthFragment(DepthVaryings input) : SV_Target
            {
                MogulNatureClip(input.detailUv, input.kind);
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(input.positionCS);
            #endif
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment NormalsFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _MOGUL_ALPHA_CLIP
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            half4 NormalsFragment(DepthVaryings input) : SV_Target
            {
                MogulNatureClip(input.detailUv, input.kind);
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(input.positionCS);
            #endif
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

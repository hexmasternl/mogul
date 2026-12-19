// The shared body material of converted models (MogulPaletteDetail.mat, game-art-detail-foundation design D4): the
// behaviour of Mogul/Palette (palette x base colour, UniversalFragmentPBR through MogulSimpleLit, the night-light
// term, the window-mask bake, every pass, instancing and SRP batcher) plus the surface detail of MogulDetail.hlsl:
// the detail tint and smoothness of the face's kind at UV1 / tile size, the detail normal on a planar tangent frame,
// the baked vertex AO, and the AO-driven snow colour. Night data: NightLight in UV2 (TEXCOORD2), NightPane in UV3 (TEXCOORD3), never UV1 (game-art-detail-night-look D1).
Shader "Mogul/PaletteDetail"
{
    Properties
    {
        [MainTexture] _BaseMap ("Palette", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [HideInInspector] _MogulUserValue ("Night user value (instanced draws)", Integer) = 0
        _PaintTint ("Paint tint (vertex colour B = 1)", Color) = (1, 1, 1, 1)
        [HideInInspector] _LampLit ("Vehicle lamps lit (0..1, per draw)", Float) = 0
        [NoScaleOffset] _DetailMap ("Detail (tint R, smoothness G)", 2DArray) = "" {}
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
            int _MogulUserValue;      // night-light user value for instanced draws (0: the renderer's own)
            half4 _PaintTint;         // multiplies the swatch where vertex colour B (the paint mask) is 1 (game-art-detail-cars-buses D5)
            half _LampLit;            // vehicle lamp lenses: 0 lens swatch, 1 glowing (game-art-detail-cars-buses D6)
        CBUFFER_END

        // Instanced draws have no renderer user value; their presenters pass the packed night class and seed in
        // _MogulUserValue through the batch's property block (game-art-detail-infrastructure design D9).
        uint MogulUserValue()
        {
            return _MogulUserValue != 0 ? asuint(_MogulUserValue) : unity_RendererUserValue;
        }

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        #include "MogulNightLights.hlsl"

        struct DepthAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 night : TEXCOORD2;   // NightLight: unlit light pools collapse in every pass
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct DepthVaryings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        DepthVaryings DepthVertex(DepthAttributes input)
        {
            DepthVaryings output = (DepthVaryings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.positionCS = MogulNightPoolCollapse(TransformObjectToHClip(input.positionOS.xyz), input.night,
                MogulUserValue(), TransformObjectToWorld(float3(0.0, 0.0, 0.0)));
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma require 2darray
            #pragma vertex DetailVertex
            #pragma fragment DetailFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ _MOGUL_DETAIL_LOW
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer

            #include "MogulSimpleLit.hlsl"
            #include "MogulNightLights.hlsl"
            #include "MogulDetail.hlsl"
            #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 colour : COLOR;
                float2 uv : TEXCOORD0;
                float2 detailUv : TEXCOORD1;
                float2 night : TEXCOORD2;                    // NightLight: seed, kind + 0.5 + lean
                float2 pane : TEXCOORD3;                     // NightPane
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;                       // xy palette, zw detail (m)
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half3 tangentWS : TEXCOORD3;
                half3 bitangentWS : TEXCOORD4;
                half3 fogAo : TEXCOORD5;                     // x fog, y AO, z paint mask
                nointerpolation float3 seedKind : TEXCOORD6; // x night seed, y detail kind, z night code
                float2 pane : TEXCOORD7;                     // NightPane
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DetailVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = MogulNightPoolCollapse(TransformWorldToHClip(output.positionWS), input.night,
                    MogulUserValue(), TransformObjectToWorld(float3(0.0, 0.0, 0.0)));
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 uAxis, vAxis;
                MogulDetailAxes(input.normalOS, uAxis, vAxis);
                output.tangentWS = TransformObjectToWorldDir(uAxis, false);
                output.bitangentWS = TransformObjectToWorldDir(vAxis, false);
                output.uv = float4(TRANSFORM_TEX(input.uv, _BaseMap), input.detailUv);
                output.fogAo = half3(ComputeFogFactor(output.positionCS.z), input.colour.r, input.colour.b);
                output.seedKind = float3(input.night.x, MogulDetailKind(input.colour.g), input.night.y);
                output.pane = input.pane;
                return output;
            }

            half4 DetailFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(input.positionCS);
            #endif
                if (_MogulNightMaskBake > 0.5)
                {
                    return half4(MogulNightMaskOf(input.seedKind.xz), 0.0, 0.0, 1.0);
                }

                float3 palette = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy).rgb * _BaseColor.rgb;
                palette *= lerp(float3(1.0, 1.0, 1.0), (float3)_PaintTint.rgb, saturate((float)input.fogAo.z));
                MogulDetailSurface s = MogulDetailSurfaceAt(palette, input.uv.zw, input.fogAo.y, input.seedKind.y,
                    input.normalWS, input.tangentWS, input.bitangentWS);
                float3 emission = MogulNightPartEmission(MogulUserValue(), input.seedKind.xz, input.pane, s.albedo,
                    input.positionWS, true);
                // Vehicle lamps (game-art-detail-cars-buses D6): the lens swatch glows at full strength on a lit draw;
                // no real-time light.
                emission += palette * (2.0 * _LampLit);
                return MogulLitSurface(s.albedo, s.metallic, s.smoothness, emission, input.positionWS, input.positionCS,
                    s.normalWS, input.fogAo.x);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull Back
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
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
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                output.positionCS = MogulNightPoolCollapse(ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS,
                    lightDirectionWS))), input.night, MogulUserValue(), TransformObjectToWorld(float3(0.0, 0.0, 0.0)));
                output.normalWS = normalWS;
                return output;
            }

            half4 ShadowFragment(DepthVaryings input) : SV_Target
            {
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
            Cull Back
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            half DepthFragment(DepthVaryings input) : SV_Target
            {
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
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment NormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            half4 NormalsFragment(DepthVaryings input) : SV_Target
            {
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

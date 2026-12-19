// Slope number markers (game-play-slope-snow-markers design §5): thin poles and round discs drawn with
// Graphics.RenderMeshInstanced. Each instance carries its slope's difficulty colour (_Colour) and number (_Number).
// Disc faces have uv 0–1 as the viewer reads them (front and back both); everything else has uv −1 and shows only
// the colour. Up to three digits come from the digit atlas (_DigitAtlas, SlopeMarkerDigits), in white on the colour.
// Lit like the rest of the scene (MogulSimpleLit), so markers darken at night. Opaque; casts small shadows.
Shader "Mogul/SlopeMarker"
{
    Properties
    {
        [NoScaleOffset] _DigitAtlas ("Digit atlas", 2D) = "black" {}
        _InkColour ("Digit colour", Color) = (0.96, 0.96, 0.96, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _InkColour;
            half _Smoothness;
        CBUFFER_END

        UNITY_INSTANCING_BUFFER_START(MarkerProps)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Colour)
            UNITY_DEFINE_INSTANCED_PROP(float, _Number)
        UNITY_INSTANCING_BUFFER_END(MarkerProps)

        TEXTURE2D(_DigitAtlas);
        SAMPLER(sampler_DigitAtlas);

        #define MARKER_CELLS 10.0
        #define MARKER_CELL_ASPECT (24.0 / 32.0)

        // Mirrors SlopeMarkerDigits.CellAt: the glyph coverage (0–1) at a disc-face uv for a number of 1–3 digits.
        half MarkerFace(float2 uv, float number)
        {
            if (uv.x < -1.5)
            {
                return 1.0; // the plate rim (uv -2): ink colour
            }

            if (number < -0.5)
            {
                return 0.0; // a blank plate (a bus stop on no line)
            }

            if (uv.x < 0.0)
            {
                return 0.0;
            }

            float n = fmod(max(0.0, round(number)), 1000.0);
            float count = n >= 100.0 ? 3.0 : (n >= 10.0 ? 2.0 : 1.0);
            float h = count >= 3.0 ? 0.34 : (count >= 2.0 ? 0.44 : 0.5);
            float2 box = float2(h * MARKER_CELL_ASPECT * count, h);
            float2 local = (uv - 0.5 + box * 0.5) / box;
            if (any(local < 0.0) || any(local >= 1.0))
            {
                return 0.0;
            }

            float slot = floor(local.x * count);
            float digit = fmod(floor(n / pow(10.0, count - 1.0 - slot) + 0.001), 10.0);
            float2 cell = float2((digit + frac(local.x * count)) / MARKER_CELLS, local.y);
            return SAMPLE_TEXTURE2D_LOD(_DigitAtlas, sampler_DigitAtlas, cell, 0).a;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex MarkerVertex
            #pragma fragment MarkerFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "MogulSimpleLit.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings MarkerVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 MarkerFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float4 colour = UNITY_ACCESS_INSTANCED_PROP(MarkerProps, _Colour);
                float number = UNITY_ACCESS_INSTANCED_PROP(MarkerProps, _Number);
                float ink = MarkerFace(input.uv, number);
                float3 albedo = lerp(colour.rgb, _InkColour.rgb, ink);
                return MogulLit(albedo, _Smoothness, input.positionWS, input.positionCS, input.normalWS, input.fogFactor);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 ShadowVertex(ShadowAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                positionCS = ApplyShadowClamping(positionCS);
                return positionCS;
            }

            half4 ShadowFragment() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 DepthVertex(DepthAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half DepthFragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex NormalsVertex
            #pragma fragment NormalsFragment
            #pragma multi_compile_instancing

            struct NormalsAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct NormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            NormalsVaryings NormalsVertex(NormalsAttributes input)
            {
                NormalsVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 NormalsFragment(NormalsVaryings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

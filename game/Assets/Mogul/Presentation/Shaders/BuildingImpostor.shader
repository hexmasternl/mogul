// Distant building impostors (apartment design §6 impostor path): the baked atlas, unlit and alpha-clipped like the
// URP Unlit material they used before, plus the night-light glow (game-play-building-night-lights design D5): the
// window mask baked into _NightMask (R) glows `gold` in proportion to the building's expected lit share, from the same
// rule as the windows without the per-window term. Class and seed come from the renderer user value; class None
// (previews, galleries, buildings without night lights) never glows.
Shader "Mogul/BuildingImpostor"
{
    Properties
    {
        [MainTexture] _BaseMap ("Atlas", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
        [NoScaleOffset] _NightMask ("Window mask (R)", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Cutoff;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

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
            float3 normalWS : TEXCOORD1;
            half fogFactor : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings ImpostorVertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.fogFactor = ComputeFogFactor(output.positionCS.z);
            return output;
        }

        half4 Atlas(float2 uv)
        {
            half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
            clip(c.a - _Cutoff);
            return c;
        }
        ENDHLSL

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ImpostorVertex
            #pragma fragment ImpostorFragment
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer

            #include "MogulNightLights.hlsl"

            TEXTURE2D(_NightMask);
            SAMPLER(sampler_NightMask);

            half4 ImpostorFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 c = Atlas(input.uv);
                uint user = unity_RendererUserValue;
                float share = MogulNightExpectedShareAt(user & 0xFFu, user >> 8, _MogulNightSun.x, _MogulNightSun.y);
                float mask = SAMPLE_TEXTURE2D(_NightMask, sampler_NightMask, input.uv).r;
                c.rgb += _MogulNightColour.rgb * (mask * share * _MogulNightTuningD.w);
                c.rgb = MixFog(c.rgb, input.fogFactor);
                c.a = 1;
                return c;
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
            #pragma vertex ImpostorVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing

            half DepthFragment(Varyings input) : SV_Target
            {
                Atlas(input.uv);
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
            #pragma vertex ImpostorVertex
            #pragma fragment NormalsFragment
            #pragma multi_compile_instancing

            half4 NormalsFragment(Varyings input) : SV_Target
            {
                Atlas(input.uv);
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

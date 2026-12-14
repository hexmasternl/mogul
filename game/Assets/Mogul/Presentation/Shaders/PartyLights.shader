// Slopeside party rig (game-play-food-drink-catalogue-expansion design §7, task 7.3): one combined mesh per party
// venue, drawn only while the party runs. uv0.x picks the part: 0 a disco lamp whose colour cycles, 1 the DJ figure
// (bobbing and swaying to the beat, weighted by uv0.y = height share), 2 static rig parts (poles). uv1.x is a phase
// so lamps and dancers do not move in step. Everything is driven by one global value, _MogulPartyTime (seconds), set
// once a frame by VenuePresenter: no real-time lights, no per-venue CPU work. Unlit; lamps are bright enough to bloom.
Shader "Mogul/PartyLights"
{
    Properties
    {
        _Intensity ("Lamp intensity", Range(0, 8)) = 3
        _Beat ("Beats per second", Range(0.5, 4)) = 2.1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half _Intensity;
            half _Beat;
        CBUFFER_END

        float _MogulPartyTime;

        half3 PartyHue(float h)
        {
            float3 k = abs(frac(h + float3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0;
            return saturate(k);
        }

        float3 PartyMove(float3 positionOS, float2 uv0, float phase)
        {
            if (uv0.x > 0.5 && uv0.x < 1.5)
            {
                float t = _MogulPartyTime * _Beat * 6.2831853 + phase;
                positionOS.y += abs(sin(t * 0.5)) * 0.06 * uv0.y;
                positionOS.x += sin(t * 0.5) * 0.08 * uv0.y * uv0.y;
            }

            return positionOS;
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
            #pragma vertex PartyVertex
            #pragma fragment PartyFragment
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 colour : COLOR;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 colour : COLOR;
                float2 uv0 : TEXCOORD0;
                float phase : TEXCOORD1;
                half shade : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings PartyVertex(Attributes input)
            {
                Varyings output;
                float3 p = PartyMove(input.positionOS.xyz, input.uv0, input.uv1.x);
                output.positionCS = TransformObjectToHClip(p);
                output.colour = input.colour;
                output.uv0 = input.uv0;
                output.phase = input.uv1.x;
                output.shade = 0.55h + 0.45h * saturate(TransformObjectToWorldNormal(input.normalOS).y * 0.5h + 0.5h);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 PartyFragment(Varyings input) : SV_Target
            {
                half3 colour;
                if (input.uv0.x < 0.5)
                {
                    float t = _MogulPartyTime * _Beat;
                    half flash = 0.55h + 0.45h * step(0.35, frac(t + input.phase * 0.159));
                    colour = PartyHue(t * 0.125 + input.phase * 0.159) * flash * _Intensity;
                }
                else
                {
                    colour = input.colour.rgb * input.shade;
                }

                colour = MixFog(colour, input.fogFactor);
                return half4(colour, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
            };

            float4 DepthVertex(DepthAttributes input) : SV_POSITION
            {
                return TransformObjectToHClip(PartyMove(input.positionOS.xyz, input.uv0, input.uv1.x));
            }

            half DepthFragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }
    }

    FallBack Off
}

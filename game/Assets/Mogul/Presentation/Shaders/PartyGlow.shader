// The distant level of a slopeside party (game-play-food-drink-catalogue-expansion design §7, task 7.3): a soft
// coloured disc over the terrace, added to the scene, whose colour and strength pulse with the same global
// _MogulPartyTime as the party lamps. uv 0–1 across the disc; the glow falls off to nothing at the rim.
Shader "Mogul/PartyGlow"
{
    Properties
    {
        _Intensity ("Glow intensity", Range(0, 4)) = 1.2
        _Beat ("Beats per second", Range(0.5, 4)) = 2.1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex GlowVertex
            #pragma fragment GlowFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Intensity;
                half _Beat;
            CBUFFER_END

            float _MogulPartyTime;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings GlowVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 GlowFragment(Varyings input) : SV_Target
            {
                float t = _MogulPartyTime * _Beat;
                float r = length(input.uv * 2.0 - 1.0);
                half fall = saturate(1.0 - r);
                fall *= fall;
                half pulse = 0.6h + 0.4h * sin(t * 3.14159265);
                float3 k = abs(frac(t * 0.125 + float3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0;
                return half4(saturate(k) * fall * pulse * _Intensity, 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

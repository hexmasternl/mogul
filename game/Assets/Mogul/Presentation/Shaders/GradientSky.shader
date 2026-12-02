// A procedural gradient sky (design §12): ground colour below the horizon, horizon colour fading up to the zenith.
// The horizon colour matches the distance fog, so distant ridges dissolve into the sky.
Shader "Mogul/GradientSky"
{
    Properties
    {
        _ZenithColour ("Zenith", Color) = (0.31, 0.56, 0.82, 1)
        _HorizonColour ("Horizon", Color) = (0.61, 0.78, 0.93, 1)
        _GroundColour ("Below the horizon", Color) = (0.78, 0.84, 0.9, 1)
        _Exponent ("Gradient exponent", Range(0.1, 4)) = 0.6
        _SunColour ("Sun glow", Color) = (1, 0.93, 0.8, 1)
        _SunGlow ("Sun glow strength", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColour;
                half4 _HorizonColour;
                half4 _GroundColour;
                half _Exponent;
                half4 _SunColour;
                half _SunGlow;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                half up = saturate(d.y);
                half3 sky = lerp(_HorizonColour.rgb, _ZenithColour.rgb, pow(up, _Exponent));
                half3 colour = d.y >= 0 ? sky : lerp(_HorizonColour.rgb, _GroundColour.rgb, saturate(-d.y * 8.0));

                Light sun = GetMainLight();
                half glow = pow(saturate(dot(d, sun.direction)), 24.0) * _SunGlow;
                colour += _SunColour.rgb * glow;
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }

    Fallback Off
}

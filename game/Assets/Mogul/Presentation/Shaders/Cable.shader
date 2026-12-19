// Lift cable (assets-tow-lifts design §7, game-art-detail-tow-lifts design D5): a camera-facing ribbon along the
// cable centre line, shared by every lift type. Each vertex carries the centre point (POSITION), the cable direction
// (NORMAL) and its side of the ribbon (TEXCOORD0.x = -1 or +1). The vertex shader widens the ribbon across the view
// to the real cable width, or to at least _MinPixels on screen, so a lift stays an unbroken thin line from far away
// without aliasing into dashes.
//
// Close up the ribbon is shaded as a round galvanised rope: the normal is rebuilt from the side coordinate and the
// cable direction (a cylinder seen side on), lit by the main light, with a darker core line along the centre and a
// faint strand lay along the length. Where the ribbon is widened beyond the real rope (far away) the shading fades to
// the flat dark far colour (_BaseColor), so the line keeps its contrast against snow and does not shimmer.
Shader "Mogul/Cable"
{
    Properties
    {
        _BaseColor ("Far colour", Color) = (0.11, 0.11, 0.12, 1)
        _RopeColor ("Rope colour (palette galvanised b9c1c8)", Color) = (0.725, 0.757, 0.784, 1)
        _CoreDarken ("Core line darkening", Range(0, 1)) = 0.45
        _LayPitch ("Strand lay pitch (m)", Float) = 0.12
        _Width ("Cable width (m)", Float) = 0.032
        _MinPixels ("Minimum width (px)", Float) = 1.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _RopeColor;
            half _CoreDarken;
            float _LayPitch;
            float _Width;
            float _MinPixels;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 directionOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 direction : TEXCOORD1;
            float3 across : TEXCOORD2;
            float2 side : TEXCOORD3;      // x: -1..1 across the ribbon, y: real width / drawn width (1 close up)
        };

        // World size of one screen pixel at this point (perspective or orthographic).
        float PixelSize(float distance)
        {
            float viewHeight = unity_OrthoParams.w > 0.5 ? 2.0 * unity_OrthoParams.y : 2.0 * distance / abs(UNITY_MATRIX_P._m11); // _m11 is negative when the projection is flipped (render textures on D3D)
            return viewHeight / _ScreenParams.y;
        }

        Varyings CableVertex(Attributes input)
        {
            float3 centre = TransformObjectToWorld(input.positionOS);
            float3 direction = normalize(TransformObjectToWorldDir(input.directionOS));
            float3 toCamera = GetCameraPositionWS() - centre;
            float distance = max(length(toCamera), 1e-4);
            float3 across = cross(direction, toCamera / distance);
            float acrossLength = length(across);
            across = acrossLength > 1e-4 ? across / acrossLength : float3(0.0, 1.0, 0.0);
            float width = max(_Width, _MinPixels * PixelSize(distance));

            Varyings output;
            float3 position = centre + across * (0.5 * width * input.uv.x);
            output.positionCS = TransformWorldToHClip(position);
            output.positionWS = position;
            output.direction = direction;
            output.across = across;
            output.side = float2(input.uv.x, _Width / width);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Cable"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex CableVertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 Fragment(Varyings input) : SV_Target
            {
                float s = clamp(input.side.x, -1.0, 1.0);
                float3 direction = normalize(input.direction);
                float3 across = normalize(input.across);
                float3 toCamera = normalize(GetCameraPositionWS() - input.positionWS);
                float3 facing = normalize(toCamera - direction * dot(toCamera, direction) + 1e-5);
                // The rope's surface normal under this pixel, as if the ribbon were a cylinder seen side on.
                float3 normal = normalize(across * s + facing * sqrt(saturate(1.0 - s * s)));

                Light light = GetMainLight();
                half diffuse = saturate(dot(normal, light.direction));
                half3 ambient = SampleSH(normal);
                half3 lit = _RopeColor.rgb * (ambient + light.color * diffuse * 0.85);
                // A thin specular glint on the galvanised strands.
                float3 halfway = normalize(light.direction + toCamera);
                lit += light.color * pow(saturate(dot(normal, halfway)), 24.0) * 0.25;

                // Darker core line along the centre and a faint strand lay along the length (close range only).
                half core = 1.0 - _CoreDarken * (1.0 - smoothstep(0.08, 0.3, abs(s)));
                float along = dot(input.positionWS, direction) / max(_LayPitch, 1e-3);
                half lay = 0.92 + 0.08 * cos(6.2831853 * (along + s * 0.5));
                half detail = saturate((input.side.y - 0.35) / 0.65);
                lit *= lerp(1.0h, core * lay, detail);

                return half4(lerp(_BaseColor.rgb, lit, detail), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Off
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex CableVertex
            #pragma fragment DepthFragment

            half DepthFragment(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}

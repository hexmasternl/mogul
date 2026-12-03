// Tow lift cable (assets-tow-lifts design §7): a camera-facing ribbon along the cable centre line. Each vertex
// carries the centre point (POSITION), the cable direction (NORMAL) and its side of the ribbon (TEXCOORD0.x = -1
// or +1). The vertex shader widens the ribbon across the view to the real cable width, or to at least
// _MinPixels on screen, so a lift stays an unbroken thin line from far away without aliasing into dashes.
Shader "Mogul/Cable"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.11, 0.11, 0.12, 1)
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
            output.positionCS = TransformWorldToHClip(centre + across * (0.5 * width * input.uv.x));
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

            half4 Fragment(Varyings input) : SV_Target
            {
                return _BaseColor;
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

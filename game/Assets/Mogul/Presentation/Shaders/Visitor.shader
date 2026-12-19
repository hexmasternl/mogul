// Visitors (assets-visitor-characters design §3, §5, §6). Drawn only through Graphics.RenderMeshIndirect by
// VisitorRenderer: SV_InstanceID indexes this draw's slice of _VisitorVisible (offset _VisitorListOffset), which
// holds indices into _VisitorInstances. Skinning reads the baked bone texture (VisitorSkinning.hlsl) with
// _VisitorInfluences weights (4 / 2 / 1 for LOD0 / 1 / 2). The albedo is a MogulPalette.png swatch picked by the
// vertex's colour region (COLOR.r * 255, 0-6 from the instance's indices, 7 = fixed swatch in COLOR.g * 255).
// Lit like Mogul/SnowLit without snow: main light with shadows, additional lights, SH ambient and fog. COLOR.b is the
// vertex's gloss (game-art-detail-visitors D3: 0 fabric, skin and hair; 0.5 boots and plastics; 1 helmet shells,
// lenses, ski and board tops), used as smoothness for a Blinn-Phong highlight of the main light.
// The card level (D5, _VisitorCard = 1 on its list) is a shared quad, x across and y up in [-0.5, 0.5] x [0, 1],
// billboarded about the vertical towards the camera, VisitorCardWidth x VisitorCardHeight times the height scale, in
// the jacket colour (its vertex colour is region 0) and without skinning.
Shader "Mogul/Visitor"
{
    Properties
    {
        _PaletteTex ("Palette", 2D) = "white" {}
        _AlbedoOnly ("Albedo only (tests)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "VisitorSkinning.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _PaletteTex_ST;
            float _AlbedoOnly;
        CBUFFER_END

        TEXTURE2D(_PaletteTex);
        SAMPLER(sampler_PaletteTex);

        StructuredBuffer<VisitorInstance> _VisitorInstances;
        StructuredBuffer<uint> _VisitorVisible;
        uint _VisitorListOffset;
        uint _VisitorInfluences;
        uint _VisitorCard;

        static const float VisitorCardWidth = 0.46;
        static const float VisitorCardHeight = 1.74;

        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
            float4 weights : BLENDWEIGHTS;
            uint4 indices : BLENDINDICES;
            uint instanceID : SV_InstanceID;
        };

        VisitorInstance LoadVisitor(uint instanceID)
        {
            return _VisitorInstances[_VisitorVisible[_VisitorListOffset + instanceID]];
        }

        void SkinToWorld(Attributes input, out VisitorInstance inst, out float3 positionWS, out float3 normalWS)
        {
            inst = LoadVisitor(input.instanceID);
            if (_VisitorCard != 0u)
            {
                float3 right = UNITY_MATRIX_V[0].xyz;
                right = normalize(float3(right.x, 0.0, right.z) + float3(1e-5, 0.0, 0.0));
                positionWS = inst.position + right * (input.positionOS.x * VisitorCardWidth * inst.scale)
                    + float3(0.0, input.positionOS.y * VisitorCardHeight * inst.scale, 0.0);
                float3 toCamera = _WorldSpaceCameraPos - positionWS;
                normalWS = normalize(float3(toCamera.x, 0.0, toCamera.z) + float3(0.0, 1e-4, 0.0)); // faces the camera
                return;
            }

            float3 p;
            float3 n;
            VisitorSkin(inst, input.positionOS, input.normalOS, input.indices, input.weights, max(_VisitorInfluences, 1u), p, n);
            positionWS = VisitorToWorld(inst, p);
            normalWS = normalize(VisitorDirToWorld(inst, n));
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Cull Off // mirrored riders (VisitorGpuInstance.FlagMirror) flip the winding
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 paletteUV : TEXCOORD2;
                float fog : TEXCOORD3;
                float gloss : TEXCOORD4;
            };

            Varyings Vertex(Attributes input)
            {
                VisitorInstance inst;
                float3 positionWS;
                float3 normalWS;
                SkinToWorld(input, inst, positionWS, normalWS);

                uint region = (uint)round(input.color.r * 255.0);
                uint swatch = region < 7u ? VisitorSwatch(inst, region) : (uint)round(input.color.g * 255.0);

                Varyings output;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = normalWS;
                output.paletteUV = VisitorSwatchUV(swatch);
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.gloss = input.color.b;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_PaletteTex, sampler_PaletteTex, input.paletteUV).rgb;
                if (_AlbedoOnly > 0.5)
                {
                    return half4(albedo, 1.0);
                }

                float3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 lighting = SampleSH(normalWS)
                    + mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation * saturate(dot(normalWS, mainLight.direction)));
            #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; i++)
                {
                    Light light = GetAdditionalLight(i, input.positionWS);
                    lighting += light.color * (light.distanceAttenuation * saturate(dot(normalWS, light.direction)));
                }
            #endif
                // Gloss: a Blinn-Phong highlight of the main light, sharper and stronger with the vertex's gloss.
                half gloss = saturate(input.gloss);
                float3 viewWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 halfWS = normalize(mainLight.direction + viewWS);
                half specular = gloss * 0.45 * pow(saturate(dot(normalWS, halfWS)), lerp(12.0, 90.0, gloss))
                    * saturate(dot(normalWS, mainLight.direction) * 4.0);
                half3 highlight = mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation * specular);
                half3 colour = MixFog(albedo * lighting + highlight, input.fog);
                return half4(colour, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Cull Off // mirrored riders (VisitorGpuInstance.FlagMirror) flip the winding
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            float4 ShadowVertex(Attributes input) : SV_POSITION
            {
                VisitorInstance inst;
                float3 positionWS;
                float3 normalWS;
                SkinToWorld(input, inst, positionWS, normalWS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirection = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirection = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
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
            Cull Off // mirrored riders (VisitorGpuInstance.FlagMirror) flip the winding
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            float4 DepthVertex(Attributes input) : SV_POSITION
            {
                VisitorInstance inst;
                float3 positionWS;
                float3 normalWS;
                SkinToWorld(input, inst, positionWS, normalWS);
                return TransformWorldToHClip(positionWS);
            }

            half DepthFragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }
    }
}

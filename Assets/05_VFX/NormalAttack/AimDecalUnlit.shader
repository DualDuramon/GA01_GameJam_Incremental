// 조명과 그림자를 받지 않는 URP 스크린 스페이스 데칼.
// 스톡 Decal 셰이더는 UniversalFragmentPBR로 그림자를 받아서, 그림자 설정이 거친 Mobile 렌더러(WebGL)에서
// 셀프 섀도로 어둡게 나온다. 조준 원은 조명과 무관하게 같은 색으로 보여야 하므로 텍스처 색을 그대로 출력한다.
// DecalProjector가 넘기는 fadeFactor, UV 스케일/오프셋 규약은 URP의 DecalPass.template을 따른다.
Shader "Custom/AimDecalUnlit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
    }

    SubShader
    {
        // 주의: "Queue"나 "RenderType" 태그를 넣으면 DecalProjector가 이 패스를 그리지 않는다. 스톡 데칼 셰이더도 넣지 않는다.
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "DecalScreenSpaceProjector"
            Tags { "LightMode" = "DecalScreenSpaceProjector" }

            Blend SrcAlpha OneMinusSrcAlpha
            Cull Front
            ZTest Greater
            ZWrite Off

            HLSLPROGRAM
            #pragma target 2.5
            #pragma editor_sync_compilation
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderVariablesDecal.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 positionCS = input.positionCS.xy;
                TransformScreenUV(positionCS, _ScreenSize.y);

            #if UNITY_REVERSED_Z
                float depth = LoadSceneDepth(positionCS.xy);
            #else
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, LoadSceneDepth(positionCS.xy));
            #endif

                float2 positionSS = input.positionCS.xy * _ScreenSize.zw;
                float3 positionWS = ComputeWorldSpacePosition(positionSS, depth, UNITY_MATRIX_I_VP);

                // 월드 좌표를 데칼 공간으로 옮겨 박스 밖은 버린다.
                float3 positionDS = TransformWorldToObject(positionWS);
                positionDS = positionDS * float3(1.0, -1.0, 1.0);
                clip(0.5 - Max3(abs(positionDS).x, abs(positionDS).y, abs(positionDS).z));

                half4x4 normalToWorld = UNITY_ACCESS_INSTANCED_PROP(Decal, _NormalToWorld);
                half fadeFactor = clamp(normalToWorld[0][3], 0.0, 1.0);
                float2 scale = float2(normalToWorld[3][0], normalToWorld[3][1]);
                float2 offset = float2(normalToWorld[3][2], normalToWorld[3][3]);

                float2 uv = (positionDS.xz + 0.5) * scale + offset;
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                color.a *= fadeFactor;
                return color;
            }
            ENDHLSL
        }
    }
}

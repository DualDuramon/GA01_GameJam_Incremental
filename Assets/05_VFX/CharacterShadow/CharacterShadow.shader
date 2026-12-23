// 캐릭터 발밑에 까는 둥근 그림자를 텍스처 없이 그리는 URP Unlit 셰이더. 해골, 보스, 마법사가 머티리얼 하나를 함께 쓴다.
Shader "Custom/CharacterShadow"
{
    Properties
    {
        _Color("Color (A: 농도)", Color) = (0, 0, 0, 0.5)
        _Softness("Softness", Range(0.01, 1)) = 0.6
    }

    SubShader
    {
        // 체력바나 VFX가 사이에 끼면 인스턴싱 묶음이 끊기므로 다른 반투명보다 먼저 그린다.
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-100"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // 주의: UnityPerMaterial CBUFFER에 넣지 않는다. 넣으면 SRP Batcher와 호환되어
            // GPU Instancing 대신 SRP Batcher로 그려지고, 그림자 수만큼 드로우콜이 생긴다.
            half4 _Color;
            half _Softness;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float radius = length(input.uv - 0.5) * 2.0;
                half shape = 1.0 - smoothstep(1.0 - _Softness, 1.0, radius);
                return half4(_Color.rgb, _Color.a * shape);
            }
            ENDHLSL
        }
    }
}

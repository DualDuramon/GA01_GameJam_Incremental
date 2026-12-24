// 전사의 검기와 그 뒤의 바람결 꼬리를 그리는 URP Unlit 셰이더. 머티리얼의 Shape로 모양을 고른다.
// 순수 가산 블렌딩은 설산처럼 밝은 배경에서 하얗게 묻히므로 Premultiplied Alpha를 쓴다.
Shader "Custom/SwordWave"
{
    Properties
    {
        [KeywordEnum(Blade, Tail)] _Shape("Shape", Float) = 0
        [NoScaleOffset] _MainTex("Slash (A) / Wind (R)", 2D) = "white" {}
        [NoScaleOffset] _NoiseTex("Noise (R)", 2D) = "gray" {}
        [HDR] _CoreColor("Core Color", Color) = (2, 2, 2, 1)
        _EdgeColor("Edge Color", Color) = (0.45, 0.78, 1, 1)
        _Opacity("Opacity", Range(0, 1)) = 1

        [Header(Shimmer)]
        _NoiseTiling("Noise Tiling", Float) = 0.8
        _NoiseSpeed("Noise Speed", Float) = 0.6
        _ShimmerBrightness("Shimmer Brightness", Range(0, 1)) = 0.35
        _ShimmerOffset("Shimmer Offset", Range(0, 0.1)) = 0.03

        [Header(Blade)]
        _RimWidth("Rim Gradient Width", Range(0.01, 0.3)) = 0.08

        [Header(Tail)]
        _TailLength("Tail Length (Quad X Scale)", Float) = 1.5
        _WindTiling("Wind Tiling", Float) = 0.6
        _WindSpeed("Wind Speed", Float) = 1.2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _SHAPE_BLADE _SHAPE_TAIL

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // SwordWave 프리팹의 Blade 판과 같아야 한다. 그림의 초승달이 앞뒤 길이 1, 앞면 x = 0이 되는 값이다.
            #define BLADE_CENTER_X -0.49532858
            #define BLADE_SCALE 1.0309278

            // 초승달의 볼록한 앞면을 이루는 원
            #define FRONT_RADIUS 0.5

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _EdgeColor;
                half _Opacity;
                float _NoiseTiling;
                float _NoiseSpeed;
                half _ShimmerBrightness;
                half _ShimmerOffset;
                half _RimWidth;
                float _TailLength;
                float _WindTiling;
                float _WindSpeed;
                float _Shape;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1; // 폭을 1로 본 프리팹 좌표. x는 진행 방향(앞면이 0), y는 폭 방향이다.
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;

                // 두 판 모두 u가 커질수록 뒤쪽이다.
            #if defined(_SHAPE_TAIL)
                output.local = float2(-input.uv.x * _TailLength, 0.5 - input.uv.y);
            #else
                output.local = float2(BLADE_CENTER_X, 0.0) + (0.5 - input.uv) * BLADE_SCALE;
            #endif

                return output;
            }

            // 앞면 안쪽으로 들어온 거리. 앞면보다 앞은 음수다.
            float DepthFromFront(float2 local)
            {
                float2 fromCenter = float2(max(local.x + FRONT_RADIUS, 0.0), local.y);
                return FRONT_RADIUS - length(fromCenter);
            }

            // 뒤로 흐르는 -1~1 사이의 잔잔한 흔들림
            half Shimmer(float2 local)
            {
                float2 uv = local * _NoiseTiling + float2(_Time.y * _NoiseSpeed, 0.0);
                half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv).r;
                return clamp((noise - 0.5) * 4.0, -1.0, 1.0);
            }

            half4 Blade(float2 uv, float2 local)
            {
                half shimmer = Shimmer(local);
                float depth = DepthFromFront(local);

                // 보이는 앞면이 맞는 앞면과 어긋나지 않도록 안쪽만 흔든다.
                float inside = smoothstep(0.03, 0.12, depth);
                uv.x += shimmer * _ShimmerOffset * inside;
                half4 slash = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                // 앞면의 하늘색이 안쪽 흰빛으로 서서히 풀린다. 흰빛이 훨씬 밝아 그대로 섞으면 경계가 서므로 제곱해 늦춘다.
                half gradient = saturate(depth / _RimWidth);
                half core = smoothstep(0.3, 0.9, slash.r) * gradient * gradient;
                half3 coreColor = _CoreColor.rgb * (1.0 + shimmer * _ShimmerBrightness);
                half alpha = slash.a * _Opacity;

                return half4(lerp(_EdgeColor.rgb, coreColor, core) * alpha, alpha);
            }

            half4 Tail(float2 local)
            {
                half shimmer = Shimmer(local);

                // 폭과 속도가 다른 두 겹을 곱해, 얼룩 대신 길게 흐르는 결이 드러나게 한다.
                float2 windUv = float2(-local.x * _WindTiling - _Time.y * _WindSpeed, local.y + 0.5);
                windUv.y += shimmer * _ShimmerOffset;
                float2 fineUv = windUv * float2(0.7, 2.3) + float2(0.31, 0.17);
                half wind = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, windUv).r;
                half fine = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, fineUv).r;
                wind = smoothstep(0.1, 0.9, wind * lerp(0.4, 1.0, fine));

                float along = saturate(-local.x / _TailLength);
                half fade = 1.0 - along;
                half side = 1.0 - smoothstep(0.25, 0.5, abs(local.y));
                half front = smoothstep(0.02, 0.1, DepthFromFront(local));

                half alpha = wind * fade * side * front * _Opacity;
                alpha *= 1.0 + shimmer * _ShimmerBrightness;
                half3 color = lerp(_CoreColor.rgb, _EdgeColor.rgb, saturate(along * 1.5));

                return half4(color * alpha, saturate(alpha));
            }

            half4 Frag(Varyings input) : SV_Target
            {
            #if defined(_SHAPE_TAIL)
                return Tail(input.local);
            #else
                return Blade(input.uv, input.local);
            #endif
            }
            ENDHLSL
        }
    }
}

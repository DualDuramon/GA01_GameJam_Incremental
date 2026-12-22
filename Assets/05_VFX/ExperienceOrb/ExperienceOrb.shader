// 경험치 알갱이와 도착 고리를 텍스처 없이 그리는 URP Unlit 셰이더. 머티리얼의 Shape로 모양을 고른다.
// 순수 가산 블렌딩은 설산처럼 밝은 배경에서 하얗게 묻히므로 Premultiplied Alpha를 쓴다.
Shader "Custom/ExperienceOrb"
{
    Properties
    {
        [KeywordEnum(Orb, Ring)] _Shape("Shape", Float) = 0
        [HDR] _CoreColor("Core Color", Color) = (1, 1, 1, 1)
        [HDR] _FillColor("Fill Color", Color) = (0.6, 0.92, 1, 1)
        _GlowColor("Glow Color", Color) = (0.15, 0.62, 0.9, 1)
        _GlowStrength("Glow Strength", Range(0, 1)) = 0.6
        _TailWidth("Tail Width", Range(0.05, 1)) = 0.36
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("ZTest", Float) = 4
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
            ZTest [_ZTest]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _SHAPE_ORB _SHAPE_RING

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // 본체 반지름이 1일 때 본체와 빛 번짐이 차지하는 폭. ExperienceOrb.cs의 QuadWidthPerRadius와 같아야 한다.
            #define BODY_WIDTH 4.0

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _FillColor;
                half4 _GlowColor;
                half _GlowStrength;
                half _TailWidth;
                float _Shape;
                float _ZTest;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 tail : TEXCOORD1; // x: 길이, y: 휘어진 정도
                half fade : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.fade = input.color.a;

            #if defined(_SHAPE_RING)
                output.uv = input.uv;
                output.tail = 0.0;
            #else
                // ExperienceOrb.cs가 스케일에 담아 보낸 값을 푼다. Quad는 납작해 z 스케일이 모양에 영향을 주지 않는다.
                // x = 본체 폭 + 휘어진 폭 * 2, y = 본체 폭 + 꼬리 길이, z = x + 휘어진 정도(부호 있음)
                float width = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float height = length(TransformObjectToWorldDir(float3(0, 1, 0), false));
                float bend = length(TransformObjectToWorldDir(float3(0, 0, 1), false)) - width;
                float radius = (width - abs(bend) * 2.0) / BODY_WIDTH;

                // 본체 중심을 원점, 본체 반지름을 1로 하는 좌표로 바꾼다.
                output.uv.x = (input.uv.x - 0.5) * width / radius;
                output.uv.y = input.uv.y * height / radius - BODY_WIDTH * 0.5;
                output.tail = float2(height / radius - BODY_WIDTH, bend / radius);
            #endif

                return output;
            }

            float Hash(float3 value)
            {
                value = frac(value * 0.1031);
                value += dot(value, value.zyx + 31.32);
                return frac((value.x + value.y) * value.z);
            }

            // 본체 원과 휘어진 꼬리를 하나로 이은 윤곽까지의 거리. 안쪽이 음수다.
            float SilhouetteDistance(float2 position, float tailLength, float bend)
            {
                float body = length(position) - 1.0;

                // 꼬리 중심선을 양 끝은 그대로 두고 가운데가 bend만큼 나온 포물선으로 휜다.
                float safeLength = max(tailLength, 0.001);
                float along = saturate(position.y / safeLength);
                float slope = 4.0 * bend * (1.0 - 2.0 * along) / safeLength;
                float across = abs(position.x - 4.0 * bend * along * (1.0 - along)) / sqrt(1.0 + slope * slope);

                float halfWidth = _TailWidth * (1.0 - along) * saturate(tailLength);
                float beyond = max(max(position.y - tailLength, -position.y), 0.0);
                float tail = length(float2(max(across - halfWidth, 0.0), beyond));
                tail += min(across - halfWidth, 0.0);

                // 이음매가 꺾이지 않도록 부드럽게 합친다.
                float blend = saturate(0.5 + 0.5 * (tail - body) / 0.35);
                return lerp(tail, body, blend) - 0.35 * blend * (1.0 - blend);
            }

            half4 Orb(float2 position, float2 tail)
            {
                float distance = SilhouetteDistance(position, tail.x, tail.y);
                float edge = max(fwidth(distance), 0.02);
                half shape = 1.0 - smoothstep(-edge, edge, distance);

                // 흰 중심의 가장자리는 작은 칸 단위로 들쭉날쭉하게 깎고, 초당 12번 바꿔 일렁이게 한다.
                float2 cell = floor(position / 0.09);
                float noise = Hash(float3(cell + 64.0, floor(_Time.y * 12.0) % 60.0));
                float coreRadius = length((cell + 0.5) * 0.09) + (noise - 0.5) * 0.2;
                half core = 1.0 - smoothstep(0.54, 0.6, coreRadius);

                half3 color = lerp(_FillColor.rgb, _CoreColor.rgb, core);

                half falloff = saturate(1.0 - max(distance, 0.0));
                half glow = falloff * falloff * _GlowStrength * (1.0 - shape);
                return half4(color * shape + _GlowColor.rgb * glow, shape + glow);
            }

            half4 Ring(float2 uv, half fade)
            {
                float radius = length(uv - 0.5) * 2.0;
                half ring = 1.0 - smoothstep(0.03, 0.08, abs(radius - 0.75));
                half glow = saturate(1.0 - radius) * _GlowStrength * (1.0 - ring);
                return half4(_CoreColor.rgb * ring + _GlowColor.rgb * glow, ring + glow) * fade;
            }

            half4 Frag(Varyings input) : SV_Target
            {
            #if defined(_SHAPE_RING)
                return Ring(input.uv, input.fade);
            #else
                return Orb(input.uv, input.tail);
            #endif
            }
            ENDHLSL
        }
    }
}

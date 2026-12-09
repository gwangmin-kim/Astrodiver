// 채굴 레이저 빔. MiningLaserBeam이 만든 폴리라인 메시를 받아 그린다.
//   uv0 = (빔을 따라 누적된 거리, 중심선으로부터의 수직 거리)   [월드 유닛]
//   uv1 = (구간 길이, 이 지점의 본체 반폭, 손끝부터 이 구간 시작까지의 거리)
//   uv2 = (가장 가까운 타점까지의 거리, 연쇄 밝기 배율)
// 구간마다 거리장(SDF) 캡슐로 본체·글로우·둥근 끝을 그리고,
// 흐름(flow)·떨림(flicker)·타점 부풀림·픽셀 격자 스냅을 셰이더에서 처리한다.
Shader "Astrodiver/Mining Laser Beam"
{
    Properties
    {
        [Header(Palette)]
        [HDR] _InnerColor ("Inner Color", Color) = (1, 1, 1, 1)
        [HDR] _MiddleColor ("Middle Color", Color) = (0.6, 1, 1, 1)
        [HDR] _OutlineColor ("Outline Color", Color) = (0, 1, 1, 1)
        _GlowIntensity ("Glow Intensity", Float) = 2

        [Header(Shape)]
        _CoreRatio ("Core Ratio", Range(0, 1)) = 0.35
        _MiddleRatio ("Middle Ratio", Range(0, 1)) = 0.7
        _GlowExtent ("Glow Extent", Float) = 1.2
        _GlowAlpha ("Glow Alpha", Range(0, 1)) = 0.45
        _EdgeSoftness ("Edge Softness", Range(0, 0.5)) = 0.08

        [Header(Impact)]
        _ImpactBulge ("Impact Bulge", Float) = 0.6
        _ImpactRadius ("Impact Radius", Float) = 0.3

        [Header(Motion)]
        _FlickerAmount ("Flicker Amount", Range(0, 1)) = 0.1
        _FlickerSpeed ("Flicker Speed", Float) = 20
        _FlowScale ("Flow Scale", Float) = 2.5
        _FlowSpeed ("Flow Speed", Float) = 6
        _FlowStrength ("Flow Strength", Range(0, 1)) = 0.3

        [Header(Pixel)]
        _PixelsPerUnit ("Pixels Per Unit (0 = off)", Float) = 32
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _InnerColor;
                half4 _MiddleColor;
                half4 _OutlineColor;
                float _GlowIntensity;
                float _CoreRatio;
                float _MiddleRatio;
                float _GlowExtent;
                float _GlowAlpha;
                float _EdgeSoftness;
                float _ImpactBulge;
                float _ImpactRadius;
                float _FlickerAmount;
                float _FlickerSpeed;
                float _FlowScale;
                float _FlowSpeed;
                float _FlowStrength;
                float _PixelsPerUnit;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
                float3 uv1 : TEXCOORD1;
                float2 uv2 : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
                // x: along, y: across, z: node distance, w: half width
                float4 beam : TEXCOORD1;
                // x: segment length, y: brightness, z: flow offset
                float3 extra : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS.xy;
                output.beam = float4(input.uv0.x, input.uv0.y, input.uv2.x, input.uv1.y);
                output.extra = float3(input.uv1.x, input.uv2.y, input.uv1.z);
                return output;
            }

            float Hash(float n)
            {
                return frac(sin(n) * 43758.5453);
            }

            // 0..1 범위의 1차원 값 노이즈
            float Noise1(float x)
            {
                float i = floor(x);
                float f = frac(x);
                float u = f * f * (3.0 - 2.0 * f);
                return lerp(Hash(i), Hash(i + 1.0), u);
            }

            // 프래그먼트 위치를 월드 픽셀 격자 중심으로 옮겼을 때의 빔 좌표를 구한다.
            // 화면 미분으로 (월드 → 빔 좌표) 야코비안을 근사해, 사선 빔도 실제 도트 격자에 맞춰 계단지게 한다.
            float4 SnapToPixelGrid(float4 beam, float2 positionWS)
            {
                // 미분은 분기 전에 구해 둔다 (분기 안의 ddx/ddy는 정의되지 않는다).
                float2 dPdx = ddx(positionWS);
                float2 dPdy = ddy(positionWS);
                float4 dBdx = ddx(beam);
                float4 dBdy = ddy(beam);

                float det = dPdx.x * dPdy.y - dPdy.x * dPdx.y;
                if (_PixelsPerUnit <= 0.0 || abs(det) < 1e-12) return beam;

                float2 snapped = (floor(positionWS * _PixelsPerUnit) + 0.5) / _PixelsPerUnit;
                float2 delta = snapped - positionWS;
                float2 screenOffset = float2(
                    dPdy.y * delta.x - dPdy.x * delta.y,
                    -dPdx.y * delta.x + dPdx.x * delta.y) / det;
                return beam + dBdx * screenOffset.x + dBdy * screenOffset.y;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float4 beam = SnapToPixelGrid(input.beam, input.positionWS);
                float along = beam.x;
                float across = beam.y;
                float nodeDistance = beam.z;
                float halfWidth = max(beam.w, 1e-4);
                float segmentLength = input.extra.x;
                float flowOffset = input.extra.z;
                float brightness = input.extra.y;
                float time = _Time.y;

                // 손끝 → 타점 방향으로 흐르는 에너지 덩어리
                float flow = Noise1((flowOffset + along - time * _FlowSpeed) * _FlowScale);
                float flowWidth = lerp(1.0, 0.7 + 0.6 * flow, _FlowStrength);
                float flowBrightness = lerp(1.0, 0.8 + 0.4 * flow, _FlowStrength);

                // 빔 전체가 미세하게 떨리는 폭 변화
                float flicker = 1.0 + _FlickerAmount * (Noise1(time * _FlickerSpeed + (flowOffset + along) * 1.7) * 2.0 - 1.0);

                // 타점 근처에서 부풀어 오름
                float impact = saturate(1.0 - nodeDistance / max(_ImpactRadius, 1e-4));
                float impactWidth = 1.0 + _ImpactBulge * impact * impact;

                float width = halfWidth * flicker * flowWidth * impactWidth;

                // 양 끝을 넘어선 부분은 끝점까지의 거리로 둥근 캡을 만든다.
                float beyond = max(0.0, -along) + max(0.0, along - segmentLength);
                float d = length(float2(beyond, across)) / width; // 1 = 본체 경계

                float s = max(_EdgeSoftness, 1e-3);
                float inCore = 1.0 - smoothstep(_CoreRatio - s, _CoreRatio + s, d);
                float inMiddle = 1.0 - smoothstep(_MiddleRatio - s, _MiddleRatio + s, d);
                float inBody = 1.0 - smoothstep(1.0 - s, 1.0 + s, d);

                half3 color = _OutlineColor.rgb;
                color = lerp(color, _MiddleColor.rgb, inMiddle);
                color = lerp(color, _InnerColor.rgb, inCore);

                float glowT = saturate((d - 1.0) / max(_GlowExtent, 1e-4));
                float glow = _GlowAlpha * (1.0 - glowT) * (1.0 - glowT);
                float alpha = inBody + (1.0 - inBody) * glow;
                if (alpha <= 0.001) discard;

                color *= _GlowIntensity * brightness * flowBrightness;
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
}

using System;
using UnityEngine;

namespace Astrodiver.Modes.Mining
{
    /// <summary>
    /// 채굴 레이저 빔의 모양·움직임 파라미터.
    /// 업그레이드 단계별로 다른 값을 쓰거나 <see cref="Lerp"/>로 섞어서
    /// <see cref="MiningLaserBeam.SetStyle"/>에 넘기는 용도. 색상은 <see cref="MiningLaserPalette"/>가 담당한다.
    /// 거리 단위는 모두 월드 유닛(32PPU 기준 1px = 0.03125).
    /// </summary>
    [Serializable]
    public struct MiningLaserStyle
    {
        [Header("Shape")]
        [Tooltip("빔 본체의 전체 폭")]
        [Min(0.01f)] public float width;
        [Tooltip("본체 폭 대비 중심(흰색) 영역 비율")]
        [Range(0f, 1f)] public float coreRatio;
        [Tooltip("본체 폭 대비 중간색 영역 비율 (바깥은 외곽선 색)")]
        [Range(0f, 1f)] public float middleRatio;
        [Tooltip("본체 바깥으로 퍼지는 글로우 폭 (본체 반폭 대비 배율)")]
        [Min(0f)] public float glowExtent;
        [Tooltip("글로우의 최대 불투명도")]
        [Range(0f, 1f)] public float glowAlpha;
        [Tooltip("색 경계의 부드러움 (0 = 픽셀아트처럼 딱 끊김)")]
        [Range(0f, 0.5f)] public float edgeSoftness;

        [Header("Chain")]
        [Tooltip("연쇄 한 단계마다 곱해지는 폭 배율")]
        [Range(0.1f, 1.5f)] public float chainWidthFalloff;
        [Tooltip("연쇄 한 단계마다 곱해지는 밝기 배율")]
        [Range(0.1f, 1.5f)] public float chainBrightnessFalloff;

        [Header("Impact")]
        [Tooltip("타점(대상 타일)에서 빔이 부풀어 오르는 정도 (본체 폭 대비 배율)")]
        [Min(0f)] public float impactBulge;
        [Tooltip("타점 부풀림이 퍼지는 거리")]
        [Min(0.01f)] public float impactRadius;

        [Header("Wobble")]
        [Tooltip("빔이 좌우로 흔들리는 최대 거리. 양 끝점은 고정된다.")]
        [Min(0f)] public float wobbleAmplitude;
        [Tooltip("단위 길이당 흔들림 파동 수")]
        [Min(0f)] public float wobbleFrequency;
        [Tooltip("흔들림 파동이 흐르는 속도 (초당 주기)")]
        public float wobbleSpeed;
        [Tooltip("0 = 규칙적인 사인파, 1 = 불규칙한 노이즈")]
        [Range(0f, 1f)] public float wobbleNoise;
        [Tooltip("흔들림을 표현하기 위한 메시 샘플 간격")]
        [Min(0.02f)] public float sampleSpacing;

        [Header("Flicker")]
        [Tooltip("빔 폭이 시간에 따라 떨리는 정도 (폭 대비 비율)")]
        [Range(0f, 1f)] public float flickerAmount;
        [Tooltip("폭 떨림 속도")]
        [Min(0f)] public float flickerSpeed;

        [Header("Flow")]
        [Tooltip("빔을 따라 흐르는 에너지 덩어리의 크기 (단위 길이당 개수)")]
        [Min(0f)] public float flowScale;
        [Tooltip("에너지가 흐르는 속도 (손에서 타점 방향, 유닛/초)")]
        public float flowSpeed;
        [Tooltip("흐름이 폭·밝기에 주는 영향")]
        [Range(0f, 1f)] public float flowStrength;

        [Header("Pixel")]
        [Tooltip("월드 픽셀 격자에 맞춰 빔을 도트로 그린다. 0이면 끈다.")]
        [Min(0f)] public float pixelsPerUnit;

        public static MiningLaserStyle Default => new()
        {
            width = 0.25f,
            coreRatio = 0.35f,
            middleRatio = 0.7f,
            glowExtent = 1.2f,
            glowAlpha = 0.45f,
            edgeSoftness = 0.08f,
            chainWidthFalloff = 0.8f,
            chainBrightnessFalloff = 0.85f,
            impactBulge = 0.6f,
            impactRadius = 0.3f,
            wobbleAmplitude = 0.035f,
            wobbleFrequency = 1.2f,
            wobbleSpeed = 1.5f,
            wobbleNoise = 0.5f,
            sampleSpacing = 0.08f,
            flickerAmount = 0.1f,
            flickerSpeed = 20f,
            flowScale = 2.5f,
            flowSpeed = 6f,
            flowStrength = 0.3f,
            pixelsPerUnit = 32f,
        };

        /// <summary>두 스타일을 섞는다. 업그레이드 진행도에 따라 점진적으로 바꿀 때 사용.</summary>
        public static MiningLaserStyle Lerp(in MiningLaserStyle a, in MiningLaserStyle b, float t)
        {
            t = Mathf.Clamp01(t);
            return new MiningLaserStyle
            {
                width = Mathf.Lerp(a.width, b.width, t),
                coreRatio = Mathf.Lerp(a.coreRatio, b.coreRatio, t),
                middleRatio = Mathf.Lerp(a.middleRatio, b.middleRatio, t),
                glowExtent = Mathf.Lerp(a.glowExtent, b.glowExtent, t),
                glowAlpha = Mathf.Lerp(a.glowAlpha, b.glowAlpha, t),
                edgeSoftness = Mathf.Lerp(a.edgeSoftness, b.edgeSoftness, t),
                chainWidthFalloff = Mathf.Lerp(a.chainWidthFalloff, b.chainWidthFalloff, t),
                chainBrightnessFalloff = Mathf.Lerp(a.chainBrightnessFalloff, b.chainBrightnessFalloff, t),
                impactBulge = Mathf.Lerp(a.impactBulge, b.impactBulge, t),
                impactRadius = Mathf.Lerp(a.impactRadius, b.impactRadius, t),
                wobbleAmplitude = Mathf.Lerp(a.wobbleAmplitude, b.wobbleAmplitude, t),
                wobbleFrequency = Mathf.Lerp(a.wobbleFrequency, b.wobbleFrequency, t),
                wobbleSpeed = Mathf.Lerp(a.wobbleSpeed, b.wobbleSpeed, t),
                wobbleNoise = Mathf.Lerp(a.wobbleNoise, b.wobbleNoise, t),
                sampleSpacing = Mathf.Lerp(a.sampleSpacing, b.sampleSpacing, t),
                flickerAmount = Mathf.Lerp(a.flickerAmount, b.flickerAmount, t),
                flickerSpeed = Mathf.Lerp(a.flickerSpeed, b.flickerSpeed, t),
                flowScale = Mathf.Lerp(a.flowScale, b.flowScale, t),
                flowSpeed = Mathf.Lerp(a.flowSpeed, b.flowSpeed, t),
                flowStrength = Mathf.Lerp(a.flowStrength, b.flowStrength, t),
                // 픽셀 격자는 섞으면 의미가 없으므로 절반을 기준으로 전환한다.
                pixelsPerUnit = t < 0.5f ? a.pixelsPerUnit : b.pixelsPerUnit,
            };
        }
    }
}

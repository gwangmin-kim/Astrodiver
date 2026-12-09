using UnityEngine;

namespace Astrodiver.Modes
{
    /// <summary>
    /// 모드가 조준 판정에 사용하는 기준선.
    /// 손 궤도 중심에서 손이 뻗은 방향으로 정의되며, 화면의 손은 항상 이 직선 위에 있다.
    /// </summary>
    public interface IAimSource
    {
        /// <summary>조준 기준점(손 궤도 중심). 몸 중심을 부드럽게 따라가며, 손이 이 점을 중심으로 궤도를 그린다.</summary>
        Vector2 AimOrigin { get; }

        /// <summary>현재 손이 뻗어 있는 방향(정규화).</summary>
        Vector2 AimDirection { get; }

        /// <summary>
        /// 조준 기준점에서 손까지의 거리. 손은 항상 AimOrigin + AimDirection * HandReach 에 놓인다.
        /// 사거리는 손에서부터 재므로, 탐색 거리에 이 값을 더한다.
        /// </summary>
        float HandReach { get; }
    }
}

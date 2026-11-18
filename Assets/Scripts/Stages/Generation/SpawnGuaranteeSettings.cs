using System;
using UnityEngine;

namespace Astrodiver.Stages.Generation
{
    /// <summary>
    /// 귀환 지점(ReturnArea) 주변을 비우고 그 아래 바닥을 보장하는 설정.
    /// 영역의 위치·크기는 씬의 ReturnArea가 정하고, 여기서는 그 주변 처리 방식만 정한다.
    /// </summary>
    [Serializable]
    public sealed class SpawnGuaranteeSettings
    {
        [SerializeField, Min(0)] private int _airTransitionCells = 3;
        [SerializeField] private bool _guaranteeFloor = true;
        [SerializeField, Min(1)] private int _floorWidthCells = 8;
        [SerializeField, Min(1)] private int _floorThicknessCells = 2;
        [SerializeField, Min(0)] private int _floorTransitionCells = 3;

        public int AirTransitionCells => _airTransitionCells;
        public bool GuaranteeFloor => _guaranteeFloor;
        public int FloorWidthCells => _floorWidthCells;
        public int FloorThicknessCells => _floorThicknessCells;
        public int FloorTransitionCells => _floorTransitionCells;

        public bool TryValidate(out string error)
        {
            if (_airTransitionCells < 0 || _floorTransitionCells < 0 ||
                (_guaranteeFloor && (_floorWidthCells < 1 || _floorThicknessCells < 1)))
            {
                error = "Spawn guarantee cell counts are invalid.";
                return false;
            }

            error = string.Empty;
            return true;
        }
    }
}

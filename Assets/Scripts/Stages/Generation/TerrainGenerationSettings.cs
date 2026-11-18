using Astrodiver.Stages.Map;
using System;
using UnityEngine;

namespace Astrodiver.Stages.Generation
{
    /// <summary>
    /// Perlin 노이즈 기반 지형 생성 설정. 기본 노이즈에 넓은/세부 레이어를 더한 뒤 밀도로 고체 여부를 판정한다.
    /// </summary>
    [Serializable]
    public sealed class TerrainGenerationSettings
    {
        [SerializeField] private MiningTileDefinition _terrainTile;
        [Header("Base Noise")]
        [SerializeField, Min(0.001f)] private float _horizontalScale = 12f;
        [SerializeField, Min(0.001f)] private float _verticalScale = 12f;
        [SerializeField, Range(0f, 1f)] private float _density = 0.5f;
        [Header("Additional Noise")]
        [SerializeField] private NoiseLayer _broadLayer = new(24f, 16f);
        [SerializeField] private NoiseLayer _detailLayer = new(4f, 3f);

        public MiningTileDefinition TerrainTile => _terrainTile;
        public float HorizontalScale => _horizontalScale;
        public float VerticalScale => _verticalScale;
        public float Density => _density;
        public NoiseLayer BroadLayer => _broadLayer;
        public NoiseLayer DetailLayer => _detailLayer;

        public bool TryValidate(out string error)
        {
            if (_terrainTile == null)
            {
                error = "Terrain tile is not assigned.";
                return false;
            }

            if (!GenerationMath.IsFinitePositive(_horizontalScale) ||
                !GenerationMath.IsFinitePositive(_verticalScale) ||
                !GenerationMath.IsFinite(_density) || _density < 0f || _density > 1f ||
                _broadLayer == null || !_broadLayer.IsValid ||
                _detailLayer == null || !_detailLayer.IsValid)
            {
                error = "Noise scales must be finite and positive; density and enabled amplitudes must be within 0..1.";
                return false;
            }

            error = string.Empty;
            return true;
        }
    }

    /// <summary>기본 노이즈에 (noise - 0.5) * amplitude 만큼 더해지는 추가 노이즈 레이어.</summary>
    [Serializable]
    public sealed class NoiseLayer
    {
        [SerializeField] private bool _enabled = true;
        [SerializeField, Min(0.001f)] private float _horizontalScale;
        [SerializeField, Min(0.001f)] private float _verticalScale;
        [SerializeField, Range(0f, 1f)] private float _amplitude;

        public NoiseLayer(float horizontalScale, float verticalScale)
        {
            _horizontalScale = horizontalScale;
            _verticalScale = verticalScale;
        }

        public bool IsActive => _enabled && _amplitude > 0f;
        public float HorizontalScale => _horizontalScale;
        public float VerticalScale => _verticalScale;
        public float Amplitude => _amplitude;
        public bool IsValid => !_enabled ||
            (GenerationMath.IsFinitePositive(_horizontalScale) &&
             GenerationMath.IsFinitePositive(_verticalScale) &&
             GenerationMath.IsFinite(_amplitude) && _amplitude >= 0f && _amplitude <= 1f);
    }
}

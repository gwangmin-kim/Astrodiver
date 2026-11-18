using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astrodiver.Stages.Generation
{
    /// <summary>
    /// 스테이지 맵 생성에 쓰이는 순수 데이터. 씬 의존 값(월드 경계, 귀환 지점)은 포함하지 않으며,
    /// StageGenerator가 이 프로필과 씬 참조를 조합해 맵을 생성한다.
    /// </summary>
    [CreateAssetMenu(
        fileName = "StageGenerationProfile",
        menuName = "Astrodiver/Stage/Stage Generation Profile")]
    public sealed class StageGenerationProfile : ScriptableObject
    {
        [SerializeField] private TerrainGenerationSettings _terrain = new();
        [SerializeField] private SpawnGuaranteeSettings _spawnGuarantee = new();
        [Tooltip("셀마다 풍부도가 가장 높은 광석 하나만 부여된다.")]
        [SerializeField] private OreGenerationRule[] _oreRules = Array.Empty<OreGenerationRule>();

        public TerrainGenerationSettings Terrain => _terrain;
        public SpawnGuaranteeSettings SpawnGuarantee => _spawnGuarantee;
        public IReadOnlyList<OreGenerationRule> OreRules => _oreRules ?? Array.Empty<OreGenerationRule>();

        public bool TryValidate(out string error)
        {
            if (_terrain == null)
            {
                error = "Terrain settings are missing.";
                return false;
            }

            if (!_terrain.TryValidate(out error))
            {
                error = $"Terrain: {error}";
                return false;
            }

            if (_spawnGuarantee == null)
            {
                error = "Spawn guarantee settings are missing.";
                return false;
            }

            if (!_spawnGuarantee.TryValidate(out error))
            {
                error = $"Spawn guarantee: {error}";
                return false;
            }

            IReadOnlyList<OreGenerationRule> rules = OreRules;
            if (rules.Count > sbyte.MaxValue)
            {
                error = $"At most {sbyte.MaxValue} ore rules are supported.";
                return false;
            }

            for (int i = 0; i < rules.Count; i++)
            {
                if (rules[i] != null && !rules[i].TryValidate(out error))
                {
                    error = $"Ore rule {i}: {error}";
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }
    }
}

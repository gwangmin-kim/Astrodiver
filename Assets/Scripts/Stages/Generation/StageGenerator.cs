using Astrodiver.Stages.Map;
using Astrodiver.World;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Astrodiver.Stages.Generation
{
    [DefaultExecutionOrder(-1100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(StageMap))]
    public sealed class StageGenerator : MonoBehaviour
    {
        private const int MaxCellCount = 1000000;

        [Tooltip("생성 프로필을 가져올 스테이지 설정. Definition.GenerationProfile을 사용한다.")]
        [SerializeField] private StageSceneSettings _stageSettings;
        [SerializeField] private WorldBounds2D _worldBounds;
        [SerializeField] private BoxCollider2D _returnArea;
        [Header("Debug")]
        [SerializeField] private bool _useFixedSeed;
        [SerializeField] private int _fixedSeed = 12345;

        private void Awake()
        {
            StageDefinition definition = _stageSettings != null ? _stageSettings.Definition : null;
            if (definition == null || definition.GenerationProfile == null)
            {
                Debug.LogError("StageGenerator: StageSceneSettings with a StageDefinition that has a generation profile is required.", this);
                return;
            }

            int seed = _useFixedSeed ? _fixedSeed : Guid.NewGuid().GetHashCode();
            Generate(definition.GenerationProfile, seed);
        }

        /// <summary>프로필과 이 씬의 경계·귀환 지점을 바탕으로 StageMap을 생성한다.</summary>
        public bool Generate(StageGenerationProfile profile, int seed)
        {
            StageMap stageMap = GetComponent<StageMap>();
            if (profile == null || stageMap == null || _worldBounds == null || _returnArea == null)
            {
                Debug.LogError("StageGenerator: Profile, StageMap, WorldBounds2D, and ReturnArea are required.", this);
                return false;
            }

            if (!profile.TryValidate(out string profileError))
            {
                Debug.LogError($"StageGenerator: Profile '{profile.name}' is invalid. {profileError}", profile);
                return false;
            }

            if (!stageMap.TryValidate(out string mapError))
            {
                Debug.LogError($"StageGenerator: {mapError}", this);
                return false;
            }

            Grid grid = stageMap.Grid;
            if (grid.cellLayout != GridLayout.CellLayout.Rectangle ||
                grid.cellSwizzle != GridLayout.CellSwizzle.XYZ ||
                grid.cellGap != Vector3.zero ||
                _worldBounds.transform.rotation != Quaternion.identity)
            {
                Debug.LogError("StageGenerator: Only axis-aligned world bounds and a unit rectangular Grid are supported.", this);
                return false;
            }

            if (!TryGetGenerationBounds(out BoundsInt cellBounds))
                return false;

            if (!_returnArea.enabled || !_returnArea.gameObject.activeInHierarchy ||
                !_returnArea.isTrigger || _returnArea.transform.rotation != Quaternion.identity)
            {
                Debug.LogError("StageGenerator: ReturnArea must be an active, axis-aligned BoxCollider2D trigger.", this);
                return false;
            }

            TerrainGenerationSettings terrain = profile.Terrain;
            SpawnGuaranteeSettings guarantee = profile.SpawnGuarantee;
            if (!TryGetReturnAreaBounds(out RectInt airBounds) ||
                !SpawnGuaranteeRule.TryGetFloorBounds(airBounds, guarantee.GuaranteeFloor,
                    guarantee.FloorWidthCells, guarantee.FloorThicknessCells, out RectInt floorBounds) ||
                !Contains(cellBounds, airBounds) ||
                (guarantee.GuaranteeFloor && !Contains(cellBounds, floorBounds)))
            {
                Debug.LogError("StageGenerator: ReturnArea and its required floor must fit inside the generated cell bounds.", this);
                return false;
            }

            IReadOnlyList<OreGenerationRule> oreRules = profile.OreRules;
            StageGenerationBuffer buffer = new(cellBounds);
            new PerlinTerrainRule(terrain, seed).Apply(buffer);
            buffer.Classify(terrain.Density);
            new SpawnGuaranteeRule(airBounds, floorBounds, guarantee.GuaranteeFloor,
                    guarantee.AirTransitionCells, guarantee.FloorTransitionCells, terrain.Density)
                .Apply(buffer);
            new OreDepositRule(oreRules, seed).Apply(buffer);

            TileBase[] tiles = new TileBase[buffer.CellCount];
            for (int i = 0; i < tiles.Length; i++)
            {
                if (buffer.Solid[i])
                    tiles[i] = terrain.TerrainTile;
            }

            OreDefinition[] orePalette = new OreDefinition[oreRules.Count];
            for (int i = 0; i < orePalette.Length; i++)
                orePalette[i] = oreRules[i] != null && oreRules[i].IsActive ? oreRules[i].Ore : null;

            stageMap.ApplyGeneratedTiles(cellBounds, tiles,
                new StageOreLayerData(orePalette, buffer.OreIndex, buffer.OreRichness));
            Debug.Log($"StageGenerator: Generated {cellBounds.size.x}x{cellBounds.size.y} cells from '{profile.name}' with seed {seed}.", this);
            return true;
        }

        private bool TryGetGenerationBounds(out BoundsInt bounds)
        {
            bounds = default;
            Vector2 worldMin = _worldBounds.WorldMin;
            Vector2 worldMax = _worldBounds.WorldMax;
            if (!IsFinite(worldMin.x) || !IsFinite(worldMin.y) ||
                !IsFinite(worldMax.x) || !IsFinite(worldMax.y) ||
                worldMin.x < int.MinValue + 1d || worldMin.y < int.MinValue + 1d ||
                worldMax.x > int.MaxValue - 1d || worldMax.y > int.MaxValue - 1d)
            {
                Debug.LogError("StageGenerator: World bounds must be finite and within the cell index range.", this);
                return false;
            }

            long minX = (long)Mathf.FloorToInt(worldMin.x) - 1;
            long minY = (long)Mathf.FloorToInt(worldMin.y) - 1;
            long maxX = (long)Mathf.CeilToInt(worldMax.x) + 1;
            long maxY = (long)Mathf.CeilToInt(worldMax.y) + 1;
            long width = maxX - minX;
            long height = maxY - minY;
            if (minX < int.MinValue || minY < int.MinValue ||
                maxX > int.MaxValue || maxY > int.MaxValue ||
                width <= 0 || height <= 0 ||
                width > MaxCellCount || height > MaxCellCount || width * height > MaxCellCount)
            {
                Debug.LogError($"StageGenerator: Cell area must contain 1..{MaxCellCount} cells.", this);
                return false;
            }

            bounds = new BoundsInt((int)minX, (int)minY, 0, (int)width, (int)height, 1);
            return true;
        }

        private bool TryGetReturnAreaBounds(out RectInt bounds)
        {
            bounds = default;
            Vector2 halfSize = _returnArea.size * 0.5f;
            Transform areaTransform = _returnArea.transform;
            Vector2 first = areaTransform.TransformPoint(_returnArea.offset - halfSize);
            Vector2 second = areaTransform.TransformPoint(_returnArea.offset + halfSize);
            Vector2 min = Vector2.Min(first, second);
            Vector2 max = Vector2.Max(first, second);
            if (!IsFinite(min.x) || !IsFinite(min.y) || !IsFinite(max.x) || !IsFinite(max.y) ||
                min.x <= int.MinValue || min.y <= int.MinValue ||
                max.x >= int.MaxValue || max.y >= int.MaxValue ||
                min.x >= max.x || min.y >= max.y)
                return false;

            int minX = Mathf.FloorToInt(min.x);
            int minY = Mathf.FloorToInt(min.y);
            int maxX = Mathf.CeilToInt(max.x);
            int maxY = Mathf.CeilToInt(max.y);
            if ((long)maxX - minX > int.MaxValue || (long)maxY - minY > int.MaxValue)
                return false;
            bounds = new RectInt(minX, minY, maxX - minX, maxY - minY);
            return true;
        }

        private static bool Contains(BoundsInt outer, RectInt inner) =>
            inner.xMin >= outer.xMin && inner.yMin >= outer.yMin &&
            inner.xMax <= outer.xMax && inner.yMax <= outer.yMax;

        private static bool IsFinite(float value) => GenerationMath.IsFinite(value);
    }
}

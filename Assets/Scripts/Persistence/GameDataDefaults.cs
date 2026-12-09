using Astrodiver.Persistence.GameData;
using UnityEngine;

namespace Astrodiver.Persistence
{
    [CreateAssetMenu(
        fileName = "GameDataDefaults",
        menuName = "Astrodiver/Save System/Game Data Defaults")]
    public sealed class GameDataDefaults : ScriptableObject
    {
        [SerializeField] private GameSaveData _data = new();
        [SerializeField] private PlayerStatsRuntimeData _playerStats = new();
        [SerializeField] private ModeRuntimeData _modes = new();
        [SerializeField] private InventoryRuntimeData _inventory = new();
        [SerializeField] private FacilityRuntimeData _facilities = new();
        [SerializeField] private UnlockRuntimeData _unlocks = new();

        public GameSaveData CreateSaveData()
        {
            _data ??= new GameSaveData();
            _data.RepairAfterLoad();

            string json = JsonUtility.ToJson(_data);
            GameSaveData copy = JsonUtility.FromJson<GameSaveData>(json) ?? new GameSaveData();
            copy.RepairAfterLoad();
            return copy;
        }

        public GameRuntimeData CreateRuntimeData()
        {
            return new GameRuntimeData(
                CreatePlayerStats(),
                CreateModes(),
                CreateInventory(),
                CreateFacilities(),
                CreateUnlocks());
        }

        public PlayerStatsRuntimeData CreatePlayerStats()
        {
            _playerStats ??= new PlayerStatsRuntimeData();
            return Clone(_playerStats) ?? new PlayerStatsRuntimeData();
        }

        public ModeRuntimeData CreateModes()
        {
            _modes ??= new ModeRuntimeData();
            return Clone(_modes) ?? new ModeRuntimeData();
        }

        public InventoryRuntimeData CreateInventory()
        {
            _inventory ??= new InventoryRuntimeData();
            return Clone(_inventory) ?? new InventoryRuntimeData();
        }

        public FacilityRuntimeData CreateFacilities()
        {
            _facilities ??= new FacilityRuntimeData();
            return Clone(_facilities) ?? new FacilityRuntimeData();
        }

        public UnlockRuntimeData CreateUnlocks()
        {
            _unlocks ??= new UnlockRuntimeData();
            return Clone(_unlocks) ?? new UnlockRuntimeData();
        }

        private void OnValidate()
        {
            _data ??= new GameSaveData();
            _playerStats ??= new PlayerStatsRuntimeData();
            _modes ??= new ModeRuntimeData();
            _inventory ??= new InventoryRuntimeData();
            _facilities ??= new FacilityRuntimeData();
            _unlocks ??= new UnlockRuntimeData();
            _data.RepairAfterLoad();
        }

        private static T Clone<T>(T value)
        {
            return JsonUtility.FromJson<T>(JsonUtility.ToJson(value));
        }
    }
}

using System;

namespace Astrodiver.Persistence.GameData
{
    /// <summary>
    /// 기본값과 저장된 진행 상태로부터 구축된 인게임 런타임 데이터의 루트입니다.
    /// </summary>
    [Serializable]
    public sealed class GameRuntimeData
    {
        public GameRuntimeData(
            PlayerStatsRuntimeData playerStats,
            ModeRuntimeData modes,
            InventoryRuntimeData inventory,
            FacilityRuntimeData facilities,
            UnlockRuntimeData unlocks)
        {
            PlayerStats = playerStats ?? throw new ArgumentNullException(nameof(playerStats));
            Modes = modes ?? throw new ArgumentNullException(nameof(modes));
            Inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            Facilities = facilities ?? throw new ArgumentNullException(nameof(facilities));
            Unlocks = unlocks ?? throw new ArgumentNullException(nameof(unlocks));
            MiningTileDropMultipliers = new MiningTileDropMultiplierRuntimeData();
        }

        public PlayerStatsRuntimeData PlayerStats { get; }
        public ModeRuntimeData Modes { get; }
        public InventoryRuntimeData Inventory { get; }
        public FacilityRuntimeData Facilities { get; }
        public UnlockRuntimeData Unlocks { get; }
        public MiningTileDropMultiplierRuntimeData MiningTileDropMultipliers { get; }
    }
}

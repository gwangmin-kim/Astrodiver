namespace Astrodiver.Upgrades.Effects.NumericUpgrades
{
    public enum NumericUpgradeTarget
    {
        // Player movement: 1000-1099
        MovementSpeedRatio = 1000,
        RiseSpeedRatio = 1001,
        RiseAccelerationRatio = 1002,

        // Battery: 1100-1199
        BatteryCapacity = 1100,

        // Magnet: 1200-1299
        MagnetRadiusRatio = 1200,

        // Mining mode: 1300-1399
        MiningAttackRangeRatio = 1300,
        MiningChainCount = 1301,
    }
}

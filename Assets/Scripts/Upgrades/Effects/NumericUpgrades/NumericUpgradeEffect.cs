using Astrodiver.Modes.Mining;
using Astrodiver.Persistence.GameData;
using Astrodiver.Player.Actions;
using Astrodiver.ResourceFragments;
using Astrodiver.Upgrades;
using System;
using UnityEngine;

namespace Astrodiver.Upgrades.Effects.NumericUpgrades
{
    public enum NumericUpgradeOperation
    {
        Add = 0,
        Multiply = 1,
        Set = 2
    }

    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "NumericUpgradeEffect")]
    public sealed class NumericUpgradeEffect : UpgradeEffect
    {
        [SerializeField]
        private NumericUpgradeTarget _target =
            NumericUpgradeTarget.MovementSpeedRatio;
        [SerializeField] private NumericUpgradeOperation _operation = NumericUpgradeOperation.Add;
        [SerializeField] private float _value;

        public NumericUpgradeEffect()
        {
        }

        public NumericUpgradeEffect(
            NumericUpgradeTarget target,
            NumericUpgradeOperation operation,
            float value)
        {
            _target = target;
            _operation = operation;
            _value = value;
        }

        public NumericUpgradeTarget Target => _target;
        public NumericUpgradeOperation Operation => _operation;
        public float Value => _value;

        public override bool TryCreatePreview(
            GameRuntimeData runtimeData,
            out UpgradeEffectPreview preview)
        {
            if (runtimeData == null ||
                !TryGetCurrentValue(runtimeData, out float currentValue))
            {
                preview = default;
                return false;
            }

            bool isInteger = _target == NumericUpgradeTarget.MiningChainCount;
            float nextValue = ApplyFloat(currentValue, 0f);
            if (isInteger) nextValue = Mathf.Round(nextValue);
            preview = UpgradeEffectPreview.Numeric(currentValue, nextValue, isInteger);
            return true;
        }

        /// <summary>
        /// 유효한 업그레이드 효과인지 검증
        /// </summary>
        public override bool TryValidate(out string error)
        {
            if (!Enum.IsDefined(typeof(NumericUpgradeTarget), _target))
            {
                error = $"Unknown numeric upgrade target value '{(int)_target}'.";
                return false;
            }

            if (!Enum.IsDefined(typeof(NumericUpgradeOperation), _operation))
            {
                error = $"Unknown numeric upgrade operation value '{(int)_operation}'.";
                return false;
            }

            if (_operation == NumericUpgradeOperation.Multiply && _value < 0f)
            {
                error = "A multiply effect cannot use a negative value.";
                return false;
            }

            if (float.IsNaN(_value) || float.IsInfinity(_value))
            {
                error = "A numeric effect requires a finite value.";
                return false;
            }

            error = null;
            return true;
        }

        public override bool TryApply(UpgradeEffectContext context, out string error)
        {
            if (context == null)
            {
                error = "Upgrade effect context is null.";
                return false;
            }

            if (!TryValidate(out error))
            {
                return false;
            }

            GameRuntimeData data = context.RuntimeData;
            PlayerStatsRuntimeData player = data.PlayerStats;

            switch (_target)
            {
                case NumericUpgradeTarget.MovementSpeedRatio:
                case NumericUpgradeTarget.RiseSpeedRatio:
                case NumericUpgradeTarget.RiseAccelerationRatio:
                    {
                        PlayerMovementData value = player.movement;
                        switch (_target)
                        {
                            case NumericUpgradeTarget.MovementSpeedRatio:
                                value.moveSpeedRatio = ApplyFloat(value.moveSpeedRatio, 0f);
                                break;
                            case NumericUpgradeTarget.RiseSpeedRatio:
                                value.riseSpeedRatio = ApplyFloat(value.riseSpeedRatio, 0f);
                                break;
                            case NumericUpgradeTarget.RiseAccelerationRatio:
                                value.riseAccelerationRatio =
                                    ApplyFloat(value.riseAccelerationRatio, 0f);
                                break;
                        }

                        player.movement = value;
                        break;
                    }
                case NumericUpgradeTarget.BatteryCapacity:
                    {
                        BatteryData value = player.battery;
                        value.amount = ApplyFloat(value.amount, 0f);
                        player.battery = value;
                        break;
                    }
                case NumericUpgradeTarget.MagnetRadiusRatio:
                    {
                        MagnetData value = player.magnet;
                        value.radiusRatio = ApplyFloat(value.radiusRatio, 0f);
                        player.magnet = value;
                        break;
                    }
                case NumericUpgradeTarget.MiningAttackRangeRatio:
                    {
                        MiningModeData value = data.Modes.mining;
                        value.attackRangeRatio = ApplyFloat(value.attackRangeRatio, 0f);
                        data.Modes.mining = value;
                        break;
                    }
                case NumericUpgradeTarget.MiningChainCount:
                    {
                        MiningModeData value = data.Modes.mining;
                        value.chainCount = Mathf.RoundToInt(ApplyFloat(value.chainCount, 0f));
                        data.Modes.mining = value;
                        break;
                    }
                default:
                    error = $"Unsupported numeric upgrade target '{_target}'.";
                    return false;
            }

            error = null;
            return true;
        }

        private bool TryGetCurrentValue(
            GameRuntimeData data,
            out float value)
        {
            switch (_target)
            {
                case NumericUpgradeTarget.MovementSpeedRatio:
                    value = data.PlayerStats.movement.moveSpeedRatio;
                    return true;
                case NumericUpgradeTarget.RiseSpeedRatio:
                    value = data.PlayerStats.movement.riseSpeedRatio;
                    return true;
                case NumericUpgradeTarget.RiseAccelerationRatio:
                    value = data.PlayerStats.movement.riseAccelerationRatio;
                    return true;
                case NumericUpgradeTarget.BatteryCapacity:
                    value = data.PlayerStats.battery.amount;
                    return true;
                case NumericUpgradeTarget.MagnetRadiusRatio:
                    value = data.PlayerStats.magnet.radiusRatio;
                    return true;
                case NumericUpgradeTarget.MiningAttackRangeRatio:
                    value = data.Modes.mining.attackRangeRatio;
                    return true;
                case NumericUpgradeTarget.MiningChainCount:
                    value = data.Modes.mining.chainCount;
                    return true;
                default:
                    value = 0f;
                    return false;
            }
        }

        private float ApplyFloat(float current, float minimum)
        {
            float result = _operation switch
            {
                NumericUpgradeOperation.Add => current + _value,
                NumericUpgradeOperation.Multiply => current * _value,
                NumericUpgradeOperation.Set => _value,
                _ => current
            };

            return Mathf.Max(minimum, result);
        }
    }
}

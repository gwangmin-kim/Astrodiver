using Astrodiver.Persistence.GameData;
using Astrodiver.Unlocks;
using System;
using UnityEngine;

namespace Astrodiver.Upgrades.Effects.UnlockUpgrades
{
    /// <summary>
    /// 지정한 기능을 해금한다. 새 해금이 필요하면 <see cref="UnlockId"/>에 값만 추가하면 되고,
    /// 이 효과는 수정할 필요가 없다. 해금 여부는 사용하는 쪽에서
    /// <see cref="UnlockRuntimeData.IsUnlocked"/>로 조회한다.
    /// </summary>
    [Serializable]
    public sealed class UnlockUpgradeEffect : UpgradeEffect
    {
        [SerializeField] private UnlockId _target = UnlockId.None;

        public UnlockUpgradeEffect()
        {
        }

        public UnlockUpgradeEffect(UnlockId target)
        {
            _target = target;
        }

        public UnlockId Target => _target;

        public override bool TryCreatePreview(
            GameRuntimeData runtimeData,
            out UpgradeEffectPreview preview)
        {
            preview = UpgradeEffectPreview.Unlock();
            return true;
        }

        public override bool TryValidate(out string error)
        {
            if (_target == UnlockId.None)
            {
                error = "An unlock effect requires a target.";
                return false;
            }

            if (!Enum.IsDefined(typeof(UnlockId), _target))
            {
                error = $"Unknown unlock id value '{(int)_target}'.";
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

            context.RuntimeData.Unlocks.Unlock(_target);
            return true;
        }
    }
}

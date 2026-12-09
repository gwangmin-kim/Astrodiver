using Astrodiver.Unlocks;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astrodiver.Persistence.GameData
{
    /// <summary>
    /// 현재 해금된 기능 목록.
    /// 기본값(GameDataDefaults)에 넣어 둔 항목은 처음부터 해금되고,
    /// 이후 업그레이드 효과가 런타임 데이터를 재구축할 때마다 항목을 추가한다.
    /// </summary>
    [Serializable]
    public sealed class UnlockRuntimeData
    {
        [SerializeField] private List<UnlockId> _unlocked = new();

        public IReadOnlyList<UnlockId> Unlocked => _unlocked;

        public bool IsUnlocked(UnlockId id)
        {
            return id != UnlockId.None && _unlocked != null && _unlocked.Contains(id);
        }

        internal void Unlock(UnlockId id)
        {
            if (id == UnlockId.None) return;
            _unlocked ??= new List<UnlockId>();
            if (!_unlocked.Contains(id)) _unlocked.Add(id);
        }
    }
}

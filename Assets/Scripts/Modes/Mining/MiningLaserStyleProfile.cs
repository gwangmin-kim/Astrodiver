using UnityEngine;

namespace Astrodiver.Modes.Mining
{
    /// <summary>
    /// 재사용 가능한 레이저 스타일 에셋. 업그레이드 단계마다 하나씩 만들어 두고 교체하거나 섞어 쓸 수 있다.
    /// </summary>
    [CreateAssetMenu(
        fileName = "MiningLaserStyle",
        menuName = "Astrodiver/Modes/Mining Laser Style")]
    public sealed class MiningLaserStyleProfile : ScriptableObject
    {
        [SerializeField] private MiningLaserStyle _style = MiningLaserStyle.Default;

        public MiningLaserStyle Style => _style;

        private void Reset()
        {
            _style = MiningLaserStyle.Default;
        }

    #if UNITY_EDITOR
        /// <summary>에디터에서 값이 바뀌면 알린다. 플레이 중 실시간 튜닝용.</summary>
        public static event System.Action<MiningLaserStyleProfile> EditorChanged;

        private void OnValidate()
        {
            EditorChanged?.Invoke(this);
        }
    #endif
    }
}

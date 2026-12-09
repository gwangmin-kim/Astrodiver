using Astrodiver.Modes.Mining;
using UnityEngine;

namespace Astrodiver.Player.Actions
{
    /// <summary>
    /// 손 자체가 도구가 되는 표현. 현재 모드(와 채굴 모드의 드릴/레이저 단계)에 맞는 손 스프라이트로 바꾼다.
    /// 모드별 스프라이트가 비어 있으면 기본 손 스프라이트를 그대로 쓴다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerHandVisual : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerModeController _modeController;
        [SerializeField] private SpriteRenderer _handRenderer;

        [Header("Hand Sprites")]
        [Tooltip("모드별 스프라이트가 비어 있을 때 쓰는 기본 손")]
        [SerializeField] private Sprite _defaultSprite;
        [SerializeField] private Sprite _captureSprite;
        [Tooltip("채굴 모드, 레이저 해금 전")]
        [SerializeField] private Sprite _miningDrillSprite;
        [Tooltip("채굴 모드, 레이저 해금 후")]
        [SerializeField] private Sprite _miningLaserSprite;

        private void Awake()
        {
            if (_modeController == null) _modeController = GetComponentInParent<PlayerModeController>();
            if (_handRenderer == null) _handRenderer = GetComponentInChildren<SpriteRenderer>(true);
            if (_defaultSprite == null && _handRenderer != null) _defaultSprite = _handRenderer.sprite;
        }

        // 레이저 해금은 모드 전환과 무관하게 바뀔 수 있으므로 매 프레임 확인한다.
        private void LateUpdate()
        {
            if (_handRenderer == null || _modeController == null) return;

            Sprite sprite = ResolveSprite();
            if (_handRenderer.sprite != sprite) _handRenderer.sprite = sprite;
        }

        private Sprite ResolveSprite()
        {
            Sprite sprite = _modeController.CurrentMode switch
            {
                PlayerMode.Capture => _captureSprite,
                PlayerMode.Mining => IsMiningLaser() ? _miningLaserSprite : _miningDrillSprite,
                _ => null,
            };
            return sprite != null ? sprite : _defaultSprite;
        }

        private bool IsMiningLaser()
        {
            MiningModeController mining = _modeController.MiningMode;
            return mining != null && mining.IsLaserMode;
        }
    }
}

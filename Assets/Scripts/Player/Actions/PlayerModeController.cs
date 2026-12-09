using Astrodiver.Modes.Capture;
using Astrodiver.Modes.Mining;
using Astrodiver.Player;
using UnityEngine;

namespace Astrodiver.Player.Actions
{
    public enum PlayerMode
    {
        Capture,
        Mining
    }

    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerModeController : MonoBehaviour
    {
        [Header("Required Components")]
        [SerializeField] private PlayerInputHandler _inputHandler;
        [SerializeField] private CaptureModeController _captureMode;
        [SerializeField] private MiningModeController _miningMode;
        [SerializeField] private PlayerAimController _aimController;

        private PlayerMode _currentMode = PlayerMode.Mining;

        public PlayerMode CurrentMode => _currentMode;
        public CaptureModeController CaptureMode => _captureMode;
        public MiningModeController MiningMode => _miningMode;
        public event System.Action<PlayerMode> ModeChanged;

        private void Awake()
        {
            if (_inputHandler == null) _inputHandler = GetComponent<PlayerInputHandler>();
            if (_captureMode == null) _captureMode = GetComponentInChildren<CaptureModeController>();
            if (_miningMode == null) _miningMode = GetComponentInChildren<MiningModeController>();
            if (_aimController == null) _aimController = GetComponent<PlayerAimController>();

            // 채굴 판정은 손 끝이 아닌 손 궤도 중심(몸을 부드럽게 따라감) 기준으로 수행한다.
            _miningMode.SetAimSource(_aimController);
        }

        private void Start()
        {
            _currentMode = PlayerMode.Mining;
            SetModeActive(_captureMode, false);
            SetModeActive(_miningMode, true);
            ModeChanged?.Invoke(_currentMode);
        }

        private void OnEnable()
        {
            _inputHandler.CaptureStarted += OnPressCapture;
            _inputHandler.CaptureEnded += OnReleaseCapture;

            _inputHandler.AttackStarted += OnPressAttack;
            _inputHandler.AttackEnded += OnReleaseAttack;
        }

        private void OnDisable()
        {
            _inputHandler.CaptureStarted -= OnPressCapture;
            _inputHandler.CaptureEnded -= OnReleaseCapture;

            _inputHandler.AttackStarted -= OnPressAttack;
            _inputHandler.AttackEnded -= OnReleaseAttack;
        }

        private bool SwitchMode(PlayerMode mode)
        {
            if (_currentMode == mode) return true;

            switch (mode)
            {
                case PlayerMode.Capture:
                    if (!_captureMode.IsUnlocked || !_miningMode.IsSwitchable) return false;

                    SetModeActive(_captureMode, true);
                    SetModeActive(_miningMode, false);
                    break;

                case PlayerMode.Mining:
                    if (!_captureMode.IsSwitchable) return false;

                    SetModeActive(_captureMode, false);
                    SetModeActive(_miningMode, true);
                    break;
            }

            _currentMode = mode;
            ModeChanged?.Invoke(_currentMode);
            return true;
        }

        private void OnPressCapture()
        {
            if (!_captureMode.IsUnlocked) return;
            if (!SwitchMode(PlayerMode.Capture)) return;
            _captureMode.OnPressCapture();
        }

        private void OnReleaseCapture()
        {
            if (_currentMode != PlayerMode.Capture) return;
            _captureMode.OnReleaseCapture();
        }

        private void OnPressAttack()
        {
            if (!_miningMode.HasAmmo) return;
            if (!SwitchMode(PlayerMode.Mining)) return;
            _miningMode.isAttacking = true;
        }

        private void OnReleaseAttack()
        {
            if (_currentMode != PlayerMode.Mining) return;
            _miningMode.isAttacking = false;
        }

        private static void SetModeActive(MonoBehaviour mode, bool isActive)
        {
            // Controllers must remain active so world objects they own (such as launched nets)
            // can continue their lifecycle while another mode is selected.
            mode.gameObject.SetActive(true);

            // TODO: Sprite 루트 오브젝트를 할당해주고, 해당 오브젝트를 켜고 끄는 방식으로 변경 (런타임에 컴포넌트를 찾을 필요 없도록)
            Renderer[] renderers = mode.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = isActive;
            }
        }
    }
}

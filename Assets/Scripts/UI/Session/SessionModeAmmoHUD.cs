using Astrodiver.Modes.Capture;
using Astrodiver.Modes.Mining;
using Astrodiver.Player;
using Astrodiver.Player.Actions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Astrodiver.UI.Session
{
    [DisallowMultipleComponent]
    public sealed class SessionModeAmmoHUD : MonoBehaviour
    {
        [System.Serializable]
        private sealed class ModeSlot
        {
            [SerializeField] private GameObject _root;
            [SerializeField] private Image _background;
            [SerializeField] private Image _icon;
            [SerializeField] private TextMeshProUGUI _ammoText;

            private Color _backgroundColor;
            private Color _iconColor;
            private bool _colorsCached;

            public void SetVisible(bool isVisible)
            {
                if (_root != null) _root.SetActive(isVisible);
            }

            public void SetAmmo(int currentAmmo, int totalAmmo)
            {
                if (_ammoText != null) _ammoText.text = $"{currentAmmo} / {totalAmmo}";
            }

            public void SetSelected(bool isSelected, Color inactiveTint)
            {
                CacheColors();
                Color tint = isSelected ? Color.white : inactiveTint;
                if (_background != null) _background.color = Multiply(_backgroundColor, tint);
                if (_icon != null) _icon.color = Multiply(_iconColor, tint);
            }

            private void CacheColors()
            {
                if (_colorsCached) return;
                _backgroundColor = _background != null ? _background.color : Color.white;
                _iconColor = _icon != null ? _icon.color : Color.white;
                _colorsCached = true;
            }

            private static Color Multiply(Color color, Color multiplier)
            {
                return new Color(
                    color.r * multiplier.r,
                    color.g * multiplier.g,
                    color.b * multiplier.b,
                    color.a * multiplier.a);
            }
        }

        [Header("Slot References")]
        [SerializeField] private ModeSlot _captureSlot;
        [SerializeField] private ModeSlot _miningSlot;
        [SerializeField] private Color _inactiveTint = new(0.4f, 0.4f, 0.4f, 0.8f);

        private PlayerModeController _modeController;
        private CaptureModeController _captureMode;
        private MiningModeController _miningMode;

        private void OnEnable()
        {
            Bind(ResolveModeController());
        }

        private void Start()
        {
            Bind(ResolveModeController());
        }

        private void OnDisable()
        {
            Unbind();
        }

        private PlayerModeController ResolveModeController()
        {
            return PlayerContext.Instance != null
                ? PlayerContext.Instance.GetComponent<PlayerModeController>()
                : null;
        }

        private void Bind(PlayerModeController modeController)
        {
            if (_modeController == modeController)
            {
                RefreshAll();
                return;
            }

            Unbind();
            _modeController = modeController;
            if (_modeController == null) return;

            _captureMode = _modeController.CaptureMode;
            _miningMode = _modeController.MiningMode;
            _modeController.ModeChanged += HandleModeChanged;
            if (_captureMode != null) _captureMode.AmmoChanged += HandleCaptureAmmoChanged;
            if (_miningMode != null) _miningMode.AmmoChanged += HandleMiningAmmoChanged;
            RefreshAll();
        }

        private void Unbind()
        {
            if (_modeController != null) _modeController.ModeChanged -= HandleModeChanged;
            if (_captureMode != null) _captureMode.AmmoChanged -= HandleCaptureAmmoChanged;
            if (_miningMode != null) _miningMode.AmmoChanged -= HandleMiningAmmoChanged;
            _modeController = null;
            _captureMode = null;
            _miningMode = null;
        }

        private void RefreshAll()
        {
            bool isCaptureUnlocked = _captureMode != null && _captureMode.IsUnlocked;
            _captureSlot?.SetVisible(isCaptureUnlocked);
            if (_captureMode != null) _captureSlot?.SetAmmo(_captureMode.RemainingAmmo, _captureMode.TotalAmmo);
            if (_miningMode != null) _miningSlot?.SetAmmo(_miningMode.RemainingAmmo, _miningMode.TotalAmmo);
            if (_modeController != null) HandleModeChanged(_modeController.CurrentMode);
        }

        private void HandleCaptureAmmoChanged(int currentAmmo, int totalAmmo)
        {
            _captureSlot?.SetAmmo(currentAmmo, totalAmmo);
        }

        private void HandleMiningAmmoChanged(int currentAmmo, int totalAmmo)
        {
            _miningSlot?.SetAmmo(currentAmmo, totalAmmo);
        }

        private void HandleModeChanged(PlayerMode selectedMode)
        {
            _captureSlot?.SetSelected(selectedMode == PlayerMode.Capture, _inactiveTint);
            _miningSlot?.SetSelected(selectedMode == PlayerMode.Mining, _inactiveTint);
        }
    }
}

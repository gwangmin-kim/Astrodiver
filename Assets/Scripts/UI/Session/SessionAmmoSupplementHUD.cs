using Astrodiver.Modes.Capture;
using Astrodiver.Modes.Mining;
using Astrodiver.Player;
using Astrodiver.Player.Actions;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Astrodiver.UI.Session
{
    [DisallowMultipleComponent]
    public sealed class SessionAmmoSupplementHUD : MonoBehaviour
    {
        [System.Serializable]
        private sealed class NetAmmoStack
        {
            [SerializeField] private GameObject _root;
            [SerializeField] private RectTransform _iconRoot;
            [SerializeField] private GameObject _iconTemplate;

            private readonly List<GameObject> _icons = new();

            public void SetVisible(bool isVisible)
            {
                if (_root != null) _root.SetActive(isVisible);
            }

            public void SetAmmo(int currentAmmo, int totalAmmo)
            {
                int visibleCount = Mathf.Clamp(currentAmmo, 0, Mathf.Max(0, totalAmmo));
                while (_icons.Count < visibleCount)
                {
                    GameObject icon = Instantiate(_iconTemplate, _iconRoot);
                    icon.gameObject.SetActive(true);
                    _icons.Add(icon);
                }

                for (int index = 0; index < _icons.Count; index++)
                {
                    GameObject icon = _icons[index];
                    if (icon == null) continue;

                    icon.SetActive(index < visibleCount);
                }
            }
        }

        [System.Serializable]
        private sealed class MiningAmmoBar
        {
            [SerializeField] private GameObject _root;
            [SerializeField] private Slider _slider;

            public void SetVisible(bool isVisible)
            {
                if (_root != null) _root.SetActive(isVisible);
            }

            public void SetAmmo(int currentAmmo, int totalAmmo)
            {
                float normalized = totalAmmo > 0
                    ? Mathf.Clamp01((float)currentAmmo / totalAmmo)
                    : 0f;
                if (_slider != null) _slider.SetValueWithoutNotify(normalized);
            }
        }

        [SerializeField] private NetAmmoStack _netAmmoStack;
        [SerializeField] private MiningAmmoBar _miningAmmoBar;

        private PlayerModeController _modeController;
        private CaptureModeController _captureMode;
        private MiningModeController _miningMode;

        private void OnEnable() => Bind(ResolveModeController());

        private void Start() => Bind(ResolveModeController());

        private void OnDisable() => Unbind();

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
                Refresh();
                return;
            }

            Unbind();
            _modeController = modeController;
            if (_modeController == null)
            {
                _netAmmoStack?.SetVisible(false);
                _miningAmmoBar?.SetVisible(false);
                return;
            }

            _captureMode = _modeController.CaptureMode;
            _miningMode = _modeController.MiningMode;
            _modeController.ModeChanged += HandleModeChanged;
            if (_captureMode != null) _captureMode.AmmoChanged += HandleCaptureAmmoChanged;
            if (_miningMode != null) _miningMode.AmmoChanged += HandleMiningAmmoChanged;
            Refresh();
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

        private void Refresh()
        {
            if (_captureMode != null) HandleCaptureAmmoChanged(_captureMode.RemainingAmmo, _captureMode.TotalAmmo);
            if (_miningMode != null) HandleMiningAmmoChanged(_miningMode.RemainingAmmo, _miningMode.TotalAmmo);
            if (_modeController != null) HandleModeChanged(_modeController.CurrentMode);
        }

        private void HandleModeChanged(PlayerMode selectedMode)
        {
            _netAmmoStack?.SetVisible(
                selectedMode == PlayerMode.Capture &&
                _captureMode != null &&
                _captureMode.IsUnlocked);
            _miningAmmoBar?.SetVisible(selectedMode == PlayerMode.Mining);
        }

        private void HandleCaptureAmmoChanged(int currentAmmo, int totalAmmo)
        {
            _netAmmoStack?.SetAmmo(currentAmmo, totalAmmo);
        }

        private void HandleMiningAmmoChanged(int currentAmmo, int totalAmmo)
        {
            _miningAmmoBar?.SetAmmo(currentAmmo, totalAmmo);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// One on/off button of the Settings popup (sound, music, vibration): shows the ON or OFF sprite and reports taps.
    /// View only - the setting itself is changed by <see cref="SettingsController"/>. Same as the Sand Truck one.
    /// </summary>
    public sealed class SettingsToggleView : MonoBehaviour
    {
        [Header("Wiring")]
        [Tooltip("Button the player taps.")]
        [SerializeField] private Button _button;

        [Tooltip("Image that swaps between the ON and OFF sprites.")]
        [SerializeField] private Image _image;

        [Header("Art")]
        [Tooltip("Sprite shown while the setting is ON (coloured button).")]
        [SerializeField] private Sprite _onSprite;

        [Tooltip("Sprite shown while the setting is OFF (grey button).")]
        [SerializeField] private Sprite _offSprite;

        [Tooltip("Overlay shown only while the setting is OFF, e.g. the red slash across the icon. Leave empty when the OFF look comes from the OFF sprite alone.")]
        [SerializeField] private GameObject _offOverlay;

        private bool _listening;

        public event Action Clicked;

        /// <summary>Shows the ON or OFF look. Swaps the sprite only when it changes.</summary>
        public void SetOn(bool on)
        {
            Listen();
            Sprite sprite = on ? _onSprite : _offSprite;
            if (_image != null && sprite != null && _image.sprite != sprite)
            {
                _image.sprite = sprite;
            }

            if (_offOverlay != null && _offOverlay.activeSelf == on)
            {
                _offOverlay.SetActive(!on);
            }
        }

        private void Awake() => Listen();

        private void Listen()
        {
            if (_listening || _button == null)
            {
                return;
            }

            _listening = true;
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleClick() => Clicked?.Invoke();

        private void OnDestroy()
        {
            if (_listening && _button != null)
            {
                _button.onClick.RemoveListener(HandleClick);
            }
        }
    }
}

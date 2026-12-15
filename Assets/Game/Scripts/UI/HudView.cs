using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>Canvas_HUD (always on): level pill + Settings (gear) button. Restart lives in the Settings popup.</summary>
    public sealed class HudView : MonoBehaviour
    {
        [Tooltip("Shows 'Level N' inside the level pill.")]
        [SerializeField] private TMP_Text _levelText;

        [Tooltip("Gear button that opens the Settings popup.")]
        [SerializeField] private Button _settingsButton;

        [Tooltip("Level label format. {0} = level number.")]
        [SerializeField] private string _levelFormat = "Level {0}";

        private int _shownLevel = -1;

        public event Action SettingsPressed;

        private void Awake()
        {
            if (_settingsButton != null)
            {
                _settingsButton.onClick.AddListener(HandleSettings);
            }
        }

        private void OnDestroy()
        {
            if (_settingsButton != null)
            {
                _settingsButton.onClick.RemoveListener(HandleSettings);
            }
        }

        /// <summary>Updates the label only when the number changes.</summary>
        public void SetLevel(int level)
        {
            if (level == _shownLevel)
            {
                return;
            }

            _shownLevel = level;
            _levelText.text = string.Format(_levelFormat, level);
        }

        /// <summary>The gear hides once the level is won, so the finish can't be paused or restarted.</summary>
        public void SetSettingsVisible(bool value)
        {
            if (_settingsButton != null && _settingsButton.gameObject.activeSelf != value)
            {
                _settingsButton.gameObject.SetActive(value);
            }
        }

        private void HandleSettings() => SettingsPressed?.Invoke();
    }
}

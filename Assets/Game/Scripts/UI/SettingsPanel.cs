using System;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Settings popup (Canvas_Settings): sound / music / vibration toggles, Restart and Close.
    /// View only - reports taps; <see cref="SettingsController"/> changes the settings and the game (Sand Truck layout).
    /// </summary>
    public sealed class SettingsPanel : UIScreen
    {
        [Header("Settings")]
        [Tooltip("Close (X) button.")]
        [SerializeField] private Button _closeButton;

        [Tooltip("Sound effects on/off button.")]
        [SerializeField] private SettingsToggleView _sound;

        [Tooltip("Music on/off button.")]
        [SerializeField] private SettingsToggleView _music;

        [Tooltip("Vibration on/off button.")]
        [SerializeField] private SettingsToggleView _vibration;

        [Tooltip("RESTART button (starts the current level again).")]
        [SerializeField] private Button _restartButton;

        private bool _listening;

        public event Action CloseClicked;
        public event Action SoundClicked;
        public event Action MusicClicked;
        public event Action VibrationClicked;
        public event Action RestartClicked;

        public bool IsOpen => IsShown;

        public void Show(bool sound, bool music, bool vibration)
        {
            Listen();
            SetToggles(sound, music, vibration);
            ShowScreen();
        }

        public void SetToggles(bool sound, bool music, bool vibration)
        {
            if (_sound != null) _sound.SetOn(sound);
            if (_music != null) _music.SetOn(music);
            if (_vibration != null) _vibration.SetOn(vibration);
        }

        private void Listen()
        {
            if (_listening)
            {
                return;
            }

            _listening = true;
            if (_closeButton != null) _closeButton.onClick.AddListener(HandleClose);
            if (_restartButton != null) _restartButton.onClick.AddListener(HandleRestart);
            if (_sound != null) _sound.Clicked += HandleSound;
            if (_music != null) _music.Clicked += HandleMusic;
            if (_vibration != null) _vibration.Clicked += HandleVibration;
        }

        private void HandleClose() => CloseClicked?.Invoke();
        private void HandleSound() => SoundClicked?.Invoke();
        private void HandleMusic() => MusicClicked?.Invoke();
        private void HandleVibration() => VibrationClicked?.Invoke();
        private void HandleRestart() => RestartClicked?.Invoke();

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (!_listening)
            {
                return;
            }

            if (_closeButton != null) _closeButton.onClick.RemoveListener(HandleClose);
            if (_restartButton != null) _restartButton.onClick.RemoveListener(HandleRestart);
            if (_sound != null) _sound.Clicked -= HandleSound;
            if (_music != null) _music.Clicked -= HandleMusic;
            if (_vibration != null) _vibration.Clicked -= HandleVibration;
        }
    }
}

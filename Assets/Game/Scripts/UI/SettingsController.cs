using System;
using ThreadPuzzle.Audio;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Haptics;
using UnityEngine;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Settings logic (Sand Truck layout): the HUD gear opens the Settings popup (game paused while open), the toggles
    /// save sound / music / vibration (AudioPrefs) and Restart asks for the current level again. Lives on an
    /// always-active object; the popup canvas stays inactive until opened.
    /// </summary>
    public sealed class SettingsController : MonoBehaviour
    {
        private const float Paused = 0f;

        [Header("Systems")]
        [Tooltip("Game state: the popup opens only while a level is being played, and closes if the level ends.")]
        [SerializeField] private GameplayController _gameplay;

        [Header("UI")]
        [Tooltip("HUD with the gear button.")]
        [SerializeField] private HudView _hud;

        [Tooltip("Settings popup.")]
        [SerializeField] private SettingsPanel _panel;

        private readonly HapticPlayer _haptic = new();
        private float _timeScaleBeforePause = 1f;
        private bool _isPaused;

        /// <summary>Any settings button was pressed (sound / haptic click hook).</summary>
        public event Action Clicked;

        /// <summary>Restart was pressed (the popup is already closed and the game un-paused).</summary>
        public event Action RestartRequested;

        private void Start()
        {
            if (_gameplay == null || _hud == null || _panel == null)
            {
                Debug.LogWarning("[SettingsController] Missing references - the Settings popup is disabled.");
            }
        }

        private void OnEnable()
        {
            if (_hud != null) _hud.SettingsPressed += Open;
            if (_gameplay != null)
            {
                _gameplay.LevelCompleted += HandleLevelEnded;
                _gameplay.LevelFailed += HandleLevelEnded;
            }

            if (_panel != null)
            {
                _panel.CloseClicked += HandleClose;
                _panel.SoundClicked += ToggleSound;
                _panel.MusicClicked += ToggleMusic;
                _panel.VibrationClicked += ToggleVibration;
                _panel.RestartClicked += Restart;
            }
        }

        private void OnDisable()
        {
            if (_hud != null) _hud.SettingsPressed -= Open;
            if (_gameplay != null)
            {
                _gameplay.LevelCompleted -= HandleLevelEnded;
                _gameplay.LevelFailed -= HandleLevelEnded;
            }

            if (_panel != null)
            {
                _panel.CloseClicked -= HandleClose;
                _panel.SoundClicked -= ToggleSound;
                _panel.MusicClicked -= ToggleMusic;
                _panel.VibrationClicked -= ToggleVibration;
                _panel.RestartClicked -= Restart;
            }

            Resume();
        }

        private void Open()
        {
            if (_panel == null || _panel.IsOpen || _gameplay == null || !_gameplay.IsPlaying)
            {
                return;
            }

            Pause();
            _panel.Show(AudioPrefs.Sound, AudioPrefs.Music, _haptic.Enabled);
            Clicked?.Invoke();
        }

        private void HandleClose()
        {
            Close();
            Clicked?.Invoke();
        }

        private void Close()
        {
            if (_panel != null) _panel.Hide();
            Resume();
        }

        private void ToggleSound()
        {
            bool on = !AudioPrefs.Sound;
            AudioPrefs.Sound = on;
            if (!on) SoundManager.InvokeStopAllSFX();
            Refresh();
            Clicked?.Invoke(); // after the change: turning sound ON plays the click, turning it OFF stays silent
        }

        private void ToggleMusic()
        {
            bool on = !AudioPrefs.Music;
            AudioPrefs.Music = on;
            if (!on) SoundManager.InvokeStopMusic();
            Refresh();
            Clicked?.Invoke();
        }

        private void ToggleVibration()
        {
            _haptic.Enabled = !_haptic.Enabled;
            Refresh();
            Clicked?.Invoke(); // turning it ON gives a tick right away, so the player feels it works
        }

        private void Refresh()
        {
            if (_panel != null) _panel.SetToggles(AudioPrefs.Sound, AudioPrefs.Music, _haptic.Enabled);
        }

        private void Restart()
        {
            Clicked?.Invoke();
            Close(); // un-pause first, then start the level again at normal speed
            RestartRequested?.Invoke();
        }

        /// <summary>The level ended while the popup was open: close it and give time back.</summary>
        private void HandleLevelEnded()
        {
            if (_panel != null && _panel.IsOpen) Close();
        }

        private void Pause()
        {
            if (_isPaused)
            {
                return;
            }

            _isPaused = true;
            _timeScaleBeforePause = Time.timeScale;
            Time.timeScale = Paused;
        }

        private void Resume()
        {
            if (!_isPaused)
            {
                return;
            }

            _isPaused = false;
            Time.timeScale = _timeScaleBeforePause;
        }
    }
}

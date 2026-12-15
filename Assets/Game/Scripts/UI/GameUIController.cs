using DG.Tweening;
using ThreadPuzzle.Core;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Levels;
using UnityEngine;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Always-active UI hub: listens to gameplay / level events and opens the right screen,
    /// and turns screen button presses into level actions. Screens themselves stay inactive until needed.
    /// </summary>
    public sealed class GameUIController : MonoBehaviour
    {
        [Tooltip("Raises win/fail and handles revive.")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Loads next level / retries.")]
        [SerializeField] private LevelManager _levelManager;

        [Tooltip("Screen open delays.")]
        [SerializeField] private GameConfig _config;

        [Tooltip("Always-on HUD.")]
        [SerializeField] private HudView _hud;

        [Tooltip("Win popup (inactive by default).")]
        [SerializeField] private WinScreen _winScreen;

        [Tooltip("Fail popup (inactive by default).")]
        [SerializeField] private FailScreen _failScreen;

        [Tooltip("Settings logic (its Restart button restarts the level).")]
        [SerializeField] private SettingsController _settings;

        [Tooltip("Header text of the Win / Fail popups. {0} = level number.")]
        [SerializeField] private string _headerFormat = "Level {0}";

        private Tween _screenDelay;
        private TweenCallback _showWin;
        private TweenCallback _showFail;

        private void Awake()
        {
            _showWin = ShowWin;
            _showFail = ShowFail;
            _winScreen.Hide();
            _failScreen.Hide();
        }

        private void OnEnable()
        {
            _gameplay.LevelCompleted += HandleCompleted;
            _gameplay.LevelFailed += HandleFailed;
            _levelManager.LevelLoaded += HandleLevelLoaded;
            if (_settings != null) _settings.RestartRequested += HandleRetry;
            _winScreen.NextPressed += HandleNext;
            _failScreen.RetryPressed += HandleRetry;
            _failScreen.RevivePressed += HandleRevive;
        }

        private void OnDisable()
        {
            _gameplay.LevelCompleted -= HandleCompleted;
            _gameplay.LevelFailed -= HandleFailed;
            _levelManager.LevelLoaded -= HandleLevelLoaded;
            if (_settings != null) _settings.RestartRequested -= HandleRetry;
            _winScreen.NextPressed -= HandleNext;
            _failScreen.RetryPressed -= HandleRetry;
            _failScreen.RevivePressed -= HandleRevive;
        }

        private void OnDestroy() => _screenDelay?.Kill();

        private void HandleLevelLoaded(int level)
        {
            _screenDelay?.Kill();
            _winScreen.Hide();
            _failScreen.Hide();
            _hud.SetLevel(level);
            _hud.SetSettingsVisible(true);
            string header = string.Format(_headerFormat, level);
            _winScreen.SetHeader(header);
            _failScreen.SetHeader(header);
        }

        private void HandleCompleted()
        {
            _hud.SetSettingsVisible(false);
            OpenAfter(_config.WinScreenDelay, _showWin);
        }

        private void HandleFailed() => OpenAfter(_config.FailScreenDelay, _showFail);

        private void OpenAfter(float delay, TweenCallback open)
        {
            _screenDelay?.Kill();
            _screenDelay = DOVirtual.DelayedCall(delay, open);
        }

        private void ShowWin() => _winScreen.Show();

        private void ShowFail() => _failScreen.Show(_gameplay.CanRevive);

        private void HandleNext() => _levelManager.LoadNext();

        private void HandleRetry() => _levelManager.Retry();

        private void HandleRevive()
        {
            if (_gameplay.Revive())
            {
                _failScreen.Hide();
            }
        }
    }
}

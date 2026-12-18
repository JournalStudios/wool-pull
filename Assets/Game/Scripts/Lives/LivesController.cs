using System;
using ThreadPuzzle.Boosters;
using ThreadPuzzle.Economy;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Levels;
using ThreadPuzzle.UI;
using UnityEngine;

namespace ThreadPuzzle.Lives
{
    /// <summary>
    /// Lives rules, the same as Sand Truck (developer, 2026-12-18: "same wahi logic"):
    /// - The level "starts" at the player's first action (a spool sent or a power-up used). Before that, quitting or a
    ///   Settings restart is free; after it, quitting costs a life (charged on the next launch) and a Settings restart
    ///   asks first (Life Lost panel, RESTART breaks the heart).
    /// - A failed level costs a life when the player turns down the '+1 SLOT' revive (RETRY on the Fail screen):
    ///   Life Lost panel (the heart breaks), then RESTART.
    /// - With no lives left the level is locked: spool and power-up taps open Out of Lives (timer, FULL LIVES for
    ///   coins); closing it keeps the lock. A life coming back unlocks at once.
    /// </summary>
    public sealed class LivesController : MonoBehaviour
    {
        private const float Paused = 0f;

        [Header("Data")]
        [Tooltip("Refill price (Data/LivesConfig).")]
        [SerializeField] private LivesConfig _config;

        [Header("Systems (scene links)")]
        [Tooltip("Lives model (count, timer, level-started mark).")]
        [SerializeField] private LivesService _lives;

        [Tooltip("Game state, first-spool event, tap redirect.")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Level loads (a fresh level clears the 'started' mark and may lock) and the retry.")]
        [SerializeField] private LevelManager _levelManager;

        [Tooltip("Power-up bar: a power-up use = the level started; dimmed while locked.")]
        [SerializeField] private BoosterController _boosters;

        [Tooltip("Coins for FULL LIVES.")]
        [SerializeField] private CoinWallet _wallet;

        [Tooltip("Coin bar: punches when FULL LIVES cannot be afforded.")]
        [SerializeField] private CoinCounterView _coinCounter;

        [Header("UI")]
        [Tooltip("Life Lost popup (level failed / confirm restart).")]
        [SerializeField] private LifeLostPanel _lifeLost;

        [Tooltip("Out of Lives popup.")]
        [SerializeField] private OutOfLivesPanel _outOfLives;

        private Action<Spool> _onLockedTap;
        private Action _onRestartBroken;
        private float _timeScaleBefore = 1f;
        private bool _paused;
        private bool _locked;
        private bool _confirming;
        private bool _refreshPending;

        /// <summary>Any lives popup button was pressed (sound / haptic click hook).</summary>
        public event Action Clicked;

        /// <summary>No lives: the level on screen is locked (taps open Out of Lives) until a life comes back.</summary>
        public bool IsLocked => _locked;

        private int Price => _config != null ? _config.FullRefillPrice : 0;

        private void Awake()
        {
            _onLockedTap = HandleLockedTap;
            _onRestartBroken = FinishConfirmedRestart;
        }

        private void OnEnable()
        {
            if (_lives != null) _lives.Changed += HandleLivesChanged;
            if (_levelManager != null) _levelManager.LevelLoaded += HandleLevelLoaded;
            if (_gameplay != null)
            {
                _gameplay.SpoolPicked += MarkStarted;
                _gameplay.BoosterUsed += MarkStarted;
                _gameplay.LevelCompleted += HandleWon;
            }

            if (_boosters != null) _boosters.LockedPressed += OpenOutOfLives;
            if (_lifeLost != null)
            {
                _lifeLost.RestartClicked += HandleLifeLostRestart;
                _lifeLost.CloseClicked += HandleLifeLostClose;
            }

            if (_outOfLives != null)
            {
                _outOfLives.FullClicked += HandleFull;
                _outOfLives.CloseClicked += HandleOutOfLivesClose;
            }
        }

        private void OnDisable()
        {
            if (_lives != null) _lives.Changed -= HandleLivesChanged;
            if (_levelManager != null) _levelManager.LevelLoaded -= HandleLevelLoaded;
            if (_gameplay != null)
            {
                _gameplay.SpoolPicked -= MarkStarted;
                _gameplay.BoosterUsed -= MarkStarted;
                _gameplay.LevelCompleted -= HandleWon;
            }

            if (_boosters != null) _boosters.LockedPressed -= OpenOutOfLives;
            if (_lifeLost != null)
            {
                _lifeLost.RestartClicked -= HandleLifeLostRestart;
                _lifeLost.CloseClicked -= HandleLifeLostClose;
            }

            if (_outOfLives != null)
            {
                _outOfLives.FullClicked -= HandleFull;
                _outOfLives.CloseClicked -= HandleOutOfLivesClose;
            }

            Resume();
        }

        private void Start()
        {
            if (_lives == null || _gameplay == null || _levelManager == null || _lifeLost == null || _outOfLives == null)
            {
                Debug.LogWarning("[LivesController] Missing references - lives are not enforced.");
                return;
            }

            _refreshPending = true; // the first level may already be on screen (checked next frame, after it started)
        }

        private void Update()
        {
            if (_refreshPending && _gameplay != null && _gameplay.IsPlaying)
            {
                _refreshPending = false; // after a load: the level has started playing, so the lock can be decided
                RefreshLock(true);
            }

            if (_outOfLives != null && _outOfLives.IsShown && _lives != null)
            {
                _outOfLives.SetTimer(_lives.SecondsToNextLife);
            }
        }

        // ---------------- level start / end ----------------

        private void MarkStarted()
        {
            if (_lives != null && _gameplay != null && _gameplay.IsPlaying)
            {
                _lives.MarkLevelStarted();
            }
        }

        private void MarkStarted(Spool spool) => MarkStarted();

        private void MarkStarted(BoosterType type) => MarkStarted();

        private void HandleLevelLoaded(int level)
        {
            if (_lifeLost != null && _lifeLost.IsShown) _lifeLost.Close();
            if (_lives != null) _lives.ClearLevelStarted();
            _confirming = false;
            Resume();
            _refreshPending = true;
        }

        private void HandleWon()
        {
            if (_lives != null) _lives.ClearLevelStarted();
        }

        /// <summary>The player turned down the revive (RETRY on the Fail screen): the life goes, the heart breaks, then RESTART.</summary>
        public void DeclineRevive()
        {
            if (_lives == null || _lifeLost == null)
            {
                _levelManager.Retry();
                return;
            }

            _lives.ClearLevelStarted(); // first: a kill on the Life Lost panel must not charge a second life
            _lives.LoseLife();
            _confirming = false;
            _lifeLost.ShowFailed(_lives.Lives);
        }

        // ---------------- restart (Settings) ----------------

        /// <summary>Settings > Restart. Free before the first action; afterwards the Life Lost panel asks first.</summary>
        public void RequestRestart()
        {
            if (_lives == null || _lifeLost == null || !_lives.LevelStarted || _locked)
            {
                _levelManager.Retry();
                return;
            }

            _confirming = true;
            Pause();
            _lifeLost.ShowConfirm();
        }

        private void HandleLifeLostRestart()
        {
            Clicked?.Invoke();
            if (_confirming)
            {
                _lives.ClearLevelStarted();
                _lives.LoseLife();
                _lifeLost.PlayBreak(_lives.Lives, _onRestartBroken);
                return;
            }

            // Level failed: start it again (an empty lives count locks it on load).
            _lifeLost.Close();
            _levelManager.Retry();
        }

        private void FinishConfirmedRestart()
        {
            _confirming = false;
            _lifeLost.Close();
            Resume();
            _levelManager.Retry();
        }

        private void HandleLifeLostClose()
        {
            Clicked?.Invoke();
            _confirming = false;
            _lifeLost.Close();
            Resume();
        }

        // ---------------- no lives: lock + Out of Lives ----------------

        private void HandleLivesChanged(int lives) => RefreshLock(false);

        /// <summary>Locked = no lives, a level on screen and not started yet. Unlocking also closes Out of Lives.</summary>
        private void RefreshLock(bool openPanel)
        {
            bool shouldLock = _lives != null && _gameplay != null && !_lives.HasLife && _gameplay.IsPlaying && !_lives.LevelStarted;
            if (shouldLock)
            {
                _gameplay.TapRedirect = _onLockedTap;
                if (_boosters != null) _boosters.SetLocked(true);
                _locked = true;
                if (openPanel) OpenOutOfLives();
                return;
            }

            if (_locked)
            {
                _locked = false;
                _gameplay.TapRedirect = null;
                if (_boosters != null) _boosters.SetLocked(false);
            }

            if (_outOfLives != null && _outOfLives.IsShown) _outOfLives.Close();
        }

        private void HandleLockedTap(Spool spool) => OpenOutOfLives();

        private void OpenOutOfLives()
        {
            if (_outOfLives == null || _outOfLives.IsShown || _lives == null)
            {
                return;
            }

            _outOfLives.Show(_lives.Lives, Price);
            _outOfLives.SetButtonsInteractable(true);
            _outOfLives.SetTimer(_lives.SecondsToNextLife);
        }

        private void HandleOutOfLivesClose()
        {
            Clicked?.Invoke();
            _outOfLives.Close();
        }

        private void HandleFull()
        {
            Clicked?.Invoke();
            if (_wallet != null && _wallet.TrySpend(Price))
            {
                _lives.Refill(); // unlocks + closes the panel
                if (_outOfLives.IsShown) _outOfLives.Close();
                return;
            }

            _outOfLives.PlayCannotAfford();
            if (_coinCounter != null) _coinCounter.Punch();
        }

        private void Pause()
        {
            if (_paused)
            {
                return;
            }

            _paused = true;
            _timeScaleBefore = Time.timeScale;
            Time.timeScale = Paused;
        }

        private void Resume()
        {
            if (!_paused)
            {
                return;
            }

            _paused = false;
            Time.timeScale = _timeScaleBefore;
        }
    }
}

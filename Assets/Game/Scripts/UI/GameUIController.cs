using DG.Tweening;
using ThreadPuzzle.Core;
using ThreadPuzzle.Economy;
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

        [Tooltip("The player's coins (a win pays into it, the HUD shows it). Empty = no coins.")]
        [SerializeField] private CoinWallet _wallet;

        [Tooltip("What a win pays.")]
        [SerializeField] private EconomyConfig _economy;

        [Tooltip("Hard / Super Hard intro screen (Canvas_DifficultyIntro, Sand Truck's): plays at the start of such a level. Empty = no intro.")]
        [SerializeField] private DifficultyIntroView _difficultyIntro;

        [Tooltip("Art of that intro per difficulty.")]
        [SerializeField] private DifficultyLookConfig _difficultyLooks;

        [Tooltip("Shared coin bar's counter (Canvas_Currency): it keeps the old number until the won coins have flown in.")]
        [SerializeField] private CoinCounterView _coinCounter;

        [Tooltip("Flies the won coins from the win screen into the coin bar when CONTINUE is pressed. Empty = no flight.")]
        [SerializeField] private CoinFlyEffect _coinFly;

        [Tooltip("Lives rules: RETRY on the Fail screen (revive turned down) costs a life, a Settings restart after the first move asks first. Empty = no lives.")]
        [SerializeField] private Lives.LivesController _lives;

        [Tooltip("Header text of the Win / Fail popups. {0} = level number.")]
        [SerializeField] private string _headerFormat = "Level {0}";

        private Tween _screenDelay;
        private TweenCallback _showWin;
        private TweenCallback _showFail;
        private System.Action _afterCoins;
        private int _rewardFrom;
        private int _rewardTo;
        private bool _rewardPending;

        private void Awake()
        {
            _showWin = ShowWin;
            _showFail = ShowFail;
            _afterCoins = LoadNext;
            _winScreen.Hide();
            _failScreen.Hide();
        }

        private void OnEnable()
        {
            _gameplay.LevelCompleted += HandleCompleted;

            _gameplay.LevelFailed += HandleFailed;
            _levelManager.LevelLoaded += HandleLevelLoaded;
            if (_settings != null) _settings.RestartRequested += HandleRestartRequest;
            _winScreen.NextPressed += HandleNext;
            _failScreen.RetryPressed += HandleFailRetry;
            _failScreen.RevivePressed += HandleRevive;
        }

        private void OnDisable()
        {
            _gameplay.LevelCompleted -= HandleCompleted;

            _gameplay.LevelFailed -= HandleFailed;
            _levelManager.LevelLoaded -= HandleLevelLoaded;
            if (_settings != null) _settings.RestartRequested -= HandleRestartRequest;
            _winScreen.NextPressed -= HandleNext;
            _failScreen.RetryPressed -= HandleFailRetry;
            _failScreen.RevivePressed -= HandleRevive;
        }

        private void OnDestroy() => _screenDelay?.Kill();

        private void HandleLevelLoaded(int level)
        {
            _screenDelay?.Kill();
            ReleaseReward();
            _winScreen.Hide();
            _failScreen.Hide();
            _hud.SetLevel(level);
            _hud.SetDifficulty((int)_levelManager.CurrentDifficulty);
            PlayDifficultyIntro();
            _hud.SetSettingsVisible(true);
            string header = string.Format(_headerFormat, level);
            _winScreen.SetHeader(header);
            _failScreen.SetHeader(header);
        }

        /// <summary>Hard / Super Hard level: Sand Truck's intro (dim, flame ribbon slams in, edges blink, ~2 s). Normal: none.</summary>
        private void PlayDifficultyIntro()
        {
            if (_difficultyIntro == null)
            {
                return;
            }

            if (_difficultyLooks != null && _difficultyLooks.TryGet(_levelManager.CurrentDifficulty, out DifficultyLookConfig.Look look))
            {
                _difficultyIntro.Show(look);
            }
            else
            {
                _difficultyIntro.Hide();
            }
        }

        private void HandleCompleted()
        {
            _hud.SetSettingsVisible(false);
            _hud.Celebrate();
            if (_wallet != null && _economy != null)
            {
                // Paid now (model), shown later: the bar keeps the old number until the coins fly in on CONTINUE.
                int reward = _economy.WinReward((int)_levelManager.CurrentDifficulty);
                _rewardFrom = _wallet.Coins;
                if (_coinCounter != null && reward > 0)
                {
                    _coinCounter.LockDisplay(_rewardFrom);
                }

                _wallet.Add(reward);
                _rewardTo = _wallet.Coins;
                _rewardPending = reward > 0;
                _winScreen.SetReward(reward);
            }

            OpenAfter(_config.WinScreenDelay, _showWin);
        }

        private void HandleFailed() => OpenAfter(_config.FailScreenDelay, _showFail);

        private void OpenAfter(float delay, TweenCallback open)
        {
            _screenDelay?.Kill();
            _screenDelay = DOVirtual.DelayedCall(delay, open);
        }

        private void ShowWin() => _winScreen.Show();

        private void ShowFail()
        {
            bool canRevive = _gameplay.CanRevive;
            if (!canRevive)
            {
                Debug.LogWarning("[GameUIController] Fail without a revive offer (no racked spool can make room, or revives are off).");
            }

            int sendBack = _gameplay.NextReviveMode == ReviveMode.MakeRoom ? _gameplay.SendBackCountNow : 0;
            _failScreen.Show(canRevive, RevivePrice, sendBack, _gameplay.RevivesUsed > 0, _gameplay.LastFailReason);
        }

        /// <summary>A revive was paid: its index in this level (1 = first), the coins paid and what it gave. Analytics hook.</summary>
        public event System.Action<int, int, ReviveMode> ReviveBought;

        /// <summary>The revive costs coins (approved economy): 150, then 100 more for each further one in the level, no cap.</summary>
        private int RevivePrice => _economy != null ? _economy.RevivePrice(_gameplay.RevivesUsed) : 0;

        /// <summary>CONTINUE: the won coins fly into the coin bar first (like Sand Truck), then the next level loads.</summary>
        private void HandleNext()
        {
            if (!_rewardPending || _coinFly == null)
            {
                ReleaseReward();
                LoadNext();
                return;
            }

            _rewardPending = false;
            _winScreen.BeginCoinFly();
            _coinFly.PlayGain(_winScreen.RewardSource, _rewardFrom, _rewardTo, _afterCoins);
        }

        private void LoadNext() => _levelManager.LoadNext();

        /// <summary>The coins never flew (no flight, or the level changed another way): the bar shows the real balance.</summary>
        private void ReleaseReward()
        {
            if (!_rewardPending)
            {
                return;
            }

            _rewardPending = false;
            if (_coinCounter != null)
            {
                _coinCounter.UnlockDisplay();
            }
        }

        /// <summary>RETRY on the Fail screen = the revive was turned down: with lives on, that costs a life first.</summary>
        private void HandleFailRetry()
        {
            _failScreen.Hide();
            if (_lives != null)
            {
                _lives.DeclineRevive();
                return;
            }

            _levelManager.Retry();
        }

        /// <summary>Settings > Restart: free before the first move; afterwards (lives on) the Life Lost panel asks first.</summary>
        private void HandleRestartRequest()
        {
            if (_lives != null)
            {
                _lives.RequestRestart();
                return;
            }

            _levelManager.Retry();
        }

        private void HandleRevive()
        {
            if (!_gameplay.CanRevive)
            {
                return;
            }

            int price = RevivePrice;
            if (price > 0 && (_wallet == null || !_wallet.TrySpend(price)))
            {
                _failScreen.PlayCannotAfford();
                if (_coinCounter != null)
                {
                    _coinCounter.Punch();
                }

                return;
            }

            ReviveMode mode = _gameplay.NextReviveMode;
            if (_gameplay.Revive())
            {
                _failScreen.Hide();
                ReviveBought?.Invoke(_gameplay.RevivesUsed, price, mode);
            }
            else if (price > 0 && _wallet != null)
            {
                _wallet.Add(price); // the revive did not happen after all: give the coins back
            }
        }
    }
}

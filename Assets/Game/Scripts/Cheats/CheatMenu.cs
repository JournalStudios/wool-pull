using DG.Tweening;
using ThreadPuzzle.Boosters;
using ThreadPuzzle.Core;
using ThreadPuzzle.Tutorial;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Levels;
using TMPro;
using UnityEngine;

namespace ThreadPuzzle.Cheats
{
    /// <summary>
    /// Developer / QA menu (editor and device, safe to ship). 8 taps on the HUD level label open a password window
    /// (asked only once per device; after the right code the taps open the panel directly). The panel can win / fail,
    /// go next / previous / to a level, restart, reset progress, add a rack slot, switch auto-rotate, switch 60 / 30 FPS and run the QA
    /// auto-play at 1x / 2x / 3x. The game is paused while a panel is open. The canvas starts inactive.
    /// </summary>
    public sealed class CheatMenu : MonoBehaviour
    {
        private const string UnlockedKey = "ThreadPuzzle.CheatUnlocked";
        private const int Unlocked = 1;
        private const int FirstLevel = 1;
        private const float Paused = 0f;
        private const float ErrorShakeTime = 0.3f;
        private const float ErrorShake = 12f;
        private const int ErrorVibrato = 18;

        [Header("Access")]
        [Tooltip("Code that opens the cheat panel (numbers only).")]
        [SerializeField] private string _password = "20252026";

        [Header("Panels")]
        [Tooltip("Password window (dim + card + code field).")]
        [SerializeField] private GameObject _passwordPanel;

        [Tooltip("Code field of the password window.")]
        [SerializeField] private TMP_InputField _passwordInput;

        [Tooltip("Shown under the code field when the code is wrong.")]
        [SerializeField] private TMP_Text _passwordError;

        [Tooltip("The cheat panel with all the actions.")]
        [SerializeField] private GameObject _cheatPanel;

        [Tooltip("Small bar shown while QA auto-play runs (speed + stop).")]
        [SerializeField] private GameObject _qaBar;

        [Tooltip("QA bar text, e.g. 'QA 2x'.")]
        [SerializeField] private TMP_Text _qaBarLabel;

        [Header("Cheat Panel Parts")]
        [Tooltip("Level number field for 'Go to level'.")]
        [SerializeField] private TMP_InputField _levelInput;

        [Tooltip("Label of the auto-rotate toggle (shows ON / OFF).")]
        [SerializeField] private TMP_Text _autoRotateLabel;

        [Tooltip("Label of the FPS toggle (shows 60 / 30). Lets QA try the low-tier 30 FPS on any phone.")]
        [SerializeField] private TMP_Text _fpsLabel;

        [Tooltip("Label of the QA start / stop button.")]
        [SerializeField] private TMP_Text _qaButtonLabel;

        [Tooltip("Status line at the bottom of the panel (what the last action did).")]
        [SerializeField] private TMP_Text _status;

        [Header("Game")]
        [Tooltip("Gameplay controller (win / fail / extra slot / auto-rotate).")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Level manager (level jumps, restart, reset progress).")]
        [SerializeField] private LevelManager _levelManager;

        [Tooltip("The QA auto-play agent.")]
        [SerializeField] private QaAutoPlayer _qa;

        [Tooltip("Power-up buttons controller (the 'Power-ups +3' cheat refills them).")]
        [SerializeField] private BoosterController _boosters;

        [Tooltip("Lives (the 'Lives full' / 'Lives 0' cheats).")]
        [SerializeField] private Lives.LivesService _lives;

        [Tooltip("Coins (the 'Coins +1000' / 'Coins 0' cheats).")]
        [SerializeField] private Economy.CoinWallet _wallet;

        [Tooltip("Coins the 'Coins +1000' cheat adds.")]
        [SerializeField, Min(1)] private int _cheatCoins = 1000;

        [Tooltip("Feature intros (the 'Tutorials reset' cheat shows them all again).")]
        [SerializeField] private TutorialController _tutorials;

        private Tween _errorTween;
        private float _timeScaleBeforePause = 1f;
        private bool _isPaused;

        /// <summary>Password window or cheat panel open (the QA bar alone does not count).</summary>
        public bool IsPanelOpen => (_passwordPanel != null && _passwordPanel.activeSelf) || (_cheatPanel != null && _cheatPanel.activeSelf);

        private static bool IsUnlocked
        {
            get => PlayerPrefs.GetInt(UnlockedKey, 0) == Unlocked;
            set => PlayerPrefs.SetInt(UnlockedKey, value ? Unlocked : 0);
        }

        /// <summary>First time the (inactive-by-default) canvas turns on: rebuild every label once so none shows as blocks.</summary>
        private void Awake()
        {
            TMP_Text[] labels = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].SetAllDirty();
            }
        }

        private void OnDestroy()
        {
            _errorTween?.Kill();
            Resume();
        }

        // ---------- Opening ----------

        /// <summary>Called by the hidden tap trigger: the password window, or straight to the panel once unlocked on this device.</summary>
        public void OpenPassword()
        {
            gameObject.SetActive(true);
            if (_cheatPanel.activeSelf)
            {
                return;
            }

            Pause();
            if (IsUnlocked)
            {
                OpenCheats();
                return;
            }

            _passwordPanel.SetActive(true);
            _passwordError.gameObject.SetActive(false);
            _passwordInput.text = string.Empty;
            _passwordInput.ActivateInputField();
        }

        /// <summary>Editor shortcut (CheatHotkey, F12): straight to the panel, no taps or password. Pressed again = closes it.</summary>
        public void ToggleDirect()
        {
            gameObject.SetActive(true);
            if (_cheatPanel.activeSelf)
            {
                CloseCheats();
                return;
            }

            _passwordPanel.SetActive(false);
            Pause();
            OpenCheats();
        }

        public void SubmitPassword()
        {
            if (_passwordInput.text == _password)
            {
                IsUnlocked = true;
                _passwordPanel.SetActive(false);
                OpenCheats();
                return;
            }

            _passwordError.gameObject.SetActive(true);
            _passwordInput.text = string.Empty;
            _errorTween?.Kill();
            _errorTween = ((RectTransform)_passwordInput.transform).DOShakeAnchorPos(ErrorShakeTime, ErrorShake, ErrorVibrato).SetUpdate(true);
        }

        public void ClosePassword()
        {
            _passwordPanel.SetActive(false);
            Resume();
            HideIfEmpty();
        }

        // ---------- Panel ----------

        private void OpenCheats()
        {
            _cheatPanel.SetActive(true);
            _levelInput.text = _levelManager.CurrentLevel.ToString();
            RefreshLabels();
            Status("Developer menu");
        }

        public void CloseCheats()
        {
            _cheatPanel.SetActive(false);
            Resume();
            HideIfEmpty();
        }

        public void WinLevel()
        {
            CloseCheats();
            _gameplay.ForceWin();
        }

        public void FailLevel()
        {
            CloseCheats();
            _gameplay.ForceFail();
        }

        public void NextLevel()
        {
            CloseCheats();
            _levelManager.LoadNext();
        }

        public void PreviousLevel()
        {
            CloseCheats();
            _levelManager.LoadPrevious();
        }

        public void RestartLevel()
        {
            CloseCheats();
            _levelManager.Retry();
        }

        public void GoToLevel()
        {
            if (!int.TryParse(_levelInput.text, out int level) || level < FirstLevel)
            {
                Status("Enter a level number (1 or more)");
                return;
            }

            CloseCheats();
            _levelManager.LoadLevel(level);
        }

        public void ResetProgress()
        {
            CloseCheats();
            _levelManager.ResetProgress();
        }

        public void AddRackSlot()
        {
            _gameplay.CheatAddRackSlot();
            Status("+1 rack slot");
        }

        /// <summary>QA: +3 of every power-up (saved like real ones).</summary>
        public void AddBoosters()
        {
            const int Amount = 3;
            if (_boosters == null)
            {
                Status("No power-up controller wired");
                return;
            }

            const int Coins = 500;
            _boosters.AddToAll(Amount);
            _boosters.CheatAddCoins(Coins);
            Status("Power-ups +3, coins +500");
        }

        /// <summary>QA: rack to full width, then fail - the Fail screen offers MAKE ROOM.</summary>
        public void FailAtFullRack()
        {
            CloseCheats();
            _gameplay.CheatFailAtFullRack();
        }

        /// <summary>QA: the next revive in this level costs one step more (150 -> 250 -> 350...).</summary>
        public void BumpRevivePrice()
        {
            _gameplay.CheatBumpRevivePrice();
            Status("Revive price +1 step (" + (_gameplay.RevivesUsed + 1) + ". revive next)");
        }

        /// <summary>QA: more coins (saved like real ones).</summary>
        public void AddCoins()
        {
            if (_wallet == null)
            {
                Status("No coin wallet wired");
                return;
            }

            _wallet.Add(_cheatCoins);
            Status("Coins +" + _cheatCoins + " (" + _wallet.Coins + ")");
        }

        /// <summary>QA: no coins at all (to see the 'NOT ENOUGH COINS!' toast).</summary>
        public void ClearCoins()
        {
            if (_wallet == null)
            {
                Status("No coin wallet wired");
                return;
            }

            _wallet.TrySpend(_wallet.Coins);
            Status("Coins 0");
        }

        /// <summary>QA: every life back.</summary>
        public void RefillLives()
        {
            if (_lives == null)
            {
                Status("No lives service wired");
                return;
            }

            _lives.Refill();
            Status("Lives full");
        }

        /// <summary>QA: every life gone (the timer starts; the next level load is locked).</summary>
        public void EmptyLives()
        {
            if (_lives == null)
            {
                Status("No lives service wired");
                return;
            }

            _lives.Drain();
            Status("Lives 0 - restart / next level to see the lock");
        }

        /// <summary>QA: every feature intro (NEW! popup + hand) shows again on its level.</summary>
        public void ResetTutorials()
        {
            if (_tutorials == null)
            {
                Status("No tutorial controller wired");
                return;
            }

            _tutorials.ResetSeen();
            Status("Tutorials reset");
        }

        public void ToggleAutoRotate()
        {
            _gameplay.AutoRotate = !_gameplay.AutoRotate;
            RefreshLabels();
            Status(_gameplay.AutoRotate ? "Auto-rotate ON" : "Auto-rotate OFF");
        }

        /// <summary>Switches 60 <-> 30 FPS for this session (the device tier picks it again on next launch).</summary>
        public void ToggleFps()
        {
            FrameRateLock.SetFps(FrameRateLock.CurrentFps == FrameRateLock.HighFps ? FrameRateLock.LowFps : FrameRateLock.HighFps);
            RefreshLabels();
            Status("FPS " + FrameRateLock.CurrentFps + (FrameRateLock.IsLowTier ? " (device: LOW tier)" : " (device: HIGH tier)"));
        }

        // ---------- QA auto-play ----------

        public void ToggleQa()
        {
            if (_qa.IsRunning)
            {
                _qa.Stop();
                RefreshLabels();
                return;
            }

            CloseCheats();
            _qa.Begin();
        }

        public void SetSpeed1() => SetSpeed(1);

        public void SetSpeed2() => SetSpeed(2);

        public void SetSpeed3() => SetSpeed(3);

        /// <summary>QA bar button: 1x -> 2x -> 3x -> 1x.</summary>
        public void CycleSpeed() => SetSpeed(_qa.Speed >= QaAutoPlayer.Fastest ? QaAutoPlayer.Slowest : _qa.Speed + 1);

        public void StopQa() => _qa.Stop();

        /// <summary>Shown / hidden by the QA agent while it runs.</summary>
        public void ShowQaBar(bool show)
        {
            if (show)
            {
                gameObject.SetActive(true);
            }

            _qaBar.SetActive(show);
            RefreshLabels();
            if (!show)
            {
                HideIfEmpty();
            }
        }

        private void SetSpeed(int speed)
        {
            _qa.SetSpeed(speed);
            RefreshLabels();
            Status("QA speed " + _qa.Speed + "x");
        }

        // ---------- Helpers ----------

        /// <summary>Freezes the game (tweens, gameplay timers) while a panel is open; the QA speed comes back on resume.</summary>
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
            Time.timeScale = _qa != null && _qa.IsRunning ? _qa.Speed : _timeScaleBeforePause;
        }

        private void RefreshLabels()
        {
            _autoRotateLabel.text = _gameplay.AutoRotate ? "Auto-rotate: ON" : "Auto-rotate: OFF";
            if (_fpsLabel != null)
            {
                _fpsLabel.text = "FPS: " + FrameRateLock.CurrentFps;
            }

            _qaButtonLabel.text = _qa.IsRunning ? "QA: STOP" : "QA: START";
            _qaBarLabel.text = "QA " + _qa.Speed + "x";
        }

        private void Status(string message) => _status.text = message;

        private void HideIfEmpty()
        {
            if (!_passwordPanel.activeSelf && !_cheatPanel.activeSelf && !_qaBar.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }
    }
}

using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Levels;
using UnityEngine;

namespace ThreadPuzzle.Cheats
{
    /// <summary>
    /// QA auto-play: taps the front spool whose colour still has cubes, waits while spools pull, and after a win goes to
    /// the next level (after a fail retries) - level after level until stopped. Speed 1x / 2x / 3x = Time.timeScale.
    /// </summary>
    public sealed class QaAutoPlayer : MonoBehaviour
    {
        public const int Slowest = 1;
        public const int Fastest = 3;

        private const float NormalSpeed = 1f;

        [Tooltip("Gameplay controller the bot taps on.")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Level manager used to go on after a win / retry after a fail.")]
        [SerializeField] private LevelManager _levelManager;

        [Tooltip("Cheat menu (shows the QA bar while the bot runs).")]
        [SerializeField] private CheatMenu _menu;

        [Tooltip("Game seconds between two bot taps (scaled by the QA speed).")]
        [SerializeField, Min(0.05f)] private float _tapInterval = 0.6f;

        [Tooltip("Game seconds the bot waits on the Win / Fail result before going on.")]
        [SerializeField, Min(0f)] private float _resultWait = 1.6f;

        [Tooltip("Lives - topped up while the bot plays, so a lock never stops it.")]
        [SerializeField] private Lives.LivesService _lives;

        private float _timer;
        private float _resultTimer;
        private bool _won;
        private bool _failed;

        public bool IsRunning { get; private set; }
        public int Speed { get; private set; } = Slowest;

        private void Awake() => enabled = false;

        private void OnDestroy() => Unsubscribe();

        public void Begin()
        {
            if (IsRunning)
            {
                return;
            }

            IsRunning = true;
            _won = false;
            _failed = false;
            _timer = 0f;
            _gameplay.LevelCompleted += HandleWon;
            _gameplay.LevelFailed += HandleFailed;
            Time.timeScale = Speed;
            enabled = true;
            _menu.ShowQaBar(true);
        }

        public void Stop()
        {
            if (!IsRunning)
            {
                return;
            }

            IsRunning = false;
            Unsubscribe();
            Time.timeScale = NormalSpeed;
            enabled = false;
            _menu.ShowQaBar(false);
        }

        public void SetSpeed(int speed)
        {
            Speed = Mathf.Clamp(speed, Slowest, Fastest);
            if (IsRunning && Time.timeScale > 0f)
            {
                Time.timeScale = Speed;
            }
        }

        private LevelHandler _solved;
        private int _step;

        private void Update()
        {
            if (_menu.IsPanelOpen)
            {
                return;
            }

            if (_lives != null && !_lives.HasLife)
            {
                _lives.Refill(); // QA plays on: no lives would lock the level
            }

            float deltaTime = Time.deltaTime;
            if (_won || _failed)
            {
                _resultTimer -= deltaTime;
                if (_resultTimer <= 0f)
                {
                    bool won = _won;
                    _won = false;
                    _failed = false;
                    if (won)
                    {
                        _levelManager.LoadNext();
                    }
                    else
                    {
                        _levelManager.Retry();
                    }
                }

                return;
            }

            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            _timer = _tapInterval;
            LevelHandler level = _levelManager.Current;
            if (level != null && level.SolutionLength > 0)
            {
                // The level designer's winning order: one tap whenever nothing is moving any more.
                if (level != _solved)
                {
                    _solved = level;
                    _step = 0;
                }

                if (_gameplay.IsSettled && _step < level.SolutionLength)
                {
                    _gameplay.TapColumn(level.GetSolutionStep(_step++));
                }

                return;
            }

            Spool spool = _gameplay.SuggestTap();
            if (spool != null)
            {
                _gameplay.OnSpoolTapped(spool);
            }
        }

        private void HandleWon()
        {
            _won = true;
            _resultTimer = _resultWait;
        }

        private void HandleFailed()
        {
            _failed = true;
            _resultTimer = _resultWait;
        }

        private void Unsubscribe()
        {
            if (_gameplay == null)
            {
                return;
            }

            _gameplay.LevelCompleted -= HandleWon;
            _gameplay.LevelFailed -= HandleFailed;
        }
    }
}

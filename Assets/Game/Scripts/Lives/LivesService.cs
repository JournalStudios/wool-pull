using System;
using System.Globalization;
using UnityEngine;

namespace ThreadPuzzle.Lives
{
    /// <summary>
    /// The lives model: count, regeneration on the real (UTC) clock - also while the game is closed - and the
    /// "level started" mark used to charge a life when a started level is quit. Saved in PlayerPrefs (flushed by Unity
    /// on pause / quit, no synchronous Save). Checks the clock once per second, no allocation per frame.
    /// </summary>
    public sealed class LivesService : MonoBehaviour
    {
        private const string LivesKey = "lives_count";
        private const string NextKey = "lives_next_utc_ticks";
        private const string StartedKey = "lives_level_started";
        private const int On = 1;
        private const int Off = 0;
        private const long NoTimer = 0L;
        private const float CheckInterval = 1f;

        [Header("Data")]
        [Tooltip("Max lives and regeneration time (Data/LivesConfig).")]
        [SerializeField] private LivesConfig _config;

        private int _lives;
        private long _nextTicks; // UTC ticks when the next life arrives; NoTimer while full
        private bool _levelStarted;
        private bool _loaded;
        private float _checkTimer;

        /// <summary>Lives changed (new count).</summary>
        public event Action<int> Changed;

        public int Lives
        {
            get
            {
                EnsureLoaded();
                return _lives;
            }
        }

        public int MaxLives => _config != null ? _config.MaxLives : 1;

        public bool HasLife => Lives > 0;

        /// <summary>Real seconds until the next life (0 while full).</summary>
        public float SecondsToNextLife
        {
            get
            {
                EnsureLoaded();
                if (_nextTicks == NoTimer)
                {
                    return 0f;
                }

                double seconds = (_nextTicks - DateTime.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond;
                return seconds > 0d ? (float)seconds : 0f;
            }
        }

        /// <summary>The player acted on the current level (first spool sent or a power-up used). Quitting or restarting now costs a life.</summary>
        public bool LevelStarted
        {
            get
            {
                EnsureLoaded();
                return _levelStarted;
            }
        }

        private void Awake()
        {
            EnsureLoaded();
            if (_levelStarted)
            {
                // The last session was killed after the level started: that level is lost (silently).
                _levelStarted = false;
                PlayerPrefs.SetInt(StartedKey, Off);
                LoseLife();
            }
        }

        private void Update()
        {
            _checkTimer += Time.unscaledDeltaTime;
            if (_checkTimer < CheckInterval)
            {
                return;
            }

            _checkTimer = 0f;
            Regenerate();
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) Regenerate(); // back from the background: count the lives that came back meanwhile
        }

        public void MarkLevelStarted()
        {
            EnsureLoaded();
            if (_levelStarted)
            {
                return;
            }

            _levelStarted = true;
            PlayerPrefs.SetInt(StartedKey, On);
        }

        public void ClearLevelStarted()
        {
            EnsureLoaded();
            if (!_levelStarted)
            {
                return;
            }

            _levelStarted = false;
            PlayerPrefs.SetInt(StartedKey, Off);
        }

        /// <summary>Takes one life (never below 0). Starts the regeneration timer if it was full.</summary>
        public void LoseLife()
        {
            Regenerate();
            if (_lives <= 0)
            {
                return;
            }

            _lives--;
            if (_nextTicks == NoTimer) _nextTicks = DateTime.UtcNow.Ticks + RegenTicks;
            Save();
        }

        public void AddLives(int amount)
        {
            Regenerate();
            if (amount <= 0)
            {
                return;
            }

            _lives = Mathf.Min(MaxLives, _lives + amount);
            if (_lives >= MaxLives) _nextTicks = NoTimer;
            Save();
        }

        public void Refill() => AddLives(MaxLives);

        /// <summary>Cheat / QA: every life gone (the regeneration timer starts).</summary>
        public void Drain()
        {
            Regenerate();
            while (_lives > 0)
            {
                LoseLife();
            }
        }

        private long RegenTicks => (long)((_config != null ? _config.RegenSeconds : 1f) * TimeSpan.TicksPerSecond);

        /// <summary>Adds every life whose timer has run out (real clock). A clock set backwards restarts the timer.</summary>
        private void Regenerate()
        {
            EnsureLoaded();
            if (_lives >= MaxLives)
            {
                if (_nextTicks != NoTimer)
                {
                    _nextTicks = NoTimer;
                    Save();
                }

                return;
            }

            long now = DateTime.UtcNow.Ticks;
            long period = RegenTicks;
            bool changed = false;
            if (_nextTicks == NoTimer || _nextTicks - now > period)
            {
                _nextTicks = now + period; // no timer yet, or the clock went back: start a fresh one
                changed = true;
            }

            while (now >= _nextTicks && _lives < MaxLives)
            {
                _lives++;
                _nextTicks += period;
                changed = true;
            }

            if (_lives >= MaxLives) _nextTicks = NoTimer;
            if (changed) Save();
        }

        private void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }

            _loaded = true;
            if (_config == null) Debug.LogWarning("[LivesService] No LivesConfig - using 1 life.");
            _lives = Mathf.Clamp(PlayerPrefs.GetInt(LivesKey, MaxLives), 0, MaxLives);
            _levelStarted = PlayerPrefs.GetInt(StartedKey, Off) == On;
            string next = PlayerPrefs.GetString(NextKey, string.Empty);
            _nextTicks = long.TryParse(next, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks) ? ticks : NoTimer;
            Regenerate();
        }

        /// <summary>Per event only (a life lost / gained), never per frame.</summary>
        private void Save()
        {
            PlayerPrefs.SetInt(LivesKey, _lives);
            PlayerPrefs.SetString(NextKey, _nextTicks.ToString(CultureInfo.InvariantCulture));
            Changed?.Invoke(_lives);
        }
    }
}

using DG.Tweening;
using ThreadPuzzle.Core;
using ThreadPuzzle.Gameplay;
using UnityEngine;

namespace ThreadPuzzle.Levels
{
    /// <summary>
    /// ONLY loads/unloads level prefabs (Resources/Levels/Level_N) and tracks progress.
    /// Only the current level is in memory. After the last hand-made level the game never ends: the level number keeps
    /// counting and each number plays one of the later levels again, picked by the number itself (so a level number is
    /// always the same level) - a HARD one as every block's 5th, a SUPER HARD one as its 9th, normal ones in between.
    /// </summary>
    public sealed class LevelManager : MonoBehaviour
    {
        private const string SaveKey = "ThreadPuzzle.CurrentLevel";
        private const int FirstLevel = 1;
        private const int Block = 10;
        private const int HardSpot = 4;      // 0-based place in a block of ten: its 5th level
        private const int SuperHardSpot = 8; // its 9th level
        private const int Scramble = 7919;   // prime: spreads the picks so neighbours differ

        [Tooltip("Gameplay core that plays the loaded level.")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Flow delays (placeholder until Win/Fail UI exists).")]
        [SerializeField] private GameConfig _config;

        [Tooltip("Parent the level prefab is spawned under.")]
        [SerializeField] private Transform _levelRoot;

        [Tooltip("Resources path prefix. Level number is appended: Levels/Level_1, Levels/Level_2...")]
        [SerializeField] private string _levelPathPrefix = "Levels/Level_";

        [Tooltip("Automatically go to next level / retry after a win / fail. Keep OFF while the Win/Fail screens drive the flow.")]
        [SerializeField] private bool _autoAdvance;

        private LevelHandler _current;
        private Tween _flowDelay;

        /// <summary>Raised with the level number after a level is spawned and started.</summary>
        public event System.Action<int> LevelLoaded;

        public int CurrentLevel { get; private set; }

        /// <summary>The level on screen (null while none is loaded).</summary>
        public LevelHandler Current => _current;

        /// <summary>How hard the level on screen is (Normal while nothing is loaded).</summary>
        public LevelDifficulty CurrentDifficulty => _current != null ? _current.Difficulty : LevelDifficulty.Normal;

        private void OnEnable()
        {
            _gameplay.LevelCompleted += HandleCompleted;
            _gameplay.LevelFailed += HandleFailed;
        }

        private void OnDisable()
        {
            _gameplay.LevelCompleted -= HandleCompleted;
            _gameplay.LevelFailed -= HandleFailed;
        }

        private void OnDestroy() => _flowDelay?.Kill();

        private void Start() => LoadLevel(PlayerPrefs.GetInt(SaveKey, FirstLevel));

        public void Retry() => LoadLevel(CurrentLevel);

        public void LoadNext() => LoadLevel(CurrentLevel + 1);

        public void LoadPrevious() => LoadLevel(Mathf.Max(FirstLevel, CurrentLevel - 1));

        /// <summary>Cheat: forget saved progress and start again from level 1.</summary>
        public void ResetProgress()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            LoadLevel(FirstLevel);
        }

        public void LoadLevel(int number)
        {
            _flowDelay?.Kill();
            Unload();

            number = Mathf.Max(FirstLevel, number);
            LevelHandler prefab = Resources.Load<LevelHandler>(_levelPathPrefix + PrefabFor(number));
            if (prefab == null && number != FirstLevel)
            {
                number = FirstLevel;
                prefab = Resources.Load<LevelHandler>(_levelPathPrefix + number);
            }

            if (prefab == null)
            {
                Debug.LogWarning($"[LevelManager] No level prefab at Resources/{_levelPathPrefix}{number}.");
                return;
            }

            CurrentLevel = number;
            PlayerPrefs.SetInt(SaveKey, number);
            _current = Instantiate(prefab, _levelRoot);
            _gameplay.BeginLevel(_current);
            LevelLoaded?.Invoke(number);
        }

        /// <summary>Which level prefab a level number plays: itself up to the last level, afterwards one of the later levels again.</summary>
        private int PrefabFor(int number)
        {
            int last = _config.LastLevel;
            if (number <= last)
            {
                return number;
            }

            int spot = (number - last - 1) % Block;
            int turn = (number - last - 1) / Block;
            if (spot == HardSpot && _config.HardLevels.Length > 0)
            {
                return _config.HardLevels[turn % _config.HardLevels.Length];
            }

            if (spot == SuperHardSpot && _config.SuperHardLevels.Length > 0)
            {
                return _config.SuperHardLevels[turn % _config.SuperHardLevels.Length];
            }

            int from = Mathf.Clamp(_config.EndlessFrom, FirstLevel, last);
            int span = last - from + 1;
            int pick = from + (int)((uint)(number * Scramble) % (uint)span);
            for (int tries = 0; tries < span && (IsSpecial(pick) || pick == PrefabFor(number - 1)); tries++)
            {
                pick = from + ((pick - from + 1) % span); // the next one that is a normal level and not the one just played
            }

            return pick;
        }

        private bool IsSpecial(int level) => System.Array.IndexOf(_config.HardLevels, level) >= 0 || System.Array.IndexOf(_config.SuperHardLevels, level) >= 0;

        private void Unload()
        {
            if (_current == null)
            {
                return;
            }

            _gameplay.EndLevel();
            Destroy(_current.gameObject);
            _current = null;
            Resources.UnloadUnusedAssets();
        }

        private void HandleCompleted()
        {
            PlayerPrefs.SetInt(SaveKey, CurrentLevel + 1);
            if (_autoAdvance)
            {
                _flowDelay = DOVirtual.DelayedCall(_config.NextLevelDelay, LoadNext);
            }
        }

        private void HandleFailed()
        {
            if (_autoAdvance)
            {
                _flowDelay = DOVirtual.DelayedCall(_config.RetryDelay, Retry);
            }
        }
    }
}

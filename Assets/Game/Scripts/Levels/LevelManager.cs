using DG.Tweening;
using ThreadPuzzle.Core;
using ThreadPuzzle.Gameplay;
using UnityEngine;

namespace ThreadPuzzle.Levels
{
    /// <summary>
    /// ONLY loads/unloads level prefabs (Resources/Levels/Level_N) and tracks progress.
    /// Only the current level is in memory. After the last level it loops back to level 1.
    /// </summary>
    public sealed class LevelManager : MonoBehaviour
    {
        private const string SaveKey = "ThreadPuzzle.CurrentLevel";
        private const int FirstLevel = 1;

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

            LevelHandler prefab = Resources.Load<LevelHandler>(_levelPathPrefix + number);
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

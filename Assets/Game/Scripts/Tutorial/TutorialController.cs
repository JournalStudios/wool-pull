using DG.Tweening;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Levels;
using UnityEngine;

namespace ThreadPuzzle.Tutorial
{
    /// <summary>
    /// Feature intros: on the level where a feature first appears, shows the "NEW!" popup (game paused), then a hand
    /// points at the feature in play until the player acts (picks a spool, a blocker breaks, a hidden cube shows) or a
    /// few seconds pass. Each intro shows once per device (PlayerPrefs "tut_Feature").
    /// </summary>
    public sealed class TutorialController : MonoBehaviour
    {
        private const string SeenPrefix = "tut_";
        private const int Seen = 1;
        private const float Paused = 0f;

        [Header("Data")]
        [Tooltip("Feature intros (level, text, icon).")]
        [SerializeField] private FeatureTutorialCatalog _catalog;

        [Header("Wiring")]
        [Tooltip("The NEW! popup.")]
        [SerializeField] private TutorialPopup _popup;

        [Tooltip("Pointing hand on the HUD.")]
        [SerializeField] private TutorialHand _hand;

        [Tooltip("Gameplay (finds what to point at, and tells when the player acted).")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Level manager (which level just loaded).")]
        [SerializeField] private LevelManager _levelManager;

        [Tooltip("Camera that renders the level (to place the hand on screen).")]
        [SerializeField] private Camera _worldCamera;

        [Header("Timing")]
        [Tooltip("Seconds after the level loads before the popup shows (let the level settle in).")]
        [SerializeField, Min(0f)] private float _popupDelay = 0.5f;

        [Tooltip("Seconds the hand keeps pointing if the player does nothing.")]
        [SerializeField, Min(0.5f)] private float _handTimeout = 7f;

        private FeatureTutorial _current;
        private Tween _delay;
        private Tween _handTimer;
        private TweenCallback _showPopup;
        private TweenCallback _hideHand;
        private float _timeScaleBefore = 1f;
        private bool _paused;

        private void Awake()
        {
            _showPopup = ShowPopup;
            _hideHand = HideHand;
        }

        private void OnEnable()
        {
            if (_levelManager != null)
            {
                _levelManager.LevelLoaded += HandleLevelLoaded;
            }

            if (_popup != null)
            {
                _popup.Closed += HandlePopupClosed;
            }

            if (_gameplay != null)
            {
                _gameplay.SpoolPicked += HandleSpoolAction;
                _gameplay.BlockerCleared += HandleSpoolAction;
                _gameplay.CubeRevealed += HandleCubeRevealed;
                _gameplay.LevelCompleted += HandleLevelEnded;
                _gameplay.LevelFailed += HandleLevelEnded;
            }
        }

        private void OnDisable()
        {
            if (_levelManager != null)
            {
                _levelManager.LevelLoaded -= HandleLevelLoaded;
            }

            if (_popup != null)
            {
                _popup.Closed -= HandlePopupClosed;
            }

            if (_gameplay != null)
            {
                _gameplay.SpoolPicked -= HandleSpoolAction;
                _gameplay.BlockerCleared -= HandleSpoolAction;
                _gameplay.CubeRevealed -= HandleCubeRevealed;
                _gameplay.LevelCompleted -= HandleLevelEnded;
                _gameplay.LevelFailed -= HandleLevelEnded;
            }
        }

        private void OnDestroy()
        {
            _delay?.Kill();
            _handTimer?.Kill();
        }

        /// <summary>Cheat / QA: every intro shows again.</summary>
        public void ResetSeen()
        {
            for (int i = 0; _catalog != null && i < _catalog.Count; i++)
            {
                PlayerPrefs.DeleteKey(SeenPrefix + _catalog.Get(i).Feature);
            }

            PlayerPrefs.Save();
        }

        private void HandleLevelLoaded(int level)
        {
            StopAll();
            FeatureTutorial tutorial = _catalog != null ? _catalog.ForLevel(level) : null;
            if (tutorial == null || PlayerPrefs.GetInt(SeenPrefix + tutorial.Feature, 0) == Seen)
            {
                return;
            }

            _current = tutorial;
            _delay = DOVirtual.DelayedCall(_popupDelay, _showPopup);
        }

        private void ShowPopup()
        {
            _delay = null;
            if (_current == null || _popup == null || !_gameplay.IsPlaying)
            {
                return;
            }

            _timeScaleBefore = Time.timeScale;
            Time.timeScale = Paused;
            _paused = true;
            _popup.Show(_current);
        }

        private void HandlePopupClosed()
        {
            Resume();
            if (_current == null)
            {
                return;
            }

            PlayerPrefs.SetInt(SeenPrefix + _current.Feature, Seen);
            PlayerPrefs.Save();
            Transform target = FindTarget(_current.Feature);
            if (target != null && _hand != null)
            {
                _hand.Point(target, _worldCamera);
                _handTimer?.Kill();
                _handTimer = DOVirtual.DelayedCall(_handTimeout, _hideHand);
            }
        }

        /// <summary>What the hand points at for each feature (the thing to tap, or the thing to watch).</summary>
        private Transform FindTarget(FeatureId feature)
        {
            Spool spool = feature switch
            {
                FeatureId.Mystery => _gameplay.FindTraySpool(TrayFeature.Mystery),
                FeatureId.Frozen => _gameplay.FindTraySpool(TrayFeature.Frozen),
                FeatureId.Chained => _gameplay.FindChainBreaker(),
                FeatureId.Linked => _gameplay.FindTraySpool(TrayFeature.Linked),
                _ => null
            };

            if (spool != null)
            {
                return spool.transform;
            }

            YarnCube cube = feature switch
            {
                FeatureId.KeyLock => _gameplay.FindKeyCube(),
                FeatureId.Hidden => _gameplay.FindHiddenCube(),
                _ => null
            };

            return cube != null ? cube.transform : null;
        }

        private void HandleSpoolAction(Spool spool) => HideHand();

        private void HandleCubeRevealed(YarnCube cube) => HideHand();

        private void HandleLevelEnded() => StopAll();

        private void HideHand()
        {
            _handTimer?.Kill();
            _handTimer = null;
            if (_hand != null)
            {
                _hand.Hide();
            }
        }

        private void StopAll()
        {
            _delay?.Kill();
            _delay = null;
            if (_popup != null && _popup.IsShown)
            {
                _popup.Hide();
            }

            Resume();
            HideHand();
            _current = null;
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

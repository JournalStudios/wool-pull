using System.Collections.Generic;
using DG.Tweening;
using ThreadPuzzle.Boosters;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Levels;
using UnityEngine;

namespace ThreadPuzzle.Tutorial
{
    /// <summary>
    /// Intro panels: on the level where a feature first appears, or where a power-up unlocks, shows the "NEW!" panel
    /// (game paused). Each shows once per device (PlayerPrefs "tut_Feature" / "tut_Booster_Type"). With Show Hand on, a
    /// hand then points at the feature in play until the player acts or a few seconds pass (off: panels only).
    /// "Show me" steps (Level 1: tap the spool) come after the panels: spotlight + hand + banner (<see cref="CoachView"/>),
    /// done when the player sends a spool to the rack (PlayerPrefs "tut_Coach_Id").
    /// </summary>
    public sealed class TutorialController : MonoBehaviour
    {
        private const string SeenPrefix = "tut_";
        private const string BoosterPrefix = "tut_Booster_";
        private const string CoachPrefix = "tut_Coach_";
        private const int Seen = 1;
        private const float Paused = 0f;

        [Header("Data")]
        [Tooltip("Feature intros (level, text, icon).")]
        [SerializeField] private FeatureTutorialCatalog _catalog;

        [Tooltip("Power-ups: each gets an intro panel on the level where it unlocks (its Intro Text). Empty = no power-up panels.")]
        [SerializeField] private BoosterCatalog _boosters;

        [Tooltip("'Show me' steps (spotlight + hand + banner on the spool to tap). Empty = none.")]
        [SerializeField] private CoachTutorialCatalog _coachSteps;

        [Header("Wiring")]
        [Tooltip("Spotlight + hand + banner (Canvas_Coach). Empty = no 'show me' steps.")]
        [SerializeField] private CoachView _coach;

        [Tooltip("The NEW! popup.")]
        [SerializeField] private TutorialPopup _popup;

        [Tooltip("Power-up bar: after a power-up's NEW! panel its button is lit and the player tries it once, free.")]
        [SerializeField] private BoosterController _boosterBar;

        [Tooltip("Banner text while a new power-up's button is lit.")]
        [SerializeField] private string _boosterCoachText = "Tap to try it!\nThis one is free.";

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

        [Tooltip("ON: after a feature's panel a hand points at it in the level. OFF: only the panel, no hand.")]
        [SerializeField] private bool _showHand;

        [Tooltip("Seconds the hand keeps pointing if the player does nothing.")]
        [SerializeField, Min(0.5f)] private float _handTimeout = 7f;

        private readonly Queue<BoosterDef> _boosterQueue = new();
        private FeatureTutorial _current;
        private BoosterDef _currentBooster;
        private CoachStep _coachStep;
        private bool _coaching;
        private bool _boosterCoaching;
        private BoosterType _coachedBooster;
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

            if (_boosterBar != null)
            {
                _boosterBar.Pressed += HandleBoosterPressed;
            }

            if (_gameplay != null)
            {
                _gameplay.SpoolPicked += HandleSpoolPicked;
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

            if (_boosterBar != null)
            {
                _boosterBar.Pressed -= HandleBoosterPressed;
            }

            if (_gameplay != null)
            {
                _gameplay.SpoolPicked -= HandleSpoolPicked;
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

            for (int i = 0; _boosters != null && i < _boosters.Count; i++)
            {
                PlayerPrefs.DeleteKey(BoosterPrefix + _boosters.Get(i).Type);
            }

            for (int i = 0; _coachSteps != null && i < _coachSteps.Count; i++)
            {
                PlayerPrefs.DeleteKey(CoachPrefix + _coachSteps.Get(i).Id);
            }

            PlayerPrefs.Save();
        }

        private void HandleLevelLoaded(int level)
        {
            StopAll();
            FeatureTutorial tutorial = _catalog != null ? _catalog.ForLevel(level) : null;
            if (tutorial != null && !IsSeen(SeenPrefix + tutorial.Feature))
            {
                _current = tutorial;
            }

            for (int i = 0; _boosters != null && i < _boosters.Count; i++)
            {
                BoosterDef booster = _boosters.Get(i);
                if (booster.UnlockLevel == level && !string.IsNullOrEmpty(booster.IntroText) && !IsSeen(BoosterPrefix + booster.Type))
                {
                    _boosterQueue.Enqueue(booster);
                }
            }

            CoachStep step = _coachSteps != null && _coach != null ? _coachSteps.ForLevel(level) : null;
            _coachStep = step != null && !IsSeen(CoachPrefix + step.Id) ? step : null;

            if (_current == null && _boosterQueue.Count == 0 && _coachStep != null)
            {
                StartCoach(); // nothing to read first: the hand is there the moment the level starts
            }
            else if (_current != null || _boosterQueue.Count > 0)
            {
                _delay = DOVirtual.DelayedCall(_popupDelay, _showPopup);
            }
        }

        private static bool IsSeen(string key) => PlayerPrefs.GetInt(key, 0) == Seen;

        private static void MarkSeen(string key)
        {
            PlayerPrefs.SetInt(key, Seen);
            PlayerPrefs.Save();
        }

        private void ShowPopup()
        {
            _delay = null;
            if (!_gameplay.IsPlaying)
            {
                return;
            }

            if (_popup != null && _current != null)
            {
                Pause();
                _popup.Show(_current);
            }
            else if (_popup != null && _boosterQueue.Count > 0)
            {
                _currentBooster = _boosterQueue.Dequeue();
                Pause();
                _popup.Show(_currentBooster);
            }
            else if (!_boosterCoaching)
            {
                StartCoach();
            }
        }

        /// <summary>After the panels: spotlight + hand on the spool to tap. Nothing to tap = the step waits for the next visit.</summary>
        private void StartCoach()
        {
            Spool spool = _coachStep != null ? _gameplay.FindCoachSpool() : null;
            if (spool == null)
            {
                return;
            }

            _coaching = true;
            _coach.Show(spool.transform, _worldCamera, _coachStep.Text);
        }

        /// <summary>Lights the new power-up's button with the hand on it; the try is a gift. False = no bar / button (nothing shown).</summary>
        private bool CoachBooster(BoosterType type)
        {
            RectTransform button = _boosterBar != null && _coach != null ? _boosterBar.GetButton(type) : null;
            if (button == null || !_gameplay.IsPlaying)
            {
                return false;
            }

            _boosterBar.Gift(type);
            _boosterCoaching = true;
            _coachedBooster = type;
            _coach.ShowOnButton(button, _boosterCoachText);
            return true;
        }

        private void HandleBoosterPressed(BoosterType type)
        {
            if (!_boosterCoaching || type != _coachedBooster)
            {
                return;
            }

            _boosterCoaching = false;
            _coach.Hide(false);
            ShowPopup();
        }

        private void FinishCoach()
        {
            if (!_coaching)
            {
                return;
            }

            _coaching = false;
            MarkSeen(CoachPrefix + _coachStep.Id);
            _coachStep = null;
            _coach.Hide(false);
        }

        private void Pause()
        {
            _timeScaleBefore = Time.timeScale;
            Time.timeScale = Paused;
            _paused = true;
        }

        private void HandlePopupClosed()
        {
            Resume();
            if (_currentBooster != null)
            {
                BoosterDef booster = _currentBooster;
                MarkSeen(BoosterPrefix + booster.Type);
                _currentBooster = null;
                if (CoachBooster(booster.Type))
                {
                    return; // the next panel (if any) waits until the player has tried it
                }
            }
            else if (_current != null)
            {
                MarkSeen(SeenPrefix + _current.Feature);
                PointAt(_current.Feature);
                _current = null;
            }

            // A level can bring a feature and a power-up: their panels come one after the other.
            ShowPopup();
        }

        private void PointAt(FeatureId feature)
        {
            Transform target = _showHand && _hand != null ? FindTarget(feature) : null;
            if (target != null)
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
                FeatureId.Double => _gameplay.FindTraySpool(TrayFeature.Duo),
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

        private void HandleSpoolPicked(Spool spool)
        {
            HideHand();
            FinishCoach();
        }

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
            _coaching = false;
            _boosterCoaching = false;
            _coachStep = null;
            if (_coach != null)
            {
                _coach.Hide(true);
            }

            _current = null;
            _currentBooster = null;
            _boosterQueue.Clear();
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

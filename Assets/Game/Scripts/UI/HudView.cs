using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>Canvas_HUD (always on): level pill + Settings (gear) button. Restart lives in the Settings popup.</summary>
    public sealed class HudView : MonoBehaviour
    {
        [Tooltip("Shows 'Level N' inside the level pill.")]
        [SerializeField] private TMP_Text _levelText;

        [Tooltip("Gear button that opens the Settings popup.")]
        [SerializeField] private Button _settingsButton;

        [Tooltip("Level label format. {0} = level number.")]
        [SerializeField] private string _levelFormat = "Level {0}";

        [Header("Hard levels")]
        [Tooltip("The level pill's picture (it changes colour on hard levels).")]
        [SerializeField] private Image _pill;

        [Tooltip("Pill pictures: normal, hard, super hard.")]
        [SerializeField] private Sprite[] _pillSprites = Array.Empty<Sprite>();

        [Tooltip("Small word under the pill on hard levels ('HARD' / 'SUPER HARD'); hidden on normal ones.")]
        [SerializeField] private TMP_Text _difficultyTag;

        [Tooltip("The words for: normal (unused), hard, super hard.")]
        [SerializeField] private string[] _difficultyWords = { "", "HARD", "SUPER HARD" };

        [Tooltip("Colour of that word for: normal (unused), hard, super hard.")]
        [SerializeField] private Color[] _difficultyColors = { Color.white, new(1f, 0.55f, 0.36f), new(0.76f, 0.56f, 1f) };

        [Tooltip("The gear button's picture (it takes the level's colour too).")]
        [SerializeField] private Image _settingsImage;

        [Tooltip("Gear button pictures: normal, hard, super hard.")]
        [SerializeField] private Sprite[] _settingsSprites = Array.Empty<Sprite>();

        [Tooltip("Power-up bar: its button boxes take the level's colour too.")]
        [SerializeField] private Boosters.BoosterController _boosters;

        [Tooltip("Full-screen warning (coloured edges + skull emblem in the middle) when a hard level starts.")]
        [SerializeField] private DifficultyBanner _banner;

        [Tooltip("Emblem pictures: normal (unused), hard, super hard.")]
        [SerializeField] private Sprite[] _bannerSprites = Array.Empty<Sprite>();

        [Header("Win burst")]
        [Tooltip("Party pieces on the HUD: two confetti cannons fire the instant a level is won (the win screen opens a moment later).")]
        [SerializeField] private UiConfetti _party;

        [Tooltip("Paper shot by each cannon.")]
        [SerializeField] private ConfettiStyle _cannon = new();

        [Tooltip("Yarn colours of the confetti.")]
        [SerializeField] private Color[] _partyColors = { Color.magenta, Color.cyan, Color.yellow };

        [Tooltip("Left cannon's mouth, canvas pixels from the screen centre. The right one is mirrored.")]
        [SerializeField] private Vector2 _cannonOrigin = new(-470f, -760f);

        [Tooltip("Angle the left cannon shoots at, degrees above the ground (90 = straight up). The right one is mirrored.")]
        [SerializeField, Range(30f, 90f)] private float _cannonAngle = 72f;

        private const float HalfTurn = 180f;

        private int _shownLevel = -1;
        private int _shownDifficulty = -1;

        public event Action SettingsPressed;

        private void Awake()
        {
            if (_settingsButton != null)
            {
                _settingsButton.onClick.AddListener(HandleSettings);
            }
        }

        private void OnDestroy()
        {
            if (_settingsButton != null)
            {
                _settingsButton.onClick.RemoveListener(HandleSettings);
            }
        }

        /// <summary>Updates the label only when the number changes.</summary>
        public void SetLevel(int level)
        {
            if (level == _shownLevel)
            {
                return;
            }

            _shownLevel = level;
            _levelText.text = string.Format(_levelFormat, level);
        }

        /// <summary>Level start: pill, gear and power-up boxes take the difficulty's colour, hard levels get their word and the warning in the middle of the screen.</summary>
        public void SetDifficulty(int difficulty, bool announce)
        {
            if (difficulty != _shownDifficulty)
            {
                _shownDifficulty = difficulty;
                if (_pill != null && difficulty < _pillSprites.Length && _pillSprites[difficulty] != null)
                {
                    _pill.sprite = _pillSprites[difficulty];
                }

                if (_settingsImage != null && difficulty < _settingsSprites.Length && _settingsSprites[difficulty] != null)
                {
                    _settingsImage.sprite = _settingsSprites[difficulty];
                }

                if (_boosters != null)
                {
                    _boosters.SetDifficulty(difficulty);
                }

                if (_difficultyTag != null)
                {
                    bool hard = difficulty > 0 && difficulty < _difficultyWords.Length;
                    _difficultyTag.gameObject.SetActive(hard);
                    if (hard)
                    {
                        _difficultyTag.text = _difficultyWords[difficulty];
                        _difficultyTag.color = _difficultyColors[Mathf.Min(difficulty, _difficultyColors.Length - 1)];
                    }
                }
            }

            if (_banner == null)
            {
                return;
            }

            if (announce && difficulty > 0 && difficulty < _bannerSprites.Length && _bannerSprites[difficulty] != null)
            {
                _banner.Play(_bannerSprites[difficulty], _difficultyColors[Mathf.Min(difficulty, _difficultyColors.Length - 1)]);
            }
            else
            {
                _banner.Hide();
            }
        }

        /// <summary>The level is won: both confetti cannons fire right now.</summary>
        public void Celebrate()
        {
            if (_party == null)
            {
                return;
            }

            _party.Emit(_cannon, _cannonOrigin, _cannonAngle, _partyColors, 0, _partyColors.Length);
            _party.Emit(_cannon, new Vector2(-_cannonOrigin.x, _cannonOrigin.y), HalfTurn - _cannonAngle, _partyColors, 0, _partyColors.Length);
        }

        /// <summary>The gear hides once the level is won, so the finish can't be paused or restarted.</summary>
        public void SetSettingsVisible(bool value)
        {
            if (_settingsButton != null && _settingsButton.gameObject.activeSelf != value)
            {
                _settingsButton.gameObject.SetActive(value);
            }
        }

        private void HandleSettings() => SettingsPressed?.Invoke();
    }
}

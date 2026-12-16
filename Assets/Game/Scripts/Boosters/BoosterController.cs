using DG.Tweening;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Levels;
using UnityEngine;

namespace ThreadPuzzle.Boosters
{
    /// <summary>
    /// Runs the power-up buttons: binds one button per catalog entry, shows lock / count, spends one on use and asks
    /// the gameplay to do it. Only ONE power-up at a time: while it runs every button is dimmed and not clickable,
    /// and they come back only when it has fully finished.
    /// </summary>
    public sealed class BoosterController : MonoBehaviour
    {
        [Header("Data")]
        [Tooltip("All power-ups (icon, unlock level, free count). Button i shows entry i.")]
        [SerializeField] private BoosterCatalog _catalog;

        [Header("Buttons")]
        [Tooltip("Power-up buttons, top first. Extra buttons (more than catalog entries) are hidden.")]
        [SerializeField] private BoosterButtonView[] _buttons;

        [Tooltip("Bubble that says when a locked power-up unlocks. Empty = no message.")]
        [SerializeField] private BoosterToast _toast;

        [Header("Pick")]
        [Tooltip("'Tap any spool' view of the Pick power-up.")]
        [SerializeField] private PickOverlay _pickOverlay;

        [Tooltip("The bottom bar: hidden while the player picks, so the spools behind it can be tapped.")]
        [SerializeField] private GameObject _bar;

        [Tooltip("Camera that renders the level (places the pick view right above the tray).")]
        [SerializeField] private Camera _worldCamera;

        [Header("Wiring")]
        [Tooltip("Gameplay that performs the power-ups.")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Level manager (current level decides what is unlocked).")]
        [SerializeField] private LevelManager _levelManager;

        private const float Paused = 0f;

        private readonly BoosterInventory _inventory = new();
        private Tween _busyTween;
        private TweenCallback _endBusy;
        private bool _busy;
        private BoosterDef _pickDef;
        private float _timeScaleBefore = 1f;
        private int _level;

        private void Awake()
        {
            _endBusy = EndBusy;
            if (_catalog == null || _buttons == null)
            {
                Debug.LogWarning("[BoosterController] Catalog or buttons missing - power-ups disabled.");
                return;
            }

            for (int i = 0; i < _buttons.Length; i++)
            {
                bool used = i < _catalog.Count;
                _buttons[i].gameObject.SetActive(used);
                if (used)
                {
                    _buttons[i].Bind(_catalog.Get(i));
                }
            }
        }

        private void OnEnable()
        {
            if (_buttons != null)
            {
                for (int i = 0; i < _buttons.Length; i++)
                {
                    _buttons[i].Clicked += HandleClick;
                }
            }

            if (_levelManager != null)
            {
                _levelManager.LevelLoaded += HandleLevelLoaded;
                _level = _levelManager.CurrentLevel;
            }

            if (_gameplay != null)
            {
                _gameplay.SpoolPickedByBooster += HandlePicked;
                _gameplay.PickRefused += HandlePickRefused;
                _gameplay.PickAborted += ClosePick;
            }

            if (_pickOverlay != null)
            {
                _pickOverlay.CloseClicked += CancelPick;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (_buttons != null)
            {
                for (int i = 0; i < _buttons.Length; i++)
                {
                    _buttons[i].Clicked -= HandleClick;
                }
            }

            if (_levelManager != null)
            {
                _levelManager.LevelLoaded -= HandleLevelLoaded;
            }

            if (_gameplay != null)
            {
                _gameplay.SpoolPickedByBooster -= HandlePicked;
                _gameplay.PickRefused -= HandlePickRefused;
                _gameplay.PickAborted -= ClosePick;
            }

            if (_pickOverlay != null)
            {
                _pickOverlay.CloseClicked -= CancelPick;
            }

            CancelPick();
        }

        private void OnDestroy() => _busyTween?.Kill();

        /// <summary>Cheat / QA: gives every power-up this many more.</summary>
        public void AddToAll(int amount)
        {
            if (_catalog == null)
            {
                return;
            }

            for (int i = 0; i < _catalog.Count; i++)
            {
                _inventory.Add(_catalog.Get(i), amount);
            }

            Refresh();
        }

        private void HandleLevelLoaded(int level)
        {
            _level = level;
            if (_toast != null)
            {
                _toast.HideNow();
            }

            EndBusy();
        }

        private void HandleClick(BoosterButtonView view)
        {
            BoosterDef def = view.Def;
            if (_busy || def == null || _gameplay == null)
            {
                return;
            }

            if (_level < def.UnlockLevel)
            {
                view.PlayRefused();
                if (_toast != null)
                {
                    _toast.ShowUnlock(def, (RectTransform)view.transform);
                }

                return;
            }

            if (_inventory.GetCount(def) <= 0)
            {
                view.PlayRefused();
                return;
            }

            if (def.Type == BoosterType.Pick)
            {
                StartPick(view, def);
                return;
            }

            float busySeconds = _gameplay.TryUseBooster(def.Type);
            if (busySeconds < 0f)
            {
                view.PlayRefused();
                return;
            }

            Spend(def, busySeconds);
        }

        private void Spend(BoosterDef def, float busySeconds)
        {
            _inventory.Consume(def);
            _busy = true;
            Refresh();
            _busyTween?.Kill();
            _busyTween = DOVirtual.DelayedCall(busySeconds, _endBusy);
        }

        /// <summary>Pick: the game pauses and the player taps any spool. It is spent only when a spool really flies.</summary>
        private void StartPick(BoosterButtonView view, BoosterDef def)
        {
            if (_pickOverlay == null || _worldCamera == null || !_gameplay.BeginPick())
            {
                view.PlayRefused();
                if (_toast != null && _gameplay.IsPlaying && _gameplay.IsRackFull)
                {
                    _toast.ShowRackFull(def, (RectTransform)view.transform);
                }

                return;
            }

            _pickDef = def;
            _timeScaleBefore = Time.timeScale;
            Time.timeScale = Paused;
            if (_bar != null)
            {
                _bar.SetActive(false);
            }

            _pickOverlay.Show(def, _worldCamera, _gameplay.TrayTop);
        }

        private void CancelPick()
        {
            if (_pickDef == null)
            {
                return;
            }

            _gameplay.CancelPick();
            ClosePick();
        }

        private void HandlePicked(Spool spool)
        {
            BoosterDef def = _pickDef;
            ClosePick();
            if (def != null)
            {
                Spend(def, _gameplay.PickBusySeconds);
            }
        }

        private void HandlePickRefused(PickRefusal reason)
        {
            if (_pickOverlay != null)
            {
                _pickOverlay.ShowRefused(reason);
            }
        }

        /// <summary>Puts the game and the bar back as they were.</summary>
        private void ClosePick()
        {
            if (_pickDef == null)
            {
                return;
            }

            _pickDef = null;
            Time.timeScale = _timeScaleBefore;
            _pickOverlay.Hide();
            if (_bar != null)
            {
                _bar.SetActive(true);
            }
        }

        private void EndBusy()
        {
            _busyTween?.Kill();
            _busyTween = null;
            _busy = false;
            Refresh();
        }

        private void Refresh()
        {
            if (_catalog == null || _buttons == null)
            {
                return;
            }

            for (int i = 0; i < _buttons.Length && i < _catalog.Count; i++)
            {
                BoosterDef def = _catalog.Get(i);
                _buttons[i].Refresh(_level >= def.UnlockLevel, _inventory.GetCount(def), _busy);
            }
        }
    }
}

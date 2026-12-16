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

        [Header("Wiring")]
        [Tooltip("Gameplay that performs the power-ups.")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Level manager (current level decides what is unlocked).")]
        [SerializeField] private LevelManager _levelManager;

        private readonly BoosterInventory _inventory = new();
        private Tween _busyTween;
        private TweenCallback _endBusy;
        private bool _busy;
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

            float busySeconds = _gameplay.TryUseBooster(def.Type);
            if (busySeconds < 0f)
            {
                view.PlayRefused();
                return;
            }

            _inventory.Consume(def);
            _busy = true;
            Refresh();
            _busyTween?.Kill();
            _busyTween = DOVirtual.DelayedCall(busySeconds, _endBusy);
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

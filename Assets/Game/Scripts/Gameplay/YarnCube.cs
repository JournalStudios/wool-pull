using System;
using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>One knitted yarn voxel of the figure. Unravels in place (swell, then shrink + twist) while its thread pulls into a spool.</summary>
    public sealed class YarnCube : MonoBehaviour
    {
        [Tooltip("Renderer that gets the yarn colour material.")]
        [SerializeField] private Renderer _renderer;

        [Tooltip("Scale multiplier of the little swell when the thread first grabs the cube.")]
        [SerializeField, Min(1f)] private float _grabSwell = 1.12f;

        [Tooltip("Part of the pull time (0-1) spent on the swell.")]
        [SerializeField, Range(0f, 0.5f)] private float _grabPortion = 0.15f;

        [Tooltip("Degrees the cube twists around the thread direction while unravelling.")]
        [SerializeField] private float _unravelTwist = 220f;

        [Header("Features")]
        [Tooltip("Gold key shown on KEY cubes (child of the cube, hidden otherwise).")]
        [SerializeField] private GameObject _keyMarker;

        [Tooltip("Scale punch when a hidden cube shows its real colour.")]
        [SerializeField, Min(0f)] private float _revealPunch = 0.3f;

        [Tooltip("Seconds of that reveal punch.")]
        [SerializeField, Min(0.01f)] private float _revealDuration = 0.3f;

        private Material _realMaterial;
        private Tween _revealTween;

        /// <summary>Pulling this cube out sends a key to a locked spool. Runtime state.</summary>
        public bool HasKey { get; private set; }

        /// <summary>Colour hidden (grey) until a neighbour is pulled out; can't be pulled meanwhile. Runtime state.</summary>
        public bool IsHidden { get; private set; }

        /// <summary>Marks / unmarks this cube as a key cube (shows the gold key).</summary>
        public void SetKey(bool value)
        {
            HasKey = value;
            if (_keyMarker != null)
            {
                _keyMarker.SetActive(value);
            }
        }

        /// <summary>Hides the real colour under the grey "hidden" material.</summary>
        public void SetHidden(Material hiddenMaterial)
        {
            if (hiddenMaterial == null)
            {
                return;
            }

            IsHidden = true;
            _realMaterial = _renderer.sharedMaterial;
            _renderer.sharedMaterial = hiddenMaterial;
        }

        /// <summary>A neighbour was pulled out: show the real colour with a little pop (spam-safe).</summary>
        public void Reveal()
        {
            if (!IsHidden)
            {
                return;
            }

            IsHidden = false;
            _renderer.sharedMaterial = _realMaterial;
            _revealTween?.Kill();
            transform.localScale = _baseScale;
            _revealTween = transform.DOPunchScale(_baseScale * _revealPunch, _revealDuration, 6, 0.5f);
        }

        private Sequence _pullSequence;
        private TweenCallback _onSequenceComplete;
        private Action<YarnCube> _onArrived;
        private Vector3 _baseScale;

        public int ColorIndex { get; private set; }
        public int CellIndex { get; private set; }

        /// <summary>Spool this cube's yarn winds onto. Runtime state - set by code while playing.</summary>
        public Spool TargetSpool { get; private set; }

        private const float Half = 0.5f;

        private Vector3 _exitLocal = Vector3.back;

        /// <summary>World direction of the open side the thread leaves through (follows the figure's rotation).</summary>
        public Vector3 ExitDirection
        {
            get
            {
                Transform parent = transform.parent;
                return parent != null ? parent.rotation * _exitLocal : _exitLocal;
            }
        }

        /// <summary>Point on the cube's open face where the thread comes out.</summary>
        public Vector3 ExitPoint => transform.position + (ExitDirection * (transform.lossyScale.x * Half));

        /// <summary>Set when the cube is taken: figure-local direction of its free side (runtime state).</summary>
        public void SetExitSide(Vector3 localDirection) => _exitLocal = localDirection;

        private void Awake() => _onSequenceComplete = HandleArrived;

        private void OnDestroy() => KillTweens();

        public void Setup(int colorIndex, int cellIndex, Material material, Vector3 localPosition, float size)
        {
            _pullSequence?.Kill();
            _revealTween?.Kill();
            IsHidden = false;
            SetKey(false);
            ColorIndex = colorIndex;
            CellIndex = cellIndex;
            TargetSpool = null;
            _renderer.sharedMaterial = material;
            transform.SetLocalPositionAndRotation(localPosition, Quaternion.identity);
            _baseScale = Vector3.one * size;
            transform.localScale = _baseScale;
        }

        /// <summary>Unravels the cube where it sits, then calls onArrived once (yarn is on the spool).</summary>
        public void PlayPull(Spool spool, float duration, float delay, Action<YarnCube> onArrived)
        {
            TargetSpool = spool;
            _onArrived = onArrived;
            _pullSequence?.Kill();
            _revealTween?.Kill();
            transform.localScale = _baseScale;

            float grab = duration * _grabPortion;
            float unravel = duration - grab;
            _pullSequence = DOTween.Sequence()
                .SetDelay(delay)
                .Append(transform.DOScale(_baseScale * _grabSwell, grab).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(Vector3.zero, unravel).SetEase(Ease.InQuad))
                .Join(transform.DOLocalRotate(new Vector3(0f, 0f, _unravelTwist), unravel, RotateMode.LocalAxisAdd).SetEase(Ease.InQuad))
                .OnComplete(_onSequenceComplete);
        }

        public void KillTweens()
        {
            _pullSequence?.Kill();
            _revealTween?.Kill();
        }

        /// <summary>Buried cubes are hidden: nobody can see them and it saves draw work.</summary>
        public void SetVisible(bool value) => _renderer.enabled = value;

        private void HandleArrived()
        {
            _pullSequence = null;
            _onArrived?.Invoke(this);
        }
    }
}

using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Silver "?" cloth over a mystery spool: hides its colour and count while it waits in the tray. When the spool moves
    /// to the front of its column the cloth is picked up BY ITS CENTRE, like a cloth lifted off a table (developer,
    /// 2026-12-18): it rises from the top, gathers into hanging pleats (Mystery Cloth shader), then fades away. Lives on
    /// the spool root (not the spinning part); one per spool prefab.
    /// </summary>
    public sealed class MysteryCover : MonoBehaviour
    {
        [Header("Parts")]
        [Tooltip("The cloth mesh.")]
        [SerializeField] private Renderer _cloth;

        [Tooltip("The '?' on top of the cloth. It leaves and fades with the cloth.")]
        [SerializeField] private TMP_Text _mark;

        [Tooltip("Opaque cloth material used while the spool waits.")]
        [SerializeField] private Material _restMaterial;

        [Tooltip("See-through version of the same cloth, used only while it flies off.")]
        [SerializeField] private Material _flyMaterial;

        [Header("Fly Off")]
        [Tooltip("Metres the cloth rises (spool local up) as it flies off.")]
        [SerializeField] private float _rise = 0.42f;

        [Tooltip("Seconds the fly-off takes.")]
        [SerializeField, Min(0.01f)] private float _duration = 0.36f;

        [Tooltip("Size of the cloth at the end of the fly-off (1 = same size). How it gathers and hangs is set on the cloth material (Picked Up By The Centre).")]
        [SerializeField, Min(0.01f)] private float _endScale = 1f;

        [Tooltip("Share of the fly-off the cloth stays solid before it starts to fade (0.55 = it gathers into pleats first, then fades). 0 = fades from the start.")]
        [SerializeField, Range(0f, 0.95f)] private float _fadeStart = 0.55f;

        private const float Solid = 1f;

        private static readonly int RevealId = Shader.PropertyToID("_Reveal");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        private MaterialPropertyBlock _block;
        private Sequence _tween;
        private Vector3 _restPosition;
        private Vector3 _restScale;
        private TweenCallback _onFinished;
        private TweenCallback _startFlying;
        private TweenCallback<float> _fly;
        private bool _captured;
        private bool _leaveBehind;
        private Transform _home;
        private Vector3 _flyFrom;
        private Vector3 _flyScale;
        private Vector3 _flyUp = Vector3.up;

        /// <summary>True while the spool's colour is hidden. Runtime state.</summary>
        public bool IsCovered { get; private set; }

        private void Awake() => CaptureRest();

        private void OnDestroy() => _tween?.Kill();

        /// <summary>Shows the cloth at rest (spool spawned as a mystery).</summary>
        public void Cover()
        {
            ResetPose();
            IsCovered = true;
            gameObject.SetActive(true);
        }

        /// <summary>No cloth (normal spool, or a mystery that starts at the front).</summary>
        public void Hide()
        {
            ResetPose();
            IsCovered = false;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Whisks the cloth off after a delay; onStart fires the moment it starts lifting (show the spool then).
        /// leaveBehind = the spool flies away (Pick power-up): the cloth lets go and floats off where the spool stood.
        /// </summary>
        public void Reveal(float delay, TweenCallback onStart, bool leaveBehind = false)
        {
            _leaveBehind = leaveBehind;
            if (!IsCovered)
            {
                return;
            }

            IsCovered = false;
            _tween?.Kill();
            _tween = DOTween.Sequence()
                .AppendInterval(delay)
                .AppendCallback(_startFlying)
                .AppendCallback(onStart)
                .Append(DOVirtual.Float(0f, 1f, _duration, _fly).SetEase(Ease.Linear))
                .OnComplete(_onFinished);
        }

        private void StartFlying()
        {
            _cloth.sharedMaterial = _flyMaterial;
            _flyUp = Vector3.up;
            if (_leaveBehind && transform.parent != null && transform.parent.parent != null)
            {
                _home = transform.parent;
                transform.SetParent(_home.parent, true);
                _flyUp = transform.parent.InverseTransformDirection(transform.up);
            }

            _flyFrom = transform.localPosition;
            _flyScale = transform.localScale;
        }

        private void Fly(float time)
        {
            float left = 1f - time;
            float eased = 1f - (left * left);
            transform.localPosition = _flyFrom + (_flyUp * (_rise * eased));
            transform.localScale = _flyScale * Mathf.Lerp(1f, _endScale, eased);
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_fadeStart, 1f, time));
            _block.SetFloat(RevealId, eased);
            _block.SetFloat(AlphaId, alpha);
            _cloth.SetPropertyBlock(_block);
            _mark.alpha = alpha;
        }

        private void Finish()
        {
            _tween = null;
            ResetPose();
            gameObject.SetActive(false);
        }

        /// <summary>Remembers the prefab pose once (Awake does not run while the cover starts inactive).</summary>
        private void CaptureRest()
        {
            if (_captured)
            {
                return;
            }

            _captured = true;
            _block = new MaterialPropertyBlock();
            _restPosition = transform.localPosition;
            _restScale = transform.localScale;
            _onFinished = Finish;
            _startFlying = StartFlying;
            _fly = Fly;
        }

        private void ResetPose()
        {
            CaptureRest();
            _tween?.Kill();
            _tween = null;
            if (_home != null)
            {
                transform.SetParent(_home, false); // back on its spool after a fly-off that was left behind
                _home = null;
            }

            transform.localPosition = _restPosition;
            transform.localScale = _restScale;
            _cloth.sharedMaterial = _restMaterial;
            _cloth.SetPropertyBlock(null);
            _mark.alpha = Solid;
        }
    }
}

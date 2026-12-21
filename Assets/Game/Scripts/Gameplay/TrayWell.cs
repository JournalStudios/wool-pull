using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// One soft well in the tray floor under a waiting spool's place (senior designer pick "C", 2026-12-18; shader
    /// ThreadPuzzle/Tray Well). Pooled, placed by <see cref="SpoolTray"/>: front-row wells always show, back-row wells
    /// only while a spool stands there and fade in / out as spools come and go. No per-frame work.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class TrayWell : MonoBehaviour
    {
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        [Tooltip("Seconds a back-row well takes to fade in or out when a spool arrives at / leaves its place.")]
        [SerializeField, Min(0f)] private float _fadeTime = 0.2f;

        [Tooltip("Alpha of a back-row well (they sit under the see-through waiting spools, so a little lighter). Front-row wells are fully shown.")]
        [SerializeField, Range(0f, 1f)] private float _backAlpha = 0.82f;

        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private Tween _fade;
        private float _alpha;
        private float _target = -1f;

        public float BackAlpha => _backAlpha;

        /// <summary>Its centre sits behind the power-up bar: never shown (it would only peek out beside a button). Runtime state.</summary>
        public bool BehindBar { get; set; }

        /// <summary>Shows the well at this alpha (0 = hidden), fading unless instant.</summary>
        public void SetAlpha(float target, bool instant)
        {
            Prepare();
            if (BehindBar)
            {
                target = 0f;
            }

            if (Mathf.Approximately(target, _target))
            {
                return;
            }

            _target = target;
            _fade?.Kill();
            if (instant || _fadeTime <= 0f)
            {
                Apply(target);
                return;
            }

            _fade = DOTween.To(() => _alpha, Apply, target, _fadeTime);
        }

        private void Prepare()
        {
            if (_renderer != null)
            {
                return;
            }

            _renderer = GetComponent<MeshRenderer>();
            _block = new MaterialPropertyBlock();
        }

        private void Apply(float alpha)
        {
            _alpha = alpha;
            _block.SetFloat(AlphaId, alpha);
            _renderer.SetPropertyBlock(_block);
            _renderer.enabled = alpha > 0f;
        }

        private void OnDisable()
        {
            _fade?.Kill();
            _target = -1f;
        }

        private void OnDestroy() => _fade?.Kill();
    }
}

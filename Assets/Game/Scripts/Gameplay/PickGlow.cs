using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Warm halo behind a spool that the Pick power-up can take: it shows only while the player is choosing and breathes
    /// softly (real time - the game is paused then). Only the halo moves; the spool itself stays still. Off = renderer off.
    /// </summary>
    public sealed class PickGlow : MonoBehaviour
    {
        [Tooltip("The halo quad's renderer (switched off while not choosing: costs nothing).")]
        [SerializeField] private Renderer _renderer;

        [Tooltip("Size of the halo at the top of a breath (1 = no breathing).")]
        [SerializeField, Min(1f)] private float _pulse = 1.16f;

        [Tooltip("Seconds of one breath in (and one out).")]
        [SerializeField, Min(0.05f)] private float _period = 0.55f;

        private const int Forever = -1;

        private Tween _tween;
        private Vector3 _restScale;
        private bool _captured;

        private void OnDestroy() => _tween?.Kill();

        public void Show(bool on)
        {
            if (!_captured)
            {
                _captured = true;
                _restScale = transform.localScale;
            }

            _tween?.Kill();
            _tween = null;
            transform.localScale = _restScale;
            _renderer.enabled = on;
            if (on)
            {
                _tween = transform.DOScale(_restScale * _pulse, _period).SetEase(Ease.InOutSine).SetLoops(Forever, LoopType.Yoyo).SetUpdate(true);
            }
        }
    }
}

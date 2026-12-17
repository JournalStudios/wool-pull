using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Yarn basket in a tray column: the spools behind the front one wait inside it, unseen. Its tag shows how many are
    /// left; each time one hops out the basket bumps, and when it is empty it pops away. Pooled; pure view.
    /// </summary>
    public sealed class YarnBasket : MonoBehaviour
    {
        [Tooltip("Number on the basket's tag: spools still inside.")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("Yarn balls in the basket, one per spool that waits inside (front one first). More spools than balls: the last balls stand for the rest.")]
        [SerializeField] private Renderer[] _balls = System.Array.Empty<Renderer>();

        [Tooltip("Scale punch each time a spool hops out (0.15 = 15 %).")]
        [SerializeField, Min(0f)] private float _bump = 0.16f;

        [Tooltip("Seconds of that bump.")]
        [SerializeField, Min(0.01f)] private float _bumpTime = 0.3f;

        [Tooltip("Seconds the empty basket takes to pop away.")]
        [SerializeField, Min(0.01f)] private float _closeTime = 0.28f;

        private Sequence _tween;
        private Vector3 _restScale;
        private TweenCallback _off;
        private bool _captured;

        private void OnDestroy() => _tween?.Kill();

        /// <summary>Stands the basket in its place with its start count (level start).</summary>
        public void Place(Vector3 position, Quaternion rotation, int count)
        {
            Rest();
            transform.SetPositionAndRotation(position, rotation);
            gameObject.SetActive(true);
            _label.SetText("{0}", count);
        }

        /// <summary>Ball number 'index' (0 = the next spool to hop out) takes a waiting spool's yarn; null = no ball there.</summary>
        public void SetYarn(int index, Material yarn)
        {
            if (index < 0 || index >= _balls.Length)
            {
                return;
            }

            _balls[index].enabled = yarn != null;
            if (yarn != null)
            {
                _balls[index].sharedMaterial = yarn;
            }
        }

        public int BallCount => _balls.Length;

        /// <summary>A spool hopped out: new count and a bump; empty = it pops away.</summary>
        public void SetCount(int count)
        {
            Rest();
            _label.SetText("{0}", Mathf.Max(0, count));
            _tween = DOTween.Sequence().Append(transform.DOPunchScale(_restScale * _bump, _bumpTime, 5, 0.6f));
            if (count <= 0)
            {
                _tween.Append(transform.DOScale(Vector3.zero, _closeTime).SetEase(Ease.InBack)).OnComplete(_off);
            }
        }

        public void Stop()
        {
            Rest();
            gameObject.SetActive(false);
        }

        private void Rest()
        {
            if (!_captured)
            {
                _captured = true;
                _restScale = transform.localScale;
                _off = Stop;
            }

            _tween?.Kill();
            _tween = null;
            transform.localScale = _restScale;
        }
    }
}

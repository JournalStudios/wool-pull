using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Warning that fills the screen when a HARD / SUPER HARD level starts: the edges of the screen flush with the
    /// level's danger colour and throb, a skull emblem slams into the middle with a jolt, stays a moment and shrinks
    /// away. Real time; off (inactive) the rest of the time. Never takes taps.
    /// </summary>
    public sealed class DifficultyBanner : MonoBehaviour
    {
        [Tooltip("The emblem in the middle of the screen (its sprite is swapped per difficulty).")]
        [SerializeField] private Image _ribbon;

        [Tooltip("Full-screen picture that is clear in the middle and coloured at the edges (tinted with the danger colour).")]
        [SerializeField] private Image _vignette;

        [Tooltip("How strong the coloured edges get (0-1).")]
        [SerializeField, Range(0f, 1f)] private float _vignetteAlpha = 0.85f;

        [Tooltip("Size the emblem starts at before it slams down (1 = its real size).")]
        [SerializeField, Min(1f)] private float _slamFrom = 2.6f;

        [Tooltip("Seconds of the slam.")]
        [SerializeField, Min(0.05f)] private float _slamTime = 0.22f;

        [Tooltip("Canvas pixels the emblem shakes when it lands.")]
        [SerializeField, Min(0f)] private float _shake = 26f;

        [Tooltip("Seconds it stays readable.")]
        [SerializeField, Min(0f)] private float _holdTime = 1.25f;

        [Tooltip("Seconds it takes to shrink away.")]
        [SerializeField, Min(0.05f)] private float _leaveTime = 0.22f;

        [Tooltip("Times the coloured edges throb while it stays.")]
        [SerializeField, Min(0)] private int _throbs = 3;

        private RectTransform _rect;
        private Sequence _show;
        private TweenCallback _off;
        private Vector2 _rest;
        private bool _captured;

        private void OnDestroy() => _show?.Kill();

        public void Play(Sprite emblem, Color danger)
        {
            Capture();
            _show?.Kill();
            _ribbon.sprite = emblem;
            _ribbon.SetNativeSize();
            _rect.anchoredPosition = _rest;
            _rect.localScale = Vector3.one * _slamFrom;
            _rect.localRotation = Quaternion.Euler(0f, 0f, -9f);
            _ribbon.color = new Color(1f, 1f, 1f, 0f);
            danger.a = 0f;
            _vignette.color = danger;
            gameObject.SetActive(true);
            float throb = _holdTime / Mathf.Max(1, _throbs * 2);
            _show = DOTween.Sequence().SetUpdate(true)
                .Append(_vignette.DOFade(_vignetteAlpha, _slamTime))
                .Join(_ribbon.DOFade(1f, _slamTime * 0.5f))
                .Join(_rect.DOScale(Vector3.one, _slamTime).SetEase(Ease.InQuad))
                .Join(_rect.DOLocalRotate(Vector3.zero, _slamTime).SetEase(Ease.InQuad))
                .Append(_rect.DOShakeAnchorPos(0.35f, _shake, 22, 90f, false, true))
                .Join(_rect.DOPunchScale(Vector3.one * 0.12f, 0.35f, 6, 0.6f))
                .Insert(_slamTime, _vignette.DOFade(_vignetteAlpha * 0.45f, throb).SetEase(Ease.InOutSine).SetLoops(Mathf.Max(1, _throbs * 2), LoopType.Yoyo))
                .AppendInterval(Mathf.Max(0f, _holdTime - 0.35f))
                .Append(_rect.DOScale(Vector3.zero, _leaveTime).SetEase(Ease.InBack))
                .Join(_vignette.DOFade(0f, _leaveTime))
                .OnComplete(_off);
        }

        public void Hide()
        {
            Capture();
            _show?.Kill();
            _show = null;
            _rect.anchoredPosition = _rest;
            _rect.localScale = Vector3.one;
            gameObject.SetActive(false);
        }

        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            _captured = true;
            _rect = _ribbon.rectTransform;
            _rest = _rect.anchoredPosition;
            _off = Hide;
        }
    }
}

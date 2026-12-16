using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// The look of a blocked tray spool: an ice spool that hides the real one, with the count on its top disc (frozen), chains wrapped around it (chained) and a
    /// padlock in front (locked). Only shows / hides and plays the break animations - the rules live in Spool / tray.
    /// </summary>
    public sealed class SpoolBlockers : MonoBehaviour
    {
        [Header("Ice")]
        [Tooltip("Ice block around the spool (shown while frozen).")]
        [SerializeField] private Transform _ice;

        [Tooltip("Number on the ice: spools still to send to the rack until it breaks.")]
        [SerializeField] private TMP_Text _iceLabel;

        [Tooltip("Renderer of the ice picture (Ice Spool material): its cracks grow as the count drops, it flashes white as it breaks.")]
        [SerializeField] private MeshRenderer _iceRenderer;

        [Tooltip("How much of the crack pattern shows just before the ice breaks (0-1).")]
        [SerializeField, Range(0f, 1f)] private float _maxCrack = 0.9f;

        [Tooltip("How white the ice flashes each time the number drops (0 = not at all, 1 = fully white).")]
        [SerializeField, Range(0f, 1f)] private float _countFlash = 0.55f;

        [Tooltip("Seconds of the white flash before the ice bursts and the spool appears.")]
        [SerializeField, Min(0.01f)] private float _iceFlashTime = 0.09f;

        [Tooltip("Scale the ice swells to during that flash (1 = none).")]
        [SerializeField, Min(1f)] private float _iceSwell = 1.06f;

        [Header("Chain")]
        [Tooltip("Chains wrapped around the spool (shown while chained).")]
        [SerializeField] private Transform _chain;

        [Header("Lock")]
        [Tooltip("Padlock in front of the spool (shown while locked).")]
        [SerializeField] private Transform _lock;

        [Header("Break")]
        [Tooltip("Seconds a blocker takes to burst away when it breaks.")]
        [SerializeField, Min(0.01f)] private float _breakDuration = 0.3f;

        [Tooltip("Scale the blocker swells to as it bursts (1 = none).")]
        [SerializeField, Min(1f)] private float _breakSwell = 1.25f;

        [Tooltip("Scale punch on the ice number each time it counts down.")]
        [SerializeField, Min(0f)] private float _countPunch = 0.3f;

        private static readonly int CrackId = Shader.PropertyToID("_Crack");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private const float FullFlash = 1f;

        private MaterialPropertyBlock _iceLook;
        private Action _onIceBurst;
        private int _startCount = 1;
        private float _crack;
        private Tween _iceTween;
        private Tween _chainTween;
        private Tween _lockTween;
        private Tween _labelTween;
        private Vector3 _iceScale = Vector3.one;
        private Vector3 _chainScale = Vector3.one;
        private Vector3 _lockScale = Vector3.one;
        private Vector3 _labelScale = Vector3.one;
        private bool _captured;
        private int _shownCount = -1;

        private void OnDestroy() => KillAll();

        /// <summary>Shows exactly the blockers asked for (spawn / pool reuse), all at rest.</summary>
        public void Show(int frozen, bool chained, bool locked)
        {
            Capture();
            KillAll();
            Rest(_ice, _iceScale, frozen > 0);
            Rest(_chain, _chainScale, chained);
            Rest(_lock, _lockScale, locked);
            _shownCount = -1;
            _startCount = Mathf.Max(1, frozen);
            SetIceCount(frozen);
        }

        public void SetIceCount(int count)
        {
            if (_iceLabel == null || count == _shownCount)
            {
                return;
            }

            bool counting = _shownCount > count && count > 0;
            _shownCount = count;
            _iceLabel.enabled = count > 0; // no "0" while it breaks
            _iceLabel.SetText("{0}", count);
            _crack = count > 0 ? _maxCrack * (1f - ((float)count / _startCount)) : FullFlash;
            SetFlash(0f);
            if (counting)
            {
                _labelTween?.Kill();
                _iceLabel.transform.localScale = _labelScale;
                _labelTween = _iceLabel.transform.DOPunchScale(_labelScale * _countPunch, _breakDuration, 6, 0.5f);
                _iceTween?.Kill();
                _iceTween = DOVirtual.Float(_countFlash, 0f, _breakDuration, SetFlash);
            }
        }

        /// <summary>The ice flashes white, swells a little and is gone; onBurst fires at that moment (the spool appears, shards fly).</summary>
        public void BreakIce(Action onBurst)
        {
            _onIceBurst = onBurst;
            if (_ice == null || !_ice.gameObject.activeSelf)
            {
                FinishIce();
                return;
            }

            _iceTween?.Kill();
            _labelTween?.Kill();
            _ice.localScale = _iceScale;
            _iceTween = DOTween.Sequence()
                .Append(DOVirtual.Float(0f, FullFlash, _iceFlashTime, SetFlash))
                .Join(_ice.DOScale(_iceScale * _iceSwell, _iceFlashTime).SetEase(Ease.OutQuad))
                .OnComplete(FinishIce);
        }

        private void FinishIce()
        {
            if (_ice != null)
            {
                _ice.gameObject.SetActive(false);
            }

            Action burst = _onIceBurst;
            _onIceBurst = null;
            burst?.Invoke();
        }

        private void SetFlash(float value)
        {
            if (_iceRenderer == null)
            {
                return;
            }

            _iceLook ??= new MaterialPropertyBlock();
            _iceLook.SetFloat(CrackId, _crack);
            _iceLook.SetFloat(FlashId, value);
            _iceRenderer.SetPropertyBlock(_iceLook);
        }

        public void BreakChain() => _chainTween = Burst(_chain, _chainScale, _chainTween);

        public void BreakLock() => _lockTween = Burst(_lock, _lockScale, _lockTween);

        /// <summary>Swells, then shrinks to nothing and hides (spam-safe: restarts from rest).</summary>
        private Tween Burst(Transform target, Vector3 rest, Tween running)
        {
            if (target == null || !target.gameObject.activeSelf)
            {
                return running;
            }

            running?.Kill();
            target.localScale = rest;
            return DOTween.Sequence()
                .Append(target.DOScale(rest * _breakSwell, _breakDuration * 0.35f).SetEase(Ease.OutQuad))
                .Append(target.DOScale(Vector3.zero, _breakDuration * 0.65f).SetEase(Ease.InBack))
                .OnComplete(() => target.gameObject.SetActive(false));
        }

        private static void Rest(Transform target, Vector3 scale, bool visible)
        {
            if (target == null)
            {
                return;
            }

            target.localScale = scale;
            target.gameObject.SetActive(visible);
        }

        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            _captured = true;
            _iceScale = _ice != null ? _ice.localScale : Vector3.one;
            _chainScale = _chain != null ? _chain.localScale : Vector3.one;
            _lockScale = _lock != null ? _lock.localScale : Vector3.one;
            _labelScale = _iceLabel != null ? _iceLabel.transform.localScale : Vector3.one;
        }

        private void KillAll()
        {
            _iceTween?.Kill();
            _chainTween?.Kill();
            _lockTween?.Kill();
            _labelTween?.Kill();
            if (_iceLabel != null && _captured)
            {
                _iceLabel.transform.localScale = _labelScale;
            }
        }
    }
}

using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// On the root of Canvas_Currency (the shared coin bar). The bar is OFF during plain gameplay (the HUD has none) and
    /// fades in while any screen that needs coins is open (win, buy panel). Screens ask through CoinBarRequester; the
    /// canvas switches itself on for the first request and off again (after a fade) when the last one is gone.
    /// Real time, no allocation per show / hide.
    /// </summary>
    public sealed class CoinBarVisibility : MonoBehaviour
    {
        private const float Shown = 1f;
        private const float Hidden = 0f;
        private const int Capacity = 4;

        [Tooltip("Fades the coin bar. It never blocks taps.")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Seconds of the fade in / out (real time).")]
        [SerializeField, Min(0f)] private float _fadeTime = 0.15f;

        private readonly List<Object> _requests = new(Capacity);
        private Tween _fade;
        private TweenCallback _switchOff;

        private void OnDestroy() => _fade?.Kill();

        /// <summary>A screen that needs the coin bar opened.</summary>
        public void Request(Object screen)
        {
            if (screen == null || _requests.Contains(screen))
            {
                return;
            }

            _requests.Add(screen);
            if (_requests.Count == 1)
            {
                FadeIn();
            }
        }

        /// <summary>That screen closed: the bar goes once no screen needs it.</summary>
        public void Release(Object screen)
        {
            if (_requests.Remove(screen) && _requests.Count == 0)
            {
                FadeOut();
            }
        }

        private void FadeIn()
        {
            _fade?.Kill();
            bool wasOff = !gameObject.activeSelf;
            gameObject.SetActive(true);
            if (_group == null)
            {
                return;
            }

            _group.blocksRaycasts = false;
            _group.interactable = false;
            if (wasOff)
            {
                _group.alpha = Hidden;
            }

            _fade = _group.DOFade(Shown, _fadeTime).SetUpdate(true);
        }

        private void FadeOut()
        {
            _fade?.Kill();
            _switchOff ??= SwitchOff;
            if (_group == null || _fadeTime <= 0f || !gameObject.activeInHierarchy)
            {
                SwitchOff();
                return;
            }

            _fade = _group.DOFade(Hidden, _fadeTime).SetUpdate(true).OnComplete(_switchOff);
        }

        private void SwitchOff()
        {
            if (_requests.Count == 0)
            {
                gameObject.SetActive(false);
            }
        }
    }
}

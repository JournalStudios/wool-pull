using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Canvas_LifeLost (ported from Sand Truck), two uses: the level failed (the heart breaks, lives left, RESTART), or a
    /// Settings restart after the level started needs confirming (whole heart "-1", RESTART breaks it, X cancels).
    /// View only - <see cref="Lives.LivesController"/> does the logic.
    /// </summary>
    public sealed class LifeLostPanel : UIScreen
    {
        private const float CrackPart = 0.3f;
        private const int CrackVibrato = 20;

        [Header("Life lost")]
        [Tooltip("Ribbon image: shows the LIFE LOST! ribbon or the RESTART? ribbon.")]
        [SerializeField] private Image _ribbon;

        [Tooltip("Ribbon when the level failed (yarn_banner_lifelost).")]
        [SerializeField] private Sprite _failedRibbon;

        [Tooltip("Ribbon when a restart is being confirmed (yarn_banner_restart).")]
        [SerializeField] private Sprite _confirmRibbon;

        [Tooltip("Line under the heart (lives left / restart cost).")]
        [SerializeField] private TMP_Text _message;

        [Tooltip("Whole heart (shown until it breaks).")]
        [SerializeField] private GameObject _heartWhole;

        [Tooltip("'-1' on the whole heart (the life this panel takes).")]
        [SerializeField] private TMP_Text _heartLabel;

        [Tooltip("Left half of the broken heart (pivot at the bottom tip).")]
        [SerializeField] private RectTransform _heartLeft;

        [Tooltip("Right half of the broken heart (pivot at the bottom tip).")]
        [SerializeField] private RectTransform _heartRight;

        [Tooltip("RESTART button.")]
        [SerializeField] private Button _restartButton;

        [Tooltip("Close (X) - shown only when confirming a restart.")]
        [SerializeField] private Button _closeButton;

        [Header("Texts")]
        [Tooltip("Message when confirming a restart.")]
        [SerializeField] private string _confirmMessage = "RESTARTING COSTS 1 LIFE";

        [Tooltip("Lives-left message; {0} = lives left.")]
        [SerializeField] private string _livesLeftFormat = "{0} LIVES LEFT";

        [Tooltip("Message when exactly one life is left.")]
        [SerializeField] private string _oneLifeLeft = "1 LIFE LEFT";

        [Tooltip("Message when no lives are left.")]
        [SerializeField] private string _noLivesLeft = "NO LIVES LEFT";

        [Header("Heart break (real time, Sand Truck's values)")]
        [Tooltip("Seconds after the pop before the heart breaks (level failed).")]
        [SerializeField, Min(0f)] private float _breakDelay = 0.25f;

        [Tooltip("Seconds of the break: the halves tilt apart.")]
        [SerializeField, Min(0.01f)] private float _breakTime = 0.45f;

        [Tooltip("Degrees each half tilts away when the heart breaks.")]
        [SerializeField] private float _splitAngle = 16f;

        [Tooltip("UI pixels each half moves sideways when the heart breaks.")]
        [SerializeField] private float _splitDistance = 18f;

        [Tooltip("UI pixels of the little shake as the heart cracks.")]
        [SerializeField] private float _crackShake = 10f;

        [Tooltip("UI pixels the '-1' floats up while it fades out as the heart breaks.")]
        [SerializeField] private float _labelRise = 70f;

        [Tooltip("Seconds the '-1' takes to float up and fade out (starts with the crack).")]
        [SerializeField, Min(0.01f)] private float _labelFadeTime = 0.45f;

        private Sequence _sequence;
        private Vector2 _leftBase;
        private Vector2 _rightBase;
        private Vector2 _labelBase;
        private float _labelAlpha = 1f;
        private bool _listening;
        private Action _onBroken;
        private TweenCallback _finishBreak;

        public event Action RestartClicked;
        public event Action CloseClicked;

        /// <summary>Level failed: whole heart ("-1"), then it breaks; the message shows the lives left.</summary>
        public void ShowFailed(int livesLeft)
        {
            Open(_failedRibbon, false);
            SetLivesLeft(livesLeft);
            _sequence = DOTween.Sequence().SetUpdate(true).AppendInterval(_breakDelay);
            AppendBreak(_sequence);
        }

        /// <summary>Restart from Settings: whole heart ("-1"), X to cancel.</summary>
        public void ShowConfirm()
        {
            Open(_confirmRibbon, true);
            if (_message != null)
            {
                _message.SetText(_confirmMessage);
            }
        }

        /// <summary>Breaks the heart (restart confirmed), then calls onBroken.</summary>
        public void PlayBreak(int livesLeft, Action onBroken)
        {
            SetLivesLeft(livesLeft);
            SetButtons(false, false);
            _onBroken = onBroken;
            _sequence?.Kill();
            _sequence = DOTween.Sequence().SetUpdate(true);
            AppendBreak(_sequence);
            _finishBreak ??= FinishBreak;
            _sequence.AppendInterval(_breakDelay);
            _sequence.AppendCallback(_finishBreak);
        }

        public void Close()
        {
            _sequence?.Kill();
            _onBroken = null;
            Hide();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _sequence?.Kill();
            if (_listening)
            {
                if (_restartButton != null) _restartButton.onClick.RemoveListener(HandleRestart);
                if (_closeButton != null) _closeButton.onClick.RemoveListener(HandleClose);
            }
        }

        private void Open(Sprite ribbon, bool canClose)
        {
            Listen();
            _sequence?.Kill();
            _onBroken = null;
            ResetHeart();
            if (_ribbon != null && ribbon != null)
            {
                _ribbon.sprite = ribbon;
            }

            SetButtons(true, canClose);
            ShowScreen();
        }

        private void AppendBreak(Sequence s)
        {
            if (_heartLeft == null || _heartRight == null)
            {
                return;
            }

            s.AppendCallback(ShowHalves);
            float crackStart = s.Duration(false);
            s.Append(_heartLeft.DOShakeAnchorPos(_breakTime * CrackPart, _crackShake, CrackVibrato));
            s.Join(_heartRight.DOShakeAnchorPos(_breakTime * CrackPart, _crackShake, CrackVibrato));
            s.Append(_heartLeft.DOLocalRotate(new Vector3(0f, 0f, _splitAngle), _breakTime).SetEase(Ease.OutBack));
            s.Join(_heartRight.DOLocalRotate(new Vector3(0f, 0f, -_splitAngle), _breakTime).SetEase(Ease.OutBack));
            s.Join(_heartLeft.DOAnchorPos(_leftBase + (Vector2.left * _splitDistance), _breakTime).SetEase(Ease.OutQuad));
            s.Join(_heartRight.DOAnchorPos(_rightBase + (Vector2.right * _splitDistance), _breakTime).SetEase(Ease.OutQuad));
            if (_heartLabel != null)
            {
                RectTransform label = _heartLabel.rectTransform;
                s.Insert(crackStart, label.DOAnchorPos(_labelBase + (Vector2.up * _labelRise), _labelFadeTime).SetEase(Ease.OutQuad));
                s.Insert(crackStart, _heartLabel.DOFade(0f, _labelFadeTime).SetEase(Ease.InQuad));
            }
        }

        private void ShowHalves()
        {
            if (_heartWhole != null) _heartWhole.SetActive(false);
            _heartLeft.gameObject.SetActive(true);
            _heartRight.gameObject.SetActive(true);
        }

        private void FinishBreak()
        {
            Action done = _onBroken;
            _onBroken = null;
            done?.Invoke();
        }

        private void SetLivesLeft(int livesLeft)
        {
            if (_message == null)
            {
                return;
            }

            if (livesLeft <= 0) _message.SetText(_noLivesLeft);
            else if (livesLeft == 1) _message.SetText(_oneLifeLeft);
            else _message.SetText(_livesLeftFormat, livesLeft);
        }

        private void SetButtons(bool restart, bool close)
        {
            if (_restartButton != null) _restartButton.interactable = restart;
            if (_closeButton != null) _closeButton.gameObject.SetActive(close);
        }

        /// <summary>Whole heart back, halves hidden at their base pose.</summary>
        private void ResetHeart()
        {
            if (_heartWhole != null) _heartWhole.SetActive(true);
            if (_heartLabel != null)
            {
                _heartLabel.rectTransform.anchoredPosition = _labelBase;
                _heartLabel.alpha = _labelAlpha;
            }

            if (_heartLeft != null)
            {
                _heartLeft.anchoredPosition = _leftBase;
                _heartLeft.localRotation = Quaternion.identity;
                _heartLeft.gameObject.SetActive(false);
            }

            if (_heartRight != null)
            {
                _heartRight.anchoredPosition = _rightBase;
                _heartRight.localRotation = Quaternion.identity;
                _heartRight.gameObject.SetActive(false);
            }
        }

        private void Listen()
        {
            if (_listening)
            {
                return;
            }

            _listening = true;
            if (_heartLeft != null) _leftBase = _heartLeft.anchoredPosition;
            if (_heartRight != null) _rightBase = _heartRight.anchoredPosition;
            if (_heartLabel != null)
            {
                _labelBase = _heartLabel.rectTransform.anchoredPosition;
                _labelAlpha = _heartLabel.alpha;
            }

            if (_restartButton != null) _restartButton.onClick.AddListener(HandleRestart);
            if (_closeButton != null) _closeButton.onClick.AddListener(HandleClose);
        }

        private void HandleRestart() => RestartClicked?.Invoke();

        private void HandleClose() => CloseClicked?.Invoke();
    }
}

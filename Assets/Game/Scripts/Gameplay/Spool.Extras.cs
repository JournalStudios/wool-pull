using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Spool part for the newer level features: Rush (a countdown that drops every time another spool is sent), the key
    /// a spool can carry for a locked one, and waiting unseen inside a yarn basket.
    /// </summary>
    public sealed partial class Spool
    {
        [Header("Rush / Key / Basket")]
        [Tooltip("Alarm clock with the moves left (shown only on a Rush spool).")]
        [SerializeField] private RushBadge _rushBadge;

        [Tooltip("Key floating over the spool (shown only on a key spool).")]
        [SerializeField] private SpoolKey _keyHolder;

        [Tooltip("Size a spool starts at when it hops out of a yarn basket (1 = full size).")]
        [SerializeField, Range(0.05f, 1f)] private float _basketStartScale = 0.3f;

        [Tooltip("Height of that hop (metres).")]
        [SerializeField, Min(0f)] private float _basketHop = 0.4f;

        /// <summary>A Rush spool that is not on the rack yet. Runtime state.</summary>
        public bool HasRush { get; private set; }

        /// <summary>Moves left before a Rush spool runs out (0 = out). Runtime state.</summary>
        public int RushLeft { get; private set; }

        /// <summary>Carries a key for a locked spool. Runtime state.</summary>
        public bool HasKey { get; private set; }

        /// <summary>Waits unseen inside a yarn basket. Runtime state.</summary>
        public bool InBasket { get; private set; }

        /// <summary>Its tray column is a yarn-basket column. Runtime state.</summary>
        public bool BasketColumn { get; set; }

        public bool RushExpired => HasRush && RushLeft <= 0;

        /// <summary>Where a key goes in (the keyhole of this spool's padlock).</summary>
        public Transform LockPoint => _blockers != null && _blockers.Keyhole != null ? _blockers.Keyhole : transform;

        /// <summary>Level data: a countdown (0 = none) and / or a key.</summary>
        public void SetExtras(int rush, bool key)
        {
            HasRush = rush > 0;
            RushLeft = Mathf.Max(0, rush);
            HasKey = key;
            if (_rushBadge != null)
            {
                if (HasRush)
                {
                    _rushBadge.Show(RushLeft);
                }
                else
                {
                    _rushBadge.Hide();
                }
            }

            if (_keyHolder != null)
            {
                _keyHolder.Show(key);
            }
        }

        private void ResetExtras()
        {
            InBasket = false;
            BasketColumn = false;
            if (_wings != null)
            {
                _wings.Hide();
            }

            SetExtras(0, false);
        }

        /// <summary>Another spool was sent: one move less. True the moment it runs out.</summary>
        public bool TickRush()
        {
            if (!HasRush || RushLeft <= 0 || InBasket)
            {
                return false;
            }

            RushLeft--;
            if (_rushBadge != null)
            {
                _rushBadge.SetCount(RushLeft);
            }

            return RushLeft == 0;
        }

        /// <summary>This spool is on its way to the rack: it is safe, the clock pops away.</summary>
        public void ClearRush()
        {
            if (!HasRush)
            {
                return;
            }

            HasRush = false;
            if (_rushBadge != null)
            {
                _rushBadge.Dismiss();
            }
        }

        /// <summary>Its bomb went off: the bomb is gone from view (a revive brings it back with new moves).</summary>
        public void BlowRush()
        {
            if (_rushBadge != null)
            {
                _rushBadge.Hide();
            }
        }

        /// <summary>Revive: a clock that ran out gets a few moves back.</summary>
        public void ReviveRush(int moves)
        {
            if (RushExpired)
            {
                RushLeft = moves;
                if (_rushBadge != null)
                {
                    _rushBadge.Show(moves);
                }
            }
        }

        /// <summary>
        /// The key is promised to a lock (model, at once: it can't be sent twice) but stays drawn on the spool until the
        /// flying key takes over (HideKey) - so it rides along while the spool slides to the front.
        /// </summary>
        public void ReleaseKey() => HasKey = false;

        /// <summary>Where the key is drawn on this spool (null = no key part).</summary>
        public Transform KeyModel => _keyHolder != null ? _keyHolder.Model : null;

        /// <summary>The flying key has taken over: the spool's own key goes.</summary>
        public void HideKey()
        {
            if (_keyHolder != null)
            {
                _keyHolder.Show(false);
            }
        }

        /// <summary>Hides the spool inside a yarn basket at this place (level start).</summary>
        public void HideInBasket(Vector3 position, Quaternion rotation)
        {
            InBasket = true;
            transform.SetPositionAndRotation(position, rotation);
            gameObject.SetActive(false);
        }

        /// <summary>Hops out of the basket to the front of its column, growing to full size.</summary>
        public void HopOut(Vector3 position, Quaternion rotation, float duration)
        {
            InBasket = false;
            gameObject.SetActive(true);
            ResetFeedback();
            _moveTween?.Kill();
            transform.rotation = rotation;
            transform.localScale = _baseScale * _basketStartScale;
            _moveTween = DOTween.Sequence()
                .Append(transform.DOJump(position, _basketHop, 1, duration).SetEase(Ease.OutQuad))
                .Join(transform.DOScale(_baseScale, duration).SetEase(Ease.OutBack));
        }
    }
}

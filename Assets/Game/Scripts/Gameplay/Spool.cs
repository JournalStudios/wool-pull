using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    public enum SpoolState
    {
        InTray,
        MovingToRack,
        InRack,
        Leaving
    }

    /// <summary>
    /// Upright yarn bobbin. Its badge shows how many cubes it still has to pull. In the rack it pulls one cube at a
    /// time through a single thread, spinning while yarn winds on COIL BY COIL (first coil right under the top disc,
    /// each next coil below it), the thread always meeting the coil being wound. Leaves when the count hits zero.
    /// </summary>
    public sealed class Spool : MonoBehaviour
    {
        [Header("Parts")]
        [Tooltip("Visual root that spins around its local up axis while yarn winds on.")]
        [SerializeField] private Transform _spinRoot;

        [Tooltip("Renderers that get the spool colour's glossy plastic material (flanges / badge disc).")]
        [SerializeField] private Renderer[] _colorRenderers;

        [Tooltip("Yarn coils around the waist, TOP coil first. They show one by one as cubes land (all get the wound-yarn material). Children of the spinning part.")]
        [SerializeField] private Renderer[] _coils;

        [Tooltip("Spool axis point at the height of the coil being wound (moved by code). The thread touches that coil on the side it comes from.")]
        [SerializeField] private Transform _pullPoint;

        [Tooltip("Collider used for taps. Disabled while the spool is not in the tray.")]
        [SerializeField] private Collider _tapCollider;

        [Header("Mystery")]
        [Tooltip("Silver '?' cloth shown over mystery spools until they reach the front of their column (child of the spool root). Empty = this spool can't be a mystery.")]
        [SerializeField] private MysteryCover _mysteryCover;

        [Tooltip("Scale punch on the spool the moment its mystery cover flies off (the reveal pop).")]
        [SerializeField, Min(0f)] private float _revealPunch = 0.15f;

        [Tooltip("Seconds the reveal punch lasts.")]
        [SerializeField, Min(0.01f)] private float _revealPunchDuration = 0.25f;

        [Header("Blockers")]
        [Tooltip("Ice / chain / padlock visuals for frozen, chained and locked spools (child of the spool root).")]
        [SerializeField] private SpoolBlockers _blockers;

        [Tooltip("Yarn tie drawn from this spool to its linked partner (only the left spool of a pair shows it).")]
        [SerializeField] private LinkRope _linkRope;

        [Header("Badge")]
        [Tooltip("Count label lying on the top disc. Child of the spool root (not the spinning part), so it tilts with the spool but never spins. Move / rotate / resize it in the Spool prefab.")]
        [SerializeField] private TMP_Text _countText;

        [Header("Coils")]
        [Tooltip("A new coil starts this much wider (X/Z scale) and pulls in tight, like yarn wrapping on. 1 = no motion.")]
        [SerializeField, Min(1f)] private float _coilAppearScale = 1.25f;

        [Tooltip("Seconds a new coil takes to pull in tight.")]
        [SerializeField, Min(0.01f)] private float _coilAppearDuration = 0.14f;

        [Header("Winding")]
        [Tooltip("Seconds per full turn while yarn winds on.")]
        [SerializeField, Min(0.01f)] private float _spinPeriod = 0.3f;

        [Header("Pop")]
        [Tooltip("Scale multiplier of the quick swell right before a full spool disappears.")]
        [SerializeField, Min(1f)] private float _popSwell = 1.08f;

        [Tooltip("Metres the spool lifts out of its socket while it shrinks away.")]
        [SerializeField, Min(0f)] private float _popRise = 0.16f;

        [Tooltip("Share of the pop spent swelling (the rest is the lift + shrink).")]
        [SerializeField, Range(0.05f, 0.95f)] private float _popSwellShare = 0.45f;

        [Tooltip("When the dots burst out, as a share of the shrink (0 = as it starts shrinking, 1 = when it is gone).")]
        [SerializeField, Range(0f, 1f)] private float _popBurstAt = 0.4f;

        [Header("Waiting (back of tray)")]
        [Tooltip("Badge text alpha while the spool waits behind the front one (its body uses the palette's see-through plastic of the SAME colour).")]
        [SerializeField, Range(0f, 1f)] private float _dimTextAlpha = 0.55f;

        private const float FullTurn = 360f;
        private const float Opaque = 1f;

        private Material _plasticMaterial;
        private Material _plasticFadeMaterial;
        private Tween _moveTween;
        private Tween _feedbackTween;
        private Tween _spinTween;
        private Tween _coilTween;
        private Transform _animatingCoil;
        private Vector3 _baseScale;
        private int _shownCount = -1;
        private int _shownCoils = -1;
        private int _pullCoil = -1;
        private bool _isDimmed;
        private TweenCallback _onRevealStart;
        private Action<Spool> _onRevealed;

        public int ColorIndex { get; private set; }

        /// <summary>Cubes this spool pulls in total (the starting badge number).</summary>
        public int Capacity { get; private set; }

        /// <summary>Cubes already assigned (unravelling or landed). Runtime state.</summary>
        public int Reserved { get; private set; }

        /// <summary>Cubes that have landed. Runtime state.</summary>
        public int Filled { get; private set; }

        public SpoolState State { get; set; }
        public int TrayColumn { get; set; }
        public int RackSlot { get; set; }

        /// <summary>Tray column the spool was picked from (Undo puts it back there). Runtime state.</summary>
        public int HomeColumn { get; set; } = -1;

        /// <summary>The spool's single thread while it is pulling. Runtime state.</summary>
        public ThreadLine Thread { get; set; }

        /// <summary>Where the last pulled cube was, so the next pull continues next to it. Runtime state.</summary>
        public Vector3 LastPullPosition { get; set; }

        public bool HasLastPull { get; set; }
        public Transform PullPoint => _pullPoint;
        public bool HasFreeCapacity => Reserved < Capacity;
        public bool IsPulling => Reserved > Filled;
        public bool IsComplete => Filled >= Capacity;
        public int Remaining => Capacity - Filled;

        /// <summary>Cubes still to be collected before the ice breaks (0 = not frozen). Runtime state.</summary>
        public int FrozenLeft { get; private set; }

        /// <summary>Chained until a spool is taken from a column next to it. Runtime state.</summary>
        public bool IsChained { get; private set; }

        /// <summary>Locked until a key cube is pulled out of the figure. Runtime state.</summary>
        public bool IsLocked { get; private set; }

        /// <summary>A key cube is already flying to this locked spool (so the next key picks another lock). Runtime state.</summary>
        public bool KeyIncoming { get; set; }

        /// <summary>The spool this one is tied to (both go to the rack together), or null. Runtime state.</summary>
        public Spool LinkPartner { get; set; }

        /// <summary>Frozen, chained or locked: can't be tapped yet.</summary>
        public bool IsBlocked => FrozenLeft > 0 || IsChained || IsLocked;

        /// <summary>Colour and count still hidden under the "?" cover.</summary>
        public bool IsMystery => _mysteryCover != null && _mysteryCover.IsCovered;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _onRevealStart = ShowRevealed;
        }

        private void OnDestroy() => KillTweens();

        /// <summary>Hides (or shows) the colour and count under the "?" cover. Spools without a cover are never mysteries.</summary>
        public void SetMystery(bool covered)
        {
            bool hidden = covered && _mysteryCover != null;
            if (_mysteryCover != null)
            {
                if (hidden)
                {
                    _mysteryCover.Cover();
                }
                else
                {
                    _mysteryCover.Hide();
                }
            }

            SetBodyVisible(!hidden);
        }

        /// <summary>Under the "?" cover the coloured body is switched off, so its see-through plastic can never leak the colour.</summary>
        private void SetBodyVisible(bool value)
        {
            for (int i = 0; i < _colorRenderers.Length; i++)
            {
                _colorRenderers[i].enabled = value;
            }

            if (_countText != null)
            {
                _countText.enabled = value;
            }
        }

        /// <summary>The spool reached the front: after a delay the cloth flies off; onRevealed fires as it lifts.</summary>
        public void RevealMystery(float delay, Action<Spool> onRevealed)
        {
            if (!IsMystery)
            {
                return;
            }

            _onRevealed = onRevealed;
            _mysteryCover.Reveal(delay, _onRevealStart);
        }

        private void ShowRevealed()
        {
            SetBodyVisible(true);

            PlayPunch(_revealPunch, _revealPunchDuration);
            Action<Spool> revealed = _onRevealed;
            _onRevealed = null;
            revealed?.Invoke(this);
        }

        public void Setup(int colorIndex, int count, Material plasticMaterial, Material plasticFadeMaterial, Material woundMaterial,
            bool mystery)
        {
            KillTweens();
            ColorIndex = colorIndex;
            Capacity = count;
            Reserved = 0;
            Filled = 0;
            Thread = null;
            HasLastPull = false;
            State = SpoolState.InTray;
            RackSlot = -1;
            transform.localScale = _baseScale;
            _spinRoot.localRotation = Quaternion.identity;

            _plasticMaterial = plasticMaterial;
            _plasticFadeMaterial = plasticFadeMaterial != null ? plasticFadeMaterial : plasticMaterial;
            for (int i = 0; i < _coils.Length; i++)
            {
                _coils[i].sharedMaterial = woundMaterial;
            }

            _isDimmed = true;
            SetDimmed(false);
            _shownCount = -1;
            _shownCoils = -1;
            _pullCoil = -1;
            RefreshFill();
            SetTappable(true);
            SetMystery(mystery);
            SetBlockers(0, false, false);
            LinkPartner = null;
            KeyIncoming = false;
            HideLink();
        }

        /// <summary>Draws the yarn tie from this spool to its partner (call on the left spool of the pair).</summary>
        public void ShowLink(Spool partner)
        {
            if (_linkRope != null && partner != null)
            {
                _linkRope.Bind(transform, partner.transform);
            }
        }

        public void HideLink()
        {
            if (_linkRope != null)
            {
                _linkRope.Unbind();
            }
        }

        /// <summary>Puts the spool in ice / chains / a padlock (level data). All off = a normal spool.</summary>
        public void SetBlockers(int frozen, bool chained, bool locked)
        {
            FrozenLeft = Mathf.Max(0, frozen);
            IsChained = chained;
            IsLocked = locked;
            if (_blockers != null)
            {
                _blockers.Show(FrozenLeft, chained, locked);
            }
        }

        /// <summary>One cube was collected somewhere: the ice counts down. Returns true the moment it breaks.</summary>
        public bool Thaw()
        {
            if (FrozenLeft <= 0)
            {
                return false;
            }

            FrozenLeft--;
            if (_blockers != null)
            {
                _blockers.SetIceCount(FrozenLeft);
                if (FrozenLeft == 0)
                {
                    _blockers.BreakIce();
                }
            }

            return FrozenLeft == 0;
        }

        /// <summary>A neighbouring column gave up a spool: the chain snaps. Returns true if it was chained.</summary>
        public bool BreakChain()
        {
            if (!IsChained)
            {
                return false;
            }

            IsChained = false;
            if (_blockers != null)
            {
                _blockers.BreakChain();
            }

            return true;
        }

        /// <summary>A key reached this spool: the padlock opens.</summary>
        public void Unlock()
        {
            if (!IsLocked)
            {
                return;
            }

            IsLocked = false;
            KeyIncoming = false;
            if (_blockers != null)
            {
                _blockers.BreakLock();
            }
        }

        /// <summary>Waiting spools behind the front one keep their colour but turn a little see-through (shared material swap, no allocation).</summary>
        public void SetDimmed(bool value)
        {
            if (_isDimmed == value)
            {
                return;
            }

            _isDimmed = value;
            Material material = value ? _plasticFadeMaterial : _plasticMaterial;
            for (int i = 0; i < _colorRenderers.Length; i++)
            {
                _colorRenderers[i].sharedMaterial = material;
            }

            if (_countText != null)
            {
                _countText.alpha = value ? _dimTextAlpha : Opaque;
            }
        }

        public void SetTappable(bool value) => _tapCollider.enabled = value;

        public void SetPose(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>A cube was assigned: start winding (spin) if not already.</summary>
        public void ReserveOne()
        {
            Reserved++;
            if (_spinTween != null && _spinTween.IsActive())
            {
                return;
            }

            _spinTween = _spinRoot.DOLocalRotate(new Vector3(0f, FullTurn, 0f), _spinPeriod, RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear)
                .SetLoops(-1);
        }

        /// <summary>A cube's yarn is on: count down, grow the wound yarn, small punch (spam-safe).</summary>
        public void AddFilled(float punch, float punchDuration)
        {
            Filled++;
            RefreshFill();
            PlayPunch(punch, punchDuration);
        }

        /// <summary>The thread just landed on this spool: a small spam-safe punch so the player feels it hook on.</summary>
        public void PlayThreadHook(float punch, float duration) => PlayPunch(punch, duration);

        /// <summary>No cube to pull right now (or done): stop spinning.</summary>
        public void StopWinding()
        {
            _spinTween?.Kill();
            _spinTween = null;
        }

        public void MoveTo(Vector3 position, Quaternion rotation, float jumpPower, float duration, TweenCallback onDone)
        {
            ResetFeedback();
            _moveTween?.Kill();
            transform.rotation = rotation;
            _moveTween = jumpPower > 0f
                ? transform.DOJump(position, jumpPower, 1, duration).SetEase(Ease.OutQuad)
                : transform.DOMove(position, duration).SetEase(Ease.OutQuad);

            if (onDone != null)
            {
                _moveTween.OnComplete(onDone);
            }
        }

        /// <summary>
        /// Full spool: rests for a moment, swells a little, then lifts out of its socket and shrinks to nothing. onBurst
        /// fires while it is still shrinking (dots + sound come out of it), onDone when it is gone (the slot frees).
        /// </summary>
        public void PlayPop(float holdDelay, float duration, TweenCallback onBurst, TweenCallback onDone)
        {
            ResetFeedback();
            _moveTween?.Kill();
            StopWinding();
            float swell = duration * _popSwellShare;
            float shrink = duration - swell;
            float shrinkStart = holdDelay + swell;
            _moveTween = DOTween.Sequence()
                .Insert(holdDelay, transform.DOScale(_baseScale * _popSwell, swell).SetEase(Ease.OutQuad))
                .Insert(shrinkStart, transform.DOScale(Vector3.zero, shrink).SetEase(Ease.InQuad))
                .Insert(shrinkStart, transform.DOMove(transform.position + (Vector3.up * _popRise), shrink).SetEase(Ease.OutQuad))
                .InsertCallback(shrinkStart + (shrink * _popBurstAt), onBurst)
                .OnComplete(onDone);
        }

        /// <summary>"Rack is full" shake. Kills the old one and resets first so spam never drifts the spool.</summary>
        public void PlayDenied(float strength, float duration)
        {
            if (_moveTween != null && _moveTween.IsActive())
            {
                return;
            }

            Vector3 basePosition = transform.position;
            ResetFeedback();
            transform.position = basePosition;
            _feedbackTween = transform.DOShakePosition(duration, strength, 20, 0f)
                .OnKill(() => transform.position = basePosition);
        }

        public void KillTweens()
        {
            _moveTween?.Kill();
            _feedbackTween?.Kill();
            _moveTween = null;
            _feedbackTween = null;
            StopWinding();
            ResetCoilTween();
        }

        private void PlayPunch(float punch, float duration)
        {
            ResetFeedback();
            _feedbackTween = transform.DOPunchScale(_baseScale * punch, duration, 6, 0.5f);
        }

        private void ResetFeedback()
        {
            _feedbackTween?.Kill();
            _feedbackTween = null;
            transform.localScale = _baseScale;
        }

        /// <summary>Badge shows cubes still to pull (text only touched when the number changes); coils show one by one.</summary>
        private void RefreshFill()
        {
            RefreshCoils();
            int remaining = Remaining;
            if (_countText != null && remaining != _shownCount)
            {
                _shownCount = remaining;
                _countText.SetText("{0}", remaining);
            }
        }

        /// <summary>Coil k shows once its share of cubes has started landing; the thread moves to the coil being wound.</summary>
        private void RefreshCoils()
        {
            int coilCount = _coils.Length;
            if (coilCount == 0 || Capacity <= 0)
            {
                return;
            }

            int visible = Mathf.Min(coilCount, Mathf.CeilToInt((float)Filled * coilCount / Capacity));
            if (visible != _shownCoils)
            {
                bool grew = _shownCoils >= 0 && visible > _shownCoils;
                for (int i = 0; i < coilCount; i++)
                {
                    _coils[i].enabled = i < visible;
                }

                _shownCoils = visible;
                if (grew)
                {
                    PlayCoilAppear(_coils[visible - 1].transform);
                }
            }

            int active = Mathf.Clamp(Filled * coilCount / Capacity, 0, coilCount - 1);
            if (active != _pullCoil)
            {
                _pullCoil = active;
                float y = _spinRoot.localPosition.y + _coils[active].transform.localPosition.y;
                _pullPoint.SetLocalPositionAndRotation(new Vector3(0f, y, 0f), Quaternion.identity);
            }
        }

        /// <summary>The new coil starts wide and pulls in tight (spam-safe: the previous one snaps to its rest size first).</summary>
        private void PlayCoilAppear(Transform coil)
        {
            ResetCoilTween();
            _animatingCoil = coil;
            coil.localScale = new Vector3(_coilAppearScale, 1f, _coilAppearScale);
            _coilTween = coil.DOScale(Vector3.one, _coilAppearDuration).SetEase(Ease.OutQuad);
        }

        private void ResetCoilTween()
        {
            _coilTween?.Kill();
            _coilTween = null;
            if (_animatingCoil != null)
            {
                _animatingCoil.localScale = Vector3.one;
                _animatingCoil = null;
            }
        }
    }
}

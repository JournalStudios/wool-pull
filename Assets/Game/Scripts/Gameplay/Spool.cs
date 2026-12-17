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
    /// time through a single thread and ROLLS the yarn onto itself (SpoolWinding: one spiral strand, first turn right under
    /// the top disc). Leaves when the count hits zero.
    /// </summary>
    public sealed partial class Spool : MonoBehaviour
    {
        [Header("Parts")]
        [Tooltip("The yarn spiral and the spool's roll while it fills (only around its own Y axis).")]
        [SerializeField] private SpoolWinding _winding;

        [Tooltip("Renderers that get the spool colour's glossy plastic material (flanges / badge disc).")]
        [SerializeField] private Renderer[] _colorRenderers;

        [Tooltip("Spool axis point at the height of the yarn's end (moved by SpoolWinding). The thread touches the yarn there, on the side it comes from.")]
        [SerializeField] private Transform _pullPoint;

        [Tooltip("Collider used for taps. Disabled while the spool is not in the tray.")]
        [SerializeField] private Collider _tapCollider;

        [Header("Mystery")]
        [Tooltip("Silver '?' cloth shown over mystery spools until they reach the front of their column (child of the spool root). Empty = this spool can't be a mystery.")]
        [SerializeField] private MysteryCover _mysteryCover;

        [Tooltip("Scale punch on the spool the moment its mystery cover flies off or its ice breaks (the reveal pop).")]
        [SerializeField, Min(0f)] private float _revealPunch = 0.15f;

        [Tooltip("Seconds the reveal punch lasts.")]
        [SerializeField, Min(0.01f)] private float _revealPunchDuration = 0.25f;

        [Header("Blockers")]
        [Tooltip("Ice / chain / padlock visuals for frozen, chained and locked spools (child of the spool root).")]
        [SerializeField] private SpoolBlockers _blockers;

        [Tooltip("Twine from this spool's bow to its linked partner's (only the left spool of a pair draws it).")]
        [SerializeField] private LinkRope _linkRope;

        [Tooltip("Rope wrapped round the waist that the long rope is tied to (shown only while linked).")]
        [SerializeField] private LinkWrap _linkWrap;

        [Header("Badge")]
        [Tooltip("Count label lying on the top disc. Child of the spool root (not the spinning part), so it tilts with the spool but never spins. Move / rotate / resize it in the Spool prefab.")]
        [SerializeField] private TMP_Text _countText;

        [Header("Pick choice")]
        [Tooltip("Halo behind the spool while the Pick power-up lets the player choose it.")]
        [SerializeField] private PickGlow _pickGlow;

        [Tooltip("Scale of the spool at the top of its Pick flight (it comes closer to the player).")]
        [SerializeField, Min(1f)] private float _flyScale = 1.2f;

        [Tooltip("Degrees the spool somersaults (around its own X axis) during its Pick flight. 0 = none (the developer's choice: it flies on wings instead).")]
        [SerializeField] private float _flyFlip;

        [Tooltip("Wings that pop out and beat while the spool flies to the rack with the Pick power-up.")]
        [SerializeField] private PickWings _wings;

        [Tooltip("Degrees the spool rocks left and right while it flies on its wings.")]
        [SerializeField, Min(0f)] private float _flyRock = 9f;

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

        private const float Opaque = 1f;
        private const float Half = 0.5f;

        private Material _plasticMaterial;
        private Material _plasticFadeMaterial;
        private Tween _moveTween;
        private Tween _feedbackTween;
        private Vector3 _baseScale;
        private int _shownCount = -1;
        private bool _isDimmed;
        private ThreadLine _thread;
        private TweenCallback _onRevealStart;
        private Action _onIceBurst;
        private Action<Spool> _onThawed;
        private bool _inIce;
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

        /// <summary>The spool's single thread while it is pulling. Runtime state.</summary>
        public ThreadLine Thread
        {
            get => _thread;
            set
            {
                _thread = value;
                _winding.SetThread(value);
            }
        }

        /// <summary>Where the last pulled cube was, so the next pull continues next to it. Runtime state.</summary>
        public Vector3 LastPullPosition { get; set; }

        public bool HasLastPull { get; set; }
        public Transform PullPoint => _pullPoint;
        public bool HasFreeCapacity => Reserved < Capacity;
        public bool IsPulling => Reserved > Filled;
        public bool IsComplete => Filled >= Capacity;
        public int Remaining => Capacity - Filled;

        /// <summary>Spools still to be sent to the rack before the ice breaks (0 = not frozen). Runtime state.</summary>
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
            _onIceBurst = HandleIceBurst;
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
            value &= !_inIce; // inside the ice nothing of the spool shows: no colour, no count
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
        public void RevealMystery(float delay, Action<Spool> onRevealed, bool leaveClothBehind = false)
        {
            if (!IsMystery)
            {
                return;
            }

            _onRevealed = onRevealed;
            _mysteryCover.Reveal(delay, _onRevealStart, leaveClothBehind);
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

            _plasticMaterial = plasticMaterial;
            _plasticFadeMaterial = plasticFadeMaterial != null ? plasticFadeMaterial : plasticMaterial;
            _winding.ResetYarn(count, woundMaterial);

            _isDimmed = true;
            SetDimmed(false);
            _shownCount = -1;
            RefreshBadge();
            SetTappable(true);
            SetMystery(mystery);
            SetBlockers(0, false, false);
            LinkPartner = null;
            KeyIncoming = false;
            HideLink();
            ResetExtras();
        }

        /// <summary>Rope round both waists and the long rope between them (call on the left spool of the pair).</summary>
        public void ShowLink(Spool partner)
        {
            if (_linkRope == null || _linkWrap == null || partner == null || partner._linkWrap == null)
            {
                return;
            }

            _linkWrap.Show(true);
            partner._linkWrap.Show(false);
            _linkRope.Bind(_linkWrap, partner._linkWrap);
        }

        /// <summary>Rope gone at once (pool, level unloaded).</summary>
        public void HideLink()
        {
            if (_linkRope != null)
            {
                _linkRope.Unbind();
                if (_linkWrap != null)
                {
                    _linkWrap.Hide(false);
                }
            }
        }

        /// <summary>Both linked spools stand in the rack: their rope snaps and the wraps drop off.</summary>
        public void SnapLink()
        {
            RopeOfPair()?.Snap();
            if (LinkPartner != null)
            {
                LinkPartner.LinkPartner = null;
                LinkPartner = null;
            }
        }

        /// <summary>A linked spool can't go now: the rope jiggles.</summary>
        public void TugLink() => RopeOfPair()?.Tug();

        private LinkRope RopeOfPair()
        {
            if (LinkPartner == null || _linkRope == null)
            {
                return null;
            }

            return _linkRope.IsTied ? _linkRope : LinkPartner._linkRope;
        }

        /// <summary>Puts the spool in ice / chains / a padlock (level data). All off = a normal spool.</summary>
        public void SetBlockers(int frozen, bool chained, bool locked)
        {
            FrozenLeft = Mathf.Max(0, frozen);
            IsChained = chained;
            IsLocked = locked;
            _inIce = FrozenLeft > 0 && _blockers != null;
            SetBodyVisible(!IsMystery);
            if (_blockers != null)
            {
                _blockers.Show(FrozenLeft, chained, locked);
            }
        }

        /// <summary>A spool reached the rack: the ice counts down. Returns true the moment it breaks; onThawed fires a blink later, when the ice bursts and the spool appears.</summary>
        public bool Thaw(Action<Spool> onThawed)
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
                    _onThawed = onThawed;
                    _blockers.BreakIce(_onIceBurst);
                }
            }

            return FrozenLeft == 0;
        }

        private void HandleIceBurst()
        {
            _inIce = false;
            SetBodyVisible(!IsMystery);
            PlayPunch(_revealPunch, _revealPunchDuration);
            Action<Spool> thawed = _onThawed;
            _onThawed = null;
            thawed?.Invoke(this);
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

        /// <summary>A cube was assigned and unravels in cubeDuration seconds: keep rolling its yarn on.</summary>
        public void ReserveOne(float cubeDuration)
        {
            Reserved++;
            _winding.SetProgress(Filled, Reserved);
            _winding.Roll(cubeDuration);
        }

        /// <summary>A cube's yarn is on: count down + a tiny punch on top of the roll (spam-safe).</summary>
        public void AddFilled(float punch, float punchDuration)
        {
            Filled++;
            _winding.SetProgress(Filled, Reserved);
            RefreshBadge();
            PlayPunch(punch, punchDuration);
        }

        /// <summary>No cube to pull right now (or done): stop rolling.</summary>
        public void StopWinding() => _winding.Stop();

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

        /// <summary>Pick flight: swings up and toward the camera over the other spools on its wings (rocking a little), then drops into its socket.</summary>
        public void FlyTo(Vector3 position, Quaternion rotation, Vector3 arc, float duration, TweenCallback onDone)
        {
            ResetFeedback();
            _moveTween?.Kill();
            transform.rotation = rotation;
            if (_wings != null)
            {
                _wings.Fly(duration);
            }

            Vector3 top = Vector3.Lerp(transform.position, position, Half) + arc;
            _moveTween = DOTween.Sequence()
                .Append(transform.DOPath(new[] { top, position }, duration, PathType.CatmullRom).SetEase(Ease.InOutSine))
                .Insert(0f, transform.DOLocalRotate(new Vector3(_flyFlip, 0f, 0f), duration, RotateMode.LocalAxisAdd).SetEase(Ease.InOutSine))
                .Insert(0f, transform.DOPunchRotation(new Vector3(0f, 0f, _flyRock), duration, 3, 0.8f))
                .Insert(0f, transform.DOScale(_baseScale * _flyScale, duration * Half).SetEase(Ease.OutQuad))
                .Insert(duration * Half, transform.DOScale(_baseScale, duration * Half).SetEase(Ease.InQuad))
                .OnComplete(onDone);
        }

        /// <summary>Pick choice: a breathing halo behind the spool says "tap me" (works while the game is paused).</summary>
        public void SetPickGlow(bool on)
        {
            if (_pickGlow != null)
            {
                _pickGlow.Show(on);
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
            _feedbackTween = transform.DOShakePosition(duration, strength, 20, 0f).SetUpdate(true)
                .OnKill(() => transform.position = basePosition);
        }

        public void KillTweens()
        {
            _moveTween?.Kill();
            _feedbackTween?.Kill();
            _moveTween = null;
            _feedbackTween = null;
            StopWinding();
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

        /// <summary>Badge shows cubes still to pull (text only touched when the number changes).</summary>
        private void RefreshBadge()
        {
            int remaining = Remaining;
            if (_countText != null && remaining != _shownCount)
            {
                _shownCount = remaining;
                _countText.SetText("{0}", remaining);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using DG.Tweening;
using ThreadPuzzle.Pooling;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>Why a level failed (the fail screen shows a different line for each).</summary>
    public enum FailReason
    {
        RackFull,
        Stuck,
        Rush
    }

    /// <summary>
    /// Special spools and cubes: taps on frozen / chained / locked spools are refused, linked pairs go to the rack
    /// together (their rope snaps once both are there), taking a spool snaps chains next to it, every spool that reaches the rack counts the ice down, key cubes fly a key to a locked spool,
    /// hidden cubes show their colour when a neighbour leaves. Also the QA tap suggestion.
    /// </summary>
    public sealed partial class GameplayController
    {
        private const int KeyPrewarm = 2;
        private const int PairSlots = 2;

        [Header("Features")]
        [Tooltip("Gold key that flies from a pulled key cube to the locked spool it opens (pooled).")]
        [SerializeField] private KeyFlyer _keyFlyerPrefab;

        private readonly List<KeyFlyer> _keyFlights = new();
        private float _waitingTime;
        private ComponentPool<KeyFlyer> _keyPool;
        private Action<Spool> _onBlockerCleared;
        private Action<Spool> _onIceBurst;
        private Action<Spool> _onIceChipped;
        private Action<KeyFlyer> _onKeyArrived;
        private Action<Spool> _onSpoolAtFront;
        private Action<Spool> _onSpoolAlreadyAtFront;
        private Action<KeyFlyer> _onKeyLaunched;
        private Action<Spool> _onRushTick;
        private TweenCallback _autoSendNext;
        private TweenCallback _failRush;
        private Tween _autoSend;
        private Tween _rushFail;
        private ComponentPool<YarnBasket> _basketPool;
        private bool _playerTapped;

        [Tooltip("Yarn basket of a basket column (pooled). Empty = basket columns show all their spools.")]
        [SerializeField] private YarnBasket _basketPrefab;

        /// <summary>Why the level failed last (the fail screen says it).</summary>
        public FailReason LastFailReason { get; private set; }

        /// <summary>A Rush spool's clock lost a move (it is still in the tray).</summary>
        public event Action<Spool> RushTicked;

        /// <summary>A Rush spool's clock hit 0: the level fails in a moment.</summary>
        public event Action RushRanOut;

        /// <summary>A bomb spool went off (the level fails with it).</summary>
        public event Action BombExploded;

        /// <summary>A key turned in its padlock: the spool is free.</summary>
        public event Action<Spool> LockOpened;

        /// <summary>A key left its spool and flies to a padlock.</summary>
        public event Action<Spool> KeySent;

        /// <summary>A spool's ice / chain / lock just broke (it can be tapped now).</summary>
        public event Action<Spool> BlockerCleared;

        /// <summary>A frozen spool's number dropped but the ice still holds (chips flew off it).</summary>
        public event Action<Spool> IceChipped;

        /// <summary>A frozen spool's ice just burst.</summary>
        public event Action<Spool> IceBroken;

        /// <summary>A linked pair was sent to the rack (the spool tapped).</summary>
        public event Action<Spool> LinkedPicked;

        /// <summary>A hidden cube showed its real colour.</summary>
        public event Action<YarnCube> CubeRevealed;

        /// <summary>Tray / figure access for the tutorial pointer.</summary>
        public Spool FindTraySpool(TrayFeature feature) => _tray.FindFirst(feature);

        public Spool FindChainBreaker() => _tray.FindChainBreaker(_rack.SlotCount - _rack.Occupied);

        public YarnCube FindKeyCube() => _figure.FindKeyCube();

        public YarnCube FindHiddenCube() => _figure.FindHiddenCube();

        private void InitFeatures()
        {
            _onBlockerCleared = OnBlockerCleared;
            _onIceBurst = OnIceBurst;
            _onIceChipped = OnIceChipped;
            _onKeyArrived = OnKeyArrived;
            _onSpoolAtFront = OnSpoolAtFront;
            _onSpoolAlreadyAtFront = OnSpoolAlreadyAtFront;
            _onRushTick = OnRushTick;
            _autoSendNext = AutoSendNext;
            _failRush = FailRush;
            if (_basketPrefab != null)
            {
                _basketPool = new ComponentPool<YarnBasket>(_basketPrefab, _poolRoot, 1);
                _tray.SetBasketPool(_basketPool);
            }
            if (_keyFlyerPrefab != null)
            {
                _keyPool = new ComponentPool<KeyFlyer>(_keyFlyerPrefab, _poolRoot, KeyPrewarm);
            }

            _figure.CubeRevealed += OnCubeRevealed;
        }

        /// <summary>Player tapped a tray spool: refused while blocked, linked pairs go together (need 2 free slots).</summary>
        /// <summary>
        /// While set, a spool tap goes here instead of into the game (lives: no lives left = the level is locked and a tap
        /// opens the Out of Lives panel). Null = normal play.
        /// </summary>
        public Action<Spool> TapRedirect { get; set; }

        private void TryTapSpool(Spool spool)
        {
            if (TapRedirect != null && !IsPicking)
            {
                TapRedirect(spool);
                return;
            }

            if (IsPicking)
            {
                PickSpool(spool);
                return;
            }

            if (!IsPlaying || !_tray.IsFront(spool))
            {
                return;
            }

            int free = _rack.SlotCount - _rack.Occupied;
            if (!_tray.CanTake(spool, free) || _rack.FindFreeSlot() < 0)
            {
                Refuse(spool);
                return;
            }

            _playerTapped = true;
            Spool partner = spool.LinkPartner;
            if (partner == null)
            {
                TakeSpool(spool, false);
                return;
            }

            // The left one takes the left slot, so the pair never flies through each other.
            bool tappedLeft = spool.TrayColumn < partner.TrayColumn;
            TakeSpool(tappedLeft ? spool : partner, false);
            TakeSpool(tappedLeft ? partner : spool, false);
            LinkedPicked?.Invoke(spool);
        }

        private void Refuse(Spool spool)
        {
            spool.PlayDenied(_config.DeniedShakeStrength, _config.DeniedShakeDuration);
            spool.TugLink();
            TapRefused?.Invoke(spool);
        }

        /// <summary>Sends one spool to the first free rack slot (chains next to its column snap). flying = the Pick power-up's big arc.</summary>
        private void TakeSpool(Spool spool, bool flying)
        {
            int slot = _rack.FindFreeSlot();
            int column = spool.TrayColumn;
            _tray.Take(spool, _config.TrayShiftDuration, _config.MysteryRevealDelay, _onMysteryRevealed, flying, _onSpoolAtFront);
            spool.ClearRush();
            if (_tray.TickRush(_onRushTick) && _rushFail == null)
            {
                RushRanOut?.Invoke();
                _rushFail = DOVirtual.DelayedCall(_config.RushFailDelay, _failRush);
            }

            _rack.Place(slot, spool);
            spool.RackStamp = ++_rackStamp;
            spool.State = SpoolState.MovingToRack;
            spool.SetTappable(false);
            _outOfTray.Add(spool);
            _spoolsMoving++;
            Vector3 target = _rack.GetSlotPosition(slot);
            if (flying)
            {
                Sparkle(spool);
                spool.FlyTo(target, _rackSpoolRotation, _config.PickFlyArc, _config.PickFlyDuration, () =>
                {
                    Sparkle(spool);
                    OnSpoolArrived(spool);
                });
            }
            else
            {
                spool.MoveTo(target, _rackSpoolRotation, _config.SpoolJumpPower, _config.SpoolToSlotDuration, () => OnSpoolArrived(spool));
            }

            SpoolPicked?.Invoke(spool);
            _tray.BreakChainsNear(column, _onBlockerCleared);
        }

        /// <summary>Gold sparkles where a picked spool takes off and where it lands.</summary>
        private void Sparkle(Spool spool)
        {
            if (_fx != null)
            {
                _fx.PickSparkle(spool.transform.position);
            }
        }

        private void OnBlockerCleared(Spool spool) => BlockerCleared?.Invoke(spool);

        private void OnIceBurst(Spool spool)
        {
            if (_fx != null)
            {
                _fx.IceBroken(spool.transform.position);
            }

            IceBroken?.Invoke(spool);
        }

        private void OnIceChipped(Spool spool)
        {
            if (_fx != null)
            {
                _fx.IceChipped(spool.transform.position);
            }

            IceChipped?.Invoke(spool);
        }

        private void OnCubeRevealed(YarnCube cube)
        {
            CubeRevealed?.Invoke(cube);
            AssignPulls();
        }

        /// <summary>A key cube started unravelling: its key flies to the front-most locked spool.</summary>
        private void SendKey(YarnCube cube)
        {
            cube.SetKey(false);
            Spool target = _tray.FindLockedForKey();
            if (target == null || _keyPool == null)
            {
                return;
            }

            target.KeyIncoming = true;
            KeyFlyer flyer = _keyPool.Get(_poolRoot);
            _keyFlights.Add(flyer);
            flyer.Fly(cube.transform.position, target, 0f, _onKeyArrived);
        }

        private void OnKeyArrived(KeyFlyer flyer)
        {
            Spool target = flyer.Target;
            _keyFlights.Remove(flyer);
            flyer.Stop();
            _keyPool.Release(flyer);
            if (target != null && target.IsLocked)
            {
                target.Unlock();
                BlockerCleared?.Invoke(target);
                LockOpened?.Invoke(target);
            }

            Evaluate();
        }

        /// <summary>QA: nothing is moving, pulling, popping or flying right now.</summary>
        public bool IsSettled => _pullsInFlight == 0 && _spoolsMoving == 0 && _spoolsPopping == 0 && _keyFlights.Count == 0 && _autoSend == null;

        /// <summary>QA: taps the front spool of a tray column like the player would. False when that column is empty.</summary>
        public bool TapColumn(int column)
        {
            Spool front = _tray.GetFront(column);
            if (front == null)
            {
                return false;
            }

            TryTapSpool(front);
            return true;
        }

        /// <summary>Level start (tray is built): nothing was tapped yet; a key spool that already stands in front sends its key.</summary>
        private void BeginFeatures()
        {
            _playerTapped = false;
            LastFailReason = FailReason.RackFull;
            _tray.NotifyFronts(_onSpoolAlreadyAtFront);
        }

        /// <summary>A spool moved to the front of its column: if it carries a key, the key flies to the front-most padlock
        /// once the spool has slid into place (the key rides along on the spool until then).</summary>
        private void OnSpoolAtFront(Spool spool) => SendSpoolKey(spool, _config.TrayShiftDuration + _config.KeyDelay);

        /// <summary>Level start: a key spool that already stands in front sends its key after the usual short wait.</summary>
        private void OnSpoolAlreadyAtFront(Spool spool) => SendSpoolKey(spool, _config.KeyDelay);

        private void SendSpoolKey(Spool spool, float wait)
        {
            if (!spool.HasKey)
            {
                return;
            }

            Spool target = _tray.FindLockedForKey();
            if (target == null || _keyPool == null)
            {
                return; // no lock left: the key simply stays on its spool
            }

            spool.ReleaseKey();
            target.KeyIncoming = true;
            KeyFlyer flyer = _keyPool.Get(_poolRoot);
            _keyFlights.Add(flyer);
            _onKeyLaunched ??= OnKeyLaunched;
            flyer.FlyFrom(spool, target, wait, _onKeyLaunched, _onKeyArrived);
        }

        private void OnKeyLaunched(KeyFlyer flyer) => KeySent?.Invoke(flyer.Source);

        private void OnRushTick(Spool spool) => RushTicked?.Invoke(spool);

        /// <summary>The bomb at 0 has rattled long enough: it goes off (flash, dots, it is gone) and the level fails.</summary>
        private void FailRush()
        {
            _rushFail = null;
            Spool bomb = IsPlaying ? _tray.FindExpiredRush() : null;
            if (bomb == null)
            {
                return;
            }

            if (_fx != null)
            {
                _fx.BombBlast(bomb.transform.position);
            }

            bomb.BlowRush();
            BombExploded?.Invoke();
            Fail(FailReason.Rush);
        }

        /// <summary>
        /// The last spools need no thinking: once the player has made a move and the tray holds no more spools than the
        /// rack has free slots, they go by themselves, one after the other.
        /// </summary>
        private void TryAutoSend()
        {
            if (_autoSend == null && _playerTapped && _level != null && _level.AutoSendLast && !IsPicking && _tray.Remaining > 0 && _tray.Remaining <= _rack.SlotCount - _rack.Occupied)
            {
                _autoSend = DOVirtual.DelayedCall(_config.AutoSendStep, _autoSendNext);
            }
        }

        private void AutoSendNext()
        {
            _autoSend = null;
            int free = _rack.SlotCount - _rack.Occupied;
            if (!IsPlaying || IsPicking || _tray.Remaining == 0 || _tray.Remaining > free)
            {
                return;
            }

            Spool next = _tray.FindTakeable(free);
            if (next != null)
            {
                TryTapSpool(next);
                TryAutoSend();
            }
        }

        private void StopKeyFlights()
        {
            _autoSend?.Kill();
            _autoSend = null;
            _rushFail?.Kill();
            _rushFail = null;
            for (int i = _keyFlights.Count - 1; i >= 0; i--)
            {
                _keyFlights[i].Stop();
                _keyPool?.Release(_keyFlights[i]);
            }

            _keyFlights.Clear();
        }

        /// <summary>
        /// Safety net: when racked spools have exposed cubes of their colour but none can be SEEN for a while (e.g. deep
        /// in a pit of a 3D shape), the nearest exposed one is pulled anyway, so the level never hangs.
        /// </summary>
        private void TickForcePull(float step)
        {
            if (_pullsInFlight > 0)
            {
                _waitingTime = 0f;
                return;
            }

            _waitingTime += step;
            if (_waitingTime < _config.ForcePullDelay)
            {
                return;
            }

            _waitingTime = 0f;
            for (int slot = 0; slot < _rack.SlotCount; slot++)
            {
                Spool spool = _rack.Get(slot);
                if (spool == null || spool.State != SpoolState.InRack || spool.IsPulling || !spool.HasFreeCapacity)
                {
                    continue;
                }

                Vector3 near = spool.HasLastPull ? spool.LastPullPosition : _viewTransform.position;
                if (TryTakeExposedFor(spool, near, out YarnCube cube))
                {
                    StartPull(spool, cube);
                    return;
                }
            }
        }

        /// <summary>Tutorial: the front spool to show the player - takeable now, its colour has cubes to pull, nearest the middle of the tray. Or null.</summary>
        public Spool FindCoachSpool()
        {
            if (!IsPlaying || _rack.IsFull)
            {
                return null;
            }

            int free = _rack.SlotCount - _rack.Occupied;
            float middle = (_tray.ColumnCount - 1) * 0.5f;
            float bestDistance = float.MaxValue;
            Spool best = null;
            for (int c = 0; c < _tray.ColumnCount; c++)
            {
                Spool front = _tray.GetFront(c);
                float distance = Mathf.Abs(c - middle);
                if (distance < bestDistance && _tray.CanTake(front, free) && HasExposedFor(front))
                {
                    bestDistance = distance;
                    best = front;
                }
            }

            return best;
        }

        /// <summary>QA helper: a front spool worth tapping (takeable now, its colour has cubes to pull), or null.</summary>
        public Spool SuggestTap()
        {
            if (!IsPlaying || _rack.IsFull)
            {
                return null;
            }

            int free = _rack.SlotCount - _rack.Occupied;
            Spool fallback = null;
            for (int c = 0; c < _tray.ColumnCount; c++)
            {
                Spool front = _tray.GetFront(c);
                if (!_tray.CanTake(front, free))
                {
                    continue;
                }

                if (HasExposedFor(front))
                {
                    return front;
                }

                if (fallback == null)
                {
                    fallback = front;
                }
            }

            return fallback;
        }
    }
}

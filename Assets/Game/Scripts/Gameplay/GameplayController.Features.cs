using System;
using System.Collections.Generic;
using ThreadPuzzle.Pooling;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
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
        private Action<KeyFlyer> _onKeyArrived;

        /// <summary>A spool's ice / chain / lock just broke (it can be tapped now).</summary>
        public event Action<Spool> BlockerCleared;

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
            _onKeyArrived = OnKeyArrived;
            if (_keyFlyerPrefab != null)
            {
                _keyPool = new ComponentPool<KeyFlyer>(_keyFlyerPrefab, _poolRoot, KeyPrewarm);
            }

            _figure.CubeRevealed += OnCubeRevealed;
        }

        /// <summary>Player tapped a tray spool: refused while blocked, linked pairs go together (need 2 free slots).</summary>
        private void TryTapSpool(Spool spool)
        {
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
            _tray.Take(spool, _config.TrayShiftDuration, _config.MysteryRevealDelay, _onMysteryRevealed);
            _rack.Place(slot, spool);
            spool.State = SpoolState.MovingToRack;
            spool.SetTappable(false);
            _outOfTray.Add(spool);
            _spoolsMoving++;
            Vector3 target = _rack.GetSlotPosition(slot);
            if (flying)
            {
                spool.FlyTo(target, _rackSpoolRotation, _config.PickFlyArc, _config.PickFlyDuration, () => OnSpoolArrived(spool));
            }
            else
            {
                spool.MoveTo(target, _rackSpoolRotation, _config.SpoolJumpPower, _config.SpoolToSlotDuration, () => OnSpoolArrived(spool));
            }

            SpoolPicked?.Invoke(spool);
            _tray.BreakChainsNear(column, _onBlockerCleared);
        }

        private void OnBlockerCleared(Spool spool) => BlockerCleared?.Invoke(spool);

        private void OnIceBurst(Spool spool)
        {
            if (_fx != null)
            {
                _fx.IceBroken(spool.transform.position);
            }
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
            flyer.Fly(cube.transform.position, target, _onKeyArrived);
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
            }

            Evaluate();
        }

        private void StopKeyFlights()
        {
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
                if (_figure.TryTakeExposed(spool.ColorIndex, near, _viewTransform.position, spool.PullPoint.position, out YarnCube cube))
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
                if (distance < bestDistance && _tray.CanTake(front, free) && _figure.HasExposed(front.ColorIndex))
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

                if (_figure.HasExposed(front.ColorIndex))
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

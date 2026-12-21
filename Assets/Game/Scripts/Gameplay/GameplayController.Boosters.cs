using System;
using DG.Tweening;
using ThreadPuzzle.Boosters;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Power-ups (kept apart from the core loop): +1 Slot and Shuffle (Pick is in GameplayController.Pick). Each returns how long it keeps the
    /// power-up buttons busy, or a negative number when it can't be used right now (nothing was spent).
    /// </summary>
    public sealed partial class GameplayController
    {
        private const float CannotUse = -1f;

        private TweenCallback _onSocketLanded;

        /// <summary>The new socket of an added rack slot touched down (sparkles are out; haptic hook).</summary>
        public event Action RackSlotLanded;

        /// <summary>The rack is as wide as the screen allows: +1 Slot can't add another.</summary>
        public bool IsRackAtMax => _rack.SlotCount >= _config.MaxBoosterRackSlots;

        /// <summary>A power-up was used (feedback listens: sound + haptic).</summary>
        public event Action<BoosterType> BoosterUsed;

        /// <summary>Does the power-up now. Returns busy seconds (buttons stay dimmed), or a negative value if it can't.</summary>
        public float TryUseBooster(BoosterType type)
        {
            if (!IsPlaying || _level == null)
            {
                return CannotUse;
            }

            float busy = type switch
            {
                BoosterType.ExtraSlot => UseExtraSlot(),
                BoosterType.Shuffle => UseShuffle(),
                _ => CannotUse
            };

            if (busy >= 0f)
            {
                BoosterUsed?.Invoke(type);
            }

            return busy;
        }

        /// <summary>+1 rack slot for this level (re-centres the rack), while under the screen-width cap.</summary>
        private float UseExtraSlot()
        {
            if (_rack.SlotCount >= _config.MaxBoosterRackSlots)
            {
                return CannotUse;
            }

            AddRackSlotAndRelayout();
            AssignPulls();
            Evaluate();
            return _config.RackRelayoutDuration;
        }

        /// <summary>
        /// Adds a rack slot: racked / incoming spools and their sockets slide to the re-centred places, the new socket
        /// drops in. Never past GameConfig Max Booster Rack Slots (screen width) - the +1 Slot power-up, the revive and the
        /// cheat all go through here. False = the rack is already full width, nothing changed.
        /// </summary>
        private bool AddRackSlotAndRelayout()
        {
            if (IsRackAtMax)
            {
                return false;
            }

            _rack.AddSlot();
            if (_rack.SlotCount >= _config.TightRackSlots)
            {
                _rack.SetSpacing(_config.TightRackSpacing); // 7 sockets only fit the screen a little closer together
            }

            LayoutSlotFrames(true);
            RackSlotAdded?.Invoke();
            for (int slot = 0; slot < _rack.SlotCount; slot++)
            {
                Spool spool = _rack.Get(slot);
                if (spool == null)
                {
                    continue;
                }

                Vector3 position = _rack.GetSlotPosition(slot);
                if (spool.State == SpoolState.InRack)
                {
                    spool.MoveTo(position, _rackSpoolRotation, 0f, _config.RackRelayoutDuration, null);
                }
                else if (spool.State == SpoolState.MovingToRack)
                {
                    spool.MoveTo(position, _rackSpoolRotation, 0f, _config.RackRelayoutDuration, () => OnSpoolArrived(spool));
                }
            }

            return true;
        }

        /// <summary>One socket under every rack slot. animate = sockets that exist slide over, new ones drop in from above.</summary>
        private void LayoutSlotFrames(bool animate = false)
        {
            int had = _activeFrames.Count;
            while (_activeFrames.Count < _rack.SlotCount)
            {
                _activeFrames.Add(_framePool.Get(_spoolRoot));
            }

            _onSocketLanded ??= OnSocketLanded;
            Quaternion rotation = _rackSpoolRotation;
            Vector3 offset = rotation * _slotFrameOffset;
            for (int i = 0; i < _activeFrames.Count; i++)
            {
                Vector3 position = _rack.GetSlotPosition(i) + offset;
                if (!_activeFrames[i].TryGetComponent(out RackSocket socket))
                {
                    _activeFrames[i].SetPositionAndRotation(position, rotation);
                }
                else if (!animate)
                {
                    socket.Place(position, rotation);
                }
                else if (i >= had)
                {
                    socket.DropIn(position, rotation, _onSocketLanded);
                }
                else
                {
                    socket.SlideTo(position, rotation, _config.RackRelayoutDuration);
                }
            }
        }

        private void OnSocketLanded()
        {
            if (_fx != null && _activeFrames.Count > 0)
            {
                _fx.SlotAdded(_activeFrames[_activeFrames.Count - 1].position);
            }

            RackSlotLanded?.Invoke();
        }

        /// <summary>Re-deals the tray spools into new places (mystery covers stay unless a spool lands at the front).</summary>
        private float UseShuffle() =>
            _tray.Shuffle(_config.BoosterJumpPower, _config.ShuffleDuration, _onMysteryRevealed) ? _config.ShuffleDuration : CannotUse;
    }
}

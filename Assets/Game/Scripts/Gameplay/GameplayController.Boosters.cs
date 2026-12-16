using System;
using ThreadPuzzle.Boosters;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Power-ups (kept apart from the core loop): +1 Slot and Shuffle (Pick is in GameplayController.Pick). Each returns how long it keeps the
    /// power-up buttons busy, or a negative number when it can't be used right now (nothing was spent).
    /// </summary>
    public sealed partial class GameplayController
    {
        private const float CannotUse = -1f;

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

        /// <summary>Re-deals the tray spools into new places (mystery covers stay unless a spool lands at the front).</summary>
        private float UseShuffle() =>
            _tray.Shuffle(_config.BoosterJumpPower, _config.ShuffleDuration, _onMysteryRevealed) ? _config.ShuffleDuration : CannotUse;
    }
}

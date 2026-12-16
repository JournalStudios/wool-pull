using System;
using ThreadPuzzle.Boosters;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Power-ups (kept apart from the core loop): +1 Slot, Undo and Shuffle. Each returns how long it keeps the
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
                BoosterType.Undo => UseUndo(),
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
        /// Sends the most recently picked racked spool that has not pulled anything yet back to the front of its tray
        /// column. A linked spool goes back together with its partner (only if the partner hasn't pulled either).
        /// </summary>
        private float UseUndo()
        {
            Spool spool = FindUndoSpool();
            if (spool == null)
            {
                return CannotUse;
            }

            Spool partner = spool.LinkPartner;
            SendBackToTray(spool);
            if (partner != null)
            {
                SendBackToTray(partner);
                Spool left = spool.HomeColumn < partner.HomeColumn ? spool : partner;
                left.ShowLink(left == spool ? partner : spool);
            }

            return _config.SpoolToSlotDuration;
        }

        private void SendBackToTray(Spool spool)
        {
            _rack.Free(spool.RackSlot);
            _outOfTray.Remove(spool);
            spool.StopWinding();
            spool.State = SpoolState.InTray;
            spool.SetTappable(true);
            _tray.PutBackFront(spool, spool.HomeColumn, _config.BoosterJumpPower, _config.SpoolToSlotDuration);
        }

        private Spool FindUndoSpool()
        {
            for (int i = _outOfTray.Count - 1; i >= 0; i--)
            {
                Spool spool = _outOfTray[i];
                if (IsUndoable(spool) && (spool.LinkPartner == null || IsUndoable(spool.LinkPartner)))
                {
                    return spool;
                }
            }

            return null;
        }

        private static bool IsUndoable(Spool spool) =>
            spool.State == SpoolState.InRack && spool.Reserved == 0 && spool.HomeColumn >= 0;

        /// <summary>Re-deals the tray spools into new places (mystery covers stay unless a spool lands at the front).</summary>
        private float UseShuffle() =>
            _tray.Shuffle(_config.BoosterJumpPower, _config.ShuffleDuration, _onMysteryRevealed) ? _config.ShuffleDuration : CannotUse;
    }
}

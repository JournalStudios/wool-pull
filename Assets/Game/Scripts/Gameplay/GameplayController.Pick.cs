using System;
using ThreadPuzzle.Boosters;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>Why a tapped spool can't be picked with the Pick power-up.</summary>
    public enum PickRefusal
    {
        Frozen,
        Chained,
        Locked,
        Linked
    }

    /// <summary>
    /// Pick power-up: the player chooses ANY tray spool, also one waiting at the back, and it flies to the rack. While
    /// choosing, taps go here instead of the normal "front spool" rule. Frozen, chained, locked and linked spools can't be
    /// picked (a covered mystery can: its cloth comes off as it takes off). Nothing is spent until a spool really flies.
    /// </summary>
    public sealed partial class GameplayController
    {
        /// <summary>A spool was picked and is flying to the rack (the power-up is spent now).</summary>
        public event Action<Spool> SpoolPickedByBooster;

        /// <summary>The player tapped a spool that can't be picked; choosing goes on.</summary>
        public event Action<PickRefusal> PickRefused;

        /// <summary>Choosing ended without a pick because the level ended or was reloaded.</summary>
        public event Action PickAborted;

        public bool IsPicking { get; private set; }

        /// <summary>Seconds the power-up buttons stay busy after a pick (the flight).</summary>
        public float PickBusySeconds => _config.PickFlyDuration;

        public bool IsRackFull => _rack.FindFreeSlot() < 0;

        /// <summary>World point right above the front tray row (the hint bubble points there).</summary>
        public Vector3 TrayTop => _tray.TopPoint(_config.PickHintLift);

        /// <summary>Starts choosing. False when nothing can be picked now (no free slot, or only blocked spools).</summary>
        public bool BeginPick()
        {
            if (!IsPlaying || _level == null || IsPicking || IsRackFull || !_tray.SetPickable(true))
            {
                return false;
            }

            IsPicking = true;
            // The game pauses while the player chooses: the tap colliders must be where the spools are seen.
            Physics.SyncTransforms();
            return true;
        }

        /// <summary>The player closed the choice without picking.</summary>
        public void CancelPick()
        {
            if (!IsPicking)
            {
                return;
            }

            IsPicking = false;
            _tray.SetPickable(false);
        }

        private void AbortPick()
        {
            if (IsPicking)
            {
                CancelPick();
                PickAborted?.Invoke();
            }
        }

        private void PickSpool(Spool spool)
        {
            if (spool.State != SpoolState.InTray)
            {
                return;
            }

            if (!SpoolTray.IsPickable(spool))
            {
                spool.PlayDenied(_config.DeniedShakeStrength, _config.DeniedShakeDuration);
                spool.TugLink();
                TapRefused?.Invoke(spool);
                PickRefused?.Invoke(RefusalOf(spool));
                return;
            }

            CancelPick();
            TakeSpool(spool, true);
            BoosterUsed?.Invoke(BoosterType.Pick);
            SpoolPickedByBooster?.Invoke(spool);
        }

        private static PickRefusal RefusalOf(Spool spool)
        {
            if (spool.FrozenLeft > 0)
            {
                return PickRefusal.Frozen;
            }

            if (spool.IsChained)
            {
                return PickRefusal.Chained;
            }

            return spool.IsLocked ? PickRefusal.Locked : PickRefusal.Linked;
        }
    }
}

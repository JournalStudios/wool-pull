using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>What the next Fail-screen revive gives.</summary>
    public enum ReviveMode
    {
        /// <summary>One more rack slot (while the rack is narrower than the screen).</summary>
        AddSlot,

        /// <summary>The rack is full width: the newest racked spools that still need cubes go back to the tray.</summary>
        MakeRoom
    }

    /// <summary>
    /// Fail-screen revive (economy design approved 2026-12-18): offered every time (GameConfig Max Revives Per Level),
    /// its price climbs per revive in the level (EconomyConfig). +1 rack slot while the rack is below Max Booster Rack
    /// Slots, then MAKE ROOM: up to Revive Send Back Count racked spools that still need cubes, newest first, hop back to
    /// the back of the tray with their remaining count. No eligible spool = no MAKE ROOM offered.
    /// </summary>
    public sealed partial class GameplayController
    {
        private readonly List<Spool> _sendBack = new();
        private int _revivesUsed;
        private int _rackStamp;

        /// <summary>True on a failed level that can be revived now.</summary>
        public bool CanRevive => _hasFailed && _level != null && _revivesUsed < _config.MaxRevivesPerLevel
                                 && (NextReviveMode == ReviveMode.AddSlot || CountSendBack() > 0);

        /// <summary>Revives already bought in this level (the next one costs more). Back to 0 on every level load / restart.</summary>
        public int RevivesUsed => _revivesUsed;

        /// <summary>What the next revive gives: a slot while the rack has room on screen, else MAKE ROOM.</summary>
        public ReviveMode NextReviveMode => IsRackAtMax ? ReviveMode.MakeRoom : ReviveMode.AddSlot;

        /// <summary>How many racked spools a MAKE ROOM revive would send back right now (the Fail screen shows '+N SPACE').</summary>
        public int SendBackCountNow => Mathf.Min(_config.ReviveSendBackCount, CountSendBack());

        /// <summary>A revive was given (mode). Analytics / feedback hook.</summary>
        public event Action<ReviveMode> Revived;

        /// <summary>Fail-screen revive: +1 rack slot or MAKE ROOM, then play goes on.</summary>
        public bool Revive()
        {
            if (!CanRevive)
            {
                return false;
            }

            ReviveMode mode = NextReviveMode;
            _revivesUsed++;
            _hasFailed = false;
            _tray.ReviveRush(_config.RushReviveMoves);
            if (mode == ReviveMode.AddSlot)
            {
                AddRackSlotAndRelayout();
            }
            else
            {
                SendBack(_config.ReviveSendBackCount);
            }

            IsPlaying = true;
            AssignPulls();
            Evaluate();
            Revived?.Invoke(mode);
            return true;
        }

        /// <summary>Cheat / QA: fills the rack to full width, then fails the level (the next revive is MAKE ROOM).</summary>
        public void CheatFailAtFullRack()
        {
            if (_level == null)
            {
                return;
            }

            while (AddRackSlotAndRelayout())
            {
            }

            ForceFail();
        }

        /// <summary>Cheat / QA: the next revive in this level costs one step more (as if one more was already bought).</summary>
        public void CheatBumpRevivePrice() => _revivesUsed++;

        /// <summary>A racked spool that MAKE ROOM may send back: resting in its socket, not full, not pulling.</summary>
        private static bool CanSendBack(Spool spool) =>
            spool != null && spool.State == SpoolState.InRack && !spool.IsComplete && !spool.IsPulling;

        private int CountSendBack()
        {
            int count = 0;
            for (int slot = 0; slot < _rack.SlotCount; slot++)
            {
                count += CanSendBack(_rack.Get(slot)) ? 1 : 0;
            }

            return count;
        }

        /// <summary>The newest 'count' sendable racked spools leave the rack and hop back to the tray.</summary>
        private void SendBack(int count)
        {
            _sendBack.Clear();
            for (int slot = 0; slot < _rack.SlotCount; slot++)
            {
                Spool spool = _rack.Get(slot);
                if (CanSendBack(spool))
                {
                    _sendBack.Add(spool);
                }
            }

            _sendBack.Sort(NewestFirst);
            if (_sendBack.Count == 0)
            {
                Debug.LogWarning("[GameplayController] MAKE ROOM: no racked spool can go back.");
                return;
            }

            for (int i = 0; i < _sendBack.Count && i < count; i++)
            {
                Spool spool = _sendBack[i];
                _rack.Free(spool.RackSlot);
                _outOfTray.Remove(spool);
                DetachThread(spool);
                _spoolsMoving++;
                _tray.ReturnToBack(spool, _config.BoosterJumpPower, _config.SendBackDuration, () => OnSentBack(spool)); // per revive, not per frame
            }

            _sendBack.Clear();
        }

        private static int NewestFirst(Spool a, Spool b) => b.RackStamp.CompareTo(a.RackStamp);

        /// <summary>A sent-back spool landed in the tray: tappable again (if it is a column's front, it is the one to tap).</summary>
        private void OnSentBack(Spool spool)
        {
            _spoolsMoving--;
            spool.SetTappable(true);
            AssignPulls();
            Evaluate();
        }
    }
}

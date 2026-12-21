using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>The limited row of slots spools sit in while they wind yarn. Model only; spools animate themselves.</summary>
    public sealed class SpoolRack
    {
        private const float Half = 0.5f;
        private const int NoSlot = -1;

        private Spool[] _slots = System.Array.Empty<Spool>();
        private Transform _anchor;
        private float _spacing;

        public int SlotCount { get; private set; }
        public int Occupied { get; private set; }
        public bool IsFull => Occupied >= SlotCount;

        public void Setup(Transform anchor, int slotCount, float spacing)
        {
            _anchor = anchor;
            _spacing = spacing;
            SlotCount = slotCount;
            if (_slots.Length < slotCount)
            {
                _slots = new Spool[slotCount];
            }

            Clear();
        }

        public Spool Get(int slot) => _slots[slot];

        /// <summary>Metres between slot centres (the rack closes up a little once it is very wide). Callers move racked spools.</summary>
        public void SetSpacing(float spacing) => _spacing = spacing;

        /// <summary>The racked spool whose thread this is, or null.</summary>
        public Spool FindByThread(ThreadLine thread)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (_slots[i] != null && _slots[i].Thread == thread)
                {
                    return _slots[i];
                }
            }

            return null;
        }

        /// <summary>Adds one slot (revive). Slot positions re-centre, so callers must move racked spools.</summary>
        public void AddSlot()
        {
            SlotCount++;
            if (_slots.Length < SlotCount)
            {
                System.Array.Resize(ref _slots, SlotCount);
            }
        }

        /// <summary>Leftmost free slot, or -1 when the rack is full.</summary>
        public int FindFreeSlot()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (_slots[i] == null)
                {
                    return i;
                }
            }

            return NoSlot;
        }

        public void Place(int slot, Spool spool)
        {
            _slots[slot] = spool;
            spool.RackSlot = slot;
            Occupied++;
        }

        public void Free(int slot)
        {
            if (slot < 0 || slot >= SlotCount || _slots[slot] == null)
            {
                return;
            }

            _slots[slot].RackSlot = NoSlot;
            _slots[slot] = null;
            Occupied--;
        }

        public Vector3 GetSlotPosition(int slot)
        {
            float x = (slot - ((SlotCount - 1) * Half)) * _spacing;
            return _anchor.TransformPoint(new Vector3(x, 0f, 0f));
        }

        public Quaternion Rotation => _anchor.rotation;

        public void Clear()
        {
            System.Array.Clear(_slots, 0, _slots.Length);
            Occupied = 0;
        }
    }
}

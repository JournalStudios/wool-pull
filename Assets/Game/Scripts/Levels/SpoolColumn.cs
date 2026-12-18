using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.Levels
{
    /// <summary>One spool in a tray column: its yarn colour and how many cubes it pulls (the number on its badge).</summary>
    [Serializable]
    public struct SpoolEntry
    {
        [Tooltip("YarnPalette colour index.")]
        [SerializeField] private int _color;

        [Tooltip("Cubes this spool pulls before it leaves. All spools of a colour must add up to that colour's cube count.")]
        [SerializeField, Min(1)] private int _count;

        [Tooltip("Mystery spool: hidden under a dark '?' cover (colour and count unknown) until it reaches the FRONT of its column, then the cover flies off. A mystery that starts at the front is shown at once.")]
        [SerializeField] private bool _mystery;

        [Tooltip("Frozen spool: stuck in ice until this many spools (any colour) have been sent to the rack, then the ice breaks. Must not be more than the spools that can be sent without it. 0 = not frozen.")]
        [SerializeField, Min(0)] private int _frozen;

        [Tooltip("Chained spool: can't be tapped until a spool is taken from a column right next to it (left or right), which breaks the chain.")]
        [SerializeField] private bool _chained;

        [Tooltip("Linked by a rope to another spool (see Link Offset): tapping either sends both to the rack. Both must be at the front of their columns, and it needs 2 free slots.")]
        [SerializeField] private bool _linkRight;

        [Tooltip("Where the linked partner is: X = columns to the right (1 or more), Y = rows further back (negative = further forward). 0, 0 = the next column, same row.")]
        [SerializeField] private Vector2Int _linkOffset;

        [Tooltip("Locked spool: opens when a KEY cube is pulled out of the figure (one key opens one lock, front-most lock first). Set the key cubes on the LevelHandler.")]
        [SerializeField] private bool _locked;

        [Tooltip("Key spool: carries a key. When it reaches the FRONT of its column the key flies to the front-most locked spool and opens it. Never put it behind the lock it must open.")]
        [SerializeField] private bool _key;

        [Tooltip("Double colour spool: cubes of the SECOND colour (Second Color) it also takes - the right half of the spool. 0 = a normal spool. The badge shows Count + this. Can be mystery, frozen or linked; never locked, a key, a bomb or in a basket.")]
        [SerializeField, Min(0)] private int _secondCount;

        [Tooltip("Double colour spool only: YarnPalette colour of its second half (must differ from Color).")]
        [SerializeField] private int _secondColor;

        [Tooltip("Rush spool: a clock with this many moves. It drops by 1 every time ANOTHER spool is sent to the rack; the spool must be sent before it hits 0 or the level fails. 0 = no clock.")]
        [SerializeField, Min(0)] private int _rush;

        public int Color => _color;
        public int Count => _count;
        public bool Mystery => _mystery;
        public int Frozen => _frozen;
        public bool Chained => _chained;
        public bool LinkRight => _linkRight;

        /// <summary>Columns to the right (x) and rows back (y) of the linked partner.</summary>
        public Vector2Int LinkOffset => _linkOffset.x > 0 ? _linkOffset : Vector2Int.right;

        public bool Locked => _locked;
        public bool Key => _key;
        public int Rush => _rush;

        /// <summary>A double colour spool takes SecondCount cubes of SecondColor as well.</summary>
        public bool IsDuo => _secondCount > 0;

        public int SecondColor => _secondColor;
        public int SecondCount => _secondCount;

        /// <summary>All cubes this spool pulls (both halves of a double colour spool).</summary>
        public int Total => _count + _secondCount;

        public SpoolEntry(int color, int count, bool mystery = false)
        {
            _color = color;
            _count = count;
            _mystery = mystery;
            _frozen = 0;
            _chained = false;
            _linkRight = false;
            _linkOffset = Vector2Int.zero;
            _locked = false;
            _key = false;
            _rush = 0;
            _secondCount = 0;
            _secondColor = 0;
        }
    }

    /// <summary>One tray column of spools. Index 0 is the FRONT spool (the only tappable one).</summary>
    [Serializable]
    public sealed class SpoolColumn
    {
        [Tooltip("Spools from front (0) to back.")]
        [SerializeField] private List<SpoolEntry> _spools = new();

        [Tooltip("Yarn basket: only the front spool shows; the ones behind it wait unseen in a basket (it shows how many) and hop out one by one. Keep special spools (mystery, frozen, linked, lock, key, rush) out of a basket column.")]
        [SerializeField] private bool _basket;

        public int Count => _spools.Count;

        public bool Basket => _basket;

        public SpoolEntry Get(int index) => _spools[index];

#if UNITY_EDITOR
        public List<SpoolEntry> EditorSpools => _spools;
#endif
    }
}

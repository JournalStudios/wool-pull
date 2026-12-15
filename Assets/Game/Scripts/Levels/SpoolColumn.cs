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

        public int Color => _color;
        public int Count => _count;

        public SpoolEntry(int color, int count)
        {
            _color = color;
            _count = count;
        }
    }

    /// <summary>One tray column of spools. Index 0 is the FRONT spool (the only tappable one).</summary>
    [Serializable]
    public sealed class SpoolColumn
    {
        [Tooltip("Spools from front (0) to back.")]
        [SerializeField] private List<SpoolEntry> _spools = new();

        public int Count => _spools.Count;

        public SpoolEntry Get(int index) => _spools[index];

#if UNITY_EDITOR
        public List<SpoolEntry> EditorSpools => _spools;
#endif
    }
}

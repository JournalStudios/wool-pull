using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.Boosters
{
    /// <summary>One power-up's data: what it is, its icon, when it unlocks and how many the player gets for free.</summary>
    [Serializable]
    public sealed class BoosterDef
    {
        [Tooltip("Which power-up this entry describes.")]
        [SerializeField] private BoosterType _type;

        [Tooltip("Short name (for logs / future popups).")]
        [SerializeField] private string _displayName = "Booster";

        [Tooltip("White icon drawn on the round button.")]
        [SerializeField] private Sprite _icon;

        [Tooltip("Level number where this power-up unlocks. Before it the button shows a lock + 'LVL N'.")]
        [SerializeField, Min(1)] private int _unlockLevel = 1;

        [Tooltip("How many the player gets for free the first time it unlocks (saved on the device).")]
        [SerializeField, Min(0)] private int _startCount = 3;

        public BoosterType Type => _type;
        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public int UnlockLevel => _unlockLevel;
        public int StartCount => _startCount;
    }

    /// <summary>All power-ups (ONE catalog drives the one button layout - add an entry, not a new button script).</summary>
    [CreateAssetMenu(fileName = "BoosterCatalog", menuName = "Thread Puzzle/Booster Catalog")]
    public sealed class BoosterCatalog : ScriptableObject
    {
        [Tooltip("Power-ups, top button first.")]
        [SerializeField] private List<BoosterDef> _boosters = new();

        public int Count => _boosters.Count;

        public BoosterDef Get(int index) => _boosters[index];
    }
}

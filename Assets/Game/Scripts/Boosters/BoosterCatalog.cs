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

        [Tooltip("Short name shown in the unlock message.")]
        [SerializeField] private string _displayName = "Booster";

        [Tooltip("White icon drawn on the round button.")]
        [SerializeField] private Sprite _icon;

        [Tooltip("Big picture of the same icon for panels (NEW BOOSTER!, buy). Empty = the small icon is used (looks soft when it is stretched).")]
        [SerializeField] private Sprite _picture;

        [Tooltip("Coins one buy costs.")]
        [SerializeField, Min(0)] private int _price = 100;

        [Tooltip("How many the player gets for that price.")]
        [SerializeField, Min(1)] private int _buyAmount = 1;

        [Tooltip("Level number where this power-up unlocks. Before it the button shows a lock + 'LVL N'.")]
        [SerializeField, Min(1)] private int _unlockLevel = 1;

        [Tooltip("How many the player gets for free the first time it unlocks (saved on the device).")]
        [SerializeField, Min(0)] private int _startCount = 3;

        [Tooltip("One or two short lines for the intro panel on the level where this power-up unlocks. Empty = no panel.")]
        [SerializeField, TextArea] private string _introText = "";

        public BoosterType Type => _type;
        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public Sprite Picture => _picture != null ? _picture : _icon;
        public int Price => _price;
        public int BuyAmount => _buyAmount;
        public int UnlockLevel => _unlockLevel;
        public int StartCount => _startCount;
        public string IntroText => _introText;
    }

    /// <summary>All power-ups (ONE catalog drives the one button layout - add an entry, not a new button script).</summary>
    [CreateAssetMenu(fileName = "BoosterCatalog", menuName = "Thread Puzzle/Booster Catalog")]
    public sealed class BoosterCatalog : ScriptableObject
    {
        [Tooltip("Power-ups in the order of the bottom bar, left button first.")]
        [SerializeField] private List<BoosterDef> _boosters = new();

        public int Count => _boosters.Count;

        public BoosterDef Get(int index) => _boosters[index];
    }
}

using UnityEngine;

namespace ThreadPuzzle.Economy
{
    /// <summary>
    /// The coin economy in one place: what a new player starts with and what a win pays. Power-up prices sit next to each
    /// power-up in the BoosterCatalog. Rule of thumb used for the numbers: about 4-5 normal wins buy one power-up, a hard
    /// win pays double and a super hard one triple, so beating a hard level earns back a helper that was spent on it.
    /// </summary>
    [CreateAssetMenu(fileName = "Economy", menuName = "Thread Puzzle/Economy")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [Tooltip("Coins a new player starts with (enough for one or two power-ups).")]
        [SerializeField, Min(0)] private int _startCoins = 150;

        [Tooltip("Coins for winning a level: normal, hard, super hard.")]
        [SerializeField] private int[] _winReward = { 20, 40, 60 };

        [Header("Revive (+1 slot on the Fail screen)")]
        [Tooltip("Coins for the first '+1 SLOT' revive in a level (Sand Truck's road-jam offer: 150).")]
        [SerializeField, Min(0)] private int _revivePrice = 150;

        [Tooltip("Coins added for every further revive in the same level (150, 250, 350 with 150 / 100). 0 = always the same.")]
        [SerializeField, Min(0)] private int _revivePriceStep = 100;

        public int StartCoins => _startCoins;

        /// <summary>Price of the next '+1 SLOT' revive when 'used' revives were already bought in this level.</summary>
        public int RevivePrice(int used) => _revivePrice + (_revivePriceStep * Mathf.Max(0, used));

        /// <summary>Coins for winning a level of this difficulty (0 normal, 1 hard, 2 super hard).</summary>
        public int WinReward(int difficulty) => _winReward.Length == 0 ? 0 : _winReward[Mathf.Clamp(difficulty, 0, _winReward.Length - 1)];
    }
}

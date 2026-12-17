using System;
using UnityEngine;

namespace ThreadPuzzle.Economy
{
    /// <summary>
    /// The player's coins (saved on the device as "coins"). One wallet sits on the UI root; whoever pays or rewards gets
    /// it wired in the Inspector. Raises Changed with the new amount.
    /// </summary>
    public sealed class CoinWallet : MonoBehaviour
    {
        private const string SaveKey = "coins";

        [Tooltip("Start amount and rewards.")]
        [SerializeField] private EconomyConfig _config;

        /// <summary>Raised with the new amount whenever it changes.</summary>
        public event Action<int> Changed;

        public int Coins => PlayerPrefs.GetInt(SaveKey, _config != null ? _config.StartCoins : 0);

        public void Add(int amount)
        {
            if (amount != 0)
            {
                Save(Mathf.Max(0, Coins + amount));
            }
        }

        /// <summary>Pays if there is enough. False = nothing was taken.</summary>
        public bool TrySpend(int amount)
        {
            int coins = Coins;
            if (amount > coins)
            {
                return false;
            }

            Save(coins - amount);
            return true;
        }

        private void Save(int coins)
        {
            PlayerPrefs.SetInt(SaveKey, coins);
            PlayerPrefs.Save();
            Changed?.Invoke(coins);
        }
    }
}

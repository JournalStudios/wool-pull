using UnityEngine;

namespace ThreadPuzzle.Boosters
{
    /// <summary>How many of each power-up the player owns, saved in PlayerPrefs ("booster_ExtraSlot" etc). A power-up that
    /// was never saved starts with its catalog Start Count.</summary>
    public sealed class BoosterInventory
    {
        private const string KeyPrefix = "booster_";

        public int GetCount(BoosterDef def) => PlayerPrefs.GetInt(Key(def.Type), def.StartCount);

        public void Consume(BoosterDef def)
        {
            int count = GetCount(def);
            if (count > 0)
            {
                Save(def.Type, count - 1);
            }
        }

        public void Add(BoosterDef def, int amount) => Save(def.Type, GetCount(def) + amount);

        private static void Save(BoosterType type, int count)
        {
            PlayerPrefs.SetInt(Key(type), count);
            PlayerPrefs.Save();
        }

        private static string Key(BoosterType type) => KeyPrefix + type;
    }
}

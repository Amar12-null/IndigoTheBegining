using System;
using System.Collections.Generic;
using UnityEngine;
using Indigo.Customers;
using Indigo.Progression;
using Indigo.Shop;

namespace Indigo.Game
{
    /// <summary>
    /// Progress between sessions (PlayerPrefs JSON): money, level/XP, upgrades and completed days.
    /// Saved at the end of every day; loaded once when the café scene starts.
    /// </summary>
    public static class SaveGame
    {
        const string Key = "indigo.save.v1";

        [Serializable]
        class Data
        {
            public int completedDays;
            public int balance, totalEarned, served, lost;
            public int level, xp, totalXp;
            public List<string> upgrades = new List<string>();
        }

        public static bool HasSave => PlayerPrefs.HasKey(Key);

        public static void Save(int completedDays)
        {
            var d = new Data
            {
                completedDays = completedDays,
                balance = MoneyManager.Balance,
                totalEarned = MoneyManager.TotalEarned,
                served = MoneyManager.CustomersServed,
                lost = MoneyManager.CustomersLost,
                level = PlayerProgression.Level,
                xp = PlayerProgression.CurrentXp,
                totalXp = PlayerProgression.TotalXp,
            };
            foreach (var id in Upgrades.Owned) d.upgrades.Add(id.ToString());
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
        }

        /// <summary>Restores the statics from the save. Returns the number of completed days (0 if none).</summary>
        public static int Load()
        {
            if (!HasSave) return 0;
            Data d;
            try { d = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key)); }
            catch (Exception e) { Debug.LogWarning("SaveGame: corrupt save ignored. " + e.Message); return 0; }
            if (d == null) return 0;

            MoneyManager.Restore(d.balance, d.totalEarned, d.served, d.lost);
            PlayerProgression.Restore(d.level, d.xp, d.totalXp);
            foreach (var s in d.upgrades)
                if (Enum.TryParse(s, out UpgradeId id)) Upgrades.SetOwned(id);
            return Mathf.Max(0, d.completedDays);
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}

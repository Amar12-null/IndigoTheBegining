using System;
using UnityEngine;
using Indigo.Customers;

namespace Indigo.Game
{
    public class DayManager : MonoBehaviour
    {
        public enum DayPhase { PreDay, Active, Ended }

        public static DayManager Instance { get; private set; }

        [Header("Day timing")]
        [Tooltip("Trajanje jednog radnog dana u sekundama.")]
        public float dayDuration = 180f;

        [Tooltip("Tipka kojom igrač otvara kafić (počinje dan) dok je dan u pripremi. Ne S: S je hod unazad.")]
        public KeyCode startKey = KeyCode.Return;

        [Header("Difficulty scaling")]
        [Tooltip("Bazna stopa spawnanja se dijeli sa ovim svakim danom (faster spawning).")]
        public float spawnRateGrowth = 1.15f;

        [Tooltip("Bazna patience za narudžbe se množi sa ovim svakim danom (manje strpljenja).")]
        public float patienceShrink = 0.92f;

        [Header("Spawner reference (optional)")]
        public CustomerSpawner spawner;

        public int CurrentDay { get; private set; } = 0;
        public DayPhase Phase { get; private set; } = DayPhase.PreDay;
        public float TimeRemaining { get; private set; }
        public float DayFraction => dayDuration > 0 ? Mathf.Clamp01(1f - TimeRemaining / dayDuration) : 0f;

        public int DayServed { get; private set; }
        public int DayLost { get; private set; }
        public int DayEarnedAtStart { get; private set; }

        public event Action<int> OnDayStarted;
        public event Action<DaySummary> OnDayEnded;
        public event Action<DayPhase> OnPhaseChanged;

        private float _baseMinInterval, _baseMaxInterval;

        /// <summary>Multiplier for customer patience on the current day (never below half).</summary>
        public float PatienceMultiplier => Mathf.Max(0.5f, Mathf.Pow(patienceShrink, Mathf.Max(0, CurrentDay - 1)));

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (spawner == null) spawner = FindAnyObjectByType<CustomerSpawner>();
            if (spawner != null)
            {
                _baseMinInterval = spawner.minSpawnInterval;
                _baseMaxInterval = spawner.maxSpawnInterval;
            }
            // Statics outlive scene loads: start clean, then continue from the save if there is one.
            MoneyManager.ResetSession();
            Indigo.Progression.PlayerProgression.ResetProgress();
            Indigo.Shop.Upgrades.ResetAll();
            OrderRegistry.Clear();
            CurrentDay = SaveGame.Load();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Set by the tutorial: while true the first day waits in PreDay (no clock, no random guests).</summary>
        public bool HoldPreDay { get; set; }

        void Update()
        {
            if (Indigo.UI.UIEvents.IsPaused) return;

            if (Phase == DayPhase.PreDay && HoldPreDay) return;

            // The player opens the café when ready (time to buy upgrades first)
            if (Phase == DayPhase.PreDay)
            {
                if (Input.GetKeyDown(startKey) || (startKey == KeyCode.Return && Input.GetKeyDown(KeyCode.KeypadEnter)))
                    StartNextDay();
                return;
            }

            if (Phase != DayPhase.Active) return;

            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f) EndDay();
        }

        public void StartNextDay()
        {
            CurrentDay += 1;
            TimeRemaining = dayDuration;
            DayServed = MoneyManager.CustomersServed;
            DayLost = MoneyManager.CustomersLost;
            DayEarnedAtStart = MoneyManager.TotalEarned;

            // Guests still walking out from yesterday must not carry over into the new day
            foreach (var c in FindObjectsByType<Customer>()) Destroy(c.gameObject);
            OrderRegistry.Clear();

            ApplyDifficulty(CurrentDay);

            SetPhase(DayPhase.Active);
            OnDayStarted?.Invoke(CurrentDay);
        }

        void ApplyDifficulty(int day)
        {
            if (spawner == null) return;
            // From the base values, not the previous day's, so growth stays k^(day-1) instead of compounding.
            float k = Mathf.Pow(spawnRateGrowth, day - 1);
            spawner.minSpawnInterval = Mathf.Max(1.5f, _baseMinInterval / k);
            spawner.maxSpawnInterval = Mathf.Max(3f,   _baseMaxInterval / k);
        }

        void EndDay()
        {
            TimeRemaining = 0f;
            SetPhase(DayPhase.Ended);
            foreach (var c in FindObjectsByType<Customer>()) c.LeaveCalmly(); // closing time

            int dayServed = MoneyManager.CustomersServed - DayServed;
            int dayLost   = MoneyManager.CustomersLost - DayLost;
            int dayEarned = MoneyManager.TotalEarned - DayEarnedAtStart;

            var summary = new DaySummary
            {
                Day = CurrentDay,
                CustomersServed = dayServed,
                CustomersLost = dayLost,
                Earned = dayEarned,
                Rating = ComputeRating(dayServed, dayLost),
            };
            SaveGame.Save(CurrentDay);
            OnDayEnded?.Invoke(summary);
        }

        static string ComputeRating(int served, int lost)
        {
            if (served + lost == 0) return "—";
            float ratio = (float)served / (served + lost);
            if (ratio >= 0.95f) return "S";
            if (ratio >= 0.80f) return "A";
            if (ratio >= 0.60f) return "B";
            if (ratio >= 0.40f) return "C";
            return "D";
        }

        public void SetPhase(DayPhase p)
        {
            if (Phase == p) return;
            Phase = p;
            OnPhaseChanged?.Invoke(p);
        }

        public bool IsSpawningAllowed() => Phase == DayPhase.Active;
    }

    public struct DaySummary
    {
        public int Day;
        public int CustomersServed;
        public int CustomersLost;
        public int Earned;
        public string Rating;
    }
}

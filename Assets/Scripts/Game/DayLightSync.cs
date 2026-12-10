using UnityEngine;

namespace Indigo.Game
{
    /// <summary>
    /// Drives the Day-and-Night asset from the work day: morning when the day starts, sunset as the
    /// timer runs out, so the sky itself tells the player how much of the day is left.
    /// </summary>
    public class DayLightSync : MonoBehaviour
    {
        public DayAndNightControl dayNight;
        [Range(0f, 1f)] public float dayStartTime = 0.29f; // ~7:00
        [Range(0f, 1f)] public float dayEndTime = 0.76f;   // ~18:15, just after sunset

        void Start()
        {
            if (dayNight == null) dayNight = FindAnyObjectByType<DayAndNightControl>();
            if (dayNight != null) dayNight.timeMultiplier = 0f; // we own the clock now
        }

        void Update()
        {
            var dm = DayManager.Instance;
            if (dayNight == null || dm == null) return;
            if (dm.Phase == DayManager.DayPhase.PreDay) dayNight.currentTime = dayStartTime;
            else dayNight.currentTime = Mathf.Lerp(dayStartTime, dayEndTime, dm.DayFraction);
        }
    }
}

using UnityEngine;
using Indigo.Customers;

namespace Indigo.Progression
{
    public class XpBridge : MonoBehaviour
    {
        [Tooltip("Resetuje XP na 0 i level na 1 kad scena startuje.")]
        public bool resetOnStart = false; // DayManager resets/loads the session

        void OnEnable()
        {
            if (resetOnStart) PlayerProgression.ResetProgress();
            MoneyManager.OnTipReceived += HandleTip;
        }

        void OnDisable()
        {
            MoneyManager.OnTipReceived -= HandleTip;
        }

        void HandleTip(int _, Vector3 __, Satisfaction sat)
        {
            int xp = PlayerProgression.XpForSatisfaction(sat);
            PlayerProgression.AddXp(xp);
        }
    }
}

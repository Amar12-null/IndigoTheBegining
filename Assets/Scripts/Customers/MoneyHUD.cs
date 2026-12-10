using UnityEngine;
using UnityEngine.UI;
using Indigo.UI;

namespace Indigo.Customers
{
    public class MoneyHUD : MonoBehaviour
    {
        [Tooltip("Prefiks ispred iznosa (npr. '$', '€', 'KM ').")]
        public string currencyPrefix = "$";

        [Tooltip("Da li resetovati balance na 0 kad scena startuje.")]
        public bool resetOnStart = false; // DayManager resets/loads the session

        private RectTransform _panel;
        private Text _amountLabel;
        private Text _statsLabel;

        void Start()
        {
            if (resetOnStart) MoneyManager.ResetSession();
            BuildPanel();
            MoneyManager.OnBalanceChanged += HandleBalance;
            MoneyManager.OnTipReceived += HandleTip;
            MoneyManager.OnAngryLeave += HandleLost;
            Refresh();
        }

        void OnDestroy()
        {
            MoneyManager.OnBalanceChanged -= HandleBalance;
            MoneyManager.OnTipReceived -= HandleTip;
            MoneyManager.OnAngryLeave -= HandleLost;
        }

        void HandleLost(Vector3 _) { Refresh(); }

        void BuildPanel()
        {
            var canvas = FindHudParent();
            if (canvas == null)
            {
                Debug.LogWarning("MoneyHUD: HUD layer not found. Make sure GameUI is in the scene.");
                return;
            }

            var go = UIFactory.Panel("MoneyPanel", canvas, UITheme.Background, UITheme.RadiusCard);
            _panel = UIFactory.Place((RectTransform)go.transform, 1f, 1f,
                new Vector2(-UITheme.Margin, -UITheme.Margin), new Vector2(300, 64));
            UIFactory.AddDropShadow(_panel, new Vector2(0, -4), 0.35f, UITheme.RadiusCard + 4, 12f);

            var icon = UIFactory.Icon("Coin", _panel, UIIcons.Coin, UITheme.Accent, 30);
            UIFactory.Place(icon.rectTransform, 0f, 0.5f, new Vector2(UITheme.Pad, 0), new Vector2(30, 30));

            _amountLabel = UIFactory.Label("Amount", _panel, currencyPrefix + "0", UITheme.FontHeader, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            _amountLabel.font = UITheme.UIFontBold;
            UIFactory.Place(_amountLabel.rectTransform, 0f, 0.5f, new Vector2(UITheme.Pad + 42, 1), new Vector2(120, 40));

            _statsLabel = UIFactory.Label("Stats", _panel, "", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.MiddleRight);
            UIFactory.Place(_statsLabel.rectTransform, 1f, 0.5f, new Vector2(-UITheme.Pad, 0), new Vector2(120, 40));
        }

        Transform FindHudParent()
        {
            var gameUI = GameUI.Instance;
            if (gameUI == null) return null;
            return gameUI.transform.Find("GameUI_Canvas/HUD");
        }

        void HandleBalance(int _) { Refresh(); }

        void HandleTip(int amount, Vector3 _, Satisfaction __)
        {
            if (_panel == null) return;
            StartCoroutine(PunchScale());
        }

        System.Collections.IEnumerator PunchScale()
        {
            float t = 0f;
            const float dur = 0.22f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = t / dur;
                float s = 1f + Mathf.Sin(k * Mathf.PI) * 0.12f;
                _panel.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            _panel.localScale = Vector3.one;
        }

        void Refresh()
        {
            if (_amountLabel != null) _amountLabel.text = currencyPrefix + MoneyManager.Balance;
            if (_statsLabel != null)  _statsLabel.text  = MoneyManager.CustomersServed + " served\n" + MoneyManager.CustomersLost + " lost";
        }
    }
}

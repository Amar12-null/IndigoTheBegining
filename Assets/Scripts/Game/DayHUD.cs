using UnityEngine;
using UnityEngine.UI;
using Indigo.UI;

namespace Indigo.Game
{
    public class DayHUD : MonoBehaviour
    {
        private RectTransform _panel;
        private Text _dayLabel;
        private Text _timeLabel;
        private Image _timeFill;
        private RectTransform _timeFillRt;
        private float _trackWidth;
        private RectTransform _clockRt;

        /// <summary>Set while the tutorial holds the first day back; replaces the countdown text.</summary>
        public static string Override;

        void Start()
        {
            BuildPanel();
        }

        void BuildPanel()
        {
            var canvas = FindHudParent();
            if (canvas == null)
            {
                Debug.LogWarning("DayHUD: HUD layer not found.");
                return;
            }

            const float w = 320f, h = 64f;
            var go = UIFactory.Panel("DayPanel", canvas, UITheme.Background, UITheme.RadiusCard);
            _panel = UIFactory.Place((RectTransform)go.transform, 0.5f, 1f, new Vector2(0, -UITheme.Margin), new Vector2(w, h));
            UIFactory.AddDropShadow(_panel, new Vector2(0, -4), 0.35f, UITheme.RadiusCard + 4, 12f);

            _dayLabel = UIFactory.Label("Day", _panel, "Day 1", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            _dayLabel.font = UITheme.UIFontBold;
            UIFactory.Place(_dayLabel.rectTransform, 0f, 1f, new Vector2(UITheme.Pad, -8), new Vector2(150, 28));

            _timeLabel = UIFactory.Label("Time", _panel, "3:00", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleRight);
            _timeLabel.font = UITheme.UIFontBold;
            UIFactory.Place(_timeLabel.rectTransform, 1f, 1f, new Vector2(-UITheme.Pad, -8), new Vector2(150, 28));

            var clock = UIFactory.Icon("Clock", _panel, UIIcons.Clock, UITheme.TextSecondary, 20);
            _clockRt = UIFactory.Place(clock.rectTransform, 1f, 1f, new Vector2(-UITheme.Pad - 66, -12), new Vector2(20, 20));

            _trackWidth = w - 2 * UITheme.Pad;
            var track = UIFactory.Panel("TimeTrack", _panel, UITheme.PanelLight, 4);
            UIFactory.Place((RectTransform)track.transform, 0.5f, 0f, new Vector2(0, 14), new Vector2(_trackWidth, 8));

            var fill = UIFactory.Panel("TimeFill", track.transform, UITheme.Accent, 4);
            _timeFillRt = (RectTransform)fill.transform;
            _timeFillRt.anchorMin = new Vector2(0, 0);
            _timeFillRt.anchorMax = new Vector2(0, 1);
            _timeFillRt.pivot     = new Vector2(0, 0.5f);
            _timeFillRt.anchoredPosition = Vector2.zero;
            _timeFillRt.sizeDelta = new Vector2(_trackWidth, 0);
            _timeFill = fill.GetComponent<Image>();
        }

        Transform FindHudParent()
        {
            var gameUI = GameUI.Instance;
            if (gameUI == null) return null;
            return gameUI.transform.Find("GameUI_Canvas/HUD");
        }

        void Update()
        {
            var dm = DayManager.Instance;
            if (dm == null || _panel == null) return;

            int displayDay = Mathf.Max(1, dm.CurrentDay == 0 ? 1 : dm.CurrentDay);
            if (_dayLabel != null) _dayLabel.text = "Day " + displayDay;

            if (dm.Phase == DayManager.DayPhase.PreDay)
            {
                string key = dm.startKey == KeyCode.Return ? "Enter" : dm.startKey.ToString();
                if (_timeLabel != null) _timeLabel.text = Override ?? ("Press " + key + " to open");
                if (_clockRt != null) _clockRt.gameObject.SetActive(false);
                if (_timeFillRt != null) _timeFillRt.sizeDelta = new Vector2(_trackWidth, 0f);
                if (_timeFill != null) _timeFill.color = UITheme.Accent;
                return;
            }

            float t = Mathf.Max(0f, dm.TimeRemaining);
            int mins = Mathf.FloorToInt(t / 60f);
            int secs = Mathf.FloorToInt(t % 60f);
            if (_timeLabel != null) _timeLabel.text = $"{mins}:{secs:00}";
            if (_clockRt != null) _clockRt.gameObject.SetActive(true);

            float frac = 1f - dm.DayFraction;
            if (_timeFillRt != null) _timeFillRt.sizeDelta = new Vector2(_trackWidth * frac, 0f);
            if (_timeFill != null)
            {
                _timeFill.color = frac < 0.2f ? UITheme.Danger : (frac < 0.45f ? UITheme.Warning : UITheme.Accent);
            }
        }
    }
}

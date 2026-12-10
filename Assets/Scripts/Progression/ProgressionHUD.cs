using UnityEngine;
using UnityEngine.UI;
using Indigo.UI;

namespace Indigo.Progression
{
    public class ProgressionHUD : MonoBehaviour
    {
        private RectTransform _panel;
        private Text _levelLabel;
        private Text _xpLabel;
        private Image _xpFill;
        private RectTransform _xpFillRt;
        private float _trackWidth;

        void Start()
        {
            BuildPanel();
            PlayerProgression.OnXpGained += HandleXpGained;
            PlayerProgression.OnLevelUp += HandleLevelUp;
            Refresh();
        }

        void OnDestroy()
        {
            PlayerProgression.OnXpGained -= HandleXpGained;
            PlayerProgression.OnLevelUp -= HandleLevelUp;
        }

        void HandleXpGained(int _) { Refresh(); }
        void HandleLevelUp(int _) { Refresh(); }

        void BuildPanel()
        {
            var canvas = FindHudParent();
            if (canvas == null)
            {
                Debug.LogWarning("ProgressionHUD: HUD layer not found.");
                return;
            }

            var go = UIFactory.Panel("XpPanel", canvas, UITheme.Background, UITheme.RadiusCard);
            _panel = UIFactory.Place((RectTransform)go.transform, 1f, 1f,
                new Vector2(-UITheme.Margin, -UITheme.Margin - 64 - UITheme.Gap), new Vector2(300, 64));
            UIFactory.AddDropShadow(_panel, new Vector2(0, -4), 0.35f, UITheme.RadiusCard + 4, 12f);

            var icon = UIFactory.Icon("Star", _panel, UIIcons.Star, UITheme.Warning, 30);
            UIFactory.Place(icon.rectTransform, 0f, 0.5f, new Vector2(UITheme.Pad, 0), new Vector2(30, 30));

            _levelLabel = UIFactory.Label("Level", _panel, "Level 1", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            _levelLabel.font = UITheme.UIFontBold;
            UIFactory.Place(_levelLabel.rectTransform, 0f, 1f, new Vector2(UITheme.Pad + 42, -8), new Vector2(110, 28));

            _xpLabel = UIFactory.Label("XpText", _panel, "", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.MiddleRight);
            UIFactory.Place(_xpLabel.rectTransform, 1f, 1f, new Vector2(-UITheme.Pad, -8), new Vector2(120, 28));

            // Track spans from the label column to the right padding
            _trackWidth = 300f - (UITheme.Pad + 42) - UITheme.Pad;
            var track = UIFactory.Panel("XpTrack", _panel, UITheme.PanelLight, 4);
            UIFactory.Place((RectTransform)track.transform, 0f, 0f, new Vector2(UITheme.Pad + 42, 14), new Vector2(_trackWidth, 8));

            var fill = UIFactory.Panel("XpFill", track.transform, UITheme.Warning, 4);
            _xpFillRt = (RectTransform)fill.transform;
            _xpFillRt.anchorMin = new Vector2(0, 0);
            _xpFillRt.anchorMax = new Vector2(0, 1);
            _xpFillRt.pivot     = new Vector2(0, 0.5f);
            _xpFillRt.anchoredPosition = Vector2.zero;
            _xpFillRt.sizeDelta = new Vector2(0, 0);
            _xpFill = fill.GetComponent<Image>();
        }

        Transform FindHudParent()
        {
            var gameUI = GameUI.Instance;
            if (gameUI == null) return null;
            return gameUI.transform.Find("GameUI_Canvas/HUD");
        }

        void Refresh()
        {
            if (_levelLabel != null) _levelLabel.text = "Level " + PlayerProgression.Level;
            if (_xpLabel != null)    _xpLabel.text    = $"{PlayerProgression.CurrentXp} / {PlayerProgression.XpForNextLevel} XP";
            if (_xpFillRt != null)   _xpFillRt.sizeDelta = new Vector2(_trackWidth * PlayerProgression.ProgressFraction, 0f);
        }
    }
}

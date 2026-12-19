using UnityEngine;
using UnityEngine.UI;
using Indigo.Customers;

namespace Indigo.UI
{
    public class HUDController : MonoBehaviour
    {
        private RectTransform _promptPanel;
        private GameObject    _promptKey;
        private Text          _promptKeyLabel;
        private Text          _promptText;
        private UIPulse       _promptPulse;
        private LayoutElement _promptKeyLayout;

        private RectTransform _heldPanel;
        private Text          _heldTitle;
        private Text          _heldState;
        private Image         _heldIcon, _heldBadge;

        public void Build(RectTransform parent)
        {
            BuildPrompt(parent);
            BuildHeldCard(parent);
            UIEvents.OnInteractionPromptChanged += HandlePrompt;
            UIEvents.OnHeldItemChanged          += HandleHeld;
            HandlePrompt(UIEvents.CurrentPromptKey, UIEvents.CurrentPromptText);
            HandleHeld(UIEvents.CurrentHeldName, UIEvents.CurrentHeldState);
        }

        void OnDestroy()
        {
            UIEvents.OnInteractionPromptChanged -= HandlePrompt;
            UIEvents.OnHeldItemChanged          -= HandleHeld;
        }

        void BuildPrompt(RectTransform parent)
        {
            var go = UIFactory.Panel("InteractionPrompt", parent, UITheme.Background, UITheme.RadiusControl + 4);
            _promptPanel = UIFactory.Place((RectTransform)go.transform, 0.5f, 0f, new Vector2(0, 96), new Vector2(360, 60));

            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 22, 12, 12);
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth  = false;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth  = false;

            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;

            _promptKey = UIFactory.KeyCap("Key", go.transform, "E");
            var keyRt = (RectTransform)_promptKey.transform;
            keyRt.sizeDelta = new Vector2(36, 36);
            _promptKeyLayout = _promptKey.AddComponent<LayoutElement>();
            _promptKeyLayout.preferredWidth  = 36;
            _promptKeyLayout.preferredHeight = 36;
            _promptKeyLabel = _promptKey.GetComponentInChildren<Text>();

            _promptText = UIFactory.Label("Text", go.transform, "", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            _promptText.font = UITheme.UIFontBold;
            var textLayout = _promptText.gameObject.AddComponent<LayoutElement>();
            textLayout.preferredHeight = 36;

            _promptPulse = go.AddComponent<UIPulse>();
            _promptPulse.pulseAlpha = true;
            _promptPulse.minAlpha   = 0.82f;
            _promptPulse.maxAlpha   = 1f;
            _promptPulse.pulseScale = false;
            _promptPulse.speed      = 2.6f;

            _promptPanel.gameObject.SetActive(false);
        }

        void BuildHeldCard(RectTransform parent)
        {
            var go = UIFactory.Panel("HeldItemCard", parent, UITheme.Background, UITheme.RadiusCard);
            _heldPanel = UIFactory.Place((RectTransform)go.transform, 1f, 0f, new Vector2(-UITheme.Margin, UITheme.Margin), new Vector2(300, 72));
            UIFactory.AddDropShadow(_heldPanel, new Vector2(0, -4), 0.35f, UITheme.RadiusCard + 4, 12f);

            var badge = UIFactory.Badge("Icon", go.transform, UIIcons.Dot, UITheme.PanelLight, 44);
            UIFactory.Place(badge, 0f, 0.5f, new Vector2(UITheme.Pad - 4, 0), new Vector2(44, 44));
            _heldBadge = badge.GetComponent<Image>();
            _heldIcon = badge.Find("Glyph").GetComponent<Image>();

            _heldTitle = UIFactory.Label("Title", go.transform, "Nothing", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.LowerLeft);
            _heldTitle.font = UITheme.UIFontBold;
            UIFactory.Place(_heldTitle.rectTransform, 0f, 0.5f, new Vector2(UITheme.Pad + 52, 12), new Vector2(210, 28));

            _heldState = UIFactory.Label("State", go.transform, "", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.UpperLeft);
            UIFactory.Place(_heldState.rectTransform, 0f, 0.5f, new Vector2(UITheme.Pad + 52, -12), new Vector2(210, 24));

            _heldPanel.gameObject.SetActive(false);
        }

        void HandlePrompt(string key, string text)
        {
            // "Show key hints" off in Settings hides every world prompt
            if (string.IsNullOrEmpty(text) || !Indigo.Settings.TutorialSettings.ShowTutorial)
            {
                _promptPanel.gameObject.SetActive(false);
                return;
            }
            _promptPanel.gameObject.SetActive(true);
            _promptKey.gameObject.SetActive(key != ""); // "" = status text with no key (e.g. "Brewing...")
            _promptKeyLabel.text = key ?? "E";
            float w = UIFactory.KeyCapWidth(_promptKeyLabel.text);
            _promptKeyLayout.preferredWidth = w;
            ((RectTransform)_promptKey.transform).sizeDelta = new Vector2(w, 36);
            _promptText.text = text;
        }

        void HandleHeld(string name, string state)
        {
            if (string.IsNullOrEmpty(name))
            {
                _heldPanel.gameObject.SetActive(false);
                return;
            }
            _heldPanel.gameObject.SetActive(true);
            _heldTitle.text = name;
            _heldState.text = string.IsNullOrEmpty(state) ? "In your hand" : state;

            // A drink shows its own silhouette and colour, anything else a neutral dot
            var drink = DrinkFromLabel(name);
            _heldIcon.sprite  = drink.HasValue ? drink.Value.Icon() : UIIcons.Espresso;
            _heldBadge.color  = drink.HasValue ? drink.Value.Color() : UITheme.TextSecondary; // empty cup: neutral
            _heldState.color = drink.HasValue && state == "Ready to serve" ? UITheme.Success : UITheme.TextSecondary;
        }

        static Indigo.Customers.OrderType? DrinkFromLabel(string label)
        {
            foreach (Indigo.Customers.OrderType t in System.Enum.GetValues(typeof(Indigo.Customers.OrderType)))
                if (label.Contains(t.DisplayName())) return t;
            return null;
        }
    }
}

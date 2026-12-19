using UnityEngine;
using UnityEngine.UI;

namespace Indigo.UI
{
    /// <summary>Bottom-centre strip of key caps and what they do.</summary>
    public class HelpHUD : MonoBehaviour
    {
        [System.Serializable]
        public struct Binding { public string key; public string action; }

        public Binding[] bindings =
        {
            new Binding { key = "E",   action = "Interact (hold at stations)" },
            new Binding { key = "LMB", action = "Grind / brew" },
            new Binding { key = "B",   action = "Shop (at the register)" },
            new Binding { key = "Enter", action = "Open café" },
            new Binding { key = "Esc", action = "Pause" },
        };

        void Start()
        {
            BuildPanel();
        }

        void BuildPanel()
        {
            var canvas = FindHudParent();
            if (canvas == null)
            {
                Debug.LogWarning("HelpHUD: HUD layer not found.");
                return;
            }

            var go = UIFactory.Panel("HelpHud", canvas, UITheme.WithAlpha(UITheme.Background, 0.72f), UITheme.RadiusChip + 4);
            UIFactory.Place((RectTransform)go.transform, 0.5f, 0f, new Vector2(0, UITheme.Margin), new Vector2(600, 44));

            var row = go.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(10, 18, 6, 6);
            row.spacing = 8;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = false;
            row.childControlHeight = false;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            var fit = go.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            for (int i = 0; i < bindings.Length; i++)
            {
                var cap = UIFactory.KeyCap("Key_" + bindings[i].key, go.transform, bindings[i].key);
                var label = UIFactory.Label("Action", go.transform, bindings[i].action, UITheme.FontSmall, UITheme.TextPrimary, TextAnchor.MiddleLeft);
                label.rectTransform.sizeDelta = new Vector2(label.preferredWidth, 32);
                if (i < bindings.Length - 1)
                {
                    // breathing room between groups, wider than the key-to-label gap
                    var spacer = new GameObject("Spacer", typeof(RectTransform));
                    spacer.transform.SetParent(go.transform, false);
                    ((RectTransform)spacer.transform).sizeDelta = new Vector2(14, 32);
                }
            }
        }

        Transform FindHudParent()
        {
            var gameUI = GameUI.Instance;
            if (gameUI == null) return null;
            return gameUI.transform.Find("GameUI_Canvas/HUD");
        }
    }
}

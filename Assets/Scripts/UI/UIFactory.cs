using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Indigo.UI
{
    public static class UIFactory
    {
        public static GameObject Panel(string name, Transform parent, Color color, int radius = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            if (radius > 0)
            {
                img.sprite = UIRounded.Sprite(radius);
                img.type = Image.Type.Sliced;
            }
            return go;
        }

        public static GameObject AddDropShadow(RectTransform target, Vector2 offset, float alpha = 0.35f, int radius = 16, float expand = 12f)
        {
            var go = new GameObject("Shadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(target.parent, false);
            go.transform.SetSiblingIndex(target.GetSiblingIndex());

            var srt = (RectTransform)go.transform;
            srt.anchorMin = target.anchorMin;
            srt.anchorMax = target.anchorMax;
            srt.pivot = target.pivot;
            srt.sizeDelta = target.sizeDelta + new Vector2(expand, expand);
            srt.anchoredPosition = target.anchoredPosition + offset;

            var img = go.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, alpha);
            img.raycastTarget = false;
            if (radius > 0)
            {
                img.sprite = UIRounded.Sprite(radius);
                img.type = Image.Type.Sliced;
            }
            var link = target.gameObject.GetComponent<UIShadowLink>(); // no ?? : Unity's fake-null
            if (link == null) link = target.gameObject.AddComponent<UIShadowLink>();
            link.shadow = go;
            link.offset = offset;
            link.expand = expand;
            go.SetActive(target.gameObject.activeSelf);
            return go;
        }

        /// <summary>Standard card: rounded panel with a soft drop shadow, centred on its anchor.</summary>
        public static RectTransform Card(string name, Transform parent, Vector2 size, Color? color = null)
        {
            var go = Panel(name, parent, color ?? UITheme.Panel, UITheme.RadiusCard);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            AddDropShadow(rt, new Vector2(0, -10), 0.45f, UITheme.RadiusCard + 6, 24f);
            return rt;
        }

        /// <summary>Tinted icon from <see cref="UIIcons"/>.</summary>
        public static Image Icon(string name, Transform parent, Sprite sprite, Color color, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            ((RectTransform)go.transform).sizeDelta = new Vector2(size, size);
            return img;
        }

        /// <summary>
        /// Round badge in a signature colour with a dark glyph on top: the one drink-icon style used everywhere,
        /// readable on dark panels for every drink colour (a coloured glyph alone sinks into the brown).
        /// </summary>
        public static RectTransform Badge(string name, Transform parent, Sprite glyph, Color color, float size)
        {
            var go = Panel(name, parent, color, Mathf.RoundToInt(size / 2f));
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(size, size);
            var icon = Icon("Glyph", go.transform, glyph, UITheme.OnAccent, size * 0.72f);
            Place(icon.rectTransform, 0.5f, 0.5f, Vector2.zero, new Vector2(size * 0.72f, size * 0.72f));
            return rt;
        }

        /// <summary>Places rt at a fixed point of its parent: anchor and pivot both at (ax, ay).</summary>
        public static RectTransform Place(RectTransform rt, float ax, float ay, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = UITheme.UIFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <param name="primary">Caramel fill with dark text for the main action; otherwise a quiet brown button.</param>
        public static Button TextButton(string name, Transform parent, string label, Vector2 size, bool primary = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;

            // Focus ring (renders first/behind, slightly larger than face)
            var ring = new GameObject("FocusRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            ring.transform.SetParent(go.transform, false);
            var rrt = (RectTransform)ring.transform;
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = new Vector2(-3f, -3f);
            rrt.offsetMax = new Vector2(3f, 3f);
            var rimg = ring.GetComponent<Image>();
            rimg.sprite = UIRounded.Sprite(UITheme.RadiusControl + 2);
            rimg.type = Image.Type.Sliced;
            rimg.color = UITheme.WithAlpha(UITheme.Accent, 0f);
            rimg.raycastTarget = false;

            // Face: white so the Button's tint colours show exactly as defined in the theme
            var face = new GameObject("Face", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            face.transform.SetParent(go.transform, false);
            StretchToParent((RectTransform)face.transform);
            var fimg = face.GetComponent<Image>();
            fimg.sprite = UIRounded.Sprite(UITheme.RadiusControl);
            fimg.type = Image.Type.Sliced;
            fimg.color = Color.white;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = fimg;
            var colors = btn.colors;
            colors.normalColor      = primary ? UITheme.Accent        : UITheme.PanelLight;
            colors.highlightedColor = primary ? UITheme.AccentHover   : UITheme.PanelHover;
            colors.pressedColor     = primary ? UITheme.AccentPressed : UITheme.Background;
            colors.selectedColor    = colors.normalColor;
            colors.disabledColor    = UITheme.WithAlpha(UITheme.PanelLight, 0.55f);
            colors.colorMultiplier  = 1f;
            colors.fadeDuration     = 0.08f;
            btn.colors = colors;

            var text = Label("Label", go.transform, label, UITheme.FontBody, primary ? UITheme.OnAccent : UITheme.TextPrimary);
            text.font = UITheme.UIFontBold;
            StretchToParent(text.rectTransform);

            var hover = go.AddComponent<UIHoverScale>();
            hover.target = rt;

            var focus = go.AddComponent<UIFocusRing>();
            focus.ring = rimg;

            btn.onClick.AddListener(() =>
            {
                Indigo.Audio.SoundManager.Sfx(Indigo.Audio.SfxId.ButtonClick);
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == go)
                    EventSystem.current.SetSelectedGameObject(null);
            });

            return btn;
        }

        public static GameObject KeyCap(string name, Transform parent, string key)
        {
            var go = Panel(name, parent, UITheme.KeyCapBg, 7);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(KeyCapWidth(key), 32);
            var label = Label("Key", go.transform, key, UITheme.FontSmall, UITheme.KeyCapText);
            label.font = UITheme.UIFontBold;
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            return go;
        }

        public static float KeyCapWidth(string key) => Mathf.Max(32f, 16f + 11f * (key?.Length ?? 1));

        public static Slider HorizontalSlider(string name, Transform parent, Vector2 size, float min, float max, float value)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;

            var bg = Panel("Background", go.transform, UITheme.PanelLight, 3);
            var bgRt = (RectTransform)bg.transform;
            bgRt.anchorMin = new Vector2(0, 0.5f);
            bgRt.anchorMax = new Vector2(1, 0.5f);
            bgRt.sizeDelta = new Vector2(0, 6);
            bgRt.offsetMin = new Vector2(0, -3);
            bgRt.offsetMax = new Vector2(0,  3);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            var farRt = (RectTransform)fillArea.transform;
            farRt.anchorMin = new Vector2(0, 0.5f);
            farRt.anchorMax = new Vector2(1, 0.5f);
            farRt.sizeDelta = new Vector2(-10, 6);
            farRt.offsetMin = new Vector2(5, -3);
            farRt.offsetMax = new Vector2(-5, 3);

            var fill = Panel("Fill", fillArea.transform, UITheme.Accent, 3);
            var fillRt = (RectTransform)fill.transform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.sizeDelta = Vector2.zero;

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            var haRt = (RectTransform)handleArea.transform;
            haRt.anchorMin = new Vector2(0, 0);
            haRt.anchorMax = new Vector2(1, 1);
            haRt.offsetMin = new Vector2(10, 0);
            haRt.offsetMax = new Vector2(-10, 0);

            var handle = Panel("Handle", handleArea.transform, UITheme.TextPrimary, 11);
            var hRt = (RectTransform)handle.transform;
            hRt.sizeDelta = new Vector2(22, 22);

            var slider = go.GetComponent<Slider>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.fillRect      = fillRt;
            slider.handleRect    = hRt;
            slider.direction     = Slider.Direction.LeftToRight;
            slider.minValue      = min;
            slider.maxValue      = max;
            slider.value         = value;

            return slider;
        }

        public static Toggle CheckboxToggle(string name, Transform parent, string label, bool value)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(40, 28);

            var box = Panel("Box", go.transform, UITheme.PanelLight, 6);
            var bRt = (RectTransform)box.transform;
            bRt.anchorMin = new Vector2(0, 0.5f);
            bRt.anchorMax = new Vector2(0, 0.5f);
            bRt.sizeDelta = new Vector2(28, 28);
            bRt.anchoredPosition = new Vector2(14, 0);

            var check = Panel("Check", box.transform, UITheme.Accent, 4);
            var cRt = (RectTransform)check.transform;
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(16, 16);

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = box.GetComponent<Image>();
            toggle.graphic       = check.GetComponent<Image>();
            toggle.isOn          = value;

            return toggle;
        }

        // --- Helpers merged from main (Amar) ---
        /// <summary>Adds a soft shadow under a text label (idempotent).</summary>
        public static Shadow AddTextShadow(Text t, Vector2? offset = null, Color? color = null)
        {
            var sh = t.GetComponent<Shadow>();
            if (sh == null) sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor    = color  ?? UITheme.TextShadow;
            sh.effectDistance = offset ?? new Vector2(1f, -1.5f);
            sh.useGraphicAlpha = true;
            return sh;
        }

        /// <summary>Applies a vertical colour gradient to a label (top → bottom).</summary>
        public static void GradientLabel(Text t, Color top, Color bottom)
        {
            UIGradient.Apply(t, top, bottom);
        }

        /// <summary>Full-stretch gradient backdrop for menus/overlays.</summary>
        public static GameObject GradientBackdrop(string name, Transform parent, Color top, Color bottom)
        {
            var go = Panel(name, parent, Color.white);
            StretchToParent((RectTransform)go.transform);
            UIGradient.Apply(go.GetComponent<Image>(), top, bottom);
            return go;
        }

        /// <summary>Thin rounded outline drawn just behind a target rect.</summary>
        public static GameObject AddStroke(RectTransform target, Color color, float thickness = 1.5f, int radius = 16)
        {
            var go = new GameObject("Stroke", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(target.parent, false);
            go.transform.SetSiblingIndex(target.GetSiblingIndex());

            var rt = (RectTransform)go.transform;
            rt.anchorMin = target.anchorMin;
            rt.anchorMax = target.anchorMax;
            rt.pivot = target.pivot;
            rt.sizeDelta = target.sizeDelta + new Vector2(thickness * 2f, thickness * 2f);
            rt.anchoredPosition = target.anchoredPosition;

            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            img.sprite = UIRounded.Sprite(radius);
            img.type = Image.Type.Sliced;
            return go;
        }

        /// <summary>Full-screen radial vignette overlay (darkens toward the edges).</summary>
        public static GameObject AddVignette(Transform parent, float strength = 0.5f)
        {
            var go = new GameObject("Vignette", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            StretchToParent((RectTransform)go.transform);
            var img = go.GetComponent<Image>();
            img.sprite = VignetteSprite();
            img.type = Image.Type.Simple;
            img.color = new Color(0f, 0f, 0f, Mathf.Clamp01(strength));
            img.raycastTarget = false;
            return go;
        }

        static Sprite _vignette;
        /// <summary>Procedurally generated radial alpha mask: clear centre → opaque corners.</summary>
        public static Sprite VignetteSprite()
        {
            if (_vignette != null) return _vignette;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var px = new Color32[size * size];
            Vector2 c = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxD = c.magnitude;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = (new Vector2(x, y) - c).magnitude / maxD;   // 0 centre … 1 corner
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.0f, d));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);

            _vignette = UnityEngine.Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _vignette;
        }


        public static void StretchToParent(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                Object.DontDestroyOnLoad(es);
            }
        }
    }
}

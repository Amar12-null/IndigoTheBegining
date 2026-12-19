using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Indigo.Customers;

namespace Indigo.UI
{
    [DisallowMultipleComponent]
    public class MainMenu : MonoBehaviour
    {
        public string PlayScene = "KaficDesign";
        public string GameTitle = "INDIGO";
        public string Subtitle  = "The Beginning";

        [Header("Izgled Menija")]
        [Tooltip("Key art preko cijelog ekrana (logo je u slici). Prazno = topli gradijent sa naslovom.")]
        public Sprite BackgroundImage;

        [Header("Muzika")]
        public AudioClip MenuMusic;
        private AudioSource _musicSource;

        SettingsPanel _settings;
        CanvasGroup   _cg;

        void Awake()
        {
            SettingsService.ApplyOnLoad();
            Cursor.visible   = true;
            Cursor.lockState = CursorLockMode.None;

            if (MenuMusic != null)
            {
                _musicSource = gameObject.AddComponent<AudioSource>();
                _musicSource.clip = MenuMusic;
                _musicSource.loop = true;
                _musicSource.playOnAwake = false;
                _musicSource.volume = SettingsService.MusicVolume;
                _musicSource.Play();
            }

            BuildUI();
            StartCoroutine(UIAnimator.FadeScaleIn(_cg, (RectTransform)_cg.transform, 0.35f, 0.985f));
        }

        // The settings slider changes music volume live
        void Update()
        {
            if (_musicSource != null) _musicSource.volume = SettingsService.MusicVolume;
        }

        void BuildUI()
        {
            UIFactory.EnsureEventSystem();

            var canvasGo = new GameObject("MainMenu_Canvas",
                typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);
            _cg = canvasGo.GetComponent<CanvasGroup>();

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight  = 0.5f;

            var root = (RectTransform)canvasGo.transform;

            bool hasArt = BackgroundImage != null;
            var bg = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            bg.transform.SetParent(root, false);
            UIFactory.StretchToParent((RectTransform)bg.transform);
            bg.GetComponent<RawImage>().texture = WarmGradient();

            if (hasArt)
            {
                // Key art fills the screen at any aspect (cropped, never stretched); the logo is part of the art
                var art = new GameObject("BackgroundImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(AspectRatioFitter));
                art.transform.SetParent(root, false);
                art.GetComponent<Image>().sprite = BackgroundImage;
                art.GetComponent<Image>().raycastTarget = false;
                var fitter = art.GetComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = BackgroundImage.rect.width / BackgroundImage.rect.height;

                // Dark band at the bottom so the buttons read over the busy picture
                var shade = new GameObject("BottomShade", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
                shade.transform.SetParent(root, false);
                var shRt = (RectTransform)shade.transform;
                shRt.anchorMin = Vector2.zero; shRt.anchorMax = new Vector2(1f, 0.38f);
                shRt.offsetMin = shRt.offsetMax = Vector2.zero;
                var shImg = shade.GetComponent<RawImage>();
                shImg.texture = BottomShade();
                shImg.raycastTarget = false;

                var row = new GameObject("Buttons", typeof(RectTransform));
                row.transform.SetParent(root, false);
                UIFactory.Place((RectTransform)row.transform, 0.5f, 0f, new Vector2(0, 64), new Vector2(1200, 58));
                var h = row.AddComponent<HorizontalLayoutGroup>();
                h.spacing = UITheme.Gap;
                h.childAlignment = TextAnchor.MiddleCenter;
                h.childControlWidth = h.childControlHeight = false;
                h.childForceExpandWidth = h.childForceExpandHeight = false;
                AddMenuButtons(row.transform, centered: true);
            }
            else
            {
                // Left column: title, subtitle, buttons, stacked by a layout so nothing can overlap
                var column = new GameObject("Column", typeof(RectTransform));
                column.transform.SetParent(root, false);
                UIFactory.Place((RectTransform)column.transform, 0f, 0.5f, new Vector2(180, 0), new Vector2(420, 560));
                var col = column.AddComponent<VerticalLayoutGroup>();
                col.spacing = 0;
                col.childAlignment = TextAnchor.MiddleLeft;
                col.childControlWidth = true;
                col.childControlHeight = true;
                col.childForceExpandWidth = true;
                col.childForceExpandHeight = false;

                var title = UIFactory.Label("Title", column.transform, GameTitle, UITheme.FontTitle, UITheme.TextPrimary, TextAnchor.LowerLeft);
                title.font = UITheme.UIFontBold;
                title.gameObject.AddComponent<LayoutElement>().preferredHeight = 104;

                var sub = UIFactory.Label("Subtitle", column.transform, Subtitle, UITheme.FontHeader, UITheme.Accent, TextAnchor.UpperLeft);
                sub.gameObject.AddComponent<LayoutElement>().preferredHeight = 48;

                var gap = new GameObject("Gap", typeof(RectTransform), typeof(LayoutElement));
                gap.transform.SetParent(column.transform, false);
                gap.GetComponent<LayoutElement>().preferredHeight = 40;

                var buttons = new GameObject("Buttons", typeof(RectTransform));
                buttons.transform.SetParent(column.transform, false);
                var layout = buttons.AddComponent<VerticalLayoutGroup>();
                layout.spacing  = UITheme.Gap;
                layout.childAlignment        = TextAnchor.UpperLeft;
                layout.childControlWidth     = false;
                layout.childControlHeight    = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;

                AddMenuButtons(buttons.transform, centered: false);

                BuildMenuCard(root);
            }

            var hint = UIFactory.Label("Hint", root, "v0.1  •  built with Unity 6", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.LowerRight);
            var hRt = hint.rectTransform;
            hRt.anchorMin = new Vector2(1, 0);
            hRt.anchorMax = new Vector2(1, 0);
            hRt.pivot     = new Vector2(1, 0);
            hRt.sizeDelta = new Vector2(400, 24);
            hRt.anchoredPosition = new Vector2(-24, 24);

            var settingsLayer = new GameObject("SettingsLayer", typeof(RectTransform));
            settingsLayer.transform.SetParent(root, false);
            UIFactory.StretchToParent((RectTransform)settingsLayer.transform);

            _settings = gameObject.AddComponent<SettingsPanel>();
            _settings.Build((RectTransform)settingsLayer.transform, onBack: () => { });
        }

        void AddMenuButtons(Transform parent, bool centered)
        {
            float w = centered ? 240f : 300f;
            if (Indigo.Game.SaveGame.HasSave)
            {
                AddMenuButton(parent, "Continue", OnPlay, w, centered, primary: true);
                AddMenuButton(parent, "New game", OnNewGame, w, centered);
            }
            else AddMenuButton(parent, "Play", OnPlay, w, centered, primary: true);
            AddMenuButton(parent, "Settings", OnSettings, w, centered);
            AddMenuButton(parent, "Quit",     OnQuit, w, centered);
        }

        void AddMenuButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, float width, bool centered, bool primary = false)
        {
            var btn = UIFactory.TextButton(label + "Button", parent, label, new Vector2(width, 58), primary);
            var le  = btn.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 58;
            le.preferredWidth = width;

            var lbl = btn.GetComponentInChildren<Text>();
            if (!centered)
            {
                lbl.alignment = TextAnchor.MiddleLeft;
                lbl.rectTransform.offsetMin = new Vector2(24, 0);
                lbl.rectTransform.offsetMax = new Vector2(-16, 0);
            }

            btn.onClick.AddListener(onClick);
        }

        /// <summary>Right side: today's menu, each drink with its icon, colour and recipe (what the game asks of you).</summary>
        void BuildMenuCard(RectTransform root)
        {
            var drinks = new[] { Indigo.Customers.OrderType.Espresso, Indigo.Customers.OrderType.Americano,
                                 Indigo.Customers.OrderType.Cappuccino, Indigo.Customers.OrderType.Latte };
            const float w = 460f, rowH = 84f, top = 92f;
            var card = UIFactory.Panel("MenuCard", root, UITheme.Background, UITheme.RadiusCard);
            var cRt = UIFactory.Place((RectTransform)card.transform, 1f, 0.5f, new Vector2(-180, 0),
                new Vector2(w, top + drinks.Length * rowH + 24));
            UIFactory.AddDropShadow(cRt, new Vector2(0, -10), 0.45f, UITheme.RadiusCard + 6, 24f);

            var head = UIFactory.Label("Heading", card.transform, "On the menu", UITheme.FontHeader, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            head.font = UITheme.UIFontBold;
            UIFactory.Place(head.rectTransform, 0f, 1f, new Vector2(32, -28), new Vector2(w - 64, 44));

            for (int i = 0; i < drinks.Length; i++)
            {
                var d = drinks[i];
                float y = -top - i * rowH;
                var icon = UIFactory.Badge("Icon_" + d, card.transform, d.Icon(), d.Color(), 56);
                UIFactory.Place(icon, 0f, 1f, new Vector2(28, y - 12), new Vector2(56, 56));

                var name = UIFactory.Label("Name", card.transform, d.DisplayName(), UITheme.FontBody, UITheme.TextPrimary, TextAnchor.LowerLeft);
                name.font = UITheme.UIFontBold;
                UIFactory.Place(name.rectTransform, 0f, 1f, new Vector2(104, y - 10), new Vector2(240, 30));
                var recipe = UIFactory.Label("Recipe", card.transform, d.Recipe(), UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.UpperLeft);
                UIFactory.Place(recipe.rectTransform, 0f, 1f, new Vector2(104, y - 42), new Vector2(w - 140, 24));
                var price = UIFactory.Label("Price", card.transform, "$" + d.BasePrice(), UITheme.FontBody, UITheme.Accent, TextAnchor.MiddleRight);
                price.font = UITheme.UIFontBold;
                UIFactory.Place(price.rectTransform, 1f, 1f, new Vector2(-32, y - 12), new Vector2(80, 30));
            }
        }

        static Texture2D BottomShade()
        {
            // Vertical: espresso-dark at the bottom edge fading to clear at the top
            const int H = 64;
            var tex = new Texture2D(1, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var c = UITheme.Hex(0x140D09);
            for (int y = 0; y < H; y++)
            {
                float t = 1f - y / (H - 1f);
                tex.SetPixel(0, y, UITheme.WithAlpha(c, 0.85f * t * t));
            }
            tex.Apply();
            return tex;
        }

        static Texture2D WarmGradient()
        {
            // Radial: warm roast brown in the middle falling off to near-black espresso at the edges
            const int W = 256, H = 144;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var inner = UITheme.Hex(0x4A3022);
            var outer = UITheme.Hex(0x140D09);
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x - W * 0.42f) / W, dy = (y - H * 0.55f) / H;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx * 1.2f + dy * dy * 2.2f) * 1.6f);
                px[y * W + x] = Color.Lerp(inner, outer, d * d * (3f - 2f * d));
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        void OnPlay()
        {
            if (Application.CanStreamedLevelBeLoaded(PlayScene))
                SceneManager.LoadScene(PlayScene);
            else
                Debug.LogWarning($"MainMenu: scene '{PlayScene}' is not in Build Settings.");
        }

        void OnNewGame()
        {
            Indigo.Game.SaveGame.Delete();
            OnPlay();
        }

        void OnSettings() { _settings?.Open(); }

        void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

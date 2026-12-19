using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Indigo.UI;
using Indigo.Customers;
using Indigo.Progression;

namespace Indigo.Shop
{
    public class ShopPanel : MonoBehaviour
    {
        [Tooltip("Tipka za otvaranje/zatvaranje shopa.")]
        public KeyCode toggleKey = KeyCode.B;

        private RectTransform _root;
        private UIBackgroundBlur _blur;
        private RectTransform _list;
        private bool _isOpen;
        private readonly List<GameObject> _rows = new List<GameObject>();
        private Text _balanceLabel, _levelLabel;

        void Start()
        {
            BuildPanel();
            MoneyManager.OnBalanceChanged += HandleBalance;
            PlayerProgression.OnLevelUp += HandleLevel;
            Upgrades.OnPurchased += HandlePurchased;
        }

        void OnDestroy()
        {
            MoneyManager.OnBalanceChanged -= HandleBalance;
            PlayerProgression.OnLevelUp -= HandleLevel;
            Upgrades.OnPurchased -= HandlePurchased;
        }

        void HandleBalance(int _) { RefreshRows(); }
        void HandleLevel(int _) { RefreshRows(); }
        void HandlePurchased(UpgradeId _) { RefreshRows(); }

        void Update()
        {
            // Opens only at the cash register (ShopTrigger); closes from anywhere
            if (!Input.GetKeyDown(toggleKey)) return;
            if (_isOpen) Close();
            else if (ShopTrigger.PlayerAtRegister && !UIEvents.IsPaused) Open();
        }

        void BuildPanel()
        {
            var canvas = FindHudParent();
            if (canvas == null)
            {
                Debug.LogWarning("ShopPanel: HUD layer not found.");
                return;
            }

            var dim = UIFactory.Panel("ShopDim", canvas, UITheme.Scrim);
            UIFactory.StretchToParent((RectTransform)dim.transform);
            _root = (RectTransform)dim.transform;
            // Same backdrop as the pause menu: blurred scene, scrim on top
            _blur = UIBackgroundBlur.Create(_root);
            UIFactory.StretchToParent((RectTransform)UIFactory.Panel("Scrim", _root, UITheme.Scrim).transform);

            const float w = 1000f, inset = 36f;
            var card = UIFactory.Card("ShopPanel", _root, new Vector2(w, 696));

            var title = UIFactory.Label("Title", card, "Shop", UITheme.FontHeader, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            title.font = UITheme.UIFontBold;
            UIFactory.Place(title.rectTransform, 0f, 1f, new Vector2(inset, -32), new Vector2(300, 48));

            // What you can spend, right where you spend it
            var stats = new GameObject("Stats", typeof(RectTransform));
            stats.transform.SetParent(card, false);
            UIFactory.Place((RectTransform)stats.transform, 1f, 1f, new Vector2(-inset, -32), new Vector2(300, 48));
            var row = stats.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10;
            row.childAlignment = TextAnchor.MiddleRight;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fit = stats.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            UIFactory.Icon("Star", stats.transform, UIIcons.Star, UITheme.Warning, 26);
            _levelLabel = HeaderValue(stats.transform, "Level");
            var spacer = new GameObject("Spacer", typeof(RectTransform));
            spacer.transform.SetParent(stats.transform, false);
            ((RectTransform)spacer.transform).sizeDelta = new Vector2(14, 10);
            UIFactory.Icon("Coin", stats.transform, UIIcons.Coin, UITheme.Accent, 26);
            _balanceLabel = HeaderValue(stats.transform, "Balance");

            // More upgrades than fit: the grid scrolls inside a masked window
            var window = new GameObject("ScrollWindow", typeof(RectTransform), typeof(RectMask2D));
            window.transform.SetParent(card, false);
            // 4.5 rows tall: the half-visible row tells the player the list scrolls
            var windowRt = UIFactory.Place((RectTransform)window.transform, 0.5f, 1f, new Vector2(0, -104), new Vector2(w - 2 * inset, 474));

            var listGo = new GameObject("List", typeof(RectTransform));
            listGo.transform.SetParent(windowRt, false);
            _list = UIFactory.Place((RectTransform)listGo.transform, 0.5f, 1f, Vector2.zero, new Vector2(w - 2 * inset, 420));
            listGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = window.AddComponent<ScrollRect>();
            scroll.content = _list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;

            var layout = listGo.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;
            layout.spacing = new Vector2(UITheme.Gap, UITheme.Gap);
            layout.cellSize = new Vector2((w - 2 * inset - UITheme.Gap) / 2f, 96);
            layout.childAlignment = TextAnchor.UpperCenter;

            var close = UIFactory.TextButton("Close", card, "Back to work  (B)", new Vector2(320, 56), primary: true);
            UIFactory.Place((RectTransform)close.transform, 0.5f, 0f, new Vector2(0, 32), new Vector2(320, 56));
            close.onClick.AddListener(Close);

            BuildRows();
            _root.gameObject.SetActive(false);
        }

        void BuildRows()
        {
            for (int i = 0; i < _rows.Count; i++) if (_rows[i] != null) Destroy(_rows[i]);
            _rows.Clear();

            foreach (var def in Upgrades.Catalog) _rows.Add(BuildRow(def));

            // Odd count: centre the last item in its row instead of leaving a hole on the right
            if (_rows.Count % 2 == 1)
            {
                var grid = _list.GetComponent<GridLayoutGroup>();
                var last = _rows[_rows.Count - 1];
                last.AddComponent<LayoutElement>().ignoreLayout = true;
                grid.padding.bottom = Mathf.RoundToInt(grid.cellSize.y + grid.spacing.y); // keep room for it in the scroll height
                int row = _rows.Count / 2;
                UIFactory.Place((RectTransform)last.transform, 0.5f, 1f,
                    new Vector2(0, -row * (grid.cellSize.y + grid.spacing.y)), grid.cellSize);
            }
        }

        GameObject BuildRow(UpgradeDef def)
        {
            var row = UIFactory.Panel("Row_" + def.Id, _list, UITheme.PanelLight, UITheme.RadiusControl);

            var name = UIFactory.Label("Name", row.transform, def.Name, UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            name.font = UITheme.UIFontBold;
            UIFactory.Place(name.rectTransform, 0f, 1f, new Vector2(UITheme.Pad, -16), new Vector2(270, 30));

            var desc = UIFactory.Label("Desc", row.transform, def.Description, UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.UpperLeft);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.Place(desc.rectTransform, 0f, 1f, new Vector2(UITheme.Pad, -50), new Vector2(270, 40));

            var btn = UIFactory.TextButton("Buy", row.transform, "$" + def.Price, new Vector2(132, 52), primary: true);
            UIFactory.Place((RectTransform)btn.transform, 1f, 0.5f, new Vector2(-UITheme.Pad, 0), new Vector2(132, 52));
            btn.onClick.AddListener(() => OnBuy(def, btn));

            return row;
        }

        void OnBuy(UpgradeDef def, Button btn)
        {
            if (Upgrades.TryPurchase(def.Id))
            {
                RefreshRow(def, btn);
            }
        }

        void RefreshRows()
        {
            if (_list == null) return;
            RefreshHeader();
            int i = 0;
            foreach (var def in Upgrades.Catalog)
            {
                if (i < _rows.Count && _rows[i] != null)
                {
                    var btn = _rows[i].GetComponentInChildren<Button>(true);
                    RefreshRow(def, btn);
                }
                i++;
            }
        }

        void RefreshRow(UpgradeDef def, Button btn)
        {
            if (btn == null) return;
            var label = btn.GetComponentInChildren<Text>();
            if (Upgrades.IsOwned(def.Id))
            {
                SetButton(btn, label, "Owned", false, UITheme.Success);
                return;
            }
            if (PlayerProgression.Level < def.LevelRequired)
            {
                SetButton(btn, label, "Level " + def.LevelRequired, false, UITheme.TextSecondary);
                return;
            }
            bool afford = Upgrades.CanAfford(def);
            SetButton(btn, label, "$" + def.Price, afford, afford ? UITheme.OnAccent : UITheme.TextSecondary);
        }

        static void SetButton(Button btn, Text label, string text, bool interactable, Color textColor)
        {
            btn.interactable = interactable;
            if (label == null) return;
            label.text = text;
            label.color = textColor;
        }

        static Text HeaderValue(Transform parent, string name)
        {
            var t = UIFactory.Label(name, parent, "", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            t.font = UITheme.UIFontBold;
            return t;
        }

        void RefreshHeader()
        {
            SetSized(_balanceLabel, "$" + MoneyManager.Balance);
            SetSized(_levelLabel, "Level " + PlayerProgression.Level);
        }

        static void SetSized(Text t, string text)
        {
            if (t == null) return;
            t.text = text;
            t.rectTransform.sizeDelta = new Vector2(t.preferredWidth, 36);
        }

        Transform FindHudParent()
        {
            var gameUI = GameUI.Instance;
            if (gameUI == null) return null;
            return gameUI.transform.Find("GameUI_Canvas/HUD");
        }

        public bool IsOpen => _isOpen;

        public void Toggle() { if (_isOpen) Close(); else Open(); }

        public void Open()
        {
            if (_root == null) return;
            if (_blur != null) _blur.Capture();
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            _isOpen = true;
            RefreshRows();
            UIEvents.SetPaused(true);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        public void Close()
        {
            if (_root == null) return;
            _root.gameObject.SetActive(false);
            _isOpen = false;
            UIEvents.SetPaused(false);
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }
}

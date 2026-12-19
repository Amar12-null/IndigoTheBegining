using UnityEngine;
using UnityEngine.UI;
using Indigo.UI;

namespace Indigo.Customers
{
    public class OrderBubble : MonoBehaviour
    {
        private Customer _owner;
        private Text _label;
        private Text _caption;
        private Image _panel;
        private GameObject _check;
        private System.Action _hide; // reveals the drink when the order is taken
        private Image _patienceFill;
        private RectTransform _patienceFillRt;
        private float _patienceFillFullWidth;
        private Camera _cam;

        public static OrderBubble Spawn(Customer owner)
        {
            var go = new GameObject("OrderBubble_" + owner.name,
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 50;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 12f;
            scaler.referencePixelsPerUnit = 100f;

            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(380, 110); // 16 + 78 badge + 16 gap + 250 text + 20
            rt.localScale = Vector3.one * 0.0062f;

            var bubble = go.AddComponent<OrderBubble>();
            bubble._owner = owner;

            var panel = UIFactory.Panel("Panel", go.transform, UITheme.Background, UITheme.RadiusCard);
            UIFactory.StretchToParent((RectTransform)panel.transform);
            bubble._panel = panel.GetComponent<Image>();

            // Drink silhouette in its signature colour: the same colour as the cup, so cup ↔ order match at a glance
            var iconBg = UIFactory.Badge("IconBg", panel.transform, owner.Order.Icon(), owner.Order.Color(), 78);
            UIFactory.Place(iconBg, 0f, 0.5f, new Vector2(16, 0), new Vector2(78, 78));

            // The drink stays a mystery ("???") until the order is taken: only then do icon and name appear
            var iconImg = iconBg.GetComponent<Image>();
            var glyph = iconBg.Find("Glyph").gameObject;
            iconImg.color = UITheme.PanelLight;
            glyph.SetActive(false);
            var mystery = UIFactory.Label("Mystery", iconBg, "?", 44, UITheme.Accent, TextAnchor.MiddleCenter);
            mystery.font = UITheme.UIFontBold;
            UIFactory.StretchToParent(mystery.rectTransform);
            bubble._hide = () => { iconImg.color = owner.Order.Color(); glyph.SetActive(true); mystery.gameObject.SetActive(false); };

            var check = UIFactory.Badge("Taken", iconBg, UIIcons.Check, UITheme.Success, 32);
            UIFactory.Place(check, 1f, 1f, new Vector2(8, 8), new Vector2(32, 32));
            check.gameObject.SetActive(false);
            bubble._check = check.gameObject;

            var label = UIFactory.Label("Order", panel.transform, "???", UITheme.FontHeader, UITheme.Accent, TextAnchor.LowerLeft);
            label.font = UITheme.UIFontBold;
            UIFactory.Place(label.rectTransform, 0f, 1f, new Vector2(110, -12), new Vector2(250, 42));
            bubble._label = label;

            var caption = UIFactory.Label("Caption", panel.transform, "Take my order", UITheme.FontBody, UITheme.TextSecondary, TextAnchor.UpperLeft);
            UIFactory.Place(caption.rectTransform, 0f, 1f, new Vector2(110, -56), new Vector2(250, 28));
            bubble._caption = caption;

            float trackWidth = 250f;
            var track = UIFactory.Panel("PatienceTrack", panel.transform, UITheme.PanelLight, 4);
            UIFactory.Place((RectTransform)track.transform, 0f, 0f, new Vector2(110, 16), new Vector2(trackWidth, 8));

            var fill = UIFactory.Panel("PatienceFill", track.transform, UITheme.Success, 4);
            var fRt = (RectTransform)fill.transform;
            fRt.anchorMin = new Vector2(0, 0);
            fRt.anchorMax = new Vector2(0, 1);
            fRt.pivot = new Vector2(0, 0.5f);
            fRt.anchoredPosition = Vector2.zero;
            fRt.sizeDelta = new Vector2(trackWidth, 0);
            bubble._patienceFill = fill.GetComponent<Image>();
            bubble._patienceFillRt = fRt;
            bubble._patienceFillFullWidth = trackWidth;

            bubble._cam = Camera.main;
            return bubble;
        }

        static readonly System.Collections.Generic.List<OrderBubble> _all = new System.Collections.Generic.List<OrderBubble>();
        const float RowHeight = 0.8f;   // world height of one bubble plus a small gap
        const float MinSpacing = 2.5f;  // bubbles closer than this sideways would overlap
        Vector3 _base;

        void OnEnable()  { _all.Add(this); }
        void OnDisable() { _all.Remove(this); }

        /// <summary>In a fixed order (oldest bubble first) each bubble moves up one row per close neighbour ahead of it.</summary>
        float StackOffset(Vector3 basePos)
        {
            _base = basePos;
            int row = 0;
            foreach (var other in _all)
            {
                if (other == this) break; // only bubbles ahead in the list count
                var d = other._base - basePos;
                if (Mathf.Abs(d.y) < RowHeight && new Vector2(d.x, d.z).magnitude < MinSpacing) row++;
            }
            return row * RowHeight;
        }

        public void MarkOrderTaken()
        {
            if (_check != null) _check.SetActive(true);
            if (_hide != null) { _hide(); _hide = null; }
            if (_label != null) { _label.text = _owner.Order.DisplayName(); _label.color = UITheme.TextPrimary; }
            if (_caption != null) _caption.text = _owner.Order.Recipe();
        }

        void LateUpdate()
        {
            if (_owner == null) { Destroy(gameObject); return; }

            // Position above the seated NPC; neighbours' bubbles would overlap, so lift this one a row above them
            var basePos = _owner.CurrentTable != null
                ? _owner.CurrentTable.BubblePosition
                : _owner.transform.position + Vector3.up * 1.8f;
            transform.position = basePos + Vector3.up * StackOffset(basePos);

            // Billboard toward main camera (yaw only — keeps bubble upright)
            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                var dir = transform.position - _cam.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.LookRotation(dir);
            }

            // Patience bar + mood color
            var sat = _owner.CurrentSatisfaction;
            var moodColor = sat.Color();

            if (_patienceFillRt != null)
            {
                float frac = _owner.PatienceFraction;
                _patienceFillRt.sizeDelta = new Vector2(_patienceFillFullWidth * frac, 0f);
                if (_patienceFill != null) _patienceFill.color = moodColor;
            }

        }
    }
}

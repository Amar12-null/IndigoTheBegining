using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Indigo.UI;

namespace Indigo.Customers
{
    public class OrderTicketsHUD : MonoBehaviour
    {
        private RectTransform _panel;
        private RectTransform _list;
        private Text _emptyLabel;
        private readonly List<GameObject> _rows = new List<GameObject>();

        void Start()
        {
            BuildPanel();
            OrderRegistry.OnChanged += Rebuild;
            Rebuild();
        }

        void OnDestroy()
        {
            OrderRegistry.OnChanged -= Rebuild;
        }

        const int MaxRows = 6;
        private Text _countLabel;

        void BuildPanel()
        {
            var canvas = FindHudParent();
            if (canvas == null)
            {
                Debug.LogWarning("OrderTicketsHUD: HUD layer not found. Make sure GameUI is in the scene.");
                return;
            }

            // Card grows with its rows (no fixed height, so nothing spills out)
            var go = UIFactory.Panel("OrderTickets", canvas, UITheme.Background, UITheme.RadiusCard);
            _panel = UIFactory.Place((RectTransform)go.transform, 0f, 1f, new Vector2(UITheme.Margin, -UITheme.Margin), new Vector2(300, 64));
            var layout = go.AddComponent<VerticalLayoutGroup>();
            int pad = (int)UITheme.Pad;
            layout.padding = new RectOffset(pad, pad, 14, 16);
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UIFactory.AddDropShadow(_panel, new Vector2(0, -4), 0.35f, UITheme.RadiusCard + 4, 12f);

            var header = new GameObject("Header", typeof(RectTransform), typeof(LayoutElement));
            header.transform.SetParent(_panel, false);
            header.GetComponent<LayoutElement>().preferredHeight = 30;
            var title = UIFactory.Label("Title", header.transform, "Orders", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            title.font = UITheme.UIFontBold;
            UIFactory.StretchToParent(title.rectTransform);
            _countLabel = UIFactory.Label("Count", header.transform, "", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.MiddleRight);
            UIFactory.StretchToParent(_countLabel.rectTransform);

            var listGo = new GameObject("List", typeof(RectTransform));
            listGo.transform.SetParent(_panel, false);
            _list = (RectTransform)listGo.transform;
            var listLayout = listGo.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 6;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;

            _emptyLabel = UIFactory.Label("Empty", _panel, "No orders yet. Guests order when they sit.", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.MiddleLeft);
            _emptyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            var ele = _emptyLabel.gameObject.AddComponent<LayoutElement>();
            ele.preferredHeight = 44;
        }

        Transform FindHudParent()
        {
            var gameUI = GameUI.Instance;
            if (gameUI == null) return null;
            var hudT = gameUI.transform.Find("GameUI_Canvas/HUD");
            return hudT;
        }

        void Rebuild()
        {
            if (_list == null) return;

            for (int i = 0; i < _rows.Count; i++) if (_rows[i] != null) Destroy(_rows[i]);
            _rows.Clear();

            var tickets = OrderRegistry.Tickets;
            _emptyLabel.gameObject.SetActive(tickets.Count == 0);
            _list.gameObject.SetActive(tickets.Count > 0);
            _countLabel.text = tickets.Count > 0 ? tickets.Count.ToString() : "";

            int shown = Mathf.Min(tickets.Count, MaxRows);
            for (int i = 0; i < shown; i++)
            {
                var t = tickets[i];
                bool taken = t.State == OrderRegistry.TicketState.Taken;
                var row = UIFactory.Panel("Ticket", _list, UITheme.PanelLight, UITheme.RadiusChip);
                var le = row.AddComponent<LayoutElement>();
                le.preferredHeight = 40;

                var icon = UIFactory.Badge("Icon", row.transform, taken ? t.Order.Icon() : UIIcons.Dot, taken ? t.Order.Color() : UITheme.PanelHover, 30);
                UIFactory.Place(icon, 0f, 0.5f, new Vector2(6, 0), new Vector2(30, 30));

                var label = UIFactory.Label("Name", row.transform, taken ? t.Order.DisplayName() : "???", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleLeft);
                var lRt = label.rectTransform;
                lRt.anchorMin = Vector2.zero;
                lRt.anchorMax = Vector2.one;
                lRt.offsetMin = new Vector2(46, 0);
                lRt.offsetMax = new Vector2(-80, 0);

                var status = UIFactory.Label("Status", row.transform, taken ? "Taken" : "New", UITheme.FontSmall,
                    taken ? UITheme.Success : UITheme.Accent, TextAnchor.MiddleRight);
                status.font = UITheme.UIFontBold;
                UIFactory.Place(status.rectTransform, 1f, 0.5f, new Vector2(-12, 0), new Vector2(70, 30));

                _rows.Add(row);
            }

            if (tickets.Count > MaxRows)
            {
                var more = UIFactory.Label("More", _list, "+" + (tickets.Count - MaxRows) + " more", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.MiddleLeft);
                more.gameObject.AddComponent<LayoutElement>().preferredHeight = 22;
                _rows.Add(more.gameObject);
            }
        }
    }
}

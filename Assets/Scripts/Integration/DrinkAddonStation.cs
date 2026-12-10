using UnityEngine;
using UnityEngine.UI;
using Indigo.Customers;
using Indigo.Interaction;
using Indigo.UI;

namespace Indigo.Integration
{
    /// <summary>
    /// Recipe step: hold E here with an Espresso in hand to turn it into another drink
    /// (hot water → Americano, milk foam → Cappuccino, steamed milk → Latte).
    /// Needs a trigger collider. Shows a floating label in the drink's colour.
    /// </summary>
    public class DrinkAddonStation : MonoBehaviour, IInteractable
    {
        public OrderType result = OrderType.Cappuccino;
        public string actionName = "Milk foam";
        public float holdTime = 1.5f;
        public KeyCode key = KeyCode.E;
        public float labelHeight = 0.9f;

        float _progress;
        bool _playerNear;
        Transform _label;
        Camera _cam;

        public string PromptKey => key.ToString();

        public string PromptText
        {
            get
            {
                var cup = CupOrderBridge.InPlayerHand();
                if (cup == null || !cup.HasDrink || cup.drinkType != OrderType.Espresso) return null;
                if (_progress > 0f) return actionName + "... " + Mathf.RoundToInt(_progress / holdTime * 100f) + "%";
                return "Hold: " + actionName + " → " + result.DisplayName();
            }
        }

        void Start()
        {
            BuildLabel();
        }

        void Update()
        {
            if (!_playerNear || UIEvents.IsPaused) { _progress = 0f; return; }

            var cup = CupOrderBridge.InPlayerHand();
            bool can = cup != null && cup.HasDrink && cup.drinkType == OrderType.Espresso;
            if (can && InteractionFocus.Is(this) && Input.GetKey(key))
            {
                _progress += Time.deltaTime;
                if (_progress >= holdTime)
                {
                    _progress = 0f;
                    cup.SetDrink(result);
                    if (Indigo.Audio.SoundManager.Instance != null)
                        Indigo.Audio.SoundManager.Instance.Play(Indigo.Audio.SfxId.BrewDone);
                }
            }
            else _progress = 0f;
        }

        void LateUpdate()
        {
            if (_label == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            var dir = _label.position - _cam.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) _label.rotation = Quaternion.LookRotation(dir);
        }

        void BuildLabel()
        {
            var go = new GameObject("StationLabel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            go.transform.position = transform.position + Vector3.up * labelHeight;
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(240, 64);
            var s = transform.lossyScale;
            rt.localScale = new Vector3(0.004f / Mathf.Max(0.0001f, s.x), 0.004f / Mathf.Max(0.0001f, s.y), 0.004f / Mathf.Max(0.0001f, s.z));

            var panel = UIFactory.Panel("Panel", go.transform, UITheme.Background, UITheme.RadiusControl);
            UIFactory.StretchToParent((RectTransform)panel.transform);

            // Same icon and colour as the order bubble, so the right jug is easy to spot
            var icon = UIFactory.Badge("Icon", panel.transform, result.Icon(), result.Color(), 46);
            UIFactory.Place(icon, 0f, 0.5f, new Vector2(10, 0), new Vector2(46, 46));

            var action = UIFactory.Label("Action", panel.transform, actionName, UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.LowerLeft);
            UIFactory.Place(action.rectTransform, 0f, 0.5f, new Vector2(62, 13), new Vector2(170, 22));
            var drink = UIFactory.Label("Drink", panel.transform, result.DisplayName(), UITheme.FontBody, UITheme.TextPrimary, TextAnchor.UpperLeft);
            drink.font = UITheme.UIFontBold;
            UIFactory.Place(drink.rectTransform, 0f, 0.5f, new Vector2(62, -11), new Vector2(170, 28));
            _label = go.transform;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            _playerNear = true;
            InteractionFocus.Enter(this);
        }

        void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            _playerNear = false;
            InteractionFocus.Exit(this);
        }

        void OnDisable() => InteractionFocus.Exit(this);
    }
}

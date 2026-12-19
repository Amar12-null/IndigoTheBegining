using System.Collections.Generic;
using UnityEngine;
using Indigo.Customers;
using Indigo.UI;

namespace Indigo.Integration
{
    /// <summary>
    /// Sits on the cup prefab next to CupPickup. Owns which drink the cup holds, makes every drink
    /// look different (cup tint, liquid colour, foam, size) and reports the cup in hand to the HUD.
    /// The machine always brews Espresso; DrinkAddonStation turns it into the other drinks.
    /// </summary>
    [RequireComponent(typeof(CupPickup))]
    public class CupOrderBridge : MonoBehaviour
    {
        public OrderType drinkType = OrderType.Espresso;

        [Header("Visual parts (set on the prefab)")]
        public Renderer cupRenderer;
        public Renderer liquidRenderer;
        public Renderer foamRenderer;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        CupPickup _cup;
        MaterialPropertyBlock _mpb;
        Vector3 _cupScale, _liquidScale, _liquidPos, _foamPos;
        bool _inHand;
        Transform _lastParent;
        bool _lastFilled;
        OrderType _lastType;
        bool _visualApplied;

        public bool HasDrink => _cup != null && _cup.isFilled;
        public bool InHand => _inHand;
        public string Label => HasDrink ? drinkType.DisplayName() : "Empty cup";

        void Awake()
        {
            _cup = GetComponent<CupPickup>();
            _mpb = new MaterialPropertyBlock();
            if (cupRenderer != null) _cupScale = cupRenderer.transform.localScale;
            if (liquidRenderer != null)
            {
                _liquidScale = liquidRenderer.transform.localScale;
                _liquidPos = liquidRenderer.transform.localPosition;
            }
            if (foamRenderer != null) _foamPos = foamRenderer.transform.localPosition;
        }

        /// <summary>Called when the machine fills the cup and by add-on stations.</summary>
        public void SetDrink(OrderType t)
        {
            drinkType = t;
            ApplyVisual();
            if (_inHand) UIEvents.SetHeldItem(Label, HasDrink ? "Ready to serve" : "Fill it at the machine");
        }

        /// <summary>Old name used by DrinkSelectorStation (keys 1-4); same as SetDrink.</summary>
        public void AssignDrinkType(OrderType t) => SetDrink(t);

        void Update()
        {
            if (transform.parent != _lastParent)
            {
                _lastParent = transform.parent;
                bool nowInHand = ComputeInHand();
                if (nowInHand != _inHand)
                {
                    _inHand = nowInHand;
                    if (_inHand) UIEvents.SetHeldItem(Label, HasDrink ? "Ready to serve" : "Fill it at the machine");
                    else if (UIEvents.CurrentHeldName == Label) UIEvents.ClearHeldItem();
                }
            }

            if (!_visualApplied || _lastFilled != HasDrink || _lastType != drinkType)
            {
                ApplyVisual();
                if (_inHand) UIEvents.SetHeldItem(Label, HasDrink ? "Ready to serve" : "Fill it at the machine");
            }
        }

        bool ComputeInHand()
        {
            return GetComponentInParent<PlayerMovement>() != null && GetComponentInParent<ServingTray>() == null;
        }

        void ApplyVisual()
        {
            _visualApplied = true;
            _lastFilled = HasDrink;
            _lastType = drinkType;

            bool filled = HasDrink;
            Color cupTint = filled ? Color.Lerp(Color.white, drinkType.Color(), 0.9f) : Color.white;
            Color liquid = new Color(0.30f, 0.16f, 0.07f);
            float foamSize = 0f;
            Vector3 size = Vector3.one; // espresso: small cup, crema only

            switch (drinkType)
            {
                case OrderType.Espresso:
                    size = new Vector3(0.8f, 0.8f, 0.8f);
                    liquid = new Color(0.36f, 0.20f, 0.09f);
                    break;
                case OrderType.Americano:
                    size = new Vector3(1.15f, 1.25f, 1.15f);
                    liquid = new Color(0.10f, 0.06f, 0.03f);
                    break;
                case OrderType.Cappuccino:
                    size = new Vector3(1.15f, 1.0f, 1.15f);
                    liquid = new Color(0.55f, 0.36f, 0.20f);
                    foamSize = 0.95f;
                    break;
                case OrderType.Latte:
                    size = new Vector3(0.95f, 1.5f, 0.95f);
                    liquid = new Color(0.82f, 0.64f, 0.44f);
                    foamSize = 0.45f;
                    break;
            }
            if (!filled) size = Vector3.one;

            if (cupRenderer != null)
            {
                cupRenderer.transform.localScale = Vector3.Scale(_cupScale, size);
                SetColor(cupRenderer, cupTint);
            }

            // liquid is a flat disc: keep it at the same relative height inside the resized cup
            float baseY = cupRenderer != null ? cupRenderer.transform.localPosition.y : 0f;
            if (liquidRenderer != null)
            {
                var lt = liquidRenderer.transform;
                lt.localScale = new Vector3(_liquidScale.x * size.x, _liquidScale.y, _liquidScale.z * size.z);
                lt.localPosition = new Vector3(_liquidPos.x, baseY + (_liquidPos.y - baseY) * size.y, _liquidPos.z);
                SetColor(liquidRenderer, liquid);
            }

            if (foamRenderer != null)
            {
                bool showFoam = filled && foamSize > 0f;
                foamRenderer.gameObject.SetActive(showFoam);
                if (showFoam)
                {
                    var ft = foamRenderer.transform;
                    ft.localScale = new Vector3(_liquidScale.x * size.x * foamSize, _liquidScale.y, _liquidScale.z * size.z * foamSize);
                    ft.localPosition = new Vector3(_foamPos.x, baseY + (_foamPos.y - baseY) * size.y, _foamPos.z);
                    SetColor(foamRenderer, new Color(0.97f, 0.95f, 0.90f));
                }
            }

            ApplyDecoration(filled ? drinkType : (OrderType?)null);
        }

        // Garnish that makes each drink readable from across the room: cocoa dusting on a cappuccino, a straw in a latte.
        Renderer _cocoa, _straw;

        void ApplyDecoration(OrderType? drink)
        {
            bool cocoa = drink == OrderType.Cappuccino && foamRenderer != null;
            bool straw = drink == OrderType.Latte && cupRenderer != null;
            if (_cocoa != null) _cocoa.gameObject.SetActive(cocoa);
            if (_straw != null) _straw.gameObject.SetActive(straw);

            if (cocoa)
            {
                if (_cocoa == null) _cocoa = MakeGarnish("Cocoa", PrimitiveType.Cylinder);
                var fb = foamRenderer.bounds;
                float d = Mathf.Min(fb.size.x, fb.size.z) * 0.5f;
                _cocoa.transform.position = new Vector3(fb.center.x, fb.max.y, fb.center.z);
                SetWorldScale(_cocoa.transform, new Vector3(d, 0.003f, d)); // flat dusting disc (cylinder is 2 units tall)
                SetColor(_cocoa, new Color(0.36f, 0.20f, 0.10f));
            }
            if (straw)
            {
                if (_straw == null) _straw = MakeGarnish("Straw", PrimitiveType.Cylinder);
                var cb = cupRenderer.bounds;
                float h = cb.size.y;
                float r = Mathf.Min(cb.size.x, cb.size.z) * 0.07f;
                // leaning against the rim, poking out above the glass
                _straw.transform.rotation = transform.rotation * Quaternion.Euler(0f, 0f, 14f);
                _straw.transform.position = cb.center + transform.right * (cb.extents.x * 0.35f) + Vector3.up * (h * 0.32f);
                SetWorldScale(_straw.transform, new Vector3(r, h * 0.62f, r)); // cylinder is 2 units tall
                SetColor(_straw, Indigo.UI.UITheme.Accent);
            }
        }

        Renderer MakeGarnish(string name, PrimitiveType shape)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            Destroy(go.GetComponent<Collider>()); // decoration only, must not block pickups or triggers
            go.transform.SetParent(transform, true);
            var r = go.GetComponent<Renderer>();
            if (liquidRenderer != null) r.sharedMaterial = liquidRenderer.sharedMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        static void SetWorldScale(Transform t, Vector3 world)
        {
            var p = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(world.x / Mathf.Max(1e-5f, p.x), world.y / Mathf.Max(1e-5f, p.y), world.z / Mathf.Max(1e-5f, p.z));
        }

        void SetColor(Renderer r, Color c)
        {
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColor, c);
            r.SetPropertyBlock(_mpb);
        }

        void OnDestroy()
        {
            if (_inHand && UIEvents.CurrentHeldName == Label) UIEvents.ClearHeldItem();
        }

        // ---- helpers for whoever needs the player's cups ----

        /// <summary>Filled cups the player carries: the one in hand first, then those on the tray.</summary>
        public static List<CupOrderBridge> CarriedFilled()
        {
            var result = new List<CupOrderBridge>();
            var player = Object.FindAnyObjectByType<PlayerMovement>();
            if (player == null) return result;
            var all = player.GetComponentsInChildren<CupOrderBridge>();
            foreach (var c in all) if (c.HasDrink && c.ComputeInHand()) result.Add(c);
            foreach (var c in all) if (c.HasDrink && !c.ComputeInHand()) result.Add(c);
            return result;
        }

        public static CupOrderBridge InPlayerHand()
        {
            var player = Object.FindAnyObjectByType<PlayerMovement>();
            if (player == null) return null;
            foreach (var c in player.GetComponentsInChildren<CupOrderBridge>())
                if (c.ComputeInHand()) return c;
            return null;
        }

        /// <summary>Removes a cup the player served; frees the arm if it was in hand.</summary>
        public void Consume()
        {
            if (ComputeInHand())
            {
                var arm = GetComponentInParent<ArmOverride>();
                if (arm != null) arm.isHoldingRight = false;
            }
            Destroy(gameObject);
        }
    }
}

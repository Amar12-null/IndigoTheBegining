using UnityEngine;
using UnityEngine.UI;
using Indigo.Customers;
using Indigo.Integration;
using Indigo.UI;

namespace Indigo.Game
{
    /// <summary>
    /// First-serve walkthrough: reads the game state each frame and shows the next step under the day timer.
    /// Only appears in a fresh game (nobody served yet) and hides itself after the first served guest.
    /// </summary>
    public class TutorialHUD : MonoBehaviour
    {
        public CoffeeMachineSlot machine;
        public float doneMessageSeconds = 6f;

        Text _text;
        GameObject _panel;
        float _doneTimer = -1f;

        void Start()
        {
            if (MoneyManager.CustomersServed > 0 || machine == null) { enabled = false; return; }
            Build();
        }

        void Update()
        {
            if (_text == null) return;

            if (_doneTimer >= 0f)
            {
                _doneTimer += Time.unscaledDeltaTime;
                if (_doneTimer > doneMessageSeconds) { Destroy(_panel); enabled = false; }
                return;
            }

            if (MoneyManager.CustomersServed > 0)
            {
                _text.text = "Nice! Faster service = bigger tips.  Press B for the shop.";
                _doneTimer = 0f;
                return;
            }

            _text.text = CurrentStep();
        }

        string CurrentStep()
        {
            OrderType? wanted = null;
            foreach (var t in OrderRegistry.Tickets)
                if (t.State == OrderRegistry.TicketState.Taken) { wanted = t.Order; break; }

            if (wanted == null)
                return OrderRegistry.Tickets.Count == 0
                    ? "Wait for a guest to sit down…"
                    : "1. Walk to a waiting guest and press E to take the order";

            var carried = CupOrderBridge.CarriedFilled();
            if (carried.Count > 0)
            {
                var cup = carried[0];
                if (cup.drinkType == wanted.Value) return "6. Bring the " + wanted.Value.DisplayName() + " to the guest and press E";
                if (cup.drinkType == OrderType.Espresso)
                    return "5. Turn it into " + wanted.Value.DisplayName() + ": hold E at the " + StationName(wanted.Value) + " jug (back shelf)";
                return "Wrong drink — throw it in the trash (E) and make a " + wanted.Value.DisplayName();
            }

            var pf = machine.portafilter != null ? machine.portafilter : machine.playerHand.GetComponentInChildren<PortafilterPickup>();
            bool pfOnMachine = machine.portafilter != null;
            bool ground = pf != null && pf.currentState == PortafilterPickup.PortafilterState.GroundCoffee;
            bool cupOnMachine = false, filledOnMachine = false;
            foreach (var slot in machine.cupSlots)
            {
                var c = slot.GetComponentInChildren<CupPickup>();
                if (c == null) continue;
                cupOnMachine = true;
                if (c.isFilled) filledOnMachine = true;
            }

            if (filledOnMachine) return "5. Take the cup off the machine (E)";
            if (pfOnMachine && ground && cupOnMachine) return "4. Hold the LEFT MOUSE button at the machine to brew espresso";
            if (pfOnMachine && ground) return "3. Take an empty cup from the stack (E) and put it on the machine (E)";
            if (!pfOnMachine && ground) return "3. Attach the portafilter to the machine (E)";
            if (!pfOnMachine && pf != null) return "2. Hold E at the grinder to grind coffee";
            return "2. Take the portafilter off the coffee machine (E)";
        }

        static string StationName(OrderType t)
        {
            switch (t)
            {
                case OrderType.Americano:  return "HOT WATER";
                case OrderType.Cappuccino: return "MILK FOAM";
                case OrderType.Latte:      return "STEAMED MILK";
                default: return "";
            }
        }

        void Build()
        {
            var hud = GameUI.Instance != null ? GameUI.Instance.transform.Find("GameUI_Canvas/HUD") : null;
            if (hud == null) { enabled = false; return; }

            _panel = UIFactory.Panel("TutorialPanel", hud, UITheme.Background, 14);
            var rt = (RectTransform)_panel.transform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, -112);
            rt.sizeDelta = new Vector2(760, 64);

            var stripe = UIFactory.Panel("Stripe", _panel.transform, UITheme.Accent, 2);
            var sRt = (RectTransform)stripe.transform;
            sRt.anchorMin = new Vector2(0, 0); sRt.anchorMax = new Vector2(0, 1);
            sRt.pivot = new Vector2(0, 0.5f); sRt.sizeDelta = new Vector2(5, 0);

            var caption = UIFactory.Label("Caption", _panel.transform, "HOW TO SERVE", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.UpperLeft);
            var cRt = caption.rectTransform;
            cRt.anchorMin = new Vector2(0, 1); cRt.anchorMax = new Vector2(1, 1); cRt.pivot = new Vector2(0, 1);
            cRt.anchoredPosition = new Vector2(20, -6); cRt.sizeDelta = new Vector2(-30, 18);

            _text = UIFactory.Label("Step", _panel.transform, "", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.LowerLeft);
            var tRt = _text.rectTransform;
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(20, 8); tRt.offsetMax = new Vector2(-14, -20);
        }
    }
}

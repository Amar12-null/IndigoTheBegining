using System;
using UnityEngine;
using UnityEngine.UI;
using Indigo.Customers;
using Indigo.Integration;
using Indigo.Shop;
using Indigo.UI;

namespace Indigo.Game
{
    /// <summary>
    /// First-run tutorial, before day 1 starts: walk, take an order, make an espresso, serve, get paid, visit the shop.
    /// Every step ends only when the player actually does it (read from game state, no "Next" button).
    /// Skippable with T, remembered in PlayerPrefs, replayable from Settings.
    /// </summary>
    public class TutorialHUD : MonoBehaviour
    {
        const string DoneKey = "indigo.tutorial.done";

        public CoffeeMachineSlot machine;
        public KeyCode skipKey = KeyCode.T;
        public float outroSeconds = 9f;

        public static TutorialHUD Instance { get; private set; }

        /// <summary>True once the tutorial was finished or skipped.</summary>
        public static bool Done => PlayerPrefs.GetInt(DoneKey, 0) == 1;

        /// <summary>Clears the "done" flag. Returns true when the tutorial will start in this scene right away.</summary>
        public static bool Replay()
        {
            PlayerPrefs.SetInt(DoneKey, 0);
            PlayerPrefs.Save();
            if (Instance == null) return false;
            Instance.Begin();
            return true;
        }

        struct Step
        {
            public Func<string> Text;
            public Func<bool> IsDone;
            public Func<Transform> Target; // where the arrow points, may return null
            public Action OnEnter;
        }

        Step[] _steps;
        int _index = -1;
        bool _running;
        float _outroTimer = -1f;

        Transform _player;
        Vector3 _startPos;
        Customer _guest;
        int _servedAtStart, _balanceBeforeServe, _paid;
        ShopPanel _shop;
        ShopTrigger _register;
        CoffeeGrinder _grinder;
        CupSpawner _cups;

        RectTransform _panel;
        Text _text, _progress;
        RectTransform _marker;
        Camera _cam;

        public bool IsRunning => _running;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; DayHUD.Override = null; }

        void Start()
        {
            if (machine == null) { enabled = false; return; }
            var pm = FindAnyObjectByType<PlayerMovement>();
            _player = pm != null ? pm.transform : null;
            _shop = FindAnyObjectByType<ShopPanel>();
            _register = FindAnyObjectByType<ShopTrigger>();
            _grinder = Nearest<CoffeeGrinder>(machine.transform.position);
            _cups = Nearest<CupSpawner>(machine.transform.position);
            BuildSteps();
            Build();
            if (!Done) Begin();
        }

        public void Begin()
        {
            if (_panel == null) return;
            _running = true;
            _outroTimer = -1f;
            _panel.gameObject.SetActive(true);
            var dm = DayManager.Instance;
            if (dm != null && dm.Phase == DayManager.DayPhase.PreDay)
            {
                dm.HoldPreDay = true; // the first day waits until the tutorial is over
                DayHUD.Override = "Tutorial";
            }
            Enter(0);
        }

        void Finish(bool skipped)
        {
            _running = false;
            PlayerPrefs.SetInt(DoneKey, 1);
            PlayerPrefs.Save();
            if (_guest != null) _guest.neverImpatient = false;
            if (DayManager.Instance != null) DayManager.Instance.HoldPreDay = false;
            DayHUD.Override = null;
            SetMarker(null);

            _text.text = skipped
                ? "Tutorial skipped. You can replay it any time from Settings."
                : "Press Enter to open the café! Americano, Cappuccino, Latte: brew an espresso, then hold E at the jug of the same colour.";
            _progress.text = "";
            _skipGroup.SetActive(false);
            _text.rectTransform.offsetMax = new Vector2(-UITheme.Pad, -10); // progress and skip are gone: use the full width
            PlacePanel(false);
            _outroTimer = 0f;
        }

        void Update()
        {
            if (_panel == null) return;

            if (_outroTimer >= 0f)
            {
                _outroTimer += Time.unscaledDeltaTime;
                if (_outroTimer > outroSeconds) { _panel.gameObject.SetActive(false); _outroTimer = -1f; }
                return;
            }
            if (!_running) return;
            // Paused menus stop the tutorial, except the shop, which is one of its steps
            if (UIEvents.IsPaused && !(_shop != null && _shop.IsOpen)) return;

            if (Input.GetKeyDown(skipKey)) { Finish(skipped: true); return; }
            PlacePanel(_shop != null && _shop.IsOpen);

            var step = _steps[_index];
            if (step.IsDone())
            {
                if (_index + 1 >= _steps.Length) { Finish(skipped: false); return; }
                Enter(_index + 1);
                return;
            }
            _text.text = step.Text();
            SetMarker(step.Target?.Invoke());
        }

        void LateUpdate()
        {
            if (_marker == null || !_marker.gameObject.activeSelf) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            var dir = _marker.position - _cam.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) _marker.rotation = Quaternion.LookRotation(dir);
        }

        void Enter(int index)
        {
            _index = index;
            _steps[index].OnEnter?.Invoke();
            _text.text = _steps[index].Text();
            _progress.text = (index + 1) + " / " + _steps.Length;
            _skipGroup.SetActive(true);
            _text.rectTransform.offsetMax = new Vector2(-140, -10);
        }

        // ── steps ──────────────────────────────────────────────────────────────────

        void BuildSteps()
        {
            _steps = new[]
            {
                new Step {
                    OnEnter = () => _startPos = _player != null ? _player.position : Vector3.zero,
                    Text = () => "Walk with W A S D (hold Shift to run). Move the mouse to look around.",
                    IsDone = () => _player == null || Vector3.Distance(Flat(_player.position), Flat(_startPos)) > 2.5f },
                new Step {
                    OnEnter = SpawnGuest,
                    Text = () => "A guest is coming in. Wait until they sit down.",
                    IsDone = () => !GuestGone() && (_guest.CanTakeOrder() || _guest.OrderTaken) },
                new Step {
                    Text = () => "Walk up to the guest with the order bubble and press E to take the order.",
                    IsDone = () => !GuestGone() && _guest.OrderTaken },
                new Step {
                    Text = () => "Go behind the counter and follow the arrow to the coffee machine. Press E to take the portafilter off.",
                    IsDone = () => !PortafilterOnMachine() || Ground(),
                    Target = () => machine.transform },
                new Step {
                    Text = () => "Hold the LEFT MOUSE button at the grinder to grind coffee into the portafilter.",
                    IsDone = Ground,
                    Target = () => _grinder != null ? _grinder.transform : null },
                new Step {
                    Text = () => "Press E at the machine to attach the portafilter.",
                    IsDone = () => PortafilterOnMachine() && Ground(),
                    Target = () => machine.transform },
                new Step {
                    Text = () => "Take an empty cup from the stack (E).",
                    IsDone = () => CupOnMachine(out _) || CupOrderBridge.InPlayerHand() != null,
                    Target = () => _cups != null ? _cups.transform : null },
                new Step {
                    Text = () => "Press E at the machine to put the cup under the spout.",
                    IsDone = () => CupOnMachine(out _) || CupOrderBridge.CarriedFilled().Count > 0,
                    Target = () => machine.transform },
                new Step {
                    Text = () => "Click the LEFT MOUSE button at the machine: it brews the espresso on its own.",
                    IsDone = () => (CupOnMachine(out bool filled) && filled) || CupOrderBridge.CarriedFilled().Count > 0,
                    Target = () => machine.transform },
                new Step {
                    Text = () => "Press E to take the espresso.",
                    IsDone = () => CupOrderBridge.CarriedFilled().Count > 0,
                    Target = () => machine.transform },
                new Step {
                    OnEnter = () => { _servedAtStart = MoneyManager.CustomersServed; _balanceBeforeServe = MoneyManager.Balance; },
                    Text = () => "Bring the espresso to your guest (the bubble with the green tick) and press E to serve it.",
                    IsDone = () =>
                    {
                        if (MoneyManager.CustomersServed <= _servedAtStart) return false;
                        _paid = MoneyManager.Balance - _balanceBeforeServe;
                        return true;
                    } },
                new Step {
                    Text = () => "Paid: +$" + _paid + "! Guests pay for the drink plus a tip; faster service means a bigger tip. Go to the cash register and press B to open the shop.",
                    IsDone = () => _shop == null || _shop.IsOpen,
                    Target = () => _register != null ? _register.transform : null },
                new Step {
                    Text = () => "Spend tips on upgrades and new drinks here. Press B again to close the shop.",
                    IsDone = () => _shop == null || !_shop.IsOpen },
            };
        }

        void SpawnGuest()
        {
            if (_guest != null) return;
            var spawner = FindAnyObjectByType<CustomerSpawner>();
            _guest = spawner != null ? spawner.SpawnOne() : null;
            if (_guest == null) return;
            _guest.ForceOrder(OrderType.Espresso);
            _guest.neverImpatient = true;
        }

        /// <summary>True when there is no guest even after trying to send a new one.</summary>
        bool GuestGone()
        {
            if (_guest != null) return false;
            SpawnGuest();
            return _guest == null;
        }

        PortafilterPickup Portafilter() => machine.portafilter != null
            ? machine.portafilter
            : (machine.playerHand != null ? machine.playerHand.GetComponentInChildren<PortafilterPickup>() : null);

        bool PortafilterOnMachine() => machine.portafilter != null;

        bool Ground()
        {
            var pf = Portafilter();
            return pf != null && pf.currentState == PortafilterPickup.PortafilterState.GroundCoffee;
        }

        bool CupOnMachine(out bool filled)
        {
            filled = false;
            bool any = false;
            foreach (var slot in machine.cupSlots)
            {
                var c = slot != null ? slot.GetComponentInChildren<CupPickup>() : null;
                if (c == null) continue;
                any = true;
                if (c.isFilled) filled = true;
            }
            return any;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static T Nearest<T>(Vector3 to) where T : Component
        {
            T best = null;
            float bestD = float.MaxValue;
            foreach (var c in FindObjectsByType<T>(FindObjectsInactive.Exclude))
            {
                float d = (c.transform.position - to).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        // ── UI ─────────────────────────────────────────────────────────────────────

        GameObject _skipGroup;

        void Build()
        {
            var hud = GameUI.Instance != null ? GameUI.Instance.transform.Find("GameUI_Canvas/HUD") : null;
            if (hud == null) { enabled = false; return; }

            const float w = 760f, h = 96f;
            var go = UIFactory.Panel("TutorialPanel", hud, UITheme.Background, UITheme.RadiusCard);
            // Bottom centre above the interaction prompt: the top of the screen is where guests and their bubbles are
            _panel = UIFactory.Place((RectTransform)go.transform, 0.5f, 0f, new Vector2(0, BottomY), new Vector2(w, h));
            UIFactory.AddDropShadow(_panel, new Vector2(0, -4), 0.35f, UITheme.RadiusCard + 4, 12f);

            _text = UIFactory.Label("Step", _panel, "", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            _text.font = UITheme.UIFontBold;
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            var tRt = _text.rectTransform;
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(UITheme.Pad + 4, 10); tRt.offsetMax = new Vector2(-140, -10);

            _progress = UIFactory.Label("Progress", _panel, "", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.MiddleRight);
            UIFactory.Place(_progress.rectTransform, 1f, 1f, new Vector2(-UITheme.Pad, -14), new Vector2(100, 24));

            _skipGroup = new GameObject("SkipHint", typeof(RectTransform));
            _skipGroup.transform.SetParent(_panel, false);
            UIFactory.Place((RectTransform)_skipGroup.transform, 1f, 0f, new Vector2(-UITheme.Pad, 14), new Vector2(100, 32));
            var skip = UIFactory.Label("Skip", _skipGroup.transform, "Skip", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.MiddleRight);
            UIFactory.Place(skip.rectTransform, 1f, 0.5f, Vector2.zero, new Vector2(44, 28));
            var cap = UIFactory.KeyCap("SkipKey", _skipGroup.transform, skipKey.ToString());
            UIFactory.Place((RectTransform)cap.transform, 1f, 0.5f, new Vector2(-52, 0), new Vector2(32, 32));

            _panel.gameObject.SetActive(false);
            BuildMarker();
        }

        /// <summary>Bottom centre normally; at the top, above the shop's scrim, while the shop is a tutorial step.</summary>
        void PlacePanel(bool overShop)
        {
            if (overShop == _panelOnTop) return;
            _panelOnTop = overShop;
            // Opaque on top: it sits over the Day card, which must not show through
            _panel.GetComponent<UnityEngine.UI.Image>().color = overShop ? UITheme.Panel : UITheme.Background;
            var size = _panel.sizeDelta;
            if (overShop)
            {
                UIFactory.Place(_panel, 0.5f, 1f, new Vector2(0, -UITheme.Margin), size);
                var link = _panel.GetComponent<UIShadowLink>();
                if (link != null && link.shadow != null) link.shadow.transform.SetAsLastSibling();
                _panel.SetAsLastSibling();
            }
            else UIFactory.Place(_panel, 0.5f, 0f, new Vector2(0, BottomY), size);
        }

        bool _panelOnTop;
        const float BottomY = 96 + 60 + UITheme.Gap + 8; // above the interaction prompt

        void BuildMarker()
        {
            var go = new GameObject("TutorialMarker", typeof(RectTransform), typeof(Canvas));
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _marker = (RectTransform)go.transform;
            _marker.sizeDelta = new Vector2(100, 100);
            _marker.localScale = Vector3.one * 0.006f;
            var arrow = UIFactory.Icon("Arrow", _marker, UIIcons.Chevron, UITheme.Accent, 100);
            UIFactory.StretchToParent(arrow.rectTransform);
            go.SetActive(false);
        }

        void SetMarker(Transform target)
        {
            if (_marker == null) return;
            if (target == null) { _marker.gameObject.SetActive(false); return; }
            _marker.gameObject.SetActive(true);
            float top;
            var r = target.GetComponentInChildren<Renderer>();
            top = r != null ? r.bounds.max.y + 0.45f : target.position.y + 1.5f;
            float bob = Mathf.Sin(Time.unscaledTime * 4f) * 0.1f;
            _marker.position = new Vector3(target.position.x, top + bob, target.position.z);
        }
    }
}

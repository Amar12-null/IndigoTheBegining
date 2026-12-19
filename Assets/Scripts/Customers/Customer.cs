using UnityEngine;
using UnityEngine.AI;

namespace Indigo.Customers
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class Customer : MonoBehaviour
    {
        public enum State
        {
            Entering,
            Seeking,
            Sitting,
            WaitingForOrderTaken,
            WaitingForDrink,
            Drinking,
            Leaving,
            Done,
        }

        [Header("Refs")]
        public Animator animator;
        public Transform headAnchor;

        [Tooltip("Drag-dropuj 9 stickman prefabova ovdje. Customer će nasumično odabrati jedan kao vizual. Ako je prazno, koristi se postojeći child model.")]
        public GameObject[] visualVariants;

        [Tooltip("Controller sa Speed (float) i Sit (bool) parametrima; zamjenjuje controller na izabranom vizualu.")]
        public RuntimeAnimatorController animatorController;

        [Tooltip("Lokalna pozicija/skala vizuala unutar Customer objekta.")]
        public Vector3 visualOffset = Vector3.zero;
        public float visualScale = 1f;

        [Tooltip("Nasumične boje odjeće (tint) da se gosti razlikuju na prvi pogled.")]
        public Color[] tints;

        [Header("Movement")]
        public float arrivalDistance = 0.4f;

        [Header("Behaviour")]
        public float drinkingDuration = 6f;
        public float leaveAfterNoTableDelay = 3f;
        [Tooltip("Ako ne stigne do stola/izlaza za ovoliko sekundi, teleportuje se (zaštita od zaglavljivanja).")]
        public float stuckTimeout = 25f;

        [Header("Patience (seconds)")]
        [Tooltip("Koliko sekundi NPC čeka da igrač uzme narudžbu prije nego što ode ljut.")]
        public float maxOrderWait = 30f;

        [Tooltip("Koliko sekundi NPC čeka da igrač donese piće nakon uzimanja narudžbe.")]
        public float maxDeliveryWait = 45f;

        [Tooltip("Iznad ovog % preostalog strpljenja, NPC je Happy (puna napojnica).")]
        [Range(0f, 1f)] public float happyThreshold = 0.65f;

        [Tooltip("Iznad ovog % preostalog strpljenja (i ispod happy), NPC je Neutral (normalna napojnica).")]
        [Range(0f, 1f)] public float neutralThreshold = 0.30f;

        [Header("Order")]
        public OrderType[] possibleOrders = { OrderType.Espresso, OrderType.Cappuccino, OrderType.Latte, OrderType.Americano };

        public State CurrentState { get; private set; } = State.Entering;
        public OrderType Order { get; private set; }
        public Table CurrentTable { get; private set; }
        public bool OrderTaken { get; private set; }

        public float PatienceRemaining { get; private set; }
        public float PatienceMax { get; private set; }
        public float PatienceFraction => PatienceMax > 0f ? Mathf.Clamp01(PatienceRemaining / PatienceMax) : 0f;
        public Satisfaction CurrentSatisfaction => SatisfactionForFraction(PatienceFraction);

        private NavMeshAgent _agent;
        private Transform _exitPoint;
        private OrderBubble _bubble;
        private float _stateTimer;

        /// <summary>Tutorial guest: never runs out of patience.</summary>
        [HideInInspector] public bool neverImpatient;

        public void ForceOrder(OrderType order) => Order = order;

        public void Init(Transform exitPoint)
        {
            _exitPoint = exitPoint;
            var menu = new System.Collections.Generic.List<OrderType>();
            if (possibleOrders != null)
                foreach (var o in possibleOrders) if (Indigo.Shop.Upgrades.IsOnMenu(o)) menu.Add(o);
            Order = menu.Count > 0 ? menu[Random.Range(0, menu.Count)] : OrderType.Espresso;
        }

        private bool _hasSpeed, _hasSit;
        private string _sitParam = "Sit"; // our controller uses "Sit", Amar's uses "IsSitting"
        private float _moveTimer;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            SpawnRandomVisual();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                if (animatorController != null) animator.runtimeAnimatorController = animatorController;
                animator.applyRootMotion = false; // NavMeshAgent moves us, not the clips
                foreach (var p in animator.parameters)
                {
                    if (p.name == "Speed") _hasSpeed = true;
                    if (p.name == "Sit" || p.name == "IsSitting") { _hasSit = true; _sitParam = p.name; }
                }
            }
        }

        static readonly System.Collections.Generic.List<int> _variantsInUse = new System.Collections.Generic.List<int>();
        int _variant = -1;

        void SpawnRandomVisual()
        {
            if (visualVariants == null || visualVariants.Length == 0) return;
            // Prefer a look nobody in the café has right now, so two identical guests never sit side by side
            var free = new System.Collections.Generic.List<int>();
            for (int i = 0; i < visualVariants.Length; i++) if (!_variantsInUse.Contains(i)) free.Add(i);
            _variant = free.Count > 0 ? free[Random.Range(0, free.Count)] : Random.Range(0, visualVariants.Length);
            _variantsInUse.Add(_variant);
            var prefab = visualVariants[_variant];
            if (prefab == null) return;
            var visual = Instantiate(prefab, transform);
            visual.transform.localPosition = visualOffset;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * visualScale;

            if (tints != null && tints.Length > 0)
            {
                var tint = tints[Random.Range(0, tints.Length)];
                var mpb = new MaterialPropertyBlock();
                foreach (var r in visual.GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", tint);
                    mpb.SetColor("_Color", tint);
                    r.SetPropertyBlock(mpb);
                }
            }
        }

        void Start()
        {
            EnterShop();
        }

        void Update()
        {
            if (Indigo.UI.UIEvents.IsPaused) return;

            UpdateAnimator();

            switch (CurrentState)
            {
                case State.Entering: TickEntering(); break;
                case State.Seeking: TickSeeking(); break;
                case State.Sitting: TickSitting(); break;
                case State.WaitingForOrderTaken: TickWaitingForOrder(); break;
                case State.WaitingForDrink: TickWaitingForDrink(); break;
                case State.Drinking: TickDrinking(); break;
                case State.Leaving: TickLeaving(); break;
            }
        }

        void TickEntering()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f) GoLeave(angry: false);
        }

        void EnterShop()
        {
            var table = TableManager.Instance != null ? TableManager.Instance.FindFreeTable() : null;
            if (table == null)
            {
                _stateTimer = leaveAfterNoTableDelay;
                CurrentState = State.Entering;
                return;
            }

            if (!table.TryReserve(this))
            {
                _stateTimer = leaveAfterNoTableDelay;
                CurrentState = State.Entering;
                return;
            }

            CurrentTable = table;
            _agent.SetDestination(table.SeatPosition);
            _moveTimer = 0f;
            CurrentState = State.Seeking;
        }

        void TickSeeking()
        {
            if (CurrentTable == null) { GoLeave(angry: false); return; }
            _moveTimer += Time.deltaTime;
            if (_moveTimer > stuckTimeout || (!_agent.pathPending && _agent.remainingDistance <= arrivalDistance))
            {
                SitDown();
            }
        }

        void SitDown()
        {
            // Seat is inside the chair (off the NavMesh): hand control from the agent to us while seated.
            _agent.ResetPath();
            _agent.enabled = false;
            transform.SetPositionAndRotation(CurrentTable.SeatPosition, CurrentTable.SeatRotation);
            if (_hasSit) animator.SetBool(_sitParam, true);
            CurrentState = State.Sitting;
            _stateTimer = 0.6f;
        }

        void TickSitting()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                ShowOrderBubble();
                StartPatience(maxOrderWait * DayPatience() + Indigo.Shop.Upgrades.PatienceBonusSeconds());
                CurrentState = State.WaitingForOrderTaken;
            }
        }

        static float DayPatience()
        {
            var dm = Indigo.Game.DayManager.Instance;
            return dm != null ? dm.PatienceMultiplier : 1f;
        }

        void StartPatience(float duration)
        {
            PatienceMax = duration;
            PatienceRemaining = duration;
        }

        void TickPatience()
        {
            if (PatienceRemaining <= 0f || neverImpatient) return;
            PatienceRemaining -= Time.deltaTime;
            if (PatienceRemaining < 0f) PatienceRemaining = 0f;
        }

        void TickWaitingForOrder()
        {
            TickPatience();
            if (PatienceRemaining <= 0f) GoLeave(angry: true);
        }

        void TickWaitingForDrink()
        {
            TickPatience();
            if (PatienceRemaining <= 0f) GoLeave(angry: true);
        }

        void TickDrinking()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f) GoLeave(angry: false);
        }

        void TickLeaving()
        {
            if (_exitPoint == null) { Finish(); return; }
            _moveTimer += Time.deltaTime;
            if (_moveTimer > stuckTimeout) { Finish(); return; }
            if (_agent.enabled && !_agent.pathPending && _agent.remainingDistance <= arrivalDistance) Finish();
        }

        void ShowOrderBubble()
        {
            if (_bubble != null) return;
            _bubble = OrderBubble.Spawn(this);
            OrderRegistry.Add(this, Order);
        }

        void HideOrderBubble()
        {
            if (_bubble != null)
            {
                Destroy(_bubble.gameObject);
                _bubble = null;
            }
        }

        public bool TryTakeOrder()
        {
            if (CurrentState != State.WaitingForOrderTaken) return false;
            OrderTaken = true;
            CurrentState = State.WaitingForDrink;
            StartPatience(maxDeliveryWait * DayPatience() + Indigo.Shop.Upgrades.PatienceBonusSeconds());
            if (_bubble != null) _bubble.MarkOrderTaken();
            OrderRegistry.SetState(this, OrderRegistry.TicketState.Taken);
            return true;
        }

        public bool TryDeliver(OrderType delivered)
        {
            if (CurrentState != State.WaitingForDrink) return false;
            if (delivered != Order) return false;

            var sat = CurrentSatisfaction;
            int payout = ComputePayout(Order, sat);

            HideOrderBubble();
            CurrentState = State.Drinking;
            _stateTimer = drinkingDuration;
            OrderRegistry.Remove(this);

            if (payout > 0) MoneyManager.AddTip(payout, transform.position + Vector3.up * 2.0f, sat);
            return true;
        }

        /// <summary>Closing time: leave without counting as a lost (angry) guest.</summary>
        public void LeaveCalmly()
        {
            if (CurrentState == State.Leaving || CurrentState == State.Done) return;
            OrderRegistry.Remove(this);
            GoLeave(angry: false);
        }

        public bool CanTakeOrder() => CurrentState == State.WaitingForOrderTaken;
        public bool CanDeliver()   => CurrentState == State.WaitingForDrink;

        void GoLeave(bool angry)
        {
            if (angry) MoneyManager.NotifyAngryLeave(transform.position + Vector3.up * 2.0f);
            HideOrderBubble();
            OrderRegistry.Remove(this); // a guest walking out can no longer be served: drop the ticket now
            if (CurrentTable != null)
            {
                CurrentTable.Release(this);
                CurrentTable = null;
            }
            CurrentState = State.Leaving;
            _moveTimer = 0f;
            if (_hasSit) animator.SetBool(_sitParam, false);
            if (!_agent.enabled)
            {
                if (NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas))
                    transform.position = hit.position;
                _agent.enabled = true;
            }
            if (!_agent.isOnNavMesh) { Finish(); return; }
            _agent.isStopped = false;
            if (_exitPoint != null) _agent.SetDestination(_exitPoint.position);
        }

        void Finish()
        {
            CurrentState = State.Done;
            HideOrderBubble();
            if (CurrentTable != null)
            {
                CurrentTable.Release(this);
                CurrentTable = null;
            }
            Destroy(gameObject);
        }

        void UpdateAnimator()
        {
            if (animator == null || !_hasSpeed) return;
            float speed = _agent.enabled ? _agent.velocity.magnitude : 0f;
            animator.SetFloat("Speed", speed);
        }

        Satisfaction SatisfactionForFraction(float frac)
        {
            float happyAdj = happyThreshold + Indigo.Shop.Upgrades.HappyThresholdAdjust();
            if (frac >= happyAdj) return Satisfaction.Happy;
            if (frac >= neutralThreshold) return Satisfaction.Neutral;
            if (frac > 0f) return Satisfaction.Annoyed;
            return Satisfaction.Angry;
        }

        int ComputePayout(OrderType order, Satisfaction sat)
        {
            float baseAmount = order.BasePrice();
            float multiplier = sat.TipMultiplier() * Indigo.Shop.Upgrades.TipMultiplier();
            return Mathf.Max(0, Mathf.RoundToInt(baseAmount * multiplier));
        }

        void OnDestroy()
        {
            if (_variant >= 0) _variantsInUse.Remove(_variant);
            if (CurrentTable != null) CurrentTable.Release(this);
            HideOrderBubble();
            OrderRegistry.Remove(this);
        }
    }
}

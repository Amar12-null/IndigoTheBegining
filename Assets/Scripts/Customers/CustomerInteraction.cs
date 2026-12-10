using UnityEngine;
using Indigo.Integration;
using Indigo.Interaction;

namespace Indigo.Customers
{
    [RequireComponent(typeof(Customer))]
    public class CustomerInteraction : MonoBehaviour, IInteractable
    {
        [Tooltip("KeyCode za interakciju (preuzimanje narudžbe / dostava).")]
        public KeyCode interactKey = KeyCode.E;

        private Customer _customer;
        private bool _playerNear;

        public string PromptKey => interactKey.ToString();

        public string PromptText
        {
            get
            {
                if (_customer.CanTakeOrder()) return "Take order";
                if (_customer.CanDeliver() && CupOrderBridge.CarriedFilled().Count > 0)
                    return "Serve " + _customer.Order.DisplayName();
                return null;
            }
        }

        void Awake()
        {
            _customer = GetComponent<Customer>();
        }

        void Update()
        {
            if (!_playerNear || !Input.GetKeyDown(interactKey) || !InteractionFocus.Is(this)) return;

            if (_customer.CanTakeOrder()) _customer.TryTakeOrder();
            else if (_customer.CanDeliver()) TryServe();
        }

        /// <summary>Serves the matching cup from hand or tray; says so when the player brought the wrong drink.</summary>
        void TryServe()
        {
            var cups = CupOrderBridge.CarriedFilled();
            if (cups.Count == 0) return;

            foreach (var cup in cups)
            {
                if (cup.drinkType != _customer.Order) continue;
                if (_customer.TryDeliver(cup.drinkType)) cup.Consume();
                return;
            }

            MoneyPopup.Spawn(transform.position + Vector3.up * 2.4f,
                "Wrong drink! Wants " + _customer.Order.DisplayName(), new Color(1f, 0.45f, 0.40f));
            if (Indigo.Audio.SoundManager.Instance != null)
                Indigo.Audio.SoundManager.Instance.Play(Indigo.Audio.SfxId.CustomerAngry);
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

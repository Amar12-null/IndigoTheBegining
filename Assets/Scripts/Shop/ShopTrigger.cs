using UnityEngine;
using Indigo.Interaction;

namespace Indigo.Shop
{
    /// <summary>Zone at the cash register: the shop key only opens the shop while the player stands here.</summary>
    public class ShopTrigger : MonoBehaviour, IInteractable
    {
        /// <summary>True while the player is inside any register zone (read by ShopPanel).</summary>
        public static bool PlayerAtRegister => _inside > 0;
        static int _inside;

        private ShopPanel _shopPanel;
        private bool _isPlayerNear;

        public string PromptKey => _shopPanel != null ? _shopPanel.toggleKey.ToString() : "B";
        public string PromptText => _shopPanel != null && !_shopPanel.IsOpen ? "Open shop" : null;

        void Start()
        {
            _shopPanel = FindAnyObjectByType<ShopPanel>();
        }

        static bool IsPlayer(Collider c) => c.CompareTag("Player") || c.GetComponent<CharacterController>() != null;

        private void OnTriggerEnter(Collider other)
        {
            if (_isPlayerNear || !IsPlayer(other)) return;
            _isPlayerNear = true;
            _inside++;
            InteractionFocus.Enter(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_isPlayerNear || !IsPlayer(other)) return;
            Leave();
        }

        void OnDisable() { if (_isPlayerNear) Leave(); }

        void Leave()
        {
            _isPlayerNear = false;
            _inside--;
            InteractionFocus.Exit(this);
        }
    }
}

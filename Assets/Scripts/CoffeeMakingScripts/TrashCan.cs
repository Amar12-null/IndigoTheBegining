using UnityEngine;
using Indigo.Interaction;

public class TrashCan : MonoBehaviour, IInteractable
{
    public Transform playerHand; // Referenca na ruku igrača da provjerimo šta drži

    private bool playerNear = false;

    public string PromptKey => "E";

    public string PromptText
    {
        get
        {
            if (playerHand.GetComponentInChildren<CupPickup>() != null) return "Throw cup away";
            var pf = playerHand.GetComponentInChildren<PortafilterPickup>();
            if (pf != null && pf.currentState == PortafilterPickup.PortafilterState.UsedCoffee) return "Empty portafilter";
            return null;
        }
    }

    void Update()
    {
        if (!playerNear || !Input.GetKeyDown(KeyCode.E) || !InteractionFocus.Is(this)) return;

        CupPickup heldCup = playerHand.GetComponentInChildren<CupPickup>();
        if (heldCup != null)
        {
            Destroy(heldCup.gameObject);
            var arm = playerHand.GetComponentInParent<ArmOverride>();
            if (arm != null) arm.isHoldingRight = false;
            return;
        }

        var pf = playerHand.GetComponentInChildren<PortafilterPickup>();
        if (pf != null && pf.currentState == PortafilterPickup.PortafilterState.UsedCoffee)
        {
            pf.EmptyCoffee();
            Indigo.Audio.SoundManager.Sfx(Indigo.Audio.SfxId.Drop); // knock-out against the bin
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerNear = true;
        InteractionFocus.Enter(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerNear = false;
        InteractionFocus.Exit(this);
    }
}

using UnityEngine;
using Indigo.Interaction;

public class TrayStation : MonoBehaviour, IInteractable
{
    [Header("Poveznica sa tacnom")]
    public ServingTray servingTrayScript; // Ovdje uvuci tacnu iz hijerarhije

    private bool isPlayerNear = false;

    public string PromptKey => "E";
    public string PromptText => servingTrayScript != null ? servingTrayScript.PromptText() : null;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        isPlayerNear = true;
        InteractionFocus.Enter(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        isPlayerNear = false;
        InteractionFocus.Exit(this);
    }

    private void Update()
    {
        if (isPlayerNear && servingTrayScript != null && Input.GetKeyDown(KeyCode.E) && InteractionFocus.Is(this))
            servingTrayScript.InteractWithTray();
    }
}

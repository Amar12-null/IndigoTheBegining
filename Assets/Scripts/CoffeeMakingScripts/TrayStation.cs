using UnityEngine;
using Indigo.Interaction;

public class TrayStation : MonoBehaviour, IInteractable
{
    [Header("Poveznica sa tacnom")]
    public ServingTray servingTrayScript; // Ovdje uvuci tacnu iz hijerarhije

    private bool isPlayerNear = false;

    static bool Unlocked => Indigo.Shop.Upgrades.IsOwned(Indigo.Shop.UpgradeId.ServingTray);

    public string PromptKey => Unlocked ? "E" : "";
    public string PromptText => !Unlocked ? "Tray locked: buy it in the shop"
        : servingTrayScript != null ? servingTrayScript.PromptText() : null;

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
        if (isPlayerNear && Unlocked && servingTrayScript != null && Input.GetKeyDown(KeyCode.E) && InteractionFocus.Is(this))
            servingTrayScript.InteractWithTray();
    }
}

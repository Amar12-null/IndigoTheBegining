using UnityEngine;
using Indigo.Interaction;

public class CoffeeGrinder : MonoBehaviour, IInteractable
{
    public Transform playerHand; // Referenca na desnu ruku

    public float timeToGrind = 1.5f; // Koliko sekundi držiš E
    private float currentGrindTimer = 0f;
    private bool playerNear = false;

    public string PromptKey => "E";

    float GrindTime => timeToGrind * Indigo.Shop.Upgrades.GrindTimeMultiplier();

    public string PromptText
    {
        get
        {
            if (HeldGrindable() == null) return null;
            return currentGrindTimer > 0f
                ? "Grinding... " + Mathf.RoundToInt(currentGrindTimer / GrindTime * 100f) + "%"
                : "Hold: grind coffee";
        }
    }

    PortafilterPickup HeldGrindable()
    {
        var pf = playerHand.GetComponentInChildren<PortafilterPickup>();
        if (pf == null) return null;
        return pf.currentState == PortafilterPickup.PortafilterState.Empty
            || pf.currentState == PortafilterPickup.PortafilterState.UsedCoffee ? pf : null;
    }

    void Update()
    {
        if (!playerNear) return;

        var pf = HeldGrindable();
        if (pf != null && InteractionFocus.Is(this) && Input.GetKey(KeyCode.E)) // GetKey znači da DRŽIŠ tipku
        {
            if (currentGrindTimer == 0f) Indigo.Audio.SoundManager.Sfx(Indigo.Audio.SfxId.Grind);
            currentGrindTimer += Time.deltaTime;
            if (currentGrindTimer >= GrindTime)
            {
                pf.FillWithCoffee(); // mijenja state i pali vizual
                currentGrindTimer = 0f;
            }
        }
        else currentGrindTimer = 0f; // Resetujemo ako pustiš E prerano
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

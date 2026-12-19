using UnityEngine;
using Indigo.Interaction;
using Indigo.Machines;

public class CoffeeGrinder : MonoBehaviour, IInteractable
{
    public Transform playerHand; // Referenca na desnu ruku

    [Header("Mlin Postavke")]
    public float timeToGrind = 1.5f; // Koliko sekundi držiš lijevi klik
    public Vector3 uiLocalOffset = new Vector3(0f, 1.0f, 0f);

    [Header("Audio")]
    [Tooltip("Pravi zvuk mlina; prazno = kratki Grind efekat iz SoundManagera.")]
    public AudioSource grinderAudio;

    private float currentGrindTimer = 0f;
    private bool playerNear = false;
    private MachineProgressWorldUI _progressUI;

    public string PromptKey => "M1";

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

    void Start()
    {
        _progressUI = MachineProgressWorldUI.Create(transform, uiLocalOffset);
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
        if (pf != null && InteractionFocus.Is(this) && Input.GetMouseButton(0)) // drži lijevi klik
        {
            if (currentGrindTimer == 0f) StartSound();
            currentGrindTimer += Time.deltaTime;
            bool done = currentGrindTimer >= GrindTime;
            if (_progressUI != null) _progressUI.UpdateProgress(currentGrindTimer / GrindTime, done);
            if (done)
            {
                pf.FillWithCoffee(); // mijenja state i pali vizual
                ResetGrind();
            }
        }
        else if (currentGrindTimer > 0f) ResetGrind(); // pustio prerano ili se odmakao
    }

    void StartSound()
    {
        if (grinderAudio == null) { Indigo.Audio.SoundManager.Sfx(Indigo.Audio.SfxId.Grind); return; }
        grinderAudio.pitch = 1f / Indigo.Shop.Upgrades.GrindTimeMultiplier(); // faster grinder sounds faster
        grinderAudio.Play();
    }

    void ResetGrind()
    {
        currentGrindTimer = 0f;
        if (_progressUI != null) _progressUI.UpdateProgress(0f);
        if (grinderAudio != null) grinderAudio.Stop();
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
        ResetGrind();
        InteractionFocus.Exit(this);
    }
}

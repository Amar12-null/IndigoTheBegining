using UnityEngine;
using Indigo.Interaction;
using Indigo.Machines;

public class CoffeeMachineSlot : MonoBehaviour, IInteractable
{
    [Header("Portafilter Postavke")]
    public PortafilterPickup portafilter; // Trenutni portafilter na aparatu (skripta ga sama popunjava)
    public Transform portafilterSlot;     // Mjesto (prazan objekat) gdje se portafilter kači na aparat

    [Header("Multi-Cup Postavke")]
    public Transform[] cupSlots;

    [Header("Player & UI Postavke")]
    public Transform playerHand;
    public float brewTime = 3f;
    public Vector3 uiLocalOffset = new Vector3(0f, 1.2f, 0f);

    [Header("Audio")]
    [Tooltip("Pravi zvuk aparata; prazno = BrewStart efekat iz SoundManagera.")]
    public AudioSource machineAudio;

    private float currentBrewTimer = 0f;
    private bool playerNear = false;
    private bool _isBrewing = false; // one click starts it; the machine then brews on its own
    private MachineProgressWorldUI _progressUI;

    void Start()
    {
        _progressUI = MachineProgressWorldUI.Create(transform, uiLocalOffset);
    }

    public string PromptKey => _isBrewing ? "" : CanBrew() ? "LMB" : "E";

    float BrewTime => brewTime * Indigo.Shop.Upgrades.BrewTimeMultiplier();

    public string PromptText
    {
        get
        {
            if (_isBrewing) return "Brewing... " + Mathf.RoundToInt(currentBrewTimer / BrewTime * 100f) + "%";
            if (CanBrew()) return "Click: brew espresso";

            var heldCup = playerHand.GetComponentInChildren<CupPickup>();
            var heldPf = playerHand.GetComponentInChildren<PortafilterPickup>();
            if (heldPf != null) return portafilter == null ? "Attach portafilter" : null;
            if (heldCup != null) return GetEmptyCupSlot() != null && !heldCup.isFilled ? "Place cup" : null;
            if (GetReadyCup() != null) return "Take cup";
            if (portafilter != null) return "Remove portafilter";
            return null;
        }
    }

    void Update()
    {
        // 3. Brewing runs on its own, even after the player walks away
        if (_isBrewing) TickBrew();

        if (!playerNear) return;

        // 1. POSTAVLJANJE I UZIMANJE STVARI (Tipka E) - blokirano dok aparat kuva
        if (Input.GetKeyDown(KeyCode.E) && !_isBrewing && InteractionFocus.Is(this))
        {
            CupPickup heldCup = playerHand.GetComponentInChildren<CupPickup>();
            PortafilterPickup heldPortafilter = playerHand.GetComponentInChildren<PortafilterPickup>();
            ArmOverride arm = playerHand.GetComponentInParent<ArmOverride>();

            // Slučaj A: Držiš PORTAFILTER -> Stavi ga na aparat
            if (heldPortafilter != null && portafilter == null)
            {
                portafilter = heldPortafilter;
                portafilter.transform.SetParent(portafilterSlot);
                portafilter.transform.localPosition = Vector3.zero;
                portafilter.transform.localRotation = Quaternion.identity;
                portafilter.isOnMachine = true;
                portafilter.isPickedUp = false;
                if (arm != null) arm.isHoldingRight = false;
                PlaySfx(Indigo.Audio.SfxId.Place);
            }
            // Slučaj B: Držiš PRAZNU ŠOLJICU -> Stavi je na aparat (puna šolja ostaje u ruci)
            else if (heldCup != null && !heldCup.isFilled)
            {
                Transform emptySlot = GetEmptyCupSlot();
                if (emptySlot != null)
                {
                    heldCup.PutOnMachine(emptySlot);
                    if (arm != null) arm.isHoldingRight = false;
                }
            }
            // Slučaj C: RUKE SU PRAZNE -> Uzmi nešto sa aparata
            else if (heldCup == null && heldPortafilter == null)
            {
                CupPickup readyCup = GetReadyCup();

                // Prioritet 1: Uzmi kafu ako je ima
                if (readyCup != null)
                {
                    readyCup.transform.SetParent(playerHand);
                    readyCup.transform.localPosition = Vector3.zero;
                    readyCup.transform.localRotation = Quaternion.identity;
                    readyCup.isPickedUp = true;
                    readyCup.isOnMachine = false;
                    if (arm != null) arm.isHoldingRight = true;
                    PlaySfx(Indigo.Audio.SfxId.Pickup);
                    if (_progressUI != null) _progressUI.UpdateProgress(0f);
                }
                // Prioritet 2: Ako nema kafe za uzeti, skini portafilter
                else if (portafilter != null)
                {
                    portafilter.transform.SetParent(playerHand);
                    portafilter.transform.localPosition = Vector3.zero;
                    portafilter.transform.localRotation = Quaternion.identity;
                    portafilter.isOnMachine = false;
                    portafilter.isPickedUp = true;
                    if (arm != null) arm.isHoldingRight = true;
                    portafilter = null;
                    PlaySfx(Indigo.Audio.SfxId.Pickup);
                    if (_progressUI != null) _progressUI.UpdateProgress(0f);
                }
            }
        }

        // 2. KUHANJE: jedan lijevi klik pokreće aparat
        if (!_isBrewing && CanBrew() && Input.GetMouseButtonDown(0) && InteractionFocus.Is(this))
        {
            _isBrewing = true;
            currentBrewTimer = 0f;
            if (machineAudio != null)
            {
                machineAudio.pitch = 1f / Indigo.Shop.Upgrades.BrewTimeMultiplier(); // turbo machine sounds faster
                machineAudio.Play();
            }
            else PlaySfx(Indigo.Audio.SfxId.BrewStart);
        }
    }

    void TickBrew()
    {
        if (Indigo.UI.UIEvents.IsPaused) return;
        currentBrewTimer += Time.deltaTime;
        bool done = currentBrewTimer >= BrewTime;
        if (_progressUI != null) _progressUI.UpdateProgress(currentBrewTimer / BrewTime, done);
        if (!done) return;

        _isBrewing = false;
        currentBrewTimer = 0f;
        if (portafilter != null)
        {
            FillAllCups();
            portafilter.currentState = PortafilterPickup.PortafilterState.UsedCoffee;
            if (portafilter.coffeeVisual != null) portafilter.coffeeVisual.SetActive(false);
        }
        // the real machine clip ends with its own "ding"; the fallback needs one
        if (machineAudio == null) PlaySfx(Indigo.Audio.SfxId.BrewDone);
    }

    bool CanBrew()
    {
        return !_isBrewing
            && portafilter != null
            && portafilter.currentState == PortafilterPickup.PortafilterState.GroundCoffee
            && HasUnfilledCup();
    }

    static void PlaySfx(Indigo.Audio.SfxId id) => Indigo.Audio.SoundManager.Sfx(id);

    private Transform GetEmptyCupSlot()
    {
        foreach (Transform slot in cupSlots)
            if (slot.childCount == 0) return slot;
        return null;
    }

    private CupPickup GetReadyCup()
    {
        foreach (Transform slot in cupSlots)
        {
            if (slot.childCount > 0)
            {
                CupPickup cup = slot.GetComponentInChildren<CupPickup>();
                if (cup != null && cup.isFilled) return cup;
            }
        }
        foreach (Transform slot in cupSlots)
        {
            if (slot.childCount > 0) return slot.GetComponentInChildren<CupPickup>();
        }
        return null;
    }

    private bool HasUnfilledCup()
    {
        foreach (Transform slot in cupSlots)
        {
            if (slot.childCount > 0)
            {
                CupPickup cup = slot.GetComponentInChildren<CupPickup>();
                if (cup != null && !cup.isFilled) return true;
            }
        }
        return false;
    }

    private void FillAllCups()
    {
        foreach (Transform slot in cupSlots)
        {
            if (slot.childCount == 0) continue;
            CupPickup cup = slot.GetComponentInChildren<CupPickup>();
            if (cup == null || cup.isFilled) continue;
            cup.FillCoffee();
            var bridge = cup.GetComponent<Indigo.Integration.CupOrderBridge>();
            if (bridge != null) bridge.SetDrink(Indigo.Customers.OrderType.Espresso);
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

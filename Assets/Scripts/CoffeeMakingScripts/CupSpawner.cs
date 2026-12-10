using UnityEngine;
using Indigo.Interaction;

public class CupSpawner : MonoBehaviour, IInteractable
{
    public GameObject cupPrefab;     // Prefab šoljice
    public Transform spawnPoint;     // Mjesto gdje šoljica stoji
    public Transform playerHand;     // HandPoint od igrača

    private GameObject currentCupOnTable;
    private bool playerNear = false;

    public string PromptKey => "E";

    public string PromptText => HandsFree() && currentCupOnTable != null ? "Take empty cup" : null;

    bool HandsFree()
    {
        return playerHand.GetComponentInChildren<CupPickup>() == null
            && playerHand.GetComponentInChildren<PortafilterPickup>() == null;
    }

    void Start()
    {
        SpawnNewCup(); // Na početku odmah stvorimo jednu šolju
    }

    void Update()
    {
        if (!playerNear || !Input.GetKeyDown(KeyCode.E) || !InteractionFocus.Is(this)) return;
        if (!HandsFree() || currentCupOnTable == null) return;

        CupPickup cupScript = currentCupOnTable.GetComponent<CupPickup>();
        cupScript.handPoint = playerHand; // Dajemo šolji informaciju gdje je ruka
        cupScript.PickUp();
        SpawnNewCup(); // Čim je podigneš, stvara se nova!
    }

    void SpawnNewCup()
    {
        currentCupOnTable = Instantiate(cupPrefab, spawnPoint.position, spawnPoint.rotation);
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

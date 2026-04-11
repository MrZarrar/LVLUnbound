using UnityEngine;
using UnityEngine.InputSystem;

// Handles NPC interaction - shows a prompt when the player is in range and
// opens the dialogue system on E press. Drives NPC animations via events
// from GameManager so the NPC reacts to which node is being shown.
public class NPC : MonoBehaviour
{
    [SerializeField] private string npcName = "Villager";
    [SerializeField] private GameObject interactPromptPrefab;
    [SerializeField] private DialogueNode[] dialogueTree;
    [SerializeField] private Animator npcAnimator;

    private bool playerInRange = false;
    private PlayerInput playerInput;
    private GameObject promptInstance;
    private bool _hasGreeted = false;



    void Start()
    {
        if (npcAnimator == null)
            npcAnimator = GetComponent<Animator>();
    }

    void OnEnable()
    {
        GameManager.OnNodeShown    += HandleNodeShown;
        GameManager.OnDialogueClosed += HandleDialogueClosed;
    }

    void OnDisable()
    {
        GameManager.OnNodeShown    -= HandleNodeShown;
        GameManager.OnDialogueClosed -= HandleDialogueClosed;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = true;
        playerInput = other.GetComponentInParent<PlayerInput>() ?? other.GetComponent<PlayerInput>();

        if (interactPromptPrefab != null)
        {
            promptInstance = Instantiate(interactPromptPrefab, transform.position + Vector3.up * 2.5f, Quaternion.identity, transform);
            var label = promptInstance.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (label != null) label.text = $"Talk to {npcName} (E)";
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;
        playerInput = null;
        if (promptInstance != null) { Destroy(promptInstance); promptInstance = null; }
        GameManager.instance?.CloseDialogue();
        if (npcAnimator != null)
            npcAnimator.SetInteger("IdleIndex", Random.Range(0, 3));
    }

    void Update()
    {
        if (!playerInRange || playerInput == null) return;
        if (GameManager.instance != null && GameManager.instance.IsDialogueOpen) return;
        Character character = playerInput.GetComponent<Character>();
        if (character != null && character.isFlying) return;
        if (playerInput.actions["Interact"].WasPressedThisFrame())
            GameManager.instance?.ShowDialogue(dialogueTree);
    }

    void HandleNodeShown(DialogueNode node)
    {
        if (npcAnimator == null) return;

        if (!_hasGreeted)
        {
            _hasGreeted = true;
            npcAnimator.SetTrigger("Greet");
            return;
        }

        if (node.isSecret)
        {
            npcAnimator.SetTrigger("Secret");
        }
        else
        {
            npcAnimator.SetInteger("TalkIndex", Random.Range(0, 3));
            npcAnimator.SetTrigger("Talk");
        }
    }

    void HandleDialogueClosed()
    {
        if (npcAnimator == null) return;
        npcAnimator.SetTrigger("Goodbye");
        _hasGreeted = false;
    }
}

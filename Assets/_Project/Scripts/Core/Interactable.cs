using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SphereCollider))]
public class Interactable : MonoBehaviour
{
    [Header("Interação")]
    public TextMeshProUGUI promptText;
    public DialogueData dialogue;

    [Header("Orientação durante o diálogo")]
    public bool facePlayer = true;
    public Transform visualRoot;
    public float turnSpeed = 240f;
    public float visualYawOffset;

    private InputAction interactAction;
    private bool playerInRange;
    private Transform nearbyPlayer;

    private void Awake()
    {
        SphereCollider trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        interactAction = InputSystem.actions.FindAction("Interact");
        if (visualRoot == null)
            visualRoot = transform.Find("Model");

        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (facePlayer && visualRoot != null && nearbyPlayer != null && DialogueUI.Instance != null &&
            DialogueUI.Instance.IsConversationWith(transform))
        {
            Vector3 direction = Vector3.ProjectOnPlane(nearbyPlayer.position - visualRoot.position, Vector3.up);
            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion target = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, visualYawOffset, 0f);
                visualRoot.rotation = Quaternion.RotateTowards(visualRoot.rotation, target, turnSpeed * Time.deltaTime);
            }
        }
        bool canInteract = playerInRange &&
                           !DialogueUI.Busy &&
                           !ChapterMenus.BlocksGameplay && !ChapterMenus.JustClosed &&
                           (ChapterProgression.Instance == null || !ChapterProgression.Instance.GameplayLocked) &&
                           DialogueUI.Instance != null &&
                           dialogue != null;

        if (promptText != null && promptText.gameObject.activeSelf != canInteract)
            promptText.gameObject.SetActive(canInteract);

        if (canInteract && interactAction != null && interactAction.WasPressedThisFrame())
        {
            if (promptText != null)
                promptText.gameObject.SetActive(false);
            DialogueUI.Instance.Open(dialogue, transform);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            nearbyPlayer = other.transform;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInRange = false;
    }

    private void OnDisable()
    {
        playerInRange = false;
        nearbyPlayer = null;
        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }
}

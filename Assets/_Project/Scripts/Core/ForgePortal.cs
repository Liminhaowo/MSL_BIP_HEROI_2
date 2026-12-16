using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ForgePortal : MonoBehaviour
{
    [Header("Destino e interação")]
    public Transform destination;
    public float interactionRadius = 2.5f;
    public float transitionSeconds = 0.3f;

    [Header("Sinalização do portal")]
    public Color lockedColor = new Color(0.75f, 0.08f, 0.12f);
    public Color readyColor = new Color(0.08f, 0.8f, 1f);
    public Color transitionColor = new Color(1f, 0.68f, 0.16f);
    [Min(0f)] public float pulseSpeed = 2f;

    private PlayerMovement player;
    private Health playerHealth;
    private InputAction interact;
    private bool transitioning;
    private Coroutine transferRoutine;
    private bool fadingOut;
    private float fadeStarted;
    private GUIStyle promptStyle;
    private LineRenderer ring;
    private MaterialPropertyBlock ringProperties;
    private MaterialPropertyBlock originalProperties;
    private Color originalStartColor;
    private Color originalEndColor;
    private float originalWidth;

    private void Start()
    {
        if (ChapterProgression.Instance != null) ChapterProgression.Instance.RegisterForgePortal();
        GameObject actor = GameObject.FindGameObjectWithTag("Player");
        if (actor != null) { player = actor.GetComponent<PlayerMovement>(); playerHealth = actor.GetComponent<Health>(); }
        interact = InputSystem.actions != null ? InputSystem.actions.FindAction("Interact") : null;
        ring = GetComponent<LineRenderer>();
        if (ring != null)
        {
            originalWidth = ring.widthMultiplier;
            originalStartColor = ring.startColor;
            originalEndColor = ring.endColor;
            originalProperties = new MaterialPropertyBlock();
            ringProperties = new MaterialPropertyBlock();
            ring.GetPropertyBlock(originalProperties);
        }
    }

    private bool Nearby => player != null && Vector3.Distance(player.transform.position, transform.position) <= Mathf.Max(0.1f, interactionRadius);

    private void Update()
    {
        UpdateRing();
        if (transitioning || !Nearby || destination == null || interact == null || !interact.WasPressedThisFrame() ||
            DialogueUI.Busy || ChapterMenus.BlocksGameplay || ChapterMenus.JustClosed || !Application.isFocused || Time.timeScale <= 0f ||
            playerHealth == null || playerHealth.Current <= 0 || ChapterProgression.Instance == null || !ChapterProgression.Instance.ForgeAccessible)
            return;
        transferRoutine = StartCoroutine(Transfer());
    }

    private void UpdateRing()
    {
        if (ring == null || ringProperties == null) return;
        bool available = ChapterProgression.Instance != null && ChapterProgression.Instance.ForgeAccessible;
        Color color = transitioning ? transitionColor : available ? readyColor : lockedColor;
        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * Mathf.Max(0f, pulseSpeed));
        ring.startColor = ring.endColor = color;
        ring.widthMultiplier = originalWidth * pulse;
        ring.GetPropertyBlock(ringProperties);
        ringProperties.SetColor("_BaseColor", color);
        ringProperties.SetColor("_EmissionColor", color * pulse);
        ring.SetPropertyBlock(ringProperties);
    }

    private IEnumerator Transfer()
    {
        transitioning = true;
        fadingOut = false;
        fadeStarted = Time.unscaledTime;
        player.SetTransferLock(true);
        yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, transitionSeconds));
        if (player != null && playerHealth != null && playerHealth.Current > 0 && destination != null &&
            !ChapterMenus.BlocksGameplay && !DialogueUI.Busy && Application.isFocused &&
            ChapterProgression.Instance != null && ChapterProgression.Instance.ForgeAccessible && TryFindFloor(out Vector3 position))
        {
            if (player.TransferTo(position, destination.rotation))
            {
                Camera mainCamera = Camera.main;
                BipCamera camera = mainCamera != null ? mainCamera.GetComponent<BipCamera>() : null;
                if (camera != null) camera.SnapToTarget();
                ChapterProgression.Instance.MarkForgeReached();
            }
        }
        fadingOut = true;
        fadeStarted = Time.unscaledTime;
        yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, transitionSeconds));
        FinishTransfer();
    }

    private void FinishTransfer()
    {
        if (transitioning && player != null) player.SetTransferLock(false);
        transitioning = false;
        transferRoutine = null;
    }

    private bool TryFindFloor(out Vector3 position)
    {
        position = destination.position;
        RaycastHit[] hits = Physics.RaycastAll(position + Vector3.up * 3f, Vector3.down, 8f, PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.normal.y < 0.7f || hit.collider.GetComponentInParent<Health>() != null) continue;
            position = hit.point + Vector3.up * 0.04f;
            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller == null) return false;
            float radius = Mathf.Max(0.01f, controller.radius - controller.skinWidth);
            float half = Mathf.Max(0f, controller.height * 0.5f - radius);
            Vector3 center = position + controller.center;
            Collider[] overlaps = Physics.OverlapCapsule(center + Vector3.up * half, center - Vector3.up * half,
                radius, PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore);
            foreach (Collider overlap in overlaps)
            {
                if (overlap.transform.IsChildOf(player.transform)) continue;
                Debug.LogWarning("Destino do portal está obstruído por " + overlap.name, this);
                return false;
            }
            return true;
        }
        Debug.LogWarning("O portal não encontrou piso válido no destino.", this);
        return false;
    }

    private void OnGUI()
    {
        if (transitioning)
        {
            float progress = Mathf.Clamp01((Time.unscaledTime - fadeStarted) / Mathf.Max(0.05f, transitionSeconds));
            Color before = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, fadingOut ? 1f - progress : progress);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = before;
            return;
        }
        if (!Nearby || DialogueUI.Busy || ChapterMenus.BlocksGameplay) return;
        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
            promptStyle.normal.textColor = Color.white;
        }
        bool available = ChapterProgression.Instance != null && ChapterProgression.Instance.ForgeAccessible;
        string text = available ? "[E] ENTRAR NA FORJA" : "PORTAL BLOQUEADO — RETORNE AO ARCANO";
        GUI.Box(new Rect(Screen.width * 0.5f - 230f, Screen.height * 0.74f, 460f, 42f), text, promptStyle);
    }

    private void OnDisable()
    {
        if (transferRoutine != null) StopCoroutine(transferRoutine);
        FinishTransfer();
        if (ring != null && originalProperties != null)
        {
            ring.widthMultiplier = originalWidth;
            ring.startColor = originalStartColor;
            ring.endColor = originalEndColor;
            ring.SetPropertyBlock(originalProperties);
        }
    }
}

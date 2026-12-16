using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-50)]
public sealed class BipCamera : MonoBehaviour
{
    [Header("Câmera")]
    public Transform target;
    public Vector3 offset = new Vector3(0f, 3.4f, -6.5f);
    public float targetHeight = 1.25f;
    public float followSpeed = 12f;
    public LayerMask scenery = 1;
    public float sensitivity = 0.12f;
    public float minPitch = -25f;
    public float maxPitch = 65f;
    public float distance = 6.5f;
    public float aimDistance = 3f;
    public float shoulderOffset = 0.65f;
    public float cameraRadius = 0.2f;
    public float aimRange = 100f;

    public bool IsAiming { get; private set; }
    public bool CursorLocked => cursorLocked;
    public bool CapturedThisFrame { get; private set; }
    private float yaw;
    private float pitch = 12f;
    private bool cursorLocked;
    private Camera viewCamera;
    private InputAction lookAction;
    private bool cinematicShotRequested;
    private Transform cinematicFocus;
    private Vector3 cinematicFocusOffset;
    private Vector3 cinematicPoint;
    private bool cinematicUsesPoint;
    private float cinematicDistance = 8f;
    private float cinematicAngle;
    private float cinematicBlend;
    private const float CinematicBlendSpeed = 2.5f;
    private const string SensitivityKey = "BipRPG.CameraSensitivity";

    private void Awake()
    {
        viewCamera = GetComponent<Camera>();
        if (PlayerPrefs.HasKey(SensitivityKey)) sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey), 0.02f, 0.4f);
        lookAction = InputSystem.actions.FindAction("Look");
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = Mathf.Clamp(angles.x > 180f ? angles.x - 360f : angles.x, minPitch, maxPitch);
    }

    public void SetSensitivity(float value)
    {
        sensitivity = Mathf.Clamp(value, 0.02f, 0.4f);
        PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
    }

    private void OnEnable()
    {
        SetCursor(true);
    }

    private void OnDisable()
    {
        IsAiming = false;
        SetCursor(false);
    }

    private void Update()
    {
        CapturedThisFrame = false;
        if (ChapterMenus.BlocksGameplay || ChapterMenus.JustClosed) { IsAiming = false; return; }
        if (cinematicShotRequested) { IsAiming = false; return; }
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetCursor(false);
        if (DialogueUI.Busy)
        {
            IsAiming = false;
            return;
        }
        if (target != null && target.TryGetComponent(out PlayerMovement movement) && movement.TransferLocked)
        {
            IsAiming = false;
            return;
        }
        if (!cursorLocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            SetCursor(true);
            CapturedThisFrame = true;
            return;
        }

        IsAiming = cursorLocked && Mouse.current != null && Mouse.current.rightButton.isPressed;
        if (!cursorLocked || lookAction == null)
            return;
        Vector2 look = lookAction.ReadValue<Vector2>();
        yaw += look.x * sensitivity;
        pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
    }

    private void LateUpdate()
    {
        if (target == null)
            return;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = target.position + Vector3.up * targetHeight;
        Vector3 desired = pivot + rotation * (Vector3.right * (IsAiming ? shoulderOffset : 0f) -
                                               Vector3.forward * (IsAiming ? aimDistance : distance));
        desired = ClampToScenery(pivot, desired);

        float blend = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        Vector3 normalPosition = Vector3.Lerp(transform.position, desired, blend);
        cinematicBlend = Mathf.MoveTowards(cinematicBlend,
            cinematicShotRequested ? 1f : 0f, CinematicBlendSpeed * Time.unscaledDeltaTime);

        if (cinematicBlend > 0.001f)
        {
            Vector3 focus = GetCinematicFocus();
            Vector3 horizontal = Vector3.ProjectOnPlane(focus - pivot, Vector3.up);
            if (horizontal.sqrMagnitude < 0.001f)
                horizontal = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (horizontal.sqrMagnitude < 0.001f)
                horizontal = Vector3.forward;
            horizontal.Normalize();
            horizontal = Quaternion.AngleAxis(cinematicAngle, Vector3.up) * horizontal;

            Vector3 shotPivot = Vector3.Lerp(pivot, focus, 0.5f);
            Vector3 shotPosition = shotPivot - horizontal * Mathf.Max(2f, cinematicDistance) + Vector3.up * 0.35f;
            Vector3 lookPoint = shotPivot + Vector3.up * 0.35f;
            shotPosition = ClampToScenery(shotPivot, shotPosition);
            Vector3 lookDirection = lookPoint - shotPosition;
            Quaternion shotRotation = lookDirection.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(lookDirection, Vector3.up)
                : rotation;

            normalPosition = Vector3.Lerp(normalPosition, shotPosition, cinematicBlend);
            rotation = Quaternion.Slerp(rotation, shotRotation, cinematicBlend);
        }

        transform.SetPositionAndRotation(normalPosition, rotation);
    }

    private Vector3 GetCinematicFocus()
    {
        if (cinematicFocus != null)
            return cinematicFocus.position + cinematicFocusOffset;
        if (cinematicUsesPoint)
            return cinematicPoint;
        return target.position + Vector3.up * targetHeight;
    }

    private Vector3 ClampToScenery(Vector3 pivot, Vector3 position)
    {
        Vector3 direction = position - pivot;
        if (direction.sqrMagnitude > 0.0001f &&
            Physics.SphereCast(pivot, cameraRadius, direction.normalized, out RaycastHit hit,
                direction.magnitude, scenery.value & PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore))
            return pivot + direction.normalized * Mathf.Max(0.05f, hit.distance - 0.05f);
        return position;
    }

    public void BeginCinematicFocus(Transform focus, float shotDistance, float angle = 0f)
    {
        if (focus == null) return;
        cinematicFocus = focus;
        cinematicAngle = angle;
        cinematicUsesPoint = false;
        cinematicDistance = Mathf.Max(2f, shotDistance);
        cinematicFocusOffset = Vector3.up * 1.3f;
        Renderer[] renderers = focus.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                if (renderers[i] != null && renderers[i].enabled) bounds.Encapsulate(renderers[i].bounds);
            cinematicFocusOffset = Vector3.up * Mathf.Max(0.8f, bounds.center.y - focus.position.y);
        }
        cinematicShotRequested = true;
        IsAiming = false;
    }

    public void BeginCinematicPoint(Vector3 focus, float shotDistance)
    {
        cinematicFocus = null;
        cinematicAngle = 0f;
        cinematicUsesPoint = true;
        cinematicPoint = focus;
        cinematicDistance = Mathf.Max(2f, shotDistance);
        cinematicShotRequested = true;
        IsAiming = false;
    }

    public void EndCinematicFocus()
    {
        cinematicShotRequested = false;
        cinematicFocus = null;
        cinematicUsesPoint = false;
        IsAiming = false;
    }

    public Vector3 AimPoint()
    {
        Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, aimRange, PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore);
        float closest = aimRange;
        foreach (RaycastHit hit in hits)
        {
            if (target != null && (hit.transform == target || hit.transform.IsChildOf(target)))
                continue;
            if (hit.distance < closest)
                closest = hit.distance;
        }
        return ray.GetPoint(closest);
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = target.position + Vector3.up * targetHeight;
        Vector3 desired = pivot + rotation * (Vector3.right * (IsAiming ? shoulderOffset : 0f) -
                                              Vector3.forward * (IsAiming ? aimDistance : distance));
        Vector3 direction = desired - pivot;
        if (direction.sqrMagnitude > 0.0001f && Physics.SphereCast(pivot, cameraRadius, direction.normalized,
            out RaycastHit hit, direction.magnitude, scenery.value & PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore))
            desired = pivot + direction.normalized * Mathf.Max(0.05f, hit.distance - 0.05f);
        transform.SetPositionAndRotation(desired, rotation);
    }

    private void SetCursor(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void SetMenuCursor(bool menuOpen)
    {
        IsAiming = false;
        SetCursor(!menuOpen);
        CapturedThisFrame = true;
    }

    private void OnGUI()
    {
        if (AetherHud.IsActive || !IsAiming || DialogueUI.Busy)
            return;
        Color previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.8f);
        GUI.DrawTexture(new Rect(Screen.width * 0.5f - 1f, Screen.height * 0.5f - 7f, 2f, 14f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(Screen.width * 0.5f - 7f, Screen.height * 0.5f - 1f, 14f, 2f), Texture2D.whiteTexture);
        GUI.color = previous;
    }
}

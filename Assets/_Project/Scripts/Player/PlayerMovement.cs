using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(-60)]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movimento")]
    public float speed = 6f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;
    public Transform cam;
    public Animator animator;

    [Header("Corrida e dash")]
    public float sprintMultiplier = 1.5f;
    public float dashDistance = 5f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 1.25f;
    [Header("Alinhamento visual")]
    [Min(0f)] public float runFootOffset = 0.30f;
    public bool IsDashing { get; private set; }
    public bool TransferLocked { get; private set; }
    public float DashRemaining => Mathf.Max(0f, nextDashAt - Time.time);

    private CharacterController controller;
    private Health health;
    private Vector3 verticalVelocity;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
    private InputAction dashAction;
    private float nextDashAt;
    private float dashEndAt;
    private Vector3 dashDirection;
    private LightBeam beam;
    private TrailRenderer dashTrail;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private BipCamera orbitCamera;
    private Transform visualModel;
    private Vector3 visualRestPosition;
    private bool wasGrounded;
    private bool groundStateInitialized;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        health = GetComponent<Health>();

        if (cam == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null) cam = mainCamera.transform;
        }

        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");
        sprintAction = InputSystem.actions.FindAction("Sprint");
        dashAction = InputSystem.actions.FindAction("Dash");
        beam = GetComponentInChildren<LightBeam>();
        if (animator != null && animator.transform.parent == transform && animator.transform.name == "Model")
        {
            visualModel = animator.transform;
            visualRestPosition = visualModel.localPosition;
        }
    }

    private void LateUpdate()
    {
        if (visualModel == null || animator == null || !animator.isActiveAndEnabled || animator.layerCount == 0) return;
        bool currentRun = animator.GetCurrentAnimatorStateInfo(0).IsName("Run");
        float weight = currentRun ? 1f : 0f;
        if (animator.IsInTransition(0))
        {
            bool nextRun = animator.GetNextAnimatorStateInfo(0).IsName("Run");
            float transition = Mathf.Clamp01(animator.GetAnimatorTransitionInfo(0).normalizedTime);
            weight = Mathf.Lerp(currentRun ? 1f : 0f, nextRun ? 1f : 0f, transition);
        }
        visualModel.localPosition = visualRestPosition - Vector3.up * (Mathf.Max(0f, runFootOffset) * weight);
    }

    private void OnDisable()
    {
        if (visualModel != null) visualModel.localPosition = visualRestPosition;
        if (animator != null) animator.speed = 1f;
    }

    private void Start()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
            return;
        orbitCamera = mainCamera.GetComponent<BipCamera>();
        if (orbitCamera == null)
            orbitCamera = mainCamera.gameObject.AddComponent<BipCamera>();
        if (orbitCamera.target == null)
            orbitCamera.target = transform;
        cam = orbitCamera.transform;
    }

    private void Update()
    {
        bool alive = health == null || health.Current > 0;
        bool canControl = alive && !TransferLocked && !DialogueUI.Busy && (ChapterProgression.Instance == null || !ChapterProgression.Instance.GameplayLocked) && Application.isFocused && Time.timeScale > 0f;
        Vector2 input = canControl && moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        Vector3 horizontal = Vector3.zero;

        if (cam != null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
            horizontal = forward * input.y + right * input.x;
        }
        else
        {
            horizontal = new Vector3(input.x, 0f, input.y);
        }

        if (horizontal.sqrMagnitude > 1f)
            horizontal.Normalize();

        if (!canControl)
            IsDashing = false;
        if (canControl && !IsDashing && controller.isGrounded && Time.time >= nextDashAt &&
            dashAction != null && dashAction.WasPressedThisFrame())
        {
            dashDirection = horizontal.sqrMagnitude > 0.001f ? horizontal.normalized : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            dashEndAt = Time.time + Mathf.Max(0.01f, dashDuration);
            nextDashAt = Time.time + Mathf.Max(0f, dashCooldown);
            IsDashing = true;
            if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Dash();
            if (ChapterStatistics.Instance != null) ChapterStatistics.Instance.DashUsed();
            if (beam != null) beam.StopChannel();
            if (dashTrail == null)
            {
                GameObject trailObject = new GameObject("Rastro Dash");
                trailObject.transform.SetParent(transform, false);
                trailObject.transform.localPosition = Vector3.up * 0.6f;
                dashTrail = trailObject.AddComponent<TrailRenderer>();
                dashTrail.time = 0.18f;
                dashTrail.startWidth = 0.35f;
                dashTrail.endWidth = 0f;
                dashTrail.startColor = new Color(0.4f, 0.9f, 1f, 0.8f);
                dashTrail.endColor = new Color(0.4f, 0.9f, 1f, 0f);
                PlayerCombat combat = GetComponentInChildren<PlayerCombat>();
                Renderer pulse = combat != null && combat.lightPulsePrefab != null ? combat.lightPulsePrefab.GetComponentInChildren<Renderer>() : null;
                if (pulse != null) dashTrail.sharedMaterial = pulse.sharedMaterial;
            }
            dashTrail.Clear();
            dashTrail.emitting = true;
        }
        bool sprinting = canControl && !IsDashing && sprintAction != null && sprintAction.IsPressed() &&
            (orbitCamera == null || !orbitCamera.IsAiming) && (beam == null || !beam.IsChanneling);
        Vector3 motion = IsDashing ? dashDirection * (Mathf.Max(0f, dashDistance) / Mathf.Max(0.01f, dashDuration)) :
            horizontal * speed * (sprinting ? Mathf.Max(1f, sprintMultiplier) : 1f);
        float moveTime = IsDashing ? Mathf.Min(Time.deltaTime, Mathf.Max(0f, dashEndAt - Time.time + Time.deltaTime)) : Time.deltaTime;
        CollisionFlags collisions = controller.Move((motion + verticalVelocity) * moveTime);
        bool grounded = controller.isGrounded;
        if (groundStateInitialized && !wasGrounded && grounded && verticalVelocity.y < -2f &&
            AetherSoundscape.Instance != null)
            AetherSoundscape.Instance.Land();
        wasGrounded = grounded;
        groundStateInitialized = true;
        if (IsDashing && (Time.time >= dashEndAt || (collisions & CollisionFlags.Sides) != 0))
            IsDashing = false;
        if (dashTrail != null && !IsDashing)
            dashTrail.emitting = false;

        Vector3 facing = orbitCamera != null && orbitCamera.IsAiming
            ? Vector3.ProjectOnPlane(cam.forward, Vector3.up)
            : horizontal;
        if (facing.sqrMagnitude > 0.0001f)
        {
            Quaternion target = Quaternion.LookRotation(facing);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                target,
                720f * Time.deltaTime);
        }

        if (controller.isGrounded)
        {
            if (verticalVelocity.y < 0f)
                verticalVelocity.y = -2f;

            if (canControl && !IsDashing && jumpAction != null && jumpAction.WasPressedThisFrame())
            {
                verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Jump();
            }
        }

        verticalVelocity.y += gravity * Time.deltaTime;

        if (animator != null)
        {
            AnimatorStateInfo currentState = animator.GetCurrentAnimatorStateInfo(0);
            bool runningAnimation = currentState.IsName("Run") &&
                (!animator.IsInTransition(0) || animator.GetNextAnimatorStateInfo(0).IsName("Run"));
            animator.speed = sprinting && horizontal.sqrMagnitude > 0.0001f && runningAnimation
                ? Mathf.Max(1f, sprintMultiplier) : 1f;
            float speedValue = horizontal.sqrMagnitude > 0.0001f ? 1f : 0f;
            float current = animator.GetFloat(SpeedHash);
            animator.SetFloat(SpeedHash, Mathf.MoveTowards(current, speedValue, 5f * Time.deltaTime));
        }
    }

    public void SetTransferLock(bool locked)
    {
        TransferLocked = locked;
        if (!locked) return;
        IsDashing = false;
        if (dashTrail != null) dashTrail.emitting = false;
        if (beam != null) beam.StopChannel();
    }

    public bool TransferTo(Vector3 position, Quaternion rotation)
    {
        if (controller == null || !controller.enabled || !TransferLocked) return false;
        controller.enabled = false;
        groundStateInitialized = false;
        transform.SetPositionAndRotation(position, rotation);
        verticalVelocity = Vector3.zero;
        Physics.SyncTransforms();
        controller.enabled = true;
        return true;
    }
}

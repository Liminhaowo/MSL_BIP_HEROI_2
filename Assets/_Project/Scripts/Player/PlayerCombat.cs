using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("Combate")]
    public Animator animator;
    public Transform hitPoint;
    public Transform firePoint;
    public GameObject lightPulsePrefab;
    public LayerMask enemyLayers;
    public float meleeRadius = 0.8f;
    public int meleeDamage = 20;
    [Min(0)] public int solarMeleeDamage = 35;
    public float meleeCooldown = 0.35f;
    public float pulseCooldown = 0.5f;
    public float pulseSpeed = 18f;

    private InputAction attackAction;
    private InputAction meleeAction;
    private float nextPulseTime;
    private float nextMeleeTime;
    private bool resolvingMelee;
    private BipCamera aimCamera;
    private Health ownHealth;
    private LightBeam beam;
    private PlayerMovement movement;
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private void Awake()
    {
        attackAction = InputSystem.actions.FindAction("Attack");
        meleeAction = InputSystem.actions.FindAction("Melee");
        ownHealth = GetComponentInParent<Health>();
        beam = GetComponent<LightBeam>();
        movement = GetComponentInParent<PlayerMovement>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (DialogueUI.Busy || ChapterMenus.BlocksGameplay || ChapterMenus.JustClosed || (ChapterProgression.Instance != null && ChapterProgression.Instance.GameplayLocked) || !Application.isFocused || Time.timeScale <= 0f ||
            (movement != null && (!movement.isActiveAndEnabled || movement.IsDashing || movement.TransferLocked)) || (ownHealth != null && ownHealth.Current == 0))
            return;
        if (aimCamera == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null) aimCamera = mainCamera.GetComponent<BipCamera>();
        }
        if (aimCamera != null && (!aimCamera.CursorLocked || aimCamera.CapturedThisFrame))
            return;
        if (beam != null && beam.IsChanneling)
            return;

        if (attackAction != null && (attackAction.IsPressed() || attackAction.WasPressedThisFrame()))
            FirePulse();
        if (meleeAction != null && meleeAction.WasPressedThisFrame() && Time.time >= nextMeleeTime)
        {
            nextMeleeTime = Time.time + meleeCooldown;
            if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Melee();
            resolvingMelee = true;
            DealMeleeDamage();
            resolvingMelee = false;
            if (animator != null)
                animator.SetTrigger(AttackHash);
        }
    }

    public void DealMeleeDamage()
    {
        // O dano é aplicado no comando; eventos antigos não repetem o impacto.
        if (!resolvingMelee || hitPoint == null)
            return;
        Collider[] hits = Physics.OverlapSphere(hitPoint.position, meleeRadius, enemyLayers, QueryTriggerInteraction.Ignore);
        HashSet<Health> damagedTargets = new HashSet<Health>();
        foreach (Collider hit in hits)
        {
            Health health = hit.GetComponentInParent<Health>();
            if (health == null || health == ownHealth || health.CompareTag("Player") || !damagedTargets.Add(health))
                continue;

            Vector3 origin = (movement != null ? movement.transform.position : transform.position) + Vector3.up * 0.9f;
            Vector3 target = hit.ClosestPoint(origin);
            Vector3 direction = target - origin;
            bool blocked = false;
            if (direction.sqrMagnitude > 0.0001f)
            {
                RaycastHit[] obstacles = Physics.RaycastAll(origin, direction.normalized, direction.magnitude,
                    PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore);
                foreach (RaycastHit obstruction in obstacles)
                {
                    if (obstruction.collider.GetComponentInParent<PlayerMovement>() != null ||
                        obstruction.collider.GetComponentInParent<Health>() == health)
                        continue;
                    blocked = true;
                    break;
                }
            }
            if (blocked)
                continue;
            SolarAwakening solar = GetComponentInParent<SolarAwakening>();
            int damage = solar != null && solar.Active ? solarMeleeDamage : meleeDamage;
            health.TakeDamage(damage, movement != null ? movement.gameObject : gameObject);
        }
    }

    private void FirePulse()
    {
        if (!QuestFlags.HasLightPulse || Time.time < nextPulseTime)
            return;
        if (firePoint == null || lightPulsePrefab == null)
        {
            Debug.LogError("PlayerCombat precisa de FirePoint e LightPulsePrefab.", this);
            return;
        }

        Vector3 target = aimCamera != null ? aimCamera.AimPoint() : firePoint.position + firePoint.forward * 100f;
        FaceTarget(target);
        Vector3 desired = target - firePoint.position;
        Vector3 direction = desired.sqrMagnitude > 0.0001f ? desired.normalized : firePoint.forward;

        // Confere obstáculos entre o corpo e o ponto de disparo.
        Vector3 origin = (movement != null ? movement.transform.position : transform.position) + Vector3.up * 0.9f;
        Vector3 toMuzzle = firePoint.position - origin;
        Vector3 spawn = firePoint.position;
        if (toMuzzle.sqrMagnitude > 0.0001f)
        {
            RaycastHit[] hits = Physics.SphereCastAll(origin, 0.15f, toMuzzle.normalized,
                toMuzzle.magnitude, PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.GetComponentInParent<PlayerMovement>() != null ||
                    hit.collider.GetComponentInParent<LightPulse>() != null)
                    continue;
                spawn = origin;
                break;
            }
        }

        GameObject projectile = Instantiate(lightPulsePrefab, spawn, Quaternion.LookRotation(direction));
        LightPulse pulse = projectile.GetComponent<LightPulse>();
        if (pulse == null || projectile.GetComponent<Rigidbody>() == null)
        {
            Destroy(projectile);
            Debug.LogError("O prefab LightPulse precisa de LightPulse e Rigidbody.", lightPulsePrefab);
            return;
        }
        SolarAwakening solar = GetComponentInParent<SolarAwakening>();
        if (solar != null && solar.Active) pulse.ConfigureSolar(solar.pulseDamage);
        pulse.Initialize(movement != null ? movement.transform : transform, enemyLayers, direction, pulseSpeed);
        if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Pulse();
        if (ChapterStatistics.Instance != null) ChapterStatistics.Instance.PulseFired();
        nextPulseTime = Time.time + Mathf.Max(0f, pulseCooldown);
    }


    private void FaceTarget(Vector3 target)
    {
        Transform actor = movement != null ? movement.transform : transform;
        Vector3 direction = Vector3.ProjectOnPlane(target - actor.position, Vector3.up);
        if (direction.sqrMagnitude > 0.001f)
            actor.rotation = Quaternion.LookRotation(direction);
    }

    private void OnDrawGizmosSelected()
    {
        if (hitPoint == null)
            return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(hitPoint.position, meleeRadius);
    }
}

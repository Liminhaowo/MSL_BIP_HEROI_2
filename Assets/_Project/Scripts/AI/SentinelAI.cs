using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class SentinelAI : MonoBehaviour
{
    [Header("Referências")]
    public Transform player;
    public Transform[] patrolPoints;
    public Animator animator;
    public SentinelAlertGroup alertGroup;

    [Header("Movimento")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float stoppingDistance = 1.5f;

    [Header("Visão")]
    public float visionDistance = 18f;
    [Range(0f, 180f)] public float visionAngle = 140f;
    public float eyeHeight = 1.4f;
    public LayerMask visionMask = ~0;

    [Header("Combate")]
    public float attackDistance = 2f;
    public float attackCooldown = 1.5f;
    public int attackDamage = 10;
    public float suspicionDuration = 0.6f;
    public float returnAfterLostSeconds = 4f;

    [Header("Alerta compartilhado")]
    public float alertInterval = 0.5f;
    public float approachOffset = 1.1f;

    [Header("Estabilidade da navegação")]
    public float destinationInterval = 0.25f;
    public float destinationTolerance = 0.5f;
    public float pathRetryInterval = 1f;
    public float attackExitDistance = 2.4f;
    public float attackSightGrace = 0.35f;

    public SentinelState CurrentState { get; private set; } = SentinelState.Patrulha;
    public NavMeshAgent Agent => agent;
    public int DestinationRequests { get; private set; }

    private NavMeshAgent agent;
    private Health playerHealth;
    private int patrolIndex;
    private float stateEnteredAt;
    private float lastSeenAt = float.NegativeInfinity;
    private float nextAttackAt;
    private float nextDestinationUpdateAt;
    private float nextPathRetryAt;
    private float lastDirectSightAt = float.NegativeInfinity;
    private Vector3 lastRequestedDestination;
    private bool hasRequestedDestination;
    private Vector3 lastKnownPlayerPosition;
    private bool warnedNoPatrolPoints;
    private bool warnedOffNavMesh;
    private float nextAlertAt;
    private float approachAngle;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        // A direção permanece estável mesmo quando membros do grupo morrem.
        int x = Mathf.RoundToInt(transform.position.x * 10f);
        int z = Mathf.RoundToInt(transform.position.z * 10f);
        uint hash = unchecked((uint)(x * 73856093) ^ (uint)(z * 19349663));
        approachAngle = (hash % 36000u) * 0.01f * Mathf.Deg2Rad;
        // Instâncias antigas já possuem este componente; invocações usam o prefab original.
        if (GetComponent<Health>() != null && GetComponent<DisableOnDeath>() == null)
            gameObject.AddComponent<DisableOnDeath>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        if (alertGroup == null)
            alertGroup = GetComponentInParent<SentinelAlertGroup>();
        if (alertGroup != null)
        {
            int slot = alertGroup.Register(this);
            if (slot >= 0) approachAngle = slot * 137.50776f * Mathf.Deg2Rad;
        }
    }

    private void OnDisable()
    {
        if (alertGroup != null)
            alertGroup.Unregister(this);
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player != null)
        {
            playerHealth = player.GetComponentInParent<Health>();
            if (playerHealth == null)
                playerHealth = player.GetComponent<Health>();
            lastKnownPlayerPosition = player.position;
        }

        agent.speed = patrolSpeed;
        agent.stoppingDistance = stoppingDistance;
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            patrolIndex = FindNearestPatrolPoint();
            if (patrolPoints[patrolIndex] != null && agent.isOnNavMesh)
                RequestDestination(patrolPoints[patrolIndex].position);
        }
        agent.updateRotation = true;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (ChapterProgression.Instance != null && ChapterProgression.Instance.GameplayLocked)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            return;
        }
        if (agent == null || !agent.enabled)
            return;

        if (!agent.isOnNavMesh)
        {
            if (!warnedOffNavMesh)
            {
                Debug.LogWarning($"{name} está fora da NavMesh e não pode navegar.", this);
                warnedOffNavMesh = true;
            }
            return;
        }

        if (player == null && CurrentState != SentinelState.Patrulha)
            ChangeState(SentinelState.Retornar);

        bool seesPlayer = player != null && (playerHealth == null || playerHealth.Current > 0) && CanSeePlayer();
        if (seesPlayer)
        {
            lastSeenAt = Time.time;
            lastDirectSightAt = Time.time;
            lastKnownPlayerPosition = player.position;
            if (alertGroup != null && Time.time >= nextAlertAt)
            {
                alertGroup.Alert(this, lastKnownPlayerPosition);
                nextAlertAt = Time.time + Mathf.Max(0.1f, alertInterval);
            }
        }

        switch (CurrentState)
        {
            case SentinelState.Patrulha:
                TickPatrol(seesPlayer);
                break;
            case SentinelState.Suspeita:
                TickSuspicious(seesPlayer);
                break;
            case SentinelState.Perseguir:
                TickPursuit(seesPlayer);
                break;
            case SentinelState.Atacar:
                TickAttack(seesPlayer);
                break;
            case SentinelState.Retornar:
                TickReturn(seesPlayer);
                break;
        }

        UpdateAnimation();
    }

    private void TickPatrol(bool seesPlayer)
    {
        agent.isStopped = false;
        agent.speed = patrolSpeed;
        agent.stoppingDistance = stoppingDistance;

        if (seesPlayer)
        {
            ChangeState(SentinelState.Suspeita);
            return;
        }

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            if (!warnedNoPatrolPoints)
            {
                Debug.LogWarning($"{name} não tem waypoints de patrulha atribuídos.", this);
                warnedNoPatrolPoints = true;
            }
            return;
        }

        Transform waypoint = patrolPoints[patrolIndex];
        if (waypoint == null)
            return;

        if (!agent.pathPending &&
            Vector3.Distance(transform.position, waypoint.position) <= agent.stoppingDistance + 0.15f)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
            waypoint = patrolPoints[patrolIndex];
            hasRequestedDestination = false;
        }
        if (waypoint != null)
            RequestDestination(waypoint.position);
    }

    private void TickSuspicious(bool seesPlayer)
    {
        agent.isStopped = true;
        if (seesPlayer)
            FacePlayer();

        if (Time.time - stateEnteredAt >= suspicionDuration)
            ChangeState(SentinelState.Perseguir);
    }

    private void TickPursuit(bool seesPlayer)
    {
        if (Time.time - lastSeenAt > returnAfterLostSeconds)
        {
            ChangeState(SentinelState.Retornar);
            return;
        }

        agent.isStopped = false;
        agent.speed = chaseSpeed;
        agent.stoppingDistance = 0.2f;
        if (Time.time >= nextDestinationUpdateAt && !agent.pathPending)
        {
            Vector3 destination = lastKnownPlayerPosition;
            if (seesPlayer)
            {
                Vector3 candidate = destination + new Vector3(Mathf.Cos(approachAngle), 0f, Mathf.Sin(approachAngle)) *
                    Mathf.Min(approachOffset, attackDistance * 0.7f);
                NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1f, filter))
                    destination = hit.position;
            }
            RequestDestination(destination);
        }

        if (seesPlayer && Vector3.Distance(transform.position, player.position) <= attackDistance)
            ChangeState(SentinelState.Atacar);
    }

    private void TickAttack(bool seesPlayer)
    {
        if (Time.time - lastSeenAt > returnAfterLostSeconds)
        {
            ChangeState(SentinelState.Retornar);
            return;
        }

        if (!seesPlayer && Time.time - lastDirectSightAt > attackSightGrace)
        {
            ChangeState(SentinelState.Perseguir);
            return;
        }

        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > Mathf.Max(attackDistance, attackExitDistance))
        {
            ChangeState(SentinelState.Perseguir);
            return;
        }

        agent.isStopped = true;
        FacePlayer();
        if (!seesPlayer)
            return;
        if (Time.time < nextAttackAt)
            return;

        if (HasAnimatorParameter("Attack", AnimatorControllerParameterType.Trigger))
            animator.SetTrigger(AttackHash);
        if (AetherSoundscape.Instance != null)
            AetherSoundscape.Instance.SentinelAttack();

        if (playerHealth == null)
            playerHealth = player.GetComponentInParent<Health>();
        if (playerHealth != null)
            playerHealth.TakeDamage(attackDamage);

        nextAttackAt = Time.time + attackCooldown;
    }

    private void TickReturn(bool seesPlayer)
    {
        if (seesPlayer)
        {
            ChangeState(SentinelState.Suspeita);
            return;
        }

        agent.isStopped = false;
        agent.speed = patrolSpeed;
        agent.stoppingDistance = stoppingDistance;

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            ChangeState(SentinelState.Patrulha);
            return;
        }

        Transform waypoint = patrolPoints[patrolIndex];
        if (waypoint == null)
        {
            ChangeState(SentinelState.Patrulha);
            return;
        }

        RequestDestination(waypoint.position);

        if (!agent.pathPending && Vector3.Distance(transform.position, waypoint.position) <= agent.stoppingDistance + 0.15f)
            ChangeState(SentinelState.Patrulha);
    }

    private bool CanSeePlayer()
    {
        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Vector3 targetPoint = player.position + Vector3.up;
        Vector3 toPlayer = targetPoint - origin;
        Vector3 flatDirection = Vector3.ProjectOnPlane(toPlayer, Vector3.up);

        if (flatDirection.magnitude > visionDistance)
            return false;

        if (flatDirection.sqrMagnitude > 0.001f &&
            Vector3.Angle(transform.forward, flatDirection) > visionAngle * 0.5f)
            return false;

        float rayDistance = toPlayer.magnitude;
        if (rayDistance <= 0f)
            return true;

        if (!Physics.Raycast(origin, toPlayer.normalized, out RaycastHit hit, rayDistance, visionMask.value & PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore))
            return true;

        return hit.transform == player ||
               hit.transform.IsChildOf(player) ||
               hit.transform.root == player.root;
    }

    public void ReceiveAlert(Vector3 position)
    {
        if (playerHealth != null && playerHealth.Current <= 0)
            return;
        lastKnownPlayerPosition = position;
        lastSeenAt = Time.time;
        if (CurrentState == SentinelState.Patrulha || CurrentState == SentinelState.Retornar)
            ChangeState(SentinelState.Suspeita);
    }

    private void ChangeState(SentinelState nextState)
    {
        if (CurrentState == nextState)
            return;

        CurrentState = nextState;
        stateEnteredAt = Time.time;
        agent.updateRotation = nextState != SentinelState.Suspeita && nextState != SentinelState.Atacar;
        hasRequestedDestination = false;
        if (nextState == SentinelState.Suspeita && AetherSoundscape.Instance != null)
            AetherSoundscape.Instance.SentinelDetected();
    }

    private void RequestDestination(Vector3 destination)
    {
        if (agent.pathPending || Time.time < nextDestinationUpdateAt)
            return;
        bool moved = !hasRequestedDestination ||
            (destination - lastRequestedDestination).sqrMagnitude >= destinationTolerance * destinationTolerance;
        bool needsRetry = !agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete;
        if (!moved && (!needsRetry || Time.time < nextPathRetryAt))
            return;
        nextDestinationUpdateAt = Time.time + Mathf.Max(0.05f, destinationInterval);
        nextPathRetryAt = Time.time + Mathf.Max(destinationInterval, pathRetryInterval);
        lastRequestedDestination = destination;
        hasRequestedDestination = true;
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 1.5f, filter))
        {
            agent.SetDestination(hit.position);
            DestinationRequests++;
        }
    }

    private void FacePlayer()
    {
        if (player == null)
            return;

        Vector3 direction = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), agent.angularSpeed * Time.deltaTime);
    }

    private void UpdateAnimation()
    {
        if (animator == null || !HasAnimatorParameter("Speed", AnimatorControllerParameterType.Float))
            return;

        float normalizedSpeed = agent.speed > 0f ? agent.velocity.magnitude / agent.speed : 0f;
        animator.SetFloat(SpeedHash, normalizedSpeed, 0.1f, Time.deltaTime);
    }

    private bool HasAnimatorParameter(string parameterName, AnimatorControllerParameterType type)
    {
        if (animator == null)
            return false;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName && parameter.type == type)
                return true;
        }
        return false;
    }

    private int FindNearestPatrolPoint()
    {
        int nearestIndex = 0;
        float nearestDistance = float.PositiveInfinity;
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            if (patrolPoints[i] == null)
                continue;

            float distance = (patrolPoints[i].position - transform.position).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestIndex = i;
            }
        }
        return nearestIndex;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Vector3 left = Quaternion.Euler(0f, -visionAngle * 0.5f, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, visionAngle * 0.5f, 0f) * transform.forward;

        Gizmos.color = CurrentState == SentinelState.Perseguir || CurrentState == SentinelState.Atacar
            ? Color.red
            : Color.yellow;
        Gizmos.DrawWireSphere(origin, visionDistance);
        Gizmos.DrawLine(origin, origin + left * visionDistance);
        Gizmos.DrawLine(origin, origin + right * visionDistance);
    }
}

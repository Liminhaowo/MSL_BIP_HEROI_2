using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Health), typeof(NavMeshAgent))]
public class BossController : MonoBehaviour, IStunnable
{
    [Header("Referências")]
    public Animator animator;
    public Health health;
    public NavMeshAgent agent;
    public Transform player;
    public GameObject spikeMarkerPrefab;
    public GameObject sentinelPrefab;
    public GameObject corePrefab;
    public Transform[] summonPoints;

    [Header("Combate")]
    public float shieldRange = 4f;
    public float chargeRange = 10f;
    public float chargeSpeed = 14f;
    public float chargeCooldown = 4f;
    public float spikeCooldown = 6f;
    public int shieldDamage = 20;
    public int chargeDamage = 30;
    public int spikesDamage = 15;
    public int healthDamage = 10;

    [Header("Despertar")]
    public bool wakeUp;
    public float awakenTime = 1.5f;
    public float wakeDistance;
    public bool requireLightPulse;

    [Header("Ritmo dos ataques")]
    public float shieldWindup = 0.6f;
    public float shieldRecovery = 0.4f;
    public float chargeWindup = 0.7f;
    public float chargeDuration = 1.8f;
    public float chargeRecovery = 0.8f;
    public float summonDuration = 1f;
    public float roarDuration = 1.5f;

    [Header("Segunda fase")]
    public float seismicWindup = 0.9f;
    public float seismicRange = 12f;
    public float seismicDuration = 1f;
    public float seismicCooldown = 8f;
    public int seismicDamage = 20;
    public float crownCooldown = 10f;
    public float crownWaveInterval = 0.45f;
    public float summonCooldown = 12f;
    public int summonLimit = 4;

    public int Phase { get; private set; } = 1;
    public bool CanBeStunned { get; set; }
    public bool Summoned { get; set; }
    public float NextCharge { get; set; }
    public float NextSpikes { get; set; }
    public float NextSeismic { get; set; }
    public float NextCrown { get; set; }
    public float NextSummon { get; set; }
    private readonly List<SentinelAI> summonedSentinels = new List<SentinelAI>();
    public int LivingSummons
    {
        get
        {
            summonedSentinels.RemoveAll(IsInactiveSummon);
            return summonedSentinels.Count;
        }
    }

    private static bool IsInactiveSummon(SentinelAI sentinel)
    {
        if (sentinel == null || !sentinel.gameObject.activeInHierarchy) return true;
        return sentinel.TryGetComponent(out Health summonHealth) && summonHealth.Current <= 0;
    }

    public void RegisterSummon(SentinelAI sentinel)
    {
        if (sentinel == null) return;
        summonedSentinels.Add(sentinel);
        Health summonedHealth = sentinel.GetComponent<Health>();
        if (summonedHealth != null)
            summonedHealth.OnDeath.AddListener(() => { if (ChapterStatistics.Instance != null) ChapterStatistics.Instance.SentinelDefeated(false); });
    }
    public void NeutralizeSummons()
    {
        foreach (SentinelAI sentinel in summonedSentinels)
            if (sentinel != null) sentinel.gameObject.SetActive(false);
        summonedSentinels.Clear();
    }
    public IState CurrentState => currentState;

    private IState currentState;
    private Health playerHealth;
    private bool deathStarted;
    private bool stoppedForPlayerDefeat;
    private bool entranceSequenceStarted;
    private bool waitingForEntrance;
    private bool waitingForPhaseTransition;
    public bool EncounterStarted => currentState != null && !(currentState is SleepState);
    private bool warnedNoNavMesh;
    private BossTelegraph telegraph;
    private LineRenderer phaseAura;

    private static readonly int AwakenHash = Animator.StringToHash("Awaken");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int StrikeHash = Animator.StringToHash("Strike");
    private static readonly int ChargeHash = Animator.StringToHash("Charge");
    private static readonly int StunnedHash = Animator.StringToHash("Stunned");
    private static readonly int RoarHash = Animator.StringToHash("Roar");
    private static readonly int SlamHash = Animator.StringToHash("Slam");
    private static readonly int SummonHash = Animator.StringToHash("Summon");
    private static readonly int DeathHash = Animator.StringToHash("Death");

    private void Awake()
    {
        if (health == null)
            health = GetComponent<Health>();
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        telegraph = GetComponent<BossTelegraph>();
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (health != null)
        {
            health.OnChanged.AddListener(OnHealthChanged);
            health.OnDeath.AddListener(OnDeath);
        }
    }

    private void Start()
    {
        if (player != null)
        {
            playerHealth = player.GetComponentInParent<Health>();
            if (playerHealth == null)
                playerHealth = player.GetComponent<Health>();
        }

        NextCharge = Time.time;
        NextSpikes = Time.time;
        NextSummon = Time.time + summonCooldown;
        health.invulnerable = true;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
#if UNITY_EDITOR
        HandleDebugKeys();
#endif
        if (!agent.isOnNavMesh)
        {
            if (!warnedNoNavMesh)
            {
                Debug.LogWarning("O Imperador precisa de uma NavMesh assada na Forja.", this);
                warnedNoNavMesh = true;
            }
            return;
        }
        if (playerHealth != null && playerHealth.Current <= 0)
        {
            HandlePlayerDefeat();
            UpdateAnimation();
            return;
        }
        if (currentState == null)
            ChangeState(new SleepState(this));
        if (currentState is SleepState && ChapterProgression.Instance != null && !ChapterProgression.Instance.CanWakeBoss)
            wakeUp = false;
        if (currentState is SleepState && (ChapterProgression.Instance == null || ChapterProgression.Instance.CanWakeBoss) && wakeDistance > 0f && player != null &&
            (!requireLightPulse || QuestFlags.HasLightPulse) &&
            (player.position - transform.position).sqrMagnitude <= wakeDistance * wakeDistance)
            wakeUp = true;

        if (currentState is SleepState && wakeUp && !entranceSequenceStarted && ChapterProgression.Instance != null &&
            ChapterProgression.Instance.Cinematics != null)
        {
            wakeUp = false;
            entranceSequenceStarted = true;
            waitingForEntrance = true;
            StartCoroutine(WakeAfterEntrance(ChapterProgression.Instance.Cinematics));
        }

        if (waitingForEntrance || waitingForPhaseTransition)
        {
            wakeUp = false;
            UpdateAnimation();
            return;
        }

        currentState.Tick();
        UpdatePhaseAura();
        UpdateAnimation();
    }

    private IEnumerator WakeAfterEntrance(ChapterCinematics cinematics)
    {
        yield return cinematics.PlayBossEntrance(transform);
        waitingForEntrance = false;
        ChapterProgression progression = ChapterProgression.Instance;
        if (!deathStarted && health != null && health.Current > 0 &&
            (playerHealth == null || playerHealth.Current > 0) &&
            (progression == null || progression.CanWakeBoss))
            wakeUp = true;
    }

    public void HandlePlayerDefeat()
    {
        if (stoppedForPlayerDefeat) return;
        currentState?.Exit();
        CanBeStunned = false;
        HideTelegraph();
        if (phaseAura != null) phaseAura.enabled = false;
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
        stoppedForPlayerDefeat = true;
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnChanged.RemoveListener(OnHealthChanged);
            health.OnDeath.RemoveListener(OnDeath);
        }
    }

    public void ChangeState(IState nextState)
    {
        if (nextState == null || currentState == nextState)
            return;

        currentState?.Exit();
        currentState = nextState;
        Debug.Log($"Boss state: {currentState.GetType().Name}", this);
        AetherSoundscape soundscape = AetherSoundscape.Instance;
        if (soundscape != null)
        {
            if (nextState is AwakenState) soundscape.BossAwaken();
            else if (nextState is RoarState && Phase >= 2) soundscape.BossPhaseTwo();
            else if (nextState is DeathState) soundscape.BossDefeated();
            else if (nextState is ShieldBashState || nextState is ChargeState || nextState is SpikeRainState ||
                     nextState is SummonState || nextState is SeismicState || nextState is CrownState)
                soundscape.BossAttack();
        }
        currentState.Enter();
    }

    public bool TryStun()
    {
        if (!CanBeStunned || deathStarted || health == null || health.invulnerable)
            return false;
        ChangeState(new StunState(this));
        return true;
    }

    public bool HitPlayer(int damage, float range)
    {
        float extraRadius = agent != null ? Mathf.Max(0f, agent.radius - 0.485f) : 0f;
        if (player == null)
            return false;
        Vector3 horizontal = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
        if (horizontal.magnitude > range + extraRadius)
            return false;
        Vector3 origin = new Vector3(transform.position.x, player.position.y + 0.9f, transform.position.z);
        if (horizontal.sqrMagnitude > 0.0001f && Physics.Raycast(origin, horizontal.normalized,
                horizontal.magnitude, 1, QueryTriggerInteraction.Ignore))
            return false;

        if (playerHealth == null)
        {
            playerHealth = player.GetComponentInParent<Health>();
            if (playerHealth == null)
                playerHealth = player.GetComponent<Health>();
        }

        if (playerHealth == null)
        {
            Debug.LogWarning("O Bip precisa de Health para receber dano do boss.", this);
            return false;
        }

        playerHealth.TakeDamage(damage);
        return true;
    }

    public void FacePlayer()
    {
        if (player == null)
            return;

        Vector3 direction = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                Quaternion.LookRotation(direction),
                (agent != null ? agent.angularSpeed : 360f) * Time.deltaTime);
    }

    public void SetTrigger(int triggerHash)
    {
        if (animator != null && HasAnimatorTrigger(triggerHash))
            animator.SetTrigger(triggerHash);
    }

    public void ShowTelegraph(bool charge)
    {
        if (telegraph != null)
            telegraph.Show(charge);
    }

    public void HideTelegraph()
    {
        if (telegraph != null)
            telegraph.Hide();
    }

    public void OnHealthChanged(int current, int maximum)
    {
        if (Phase == 1 && current > 0 && current <= maximum / 2 && !deathStarted)
        {
            Phase = 2;
            CanBeStunned = false;
            health.invulnerable = true;
            health.damageMultiplier = 1f;
            CreatePhaseAura();
            if (ChapterProgression.Instance != null && ChapterProgression.Instance.Cinematics != null)
            {
                waitingForPhaseTransition = true;
                StartCoroutine(PhaseTwoAfterCinematic(ChapterProgression.Instance.Cinematics));
            }
            else ChangeState(new RoarState(this));
        }
    }

    private IEnumerator PhaseTwoAfterCinematic(ChapterCinematics cinematics)
    {
        yield return cinematics.PlayPhaseTransition(transform);
        waitingForPhaseTransition = false;
        if (!deathStarted && health != null && health.Current > 0 &&
            (playerHealth == null || playerHealth.Current > 0))
            ChangeState(new RoarState(this));
    }

    private void OnDeath()
    {
        if (deathStarted)
            return;

        deathStarted = true;
        if (phaseAura != null) phaseAura.enabled = false;
        CanBeStunned = false;
        ChangeState(new DeathState(this));
    }

    private bool HasAnimatorTrigger(int triggerHash)
    {
        if (animator == null)
            return false;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == triggerHash && parameter.type == AnimatorControllerParameterType.Trigger)
                return true;
        }
        return false;
    }

    private void CreatePhaseAura()
    {
        if (phaseAura != null) return;
        GameObject aura = new GameObject("Aura rubra");
        aura.transform.SetParent(transform, false);
        phaseAura = aura.AddComponent<LineRenderer>();
        Renderer source = spikeMarkerPrefab != null ? spikeMarkerPrefab.GetComponent<Renderer>() : null;
        if (source != null) phaseAura.sharedMaterial = source.sharedMaterial;
        phaseAura.useWorldSpace = true;
        phaseAura.loop = true;
        phaseAura.positionCount = 48;
        phaseAura.startWidth = phaseAura.endWidth = 0.12f;
        phaseAura.startColor = phaseAura.endColor = new Color(1f, 0.08f, 0.05f, 0.8f);
    }

    private void UpdatePhaseAura()
    {
        if (phaseAura == null || !phaseAura.enabled) return;
        Vector3 center = transform.position;
        if (BossGrounding.TryGround(center, 1, out Vector3 floor)) center = floor;
        float radius = agent.radius + 0.4f + 0.12f * Mathf.Sin(Time.time * 4f);
        for (int i = 0; i < phaseAura.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / phaseAura.positionCount;
            phaseAura.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, 0.12f, Mathf.Sin(angle) * radius));
        }
    }

    private void UpdateAnimation()
    {
        if (animator == null || agent == null)
            return;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == SpeedHash && parameter.type == AnimatorControllerParameterType.Float)
            {
                float speed = agent.speed > 0f ? agent.velocity.magnitude / agent.speed : 0f;
                animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);
                return;
            }
        }
    }

#if UNITY_EDITOR
    private void HandleDebugKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.f1Key.wasPressedThisFrame)
            wakeUp = true;
        if (keyboard.f2Key.wasPressedThisFrame && health != null)
            health.TakeDamage(50);
        if (keyboard.f3Key.wasPressedThisFrame)
            TryStun();
    }
#endif
}

using UnityEngine;
using UnityEngine.AI;

public sealed class SleepState : BossState
{
    public SleepState(BossController boss) : base(boss)
    {
    }

    public override void Enter()
    {
        base.Enter();
        if (Boss.health != null)
            Boss.health.invulnerable = true;
        if (Boss.agent != null)
            Boss.agent.isStopped = true;
    }

    protected override void OnTick()
    {
        if (Boss.wakeUp)
            Go(new AwakenState(Boss));
    }
}

public sealed class AwakenState : BossState
{
    public AwakenState(BossController boss) : base(boss)
    {
    }

    public override void Enter()
    {
        base.Enter();
        Boss.health.invulnerable = true;
        Boss.agent.isStopped = true;
        if (ChapterProgression.Instance != null) ChapterProgression.Instance.BeginEncounter();
        Boss.SetTrigger(Animator.StringToHash("Awaken"));
    }

    protected override void OnTick()
    {
        if (time < Boss.awakenTime)
            return;

        Boss.health.invulnerable = false;
        Go(new ChaseState(Boss));
    }

    public override void Exit()
    {
        Boss.agent.isStopped = false;
    }
}

public sealed class ChaseState : BossState
{
    public ChaseState(BossController boss) : base(boss)
    {
    }

    public override void Enter()
    {
        base.Enter();
        Boss.CanBeStunned = false;
        Boss.agent.isStopped = false;
        Boss.agent.speed = 3.5f;
    }

    protected override void OnTick()
    {
        if (Boss.player == null)
            return;

        Boss.agent.SetDestination(Boss.player.position);
        float distance = Vector3.Distance(Boss.transform.position, Boss.player.position) -
            Mathf.Max(0f, Boss.agent.radius - 0.485f);

        if (Time.time >= Boss.NextSummon && Boss.LivingSummons < Boss.summonLimit)
        {
            Go(new SummonState(Boss));
            return;
        }

        if (Boss.Phase == 2 && Time.time >= Boss.NextSeismic && distance <= Boss.seismicRange)
        {
            Go(new SeismicState(Boss));
            return;
        }

        if (Boss.Phase == 2 && Time.time >= Boss.NextCrown)
        {
            Go(new CrownState(Boss));
            return;
        }

        if (Time.time >= Boss.NextSpikes && distance > Boss.shieldRange)
        {
            Go(new SpikeRainState(Boss));
            return;
        }

        if (distance <= Boss.shieldRange)
        {
            Go(new ShieldBashState(Boss));
            return;
        }

        if (distance > Boss.shieldRange + 1.5f && Time.time >= Boss.NextCharge)
            Go(new ChargeState(Boss, Boss.Phase == 2 ? 2 : 1));
    }
}

public sealed class ShieldBashState : BossState
{
    private bool damageApplied;
    private bool previousUpdateRotation;

    public ShieldBashState(BossController boss) : base(boss)
    {
    }

    public override void Enter()
    {
        base.Enter();
        damageApplied = false;
        previousUpdateRotation = Boss.agent.updateRotation;
        Boss.agent.updateRotation = false;
        Boss.agent.isStopped = true;
        Boss.FacePlayer();
        Boss.SetTrigger(Animator.StringToHash("Strike"));
        Boss.ShowTelegraph(false);
    }

    protected override void OnTick()
    {
        Boss.FacePlayer();
        if (!damageApplied && time >= Boss.shieldWindup)
        {
            Boss.HideTelegraph();
            Boss.HitPlayer(Boss.shieldDamage, 4.5f);
            damageApplied = true;
        }

        ChaseAfter(Boss.shieldWindup + Boss.shieldRecovery);
    }

    public override void Exit()
    {
        Boss.HideTelegraph();
        Boss.agent.updateRotation = previousUpdateRotation;
        Boss.agent.isStopped = false;
    }
}

public sealed class ChargeState : BossState
{

    private int chargesRemaining;
    private bool charging;
    private bool damageApplied;
    private bool previousUpdateRotation;
    private float chargeElapsed;
    private Vector3 chargeDirection;

    public ChargeState(BossController boss, int chargeCount) : base(boss)
    {
        chargesRemaining = Mathf.Max(1, chargeCount);
    }

    public override void Enter()
    {
        base.Enter();
        previousUpdateRotation = Boss.agent.updateRotation;
        BeginCharge();
    }

    protected override void OnTick()
    {
        if (!charging)
        {
            Boss.agent.isStopped = true;
            Boss.FacePlayer();
            if (time < Boss.chargeWindup)
                return;

            Boss.HideTelegraph();

            chargeDirection = Vector3.ProjectOnPlane(Boss.transform.forward, Vector3.up).normalized;
            if (chargeDirection.sqrMagnitude < 0.001f && Boss.player != null)
                chargeDirection = Vector3.ProjectOnPlane(Boss.player.position - Boss.transform.position, Vector3.up).normalized;

            Boss.agent.updateRotation = false;
            Boss.agent.isStopped = false;
            charging = true;
        }

        Vector3 motion = chargeDirection * Boss.chargeSpeed * Time.deltaTime;
        NavMeshQueryFilter filter = new NavMeshQueryFilter
            { agentTypeID = Boss.agent.agentTypeID, areaMask = Boss.agent.areaMask };
        bool blocked = NavMesh.Raycast(Boss.agent.nextPosition, Boss.agent.nextPosition + motion,
            out NavMeshHit boundary, filter);
        Boss.agent.Move(blocked ? boundary.position - Boss.agent.nextPosition : motion);
        chargeElapsed += Time.deltaTime;
        if (blocked)
            chargeElapsed = Boss.chargeDuration;

        if (!damageApplied && Boss.HitPlayer(Boss.chargeDamage, 2.2f))
            damageApplied = true;

        if (chargeElapsed < Boss.chargeDuration)
            return;

        chargesRemaining--;
        if (chargesRemaining > 0)
        {
            BeginCharge();
            return;
        }

        Boss.NextCharge = Time.time + Boss.chargeCooldown;
        Go(new RecoverState(Boss));
    }

    public override void Exit()
    {
        Boss.HideTelegraph();
        Boss.agent.updateRotation = previousUpdateRotation;
        Boss.agent.speed = 3.5f;
        Boss.agent.isStopped = false;
    }

    private void BeginCharge()
    {
        time = 0f;
        chargeElapsed = 0f;
        charging = false;
        damageApplied = false;
        Boss.agent.isStopped = true;
        Boss.agent.ResetPath();
        Boss.agent.updateRotation = false;
        Boss.FacePlayer();
        Boss.SetTrigger(Animator.StringToHash("Charge"));
        Boss.ShowTelegraph(true);
    }
}

public sealed class RecoverState : BossState
{

    public RecoverState(BossController boss) : base(boss)
    {
    }

    public override void Enter()
    {
        base.Enter();
        Boss.agent.isStopped = true;
        Boss.CanBeStunned = true;
    }

    protected override void OnTick()
    {
        ChaseAfter(Boss.chargeRecovery);
    }

    public override void Exit()
    {
        Boss.CanBeStunned = false;
        Boss.agent.isStopped = false;
    }
}

public sealed class StunState : BossState
{
    private const float StunDuration = 3f;

    public StunState(BossController boss) : base(boss)
    {
    }

    public override void Enter()
    {
        base.Enter();
        Boss.agent.isStopped = true;
        Boss.CanBeStunned = false;
        Boss.health.damageMultiplier = 2f;
        Boss.SetTrigger(Animator.StringToHash("Stunned"));
    }

    protected override void OnTick()
    {
        ChaseAfter(StunDuration);
    }

    public override void Exit()
    {
        Boss.health.damageMultiplier = 1f;
        Boss.agent.isStopped = false;
    }
}

public sealed class RoarState : BossState
{

    public RoarState(BossController boss) : base(boss)
    {
    }

    public override void Enter()
    {
        base.Enter();
        Boss.health.invulnerable = true;
        Boss.agent.isStopped = true;
        Boss.SetTrigger(Animator.StringToHash("Roar"));
    }

    protected override void OnTick()
    {
        if (time < Boss.roarDuration)
            return;

        Boss.health.invulnerable = false;
        Go(new ChaseState(Boss));
    }

    public override void Exit()
    {
        Boss.agent.isStopped = false;
    }
}

public sealed class SpikeRainState : BossState
{
    private const int SpikeCount = 5;
    private const float MarkerRadius = 4f;
    private const float StateDuration = 1.2f;

    public SpikeRainState(BossController boss) : base(boss)
    {
    }

    public override void Enter()
    {
        base.Enter();
        Boss.agent.isStopped = true;
        Boss.SetTrigger(Animator.StringToHash("Slam"));
        Boss.NextSpikes = Time.time + Boss.spikeCooldown;

        if (Boss.spikeMarkerPrefab == null || Boss.player == null)
        {
            Debug.LogError("SpikeRain precisa do prefab SpikeMarker e da referência ao Bip.", Boss);
            return;
        }

        for (int i = 0; i < SpikeCount; i++)
        {
            Vector2 offset = Random.insideUnitCircle * MarkerRadius;
            Vector3 position = Boss.player.position + new Vector3(offset.x, 0f, offset.y);
            if (BossGrounding.TryGround(position, 1, out Vector3 floor))
                position = floor + Vector3.up * 0.02f;
            GameObject marker = Object.Instantiate(Boss.spikeMarkerPrefab, position, Quaternion.identity);
            SpikeMarker spikes = marker.GetComponent<SpikeMarker>();
            if (spikes != null)
            {
                spikes.damage = Boss.spikesDamage;
                spikes.owner = Boss;
                spikes.player = Boss.player;
            }
        }
    }

    protected override void OnTick()
    {
        ChaseAfter(StateDuration);
    }

    public override void Exit()
    {
        Boss.agent.isStopped = false;
    }
}

public sealed class SummonState : BossState
{
    private bool spawned;

    public SummonState(BossController boss) : base(boss)
    {
    }

    public override void Enter()
    {
        base.Enter();
        Boss.agent.isStopped = true;
        Boss.SetTrigger(Animator.StringToHash("Summon"));
        Boss.Summoned = true;
        Boss.NextSummon = Time.time + Mathf.Max(1f, Boss.summonCooldown);
        Boss.ShowTelegraph(false);
    }

    private void Spawn()
    {
        if (Boss.sentinelPrefab == null || Boss.summonPoints == null || Boss.summonPoints.Length == 0)
        {
            Debug.LogError("SummonState precisa do prefab de Sentinela e de pontos de invocação.", Boss);
            return;
        }

        int amount = Mathf.Min(Boss.Phase == 2 ? 3 : 2, Mathf.Max(0, Boss.summonLimit - Boss.LivingSummons));
        for (int i = 0; i < amount; i++)
        {
            Transform point = Boss.summonPoints[i % Boss.summonPoints.Length];
            if (point == null)
                continue;

            Vector3 candidate = point.position + (i >= Boss.summonPoints.Length ? Boss.transform.right * 1.5f : Vector3.zero);
            NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, filter)) continue;
            GameObject sentinel = Object.Instantiate(Boss.sentinelPrefab, hit.position, point.rotation);
            SentinelAI ai = sentinel.GetComponent<SentinelAI>();
            if (ai != null)
            {
                Boss.RegisterSummon(ai);
                ai.player = Boss.player;
                ai.patrolPoints = Boss.summonPoints;
                ai.animator = sentinel.GetComponentInChildren<Animator>();
            }
        }
    }

    protected override void OnTick()
    {
        if (!spawned && time >= Mathf.Min(0.6f, Boss.summonDuration * 0.6f))
        {
            spawned = true;
            Boss.HideTelegraph();
            Spawn();
        }
        ChaseAfter(Boss.summonDuration);
    }

    public override void Exit()
    {
        Boss.HideTelegraph();
        Boss.agent.isStopped = false;
    }
}

public sealed class DeathState : BossState
{
    public DeathState(BossController boss) : base(boss)
    {
    }

    public override void Enter()
    {
        base.Enter();
        Boss.agent.isStopped = true;
        Boss.health.invulnerable = true;
        Boss.health.damageMultiplier = 1f;
        Boss.SetTrigger(Animator.StringToHash("Death"));
        QuestFlags.BossDefeated = true;

        if (Boss.corePrefab == null)
        {
            Debug.LogError("DeathState precisa do prefab Nucleo.", Boss);
            return;
        }

        Object.Instantiate(Boss.corePrefab, Boss.transform.position + Vector3.up, Quaternion.identity);
    }

    protected override void OnTick()
    {
    }
}

public sealed class SeismicState : BossState
{
    private GameObject effect;
    private LineRenderer ring;
    private Vector3 center;
    private bool hit;
    public SeismicState(BossController boss) : base(boss) { }
    public override void Enter()
    {
        base.Enter();
        Boss.agent.isStopped = true;
        Boss.agent.ResetPath();
        Boss.NextSeismic = Time.time + Boss.seismicCooldown;
        Boss.SetTrigger(Animator.StringToHash("Slam"));
        BossGrounding.TryGround(Boss.transform.position, 1, out center);
        effect = new GameObject("Onda sismica");
        ring = effect.AddComponent<LineRenderer>();
        Renderer source = Boss.spikeMarkerPrefab != null ? Boss.spikeMarkerPrefab.GetComponent<Renderer>() : null;
        if (source != null) ring.sharedMaterial = source.sharedMaterial;
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = 64;
        ring.startWidth = ring.endWidth = 0.16f;
        ring.startColor = ring.endColor = Color.red;
    }
    protected override void OnTick()
    {
        float progress = Mathf.Clamp01((time - Boss.seismicWindup) / Mathf.Max(0.01f, Boss.seismicDuration));
        float radius = time < Boss.seismicWindup ? Boss.seismicRange : progress * Boss.seismicRange;
        ring.startWidth = ring.endWidth = time < Boss.seismicWindup ? 0.12f + 0.06f * Mathf.Abs(Mathf.Sin(time * 12f)) : 0.35f;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / ring.positionCount;
            Vector3 point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            if (BossGrounding.TryGround(point, 1, out Vector3 floor)) point = floor;
            ring.SetPosition(i, point + Vector3.up * 0.08f);
        }
        if (!hit && time >= Boss.seismicWindup && Boss.player != null)
        {
            Vector3 delta = Boss.player.position - center;
            float distance = new Vector2(delta.x, delta.z).magnitude;
            float previous = Mathf.Max(0f, (time - Time.deltaTime - Boss.seismicWindup) / Mathf.Max(0.01f, Boss.seismicDuration)) * Boss.seismicRange;
            if (distance <= radius + 0.4f && distance >= previous - 0.4f && delta.y < 0.8f && delta.y > -1f)
            {
                Health health = Boss.player.GetComponentInParent<Health>();
                if (health != null) health.TakeDamage(Boss.seismicDamage);
                hit = true;
            }
        }
        if (time >= Boss.seismicWindup + Boss.seismicDuration + 0.4f) Go(new ChaseState(Boss));
    }
    public override void Exit()
    {
        if (effect != null) Object.Destroy(effect);
        Boss.agent.isStopped = false;
    }
}

public sealed class CrownState : BossState
{
    private int wave;
    public CrownState(BossController boss) : base(boss) { }
    public override void Enter()
    {
        base.Enter();
        Boss.agent.isStopped = true;
        Boss.agent.ResetPath();
        Boss.NextCrown = Time.time + Boss.crownCooldown;
        Boss.SetTrigger(Animator.StringToHash("Slam"));
    }
    protected override void OnTick()
    {
        if (wave < 3 && time >= wave * Boss.crownWaveInterval)
        {
            float radius = 3.5f + wave * 2.5f;
            for (int i = 0; i < 6; i++)
            {
                float angle = (i + (wave % 2) * 0.5f) * Mathf.PI * 2f / 6f;
                Vector3 point = Boss.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                if (Boss.spikeMarkerPrefab == null || !BossGrounding.TryGround(point, 1, out Vector3 floor)) continue;
                GameObject marker = Object.Instantiate(Boss.spikeMarkerPrefab, floor + Vector3.up * 0.02f, Quaternion.identity);
                SpikeMarker spike = marker.GetComponent<SpikeMarker>();
                if (spike != null) { spike.damage = Boss.spikesDamage; spike.player = Boss.player; spike.owner = Boss; }
            }
            wave++;
        }
        if (time >= 3f * Boss.crownWaveInterval + 0.4f) Go(new ChaseState(Boss));
    }
    public override void Exit() { Boss.agent.isStopped = false; }
}

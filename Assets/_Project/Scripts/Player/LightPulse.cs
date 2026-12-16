using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class LightPulse : MonoBehaviour
{
    [Header("Projétil")]
    public int damage = 15;
    public float lifetime = 3f;

    [Header("Assistência de trajetória")]
    public LayerMask enemyLayers;
    public float acquisitionRange = 15f;
    [Range(0f, 180f)] public float acquisitionAngle = 90f;
    public float turnDegreesPerSecond = 360f;
    public float reacquireInterval = 0.3f;

    private bool hit;
    private bool initialized;
    private Vector3 previousPosition;
    private float radius;
    private float speed;
    private float nextSearchAt;
    private Rigidbody body;
    private Transform owner;
    private Health target;
    private Collider targetCollider;
    private readonly Collider[] candidateBuffer = new Collider[64];

    public void ConfigureSolar(int solarDamage)
    {
        damage = Mathf.Max(0, solarDamage);
        Renderer source = GetComponentInChildren<Renderer>();
        foreach (Renderer visual in GetComponentsInChildren<Renderer>())
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            visual.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", new Color(1f, 0.65f, 0.08f));
            properties.SetColor("_EmissionColor", new Color(2f, 1.1f, 0.1f));
            visual.SetPropertyBlock(properties);
        }
        TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
        if (source != null) trail.sharedMaterial = source.sharedMaterial;
        trail.time = 0.16f;
        trail.startWidth = 0.16f;
        trail.endWidth = 0f;
        trail.startColor = new Color(1f, 0.7f, 0.1f, 0.8f);
        trail.endColor = new Color(1f, 0.4f, 0f, 0f);
        MaterialPropertyBlock trailProperties = new MaterialPropertyBlock();
        trailProperties.SetColor("_BaseColor", new Color(1f, 0.65f, 0.08f));
        trailProperties.SetColor("_EmissionColor", new Color(2f, 1.1f, 0.1f));
        trail.SetPropertyBlock(trailProperties);
    }

    private struct Candidate
    {
        public Collider collider;
        public float alignment;
        public float distance;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        radius = GetComponent<SphereCollider>().radius *
                 Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
    }

    public void Initialize(Transform source, LayerMask enemies, Vector3 direction, float launchSpeed)
    {
        owner = source;
        enemyLayers = enemies;
        speed = Mathf.Max(0f, launchSpeed);
        body.linearVelocity = direction.normalized * speed;
        initialized = true;
        AcquireTarget();
    }

    private void Start()
    {
        previousPosition = transform.position;
        if (!initialized)
        {
            speed = body.linearVelocity.magnitude;
            if (enemyLayers.value == 0)
                enemyLayers = LayerMask.GetMask("Enemy");
            AcquireTarget();
        }
        Destroy(gameObject, lifetime);
        // A verificação inicial impede sair de dentro de uma parede.
        Collider[] overlaps = Physics.OverlapSphere(transform.position, radius * 0.9f, PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore);
        foreach (Collider overlap in overlaps)
            if (!Ignored(overlap) && overlap.GetComponentInParent<Health>() == null)
            {
                Impact(overlap);
                return;
            }
        foreach (Collider overlap in overlaps)
            if (!Ignored(overlap))
            {
                Impact(overlap);
                return;
            }
    }

    private void OnTriggerEnter(Collider other)
    {
        Impact(other);
    }

    private void FixedUpdate()
    {
        Vector3 position = transform.position;
        Vector3 travel = position - previousPosition;
        if (!hit && travel.sqrMagnitude > 0.000001f)
        {
            RaycastHit[] hits = Physics.SphereCastAll(previousPosition, radius, travel.normalized,
                travel.magnitude, PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit candidate in hits)
            {
                Impact(candidate.collider);
                if (hit)
                    return;
            }
        }
        previousPosition = position;
        if (hit || speed <= 0f)
            return;

        if (!TargetValid())
        {
            target = null;
            targetCollider = null;
            if (Time.time >= nextSearchAt)
                AcquireTarget();
        }
        if (target == null || targetCollider == null)
            return;

        Vector3 aimPoint = targetCollider.ClosestPoint(position);
        Vector3 desired = aimPoint - position;
        if (desired.sqrMagnitude < 0.0001f)
            return;
        Vector3 velocity = body.linearVelocity.normalized;
        if (Vector3.Dot(velocity, desired.normalized) <= 0f)
        {
            target = null;
            targetCollider = null;
            nextSearchAt = Time.time + Mathf.Max(0.1f, reacquireInterval);
            return;
        }
        Vector3 nextDirection = Vector3.RotateTowards(velocity, desired.normalized,
            Mathf.Max(0f, turnDegreesPerSecond) * Mathf.Deg2Rad * Time.fixedDeltaTime, 0f);
        body.linearVelocity = nextDirection * speed;
    }

    private bool TargetValid()
    {
        if (target == null || targetCollider == null || !target.gameObject.activeInHierarchy ||
            !targetCollider.enabled || target.Current <= 0)
            return false;
        if (Time.time < nextSearchAt)
            return true;
        nextSearchAt = Time.time + Mathf.Max(0.1f, reacquireInterval);
        return Visible(targetCollider, target);
    }

    private void AcquireTarget()
    {
        nextSearchAt = Time.time + Mathf.Max(0.1f, reacquireInterval);
        Vector3 direction = body.linearVelocity.sqrMagnitude > 0.0001f
            ? body.linearVelocity.normalized : transform.forward;
        int count = Physics.OverlapSphereNonAlloc(transform.position, Mathf.Max(0f, acquisitionRange),
            candidateBuffer, enemyLayers, QueryTriggerInteraction.Ignore);
        Collider[] candidates = count == candidateBuffer.Length
            ? Physics.OverlapSphere(transform.position, Mathf.Max(0f, acquisitionRange), enemyLayers, QueryTriggerInteraction.Ignore)
            : candidateBuffer;
        int length = count == candidateBuffer.Length ? candidates.Length : count;
        var grouped = new Dictionary<Health, Candidate>();
        float minimumDot = Mathf.Cos(Mathf.Clamp(acquisitionAngle, 0f, 180f) * 0.5f * Mathf.Deg2Rad);
        for (int i = 0; i < length; i++)
        {
            Collider collider = candidates[i];
            Health health = collider != null ? collider.GetComponentInParent<Health>() : null;
            if (health == null || health.Current <= 0 || !health.gameObject.activeInHierarchy ||
                (enemyLayers.value & (1 << health.gameObject.layer)) == 0)
                continue;
            Vector3 point = collider.ClosestPoint(transform.position);
            Vector3 offset = point - transform.position;
            float distance = offset.magnitude;
            float alignment = distance > 0.001f ? Vector3.Dot(direction, offset / distance) : 1f;
            if (alignment < minimumDot || !Visible(collider, health))
                continue;
            if (!grouped.TryGetValue(health, out Candidate previous) ||
                alignment > previous.alignment + 0.0001f ||
                (Mathf.Abs(alignment - previous.alignment) < 0.0001f && distance < previous.distance))
                grouped[health] = new Candidate { collider = collider, alignment = alignment, distance = distance };
        }

        float bestAlignment = float.NegativeInfinity;
        float bestDistance = float.PositiveInfinity;
        foreach (KeyValuePair<Health, Candidate> entry in grouped)
        {
            Candidate candidate = entry.Value;
            if (candidate.alignment < bestAlignment - 0.0001f ||
                (Mathf.Abs(candidate.alignment - bestAlignment) < 0.0001f && candidate.distance >= bestDistance))
                continue;
            target = entry.Key;
            targetCollider = candidate.collider;
            bestAlignment = candidate.alignment;
            bestDistance = candidate.distance;
        }
    }

    private bool Visible(Collider collider, Health health)
    {
        Vector3 point = collider.ClosestPoint(transform.position);
        Vector3 offset = point - transform.position;
        if (offset.sqrMagnitude < 0.0001f)
            return true;
        RaycastHit[] hits = Physics.RaycastAll(transform.position, offset.normalized, offset.magnitude + 0.05f,
            PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit candidate in hits)
        {
            if (Ignored(candidate.collider))
                continue;
            return candidate.collider.GetComponentInParent<Health>() == health;
        }
        return true;
    }

    private bool Ignored(Collider other)
    {
        return other == null || other.isTrigger || other.CompareTag("Player") ||
            (owner != null && (other.transform == owner || other.transform.IsChildOf(owner))) ||
            other.GetComponentInParent<PlayerMovement>() != null ||
            other.GetComponentInParent<LightPulse>() != null;
    }

    private void Impact(Collider other)
    {
        if (hit || Ignored(other))
            return;
        hit = true;
        Health health = other.GetComponentInParent<Health>();
        if (health != null && health.Current > 0 && !health.invulnerable &&
            (enemyLayers.value & (1 << health.gameObject.layer)) != 0)
        {
            IStunnable stunnable = health.GetComponentInParent<IStunnable>();
            if (stunnable != null)
                stunnable.TryStun();
            if (ChapterStatistics.Instance != null) ChapterStatistics.Instance.PulseHit();
            health.TakeDamage(damage, owner != null ? owner.gameObject : null);
        }
        Destroy(gameObject);
    }
}

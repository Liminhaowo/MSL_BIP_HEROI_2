using UnityEngine;

[RequireComponent(typeof(CapsuleCollider))]
public sealed class BossGrounding : MonoBehaviour
{
    [Header("Apoio no piso")]
    public Transform visual;
    public LayerMask groundLayers = 1;
    public float maxCorrection = 0.5f;

    private CapsuleCollider capsule;
    private Vector3 initialVisualPosition;
    private Vector3 initialCenter;

    private void Awake()
    {
        capsule = GetComponent<CapsuleCollider>();
        if (visual == null)
            visual = transform.Find("Model");
        if (visual != null)
            initialVisualPosition = visual.localPosition;
        initialCenter = capsule.center;
    }

    private void LateUpdate()
    {
        if (visual == null || !TryGround(transform.position, groundLayers, out Vector3 floor))
            return;
        float correction = Mathf.Clamp(floor.y - transform.position.y, -maxCorrection, maxCorrection);
        Vector3 localCorrection = transform.InverseTransformVector(Vector3.up * correction);
        visual.localPosition = initialVisualPosition + localCorrection;
        capsule.center = initialCenter + localCorrection;
    }

    public static bool TryGround(Vector3 position, LayerMask layers, out Vector3 floor)
    {
        RaycastHit[] hits = Physics.RaycastAll(position + Vector3.up * 2f, Vector3.down, 5f,
            layers, QueryTriggerInteraction.Ignore);
        float best = float.PositiveInfinity;
        floor = position;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<Health>() != null || hit.distance >= best)
                continue;
            best = hit.distance;
            floor = hit.point;
        }
        return !float.IsPositiveInfinity(best);
    }
}

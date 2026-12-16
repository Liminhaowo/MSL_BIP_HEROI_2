using UnityEngine;

[RequireComponent(typeof(BossController))]
public sealed class BossTelegraph : MonoBehaviour
{
    [Header("Aviso dos ataques")]
    public float lineWidth = 0.14f;
    private BossController boss;
    private LineRenderer line;
    private bool charge;

    private void Awake()
    {
        boss = GetComponent<BossController>();
        GameObject marker = new GameObject("Aviso do Imperador");
        marker.transform.SetParent(transform, false);
        line = marker.AddComponent<LineRenderer>();
        Renderer source = boss.spikeMarkerPrefab != null ? boss.spikeMarkerPrefab.GetComponent<Renderer>() : null;
        if (source != null)
            line.sharedMaterial = source.sharedMaterial;
        line.startColor = line.endColor = Color.red;
        line.startWidth = line.endWidth = lineWidth;
        line.loop = true;
        line.useWorldSpace = true;
        line.enabled = false;
    }

    public void Show(bool isCharge)
    {
        charge = isCharge;
        line.enabled = true;
    }

    public void Hide()
    {
        if (line != null)
            line.enabled = false;
    }

    private void LateUpdate()
    {
        if (line == null || !line.enabled)
            return;
        Vector3 center = Ground(transform.position);
        if (charge)
        {
            float width = Mathf.Max(1f, boss.agent.radius);
            Vector3 side = transform.right * width;
            Vector3 end = transform.forward * boss.chargeSpeed * boss.chargeDuration;
            line.positionCount = 4;
            line.SetPosition(0, Ground(center - side));
            line.SetPosition(1, Ground(center + side));
            line.SetPosition(2, Ground(center + side + end));
            line.SetPosition(3, Ground(center - side + end));
            return;
        }
        float radius = 4.5f + Mathf.Max(0f, boss.agent.radius - 0.485f);
        line.positionCount = 48;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / line.positionCount;
            line.SetPosition(i, Ground(center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius));
        }
    }

    private static Vector3 Ground(Vector3 position)
    {
        return BossGrounding.TryGround(position, 1, out Vector3 floor)
            ? floor + Vector3.up * 0.08f : position;
    }
}

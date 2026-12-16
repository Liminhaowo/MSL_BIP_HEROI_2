using System.Collections;
using UnityEngine;

public class SpikeMarker : MonoBehaviour
{
    [Header("Aviso e dano")]
    public GameObject spikesVisual;
    public Transform player;
    public float warningDuration = 1f;
    public float activeDuration = 0.8f;
    public float damageRadius = 1.2f;
    public int damage = 15;
    [Header("Cristais")]
    public float eruptionDuration = 0.2f;
    public float dissipateDuration = 0.4f;
    public float spikeHeight = 2f;
    public BossController owner;
    private Mesh generatedMesh;
    private GameObject crystals;
    private Renderer warning;
    private Vector3 warningScale;
    private Vector3 crystalScale;

    private void Start()
    {
        if (spikesVisual != null) spikesVisual.SetActive(false);
        warning = GetComponent<Renderer>();
        warningScale = transform.localScale;
        if (player == null)
        {
            GameObject target = GameObject.FindGameObjectWithTag("Player");
            if (target != null) player = target.transform;
        }
        StartCoroutine(ActivateSpikes());
    }

    private IEnumerator ActivateSpikes()
    {
        float elapsed = 0f;
        while (elapsed < warningDuration)
        {
            if (Cancelled()) { Destroy(gameObject); yield break; }
            elapsed += Time.deltaTime;
            float pulse = 1f + 0.08f * Mathf.Sin(elapsed * 18f);
            transform.localScale = new Vector3(warningScale.x * pulse, warningScale.y, warningScale.z * pulse);
            yield return null;
        }
        transform.localScale = warningScale;
        if (warning != null) warning.enabled = false;
        CreateCrystals();
        if (player != null)
        {
            Vector3 delta = player.position - transform.position;
            if (new Vector2(delta.x, delta.z).magnitude <= damageRadius && delta.y < 1.1f && delta.y > -1f)
            {
                Health health = player.GetComponentInParent<Health>();
                if (health != null) health.TakeDamage(damage);
            }
        }
        elapsed = 0f;
        while (elapsed < eruptionDuration)
        {
            if (Cancelled()) { Destroy(gameObject); yield break; }
            elapsed += Time.deltaTime;
            crystals.transform.localScale = crystalScale * Mathf.SmoothStep(0.01f, 1f, elapsed / Mathf.Max(0.01f, eruptionDuration));
            yield return null;
        }
        crystals.transform.localScale = crystalScale;
        elapsed = 0f;
        while (elapsed < activeDuration)
        {
            if (Cancelled()) { Destroy(gameObject); yield break; }
            elapsed += Time.deltaTime;
            yield return null;
        }
        elapsed = 0f;
        while (elapsed < dissipateDuration)
        {
            elapsed += Time.deltaTime;
            crystals.transform.localScale = crystalScale * (1f - Mathf.Clamp01(elapsed / Mathf.Max(0.01f, dissipateDuration)));
            yield return null;
        }
        Destroy(gameObject);
    }

    private bool Cancelled()
    {
        if (owner == null) return false;
        Health playerHealth = player != null ? player.GetComponentInParent<Health>() : null;
        return (owner.health != null && owner.health.Current <= 0) || (playerHealth != null && playerHealth.Current <= 0);
    }

    private void CreateCrystals()
    {
        crystals = new GameObject("Cristais rubros");
        crystals.transform.SetParent(transform, false);
        Vector3 scale = transform.lossyScale;
        crystalScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(scale.x)), 1f / Mathf.Max(0.001f, Mathf.Abs(scale.y)), 1f / Mathf.Max(0.001f, Mathf.Abs(scale.z)));
        MeshFilter filter = crystals.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = crystals.AddComponent<MeshRenderer>();
        if (warning != null) meshRenderer.sharedMaterial = warning.sharedMaterial;
        Vector3[] vertices = new Vector3[25];
        int[] triangles = new int[90];
        for (int i = 0; i < 5; i++)
        {
            float angle = i * Mathf.PI * 2f / 5f;
            float offset = i == 0 ? 0f : 0.42f;
            Vector3 center = new Vector3(Mathf.Cos(angle) * offset, 0f, Mathf.Sin(angle) * offset);
            float width = i == 0 ? 0.32f : 0.22f;
            float height = spikeHeight * (i == 0 ? 1f : 0.65f + i * 0.06f);
            int v = i * 5;
            vertices[v] = center + new Vector3(-width, 0f, -width);
            vertices[v + 1] = center + new Vector3(width, 0f, -width);
            vertices[v + 2] = center + new Vector3(width, 0f, width);
            vertices[v + 3] = center + new Vector3(-width, 0f, width);
            vertices[v + 4] = center + new Vector3(Mathf.Cos(angle) * 0.18f, height, Mathf.Sin(angle) * 0.18f);
            int t = i * 18;
            int[] faces = {0,4,1, 1,4,2, 2,4,3, 3,4,0, 0,1,2, 0,2,3};
            for (int j = 0; j < faces.Length; j++) triangles[t+j] = v + faces[j];
        }
        generatedMesh = new Mesh { name = "Cristais procedurais" };
        generatedMesh.vertices = vertices;
        generatedMesh.triangles = triangles;
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();
        filter.sharedMesh = generatedMesh;
    }

    private void OnDestroy()
    {
        if (generatedMesh != null) Destroy(generatedMesh);
    }
}

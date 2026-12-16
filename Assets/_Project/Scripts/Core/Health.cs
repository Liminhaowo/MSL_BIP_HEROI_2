using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public sealed class HealthChangedEvent : UnityEvent<int, int>
{
}

public class Health : MonoBehaviour
{
    public static event Action<Health, int, GameObject> DamageApplied;
    [Header("Vida")]
    public int maxHealth = 100;
    public bool invulnerable;
    public float damageMultiplier = 1f;
    public HealthChangedEvent OnChanged = new HealthChangedEvent();
    public UnityEvent OnDeath = new UnityEvent();

    public int Current { get; private set; }

    private bool isDead;
    private Renderer[] hitRenderers;
    private Coroutine hitFlash;
    private MaterialPropertyBlock[] originalFlashBlocks;
    private float flashUntil;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int LegacyColor = Shader.PropertyToID("_Color");

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        Current = maxHealth;
        if (!CompareTag("Player"))
            hitRenderers = GetComponentsInChildren<Renderer>();
        OnChanged.Invoke(Current, maxHealth);
    }

    public void TakeDamage(int amount, GameObject source = null)
    {
        if (amount <= 0 || invulnerable || isDead)
            return;

        int adjustedDamage = Mathf.Max(0, Mathf.RoundToInt(amount * damageMultiplier));
        if (adjustedDamage == 0)
            return;

        int previous = Current;
        Current = Mathf.Max(0, Current - adjustedDamage);
        DamageApplied?.Invoke(this, previous - Current, source);
        if (hitRenderers != null && isActiveAndEnabled)
        {
            flashUntil = Time.time + 0.12f;
            if (hitFlash == null)
                hitFlash = StartCoroutine(FlashHit());
        }
        OnChanged.Invoke(Current, maxHealth);

        if (Current == 0)
        {
            isDead = true;
            OnDeath.Invoke();
        }
    }

    private IEnumerator FlashHit()
    {
        originalFlashBlocks = new MaterialPropertyBlock[hitRenderers.Length];
        MaterialPropertyBlock flashBlock = new MaterialPropertyBlock();
        for (int i = 0; i < hitRenderers.Length; i++)
        {
            Renderer renderer = hitRenderers[i];
            if (renderer == null)
                continue;
            renderer.GetPropertyBlock(flashBlock);
            originalFlashBlocks[i] = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(originalFlashBlocks[i]);
            flashBlock.SetColor(BaseColor, Color.white * 2f);
            flashBlock.SetColor(LegacyColor, Color.white * 2f);
            renderer.SetPropertyBlock(flashBlock);
        }
        while (Time.time < flashUntil)
            yield return null;
        RestoreHitFlash();
    }

    private void RestoreHitFlash()
    {
        if (originalFlashBlocks == null) return;
        for (int i = 0; i < hitRenderers.Length; i++)
        {
            Renderer renderer = hitRenderers[i];
            if (renderer != null && originalFlashBlocks[i] != null)
                renderer.SetPropertyBlock(originalFlashBlocks[i]);
        }
        originalFlashBlocks = null;
        hitFlash = null;
    }

    private void OnDisable()
    {
        if (hitFlash != null) StopCoroutine(hitFlash);
        RestoreHitFlash();
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || isDead)
            return;

        int healed = amount >= maxHealth - Current ? maxHealth : Current + amount;
        if (healed == Current)
            return;

        Current = healed;
        OnChanged.Invoke(Current, maxHealth);
    }
}

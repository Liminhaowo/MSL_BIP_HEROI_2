using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Health))]
public sealed class SolarAwakening : MonoBehaviour
{
    [Header("Despertar Solar")]
    [Range(0f, 1f)] public float healthThreshold = 0.5f;
    public int pulseDamage = 25;
    [Header("Visual da transformação")]
    [Range(0f, 1f)] public float goldTintStrength = 0.62f;
    [Min(0f)] public float goldEmissionStrength = 1.5f;
    [Min(0.1f)] public float transformationDuration = 1.15f;
    public Color solarGold = new Color(1f, 0.58f, 0.08f, 1f);
    public bool Active { get; private set; }
    private Health health;
    private LineRenderer aura;
    private ParticleSystem burst;
    private Coroutine transformation;
    private bool solarSequencePlayed;
    private MaterialPropertyBlock workingBlock;
    private bool started;
    private readonly List<RendererState> renderers = new List<RendererState>();
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private sealed class RendererState
    {
        public Renderer renderer;
        public Material[] materials;
        public ColorState[] colors;
    }
    private sealed class ColorState
    {
        public Color originalBase, originalColor, originalEmission;
        public Color appliedBase, appliedColor, appliedEmission;
        public bool hasBase, hasColor, hasEmission, applied;
    }
    private void Awake()
    {
        workingBlock = new MaterialPropertyBlock();
        health = GetComponent<Health>();
    }
    private void OnEnable()
    {
        if (health == null) return;
        health.OnChanged.AddListener(OnHealthChanged);
        if (started) Refresh();
    }
    private void Start()
    {
        started = true;
        Refresh();
    }
    private void OnHealthChanged(int current, int maximum) { Refresh(); }
    public void Refresh()
    {
        if (!isActiveAndEnabled || health == null) return;
        bool active = ChapterProgression.Instance != null && ChapterProgression.Instance.SolarUnlocked &&
                      health.Current > 0 && health.Current <= health.maxHealth * healthThreshold;
        if (active == Active) return;
        Active = active;
        if (active && AetherSoundscape.Instance != null) AetherSoundscape.Instance.Solar();
        if (active && ChapterStatistics.Instance != null) ChapterStatistics.Instance.SolarActivated();
        if (active && ChapterProgression.Instance != null) ChapterProgression.Instance.AnnounceSolar();
        if (active) BeginTransformation();
        else RestoreVisuals();
        if (active && aura == null)
        {
            GameObject effect = new GameObject("Aura Solar");
            effect.transform.SetParent(transform, false);
            aura = effect.AddComponent<LineRenderer>();
            PlayerCombat combat = GetComponentInChildren<PlayerCombat>();
            Renderer source = combat != null && combat.lightPulsePrefab != null ? combat.lightPulsePrefab.GetComponentInChildren<Renderer>() : null;
            if (source != null) aura.sharedMaterial = source.sharedMaterial;
            aura.useWorldSpace = true;
            aura.loop = true;
            aura.positionCount = 48;
            aura.startWidth = aura.endWidth = 0.075f;
            aura.startColor = aura.endColor = new Color(1f, 0.58f, 0.08f, 0.95f);
        }
        if (aura != null) aura.enabled = active;
    }

    private void BeginTransformation()
    {
        renderers.Clear();
        LightBeam beam = GetComponentInChildren<LightBeam>(true);
        foreach (Renderer item in GetComponentsInChildren<Renderer>(true))
        {
            if (item == null || (beam != null && beam.OwnsVisual(item))) continue;
            Material[] materials = item.sharedMaterials;
            ColorState[] colors = new ColorState[materials.Length];
            MaterialPropertyBlock rendererBlock = new MaterialPropertyBlock();
            item.GetPropertyBlock(rendererBlock);
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null) continue;
                workingBlock.Clear();
                item.GetPropertyBlock(workingBlock, i);
                MaterialPropertyBlock original = workingBlock.isEmpty ? rendererBlock : workingBlock;
                ColorState color = new ColorState();
                color.hasBase = material.HasProperty(BaseColorId);
                color.hasColor = material.HasProperty(ColorId);
                color.hasEmission = material.HasProperty(EmissionColorId);
                if (color.hasBase) color.originalBase = original.HasColor(BaseColorId) ? original.GetColor(BaseColorId) : material.GetColor(BaseColorId);
                if (color.hasColor) color.originalColor = original.HasColor(ColorId) ? original.GetColor(ColorId) : material.GetColor(ColorId);
                if (color.hasEmission) color.originalEmission = original.HasColor(EmissionColorId) ? original.GetColor(EmissionColorId) : material.GetColor(EmissionColorId);
                colors[i] = color;
            }
            renderers.Add(new RendererState { renderer = item, materials = materials, colors = colors });
        }
        if (transformation != null) StopCoroutine(transformation);
        transformation = StartCoroutine(TransformGold());
        CreateBurst();
        if (!solarSequencePlayed && ChapterProgression.Instance != null && ChapterProgression.Instance.Cinematics != null)
        {
            solarSequencePlayed = true;
            ChapterProgression.Instance.Cinematics.PlaySolarAwakening(transform);
        }
    }

    private IEnumerator TransformGold()
    {
        float elapsed = 0f;
        while (elapsed < transformationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, transformationDuration));
            ApplyGold(Mathf.Lerp(0.25f, 1f, Mathf.SmoothStep(0f, 1f, t)));
            yield return null;
        }
        ApplyGold(1f);
        transformation = null;
    }

    private void ApplyGold(float amount)
    {
        foreach (RendererState state in renderers)
        {
            if (state.renderer == null) continue;
            for (int i = 0; i < state.materials.Length; i++)
            {
                Material material = state.materials[i];
                ColorState color = state.colors[i];
                if (material == null || color == null) continue;
                workingBlock.Clear();
                state.renderer.GetPropertyBlock(workingBlock, i);
                if (workingBlock.isEmpty)
                    state.renderer.GetPropertyBlock(workingBlock);
                if (color.hasBase)
                    workingBlock.SetColor(BaseColorId, color.appliedBase = Color.Lerp(color.originalBase, solarGold, goldTintStrength * amount));
                if (color.hasColor)
                    workingBlock.SetColor(ColorId, color.appliedColor = Color.Lerp(color.originalColor, solarGold, goldTintStrength * amount));
                if (color.hasEmission)
                    workingBlock.SetColor(EmissionColorId, color.appliedEmission = solarGold * (goldEmissionStrength * amount));
                state.renderer.SetPropertyBlock(workingBlock, i);
                color.applied = true;
            }
        }
    }

    private void RestoreVisuals()
    {
        if (transformation != null)
        {
            StopCoroutine(transformation);
            transformation = null;
        }
        if (renderers == null) return;
        foreach (RendererState state in renderers)
        {
            if (state.renderer == null) continue;
            if (workingBlock == null) continue;
            Material[] currentMaterials = state.renderer.sharedMaterials;
            int count = Mathf.Min(state.colors.Length, currentMaterials.Length);
            for (int i = 0; i < count; i++)
            {
                ColorState color = state.colors[i];
                if (color == null || !color.applied || currentMaterials[i] != state.materials[i]) continue;
                workingBlock.Clear();
                state.renderer.GetPropertyBlock(workingBlock, i);
                if (color.hasBase && workingBlock.HasColor(BaseColorId) && workingBlock.GetColor(BaseColorId) == color.appliedBase)
                    workingBlock.SetColor(BaseColorId, color.originalBase);
                if (color.hasColor && workingBlock.HasColor(ColorId) && workingBlock.GetColor(ColorId) == color.appliedColor)
                    workingBlock.SetColor(ColorId, color.originalColor);
                if (color.hasEmission && workingBlock.HasColor(EmissionColorId) && workingBlock.GetColor(EmissionColorId) == color.appliedEmission)
                    workingBlock.SetColor(EmissionColorId, color.originalEmission);
                state.renderer.SetPropertyBlock(workingBlock, i);
            }
        }
        renderers.Clear();
    }

    private void CreateBurst()
    {
        if (burst == null)
        {
            GameObject effect = new GameObject("Explosão do Despertar Solar");
            effect.transform.SetParent(transform, false);
            effect.transform.localPosition = Vector3.up * 1.1f;
            burst = effect.AddComponent<ParticleSystem>();
            burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = burst.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.65f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = solarGold;
            main.maxParticles = 48;
            var emission = burst.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });
            var shape = burst.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.55f;
        }
        burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        burst.Play(true);
    }
    private void LateUpdate()
    {
        if (!Active || aura == null) return;
        float rotation = Time.time * 1.3f;
        for (int i = 0; i < aura.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / aura.positionCount + rotation;
            float height = 0.2f + 1.5f * i / (aura.positionCount - 1f);
            aura.SetPosition(i, transform.position + new Vector3(Mathf.Cos(angle) * 0.48f, height, Mathf.Sin(angle) * 0.48f));
        }
    }
    private void OnDisable()
    {
        RestoreVisuals();
        if (health != null) health.OnChanged.RemoveListener(OnHealthChanged);
        Active = false;
        if (aura != null) aura.enabled = false;
    }
    private void OnDestroy()
    {
        RestoreVisuals();
        if (health != null) health.OnChanged.RemoveListener(OnHealthChanged);
    }
}

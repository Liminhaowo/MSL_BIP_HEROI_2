using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-40)]
[RequireComponent(typeof(PlayerCombat))]
public sealed class LightBeam : MonoBehaviour
{
    [Header("Energia")]
    public float maxEnergy = 100f;
    public float channelSeconds = 3f;
    public float rechargeSeconds = 5f;

    [Header("Combate")]
    public float damagePerSecond = 80f;
    public float solarDamagePerSecond = 140f;
    public float damageInterval = 0.2f;
    public float range = 35f;

    [Header("Efeito visual")]
    public float coreWidth = 0.1f;
    public float glowWidth = 0.24f;
    [Min(1f)] public float solarWidthMultiplier = 2.5f;
    public Color normalCoreColor = new Color(0.8f, 0.98f, 1f);
    public Color normalGlowColor = new Color(0.2f, 0.8f, 1f);
    public Color solarCoreColor = new Color(1f, 0.94f, 0.6f);
    public Color solarGlowColor = new Color(1f, 0.55f, 0.04f);
    public Material material;

    public float Energy { get; private set; }
    public float NormalizedEnergy => maxEnergy > 0f ? Mathf.Clamp01(Energy / maxEnergy) : 0f;
    public bool IsChanneling { get; private set; }
    public bool IsReady => !IsChanneling && !IsExhausted && Energy > 0f;
    public bool IsFull => Energy >= Mathf.Max(0.01f, maxEnergy) - 0.001f;
    public bool IsExhausted { get; private set; }

    private PlayerCombat combat;
    private PlayerMovement movement;
    private Health ownHealth;
    private BipCamera aimCamera;
    private InputAction action;
    private GameObject visual;
    private LineRenderer core;
    private LineRenderer glow;
    private LineRenderer middle;
    private Transform originEffect;
    private Transform impactEffect;
    private Renderer originRenderer;
    private Renderer impactRenderer;
    private Material visualMaterial;
    private Health previousTarget;
    private float tickTime;
    private float fractionalDamage;
    private SolarAwakening solar;
    private MaterialPropertyBlock beamProperties;
    private readonly HashSet<Health> stunnedTargets = new HashSet<Health>();

    private void Awake()
    {
        combat = GetComponent<PlayerCombat>();
        movement = GetComponentInParent<PlayerMovement>();
        solar = GetComponentInParent<SolarAwakening>();
        ownHealth = GetComponentInParent<Health>();
        action = InputSystem.actions != null ? InputSystem.actions.FindAction("Pulse") : null;
        Energy = Mathf.Max(0.01f, maxEnergy);
    }

    private void Update()
    {
        Energy = Mathf.Clamp(Energy, 0f, Mathf.Max(0.01f, maxEnergy));
        if (aimCamera == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null) aimCamera = mainCamera.GetComponent<BipCamera>();
        }
        bool held = action != null && action.IsPressed();
        bool allowed = QuestFlags.HasLightPulse && combat != null && combat.isActiveAndEnabled &&
            (movement == null || (movement.isActiveAndEnabled && !movement.IsDashing && !movement.TransferLocked)) && combat.firePoint != null &&
            (ownHealth == null || ownHealth.Current > 0) && !DialogueUI.Busy && !ChapterMenus.BlocksGameplay && !ChapterMenus.JustClosed && (ChapterProgression.Instance == null || !ChapterProgression.Instance.GameplayLocked) && Application.isFocused &&
            Time.timeScale > 0f && (aimCamera == null || (aimCamera.CursorLocked && !aimCamera.CapturedThisFrame));

        if (IsChanneling && (!held || !allowed))
            StopChannel();
        if (!IsChanneling && allowed && IsReady && action != null && action.WasPressedThisFrame())
            StartChannel();

        if (IsChanneling)
        {
            float drain = Mathf.Max(0.01f, maxEnergy) / Mathf.Max(0.01f, channelSeconds);
            float activeTime = Mathf.Min(Time.deltaTime, Energy / drain);
            TraceAndDamage(activeTime);
            Energy = Mathf.Max(0f, Energy - drain * activeTime);
            if (Energy <= 0.000001f)
            {
                Energy = 0f;
                IsExhausted = true;
                StopChannel();
            }
        }
        else if (Energy < Mathf.Max(0.01f, maxEnergy) && Time.timeScale > 0f)
        {
            float limit = Mathf.Max(0.01f, maxEnergy);
            Energy = Mathf.Min(limit, Energy + limit / Mathf.Max(0.01f, rechargeSeconds) * Time.deltaTime);
            if (Energy >= limit - 0.001f)
            {
                Energy = limit;
                IsExhausted = false;
                stunnedTargets.Clear();
            }
        }
    }

    private void StartChannel()
    {
        EnsureVisual();
        IsChanneling = true;
        previousTarget = null;
        tickTime = 0f;
        fractionalDamage = 0f;
        visual.SetActive(true);
    }

    public void StopChannel()
    {
        IsChanneling = false;
        previousTarget = null;
        tickTime = 0f;
        fractionalDamage = 0f;
        if (visual != null)
            visual.SetActive(false);
    }

    private void OnDisable()
    {
        StopChannel();
    }

    private void OnDestroy()
    {
        if (visualMaterial != null)
            Destroy(visualMaterial);
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
            StopChannel();
    }

    private void TraceAndDamage(float activeTime)
    {
        if (solar == null) solar = GetComponentInParent<SolarAwakening>();
        bool solarActive = solar != null && solar.Active;
        float widthMultiplier = solarActive ? Mathf.Max(1f, solarWidthMultiplier) : 1f;
        float innerWidth = Mathf.Max(0.01f, coreWidth) * widthMultiplier;
        float outerWidth = Mathf.Max(coreWidth, glowWidth) * widthMultiplier;
        core.startWidth = core.endWidth = innerWidth;
        middle.startWidth = middle.endWidth = (innerWidth + outerWidth) * 0.5f;
        glow.startWidth = glow.endWidth = outerWidth;
        Color coreColor = solarActive ? solarCoreColor : normalCoreColor;
        Color glowColor = solarActive ? solarGlowColor : normalGlowColor;
        Color middleColor = Color.Lerp(coreColor, glowColor, 0.5f);
        SetVisualColor(core, coreColor);
        SetVisualColor(middle, middleColor);
        SetVisualColor(glow, glowColor);
        SetVisualColor(originRenderer, middleColor);
        SetVisualColor(impactRenderer, middleColor);
        float pulse = solarActive ? 1f + Mathf.Sin(Time.time * 10f) * 0.06f : 1f;
        originEffect.localScale = Vector3.one * (solarActive ? 0.36f : 0.22f) * pulse;
        impactEffect.localScale = Vector3.one * (solarActive ? 0.46f : 0.3f) * pulse;
        Vector3 start = combat.firePoint.position;
        Vector3 target = aimCamera != null ? aimCamera.AimPoint() : start + combat.firePoint.forward * range;
        Vector3 desired = target - start;
        Vector3 direction = desired.sqrMagnitude > 0.0001f ? desired.normalized : combat.firePoint.forward;
        Vector3 bodyOrigin = (movement != null ? movement.transform.position : transform.position) + Vector3.up * 0.9f;
        Vector3 toMuzzle = start - bodyOrigin;
        if (toMuzzle.sqrMagnitude > 0.0001f)
        {
            foreach (RaycastHit obstruction in Physics.SphereCastAll(bodyOrigin, 0.15f, toMuzzle.normalized,
                         toMuzzle.magnitude, PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore))
            {
                if (Ignored(obstruction.collider))
                    continue;
                start = bodyOrigin;
                break;
            }
        }

        Vector3 end = start + direction * Mathf.Max(0f, range);
        Health targetHealth = null;
        Collider first = null;
        foreach (Collider overlap in Physics.OverlapSphere(start, 0.03f, PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore))
        {
            if (Ignored(overlap))
                continue;
            first = overlap;
            end = start;
            break;
        }
        if (first == null)
        {
            RaycastHit[] hits = Physics.RaycastAll(start, direction, Mathf.Max(0f, range), PlayerBoundaryPhysics.QueryMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (Ignored(hit.collider))
                    continue;
                first = hit.collider;
                end = hit.point;
                break;
            }
        }
        if (first != null)
        {
            Health candidate = first.GetComponentInParent<Health>();
            if (candidate != null && candidate != ownHealth && candidate.Current > 0 &&
                candidate.gameObject.activeInHierarchy && (combat.enemyLayers.value & (1 << candidate.gameObject.layer)) != 0)
                targetHealth = candidate;
        }

        core.SetPosition(0, start);
        core.SetPosition(1, end);
        middle.SetPosition(0, start);
        middle.SetPosition(1, end);
        glow.SetPosition(0, start);
        glow.SetPosition(1, end);
        originEffect.position = start;
        impactEffect.position = end;
        impactEffect.gameObject.SetActive(first != null);

        if (targetHealth != previousTarget || (targetHealth != null && targetHealth.invulnerable))
        {
            previousTarget = targetHealth;
            tickTime = 0f;
            fractionalDamage = 0f;
        }
        if (targetHealth == null || targetHealth.invulnerable)
        {
            if (ChapterStatistics.Instance != null) ChapterStatistics.Instance.BeamTime(activeTime, false);
            return;
        }
        if (ChapterStatistics.Instance != null) ChapterStatistics.Instance.BeamTime(activeTime, true);
        tickTime += activeTime;
        float interval = Mathf.Max(0.01f, damageInterval);
        while (tickTime + 0.00001f >= interval && targetHealth.Current > 0 && !targetHealth.invulnerable)
        {
            tickTime -= interval;
            if (!stunnedTargets.Contains(targetHealth))
            {
                IStunnable stunnable = targetHealth.GetComponentInParent<IStunnable>();
                if (stunnable != null && stunnable.TryStun())
                    stunnedTargets.Add(targetHealth);
            }
            fractionalDamage += Mathf.Max(0f, solarActive ? solarDamagePerSecond : damagePerSecond) * interval;
            int amount = Mathf.FloorToInt(fractionalDamage + 0.00001f);
            fractionalDamage -= amount;
            if (amount > 0)
                targetHealth.TakeDamage(amount, movement != null ? movement.gameObject : gameObject);
        }
    }

    private bool Ignored(Collider collider)
    {
        return collider == null || collider.transform.IsChildOf(transform) ||
            (movement != null && collider.GetComponentInParent<PlayerMovement>() == movement) ||
            collider.GetComponentInParent<LightPulse>() != null;
    }

    private void EnsureVisual()
    {
        if (visual != null)
            return;
        visual = new GameObject("Efeito LightBeam");
        visual.transform.SetParent(transform, false);
        Renderer pulse = combat.lightPulsePrefab != null ? combat.lightPulsePrefab.GetComponentInChildren<Renderer>() : null;
        Material source = material != null ? material : pulse != null ? pulse.sharedMaterial : null;
        Shader fallback = Shader.Find("Universal Render Pipeline/Lit");
        if (source != null) visualMaterial = new Material(source);
        else if (fallback != null) visualMaterial = new Material(fallback);
        if (visualMaterial != null)
        {
            visualMaterial.EnableKeyword("_EMISSION");
            visualMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            visualMaterial.SetFloat("_Surface", 1f);
            visualMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            visualMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            visualMaterial.SetFloat("_ZWrite", 0f);
            visualMaterial.SetOverrideTag("RenderType", "Transparent");
            visualMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        glow = CreateLine("Brilho", glowWidth, visualMaterial, 0);
        middle = CreateLine("Camada intermediária", (coreWidth + glowWidth) * 0.5f, visualMaterial, 1);
        core = CreateLine("Núcleo", coreWidth, visualMaterial, 2);
        originEffect = CreateOrb("Emissão", visualMaterial, 0.22f);
        impactEffect = CreateOrb("Impacto", visualMaterial, 0.3f);
        originRenderer = originEffect.GetComponent<Renderer>();
        impactRenderer = impactEffect.GetComponent<Renderer>();
    }

    private LineRenderer CreateLine(string objectName, float width, Material source, int order)
    {
        GameObject child = new GameObject(objectName);
        child.transform.SetParent(visual.transform, false);
        LineRenderer line = child.AddComponent<LineRenderer>();
        line.sharedMaterial = source;
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.sortingOrder = order;
        line.startWidth = line.endWidth = Mathf.Max(0.01f, width);
        line.startColor = line.endColor = Color.white;
        return line;
    }

    internal bool OwnsVisual(Renderer target)
    {
        return visual != null && target != null && target.transform.IsChildOf(visual.transform);
    }

    private void SetVisualColor(Renderer target, Color color)
    {
        if (target == null) return;
        if (beamProperties == null) beamProperties = new MaterialPropertyBlock();
        beamProperties.Clear();
        beamProperties.SetColor("_BaseColor", color);
        beamProperties.SetColor("_Color", color);
        beamProperties.SetColor("_EmissionColor", color * 2f);
        target.SetPropertyBlock(beamProperties);
    }

    private Transform CreateOrb(string objectName, Material source, float size)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = objectName;
        orb.transform.SetParent(visual.transform, false);
        orb.transform.localScale = Vector3.one * size;
        Collider collider = orb.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        orb.GetComponent<Renderer>().sharedMaterial = source;
        return orb.transform;
    }
}

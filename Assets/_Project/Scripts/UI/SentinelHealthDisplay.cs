using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Health))]
public sealed class SentinelHealthDisplay : MonoBehaviour
{
    [Header("Barra da sentinela")]
    public float heightAboveCollider = 0.35f;
    public float visibleAfterDamage = 3f;
    public float worldScale = 0.012f;

    private Health health;
    private SentinelAI sentinel;
    private Canvas canvas;
    private float visibleUntil;
    private int previousHealth;

    private void Start()
    {
        health = GetComponent<Health>();
        sentinel = GetComponent<SentinelAI>();
        previousHealth = health.Current;
        CreateBar();
        health.OnChanged.AddListener(OnHealthChanged);
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnChanged.RemoveListener(OnHealthChanged);
    }

    private void LateUpdate()
    {
        if (canvas == null || health == null)
            return;
        bool fighting = sentinel != null && (sentinel.CurrentState == SentinelState.Perseguir ||
                                               sentinel.CurrentState == SentinelState.Atacar ||
                                               sentinel.CurrentState == SentinelState.Suspeita);
        canvas.enabled = health.Current > 0 && (fighting || Time.time < visibleUntil);
        Camera camera = Camera.main;
        if (camera != null)
            canvas.transform.rotation = camera.transform.rotation;
    }

    private void OnHealthChanged(int current, int maximum)
    {
        if (current < previousHealth)
            visibleUntil = Time.time + visibleAfterDamage;
        previousHealth = current;
    }

    private void CreateBar()
    {
        GameObject bar = new GameObject("SentinelHealthBar", typeof(RectTransform), typeof(Canvas));
        bar.SetActive(false);
        bar.transform.SetParent(transform, false);
        Collider body = GetComponent<Collider>();
        float top = body != null ? body.bounds.max.y - transform.position.y : 1.8f;
        bar.transform.localPosition = Vector3.up * (top + heightAboveCollider);
        bar.transform.localScale = Vector3.one * worldScale;
        canvas = bar.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)bar.transform).sizeDelta = new Vector2(100f, 10f);

        GameObject sliderObject = new GameObject("Bar", typeof(RectTransform), typeof(Image), typeof(Slider));
        sliderObject.transform.SetParent(bar.transform, false);
        RectTransform rect = (RectTransform)sliderObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Image background = sliderObject.GetComponent<Image>();
        background.color = AetherPalette.Alpha(AetherPalette.Void, 0.9f);
        background.raycastTarget = false;

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(sliderObject.transform, false);
        RectTransform fill = (RectTransform)fillObject.transform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(2f, 2f);
        fill.offsetMax = new Vector2(-2f, -2f);
        Image image = fillObject.GetComponent<Image>();
        image.color = AetherPalette.Ruby;
        image.raycastTarget = false;
        Slider slider = sliderObject.GetComponent<Slider>();
        slider.fillRect = fill;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        HealthBar binding = sliderObject.AddComponent<HealthBar>();
        binding.health = health;
        binding.slider = slider;
        bar.SetActive(true);
        canvas.enabled = false;
    }
}

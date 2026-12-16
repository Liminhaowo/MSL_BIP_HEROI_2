using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    public Health health;
    public Slider slider;

    private void OnEnable()
    {
        if (health != null)
        {
            health.OnChanged.AddListener(UpdateBar);
            UpdateBar(health.Current, health.maxHealth);
        }
    }

    private void Start()
    {
        if (health == null || slider == null)
            Debug.LogError("HealthBar precisa de Health e Slider atribuídos.", this);
    }

    private void OnDisable()
    {
        if (health != null)
            health.OnChanged.RemoveListener(UpdateBar);
    }

    private void UpdateBar(int current, int maximum)
    {
        if (slider != null)
            slider.value = maximum > 0 ? (float)current / maximum : 0f;
    }
}

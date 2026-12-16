using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LightBeamEnergyBar : MonoBehaviour
{
    [Header("Interface da habilidade")]
    public LightBeam beam;
    public CanvasGroup visibility;
    public Image fill;
    public TMP_Text label;
    public Color readyColor = new Color(0.15f, 0.9f, 1f);
    public Color chargingColor = new Color(0.2f, 0.5f, 0.9f);
    public Color exhaustedColor = new Color(0.5f, 0.3f, 0.35f);
    private TMP_Text dashLabel;
    private PlayerMovement movement;

    private void LateUpdate()
    {
        if (movement == null && beam != null)
            movement = beam.GetComponentInParent<PlayerMovement>();
        if (dashLabel == null && label != null)
        {
            dashLabel = Instantiate(label, transform.parent);
            dashLabel.name = "DashStatus";
            dashLabel.rectTransform.anchorMin = dashLabel.rectTransform.anchorMax = new Vector2(0f, 1f);
            dashLabel.rectTransform.pivot = new Vector2(0f, 1f);
            dashLabel.rectTransform.anchoredPosition = new Vector2(32f, -102f);
            dashLabel.rectTransform.sizeDelta = new Vector2(320f, 22f);
            dashLabel.raycastTarget = false;
        }
        if (dashLabel != null && movement != null)
            dashLabel.text = movement.DashRemaining > 0f ? $"DASH — C | {movement.DashRemaining:F1}s" : "DASH — C | PRONTO";
        bool unlocked = QuestFlags.HasLightPulse && beam != null;
        if (visibility != null)
        {
            visibility.alpha = unlocked ? 1f : 0f;
            visibility.blocksRaycasts = false;
            visibility.interactable = false;
        }
        if (!unlocked)
            return;
        if (fill != null)
        {
            RectTransform rect = fill.rectTransform;
            RectTransform parent = rect.parent as RectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(3f, 0f);
            rect.sizeDelta = new Vector2(parent != null ? Mathf.Max(0f, parent.rect.width - 6f) * beam.NormalizedEnergy : 0f, -6f);
            fill.color = beam.IsExhausted && beam.Energy <= 0f ? exhaustedColor : beam.IsReady || beam.IsChanneling ? readyColor : chargingColor;
        }
        if (label != null)
            label.text = beam.IsChanneling ? "LightBeam [Q] — CANALIZANDO" : beam.IsReady
                ? (beam.IsFull ? "LightBeam [Q] — PRONTO" : "LightBeam [Q] — DISPONÍVEL") : beam.IsExhausted && beam.Energy <= 0f ? "LightBeam [Q] — ESGOTADO" : "LightBeam [Q] — RECARREGANDO";
    }
}

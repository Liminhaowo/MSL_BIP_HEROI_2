using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class CharacterShowcaseBootstrap : MonoBehaviour
{
    [Header("Progressão")]
    public bool startWithPulse = true;

    private void Awake()
    {
        QuestFlags.HasLightPulse = startWithPulse;
        QuestFlags.BossDefeated = false;
    }
}

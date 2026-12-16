using UnityEngine;

public sealed class ForgeAccessBarrier : MonoBehaviour
{
    private void Update()
    {
        if (ChapterProgression.Instance != null && ChapterProgression.Instance.ForgeAccessible)
            gameObject.SetActive(false);
    }
}

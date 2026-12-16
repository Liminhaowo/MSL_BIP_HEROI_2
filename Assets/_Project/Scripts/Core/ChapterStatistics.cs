using UnityEngine;

public sealed class ChapterStatistics : MonoBehaviour
{
    public static ChapterStatistics Instance { get; private set; }
    public static int SessionDeaths { get; private set; }
    public static int SessionRestarts { get; private set; }
    [Header("Referências da pontuação")]
    public float bestTime = 480f;
    public float worstTime = 1200f;
    public float TimeElapsed { get; private set; }
    public int DamageReceived { get; private set; }
    public int DamageDealt { get; private set; }
    public int RequiredDefeated { get; private set; }
    public int RequiredTotal { get; private set; } = 6;
    public int SummonedDefeated { get; private set; }
    public int PulsesFired { get; private set; }
    public int PulsesHit { get; private set; }
    public float BeamDuration { get; private set; }
    public float BeamHitDuration { get; private set; }
    public int Dashes { get; private set; }
    public int SolarActivations { get; private set; }
    public bool Finished { get; private set; }
    private bool frozen;
    private Health player;
    public void Initialize(Health playerHealth)
    {
        Instance = this;
        player = playerHealth;
        Health.DamageApplied -= OnDamage;
        Health.DamageApplied += OnDamage;
    }
    private void Update()
    {
        if (!frozen && ChapterProgression.Instance != null && !ChapterProgression.Instance.GameplayLocked)
            TimeElapsed += Time.deltaTime;
    }
    private void OnDamage(Health target, int amount, GameObject source)
    {
        if (frozen || amount <= 0) return;
        if (target == player) DamageReceived += amount;
        else if (player != null && source != null && source.transform.root == player.transform.root) DamageDealt += amount;
    }
    public void SentinelDefeated(bool original)
    {
        if (frozen) return;
        if (original) RequiredDefeated++; else SummonedDefeated++;
    }
    public void SetRequiredTotal(int total) { RequiredTotal = Mathf.Max(6, total); }
    public void PulseFired() { if (!frozen) PulsesFired++; }
    public void PulseHit() { if (!frozen) PulsesHit++; }
    public void BeamTime(float duration, bool hit) { if (frozen) return; BeamDuration += duration; if (hit) BeamHitDuration += duration; }
    public void DashUsed() { if (!frozen) Dashes++; }
    public void SolarActivated() { if (!frozen) SolarActivations++; }
    public void Defeat() { if (frozen) return; SessionDeaths++; frozen = true; }
    public void Victory() { if (frozen) return; Finished = true; frozen = true; }
    public static void NewCampaign() { SessionDeaths = 0; SessionRestarts = 0; }
    public static void Restarted() { SessionRestarts++; }
    public float PulseAccuracy => PulsesFired > 0 ? (float)PulsesHit / PulsesFired : 0f;
    public float BeamAccuracy => BeamDuration > 0 ? Mathf.Clamp01(BeamHitDuration / BeamDuration) : 0f;
    public int Score
    {
        get
        {
            if (!Finished) return 0;
            float timeScore = 2500f * (1f - Mathf.InverseLerp(bestTime, Mathf.Max(bestTime + 1f, worstTime), TimeElapsed));
            float healthScore = 2500f * (1f - Mathf.Clamp01((float)DamageReceived / Mathf.Max(1, player != null ? player.maxHealth : 100)));
            float accuracy = 1000f * (PulseAccuracy + BeamAccuracy);
            float objectives = RequiredDefeated >= RequiredTotal ? 2000f : 0f;
            float survival = Mathf.Max(0f, 1000f - (SessionDeaths + SessionRestarts) * 250f);
            return Mathf.Clamp(Mathf.RoundToInt(timeScore + healthScore + accuracy + objectives + survival), 0, 10000);
        }
    }
    public string Rank => Score >= 9000 ? "S — Herói da Luz" : Score >= 7500 ? "A — Guardião da Luz" : Score >= 6000 ? "B — Guerreiro" : Score >= 4000 ? "C — Aprendiz" : "D — Sobrevivente";
    private void OnDestroy()
    {
        Health.DamageApplied -= OnDamage;
        if (Instance == this) Instance = null;
    }
}

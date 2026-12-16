using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using UnityEngine.Events;

public enum ChapterStage { Introduction, SentinelTrial, ReturnToLumen, ForgeUnlocked, BossEncounter, VictorySequence, ChapterCompleted, PlayerDefeated }

public sealed class ChapterProgression : MonoBehaviour
{
    public static ChapterProgression Instance { get; private set; }
    public ChapterStage Stage { get; private set; } = ChapterStage.Introduction;
    public int DefeatedSentinels => defeated.Count;
    public int RequiredSentinels => originalSentinels.Count;
    public bool SolarUnlocked { get; private set; }
    public bool ForgeAccessible => SolarUnlocked && Stage != ChapterStage.PlayerDefeated;
    public bool CanWakeBoss => ForgeAccessible && (!portalRequired || forgeReached);
    public bool GameplayLocked => Stage == ChapterStage.VictorySequence || Stage == ChapterStage.ChapterCompleted ||
                                  Stage == ChapterStage.PlayerDefeated || (cinematics != null && cinematics.BlocksGameplay);
    public ChapterCinematics Cinematics => cinematics;
    private readonly HashSet<Health> defeated = new HashSet<Health>();
    private readonly Dictionary<Health, UnityAction> originalSentinels = new Dictionary<Health, UnityAction>();
    private Health player;
    private BossController boss;
    private Health bossEventSource;
    private GameObject barrier;
    private Material barrierMaterial;
    private SolarAwakening solar;
    private ChapterStatistics statistics;
    private ChapterCinematics cinematics;
    private float solarNoticeUntil;
    private bool portalRequired;
    private bool forgeReached;
    public void RegisterForgePortal() { portalRequired = true; }
    public void MarkForgeReached() { if (ForgeAccessible) forgeReached = true; }
    public void AnnounceSolar() { solarNoticeUntil = Time.time + 2f; }

    public void Initialize(Health playerHealth, BossController bossController, SentinelTrialRoster roster = null)
    {
        if (Instance == this) return;
        if (Instance != null && Instance != this) { enabled = false; return; }
        Instance = this;
        player = playerHealth;
        boss = bossController;
        cinematics = GetComponent<ChapterCinematics>();
        if (cinematics == null) cinematics = gameObject.AddComponent<ChapterCinematics>();
        cinematics.Initialize(player != null ? player.transform : null);
        statistics = gameObject.GetComponent<ChapterStatistics>();
        if (statistics == null) statistics = gameObject.AddComponent<ChapterStatistics>();
        statistics.Initialize(player);
        AetherSoundscape soundscape = GetComponent<AetherSoundscape>();
        if (soundscape == null) soundscape = gameObject.AddComponent<AetherSoundscape>();
        soundscape.Initialize(player);
        if (GetComponent<ChapterMenus>() == null) gameObject.AddComponent<ChapterMenus>();
        QuestFlags.HasLightPulse = false;
        QuestFlags.BossDefeated = false;
        bool rosterIsValid = roster != null && IsRosterValid(roster.sentinels);
        if (roster != null)
        {
            if (rosterIsValid)
                foreach (Health health in roster.sentinels) RegisterSentinel(health);
            else Debug.LogError("Registro de sentinelas inválido; a provação permanece bloqueada até ser corrigido.", roster);
        }
        else
        {
            GameObject group = GameObject.Find("Sentinelas_Rubras");
            if (group != null)
                foreach (SentinelAI sentinel in group.GetComponentsInChildren<SentinelAI>(true))
                    RegisterSentinel(sentinel.GetComponent<Health>());
        }
        if (originalSentinels.Count < 6)
            Debug.LogError($"A campanha precisa de pelo menos seis sentinelas; encontradas: {originalSentinels.Count}.", this);
        if (statistics != null) statistics.SetRequiredTotal(originalSentinels.Count);
        if (rosterIsValid && player != null)
        {
            SentinelRoomLocks roomLocks = GetComponent<SentinelRoomLocks>();
            if (roomLocks == null) roomLocks = gameObject.AddComponent<SentinelRoomLocks>();
            roomLocks.Initialize(player, roster);
        }
        if (player != null)
        {
            player.OnDeath.AddListener(PlayerDied);
            solar = player.GetComponent<SolarAwakening>();
            if (solar == null) solar = player.gameObject.AddComponent<SolarAwakening>();
        }
        bossEventSource = boss != null ? boss.health : null;
        if (bossEventSource != null) bossEventSource.OnDeath.AddListener(BossDied);
        CreateBarrier();
    }

    private static bool IsRosterValid(Health[] sentinels)
    {
        if (sentinels == null || sentinels.Length < 6) return false;
        HashSet<Health> unique = new HashSet<Health>();
        foreach (Health health in sentinels)
            if (health == null || health.GetComponent<SentinelAI>() == null || !unique.Add(health)) return false;
        return true;
    }

    private void RegisterSentinel(Health health)
    {
        if (health == null || originalSentinels.ContainsKey(health)) return;
        UnityAction onDeath = () => SentinelDied(health);
        originalSentinels.Add(health, onDeath);
        health.OnDeath.AddListener(onDeath);
    }

    private void CreateBarrier()
    {
        barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barrier.name = "Selo da Forja";
        barrier.transform.position = new Vector3(0f, 2.5f, 64.5f);
        barrier.transform.localScale = new Vector3(6f, 5f, 0.6f);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader != null)
        {
            barrierMaterial = new Material(shader);
            barrierMaterial.color = new Color(0.45f, 0.02f, 0.025f);
            barrier.GetComponent<Renderer>().sharedMaterial = barrierMaterial;
        }
    }

    private void SentinelDied(Health health)
    {
        if (health == null || health.Current != 0 || !originalSentinels.ContainsKey(health) || !defeated.Add(health)) return;
        if (statistics != null) statistics.SentinelDefeated(true);
        if (RequiredSentinels >= 6 && defeated.Count >= RequiredSentinels && Stage == ChapterStage.SentinelTrial)
        {
            Stage = ChapterStage.ReturnToLumen;
            if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Objective();
        }
    }

    private void PlayerDied()
    {
        if (Stage != ChapterStage.ChapterCompleted && Stage != ChapterStage.VictorySequence)
        {
            Stage = ChapterStage.PlayerDefeated;
            if (statistics != null) statistics.Defeat();
            if (cinematics != null) cinematics.PlayDefeatSequence(player != null ? player.transform : null);
            if (boss != null) boss.HandlePlayerDefeat();
            if (player != null)
            {
                LightBeam beam = player.GetComponentInChildren<LightBeam>();
                if (beam != null) beam.StopChannel();
            }
        }
    }
    private void BossDied()
    {
        if (Stage == ChapterStage.PlayerDefeated || (player != null && player.Current <= 0)) return;
        Stage = ChapterStage.VictorySequence;
        if (statistics != null) statistics.Victory();
        if (cinematics != null) cinematics.PlayVictorySequence(boss != null ? boss.transform : null);
        if (boss != null) boss.NeutralizeSummons();
        if (player != null)
        {
            player.invulnerable = true;
            LightBeam beam = player.GetComponentInChildren<LightBeam>();
            if (beam != null) beam.StopChannel();
        }
        StartCoroutine(FinishVictory());
    }
    private IEnumerator FinishVictory()
    {
        Renderer[] visuals = boss != null ? boss.GetComponentsInChildren<Renderer>() : new Renderer[0];
        MaterialPropertyBlock[] blocks = new MaterialPropertyBlock[visuals.Length];
        for (int i = 0; i < visuals.Length; i++)
        {
            blocks[i] = new MaterialPropertyBlock();
            if (visuals[i] != null) visuals[i].GetPropertyBlock(blocks[i]);
        }
        float elapsed = 0f;
        MaterialPropertyBlock effect = new MaterialPropertyBlock();
        while (elapsed < 6f && Stage == ChapterStage.VictorySequence)
        {
            elapsed += Time.deltaTime;
            float fade = 1f - Mathf.Clamp01((elapsed - 1.5f) / 4f);
            for (int i = 0; i < visuals.Length; i++)
            {
                if (visuals[i] == null) continue;
                visuals[i].GetPropertyBlock(effect);
                effect.SetColor("_BaseColor", Color.Lerp(new Color(0.12f, 0.01f, 0.01f), Color.white, fade));
                effect.SetColor("_EmissionColor", new Color(0.5f * fade, 0f, 0f));
                visuals[i].SetPropertyBlock(effect);
            }
            yield return null;
        }
        if (Stage != ChapterStage.VictorySequence) yield break;
        for (int i = 0; i < visuals.Length; i++)
            if (visuals[i] != null) { visuals[i].SetPropertyBlock(blocks[i]); visuals[i].enabled = false; }
        Stage = ChapterStage.ChapterCompleted;
    }
    public void BeginEncounter()
    {
        if (Stage == ChapterStage.ForgeUnlocked) Stage = ChapterStage.BossEncounter;
    }
    public List<string> LinesFor(DialogueData data)
    {
        if (Stage == ChapterStage.Introduction)
        {
            List<string> lines = new List<string>(data.lines);
            lines.Add("Uma antiga escuridão tomou a Forja. O Imperador Rubro reuniu seus guardiões.");
            lines.Add($"Receba esta luz. Derrote as {RequiredSentinels} Sentinelas Rubras e retorne até mim.");
            return lines;
        }
        if (Stage == ChapterStage.SentinelTrial)
            return new List<string> { $"A provação continua, Bip. Sentinelas derrotadas: {DefeatedSentinels}/{RequiredSentinels}." };
        if (Stage == ChapterStage.ReturnToLumen)
            return new List<string> { "Você retornou. As Sentinelas Rubras foram derrotadas.", "Quando suas forças estiverem próximas do fim, a luz adormecida em você despertará.", "Este é o Despertar Solar. A Forja está aberta; enfrente o Imperador." };
        return new List<string> { "A luz está com você, Bip. Siga para a Forja." };
    }
    public void DialogueFinished()
    {
        if (Stage == ChapterStage.Introduction)
        {
            QuestFlags.HasLightPulse = true;
            if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Unlock();
            Stage = RequiredSentinels >= 6 && defeated.Count >= RequiredSentinels ? ChapterStage.ReturnToLumen : ChapterStage.SentinelTrial;
        }
        else if (Stage == ChapterStage.ReturnToLumen)
        {
            SolarUnlocked = true;
            if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Unlock();
            if (solar != null) solar.Refresh();
            Stage = ChapterStage.ForgeUnlocked;
            if (barrier != null) barrier.SetActive(false);
        }
    }
    public string Objective
    {
        get
        {
            if (Time.time < solarNoticeUntil && !GameplayLocked) return "DESPERTAR SOLAR";
            switch (Stage)
            {
                case ChapterStage.Introduction: return "Encontre Arcano Lumen.";
                case ChapterStage.SentinelTrial: return $"A Provação Rubra — Sentinelas: {DefeatedSentinels}/{RequiredSentinels}";
                case ChapterStage.ReturnToLumen: return "Retorne ao Arcano Lumen.";
                case ChapterStage.ForgeUnlocked: return portalRequired && !forgeReached ? "Suba e ative o portal para a Forja." : "Entre na Forja Imperial.";
                case ChapterStage.BossEncounter: return "Derrote o Imperador Rubro.";
                case ChapterStage.VictorySequence: return "Imperador Rubro derrotado!";
                case ChapterStage.ChapterCompleted: return "Capítulo concluído.";
                default: return "Bip ficou sem energia.";
            }
        }
    }
    private void OnDestroy()
    {
        if (player != null) player.OnDeath.RemoveListener(PlayerDied);
        if (bossEventSource != null) bossEventSource.OnDeath.RemoveListener(BossDied);
        foreach (var entry in originalSentinels)
            if (entry.Key != null) entry.Key.OnDeath.RemoveListener(entry.Value);
        if (Instance == this) Instance = null;
        if (barrier != null) Destroy(barrier);
        if (barrierMaterial != null) Destroy(barrierMaterial);
    }
}

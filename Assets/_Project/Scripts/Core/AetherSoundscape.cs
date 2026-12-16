using UnityEngine;

public sealed class AetherSoundscape : MonoBehaviour
{
    public static AetherSoundscape Instance { get; private set; }
    [Header("Volumes")]
    [Range(0f, 1f)] public float effectsVolume = 0.22f;
    [Range(0f, 1f)] public float beamVolume = 0.09f;
    [Range(0f, 1f)] public float musicVolume = 0.11f;
    [Range(0f, 1f)] public float ambienceVolume = 0.045f;
    public float musicFadeSeconds = 1.5f;

    private AudioSource effects;
    private AudioSource beamSource;
    private AudioSource ambienceSource;
    private AudioClip ambienceClip;
    private AudioSource musicA, musicB, activeMusic, fadingMusic;
    private AudioClip confirmClip, moveClip, pulseClip, dashClip, stepClip, beamClip;
    private AudioClip jumpClip, landClip, meleeClip, dialogueClip, unlockClip, solarClip, objectiveClip, backClip;
    private AudioClip hitClip, alertClip, sentinelAttackClip, sentinelDownClip, bossAwakenClip, bossAttackClip, bossPhaseClip, bossDownClip;
    private AudioClip menuMusic, villageMusic, courtyardMusic, forgeMusic, bossMusic, bossPhaseTwoMusic, victoryMusic;
    private LightBeam beam;
    private PlayerMovement movement;
    private ChapterMenus menus;
    private BossController boss;
    private CharacterController controller;
    private float nextStep;
    private float nextImpactSoundAt;
    private float nextAlertSoundAt;
    private float nextSentinelAttackSoundAt;
    private float nextBossAttackSoundAt;
    private float nextEnemyDownSoundAt;
    private const int Rate = 22050;
    private const string VolumeKey = "BipRPG.MasterVolume";
    private const string MusicKey = "BipRPG.MusicVolume";
    private const string EffectsKey = "BipRPG.EffectsVolume";
    private const string AmbienceKey = "BipRPG.AmbienceVolume";
    public float MusicLevel { get; private set; } = 1f;
    public float EffectsLevel { get; private set; } = 1f;
    public float AmbienceLevel { get; private set; } = 1f;

    public void Initialize(Health player)
    {
        if (Instance == this) return;
        if (Instance != null && Instance != this) { enabled = false; return; }
        Instance = this;
        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, AudioListener.volume);
        MusicLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
        EffectsLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 1f));
        AmbienceLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(AmbienceKey, 1f));
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        effects.ignoreListenerPause = true;
        beamSource = gameObject.AddComponent<AudioSource>();
        beamSource.playOnAwake = false;
        beamSource.loop = true;
        beamSource.volume = beamVolume;
        ambienceSource = gameObject.AddComponent<AudioSource>();
        ambienceSource.playOnAwake = false;
        ambienceSource.loop = true;
        ambienceClip = Ambience();
        ambienceSource.clip = ambienceClip;
        if (player != null)
        {
            beam = player.GetComponentInChildren<LightBeam>();
            movement = player.GetComponent<PlayerMovement>();
            controller = player.GetComponent<CharacterController>();
        }
        confirmClip = Tone("Confirmação", 740f, 1040f, 0.11f);
        moveClip = Tone("Seleção", 510f, 610f, 0.06f);
        pulseClip = Tone("Pulso de luz", 950f, 430f, 0.12f);
        dashClip = Tone("Deslocamento", 280f, 810f, 0.18f);
        stepClip = Tone("Passo mecânico", 180f, 105f, 0.055f);
        jumpClip = Tone("Pulo", 280f, 580f, 0.12f);
        landClip = Tone("Aterrissagem", 190f, 90f, 0.09f);
        meleeClip = Tone("Golpe de Bip", 320f, 140f, 0.14f);
        dialogueClip = Tone("Diálogo", 540f, 640f, 0.07f);
        unlockClip = Tone("Luz desbloqueada", 420f, 980f, 0.4f);
        solarClip = Tone("Despertar Solar", 330f, 990f, 0.55f);
        objectiveClip = Tone("Objetivo concluído", 500f, 850f, 0.3f);
        backClip = Tone("Retorno", 620f, 400f, 0.09f);
        beamClip = Tone("Canalização", 164f, 164f, 1f, true);
        beamSource.clip = beamClip;
        hitClip = Tone("Impacto", 320f, 115f, 0.1f);
        alertClip = Tone("Alerta da Sentinela", 420f, 760f, 0.16f);
        sentinelAttackClip = Tone("Golpe mecânico", 230f, 115f, 0.14f);
        sentinelDownClip = Tone("Sentinela derrotada", 390f, 95f, 0.28f);
        bossAwakenClip = Tone("Despertar do Imperador", 250f, 520f, 0.55f);
        bossAttackClip = Tone("Aviso do Imperador", 190f, 75f, 0.32f);
        bossPhaseClip = Tone("Fúria rubra", 330f, 82f, 0.72f);
        bossDownClip = Tone("Imperador derrotado", 560f, 110f, 0.8f);
        menuMusic = Music("Tema do menu", 110f, 0);
        villageMusic = Music("Vila Engrenagem", 98f, 1);
        courtyardMusic = Music("Pátio das Sentinelas", 82f, 2);
        forgeMusic = Music("Forja Carmesim", 73f, 3);
        bossMusic = Music("Imperador Rubro", 65f, 4);
        bossPhaseTwoMusic = Music("Fúria do Imperador", 69f, 4);
        victoryMusic = Music("Vitória", 130f, 5);
        musicA = CreateMusicSource();
        musicB = CreateMusicSource();
        Health.DamageApplied += OnDamage;
    }

    private AudioSource CreateMusicSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false; source.loop = true; source.ignoreListenerPause = true; source.volume = 0f;
        return source;
    }

    public static void SaveVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
    }
    public void SetMusicLevel(float value) { MusicLevel = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, MusicLevel); }
    public void SetEffectsLevel(float value) { EffectsLevel = Mathf.Clamp01(value); PlayerPrefs.SetFloat(EffectsKey, EffectsLevel); }
    public void SetAmbienceLevel(float value) { AmbienceLevel = Mathf.Clamp01(value); PlayerPrefs.SetFloat(AmbienceKey, AmbienceLevel); }
    public void Selection() => Play(moveClip);
    public void Confirm() => Play(confirmClip);
    public void Pulse() => Play(pulseClip);
    public void Dash() => Play(dashClip);
    public void Jump() => Play(jumpClip);
    public void Land() => Play(landClip);
    public void Solar() => Play(solarClip);
    public void Objective() => Play(objectiveClip);
    public void Back() => Play(backClip);
    public void Melee() => Play(meleeClip);
    public void Dialogue() => Play(dialogueClip);
    public void Unlock() => Play(unlockClip);
    public void SentinelDetected()
    {
        if (Time.unscaledTime < nextAlertSoundAt) return;
        nextAlertSoundAt = Time.unscaledTime + 0.7f;
        Play(alertClip);
    }
    public void SentinelAttack()
    {
        if (Time.unscaledTime < nextSentinelAttackSoundAt) return;
        nextSentinelAttackSoundAt = Time.unscaledTime + 0.24f;
        Play(sentinelAttackClip);
    }
    public void BossAttack()
    {
        if (Time.unscaledTime < nextBossAttackSoundAt) return;
        nextBossAttackSoundAt = Time.unscaledTime + 0.55f;
        Play(bossAttackClip);
    }
    public void BossAwaken() => Play(bossAwakenClip);
    public void BossPhaseTwo() => Play(bossPhaseClip);
    public void BossDefeated() => Play(bossDownClip);
    private void Play(AudioClip clip)
    {
        if (isActiveAndEnabled && effects != null && clip != null) effects.PlayOneShot(clip, effectsVolume * EffectsLevel);
    }

    private void LateUpdate()
    {
        UpdateMusic();
        UpdateAmbience();
        beamSource.volume = beamVolume * EffectsLevel;
        bool active = beam != null && beam.isActiveAndEnabled && beam.IsChanneling &&
                      !ChapterMenus.BlocksGameplay && !DialogueUI.Busy && Time.timeScale > 0f && Application.isFocused;
        if (active && !beamSource.isPlaying) beamSource.Play();
        else if (!active && beamSource.isPlaying) beamSource.Stop();
        if (!ChapterMenus.BlocksGameplay && !DialogueUI.Busy && Time.timeScale > 0f && (movement == null || !movement.IsDashing) && controller != null &&
            controller.enabled && controller.isGrounded && Time.time >= nextStep)
        {
            Vector3 horizontal = Vector3.ProjectOnPlane(controller.velocity, Vector3.up);
            if (horizontal.sqrMagnitude > 0.36f)
            {
                Play(stepClip);
                nextStep = Time.time + (horizontal.magnitude > 7f ? 0.28f : 0.4f);
            }
        }
    }

    private void UpdateAmbience()
    {
        if (ambienceSource == null) return;
        bool active = menus != null && !menus.IsMainMenu && controller != null &&
                      !ChapterMenus.BlocksGameplay && Time.timeScale > 0f && Application.isFocused;
        if (active && !ambienceSource.isPlaying) ambienceSource.Play();
        else if (!active && ambienceSource.isPlaying) ambienceSource.Stop();
        float z = controller != null ? controller.transform.position.z : 0f;
        ambienceSource.pitch = z >= 68f ? 0.75f : z >= 35f ? 0.9f : 1f;
        ambienceSource.volume = ambienceVolume * AmbienceLevel;
    }

    private static AudioClip Ambience()
    {
        const int seconds = 4;
        int count = Rate * seconds;
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / Rate;
            float pulse = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
            samples[i] = (Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.25f +
                          Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.1f) * pulse;
        }
        AudioClip clip = AudioClip.Create("Ambiência mecânica", count, 1, Rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDamage(Health target, int amount, GameObject source)
    {
        if (amount <= 0 || target == null) return;
        if (target.GetComponentInParent<BossController>() != null)
        {
            if (target.Current > 0 && Time.unscaledTime >= nextImpactSoundAt) { nextImpactSoundAt = Time.unscaledTime + 0.32f; Play(hitClip); }
            return;
        }
        if (target.GetComponentInParent<SentinelAI>() != null)
        {
            if (target.Current <= 0)
            {
                if (Time.unscaledTime >= nextEnemyDownSoundAt) { nextEnemyDownSoundAt = Time.unscaledTime + 0.25f; Play(sentinelDownClip); }
            }
            else if (Time.unscaledTime >= nextImpactSoundAt) { nextImpactSoundAt = Time.unscaledTime + 0.32f; Play(hitClip); }
            return;
        }
        if (target.CompareTag("Player") && Time.unscaledTime >= nextImpactSoundAt)
        {
            nextImpactSoundAt = Time.unscaledTime + 0.32f;
            Play(hitClip);
        }
    }

    private void UpdateMusic()
    {
        if (musicA == null || musicB == null) return;
        if (menus == null) menus = FindAnyObjectByType<ChapterMenus>();
        if (boss == null) boss = FindAnyObjectByType<BossController>();
        ChapterProgression chapter = ChapterProgression.Instance;
        AudioClip target = menuMusic;
        bool main = menus != null && menus.IsMainMenu;
        if (!main && chapter != null)
        {
            if (chapter.Stage == ChapterStage.ChapterCompleted || chapter.Stage == ChapterStage.VictorySequence) target = victoryMusic;
            else if (chapter.Stage == ChapterStage.BossEncounter && boss != null) target = boss.Phase >= 2 ? bossPhaseTwoMusic : bossMusic;
            else if (controller != null && controller.transform.position.z >= 68f) target = forgeMusic;
            else if (controller != null && controller.transform.position.z >= 35f) target = courtyardMusic;
            else target = villageMusic;
        }
        bool paused = ChapterMenus.BlocksGameplay && !main && chapter != null &&
                      chapter.Stage != ChapterStage.ChapterCompleted && chapter.Stage != ChapterStage.PlayerDefeated;
        float level = musicVolume * MusicLevel * (paused ? 0.18f : 1f);
        if (activeMusic == null || activeMusic.clip != target)
        {
            fadingMusic = activeMusic;
            activeMusic = activeMusic == musicA ? musicB : musicA;
            activeMusic.Stop(); activeMusic.clip = target; activeMusic.volume = 0f; activeMusic.Play();
        }
        float speed = Time.unscaledDeltaTime / Mathf.Max(0.1f, musicFadeSeconds);
        activeMusic.volume = Mathf.MoveTowards(activeMusic.volume, level, speed * Mathf.Max(0.01f, musicVolume));
        if (fadingMusic != null && fadingMusic != activeMusic)
        {
            fadingMusic.volume = Mathf.MoveTowards(fadingMusic.volume, 0f, speed * Mathf.Max(0.01f, musicVolume));
            if (fadingMusic.volume <= 0f) { fadingMusic.Stop(); fadingMusic = null; }
        }
    }

    private static AudioClip Music(string name, float root, int variant)
    {
        const int duration = 8;
        int count = Rate * duration;
        float[] samples = new float[count];
        int[] notes = variant == 5 ? new[] { 0, 4, 7, 12, 7, 4, 9, 12 } :
            variant >= 3 ? new[] { 0, 3, 7, 5, 0, 3, 10, 7 } : new[] { 0, 4, 7, 9, 7, 4, 2, 7 };
        int noteLength = Rate / 2;
        for (int i = 0; i < count; i++)
        {
            int note = (i / noteLength) % notes.Length;
            float local = (i % noteLength) / (float)noteLength;
            float envelope = Mathf.Sin(Mathf.PI * local);
            float frequency = root * Mathf.Pow(2f, notes[note] / 12f);
            float lead = Mathf.Sin(2f * Mathf.PI * frequency * i / Rate) * envelope * envelope;
            float drone = Mathf.Sin(2f * Mathf.PI * root * i / Rate) * 0.45f;
            samples[i] = (lead * 0.18f + drone * 0.13f) * 0.6f;
        }
        AudioClip clip = AudioClip.Create(name, count, 1, Rate, false); clip.SetData(samples, 0); return clip;
    }

    private static AudioClip Tone(string name, float startFrequency, float endFrequency, float seconds, bool loop = false)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
        float[] samples = new float[count];
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            phase += 2f * Mathf.PI * Mathf.Lerp(startFrequency, endFrequency, t) / Rate;
            float envelope = loop ? 1f : Mathf.Sin(Mathf.PI * t) * (1f - 0.3f * t);
            samples[i] = (Mathf.Sin(phase) + 0.2f * Mathf.Sin(phase * 2f)) * envelope * 0.35f;
        }
        AudioClip clip = AudioClip.Create(name, count, 1, Rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDisable()
    {
        if (beamSource != null) beamSource.Stop();
        if (ambienceSource != null) ambienceSource.Stop();
        if (musicA != null) musicA.Stop();
        if (musicB != null) musicB.Stop();
        activeMusic = null;
        fadingMusic = null;
    }
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Health.DamageApplied -= OnDamage;
        foreach (AudioClip clip in new[] { confirmClip, moveClip, pulseClip, dashClip, stepClip, beamClip, jumpClip, landClip, meleeClip, dialogueClip, unlockClip, solarClip, objectiveClip, backClip, ambienceClip, hitClip, alertClip,
                     sentinelAttackClip, sentinelDownClip, bossAwakenClip, bossAttackClip, bossPhaseClip, bossDownClip,
                     menuMusic, villageMusic, courtyardMusic, forgeMusic, bossMusic, bossPhaseTwoMusic, victoryMusic })
            if (clip != null) Destroy(clip);
    }
}

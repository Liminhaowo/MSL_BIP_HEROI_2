using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ChapterCinematics : MonoBehaviour
{
    private static readonly float[] DialogueShotAngles = { -28f, 24f, -12f, 35f };
    private static readonly float[] DialogueShotDistances = { 4f, 5f, 3.5f, 5f };
    public static ChapterCinematics Instance { get; private set; }

    [Header("Duração das sequências")]
    [Min(1f)] public float openingDuration = 4f;
    [Min(1f)] public float bossEntranceDuration = 10f;
    [Min(2f)] public float phaseCardDuration = 5f;
    [Min(1f)] public float victoryDuration = 4f;
    [Min(1f)] public float defeatDuration = 2.2f;

    [Header("Enquadramento")]
    [Min(2f)] public float dialogueShotDistance = 5f;
    [Min(4f)] public float bossShotDistance = 15f;
    [Min(3f)] public float openingShotDistance = 9f;

    private Transform player;
    private BipCamera orbitCamera;
    private Health solarProtectedHealth;
    private bool previousSolarInvulnerability;
    private int sequenceVersion;
    private bool sequenceActive;
    private bool sequenceBlocksGameplay;
    private bool dialogueShotActive;
    private bool skippable;
    private bool fadeFromBlackSequence;
    private float sequenceStartedAt;
    private float sequenceDuration;
    private string eyebrow;
    private string title;
    private string subtitle;
    private Color accent = new Color(0.1f, 0.85f, 1f);
    private GUIStyle eyebrowStyle;
    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle skipStyle;

    public bool BlocksGameplay => sequenceActive && sequenceBlocksGameplay;
    public bool IsBlockingSequence => BlocksGameplay;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Há mais de um ChapterCinematics ativo na cena.", this);
            enabled = false;
            return;
        }
        Instance = this;
    }

    public void Initialize(Transform playerTransform)
    {
        player = playerTransform;
        Camera mainCamera = Camera.main;
        orbitCamera = mainCamera != null ? mainCamera.GetComponent<BipCamera>() : null;
    }

    public void PlayOpeningSequence()
    {
        Vector3 focus = player != null
            ? player.position + player.forward * 8f + Vector3.up * 1.8f
            : transform.position + Vector3.forward * 8f;
        StartCoroutine(RunSequence("CAPÍTULO I", "A ASCENSÃO DA LUZ", "BIP, O HERÓI",
            openingDuration, true, true, new Color(0.1f, 0.85f, 1f), null, openingShotDistance, focus, true));
    }

    public IEnumerator PlayBossEntrance(Transform boss)
    {
        yield return RunSequence("FORJA IMPERIAL", "IMPERADOR RUBRO", "ENCONTRO DE CHEFE",
            bossEntranceDuration, true, true, new Color(1f, 0.17f, 0.12f), boss, bossShotDistance, null, false);
    }

    public void PlaySolarAwakening(Transform hero)
    {
        if (isActiveAndEnabled && hero != null) StartCoroutine(SolarSequence(hero));
    }

    private IEnumerator SolarSequence(Transform hero)
    {
        while (sequenceActive || DialogueUI.Busy || ChapterMenus.BlocksGameplay)
        {
            if (hero == null) yield break;
            yield return null;
        }
        if (hero == null) yield break;
        Health health = hero.GetComponent<Health>();
        if (health == null || health.Current <= 0) yield break;
        solarProtectedHealth = health;
        previousSolarInvulnerability = health.invulnerable;
        health.invulnerable = true;
        yield return RunSequence("DESPERTAR SOLAR", "FORMA ÁUREA", "A LUZ ADORMECIDA DESPERTA EM BIP",
            3.5f, true, true, new Color(1f, 0.68f, 0.12f), hero, 4.2f, null, false);
        RestoreSolarProtection();
    }

    private void RestoreSolarProtection()
    {
        if (solarProtectedHealth != null && solarProtectedHealth.Current > 0)
            solarProtectedHealth.invulnerable = previousSolarInvulnerability;
        solarProtectedHealth = null;
    }

    public IEnumerator PlayPhaseTransition(Transform boss)
    {
        yield return RunSequence("A FORJA DESPERTA", "FÚRIA RUBRA", "O IMPERADOR LIBERA TODO O SEU PODER",
            phaseCardDuration, true, true, new Color(1f, 0.12f, 0.08f), boss, bossShotDistance * 0.8f, null, false);
    }

    public void PlayVictorySequence(Transform boss)
    {
        StartCoroutine(RunSequence("CAPÍTULO I CONCLUÍDO", "IMPERADOR DERROTADO", "A ASCENSÃO DA LUZ",
            victoryDuration, true, false, new Color(1f, 0.72f, 0.2f), boss, bossShotDistance, null, false));
    }

    public void PlayDefeatSequence(Transform fallenHero)
    {
        StartCoroutine(RunSequence("FIM DE JOGO", "BIP FICOU SEM ENERGIA", "TENTE NOVAMENTE",
            defeatDuration, true, false, new Color(1f, 0.16f, 0.14f), fallenHero, 6f, null, false));
    }

    public void BeginDialogueShot(Transform speaker)
    {
        if (speaker == null || sequenceActive || orbitCamera == null) return;
        dialogueShotActive = true;
        orbitCamera.BeginCinematicFocus(speaker, dialogueShotDistance);
    }

    public void SetDialogueLineShot(Transform speaker, int line)
    {
        if (!dialogueShotActive || sequenceActive || orbitCamera == null || speaker == null) return;
        int shot = Mathf.Abs(line % DialogueShotAngles.Length);
        orbitCamera.BeginCinematicFocus(speaker, DialogueShotDistances[shot], DialogueShotAngles[shot]);
    }

    public void EndDialogueShot()
    {
        dialogueShotActive = false;
        if (!sequenceActive && orbitCamera != null)
            orbitCamera.EndCinematicFocus();
    }

    private IEnumerator RunSequence(string label, string heading, string detail, float duration,
        bool blockGameplay, bool allowSkip, Color color, Transform focus, float shotDistance,
        Vector3? point, bool fadeFromBlack)
    {
        if (!isActiveAndEnabled) yield break;
        int token = ++sequenceVersion;
        if (orbitCamera != null)
        {
            orbitCamera.EndCinematicFocus();
            if (focus != null) orbitCamera.BeginCinematicFocus(focus, shotDistance);
            else if (point.HasValue) orbitCamera.BeginCinematicPoint(point.Value, shotDistance);
        }

        sequenceActive = true;
        sequenceBlocksGameplay = blockGameplay;
        skippable = allowSkip;
        fadeFromBlackSequence = fadeFromBlack;
        sequenceStartedAt = Time.unscaledTime;
        int startedFrame = Time.frameCount;
        sequenceDuration = Mathf.Max(0.5f, duration);
        eyebrow = label;
        title = heading;
        subtitle = detail;
        accent = color;

        int bossShot = -1;
        while (token == sequenceVersion && Time.unscaledTime - sequenceStartedAt < sequenceDuration)
        {
            if ((heading == "IMPERADOR RUBRO" || heading == "FÚRIA RUBRA") && focus != null)
            {
                float progress = (Time.unscaledTime - sequenceStartedAt) / sequenceDuration;
                int shot = progress < 0.34f ? 0 : progress < 0.67f ? 1 : 2;
                if (shot != bossShot)
                {
                    bossShot = shot;
                    subtitle = label == "FASE II"
                        ? shot == 0 ? "Você sobreviveu ao meu primeiro golpe..."
                            : shot == 1 ? "Agora sentirá a verdadeira fúria desta forja!"
                            : "Que a chama rubra consuma tudo!"
                        : shot == 0 ? "Então... a luz ousa entrar em meu domínio."
                        : shot == 1 ? "Suas esperanças serão esmagadas nesta forja."
                        : "Ajoelhe-se diante do Imperador Rubro!";
                    if (orbitCamera != null)
                        orbitCamera.BeginCinematicFocus(focus, shot == 1 ? shotDistance * 0.7f : shotDistance,
                            shot == 0 ? -25f : shot == 1 ? 20f : -8f);
                }
            }
            if (allowSkip && Time.frameCount > startedFrame && SkipPressed()) break;
            yield return null;
        }

        if (token != sequenceVersion) yield break;
        sequenceActive = false;
        sequenceBlocksGameplay = false;
        skippable = false;
        fadeFromBlackSequence = false;
        if (orbitCamera != null) orbitCamera.EndCinematicFocus();
        if (dialogueShotActive && orbitCamera != null)
        {
            DialogueUI dialogue = DialogueUI.Instance;
            if (dialogue != null && dialogue.panel != null && dialogue.panel.activeSelf && dialogue.ActiveSpeaker != null)
                orbitCamera.BeginCinematicFocus(dialogue.ActiveSpeaker, dialogueShotDistance);
            else dialogueShotActive = false;
        }
    }

    private static bool SkipPressed()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
                                    keyboard.numpadEnterKey.wasPressedThisFrame ||
                                    keyboard.spaceKey.wasPressedThisFrame);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        eyebrowStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            richText = false
        };
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 58,
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            richText = false
        };
        subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            alignment = TextAnchor.MiddleLeft,
            richText = false
        };
        skipStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleRight,
            richText = false
        };
    }

    private void OnGUI()
    {
        if (!sequenceActive) return;
        EnsureStyles();

        Matrix4x4 previousMatrix = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
        Vector3 offset = new Vector3((Screen.width - 1920f * scale) * 0.5f,
            (Screen.height - 1080f * scale) * 0.5f, 0f);
        GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1f));

        float elapsed = Time.unscaledTime - sequenceStartedAt;
        float remain = sequenceDuration - elapsed;
        float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.3f));
        float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(remain / 0.35f));
        float visibility = fadeIn * fadeOut;
        if (sequenceBlocksGameplay)
        {
            float bars = 64f * visibility;
            DrawBlock(new Rect(0f, 0f, 1920f, bars), new Color(0f, 0.015f, 0.03f, 0.94f));
            DrawBlock(new Rect(0f, 1080f - bars, 1920f, bars), new Color(0f, 0.015f, 0.03f, 0.94f));
        }

        if (fadeFromBlackSequence && elapsed < 0.8f)
            DrawBlock(new Rect(0f, 0f, 1920f, 1080f), new Color(0.005f, 0.012f, 0.02f, 1f - elapsed / 0.8f));

        if (elapsed > 0.25f && remain > 0.2f)
        {
            bool fullFrame = sequenceBlocksGameplay;
            Rect panel = fullFrame ? new Rect(112f, 714f, 1696f, 248f) : new Rect(500f, 82f, 920f, 170f);
            float x = fullFrame ? 145f : 550f;
            float eyebrowY = fullFrame ? 720f : 92f;
            float titleY = fullFrame ? 775f : 125f;
            float subtitleY = fullFrame ? 878f : 194f;
            float panelAlpha = (fullFrame ? 0.82f : 0.9f) * visibility;
            DrawBlock(panel, new Color(0.015f, 0.04f, 0.065f, panelAlpha));
            DrawBlock(new Rect(panel.x, panel.y, 5f, panel.height), new Color(accent.r, accent.g, accent.b, visibility));
            DrawBlock(new Rect(x, eyebrowY + 46f, fullFrame ? 300f : 210f, 2f), new Color(accent.r, accent.g, accent.b, visibility * 0.85f));
            eyebrowStyle.normal.textColor = new Color(accent.r, accent.g, accent.b, visibility);
            titleStyle.normal.textColor = new Color(0.94f, 0.97f, 1f, visibility);
            subtitleStyle.normal.textColor = new Color(0.72f, 0.82f, 0.88f, visibility);
            GUI.Label(new Rect(x, eyebrowY, fullFrame ? 1450f : 780f, 38f), eyebrow, eyebrowStyle);
            GUI.Label(new Rect(x, titleY, fullFrame ? 1580f : 800f, fullFrame ? 94f : 70f), title, titleStyle);
            GUI.Label(new Rect(x + 5f, subtitleY, fullFrame ? 1450f : 780f, 32f), subtitle, subtitleStyle);
            if (skippable)
            {
                skipStyle.normal.textColor = new Color(0.82f, 0.88f, 0.93f, visibility * 0.85f);
                GUI.Label(new Rect(1490f, 20f, 300f, 32f), "ENTER  •  PULAR", skipStyle);
            }
        }

        GUI.matrix = previousMatrix;
    }

    private static void DrawBlock(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void OnDisable()
    {
        sequenceVersion++;
        StopAllCoroutines();
        RestoreSolarProtection();
        sequenceActive = false;
        sequenceBlocksGameplay = false;
        skippable = false;
        fadeFromBlackSequence = false;
        dialogueShotActive = false;
        if (orbitCamera != null) orbitCamera.EndCinematicFocus();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
